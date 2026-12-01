// Tylko odczyt: ile części każdego auta w scenie ma PartState.Examined (raport "znany stan" z wiedzy mechanika, decyzja użytkownika 2026-11-30).
foreach (var cl in UnityEngine.Object.FindObjectsOfType<CarLoader>())
{
    if (string.IsNullOrEmpty(cl.CarID)) continue;
    if (!cl.TryCreateCarSave(out CarSaveData sd)) { Print($"[probe] {cl.CarID} no save"); continue; }
    int n = sd.Parts.Length, ex = 0;
    var groups = new System.Collections.Generic.Dictionary<string, (int n, int e)>();
    var exList = new System.Collections.Generic.List<string>();
    for (int i = 0; i < n; i++)
    {
        var p = sd.Parts[i];
        string path = p.Path ?? ""; int k = path.IndexOf('/'); string g = k > 0 ? path.Substring(0, k) : path;
        groups.TryGetValue(g, out var t); groups[g] = (t.n + 1, t.e + (p.Examined ? 1 : 0));
        if (p.Examined) { ex++; if (exList.Count < 10) exList.Add(path.Split('/').Last() + "=" + p.Condition); }
    }
    Print($"[probe] {cl.CarID} uid={cl.CarUID} parts={n} examined={ex}");
    Print($"[probe]   groups: {string.Join(", ", groups.Where(kv => kv.Value.e > 0).Select(kv => kv.Key + "=" + kv.Value.e + "/" + kv.Value.n))}");
    Print($"[probe]   examined: {string.Join(", ", exList)}");
}
