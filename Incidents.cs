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

        // Składki: połowa stawek z wyliczenia 1,3 x spodziewana wypłata przy 2 dobach wynajmu tygodniowo (decyzja użytkownika 2026-12-03:
        // w teście pełny pakiet kosztował więcej, niż auto zarabiało; auta realnie ok. 1,3 doby wynajmu tygodniowo).
        // polisa ma chronić przed pechem, nie dawać zarobku. Basic liability obowiązkowe (decyzja użytkownika 2026-11-30).
        // Drugie obniżenie o połowę, wszystkie składki z Basic włącznie (decyzja użytkownika 2026-12-03: wciąż za drogo).
        public static readonly Policy[] Policies =
        {
            new Policy { Id = Basic, Name = "Basic liability", Covers = "Customer health and other cars in accidents. Does not cover your car.", FlatPerWeek = 50 },
            new Policy { Id = Crash, Name = "Accident damage", Covers = "Pays for the damage of your car after an accident.", PctOfValuePerWeek = 0.00575 },
            new Policy { Id = Theft, Name = "Theft", Covers = "Pays the full value of the car when it is stolen.", PctOfValuePerWeek = 0.0015 },
            new Policy { Id = Fire, Name = "Fire", Covers = "Pays the full value of the car when it burns.", PctOfValuePerWeek = 0.00125 },
            new Policy { Id = Drowning, Name = "Water damage", Covers = "Pays the full value of the car when it sinks.", PctOfValuePerWeek = 0.001375 },
        };

        private static CompanyData D => CompanyStore.Data;

        // Brak danych gry: auto warte tyle, co najtańsze (dawna cena minimalna 40 przy 1,2% wartości). Niezależne od ustawienia stawek.
        public static int CarValue(FleetCar car) { int v = Usages.Value(car.CarId, car.Config); return v > 0 ? v : 3333; }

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

        // Ustawienie "Incidents" (decyzja użytkownika 2026-12-03): mnoży zdarzenia niezależne od stanu auta (wypadek, kradzież, utonięcie, pożar na ulicy).
        // Cel Medium: 1–4 zdarzenia na miesiąc gry przy flocie ok. 7 aut (ok. 55 dób wynajmu / miesiąc): wypadek ok. 2 (auto wraca rozbite: praca w garażu),
        // kradzież ok. 0,12, utonięcie ok. 0,1, pożar ok. 0,1 plus pożary zaniedbanych aut (straty całego auta rzadkie). Więcej aut = więcej zdarzeń (szansa na dobę wynajmu).
        private static readonly double[] IncidentMult = { 0.5, 1.0, 2.0 };
        private static readonly double[] BreakdownMult = { 0.4, 1.0, 2.0 };
        public static double Incident => IncidentMult[Math.Max(0, Math.Min(2, D.IncidentLevel))];
        /// <summary>Ustawienie "Breakdowns": awarie i pożar od zużytych części (wear.md 8–9).</summary>
        public static double Breakdown => BreakdownMult[Math.Max(0, Math.Min(2, D.BreakdownLevel))];

        /// <summary>Zdarzenie w czasie wynajmu. Szanse ukryte przed graczem (vision.md 9). fireRisk = ryzyko pożaru od części (0 = zadbane auto, do 18).</summary>
        public static Kind Roll(FleetCar car, RentalInfo r, Random rnd, out double fireRisk)
        {
            int days = Math.Max(1, r.Days);
            double value = CarValue(car);
            double usage = r.Usage switch { Usage.Offroad => 1.8, Usage.Cargo => 1.3, Usage.Tourism => 1.2, _ => 1.0 };
            double P(double perDay) => 1 - Math.Pow(1 - perDay, days);
            fireRisk = 0;
            try { var sd = CarBridge.Deserialize(car.SaveData); if (sd != null) fireRisk = WearChain.FireRisk(sd); } catch (Exception ex) { CarRentalPlugin.Log.Warning($"[CRC:INS] fire risk #{car.Id}: {ex.Message}"); }
            // Kradzież: drogie auta częściej, ale każde może zniknąć (najmniej 1/4 szansy bazowej).
            if (rnd.NextDouble() < P(0.0015 * Math.Max(0.25, Math.Min(4, Math.Pow(value / 60000.0, 2))) * Incident)) return Kind.Theft;
            if (r.Usage == Usage.Offroad && rnd.NextDouble() < P(0.012 * Incident)) return Kind.Drowning;
            // Pożar (wear.md 8): zawsze mała szansa (zamieszki, podpalenie na ulicy) plus ryzyko z zaniedbanych części: paliwo, elektryka, silnik, chłodzenie, hamulce.
            if (rnd.NextDouble() < P(0.002 * Incident + 0.0003 * fireRisk * Breakdown)) return Kind.Fire;
            if (rnd.NextDouble() < P(0.03 * usage * Incident)) return Kind.Crash;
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

        // ── Wypłata ubezpieczenia (decyzja użytkownika 2026-12-03: bez odbierania) ──────────────
        public const string InsurerId = "carrental-insurer";
        public const string InsurerName = "Bluebolt Mutual Insurance";
        private static bool _insurerRegistered;

        /// <summary>Co sekundę z Simulation.Tick: każda należna wypłata idzie od razu na konto firmy (Finance) i ubezpieczyciel wysyła mail
        /// bez odpowiedzi. Kradzież, utonięcie, pożar: auto przechodzi na ubezpieczyciela (znika z firmy). Wypadek: auto zostaje.
        /// Obsługuje też wypłaty czekające w starych zapisach (przed 1.1.0 gracz odbierał je przyciskiem).</summary>
        public static bool SettleClaims()
        {
            bool any = false;
            foreach (var car in D.Cars.Where(c => c.ClaimAmount > 0).ToList())
            {
                long amount = car.ClaimAmount;
                var p = Policies.FirstOrDefault(x => x.Id == car.ClaimPolicy) ?? Policies.First(x => x.Id == Crash);
                bool total = p.Id != Crash;
                D.Balance += amount;
                Economy.Book($"Insurance payout ({p.Name}): {car.Name} {car.PlateShown}", amount);
                ClaimMail(car, p, amount, total);
                if (total) { D.Cars.Remove(car); CarPhotos.Remove(car.Id); }
                else { car.ClaimAmount = 0; car.ClaimPolicy = ""; }
                CarRentalPlugin.Log.Msg($"[CRC:INS] paid {amount} for #{car.Id} {car.PlateShown} ({p.Id}){(total ? ", car handed to the insurer" : "")}");
                any = true;
            }
            if (any) CompanyStore.Save();
            return any;
        }

        private static void ClaimMail(FleetCar car, Policy p, long amount, bool total)
        {
            try { SendClaimMail(car, p, amount, total); }
            catch (Exception ex) { CarRentalPlugin.Log.Warning($"[CRC:MAIL] insurance mail failed: {ex.Message}"); }
        }

        private static void SendClaimMail(FleetCar car, Policy p, long amount, bool total)
        {
            if (!_insurerRegistered) { BlastCoreOS.BlastCoreMailAPI.RegisterSender(InsurerId, InsurerName, "claims@bluebolt-mutual.com", "#2E6B4F", "", "", ""); _insurerRegistered = true; }
            string what = p.Id switch
            {
                Theft => "was stolen during a rental",
                Fire => "burned during a rental",
                Drowning => "sank during an off-road rental",
                _ => "was damaged in an accident during a rental",
            };
            string after = total
                ? "As agreed in the policy, the car is now the property of Bluebolt Mutual Insurance and leaves your fleet."
                : "The car stays in your fleet. Please repair it before the next rental.";
            string body = $"[b]Claim settled: {p.Name}[/b]\n\nDear {D.Name},\n\nyour car {car.Name} [{car.PlateShown}] {what} ({GameClock.FormatMin(GameClock.TotalMinutes)}).\n\n"
                + $"Policy: {p.Name}\nCar value: {Money(CarValue(car))}\n[b]Paid to your company account: {Money(amount)}[/b]\n\n{after}\n\nThis is an automatic message. Please do not reply.\n\nBluebolt Mutual Insurance, Claims Department";
            BlastCoreOS.BlastCoreMailAPI.Send(InsurerId, $"Claim settled: {car.Name} {car.PlateShown}, {Money(amount)}", body, true, $"carrental-claim-{car.Id}-{GameClock.TotalMinutes}", "");
            CarRentalPlugin.Log.Msg($"[CRC:MAIL] insurance mail for #{car.Id}");
        }

        private static string Money(long v) => "$" + v.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);

        // ── Akcje gracza po zdarzeniu ───────────────────────────────────────────

        /// <summary>Kradzież: jedna próba na policji, 20% szans na odzyskanie (auto wraca poobijane).</summary>
        public static string Police(int carId, Random rnd)
        {
            var car = CompanyStore.FindById(carId);
            if (car == null || car.Critical != "STOLEN") return "Nothing to report.";
            if (car.PoliceTried) return "The police are still looking. There is no news.";
            car.PoliceTried = true;
            if (rnd.NextDouble() < 0.2)
            {
                // Złodziej jeździł jak w terenie przez 3 doby: auto wraca zużyte, zgłoszenia jak po zwykłym zwrocie (wear.md 6).
                var wearLog = new List<string>();
                string data = CarWear.ApplyRental(car.SaveData, car, Usage.Offroad, 3, 0, rnd, wearLog, out _);
                if (data != null) car.SaveData = data;
                var cond = CarWear.Analyze(car.SaveData);
                car.Labels = Simulation.WearLabels(car, cond, wearLog); car.Critical = cond.Critical; car.State = FleetState.Available; car.ClaimAmount = 0; car.ClaimPolicy = "";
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
