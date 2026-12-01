// FleetService.cs
// Operacje firmy (vision.md 1, 3, 3.1): założenie (licencja), rejestracja auta z parkingu, Bring to garage, Return to fleet, Unregister,
// przeniesienie między flotą a autami roboczymi. Każda metoda zwraca "" przy sukcesie albo komunikat dla gracza (angielski).
// Kontrakt (CLAUDE.md zasada 3): auto znika ze sceny dopiero po zapisie danych na dysk; wyciągnięcie zmienia kartę dopiero po udanym spawnie.

using System;
using System.Collections.Generic;
using System.Linq;

namespace CarRentalCompany
{
    public static class FleetService
    {
        public const string BankModId = "carrental";
        public const long LicensePrice = 5000;
        public const int MinWorkCars = 1;   // vision.md 4: minimum do działania firmy

        // Auta w trakcie wczytywania do garażu (Id karty): drugi klik nie startuje drugiego spawnu.
        private static readonly HashSet<int> _busy = new HashSet<int>();
        public static bool IsBusy(int id) => _busy.Contains(id);

        public static string Found(string name)
        {
            if (!CompanyStore.Ready) return "Company data is not ready yet. Try again in a moment.";
            if (CompanyStore.Data.Founded) return "The company already exists.";
            name = (name ?? "").Trim();
            if (name.Length < 3 || name.Length > 32) return "Company name must have 3 to 32 characters.";
            if (name.Any(c => c < 32 || c > 126)) return "Use only basic letters, digits and punctuation.";
            string reason;
            try { if (!BlastCoreOS.BlastCoreBankAPI.TryCharge(BankModId, LicensePrice, "Car rental license", out reason)) return string.IsNullOrEmpty(reason) ? "Payment failed." : reason; }
            catch (Exception ex) { CarRentalPlugin.Log.Warning($"[CRC:BANK] license charge failed: {ex.Message}"); return "Bank is not available."; }
            CompanyStore.Data.Name = name;
            CompanyStore.Data.Founded = true;
            if (!CompanyStore.Save())
            {
                // Pieniądze nie mogą zniknąć: zapis się nie udał = zwrot licencji.
                try { BlastCoreOS.BlastCoreBankAPI.Credit(BankModId, LicensePrice, "Car rental license refund"); } catch { }
                CompanyStore.Data.Founded = false; CompanyStore.Data.Name = "";
                return "Could not save company data. License refunded.";
            }
            CompanyStore.Data.FoundedMin = GameClock.TotalMinutes;
            CompanyStore.Save();
            Notices.FoundedMail();
            CarRentalPlugin.Log.Msg($"[CRC] company founded: '{name}' (license {LicensePrice})");
            return "";
        }

        /// <summary>Dlaczego auta ze sceny nie da się zarejestrować ("" = można). Kolejność jak widzi gracz: miejsce, tablice, duplikaty, plac.</summary>
        public static string CanRegister(SceneCar sc)
        {
            if (!CompanyStore.Ready || !CompanyStore.Data.Founded) return "Company not founded.";
            if (!sc.OnParking) return "Park the car on the garage parking first.";
            if (!sc.HasFront || !sc.HasRear) return "The car needs license plates on the front and the rear.";
            string f = CarBridge.NormalizePlate(sc.FrontPlate), r = CarBridge.NormalizePlate(sc.RearPlate);
            if (f.Length == 0 || r.Length == 0) return "License plate is empty.";
            if (f != r) return $"Front plate ({sc.FrontPlate}) and rear plate ({sc.RearPlate}) do not match.";
            var byUid = CompanyStore.FindByUid(sc.Uid);
            if (byUid != null) return byUid.State == FleetState.InGarage ? $"This car belongs to the fleet ({byUid.PlateShown}). Use Return to fleet on its card." : "This car is already registered.";
            if (CompanyStore.FindByPlate(f) != null) return $"Plate {sc.FrontPlate} is already used by another car in the fleet.";
            if (CompanyStore.Data.Cars.Count >= CompanyStore.Capacity) return $"The yard is full ({CompanyStore.Capacity} cars). Expand the yard first.";
            return "";
        }

        public static string Register(ulong uid, FleetKind kind)
        {
            var sc = CarBridge.FindInScene(uid);
            if (sc == null) return "Car not found in the garage.";
            string why = CanRegister(sc);
            if (why != "") return why;
            string b64 = CarBridge.Capture(sc.Loader, out int mileage, out int year, out int config, out string err);
            if (b64 == null) return err;
            var car = new FleetCar
            {
                Id = CompanyStore.Data.NextCarId++, Plate = CarBridge.NormalizePlate(sc.FrontPlate), PlateShown = sc.FrontPlate.Trim(), CarUid = sc.Uid,
                CarId = sc.CarId, Config = config, Name = sc.Name, Kind = kind, State = FleetState.Available, SaveData = b64, Mileage = mileage, Year = year,
                Insurance = new List<string> { Incidents.Basic },   // Basic liability obowiązkowe (decyzja użytkownika 2026-11-30)
            };
            // vision.md 3: auto z wadą wolno wstawić, ale od razu ma etykiety (nie odpala = czerwony błąd krytyczny).
            var cond = CarWear.Analyze(b64); car.Labels = cond.Labels; car.Critical = cond.Critical; car.Known = CarWear.Snapshot(cond, "registered"); car.Dust = cond.Dust;
            CompanyStore.Data.Cars.Add(car);
            if (!CompanyStore.Save()) { CompanyStore.Data.Cars.Remove(car); return "Could not save company data. The car stays in the garage."; }
            if (!CarBridge.RemoveFromScene(sc.Loader))
            {
                // Auto zostało w scenie: wpis cofamy, żeby nie było dwóch kopii (w scenie i w pliku).
                CompanyStore.Data.Cars.Remove(car); CompanyStore.Save();
                return "The game did not release the car. Nothing changed.";
            }
            CarRentalPlugin.Log.Msg($"[CRC:FLEET] registered #{car.Id} {car.CarId} plate={car.PlateShown} uid={car.CarUid} kind={kind} ({b64.Length} chars)");
            return "";
        }

        /// <summary>Ile aut roboczych zostaje w firmie, gdyby wyciągnąć to auto (vision.md 3: minimum musi zostać).</summary>
        private static int WorkCarsLeftWithout(FleetCar car) => CompanyStore.Data.Cars.Count(c => c.Kind == FleetKind.Work && c.State == FleetState.Available && c.Id != car.Id);

        public static string CanBringToGarage(FleetCar car)
        {
            if (car == null) return "Unknown car.";
            if (car.State != FleetState.Available) return "The car is not in the yard.";
            if (_busy.Contains(car.Id)) return "The car is on its way.";
            if (car.Kind == FleetKind.Work && Simulation.WorkCarOnJob(car.Id)) return "The work car is out with a crew. Wait until it comes back.";
            if (car.Kind == FleetKind.Work && WorkCarsLeftWithout(car) < MinWorkCars && CompanyStore.Data.Cars.Any(c => c.Kind == FleetKind.Rental)) return $"The company needs at least {MinWorkCars} work car to operate.";
            if (NeedsTow(car) && CompanyStore.Data.Balance < Economy.TowCost) return $"No driver can bring the car. A tow truck costs ${Economy.TowCost:N0} and the company account does not have it.";
            return "";
        }

        /// <summary>economy.md 5: kierowca przywozi za darmo, gdy firma działa (Active); inaczej laweta z konta firmy. Etap 4b: auto, które nie odpala, zawsze laweta.</summary>
        public static bool NeedsTow(FleetCar car = null) => !Economy.IsActive || !string.IsNullOrEmpty(car?.Critical);

        /// <summary>Auto z pliku na parking garażu. onDone(komunikat) po zakończeniu: "" = auto w garażu, inaczej nic się nie zmieniło.</summary>
        public static string BringToGarage(int id, Action<string> onDone)
        {
            var car = CompanyStore.FindById(id);
            string why = CanBringToGarage(car);
            if (why != "") return why;
            _busy.Add(id);
            bool tow = NeedsTow(car);
            CarBridge.Spawn(car.SaveData, car.CarUid, (ok, msg) =>
            {
                _busy.Remove(id);
                if (!ok) { CarRentalPlugin.Log.Msg($"[CRC:FLEET] bring #{id} failed: {msg}"); onDone?.Invoke(msg); return; }
                // Laweta płatna dopiero po udanym pojawieniu się auta (CLAUDE.md zasada 3). Saldo sprawdzone przed spawnem; gdy w międzyczasie
                // spadło, opłata i tak schodzi (dług), bo auto już przyjechało.
                if (tow)
                {
                    CompanyStore.Data.Balance -= Economy.TowCost;
                    Economy.Book($"Tow truck: {car.Name} {car.PlateShown}", -Economy.TowCost);
                }
                car.State = FleetState.InGarage;
                if (!CompanyStore.Save()) CarRentalPlugin.Log.Warning($"[CRC:FLEET] bring #{id}: car is in the garage, but company data save failed");
                CarRentalPlugin.Log.Msg($"[CRC:FLEET] #{id} {car.PlateShown} brought to the garage");
                onDone?.Invoke("");
            });
            return "";
        }

        /// <summary>Auto wyciągnięte do garażu wraca do firmy z nowym stanem (po naprawie). Szukane po tablicy, sprawdzane po CarUID.</summary>
        public static string ReturnToFleet(int id)
        {
            var car = CompanyStore.FindById(id);
            if (car == null) return "Unknown car.";
            if (car.State != FleetState.InGarage) return "The car is not in the garage.";
            var cars = CarBridge.SceneCars();
            var byPlate = cars.Where(c => CarBridge.NormalizePlate(c.FrontPlate) == car.Plate || CarBridge.NormalizePlate(c.RearPlate) == car.Plate).ToList();
            var sc = cars.Find(c => c.Uid == car.CarUid);
            if (sc == null)
            {
                if (byPlate.Count > 0) return $"A car with plate {car.PlateShown} is in the garage, but it is not the car from the fleet.";
                return $"Car {car.PlateShown} not found in the garage.";
            }
            if (!sc.OnParking) return "Park the car on the garage parking first.";
            if (!sc.HasFront || !sc.HasRear) return "The car needs license plates on the front and the rear.";
            string f = CarBridge.NormalizePlate(sc.FrontPlate), r = CarBridge.NormalizePlate(sc.RearPlate);
            if (f != r) return $"Front plate ({sc.FrontPlate}) and rear plate ({sc.RearPlate}) do not match.";
            if (f != car.Plate) return $"The plate was changed to {sc.FrontPlate}. Put plate {car.PlateShown} back on the car.";
            string b64 = CarBridge.Capture(sc.Loader, out int mileage, out int year, out int config, out string err);
            if (b64 == null) return err;
            string oldData = car.SaveData;
            var oldLabels = car.Labels; string oldCritical = car.Critical;
            car.SaveData = b64; car.Mileage = mileage; car.Year = year; car.Config = config; car.State = FleetState.Available; car.OnHold = false;
            var cond = CarWear.Analyze(b64); car.Labels = cond.Labels; car.Critical = cond.Critical; car.Known = CarWear.Snapshot(cond, "back from your garage"); car.Dust = cond.Dust;   // po naprawie etykiety od nowa
            if (!CompanyStore.Save()) { car.SaveData = oldData; car.State = FleetState.InGarage; car.Labels = oldLabels; car.Critical = oldCritical; return "Could not save company data. The car stays in the garage."; }
            if (!CarBridge.RemoveFromScene(sc.Loader)) { car.SaveData = oldData; car.State = FleetState.InGarage; car.Labels = oldLabels; car.Critical = oldCritical; CompanyStore.Save(); return "The game did not release the car. Nothing changed."; }
            CarRentalPlugin.Log.Msg($"[CRC:FLEET] #{id} {car.PlateShown} returned to the fleet ({b64.Length} chars)");
            return "";
        }

        /// <summary>Wyrejestrowanie (tylko auto w garażu): auto zostaje zwykłym autem gracza, miejsce na placu się zwalnia.</summary>
        public static string Unregister(int id)
        {
            var car = CompanyStore.FindById(id);
            if (car == null) return "Unknown car.";
            if (car.State != FleetState.InGarage) return "Bring the car to the garage first.";
            CompanyStore.Data.Cars.Remove(car);
            if (!CompanyStore.Save()) { CompanyStore.Data.Cars.Add(car); return "Could not save company data."; }
            CarPhotos.Remove(id);
            CarRentalPlugin.Log.Msg($"[CRC:FLEET] #{id} {car.PlateShown} unregistered");
            return "";
        }

        public static string SwitchKind(int id)
        {
            var car = CompanyStore.FindById(id);
            if (car == null) return "Unknown car.";
            var newKind = car.Kind == FleetKind.Rental ? FleetKind.Work : FleetKind.Rental;
            if (car.State != FleetState.Available && car.State != FleetState.InGarage) return "The car is not in the yard now.";
            if (car.Kind == FleetKind.Work && Simulation.WorkCarOnJob(car.Id)) return "The work car is out with a crew. Wait until it comes back.";
            if (car.Kind == FleetKind.Work && car.State == FleetState.Available && WorkCarsLeftWithout(car) < MinWorkCars && CompanyStore.Data.Cars.Any(c => c.Kind == FleetKind.Rental && c.Id != car.Id)) return $"The company needs at least {MinWorkCars} work car to operate.";
            car.Kind = newKind;
            if (!CompanyStore.Save()) { car.Kind = newKind == FleetKind.Work ? FleetKind.Rental : FleetKind.Work; return "Could not save company data."; }
            CarRentalPlugin.Log.Msg($"[CRC:FLEET] #{id} {car.PlateShown} is now {newKind}");
            return "";
        }

        // ── Cena i Auto enable (vision.md 5) ─────────────────────────────────────
        /// <summary>Cenę zmienia się tylko, gdy auto jest w firmie i nie u klienta (decyzja użytkownika 2026-11-30).</summary>
        public static bool PriceLocked(FleetCar car) => car.State != FleetState.Available && car.State != FleetState.InGarage;
        public static string ChangePrice(int id, int deltaPct)
        {
            var car = CompanyStore.FindById(id);
            if (car == null) return "Unknown car.";
            if (PriceLocked(car)) return "The car is rented. Change the price when it is back.";
            int old = car.PricePct;
            car.PricePct = Math.Max(50, Math.Min(250, car.PricePct + deltaPct));
            if (car.PricePct == old) return deltaPct > 0 ? "This is the highest price." : "This is the lowest price.";
            if (!CompanyStore.Save()) { car.PricePct = old; return "Could not save company data."; }
            return "";
        }

        public static string ToggleAutoEnable(int id)
        {
            var car = CompanyStore.FindById(id);
            if (car == null) return "Unknown car.";
            // Renting (dawniej Auto enable, decyzja użytkownika 2026-11-30): OFF = auto nie jest oferowane klientom (na placu od razu ON HOLD,
            // u klienta: po zwrocie zostaje ON HOLD); ON = wraca do wynajmu od razu.
            car.AutoEnable = !car.AutoEnable;
            if (car.State == FleetState.Available) car.OnHold = !car.AutoEnable;
            if (!CompanyStore.Save()) { car.AutoEnable = !car.AutoEnable; if (car.State == FleetState.Available) car.OnHold = !car.AutoEnable; return "Could not save company data."; }
            return "";
        }
    }
}
