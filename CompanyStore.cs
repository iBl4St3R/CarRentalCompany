// CompanyStore.cs
// Dane firmy osobno dla każdego zapisu gry (vision.md 1, CLAUDE.md zasada 7): plik company.json w kopii roboczej zapisu BlastCoreOS
// (BlastCoreProfileStorage.DataRoot/CarRental). Zapis gry kopiuje go do Saved, wyjście bez zapisu go porzuca (jak auta w scenie, więc oba stany zgodne).
// Dopóki BlastCoreOS nie poda slotu, nie czytamy i nie piszemy: inaczej dane trafiłyby do poprzedniego zapisu.

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace CarRentalCompany
{
    public enum FleetKind { Rental, Work }

    // Stan karty auta (vision.md 3.1). Etap 3: tylko auto w firmie (plik) albo wyciągnięte do garażu (scena).
    // Nowe wartości tylko na końcu (zapis jako liczba w company.json). rentals.md 3: zamówione -> u klienta -> czeka na odbiór -> na placu.
    public enum FleetState { Available, InGarage, WaitingDelivery, Rented, WaitingPickup, Lost }

    public class FleetCar
    {
        public int Id { get; set; }
        public string Plate { get; set; } = "";          // znormalizowana (klucz), CarBridge.NormalizePlate
        public string PlateShown { get; set; } = "";     // jak na tablicy auta
        public ulong CarUid { get; set; }                // odcisk auta (CarStorage.md 1): wykrywa podmianę pod tą samą tablicą
        public string CarId { get; set; } = "";
        public int Config { get; set; }
        public string Name { get; set; } = "";
        public FleetKind Kind { get; set; }
        public FleetState State { get; set; }
        public string SaveData { get; set; } = "";       // CarSaveData z gry (MemoryPack, base64); aktualne tylko w stanie Available
        public int Mileage { get; set; }
        public int Year { get; set; }

        // Etap 4b (rentals.md)
        public int PricePct { get; set; } = 100;        // cena za dobę w % ceny bazowej, krok 5 (vision.md 5)
        public bool AutoEnable { get; set; } = true;    // po powrocie od razu do wynajmu (vision.md 5)
        public bool OnHold { get; set; }                // na placu, ale nie do wynajmu (Auto enable wyłączony przy zwrocie)
        public string Critical { get; set; } = "";      // błąd krytyczny na karcie, np. "WON'T START" (vision.md 8)
        public List<string> Labels { get; set; } = new List<string>();   // "Y:Low engine power", "R:Won't start"
        public RentalInfo Rental { get; set; }          // bieżący wynajem (null = brak)
        public int TimesRented { get; set; }
        public long Earned { get; set; }

        // Etap 4c (rentals.md 10–11)
        public KnownCondition Known { get; set; }       // ostatni znany stan (przy wstawieniu do floty), raport na karcie
        public double Dust { get; set; }                // brud z ostatniego zwrotu: kierowcy myją auto przed dowozem
        public List<string> Insurance { get; set; } = new List<string>();   // włączone polisy (Incidents.Policies Id)
        public long ClaimAmount { get; set; }           // należna wypłata z ubezpieczenia, wypłacana w najbliższym Tick (Incidents.SettleClaims; 0 = brak)
        public string ClaimPolicy { get; set; } = "";
        public bool PoliceTried { get; set; }
        public double InteriorDirt { get; set; }        // brud wnętrza 0..1 (nasz model, gra nie ma brudu wnętrza): kierowcy odkurzają przed dowozem

        // Zużycie (wear.md): ogniska reakcji łańcuchowej, ścieżki części (Parts.Path). Gasną w garażu, gdy część ma co najmniej 70%.
        public List<string> Faults { get; set; } = new List<string>();
    }

    // Stan znany mechanikowi (decyzja użytkownika 2026-11-30): grupy mechaniczne tylko z części obejrzanych w garażu (PartState.Examined),
    // przybliżone; -1 = nikt nie sprawdzał. Karoserię i wnętrze widać zawsze. Stare dane (bez Checked) mają pełną wiedzę.
    public class KnownCondition
    {
        public long AtMin { get; set; }
        public string Source { get; set; } = "";
        public bool Estimated { get; set; }              // nowy model (z obejrzanych części)
        public int CheckedParts { get; set; }
        public int TotalParts { get; set; }
        public int Overall { get; set; }
        public int Engine { get; set; }
        public int Suspension { get; set; }
        public int Tires { get; set; }
        public int Brakes { get; set; }
        public int Exhaust { get; set; }
        public int Body { get; set; }
        public int Interior { get; set; }
    }

    public class RentalInfo
    {
        public string Customer { get; set; } = "";
        public string Avatar { get; set; } = "";
        public Usage Usage { get; set; }
        public int Days { get; set; }
        public long Paid { get; set; }
        public long OrderedMin { get; set; }             // minuta gry zamówienia
        public long DeliveredMin { get; set; } = -1;     // dowóz (koniec oczekiwania klienta)
        public long EndMin { get; set; } = -1;           // koniec wynajmu
        public int WaitMin { get; set; }
        public bool BrokeDown { get; set; }              // awaria w trakcie (rentals.md 4.2)
        public bool GotDirty { get; set; }               // wydane brudne z zewnątrz (mycie wyłączone w Staff)
        public bool GotDirtyInside { get; set; }         // wydane z brudnym wnętrzem (odkurzanie wyłączone)
    }

    public enum JobKind { Delivery, Pickup }

    public class CrewJob
    {
        public int CarId { get; set; }
        public JobKind Kind { get; set; }
        public long CreatedMin { get; set; }
        public long StartMin { get; set; } = -1;         // -1 = w kolejce
        public int OneWayMin { get; set; }
        public int WashMin { get; set; }                 // mycie: przy odbiorze w drodze do bazy, przy dowozie tylko auto wciąż brudne
        public int VacuumMin { get; set; }
        public int FuelMin { get; set; }                 // tankowanie przed dowozem
        public string Crew { get; set; } = "";           // "Chris Young and Julia Reed" (dziennik Staff)
        public string WorkCar { get; set; } = "";
        public int CrewNo { get; set; } = -1;            // która para kierowców (wolna załoga = numer bez aktywnego zlecenia)
        public int WorkCarId { get; set; } = -1;         // auto robocze w drodze: nie da się go wtedy wyciągnąć do garażu
        public bool Arrived { get; set; }                // załoga dojechała do klienta (przekazanie / odbiór wykonane)

        // Dowóz: tankowanie i ewentualne mycie przed dojazdem, klient czeka dłużej. Odbiór: mycie i odkurzanie po odebraniu auta,
        // w drodze do bazy, więc wydłuża tylko powrót załogi (decyzja użytkownika 2026-12-03).
        public long ArriveAt() => StartMin + OneWayMin + (Kind == JobKind.Delivery ? WashMin + VacuumMin + FuelMin : 0);
        public long BackAt() => StartMin + 2L * OneWayMin + WashMin + VacuumMin + FuelMin;
    }

    public class StaffLogEntry { public long Min { get; set; } public string Text { get; set; } = ""; }

    public class WaitSample { public long Min { get; set; } public int Wait { get; set; } }

    public class Review
    {
        public long Min { get; set; }
        public string Customer { get; set; } = "";
        public string Avatar { get; set; } = "";
        public string CarName { get; set; } = "";
        public int CarFleetId { get; set; }
        public string CarId { get; set; } = "";
        public int Config { get; set; }
        public string Plate { get; set; } = "";
        public int Stars { get; set; }
        public string Text { get; set; } = "";
    }

    public class Employee
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string Avatar { get; set; } = "";         // ścieżka względem Resources/avatars (np. "male/123.png")
        public long HiredHour { get; set; }              // godzina gry (GameClock.TotalHours)
    }

    public class LedgerEntry
    {
        public long Hour { get; set; }                   // godzina gry
        public string Text { get; set; } = "";
        public long Amount { get; set; }                 // + wpływ, - wydatek (konto firmy)
    }

    public class CompanyData
    {
        public int Version { get; set; } = 1;
        public string Name { get; set; } = "";
        public bool Founded { get; set; }
        public int YardLevel { get; set; } = 1;          // pojemność placu = 5 * poziom (vision.md 12)
        public int NextCarId { get; set; } = 1;
        public List<FleetCar> Cars { get; set; } = new List<FleetCar>();

        // Etap 4a (economy.md)
        public long Balance { get; set; }                // konto firmy
        public bool Closed { get; set; }                 // zamknięta przez gracza
        public long LastBillingHour { get; set; } = -1;  // godzina gry ostatniego rozliczenia 06:00; -1 = jeszcze nie ustawione
        public int NextEmployeeId { get; set; } = 1;
        public List<Employee> Employees { get; set; } = new List<Employee>();
        public List<LedgerEntry> Ledger { get; set; } = new List<LedgerEntry>();

        // Etap 4b (rentals.md)
        public long LastSimMin { get; set; } = -1;
        public List<CrewJob> Jobs { get; set; } = new List<CrewJob>();
        public List<WaitSample> Waits { get; set; } = new List<WaitSample>();      // ostatnie 7 dni
        public Dictionary<long, int> CrewBusyMinByDay { get; set; } = new Dictionary<long, int>();   // dzień gry -> minuty pracy załóg
        public List<Review> Reviews { get; set; } = new List<Review>();
        public Dictionary<Usage, double> Trend { get; set; } = new Dictionary<Usage, double>();
        public Dictionary<Usage, double> TrendPrev { get; set; } = new Dictionary<Usage, double>();
        public long TrendWeek { get; set; } = -1;
        public Dictionary<Usage, int> MissedToday { get; set; } = new Dictionary<Usage, int>();
        public long MissedDay { get; set; } = -1;
        public int LooksMissedToday { get; set; }        // klienci na uroczystość, którzy odrzucili wolne auto przez wygląd (osobno od "no free car", test 2026-12-03)
        public int WearLevel { get; set; } = 1;          // ustawienie moda: 0 małe, 1 średnie, 2 duże (vision.md 7)
        public int BreakdownLevel { get; set; } = 1;     // 0 mała, 1 średnia, 2 częsta
        public int IncidentLevel { get; set; } = 1;      // ustawienie moda: zdarzenia niezależne od stanu auta 0 Rare (x0,5), 1 Medium, 2 Frequent (x2); Incidents.Roll
        public int RateLevel { get; set; } = 1;          // ustawienie moda: stawki za doby 0 Low (x0,6), 1 Medium, 2 High (x1,5); Usages.BasePrice
        public bool CalendarEvents { get; set; }         // ustawienie moda: zwroty aut w kalendarzu BlastCoreOS (domyślnie wyłączone)
        public double Fame { get; set; } = Marketing.StartFame;   // rozpoznawalność 0–100 (Marketing.cs)
        public List<string> Ads { get; set; } = new List<string>();   // włączone kampanie (Marketing.Campaigns Id)
        public long FoundedMin { get; set; } = -1;
        public bool WashCars { get; set; } = true;       // Staff: myj brudne auta (2026-11-30), od 2026-12-03 po odbiorze od klienta
        public bool VacuumCars { get; set; } = true;     // Staff: odkurzaj wnętrze
        public int TrendLevel { get; set; } = 1;         // ustawienie moda: popyt 0 Low (0,2–0,6), 1 Medium (0,4–1,0), 2 High (0,6–1,6)
        public List<StaffLogEntry> StaffLog { get; set; } = new List<StaffLogEntry>();
    }

    public static class CompanyStore
    {
        public const string FileName = "company.json";
        public static bool Ready { get; private set; }
        public static int Slot { get; private set; } = -1;
        public static CompanyData Data { get; private set; } = new CompanyData();
        private static string _dir;

        private static readonly JsonSerializerOptions Json = new JsonSerializerOptions { WriteIndented = true };

        public static int Capacity => 5 * Math.Max(1, Data.YardLevel);

        /// <summary>Folder zdjęć aut gracza (CarPhotos); null, gdy slot zapisu jeszcze nieznany.</summary>
        public static string PhotosDir => Ready ? Path.Combine(_dir, "photos") : null;

        /// <summary>Wejście do garażu albo wyjście z niego: slot mógł się zmienić, czekamy na BlastCoreOS.</summary>
        public static void Reset() { Ready = false; Data = new CompanyData(); CarPhotos.ClearCache(); }

        /// <summary>Co klatkę w garażu, póki slot nieznany. True raz, gdy BlastCoreOS przygotował kopię roboczą zapisu i dane zostały wczytane.</summary>
        public static bool TryActivate()
        {
            if (Ready) return false;
            try
            {
                if (!BlastCoreOS.BlastCoreProfileStorage.IsReady) return false;
                _dir = Path.Combine(BlastCoreOS.BlastCoreProfileStorage.DataRoot, "CarRental");
                Directory.CreateDirectory(_dir);
                Slot = BlastCoreOS.BlastCoreProfileStorage.Slot;
                Data = Load(Path.Combine(_dir, FileName));
                Ready = true;
                CarRentalPlugin.Log.Msg($"[CRC:SAVE] save slot {Slot}: {_dir} (founded={Data.Founded}, cars={Data.Cars.Count})");
                return true;
            }
            catch (Exception ex) { CarRentalPlugin.Log.Warning($"[CRC:SAVE] save slot folder failed: {ex.Message}"); return false; }
        }

        // Zlecenia załóg po wczytaniu. Zapisy sprzed flagi Arrived: dojazd już rozliczony = Arrived, żeby nie przekazać auta drugi raz.
        // Auto w Waiting bez zlecenia (zgubione przy pominiętym skoku czasu, test 2026-12-03) dostaje nowe zlecenie, inaczej gracz
        // widzi kartę "czeka na odbiór" bez końca i nie może auta wyciągnąć.
        private static void RepairJobs(CompanyData d)
        {
            foreach (var j in d.Jobs)
                if (j.StartMin >= 0 && !j.Arrived && j.ArriveAt() <= d.LastSimMin) j.Arrived = true;
            long at = Math.Max(0, d.LastSimMin);
            foreach (var c in d.Cars.Where(c => c.State == FleetState.WaitingPickup || c.State == FleetState.WaitingDelivery))
            {
                if (d.Jobs.Any(j => j.CarId == c.Id)) continue;
                if (c.Rental == null) { CarRentalPlugin.Log.Warning($"[CRC:SIM] #{c.Id} {c.PlateShown} was {c.State} without rental, set Available"); c.State = FleetState.Available; continue; }
                var kind = c.State == FleetState.WaitingPickup ? JobKind.Pickup : JobKind.Delivery;
                // Dowóz: czas oczekiwania liczony od naprawy, nie od zamówienia sprzed tygodni (statystyka i opinia).
                if (kind == JobKind.Delivery) c.Rental.OrderedMin = Math.Max(c.Rental.OrderedMin, at);
                d.Jobs.Add(new CrewJob { CarId = c.Id, Kind = kind, CreatedMin = at });
                CarRentalPlugin.Log.Warning($"[CRC:SIM] #{c.Id} {c.PlateShown} {c.State} had no crew job, added {kind} job");
            }
        }

        private static CompanyData Load(string path)
        {
            if (!File.Exists(path)) return new CompanyData();
            try
            {
                var d = JsonSerializer.Deserialize<CompanyData>(File.ReadAllText(path), Json) ?? new CompanyData();
                d.Cars ??= new List<FleetCar>();
                d.Employees ??= new List<Employee>();
                d.Ledger ??= new List<LedgerEntry>();
                d.Jobs ??= new List<CrewJob>(); d.Waits ??= new List<WaitSample>(); d.Reviews ??= new List<Review>();
                d.Ads ??= new List<string>();
                d.StaffLog ??= new List<StaffLogEntry>();
                foreach (var c in d.Cars) { c.Labels?.RemoveAll(l => l.Contains("Very dirty")); c.Insurance ??= new List<string>(); if (!c.Insurance.Contains("basic")) c.Insurance.Insert(0, "basic"); c.OnHold = !c.AutoEnable && c.State == FleetState.Available; }
                d.CrewBusyMinByDay ??= new Dictionary<long, int>(); d.Trend ??= new Dictionary<Usage, double>(); d.TrendPrev ??= new Dictionary<Usage, double>(); d.MissedToday ??= new Dictionary<Usage, int>();
                foreach (var c in d.Cars) { c.Labels ??= new List<string>(); c.Faults ??= new List<string>(); c.Critical ??= ""; c.Insurance ??= new List<string>(); c.ClaimPolicy ??= ""; if (c.PricePct <= 0) c.PricePct = 100; }
                RepairJobs(d);
                return d;
            }
            catch (Exception ex)
            {
                // Uszkodzony plik nie może zniknąć: kopia obok, firma startuje pusta, gracz widzi w logu powód.
                string bad = path + ".broken_" + DateTime.Now.ToString("yyyyMMdd_HHmmss");
                try { File.Copy(path, bad, true); } catch { }
                CarRentalPlugin.Log.Warning($"[CRC:SAVE] {path} unreadable ({ex.Message}), copy kept at {bad}");
                return new CompanyData();
            }
        }

        /// <summary>Zapis od razu po każdej zmianie (plik tymczasowy, potem podmiana). False = zapis się nie udał (akcja musi się cofnąć).</summary>
        public static bool Save()
        {
            if (!Ready) { CarRentalPlugin.Log.Warning("[CRC:SAVE] save skipped: save slot not ready"); return false; }
            try
            {
                string path = Path.Combine(_dir, FileName), tmp = path + ".tmp";
                File.WriteAllText(tmp, JsonSerializer.Serialize(Data, Json));
                if (File.Exists(path)) File.Replace(tmp, path, null); else File.Move(tmp, path);
                return true;
            }
            catch (Exception ex) { CarRentalPlugin.Log.Warning($"[CRC:SAVE] save failed: {ex.Message}"); return false; }
        }

        /// <summary>Podmiana całych danych (likwidacja firmy, cofnięcie przy błędzie zapisu).</summary>
        public static void Replace(CompanyData d) => Data = d ?? new CompanyData();

        public static FleetCar FindById(int id) => Data.Cars.Find(c => c.Id == id);
        public static FleetCar FindByPlate(string plate) => Data.Cars.Find(c => c.Plate == plate);
        public static FleetCar FindByUid(ulong uid) => Data.Cars.Find(c => c.CarUid == uid);
    }
}
