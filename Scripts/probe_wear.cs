// Tylko odczyt: stan auta WN82ML po 4 wynajmach (balans zużycia, rozmowa 2026-12-02). Grupy po Parts.Path, rozkład stanów, najgorsze części, karoseria i wnętrze.
string plate = "WN82ML";
CarLoader cl = null;
foreach (var c in UnityEngine.Object.FindObjectsOfType<CarLoader>())
{
    if (string.IsNullOrEmpty(c.CarID)) continue;
    string n = ""; try { n = c.FrontLicensePlate?.Number ?? ""; } catch { }
    if (n.Replace(" ", "").ToUpperInvariant() == plate) cl = c;
}
if (cl == null || !cl.TryCreateCarSave(out CarSaveData sd)) { Print($"[probe] {plate} not found"); return; }
Print($"[probe] {plate} {sd.CarID} cfg={sd.Config} working={sd.CarWorkingState} mileage={sd.CarInfoData?.Mileage} parts={sd.Parts.Length}");
var groups = new System.Collections.Generic.Dictionary<string, System.Collections.Generic.List<double>>();
int[] hist = new int[10];
var low = new System.Collections.Generic.List<(double, string)>();
foreach (var p in sd.Parts)
{
    string path = p.Path ?? ""; int k = path.IndexOf('/'); string g = k > 0 ? path.Substring(0, k) : path;
    if (g.StartsWith("engine")) g = "engine*"; else if (g.EndsWith("Susp")) g = g.Substring(0, 2) + "Susp";
    double v = p.Unmounted ? 0 : p.Condition / 65535.0;
    if (!groups.ContainsKey(g)) groups[g] = new System.Collections.Generic.List<double>();
    groups[g].Add(v); hist[Math.Min(9, (int)(v * 10))]++;
    low.Add((v, path.Split('/').Last() + (p.Unmounted ? "(U)" : "")));
}
Print("[probe] histogram 0-10%..90-100%: " + string.Join(" ", hist));
foreach (var kv in groups.OrderBy(kv => kv.Value.Average())) Print($"[probe]   {kv.Key,-14} n={kv.Value.Count,3} avg={kv.Value.Average() * 100:F0}% min={kv.Value.Min() * 100:F0}%");
Print("[probe] worst 25: " + string.Join(", ", low.OrderBy(t => t.Item1).Take(25).Select(t => $"{t.Item2}={t.Item1 * 100:F0}")));
double bs = 0, ints = 0; int bn = 0, inn = 0;
foreach (var cpi in sd.CarParts)
{
    var cp = new Il2CppSystem.Object(cpi.Pointer);
    var b = cp.TryCast<BodyPartState>(); if (b != null && !b.IsUnmounted) { bs += b.Condition / 65535.0; bn++; }
    var it = cp.TryCast<InteriorPartState>(); if (it != null) { ints += it.IsUnmounted ? 0 : it.Condition / 65535.0; inn++; if (inn <= 12) Print($"[probe]   interior {it.Id}={it.Condition * 100 / 65535}%"); }
}
Print($"[probe] body avg={bs * 100 / Math.Max(1, bn):F0}% (n={bn}) interior avg={ints * 100 / Math.Max(1, inn):F0}% (n={inn})");
try
{
    foreach (var fc in CarRentalCompany.CompanyStore.Data.Cars)
        if ((fc.PlateShown ?? "").Replace(" ", "").ToUpperInvariant() == plate)
            Print($"[probe] fleet #{fc.Id} known@{fc.Known?.Source}: E={fc.Known?.Engine} S={fc.Known?.Suspension} T={fc.Known?.Tires} B={fc.Known?.Brakes} X={fc.Known?.Exhaust} body={fc.Known?.Body} int={fc.Known?.Interior} overall={fc.Known?.Overall}");
}
catch (Exception ex) { Print("[probe] fleet ERR " + ex.Message); }
