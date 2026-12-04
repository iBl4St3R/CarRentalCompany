// Simulation.cs
// Etap 4b (Docs/Design/rentals.md): klienci co godzinę 07:00–21:00, zapłata z góry, kolejka zleceń załóg (dowóz i odbiór, 07:00–22:00),
// czas oczekiwania klienta, zwrot ze zużyciem i awarią (CarWear), etykiety, opinie, reputacja, trendy tygodniowe, utraceni klienci.
// Liczone krokami po 10 min gry od ostatniego przeliczenia: sen i przewijanie czasu dają te same zdarzenia co zwykła gra.

using System;
using System.Collections.Generic;
using System.Linq;

namespace CarRentalCompany
{
    public static class Simulation
    {
        public const double BaseRentChancePerHour = 0.06;   // na wolne auto, przy trendzie 1, reputacji 1 i cenie bazowej
        public const double BaseMissedChancePerHour = 0.05; // klient na zastosowanie bez wolnego auta
        public const int WorkFrom = 7, WorkTo = 22, OrdersFrom = 7, OrdersTo = 21;
        public const long FuelPerDay = 25;
        private const int Step = 10;
        private static bool _pending;
        private static int _backTicks;   // ile kolejnych sekund zegar gry pokazuje czas sprzed ostatniego rozliczenia
        private static float _lastSave;

        /// <summary>Zaległy zapis symulacji (co 3 s albo przy wyjściu z garażu).</summary>
        public static void Flush()
        {
            if (!_pending) return;
            _pending = false;
            _lastSave = UnityEngine.Time.realtimeSinceStartup;
            CompanyStore.Save();
        }

        private static readonly Random Rnd = new Random();
        private static CompanyData D => CompanyStore.Data;


        // ── Pętla ───────────────────────────────────────────────────────
        /// <summary>Co sekundę w garażu. True = coś się zmieniło (zapisano).</summary>
        public static bool Tick()
        {
            if (!CompanyStore.Ready || !D.Founded) return false;
            long now = GameClock.TotalMinutes;
            if (now < 0) return false;
            if (D.LastSimMin < 0) { D.LastSimMin = now; EnsureTrend(now); CompanyStore.Save(); return false; }
            // Czas gry wcześniej niż ostatnie rozliczenie. Tuż po wczytaniu zapisu zegar gry przez chwilę pokazuje dawny dzień
            // (test 2026-12-03: dzień 4 zamiast 96). Natychmiastowe cofnięcie przeliczało potem ok. 40 dni fikcyjnych wynajmów,
            // wypadków i wpłat (BACKLOG 11). Cofamy się dopiero, gdy wcześniejszy czas utrzymuje się 30 s.
            if (now < D.LastSimMin)
            {
                if (_backTicks++ == 0) CarRentalPlugin.Log.Warning($"[CRC:SIM] game time {GameClock.FormatMin(now)} is before last simulated {GameClock.FormatMin(D.LastSimMin)}, waiting");
                if (_backTicks < 30) return false;
                CarRentalPlugin.Log.Warning($"[CRC:SIM] game time stays before last simulated, reset to {GameClock.FormatMin(now)}");
                _backTicks = 0; D.LastSimMin = now; EnsureTrend(now); CompanyStore.Save(); return false;
            }
            if (_backTicks > 0) { CarRentalPlugin.Log.Msg($"[CRC:SIM] game time back to normal after {_backTicks} s: {GameClock.FormatMin(now)}"); _backTicks = 0; }
            if (now - D.LastSimMin < Step) return false;
            bool dirty = false;
            int guard = 0;
            while (D.LastSimMin + Step <= now && guard++ < 6000)
            {
                long from = D.LastSimMin, to = from + Step;
                dirty |= ProcessStep(from, to);
                D.LastSimMin = to;
            }
            if (guard >= 6000) { CarRentalPlugin.Log.Warning($"[CRC:SIM] time jump too long, skipped to {GameClock.FormatMin(now)}"); D.LastSimMin = now; }
            // Ubezpieczenie wypłacane od razu po zdarzeniu (decyzja użytkownika 2026-12-03), też zaległe wypłaty ze starych zapisów.
            if (Incidents.SettleClaims()) dirty = true;
            // Zapis najwyżej co 3 s (plik ma dane wszystkich aut); Flush przy wyjściu z garażu.
            if (dirty) _pending = true;
            if (_pending && UnityEngine.Time.realtimeSinceStartup - _lastSave >= 3f) Flush();
            return dirty;
        }

        private static bool ProcessStep(long from, long to)
        {
            // Rozliczenie 06:00 w swoim kroku, nie przed wszystkimi zdarzeniami przewiniętego okresu (historia Finance po kolei).
            bool dirty = Economy.TickBilling(to / 60);
            dirty |= EnsureTrend(to);
            long day = to / 1440;
            if (D.MissedDay != day) { D.MissedDay = day; D.MissedToday.Clear(); D.LooksMissedToday = 0; dirty = true; }

            // Pełna godzina w tym kroku: zamówienia klientów.
            for (long m = from + 1; m <= to; m++)
                if (m % 60 == 0) { int hod = (int)((m / 60) % 24); if (hod >= OrdersFrom && hod < OrdersTo && Economy.IsActive) dirty |= Arrivals(m); }

            // Koniec wynajmu: auto czeka na odbiór.
            foreach (var car in D.Cars.Where(c => c.State == FleetState.Rented && c.Rental != null && c.Rental.EndMin >= 0 && c.Rental.EndMin <= to).ToList())
            {
                car.State = FleetState.WaitingPickup;
                D.Jobs.Add(new CrewJob { CarId = car.Id, Kind = JobKind.Pickup, CreatedMin = car.Rental.EndMin });
                dirty = true;
            }

            // Załogi: dojazd do klienta (z tankowaniem, myciem, odkurzaniem przy dowozie) i powrót.
            foreach (var job in D.Jobs.Where(j => j.StartMin >= 0).ToList())
            {
                int extra = job.WashMin + job.VacuumMin + job.FuelMin;
                long arrive = job.ArriveAt(), back = job.BackAt();
                // Flaga zamiast "arrive > from": po pominięciu długiego skoku czasu dojazd z przeszłości też musi się wykonać,
                // inaczej zlecenie znikało bez przekazania auta i karta wisiała w Waiting (test 2026-12-03, WB7XM75).
                if (!job.Arrived && arrive <= to) { OnArrive(job, Math.Max(arrive, from)); job.Arrived = true; dirty = true; }
                if (back <= to)
                {
                    long d = job.StartMin / 1440;
                    D.CrewBusyMinByDay.TryGetValue(d, out int busy); D.CrewBusyMinByDay[d] = busy + 2 * job.OneWayMin + extra;
                    var car = CompanyStore.FindById(job.CarId);
                    if (job.Kind == JobKind.Pickup) CleanAfterPickup(job, car);
                    StaffLog(back,job.Kind == JobKind.Delivery ? $"{job.Crew} came back to the office in {job.WorkCar}." : $"{job.Crew} brought {CarText(car)} back to the yard.");
                    WearWorkCar();
                    D.Jobs.Remove(job);
                    dirty = true;
                }
            }
            dirty |= Dispatch(to);
            Trim(to);
            return dirty;
        }

        // ── Klienci (rentals.md 2) ────────────────────────────────────────────
        private static bool Arrivals(long min)
        {
            bool dirty = false;
            double rep = ReputationMult;
            var free = D.Cars.Where(c => c.Kind == FleetKind.Rental && c.State == FleetState.Available && !c.OnHold && string.IsNullOrEmpty(c.Critical)).ToList();
            foreach (var car in free)
            {
                var uses = Usages.Of(car.CarId);
                double trend = uses.Average(u => TrendOf(u));
                double p = BaseRentChancePerHour * trend * rep * Marketing.FameMult * PriceMult(car) * LabelMult(car);
                if (Rnd.NextDouble() >= p) continue;
                var u = PickUsage(uses);
                // rentals.md 2.4: na uroczystość tylko auto w dobrym stanie wyglądu (próg 0,8, decyzja użytkownika 2026-12-03, wcześniej 0,9). Liczone osobno: auto było wolne, gracz musi wiedzieć,
                // że to wygląd, a nie brak auta (test użytkownika 2026-12-03: "missed" przy stojących autach).
                if (u == Usage.Ceremony && CarWear.Analyze(car.SaveData).Visual < 0.8) { D.LooksMissedToday++; dirty = true; continue; }
                Rent(car, u, min);
                dirty = true;
            }
            // Klienci, dla których nie było wolnego auta (podpowiedź dla gracza: jakich aut brakuje).
            var stillFree = D.Cars.Where(c => c.Kind == FleetKind.Rental && c.State == FleetState.Available && !c.OnHold && string.IsNullOrEmpty(c.Critical)).ToList();
            foreach (var u in Usages.All)
                if (!stillFree.Any(c => Usages.Of(c.CarId).Contains(u)) && Rnd.NextDouble() < BaseMissedChancePerHour * TrendOf(u) * rep * Marketing.FameMult) { Missed(u); dirty = true; }
            return dirty;
        }

        private static void Missed(Usage u) { D.MissedToday.TryGetValue(u, out int n); D.MissedToday[u] = n + 1; }

        private static Usage PickUsage(Usage[] uses)
        {
            double sum = uses.Sum(u => TrendOf(u)), r = Rnd.NextDouble() * sum;
            foreach (var u in uses) { r -= TrendOf(u); if (r <= 0) return u; }
            return uses[uses.Length - 1];
        }

        public static long PricePerDay(FleetCar car) => Math.Max(1, Usages.BasePrice(car.CarId, car.Config) * car.PricePct / 100);
        private static double PriceMult(FleetCar car) => Math.Max(0.15, Math.Min(2.5, Math.Pow(100.0 / Math.Max(50, car.PricePct), 1.5)));
        private static double LabelMult(FleetCar car)
        {
            int red = car.Labels.Count(l => l.StartsWith("R:")), yellow = car.Labels.Count(l => l.StartsWith("Y:"));
            return Math.Max(0.2, 1 - 0.25 * red - 0.08 * yellow);
        }

        private static void Rent(FleetCar car, Usage u, long min)
        {
            var (name, avatar) = Staff.RandomPerson();
            int days = Usages.RandomDays(u, Rnd);
            long paid = PricePerDay(car) * days;
            car.Rental = new RentalInfo { Customer = name, Avatar = avatar, Usage = u, Days = days, Paid = paid, OrderedMin = min };
            car.State = FleetState.WaitingDelivery;
            car.TimesRented++; car.Earned += paid;
            D.Balance += paid;
            Economy.Book($"Rental: {car.Name} {car.PlateShown}, {days} day(s), {name}", paid);
            D.Jobs.Add(new CrewJob { CarId = car.Id, Kind = JobKind.Delivery, CreatedMin = min });
            CarRentalPlugin.Log.Msg($"[CRC:SIM] {GameClock.FormatMin(min)} rented #{car.Id} {car.PlateShown} to {name}: {Usages.Name(u)}, {days} d, paid {paid}");
        }

        // ── Załogi (rentals.md 1) ─────────────────────────────────────────────
        public static int Crews => Math.Min(Economy.Drivers / 2, Economy.WorkCarsReady);
        public static int CrewsBusy => D.Jobs.Count(j => j.StartMin >= 0);

        private static bool Dispatch(long now)
        {
            bool dirty = false;
            // vision.md 1 (decyzja użytkownika): bez załóg trwające wynajmy i tak się kończą. Klient sam oddaje auto na koniec wynajmu,
            // a zamówione auto odbiera sam po 2 h czekania (z oczekiwaniem w statystyce i opinii).
            if (Crews == 0)
            {
                foreach (var job in D.Jobs.Where(j => j.StartMin < 0 && j.CreatedMin <= now && (j.Kind == JobKind.Pickup || now - j.CreatedMin >= 120)).ToList())
                {
                    var c = CompanyStore.FindById(job.CarId);
                    StaffLog(now, job.Kind == JobKind.Pickup ? $"No drivers: {c?.Rental?.Customer} brought {CarText(c)} back alone." : $"No drivers: {c?.Rental?.Customer} picked up {CarText(c)} at the office.");
                    OnArrive(job, now);
                    D.Jobs.Remove(job);
                    dirty = true;
                }
                return dirty;
            }
            int hod = (int)((now / 60) % 24);
            if (hod < WorkFrom || hod >= WorkTo) return dirty;
            int free = Crews - CrewsBusy;
            foreach (var job in D.Jobs.Where(j => j.StartMin < 0 && j.CreatedMin <= now).OrderBy(j => j.CreatedMin).ToList())
            {
                if (free <= 0) break;
                // Wolna załoga wybierana przed oznaczeniem zlecenia jako aktywne (wcześniej numer liczony po starcie wskazywał
                // nieistniejącą parę: w dzienniku "Driver and Driver", test użytkownika 2026-11-30).
                var (crewNo, crew, workId, workCar) = CrewFor();
                job.StartMin = now;
                job.OneWayMin = Rnd.Next(15, 46);
                job.CrewNo = crewNo; job.Crew = crew; job.WorkCarId = workId; job.WorkCar = workCar;
                var car = CompanyStore.FindById(job.CarId);
                string who = car?.Rental?.Customer ?? "the customer";
                if (job.Kind == JobKind.Delivery && car != null)
                {
                    // Przy dowozie zawsze tankowanie. Mycie i odkurzanie robi załoga po odbiorze od poprzedniego klienta (CleanAfterPickup);
                    // tu tylko auto, które wciąż jest brudne (klient oddał je sam bez załogi, opcja była wyłączona, auto wróciło z garażu).
                    job.FuelMin = Rnd.Next(5, 11);
                    job.WashMin = D.WashCars && car.Dust > 0.3 ? Rnd.Next(20, 36) : 0;
                    job.VacuumMin = D.VacuumCars && car.InteriorDirt > 0.3 ? Rnd.Next(10, 21) : 0;
                    var extras = new List<string> { "filled the tank" };
                    if (job.WashMin > 0) extras.Add("washed it at the car wash");
                    if (job.VacuumMin > 0) extras.Add("vacuumed the interior");
                    StaffLog(now, $"{crew} took {CarText(car)} for {who} ({string.Join(", ", extras)}), {workCar} follows.");
                }
                else StaffLog(now, $"{crew} drove {workCar} to pick up {CarText(car)} from {who}.");
                free--;
                dirty = true;
            }
            return dirty;
        }

        /// <summary>Auta robocze w drodze z załogą (nie można ich wtedy wyciągnąć do garażu, decyzja użytkownika 2026-11-30).</summary>
        public static bool WorkCarOnJob(int carId) => D.Jobs.Any(j => j.StartMin >= 0 && j.WorkCarId == carId);

        // Pierwsza wolna para kierowców (numer bez aktywnego zlecenia) i pierwsze wolne sprawne auto robocze, do dziennika Staff.
        private static (int no, string crew, int workId, string workCar) CrewFor()
        {
            var active = D.Jobs.Where(j => j.StartMin >= 0).ToList();
            int i = 0; while (active.Any(j => j.CrewNo == i)) i++;
            var emps = D.Employees;
            string a = emps.Count > 2 * i ? emps[2 * i].Name : "Driver", b = emps.Count > 2 * i + 1 ? emps[2 * i + 1].Name : "Driver";
            var wc = D.Cars.FirstOrDefault(c => c.Kind == FleetKind.Work && c.State == FleetState.Available && string.IsNullOrEmpty(c.Critical) && !active.Any(j => j.WorkCarId == c.Id));
            return (i, $"{a} and {b}", wc?.Id ?? -1, wc != null ? CarText(wc) : "a work car");
        }

        private static string CarText(FleetCar car) => car == null ? "the car" : $"{car.Name} [{car.PlateShown}]";

        public const int MaxStaffLog = 200;
        private static void StaffLog(long min, string text)
        {
            D.StaffLog.Add(new StaffLogEntry { Min = min, Text = text });
            if (D.StaffLog.Count > MaxStaffLog) D.StaffLog.RemoveRange(0, D.StaffLog.Count - MaxStaffLog);
        }

        private static void OnArrive(CrewJob job, long at)
        {
            var car = CompanyStore.FindById(job.CarId);
            if (car?.Rental == null) return;
            if (job.Kind == JobKind.Delivery)
            {
                var r = car.Rental;
                if (job.WashMin > 0) { car.SaveData = CarWear.Wash(car.SaveData); car.Dust = 0; }
                else if (car.Dust > 0.3) r.GotDirty = true;
                if (job.VacuumMin > 0) car.InteriorDirt = 0;
                else if (car.InteriorDirt > 0.3) r.GotDirtyInside = true;
                r.DeliveredMin = at;
                r.WaitMin = (int)Math.Max(0, at - r.OrderedMin);
                r.EndMin = at + r.Days * 1440L;
                car.State = FleetState.Rented;
                D.Waits.Add(new WaitSample { Min = at, Wait = r.WaitMin });
                if (!string.IsNullOrEmpty(job.Crew)) StaffLog(at, $"{job.Crew} handed {CarText(car)} to {r.Customer} (waited {GameClock.Duration(r.WaitMin)}).");
                CarRentalPlugin.Log.Msg($"[CRC:SIM] {GameClock.FormatMin(at)} delivered #{car.Id} to {r.Customer}, waited {r.WaitMin} min");
            }
            else
            {
                string customer = car.Rental.Customer;
                ReturnCar(car, at);
                if (string.IsNullOrEmpty(job.Crew)) return;
                // Sprzątanie w drodze do bazy: klient nie czeka, dłużej zajęta jest tylko załoga. Auto skradzione / utopione nie wraca.
                bool back = car.State == FleetState.Available;
                job.WashMin = back && D.WashCars && car.Dust > 0.3 ? Rnd.Next(20, 36) : 0;
                job.VacuumMin = back && D.VacuumCars && car.InteriorDirt > 0.3 ? Rnd.Next(10, 21) : 0;
                var extras = new List<string>();
                if (job.WashMin > 0) extras.Add("will wash it at the car wash");
                if (job.VacuumMin > 0) extras.Add("will vacuum the interior");
                StaffLog(at, $"{job.Crew} picked up {CarText(car)} from {customer}{(extras.Count > 0 ? " and " + string.Join(" and ", extras) : "")}.");
            }
        }

        // Koniec odbioru: auto czyste na placu. Jeśli w międzyczasie wyjechało już do nowego klienta z inną załogą,
        // zostawiamy je: tamten dowóz sam umył brudne auto.
        private static void CleanAfterPickup(CrewJob job, FleetCar car)
        {
            if (car == null || (job.WashMin == 0 && job.VacuumMin == 0)) return;
            if (car.State != FleetState.Available && car.State != FleetState.WaitingDelivery) return;
            if (D.Jobs.Any(j => j != job && j.CarId == car.Id && j.Kind == JobKind.Delivery && j.StartMin >= 0)) return;
            if (job.WashMin > 0) { car.SaveData = CarWear.Wash(car.SaveData); car.Dust = 0; }
            if (job.VacuumMin > 0) car.InteriorDirt = 0;
            CarRentalPlugin.Log.Msg($"[CRC:SIM] #{car.Id} {car.PlateShown} cleaned after pickup: wash {job.WashMin} min, vacuum {job.VacuumMin} min");
        }

        // ── Zwrot: zużycie, etykiety, opinia (rentals.md 3–6) ────────────────────────
        private static void ReturnCar(FleetCar car, long at)
        {
            var r = car.Rental;
            var before = new List<string>(car.Labels);
            long fuel = FuelPerDay * r.Days;
            D.Balance -= fuel;
            Economy.Book($"Fuel: {car.Name} {car.PlateShown}, {r.Days} day(s)", -fuel);

            // Zdarzenie w czasie wynajmu (Incidents, vision.md 8–9). Kradzież i utonięcie: auto nie wraca.
            var kind = Incidents.Roll(car, r, Rnd, out double fireRisk);
            string incidentText = kind == Incidents.Kind.None ? "" : Incidents.Apply(car, r, kind, Rnd);
            if (kind == Incidents.Kind.Theft || kind == Incidents.Kind.Drowning)
            {
                AddReview(car, r, before, at, incidentText, kind == Incidents.Kind.Theft ? 3 : 2);
                car.Rental = null;
                CarRentalPlugin.Log.Msg($"[CRC:SIM] {GameClock.FormatMin(at)} #{car.Id} {car.PlateShown} lost: {car.Critical}");
                return;
            }

            string breakdown = "";
            var wearLog = new List<string>();
            if (kind != Incidents.Kind.Fire)
            {
                string data = CarWear.ApplyRental(car.SaveData, car, r.Usage, r.Days, Incidents.Breakdown, Rnd, wearLog, out breakdown);
                if (data != null) car.SaveData = data;
            }
            var cond = CarWear.Analyze(car.SaveData);
            car.Labels = WearLabels(car, cond, wearLog);
            CarRentalPlugin.Log.Msg($"[CRC:WEAR] #{car.Id} {car.PlateShown} after {r.Days} d {Usages.Name(r.Usage)}: {WearSummary(car)} | {string.Join("; ", wearLog)} | faults [{string.Join(", ", car.Faults)}] | fire risk x{1 + fireRisk:0.0}");
            car.Critical = kind == Incidents.Kind.Fire ? "BURNED" : cond.Critical;
            car.Dust = cond.Dust;
            double inDirt = r.Usage switch { Usage.Offroad => 0.30, Usage.Cargo => 0.25, Usage.Tourism => 0.15, Usage.Ceremony => 0.08, _ => 0.12 };
            car.InteriorDirt = Math.Min(1, car.InteriorDirt + inDirt * r.Days * (0.7 + Rnd.NextDouble() * 0.6));
            try { var sd = CarBridge.Deserialize(car.SaveData); if (sd?.CarInfoData != null) car.Mileage = (int)Math.Min(int.MaxValue, sd.CarInfoData.Mileage); } catch { }
            r.BrokeDown = breakdown != "";
            int stars = kind == Incidents.Kind.Fire ? 2 : kind == Incidents.Kind.Crash ? 3 : 0;
            AddReview(car, r, before, at, incidentText, stars);
            car.Rental = null;
            car.State = FleetState.Available;
            car.OnHold = !car.AutoEnable;
            CarRentalPlugin.Log.Msg($"[CRC:SIM] {GameClock.FormatMin(at)} returned #{car.Id} {car.PlateShown}: labels [{string.Join(", ", car.Labels)}]{(r.BrokeDown ? " BREAKDOWN" : "")}{(kind != Incidents.Kind.None ? " " + kind.ToString().ToUpperInvariant() : "")}{(car.OnHold ? " on hold" : "")}");
        }

        private static int Clamp(int level) => Math.Max(0, Math.Min(2, level));

        /// <summary>Etykiety po zwrocie: widoczne od razu i wygląd liczone od nowa z danych auta, zgłoszenia klientów o mechanice zostają do garażu i dochodzą nowe (wear.md 6).</summary>
        public static List<string> WearLabels(FleetCar car, CarCondition cond, List<string> log)
        {
            var labels = new List<string>(cond.Labels);
            try
            {
                var sd = CarBridge.Deserialize(car.SaveData);
                if (sd != null) labels.AddRange(WearChain.Complaints(sd, car.Labels, Rnd, log));
            }
            catch (Exception ex) { CarRentalPlugin.Log.Warning($"[CRC:WEAR] complaints #{car.Id}: {ex.Message}"); labels.AddRange(car.Labels.Where(WearChain.IsComplaint)); }
            return labels.Distinct().ToList();
        }

        private static string WearSummary(FleetCar car)
        {
            try { var sd = CarBridge.Deserialize(car.SaveData); return sd == null ? "?" : WearChain.Summary(sd); } catch { return "?"; }
        }

        // incidentText != "": opinia o zdarzeniu z oceną fixedStars (klient nie zawsze winny, ale zadowolony nie jest).
        private static void AddReview(FleetCar car, RentalInfo r, List<string> labelsAtStart, long at, string incidentText = "", int fixedStars = 0)
        {
            double stars = 5;
            string text;
            int red = labelsAtStart.Count(l => l.StartsWith("R:")), yellow = labelsAtStart.Count(l => l.StartsWith("Y:"));
            if (incidentText != "") { stars = fixedStars; text = incidentText; }
            else if (r.BrokeDown) { stars = 1; text = "The car broke down and I had to call for help. Never again."; }
            else
            {
                var bad = new List<string>();
                if (r.WaitMin > 150) { stars -= 2; bad.Add("I waited for hours for my car."); }
                else if (r.WaitMin > 60) { stars -= 1; bad.Add("The car came late."); }
                if (r.GotDirty) { stars -= 1; bad.Add("The car was dirty."); }
                if (r.GotDirtyInside) { stars -= 1; bad.Add("The inside was dirty."); }
                stars -= Math.Min(2, red) + Math.Min(1.0, yellow * 0.5);
                var worst = labelsAtStart.FirstOrDefault(l => l.StartsWith("R:")) ?? labelsAtStart.FirstOrDefault(l => l.StartsWith("Y:"));
                if (worst != null) bad.Add($"{worst.Substring(2)}.");
                if (r.Usage == Usage.Ceremony && CarWear.Analyze(car.SaveData).Visual < 0.9) { stars -= 1; bad.Add("Not good enough for our event."); }
                if (bad.Count == 0) text = r.WaitMin <= 30 ? "Fast delivery and a great car. Recommended!" : "Good car, everything was fine.";
                else text = string.Join(" ", bad.Take(2));
            }
            int s = (int)Math.Round(Math.Max(1, Math.Min(5, stars)));
            D.Reviews.Add(new Review { Min = at, Customer = r.Customer, Avatar = r.Avatar, CarName = car.Name, CarFleetId = car.Id, CarId = car.CarId, Config = car.Config, Plate = car.PlateShown, Stars = s, Text = text });
            Marketing.OnReview(s);
            if (D.Reviews.Count > 60) D.Reviews.RemoveRange(0, D.Reviews.Count - 60);
        }

        private static void WearWorkCar()
        {
            var work = D.Cars.Where(c => c.Kind == FleetKind.Work && c.State == FleetState.Available && string.IsNullOrEmpty(c.Critical)).ToList();
            if (work.Count == 0) return;
            var car = work[Rnd.Next(work.Count)];
            car.SaveData = CarWear.ApplyWorkJob(car.SaveData, Rnd);
        }

        // ── Reputacja i trendy (rentals.md 6–7) ─────────────────────────────────
        public static double Rating => D.Reviews.Count == 0 ? 0 : D.Reviews.Skip(Math.Max(0, D.Reviews.Count - 20)).Average(r => r.Stars);
        public static double ReputationMult => D.Reviews.Count == 0 ? 1.0 : 0.5 + (Rating - 1) / 4.0 * 0.8;

        public static (double lo, double hi) TrendRange => D.TrendLevel switch { 0 => (0.2, 0.6), 2 => (0.6, 1.6), _ => (0.4, 1.0) };
        public static double TrendOf(Usage u) => D.Trend.TryGetValue(u, out var t) ? t : 0.7;

        /// <summary>Zmiana ustawienia popytu: trendy od razu losowane w nowym zakresie.</summary>
        public static void ResetTrends() { D.Trend.Clear(); D.TrendWeek = -1; EnsureTrend(Math.Max(0, D.LastSimMin)); }

        private static bool EnsureTrend(long min)
        {
            long week = min / 1440 / 7;
            var (rlo, rhi) = TrendRange;
            if (week == D.TrendWeek && D.Trend.Count == Usages.All.Length && D.Trend.Values.All(v => v >= rlo && v <= rhi)) return false;
            D.TrendPrev = new Dictionary<Usage, double>(D.Trend);
            foreach (var u in Usages.All)
            {
                // Ustawienie popytu (decyzja użytkownika 2026-11-30): Low 0,2–0,6, Medium 0,4–1,0 (średnio ok. 0,7), High 0,6–1,6.
                var (lo, hi) = TrendRange;
                double old = Math.Max(lo, Math.Min(hi, D.Trend.TryGetValue(u, out var t) ? t : (lo + hi) / 2)), rnd = lo + Rnd.NextDouble() * (hi - lo);
                D.Trend[u] = Math.Round(Math.Max(lo, Math.Min(hi, 0.5 * old + 0.5 * rnd)), 2);
            }
            D.TrendWeek = week;
            CarRentalPlugin.Log.Msg($"[CRC:SIM] week {week + 1} trends: {string.Join(", ", D.Trend.Select(kv => $"{kv.Key} {kv.Value:0.00}"))}");
            return true;
        }

        // ── Statystyki dla gracza (rentals.md 1.1) ──────────────────────────────
        public static double AvgWait7d(long now) { var w = D.Waits.Where(s => s.Min > now - 7 * 1440).ToList(); return w.Count == 0 ? -1 : w.Average(s => s.Wait); }
        public static int LongestWaitToday(long now) { long day = now / 1440; var w = D.Waits.Where(s => s.Min / 1440 == day).ToList(); return w.Count == 0 ? -1 : w.Max(s => s.Wait); }
        public static int Workload3d(long now)
        {
            long day = now / 1440;
            int busy = 0;
            for (long d = day - 2; d <= day; d++) if (D.CrewBusyMinByDay.TryGetValue(d, out int b)) busy += b;
            double capacity = Math.Max(1, Crews) * (WorkTo - WorkFrom) * 60.0 * 3;
            return (int)Math.Round(100.0 * busy / capacity);
        }

        private static void Trim(long now)
        {
            D.Waits.RemoveAll(s => s.Min < now - 8 * 1440);
            foreach (var k in D.CrewBusyMinByDay.Keys.Where(k => k < now / 1440 - 4).ToList()) D.CrewBusyMinByDay.Remove(k);
        }
    }
}
