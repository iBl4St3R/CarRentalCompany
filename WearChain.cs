// WearChain.cs
// Zużycie aut we flocie: reakcja łańcuchowa (Docs/Design/wear.md). Klasa i układ każdej części z nazwy, potem z danych sklepu gry, potem domyślnie,
// więc działa też dla części z pełnej gry, których jeszcze nie znamy. Liczby = Medium; Low / High to mnożniki (wear.md 10).

using System;
using System.Collections.Generic;
using System.Linq;
using Il2CppCMS.SaveSystem.Containers.Car;

namespace CarRentalCompany
{
    public static class WearChain
    {
        public enum Cls { Consumable, Normal, Durable, VeryDurable }
        public enum Sys { Engine, Gearbox, FrontSusp, RearSusp, Tires, Rims, Brakes, Exhaust, Electric, Fuel, Cooling, Other }

        public struct PartInfo { public Cls Cls; public Sys Sys; }

        private const double Full = 65535.0;

        // ── Rozpoznanie części (wear.md 3) ──────────────────────────────────────
        // Kolejność ma znaczenie: pierwsze trafienie wygrywa (obudowa_filtra przed filtr, tarcza_sprzegla przed tarcza, tlok_2_pierscienie przed tlok).
        private static readonly (Cls cls, string[] keys)[] NameTable =
        {
            (Cls.VeryDurable, new[] { "korek", "bagnet", "_cap", "klips", "zaslepka", "oslona", "obudowa", "raczka" }),
            (Cls.Consumable, new[] { "klocki", "szczek" }),
            (Cls.Normal, new[] { "sprzegl", "docisk", "lozyskodociskowe" }),
            (Cls.Normal, new[] { "tarcza", "beben", "zacisk", "jarzmo", "serwo", "abs" }),
            (Cls.Consumable, new[] { "swieca", "filtr", "pasek", "rolka", "napinacz", "akumulator", "amortyzator", "tuleja", "lacznik", "koncowka", "lozysko", "czapka" }),
            (Cls.Normal, new[] { "sprezyn", "drazek", "stabilizator", "drive_shaft", "wahacz", "pompa", "wtrysk", "cewka", "alternator", "rozrusznik", "chlodnic", "wentylator", "termostat", "przepustnica", "turbo", "lancuch", "pierscien", "fuse", "relay" }),
            (Cls.Durable, new[] { "walek", "kolektor", "miska", "pokrywa", "gearbox", "skrzyni", "zwrotnica", "piasta", "sanki", "przekladnia", "ecu", "reservoir", "tlumik", "katalizator", "rura", "intercooler", "podstawka", "kolo_pasowe", "wkladka", "belka", "most", "dyfer", "dzwignia", "popychacz", "obejma" }),
            (Cls.VeryDurable, new[] { "blok", "glowica", "walkorbowy", "tlok", "korbowod", "kolo_zamachowe", "bak" }),
        };

        private static readonly Dictionary<string, PartInfo> Cache = new Dictionary<string, PartInfo>();
        private static readonly HashSet<string> Warned = new HashSet<string>();

        public static string IdOf(string path)
        {
            var s = path.Split('/');
            var n = s[s.Length - 1];
            int k = n.IndexOf('(');
            return k > 0 ? n.Substring(0, k) : n;
        }

        public static string NodeOf(string path) { int k = path.IndexOf('/'); return k > 0 ? path.Substring(0, k) : path; }

        public static PartInfo Of(string path)
        {
            string node = NodeOf(path), id = IdOf(path), key = node + "|" + id;
            if (Cache.TryGetValue(key, out var hit)) return hit;
            string n = id.ToLowerInvariant();
            bool tire = path.EndsWith("/tire", StringComparison.OrdinalIgnoreCase), rim = n.StartsWith("rim_");

            BlastCoreOS.BlastCoreGamePart gp = null;
            bool gameData = false, ready = false;
            try { ready = BlastCoreOS.BlastCoreGameDataAPI.IsReady; gameData = ready && BlastCoreOS.BlastCoreGameDataAPI.TryGetPart(id, out gp) && gp != null; } catch { }

            // Klasa: krok 1 nazwa, krok 2 dane sklepu, krok 3 domyślnie (wear.md 3.1–3.3).
            Cls? cls = tire ? Cls.Consumable : rim ? Cls.Durable : (Cls?)null;
            if (cls == null) foreach (var (c, keys) in NameTable) if (keys.Any(k => n.Contains(k))) { cls = c; break; }
            string source = "name";
            if (cls == null && gameData)
            {
                source = "shop";
                if (gp.ShopGroup == "Noinshop" || gp.Price <= 0 || gp.Price >= 1000) cls = Cls.VeryDurable;
                else if (gp.Price >= 400) cls = Cls.Durable;
                else if (gp.Price <= 30) cls = Cls.Consumable;
                else cls = Cls.Normal;
            }
            if (cls == null) source = "default";

            var info = new PartInfo { Cls = cls ?? Cls.Normal, Sys = SysOf(node, n, tire, rim, gameData ? gp.ShopGroup : "") };
            if (source == "shop") CarRentalPlugin.Log.Msg($"[CRC:WEAR] part '{id}' classified by shop data ({gp.ShopGroup}, {gp.Price}) -> {info.Cls}, {info.Sys}");
            if (source == "default" && Warned.Add(key)) CarRentalPlugin.Log.Warning($"[CRC:WEAR] unknown part '{id}' (shop={(gameData ? gp.ShopGroup : "?")}, price={(gameData ? gp.Price.ToString() : "?")}, game data {(ready ? "ready" : "not ready")}, path={path}) -> Normal, {info.Sys}");
            // Bez gotowych danych gry nie zapamiętujemy wyniku z kroku 3: następne pytanie może już trafić w dane sklepu.
            if (source != "default" || ready) Cache[key] = info;
            return info;
        }

        private static Sys SysOf(string node, string n, bool tire, bool rim, string shop)
        {
            // 1. Nazwa (wear.md 3.1, układ).
            if (n.Contains("sprzegl") || n.Contains("docisk") || n.Contains("gearbox") || n.Contains("kolo_zamachowe")) return Sys.Gearbox;
            if (n.Contains("klocki") || n.Contains("szczek") || n.Contains("tarcza") || n.Contains("zacisk") || n.Contains("jarzmo") || n.Contains("beben")) return Sys.Brakes;
            if (tire) return Sys.Tires;
            if (rim) return Sys.Rims;
            if (n.Contains("pompa_wody") || n.Contains("chlodnic") || n.Contains("termostat")) return Sys.Cooling;
            if (n.Contains("filtr_paliwa") || n.Contains("wtrysk")) return Sys.Fuel;
            if (n.Contains("alternator") || n.Contains("rozrusznik") || n.Contains("cewka") || n.Contains("swieca") || n.Contains("akumulator")) return Sys.Electric;
            // 2. Dział sklepu gry.
            switch (shop) { case "Brakes": return Sys.Brakes; case "Exhaust": return Sys.Exhaust; case "Gearbox": return Sys.Gearbox; case "Rims": return Sys.Rims; }
            // 3. Węzeł (pierwszy człon ścieżki).
            if (node.EndsWith("Susp")) return node.StartsWith("F") ? Sys.FrontSusp : Sys.RearSusp;
            if (node.StartsWith("engine", StringComparison.OrdinalIgnoreCase) || node.StartsWith("#AirIntake") || node.StartsWith("#Intercooler")) return Sys.Engine;
            if (node.StartsWith("#Cooling") || node.StartsWith("#Coolant")) return Sys.Cooling;
            if (node.StartsWith("#FuelTank")) return Sys.Fuel;
            if (node.StartsWith("#Battery") || node.StartsWith("#FuseBox") || node.StartsWith("#ECU")) return Sys.Electric;
            if (node.StartsWith("#Exhaust") || node.StartsWith("#Muffler") || node.StartsWith("#Downpipe")) return Sys.Exhaust;
            if (node.StartsWith("#ABS") || node.StartsWith("#BrakePump")) return Sys.Brakes;
            if (node.StartsWith("#PowerSteering")) return Sys.FrontSusp;   // wspomaganie: klient czuje to na kierownicy
            return Sys.Other;
        }

        // ── Parametry (wear.md 4, 10) ───────────────────────────────────────────
        // Mnożnik szans zużycia (tło, ogniska, karoseria, wnętrze) wg ustawienia Low / Medium / High. Medium x1,6 po teście 2026-12-02
        // (decyzja użytkownika: po ok. 30 dniach gry auta miały 92–96%, za mało pracy w garażu); Low i High skalowane tak samo (0,5 i 1,8 Medium).
        private static readonly double[] LevelMult = { 0.8, 1.6, 2.88 };
        public static double Mult => LevelMult[Level];
        private static readonly int[] FaultCap = { 3, 4, 5 };
        public static int Level => Math.Max(0, Math.Min(2, CompanyStore.Data.WearLevel));
        public static int Cap => FaultCap[Level];

        private static (double p, double lo, double hi) Background(Cls c) => c switch
        {
            Cls.Consumable => (0.25, 0.01, 0.03),
            Cls.Normal => (0.30, 0.005, 0.02),
            Cls.Durable => (0.12, 0.003, 0.01),
            _ => (0.06, 0.003, 0.01),
        };
        private static double ClassFactor(Cls c) => c switch { Cls.Consumable => 1, Cls.Normal => 0.6, Cls.Durable => 0.25, _ => 0.1 };
        private static double PickWeight(Cls c) => c switch { Cls.Consumable => 3, Cls.Normal => 2, Cls.Durable => 0.4, _ => 0.1 };

        // Obciążenie układu wg zastosowania (wear.md 4.4), Daily = 1. Złagodzone po teście w grze 2026-12-02 (połowa nadwyżki nad 1):
        // przy x5 off-road zjeżdżał całe zawieszenie naraz i gracz naprawiał 15–48 części co kilka dób.
        private static double Load(Usage u, Sys s)
        {
            switch (s)
            {
                case Sys.Engine: case Sys.Electric: case Sys.Fuel: case Sys.Cooling: return u switch { Usage.Tourism => 1.6, Usage.Cargo => 1.25, Usage.Offroad => 1.5, Usage.Ceremony => 0.5, _ => 1 };
                case Sys.Gearbox: return u switch { Usage.Tourism => 1.25, Usage.Cargo => 1.5, Usage.Offroad => 1.5, Usage.Ceremony => 0.5, _ => 1 };
                case Sys.FrontSusp: return u switch { Usage.Tourism => 1.25, Usage.Cargo => 1.1, Usage.Offroad => 3, Usage.Ceremony => 0.5, _ => 1 };
                case Sys.RearSusp: return u switch { Usage.Tourism => 1.25, Usage.Cargo => 2.5, Usage.Offroad => 3, Usage.Ceremony => 0.5, _ => 1 };
                case Sys.Tires: return u switch { Usage.Tourism => 1.5, Usage.Cargo => 1.3, Usage.Offroad => 2.7, Usage.Ceremony => 0.4, _ => 1 };
                case Sys.Brakes: return u switch { Usage.Tourism => 1.1, Usage.Cargo => 1.7, Usage.Offroad => 1.3, Usage.Ceremony => 0.4, _ => 1 };
                case Sys.Exhaust: return u switch { Usage.Tourism => 1.15, Usage.Cargo => 1.15, Usage.Offroad => 3, Usage.Ceremony => 0.3, _ => 1 };
                default: return u switch { Usage.Offroad => 1.5, Usage.Ceremony => 0.5, _ => 1 };
            }
        }
        private static double FaultLoad(Usage u) => u switch { Usage.Tourism => 1.2, Usage.Cargo => 1.25, Usage.Offroad => 1.5, Usage.Ceremony => 0.4, _ => 1 };

        // Układy powiązane (wear.md 4.5).
        private static Sys[] Linked(Sys s) => s switch
        {
            Sys.FrontSusp => new[] { Sys.Tires, Sys.Brakes },
            Sys.RearSusp => new[] { Sys.Tires, Sys.Brakes },
            Sys.Tires => new[] { Sys.FrontSusp, Sys.RearSusp, Sys.Brakes },
            Sys.Rims => new[] { Sys.Tires, Sys.FrontSusp, Sys.RearSusp },
            Sys.Brakes => new[] { Sys.Brakes, Sys.Tires },
            Sys.Engine => new[] { Sys.Cooling, Sys.Exhaust, Sys.Gearbox },
            Sys.Cooling => new[] { Sys.Engine },
            Sys.Fuel => new[] { Sys.Engine, Sys.Exhaust },
            Sys.Electric => new[] { Sys.Electric, Sys.Engine, Sys.Fuel },
            Sys.Exhaust => new[] { Sys.Engine },
            Sys.Gearbox => new[] { Sys.Engine },
            _ => new[] { Sys.Other },
        };

        // ── Model jednego auta na czas symulacji ────────────────────────────────
        private sealed class Model
        {
            public List<PartState> Parts = new List<PartState>();
            public List<PartInfo> Info = new List<PartInfo>();
            public double[] C;
            public List<int> Faults = new List<int>();
            public Dictionary<string, List<int>> ByNode = new Dictionary<string, List<int>>();
            public Dictionary<Sys, List<int>> BySys = new Dictionary<Sys, List<int>>();
            public string Path(int i) => Parts[i].Path ?? "";
        }

        private static Model Build(CarSaveData sd, List<string> faults)
        {
            var m = new Model();
            foreach (var p in sd.Parts)
            {
                if (p.Unmounted) continue;
                string path = p.Path ?? "";
                int i = m.Parts.Count;
                m.Parts.Add(p); m.Info.Add(Of(path));
                string node = NodeOf(path);
                if (!m.ByNode.TryGetValue(node, out var ln)) m.ByNode[node] = ln = new List<int>(); ln.Add(i);
                if (!m.BySys.TryGetValue(m.Info[i].Sys, out var ls)) m.BySys[m.Info[i].Sys] = ls = new List<int>(); ls.Add(i);
            }
            m.C = m.Parts.Select(p => p.Condition / Full).ToArray();
            if (faults != null)
                foreach (var f in faults) { int i = m.Parts.FindIndex(p => p.Path == f); if (i >= 0 && !m.Faults.Contains(i)) m.Faults.Add(i); }
            return m;
        }

        // Część nie spada niżej niż 3%; część już niżej (np. awaria = 0) zostaje, jak była.
        private static void Hit(Model m, int i, double loss) { double floor = Math.Min(m.C[i], 0.03); m.C[i] = Math.Max(floor, m.C[i] - loss); }

        private static void AddFault(Model m, int i, List<string> log, string why)
        {
            if (m.Faults.Contains(i) || m.Faults.Count >= Cap || m.Info[i].Cls == Cls.VeryDurable) return;
            m.Faults.Add(i);
            log?.Add($"{why} {m.Path(i)} {m.C[i] * 100:0}%");
        }

        private static void Day(Model m, Usage u, double lvl, Random rnd, int day, List<string> log)
        {
            int n = m.Parts.Count;
            if (n == 0) return;
            // 1. Tło (wear.md 4.1): każda część losuje, czy dziś się zużyje.
            for (int i = 0; i < n; i++)
            {
                var b = Background(m.Info[i].Cls);
                if (rnd.NextDouble() < Math.Min(0.9, b.p * Load(u, m.Info[i].Sys) * lvl)) Hit(m, i, b.lo + rnd.NextDouble() * (b.hi - b.lo));
            }
            // 2. Nowe ognisko (wear.md 4.2): zadbane auto rzadko, zaniedbane częściej.
            double avg = m.C.Average();
            double chance = (0.10 + 0.10 * Math.Min(1, Math.Max(0, (1 - avg) / 0.5))) * FaultLoad(u) * lvl;
            if (rnd.NextDouble() < chance)
            {
                double total = 0;
                var w = new double[n];
                for (int i = 0; i < n; i++) { w[i] = PickWeight(m.Info[i].Cls) * Load(u, m.Info[i].Sys); total += w[i]; }
                double r = rnd.NextDouble() * total;
                int k = 0;
                for (; k < n - 1; k++) { r -= w[k]; if (r <= 0) break; }
                double loss = 0.05 + rnd.NextDouble() * 0.06;
                Hit(m, k, loss);
                log?.Add($"day {day}: {m.Path(k)} -{loss * 100:0}%");
                AddFault(m, k, log, $"day {day}: new fault");
            }
            // 3. Rozwój ognisk (wear.md 4.3).
            foreach (int f in m.Faults.ToList())
            {
                var fi = m.Info[f];
                if (rnd.NextDouble() < 0.9) Hit(m, f, (0.03 + rnd.NextDouble() * 0.03) * ClassFactor(fi.Cls));
                for (int t = 0; t < 2; t++)
                {
                    if (rnd.NextDouble() >= 0.6) continue;
                    double q = rnd.NextDouble();
                    List<int> pool;
                    string node = NodeOf(m.Path(f));
                    if (q < 0.65) pool = m.ByNode[node];
                    else if (q < 0.9)
                    {
                        pool = Linked(fi.Sys).SelectMany(s => m.BySys.TryGetValue(s, out var l) ? l : new List<int>()).ToList();
                        // Zawieszenie: ta sama oś (pierwsza litera węzła F / R), gdy się da.
                        if (node.EndsWith("Susp")) { var axle = pool.Where(i => NodeOf(m.Path(i)).StartsWith(node.Substring(0, 1))).ToList(); if (axle.Count > 0) pool = axle; }
                    }
                    else pool = null;
                    int nb = pool == null || pool.Count == 0 ? rnd.Next(n) : pool[rnd.Next(pool.Count)];
                    if (nb == f) continue;
                    Hit(m, nb, (0.01 + rnd.NextDouble() * 0.02) * ClassFactor(m.Info[nb].Cls));
                    if (m.C[nb] < 0.60) AddFault(m, nb, log, $"day {day}: fault spreads to");
                }
            }
        }

        private static void WriteBack(Model m, List<string> faults)
        {
            for (int i = 0; i < m.Parts.Count; i++)
            {
                ushort v = (ushort)Math.Round(Math.Max(0, Math.Min(1, m.C[i])) * Full);
                if (v < m.Parts[i].Condition) m.Parts[i].Condition = v;
            }
            if (faults != null) { faults.Clear(); faults.AddRange(m.Faults.Select(i => m.Path(i))); }
        }

        /// <summary>Doby wynajmu na danych auta (bez karoserii i wnętrza, te w CarWear). faults = lista ognisk karty (zmieniana w miejscu).</summary>
        public static void Rental(CarSaveData sd, List<string> faults, Usage u, int days, Random rnd, List<string> log)
        {
            var m = Build(sd, faults);
            double lvl = LevelMult[Level];
            for (int d = 1; d <= days; d++) Day(m, u, lvl, rnd, d, log);
            WriteBack(m, faults);
        }

        /// <summary>Auto robocze (wear.md 11): jedno zlecenie = tło 1/8 doby Daily x0,15, bez ognisk.</summary>
        public static void WorkJob(CarSaveData sd, Random rnd)
        {
            var m = Build(sd, null);
            double scale = LevelMult[Level] * 0.15 / 8.0;
            for (int i = 0; i < m.Parts.Count; i++)
            {
                var b = Background(m.Info[i].Cls);
                if (rnd.NextDouble() < b.p * scale) Hit(m, i, b.lo + rnd.NextDouble() * (b.hi - b.lo));
            }
            WriteBack(m, null);
        }

        // ── Wejście do floty: gaszenie ognisk (wear.md 5) ───────────────────────
        /// <summary>Rejestracja albo powrót z garażu: naprawione ogniska gasną, części poniżej 45% stają się ogniskami (najgorsze pierwsze).</summary>
        public static void OnEntry(FleetCar car, string b64, string source)
        {
            car.Faults ??= new List<string>();
            CarSaveData sd;
            try { sd = CarBridge.Deserialize(b64); } catch (Exception ex) { CarRentalPlugin.Log.Warning($"[CRC:WEAR] entry #{car.Id}: {ex.Message}"); return; }
            if (sd == null) return;
            var m = Build(sd, car.Faults);
            int before = m.Faults.Count;
            m.Faults.RemoveAll(i => m.C[i] >= 0.70);
            int healed = before - m.Faults.Count;
            foreach (int i in Enumerable.Range(0, m.Parts.Count).Where(i => m.C[i] < 0.45 && m.Info[i].Cls != Cls.VeryDurable).OrderBy(i => m.C[i])) AddFault(m, i, null, "");
            car.Faults = m.Faults.Select(i => m.Path(i)).ToList();
            int worst = Enumerable.Range(0, m.Parts.Count).Where(i => m.Info[i].Cls != Cls.VeryDurable).OrderBy(i => m.C[i]).FirstOrDefault();
            string worstText = m.Parts.Count > 0 ? $"{IdOf(m.Path(worst))} {m.C[worst] * 100:0}" : "-";
            CarRentalPlugin.Log.Msg($"[CRC:WEAR] #{car.Id} {car.PlateShown} entry ({source}): {Summary(m)}, worst {worstText}, faults healed {healed}, active [{string.Join(", ", m.Faults.Select(i => $"{m.Path(i)} {m.C[i] * 100:0}"))}]");
        }

        // ── Odczuwalny stan i zgłoszenia klientów (wear.md 6) ───────────────────
        private static readonly Dictionary<Sys, (string yellow, string red)> Symptoms = new Dictionary<Sys, (string, string)>
        {
            [Sys.Engine] = ("Engine lacks power", "Engine runs very badly"),
            [Sys.Gearbox] = ("Clutch slips a bit", "Gears are hard to change"),
            [Sys.FrontSusp] = ("Car pulls to one side", "Front suspension knocks loudly"),
            [Sys.RearSusp] = ("Rear end squeaks", "Rear suspension knocks, the car is unstable"),
            [Sys.Tires] = ("Tires are worn", "Tires almost bald"),
            [Sys.Rims] = ("Steering wheel shakes", "A wheel is badly bent"),
            [Sys.Brakes] = ("Brakes squeal", "Brakes are weak"),
            [Sys.Exhaust] = ("Exhaust is loud", "Exhaust is falling apart"),
            [Sys.Electric] = ("Hard to start in the morning", "Electrical problems"),
            [Sys.Fuel] = ("Engine hesitates", "Engine stalls"),
            [Sys.Cooling] = ("Engine runs hot", "Engine overheats"),
        };

        /// <summary>Etykieta pochodzi ze zgłoszenia klienta (mechanika). Takie zostają do garażu; reszta liczona od nowa z danych auta.</summary>
        public static bool IsComplaint(string label) => label.Length > 2 && Symptoms.Values.Any(v => label.Substring(2) == v.yellow || label.Substring(2) == v.red);

        /// <summary>Odczuwalny stan układów: min(średnia, najgorsza nie-bardzo-trwała + 20%).</summary>
        private static Dictionary<Sys, double> Feel(Model m)
        {
            var res = new Dictionary<Sys, double>();
            foreach (var kv in m.BySys)
            {
                if (!Symptoms.ContainsKey(kv.Key)) continue;
                double avg = kv.Value.Average(i => m.C[i]);
                var sig = kv.Value.Where(i => m.Info[i].Cls != Cls.VeryDurable).ToList();
                double worst = sig.Count > 0 ? sig.Min(i => m.C[i]) : 1;
                res[kv.Key] = Math.Min(avg, worst + 0.20);
            }
            return res;
        }

        /// <summary>Zgłoszenia przy zwrocie: dotychczasowe zgłoszenia zostają (żółte mogą przejść w czerwone), nowe z odczuwalnego stanu.</summary>
        public static List<string> Complaints(CarSaveData sd, List<string> current, Random rnd, List<string> log)
        {
            var labels = current.Where(IsComplaint).ToList();
            var m = Build(sd, null);
            foreach (var kv in Feel(m))
            {
                var (y, r) = Symptoms[kv.Key];
                double feel = kv.Value;
                bool hasY = labels.Contains("Y:" + y), hasR = labels.Contains("R:" + r);
                if (feel < 0.45)
                {
                    if (!hasR) { labels.Remove("Y:" + y); labels.Add("R:" + r); log?.Add($"{kv.Key} feel {feel * 100:0} -> red"); }
                }
                else if (feel < 0.70 && !hasY && !hasR)
                {
                    double p = 0.6 * (0.70 - feel) / 0.25;
                    if (rnd.NextDouble() < p) { labels.Add("Y:" + y); log?.Add($"{kv.Key} feel {feel * 100:0} -> yellow"); }
                    else log?.Add($"{kv.Key} feel {feel * 100:0} not noticed");
                }
            }
            return labels;
        }

        // ── Ryzyko pożaru (wear.md 8) ───────────────────────────────────────────
        /// <summary>Ryzyko pożaru od części: 0 = zadbane auto, do 18 = wszystko zaniedbane. Każdy składnik liniowo od progu do zera.</summary>
        public static double FireRisk(CarSaveData sd)
        {
            var m = Build(sd, null);
            double Worst(Sys s, Func<string, bool> pick = null)
            {
                if (!m.BySys.TryGetValue(s, out var l)) return 1;
                var sel = l.Where(i => m.Info[i].Cls != Cls.VeryDurable && (pick == null || pick(IdOf(m.Path(i)).ToLowerInvariant()))).ToList();
                return sel.Count == 0 ? 1 : sel.Min(i => m.C[i]);
            }
            double Avg(Sys s) => m.BySys.TryGetValue(s, out var l) ? l.Average(i => m.C[i]) : 1;
            double Below(double v, double from, double max) => v >= from ? 0 : max * (from - v) / from;
            return Below(Worst(Sys.Fuel), 0.5, 6) + Below(Worst(Sys.Electric), 0.5, 4) + Below(Avg(Sys.Engine), 0.5, 3) + Below(Avg(Sys.Cooling), 0.5, 3)
                + Below(Worst(Sys.Brakes, n => n.Contains("klocki") || n.Contains("tarcza") || n.Contains("zacisk")), 0.25, 2);
        }

        // ── Log ─────────────────────────────────────────────────────────────────
        private static string Summary(Model m)
        {
            string G(Sys s) => m.BySys.TryGetValue(s, out var l) ? $"{l.Average(i => m.C[i]) * 100:0}" : "-";
            return $"engine {G(Sys.Engine)} gearbox {G(Sys.Gearbox)} front {G(Sys.FrontSusp)} rear {G(Sys.RearSusp)} tires {G(Sys.Tires)} brakes {G(Sys.Brakes)} exhaust {G(Sys.Exhaust)} electric {G(Sys.Electric)} fuel {G(Sys.Fuel)} cooling {G(Sys.Cooling)} all {(m.C.Length > 0 ? m.C.Average() * 100 : 0):0}";
        }

        public static string Summary(CarSaveData sd) => Summary(Build(sd, null));
    }
}
