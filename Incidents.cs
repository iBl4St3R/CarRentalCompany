// Incidents.cs
// Ubezpieczenia aut (vision.md 9, decyzja użytkownika 2026-11-30: okno na karcie auta, przełączniki, płatne tygodniowo) i zdarzenia
// w czasie wynajmu (vision.md 8): wypadek, kradzież, pożar, utonięcie. Szanse są ukryte przed graczem (CLAUDE.md zasada 5):
// kradzież zależy od wartości auta (tanich nikt nie kradnie), utonięcie tylko przy off-road, wypadek częściej przy off-road i ładunku.
// Składki: włączenie płaci od razu za tydzień, potem w każdy poniedziałek o 06:00 (Economy.TickBilling).

using System;
using System.Collections.Generic;
using System.Linq;

namespace CarRentalCompany
{
    public class Policy
    {
        public string Id = "", Name = "", Covers = "";
        public double PctOfValuePerWeek;   // 0 = stała składka
        public long FlatPerWeek;
    }

    public static class Incidents
    {
        public const string Basic = "basic", Theft = "theft", Crash = "crash", Fire = "fire", Drowning = "drowning";

        public static readonly Policy[] Policies =
        {
            new Policy { Id = Basic, Name = "Basic liability", Covers = "Customer health and other cars in accidents. Does not cover your car.", FlatPerWeek = 100 },
            new Policy { Id = Crash, Name = "Accident damage", Covers = "Pays for the damage of your car after an accident.", PctOfValuePerWeek = 0.006 },
            new Policy { Id = Theft, Name = "Theft", Covers = "Pays the full value of the car when it is stolen.", PctOfValuePerWeek = 0.0035 },
            new Policy { Id = Fire, Name = "Fire", Covers = "Pays the full value of the car when it burns.", PctOfValuePerWeek = 0.0015 },
            new Policy { Id = Drowning, Name = "Water damage", Covers = "Pays the full value of the car when it sinks.", PctOfValuePerWeek = 0.001 },
        };

        private static CompanyData D => CompanyStore.Data;

        public static int CarValue(FleetCar car)
        {
            try
            {
                if (BlastCoreOS.BlastCoreGameDataAPI.TryGetCar(car.CarId, out var c) && c?.Versions != null)
                    foreach (var v in c.Versions) if (v.Index == car.Config) return v.Value;
            }
            catch { }
            return (int)(Usages.BasePrice(car.CarId, car.Config) / 0.012);
        }

        public static long Premium(FleetCar car, Policy p) => p.FlatPerWeek > 0 ? p.FlatPerWeek : Math.Max(20, (long)Math.Round(CarValue(car) * p.PctOfValuePerWeek));
        public static long WeeklyCost(FleetCar car) => Policies.Where(p => car.Insurance.Contains(p.Id)).Sum(p => Premium(car, p));
        public static long WeeklyCostAll => D.Cars.Sum(WeeklyCost);

        /// <summary>Włączenie płaci od razu za tydzień (z konta firmy), wyłączenie bez zwrotu.</summary>
        public static string Toggle(int carId, string policyId)
        {
            var car = CompanyStore.FindById(carId);
            var p = Policies.FirstOrDefault(x => x.Id == policyId);
            if (car == null || p == null) return "Unknown car or policy.";
            if (p.Id == Basic) return "Basic liability is required for every car and cannot be turned off.";
            if (car.Insurance.Contains(p.Id))
            {
                car.Insurance.Remove(p.Id);
                if (!CompanyStore.Save()) { car.Insurance.Add(p.Id); return "Could not save company data."; }
                CarRentalPlugin.Log.Msg($"[CRC:INS] #{car.Id} {p.Id} off");
                return "";
            }
            string err = Economy.Pay(Premium(car, p), $"Insurance: {p.Name}, {car.Name} {car.PlateShown} (first week)");
            if (err != "") return err;
            car.Insurance.Add(p.Id);
            if (!CompanyStore.Save()) CarRentalPlugin.Log.Warning("[CRC:INS] save failed after enabling");
            CarRentalPlugin.Log.Msg($"[CRC:INS] #{car.Id} {p.Id} on ({Premium(car, p)}/week)");
            return "";
        }

        /// <summary>Poniedziałek 06:00: składki wszystkich polis (dług dozwolony, jak pensje).</summary>
        public static void WeeklyTick()
        {
            foreach (var car in D.Cars)
                foreach (var p in Policies.Where(x => car.Insurance.Contains(x.Id)))
                {
                    long cost = Premium(car, p);
                    D.Balance -= cost;
                    Economy.Book($"Insurance: {p.Name}, {car.Name} {car.PlateShown}", -cost);
                }
        }

        // ── Zdarzenia w czasie wynajmu (rozstrzygane przy zwrocie) ─────────────────────
        public enum Kind { None, Crash, Theft, Fire, Drowning }

        public static Kind Roll(FleetCar car, RentalInfo r, Random rnd)
        {
            int days = Math.Max(1, r.Days);
            double value = CarValue(car);
            double usage = r.Usage switch { Usage.Offroad => 1.8, Usage.Cargo => 1.3, Usage.Tourism => 1.2, _ => 1.0 };
            double P(double perDay) => 1 - Math.Pow(1 - perDay, days);
            if (rnd.NextDouble() < P(0.0006 * Math.Pow(value / 60000.0, 2))) return Kind.Theft;
            if (r.Usage == Usage.Offroad && rnd.NextDouble() < P(0.004)) return Kind.Drowning;
            if (rnd.NextDouble() < P(0.0003)) return Kind.Fire;
            if (rnd.NextDouble() < P(0.004 * usage)) return Kind.Crash;
            return Kind.None;
        }

        /// <summary>Skutki zdarzenia przy zwrocie. Zwraca tekst opinii klienta ("" = zwykła opinia).</summary>
        public static string Apply(FleetCar car, RentalInfo r, Kind kind, Random rnd)
        {
            string plate = $"{car.Name} {car.PlateShown}";
            switch (kind)
            {
                case Kind.Crash:
                {
                    string data = CarWear.ApplyCrash(car.SaveData, rnd);
                    if (data != null) car.SaveData = data;
                    if (!car.Insurance.Contains(Basic))
                    {
                        long cost = rnd.Next(15, 61) * 100;   // leczenie klienta i cudze auta
                        D.Balance -= cost;
                        Economy.Book($"Accident costs without basic insurance: {plate}", -cost);
                    }
                    if (car.Insurance.Contains(Crash)) Claim(car, Crash, (long)(CarValue(car) * 0.25));
                    Log(car, "crash");
                    return "I had an accident with your car. Not a nice trip.";
                }
                case Kind.Theft:
                    car.State = FleetState.Lost; car.Critical = "STOLEN"; car.PoliceTried = false;
                    if (car.Insurance.Contains(Theft)) Claim(car, Theft, CarValue(car));
                    Log(car, "theft");
                    return "Your car was stolen while I had it. I reported it to the police.";
                case Kind.Drowning:
                    car.State = FleetState.Lost; car.Critical = "SUNK";
                    if (car.Insurance.Contains(Drowning)) Claim(car, Drowning, CarValue(car));
                    Log(car, "drowning");
                    return "I tried to cross a river off-road. The car did not make it. Sorry.";
                case Kind.Fire:
                {
                    string data = CarWear.ApplyFire(car.SaveData, rnd);
                    if (data != null) car.SaveData = data;
                    car.Critical = "BURNED";
                    if (car.Insurance.Contains(Fire)) Claim(car, Fire, CarValue(car));
                    Log(car, "fire");
                    return "The car caught fire on the road. I got out in time.";
                }
            }
            return "";
        }

        private static void Claim(FleetCar car, string policy, long amount) { car.ClaimAmount = amount; car.ClaimPolicy = policy; }
        private static void Log(FleetCar car, string what) => CarRentalPlugin.Log.Msg($"[CRC:INS] incident {what}: #{car.Id} {car.PlateShown}, insured [{string.Join(",", car.Insurance)}], claim {car.ClaimAmount}");

        // ── Akcje gracza po zdarzeniu ───────────────────────────────────────────
        /// <summary>Wypłata ubezpieczenia. Kradzież, utonięcie, pożar: auto przechodzi na ubezpieczyciela (znika z firmy). Wypadek: auto zostaje.</summary>
        public static string CollectClaim(int carId)
        {
            var car = CompanyStore.FindById(carId);
            if (car == null || car.ClaimAmount <= 0) return "Nothing to claim.";
            long amount = car.ClaimAmount;
            var p = Policies.First(x => x.Id == car.ClaimPolicy);
            D.Balance += amount;
            Economy.Book($"Insurance payout ({p.Name}): {car.Name} {car.PlateShown}", amount);
            bool total = car.ClaimPolicy != Crash;
            if (total) { D.Cars.Remove(car); CarPhotos.Remove(car.Id); }
            else { car.ClaimAmount = 0; car.ClaimPolicy = ""; }
            CompanyStore.Save();
            CarRentalPlugin.Log.Msg($"[CRC:INS] claim {amount} for #{carId} ({p.Id}){(total ? ", car handed to the insurer" : "")}");
            return "";
        }

        /// <summary>Kradzież: jedna próba na policji, 20% szans na odzyskanie (auto wraca poobijane).</summary>
        public static string Police(int carId, Random rnd)
        {
            var car = CompanyStore.FindById(carId);
            if (car == null || car.Critical != "STOLEN") return "Nothing to report.";
            if (car.PoliceTried) return "The police are still looking. There is no news.";
            car.PoliceTried = true;
            if (rnd.NextDouble() < 0.2)
            {
                string data = CarWear.ApplyRental(car.SaveData, Usage.Offroad, 3, 1.5, 0, rnd, out _);
                if (data != null) car.SaveData = data;
                var cond = CarWear.Analyze(car.SaveData);
                car.Labels = cond.Labels; car.Critical = cond.Critical; car.State = FleetState.Available; car.ClaimAmount = 0; car.ClaimPolicy = "";
                CompanyStore.Save();
                CarRentalPlugin.Log.Msg($"[CRC:INS] police recovered #{carId}");
                return "";
            }
            CompanyStore.Save();
            return "The police did not find the car.";
        }

        /// <summary>Spisanie straty (bez ubezpieczenia albo po decyzji gracza): auto znika z firmy.</summary>
        public static string WriteOff(int carId)
        {
            var car = CompanyStore.FindById(carId);
            if (car == null) return "Unknown car.";
            D.Cars.Remove(car);
            CarPhotos.Remove(car.Id);
            if (!CompanyStore.Save()) { D.Cars.Add(car); return "Could not save company data."; }
            CarRentalPlugin.Log.Msg($"[CRC:INS] #{carId} written off");
            return "";
        }
    }
}
