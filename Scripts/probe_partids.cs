// Tylko odczyt: pełna lista Id części karoserii/wnętrza i ścieżek części mechanicznych (szyby, światła, koła) czerwonego Salema 18177.
CarLoader cl = null;
foreach (var c in UnityEngine.Object.FindObjectsOfType<CarLoader>()) if (!string.IsNullOrEmpty(c.CarID) && c.CarUID == 18177UL) cl = c;
if (cl == null || !cl.TryCreateCarSave(out CarSaveData sd)) { Print("[probe] not found"); return; }
var ids = new System.Collections.Generic.List<string>();
foreach (var cpi in sd.CarParts) { var o = new Il2CppSystem.Object(cpi.Pointer); var b = o.TryCast<BodyPartState>(); if (b != null) { ids.Add($"{b.Id}(v{b.Variant})"); continue; } var it = o.TryCast<InteriorPartState>(); if (it != null) { ids.Add("INT:" + it.Id); continue; } var lp = o.TryCast<LicensePlatePartState>(); if (lp != null) ids.Add($"PLATE:{lp.Id}='{lp.Number}'"); }
Print($"[probe] CarParts ({ids.Count}): {string.Join(", ", ids)}");
var groups = new System.Collections.Generic.Dictionary<string, int>();
var interesting = new System.Collections.Generic.List<string>();
foreach (var p in sd.Parts)
{
    string g = p.Path.Contains("/") ? p.Path.Substring(0, p.Path.IndexOf('/')) : "(root)";
    groups[g] = groups.TryGetValue(g, out var v) ? v + 1 : 1;
    string low = p.Path.ToLower();
    if (low.Contains("szyb") || low.Contains("glass") || low.Contains("window") || low.Contains("lamp") || low.Contains("light") || low.Contains("reflek") || low.Contains("opona") || low.Contains("tire") || low.Contains("felga") || low.Contains("rim") || low.Contains("kolo") || low.Contains("wheel")) interesting.Add(p.Path);
}
Print($"[probe] Parts groups: {string.Join(", ", groups.Select(kv => kv.Key + "=" + kv.Value))}");
Print($"[probe] interesting paths ({interesting.Count}): {string.Join(" | ", interesting)}");
Print($"[probe] Wheels: {string.Join(" | ", sd.Wheels.Select(w => $"rim={w.RimSize} tire={w.TireSize} width={w.Width}"))}");
