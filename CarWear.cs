// CarWear.cs
// Zużycie i awarie na danych auta w pliku (CarSaveData, auto nie jest w scenie; CarStorage.md 4–5, 7) oraz etykiety objawów (rentals.md 4–5).
// Skala stanu: 65535 = 100%. Grupy części po ścieżce Parts.Path (np. "FLSusp/rim_7/tire", "engine25_i4/...", "#Battery/akumulator").
// Awaria = jedna część krytyczna na 0% (sprawdzone CheckEngineState): gracz w garażu znajdzie dokładnie tę usterkę.

using System;
using System.Collections.Generic;
using System.Linq;
using Il2CppCMS.SaveSystem.Containers.Car;

namespace CarRentalCompany
{
    public class CarCondition
    {
        public double Engine = 1, FrontSusp = 1, RearSusp = 1, Tires = 1, Brakes = 1, Exhaust = 1, Body = 1, Seats = 1, Interior = 1, Dust;
        public bool MissingWindow, MissingBody, MissingWheel, NoCrank, NoStart;
        /// <summary>Wygląd 0..1 (uroczystość, rentals.md 2.4): karoseria, wnętrze, czystość, brak brakujących części.</summary>
        public double Visual;
        public List<string> Labels = new List<string>();
        /// <summary>Co wie mechanik: średnia obejrzanych części grupy (PartState.Examined), -1 = żadna nie obejrzana.</summary>
        public double EngineK = -1, SuspK = -1, TiresK = -1, BrakesK = -1, ExhaustK = -1;
        public int CheckedParts, TotalParts;
        public string Critical => NoCrank ? "WON'T START" : NoStart ? "WON'T START" : "";
    }

    public static class CarWear
    {
        private const double Full = 65535.0;
        public const double YellowBelow = 0.65, RedBelow = 0.35;
        // Zużycie mechaniki x2,5 względem profili w Usages (test 2026-11-30: po 16 dniach na High brak etykiet; cel: drobne objawy po ok. tygodniu wynajmów).
        public const double MechScale = 2.5;

        private static string NameOf(string path)
        {
            var s = path.Split('/');
            var n = s[s.Length - 1];
            int k = n.IndexOf('(');
            return (k > 0 ? n.Substring(0, k) : n).ToLowerInvariant();
        }

        private static string GroupOf(string path) { int k = path.IndexOf('/'); return k > 0 ? path.Substring(0, k) : path; }

        private enum G { Other, Engine, FrontSusp, RearSusp, Tire, Rim, Brake, Exhaust }

        private static G Classify(string path)
        {
            string g = GroupOf(path), n = NameOf(path);
            if (path.EndsWith("/tire", StringComparison.OrdinalIgnoreCase)) return G.Tire;
            if (n.StartsWith("rim_")) return G.Rim;
            if (n.Contains("hamul") || n.Contains("tarcza") || n.Contains("klocki") || n.Contains("zacisk") || n.Contains("bebn")) return G.Brake;
            if (g.StartsWith("engine", StringComparison.OrdinalIgnoreCase)) return G.Engine;
            if (g == "FLSusp" || g == "FRSusp" || g == "FCSusp") return G.FrontSusp;
            if (g == "RLSusp" || g == "RRSusp" || g == "RCSusp") return G.RearSusp;
            if (g.StartsWith("#Exhaust") || g.StartsWith("#Muffler") || g.StartsWith("#Downpipe")) return G.Exhaust;
            return G.Other;
        }

        // Części krytyczne (CarStorage.md 7). Pompa paliwa tylko w zbiorniku (#FuelTank): pompy wody / wspomagania to inne części.
        private static bool IsNoCrankPart(string path) { string n = NameOf(path); return n == "akumulator" || n.Contains("rozrusznik") || n.StartsWith("ecu_") || n.StartsWith("fusemedium") || n.StartsWith("relay_"); }
        private static bool IsNoStartPart(string path) { string n = NameOf(path), g = GroupOf(path); return n.StartsWith("swieca") || n.StartsWith("cewka") || (g.StartsWith("#FuelTank") && n.StartsWith("pompa")) || n.StartsWith("filtr_paliwa") || n.Contains("wtrysk"); }

        private static IEnumerable<BodyPartState> Bodies(CarSaveData sd) { foreach (var c in sd.CarParts) { var b = new Il2CppSystem.Object(c.Pointer).TryCast<BodyPartState>(); if (b != null) yield return b; } }
        private static IEnumerable<InteriorPartState> Interiors(CarSaveData sd) { foreach (var c in sd.CarParts) { var i = new Il2CppSystem.Object(c.Pointer).TryCast<InteriorPartState>(); if (i != null) yield return i; } }

        // ── Analiza (etykiety, wygląd, awaria) ───────────────────────────────────
        public static CarCondition Analyze(string b64)
        {
            var cc = new CarCondition();
            CarSaveData sd;
            try { sd = CarBridge.Deserialize(b64); } catch (Exception ex) { CarRentalPlugin.Log.Warning($"[CRC:WEAR] analyze: {ex.Message}"); return cc; }
            if (sd == null) return cc;
            var sums = new Dictionary<G, (double s, int n)>();
            var known = new Dictionary<G, (double s, int n)>();
            foreach (var p in sd.Parts)
            {
                string path = p.Path ?? "";
                double c = p.Unmounted ? 0 : p.Condition / Full;
                var g = Classify(path);
                if (g == G.Tire && p.Unmounted) cc.MissingWheel = true;
                if (g == G.Rim && p.Unmounted) cc.MissingWheel = true;
                if (IsNoCrankPart(path) && (p.Unmounted || c <= 0.02)) cc.NoCrank = true;
                if (IsNoStartPart(path) && (p.Unmounted || c <= 0.02)) cc.NoStart = true;
                if (g == G.Other || g == G.Rim) continue;
                sums.TryGetValue(g, out var t); sums[g] = (t.s + c, t.n + 1);
                cc.TotalParts++;
                bool ex = false; try { ex = p.Examined; } catch { }
                // Zdjęta część jest widoczna dla mechanika (wiadomo, że jej brakuje).
                if (ex || p.Unmounted) { cc.CheckedParts++; known.TryGetValue(g, out var kt); known[g] = (kt.s + c, kt.n + 1); }
            }
            double Avg(G g) => sums.TryGetValue(g, out var t) && t.n > 0 ? t.s / t.n : 1.0;
            double KAvg(params G[] gs) { double s = 0; int n = 0; foreach (var g in gs) if (known.TryGetValue(g, out var t)) { s += t.s; n += t.n; } return n > 0 ? s / n : -1; }
            cc.Engine = Avg(G.Engine); cc.FrontSusp = Avg(G.FrontSusp); cc.RearSusp = Avg(G.RearSusp); cc.Tires = Avg(G.Tire); cc.Brakes = Avg(G.Brake); cc.Exhaust = Avg(G.Exhaust);
            cc.EngineK = KAvg(G.Engine); cc.SuspK = KAvg(G.FrontSusp, G.RearSusp); cc.TiresK = KAvg(G.Tire); cc.BrakesK = KAvg(G.Brake); cc.ExhaustK = KAvg(G.Exhaust);
            if (cc.Engine <= 0.12) cc.NoCrank = true;   // cały silnik ~10% = gra nie kręci (CarStorage.md 7)

            double bs = 0, ds = 0; int bn = 0;
            foreach (var b in Bodies(sd))
            {
                if (b.IsUnmounted) { if ((b.Id ?? "").StartsWith("window")) cc.MissingWindow = true; else cc.MissingBody = true; continue; }
                bs += b.Condition / Full; ds += b.Dust / Full; bn++;
            }
            cc.Body = bn > 0 ? bs / bn : 1; cc.Dust = bn > 0 ? ds / bn : 0;
            double seats = 0, inter = 0; int sn = 0, inn = 0;
            foreach (var i in Interiors(sd))
            {
                double c = i.IsUnmounted ? 0 : i.Condition / Full;
                string id = (i.Id ?? "").ToLowerInvariant();
                if (id.StartsWith("seat") || id == "bench") { seats += c; sn++; } else { inter += c; inn++; }
            }
            cc.Seats = sn > 0 ? seats / sn : 1; cc.Interior = inn > 0 ? inter / inn : 1;
            // Wygląd bez brudu: kierowcy myją auto przed dowozem (decyzja użytkownika 2026-11-30).
            cc.Visual = Math.Max(0, (cc.Body * 0.55 + Math.Min(cc.Seats, cc.Interior) * 0.45) - (cc.MissingBody || cc.MissingWindow || cc.MissingWheel ? 0.5 : 0));

            var L = cc.Labels;
            // Klienci i kierowcy zgłaszają objawy, nie stan części: drobne (żółte) poniżej 65%, poważne (czerwone) poniżej 35%.
            void Lab(double v, string yellow, string red) { if (v < RedBelow) L.Add("R:" + red); else if (v < YellowBelow) L.Add("Y:" + yellow); }
            if (cc.NoCrank) L.Add("R:Won't start, nothing happens");
            else if (cc.NoStart) L.Add("R:Cranks but won't start");
            if (cc.MissingWheel) L.Add("R:Missing wheel");
            if (cc.MissingWindow) L.Add("R:Broken window");
            if (cc.MissingBody) L.Add("R:Missing body parts");
            Lab(cc.Engine, "Engine lacks power", "Engine runs very badly");
            Lab(Math.Min(cc.FrontSusp, cc.RearSusp), "Shock absorbers squeak", "Suspension knocks loudly");
            Lab(cc.Tires, "Car pulls to one side", "Tires almost bald");
            Lab(cc.Brakes, "Brakes squeal", "Brakes are weak");
            Lab(cc.Exhaust, "Exhaust is loud", "Exhaust is falling apart");
            Lab(cc.Seats, "Worn seats", "Torn seats");
            Lab(cc.Interior, "Worn interior", "Interior is ruined");
            Lab(cc.Body, "Scratched body", "Damaged body panels");
            return cc;
        }

        // ── Wynajem: zużycie, przebieg, awaria (rentals.md 4) ────────────────────────
        /// <summary>Nowe dane auta po wynajmie. breakdown = rodzaj awarii ("" brak). null = dane nieczytelne (auto bez zmian).</summary>
        public static string ApplyRental(string b64, Usage usage, int days, double wearMult, double breakdownChance, Random rnd, out string breakdown)
        {
            breakdown = "";
            CarSaveData sd;
            try { sd = CarBridge.Deserialize(b64); } catch (Exception ex) { CarRentalPlugin.Log.Warning($"[CRC:WEAR] apply: {ex.Message}"); return null; }
            if (sd == null) return null;
            var w = Usages.Wear(usage);
            double R() => 0.7 + rnd.NextDouble() * 0.6;
            ushort Down(ushort cond, double rate, double floor) => (ushort)Math.Max(Full * floor, Math.Min(cond, cond - Full * rate * MechScale * days * wearMult * R()));

            var noCrank = new List<PartState>(); var noStart = new List<PartState>();
            foreach (var p in sd.Parts)
            {
                // Po wynajmie mechanik nie wie, co się działo z autem: w garażu części trzeba obejrzeć od nowa (decyzja użytkownika 2026-11-30).
                try { p.Examined = false; } catch { }
                if (p.Unmounted) continue;
                string path = p.Path ?? "";
                double rate = Classify(path) switch
                {
                    G.Engine => w.Engine, G.FrontSusp => w.FrontSusp, G.RearSusp => w.RearSusp, G.Tire => w.Tires, G.Brake => w.Brakes, G.Exhaust => w.Exhaust,
                    _ => w.Engine * 0.5,
                };
                p.Condition = Down(p.Condition, rate, 0.03);
                p.Dirtness = (ushort)Math.Min(Full, p.Dirtness + Full * w.Dust * 0.3 * days);
                if (IsNoCrankPart(path)) noCrank.Add(p);
                if (IsNoStartPart(path)) noStart.Add(p);
            }
            foreach (var b in Bodies(sd))
            {
                if (b.IsUnmounted) continue;
                b._Condition_k__BackingField = Down(b.Condition, w.Body, 0.05);
                b.Dust = (ushort)Math.Min(Full, b.Dust + Full * w.Dust * days * R());
            }
            foreach (var i in Interiors(sd))
            {
                if (i.IsUnmounted) continue;
                i._Condition_k__BackingField = Down(i.Condition, w.Interior, 0.05);
            }
            try { var ci = sd.CarInfoData; if (ci != null) ci.Mileage = (uint)Math.Min(uint.MaxValue, ci.Mileage + (long)(w.KmPerDay * days * R())); } catch { }

            // Awaria: szansa rośnie z każdą dobą i ze zużyciem części krytycznych.
            double worn = noCrank.Concat(noStart).Select(p => p.Condition / Full).DefaultIfEmpty(1).Average();
            double chance = 1 - Math.Pow(1 - breakdownChance * (1 + 2 * (1 - worn)), days);
            if (rnd.NextDouble() < chance && (noCrank.Count > 0 || noStart.Count > 0))
            {
                bool crank = noStart.Count == 0 || (noCrank.Count > 0 && rnd.NextDouble() < 0.5);
                var list = crank ? noCrank : noStart;
                var part = list[rnd.Next(list.Count)];
                part.Condition = 0;
                breakdown = crank ? "Won't start, nothing happens" : "Cranks but won't start";
                CarRentalPlugin.Log.Msg($"[CRC:WEAR] breakdown: {part.Path} -> 0 ({breakdown})");
            }
            sd.CarWorkingState = breakdown != "" ? Il2Cpp.CarWorking.No : sd.CarWorkingState;
            try { return CarBridge.Serialize(sd); } catch (Exception ex) { CarRentalPlugin.Log.Warning($"[CRC:WEAR] serialize: {ex.Message}"); return null; }
        }

        // ── Mycie, migawka stanu, szkody ze zdarzeń (rentals.md 10–11) ─────────────────
        /// <summary>Kierowcy myją auto przed dowozem: brud karoserii do zera. Nieczytelne dane = bez zmian.</summary>
        public static string Wash(string b64)
        {
            try
            {
                var sd = CarBridge.Deserialize(b64);
                if (sd == null) return b64;
                foreach (var b in Bodies(sd)) b.Dust = 0;
                return CarBridge.Serialize(sd);
            }
            catch (Exception ex) { CarRentalPlugin.Log.Warning($"[CRC:WEAR] wash: {ex.Message}"); return b64; }
        }

        /// <summary>Stan znany mechanikowi w chwili wstawienia do floty (raport na karcie). Mechanika tylko z obejrzanych części, w przybliżeniu (co 5%);
        /// nieobejrzana grupa = -1. Karoseria i wnętrze widoczne zawsze. Overall z grup znanych; -1, gdy nic z mechaniki nie sprawdzono.</summary>
        public static KnownCondition Snapshot(CarCondition c, string source)
        {
            int P(double v) => (int)Math.Round(Math.Max(0, Math.Min(1, v)) * 100);
            int E(double v) => v < 0 ? -1 : (int)(Math.Round(Math.Max(0, Math.Min(1, v)) * 20) * 5);
            var k = new KnownCondition
            {
                AtMin = GameClock.TotalMinutes, Source = source, Estimated = true, CheckedParts = c.CheckedParts, TotalParts = c.TotalParts,
                Engine = E(c.EngineK), Suspension = E(c.SuspK), Tires = E(c.TiresK), Brakes = E(c.BrakesK), Exhaust = E(c.ExhaustK),
                Body = P(c.MissingBody || c.MissingWindow ? Math.Min(c.Body, 0.3) : c.Body), Interior = P(Math.Min(c.Seats, c.Interior)),
            };
            var mech = new[] { (k.Engine, 2), (k.Suspension, 1), (k.Tires, 1), (k.Brakes, 1), (k.Exhaust, 1) }.Where(t => t.Item1 >= 0).ToList();
            if (mech.Count == 0) k.Overall = -1;
            else k.Overall = (int)Math.Round((mech.Sum(t => t.Item1 * t.Item2) + k.Body + k.Interior) / (double)(mech.Sum(t => t.Item2) + 2));
            // Auto, które nie odpala, mechanik zauważy zawsze (próba uruchomienia).
            if (c.NoCrank || c.NoStart) k.Overall = k.Overall < 0 ? 20 : Math.Min(k.Overall, 20);
            return k;
        }

        /// <summary>Wypadek (wzór Scripts/try_crash.cs): pognieciony i częściowo zdjęty przód, uszkodzone przednie zawieszenie i chłodzenie.</summary>
        public static string ApplyCrash(string b64, Random rnd)
        {
            try
            {
                var sd = CarBridge.Deserialize(b64);
                if (sd == null) return null;
                foreach (var b in Bodies(sd))
                {
                    string id = (b.Id ?? "").ToLowerInvariant();
                    bool front = id.Contains("front") || id == "hood" || id.StartsWith("headlight") || id == "window_front";
                    if (!front) continue;
                    if (rnd.NextDouble() < 0.35 && id != "body") b._IsUnmounted_k__BackingField = true;
                    else { b._Condition_k__BackingField = (ushort)(Full * (0.05 + rnd.NextDouble() * 0.3)); b.Dent = (ushort)(Full * (0.6 + rnd.NextDouble() * 0.4)); }
                }
                foreach (var p in sd.Parts)
                {
                    string g = GroupOf(p.Path ?? "");
                    if (g == "FLSusp" || g == "FRSusp" || g == "FCSusp" || g.StartsWith("#Cooling")) p.Condition = (ushort)(Full * (0.05 + rnd.NextDouble() * 0.35));
                }
                return CarBridge.Serialize(sd);
            }
            catch (Exception ex) { CarRentalPlugin.Log.Warning($"[CRC:WEAR] crash: {ex.Message}"); return null; }
        }

        /// <summary>Pożar (wzór Scripts/try_wreck.cs): ok. 85% części 0–3%, reszta ocalała, karoseria spalona, wnętrze zniszczone, auto nie odpala.</summary>
        public static string ApplyFire(string b64, Random rnd)
        {
            try
            {
                var sd = CarBridge.Deserialize(b64);
                if (sd == null) return null;
                foreach (var p in sd.Parts) { p.Condition = rnd.NextDouble() < 0.85 ? (ushort)(Full * rnd.NextDouble() * 0.03) : (ushort)(Full * (0.25 + rnd.NextDouble() * 0.35)); p.Dirtness = (ushort)(Full * 0.9); }
                foreach (var b in Bodies(sd)) { b._Condition_k__BackingField = (ushort)(Full * rnd.NextDouble() * 0.05); b.Dent = (ushort)(Full * (0.75 + rnd.NextDouble() * 0.25)); b.Dust = (ushort)(Full * 0.9); b._OutsideRustEnabled_k__BackingField = true; }
                foreach (var i in Interiors(sd)) i._Condition_k__BackingField = (ushort)(Full * rnd.NextDouble() * 0.03);
                sd.CarWorkingState = Il2Cpp.CarWorking.No;
                return CarBridge.Serialize(sd);
            }
            catch (Exception ex) { CarRentalPlugin.Log.Warning($"[CRC:WEAR] fire: {ex.Message}"); return null; }
        }

        /// <summary>Auto robocze: lekkie zużycie po zleceniu (rentals.md 4.3), bez awarii.</summary>
        public static string ApplyWorkJob(string b64, double wearMult, Random rnd)
        {
            string tmp = ApplyRental(b64, Usage.Daily, 1, wearMult * 0.15 / 8.0, 0, rnd, out _);
            return tmp ?? b64;
        }
    }
}
