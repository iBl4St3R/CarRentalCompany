// Tylko odczyt: skala stanów części w CarSaveData (Condition, Dirtness, Dent, Dust, Unmounted) dla nowego Mayena 18176 i "niedziałającego" Lacroixa 15427.
foreach (ulong uid in new ulong[] { 18176UL, 15427UL })
{
    CarLoader cl = null;
    foreach (var c in UnityEngine.Object.FindObjectsOfType<CarLoader>()) if (!string.IsNullOrEmpty(c.CarID) && c.CarUID == uid) cl = c;
    if (cl == null || !cl.TryCreateCarSave(out CarSaveData sd)) { Print($"[probe] {uid} not found"); continue; }
    int n = sd.Parts.Length, unm = 0; int minC = int.MaxValue, maxC = 0; long sumC = 0; int maxDirt = 0;
    var low = new System.Collections.Generic.List<string>();
    for (int i = 0; i < n; i++)
    {
        var p = sd.Parts[i];
        if (p.Unmounted) unm++;
        int c = p.Condition; sumC += c; if (c < minC) minC = c; if (c > maxC) maxC = c; if (p.Dirtness > maxDirt) maxDirt = p.Dirtness;
        if (c < 30000 && low.Count < 12) low.Add($"{p.Path.Split('/').Last()}={c}{(p.Unmounted ? "(U)" : "")}");
    }
    Print($"[probe] {uid} {sd.CarID} working={sd.CarWorkingState} Parts={n} unmounted={unm} cond min={minC} max={maxC} avg={sumC / Math.Max(1, n)} maxDirt={maxDirt}");
    Print($"[probe]   low: {string.Join(", ", low)}");
    Print($"[probe]   path examples: {string.Join(" | ", Enumerable.Range(0, Math.Min(6, n)).Select(i => sd.Parts[i].Path))}");
    var kinds = new System.Collections.Generic.Dictionary<string, int>();
    foreach (var cpi in sd.CarParts)
    {
        var cp = new Il2CppSystem.Object(cpi.Pointer); string k = cp.GetIl2CppType().Name; kinds[k] = kinds.TryGetValue(k, out var v) ? v + 1 : 1;
        var b = cp.TryCast<BodyPartState>();
        if (b != null && kinds[k] <= 4) Print($"[probe]   body {b.Id}: cond={b.Condition} dent={b.Dent} dust={b.Dust} wash={b.WashFactor} rust={b.OutsideRustEnabled} unm={b.IsUnmounted}");
        var it = cp.TryCast<InteriorPartState>();
        if (it != null) Print($"[probe]   interior {it.Id}: cond={it.Condition} unm={it.IsUnmounted}");
    }
    Print($"[probe]   CarParts kinds: {string.Join(", ", kinds.Select(kv => kv.Key + "=" + kv.Value))}");
}
