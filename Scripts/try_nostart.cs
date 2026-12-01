// ZMIENIA SCENĘ. OpenQuestions 3: która usterka unieruchamia auto. Zielony Mayen 18176, dane z %TEMP%\crc_test_18176_orig.b64 (sprawne).
// Dla każdego wariantu: dane z oryginału + jedna zmiana -> DeleteCar -> LoadCarFromFile -> CarHelper.CheckEngineState (bez aktualizacji). Na końcu oryginał.
ulong uid = 18176UL;
var mp = AppDomain.CurrentDomain.GetAssemblies().First(a => a.GetName().Name == "Il2CppMemoryPack.Core").GetType("Il2CppMemoryPack.MemoryPackSerializer");
var des = mp.GetMethods().First(m => m.Name == "Deserialize" && !m.IsGenericMethod && m.GetParameters().Length == 3 && m.GetParameters()[1].ParameterType.Name.StartsWith("ReadOnlySpan"));
var spanCtor = des.GetParameters()[1].ParameterType.GetConstructors().First(c => c.GetParameters().Length == 1);
string origText = System.IO.File.ReadAllText(System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"crc_test_{uid}_orig.b64"));
Func<CarSaveData> fresh = () => { var back = Convert.FromBase64String(origText); var il2 = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<byte>(back.Length); for (int i = 0; i < back.Length; i++) il2[i] = back[i]; return ((Il2CppSystem.Object)des.Invoke(null, new object[] { Il2CppType.Of<CarSaveData>(), spanCtor.Invoke(new object[] { il2 }), null })).TryCast<CarSaveData>(); };
Func<string, string> nameOf = path => { var s = path.Split('/'); var n = s[s.Length - 1]; int k = n.IndexOf('('); return k > 0 ? n.Substring(0, k) : n; };
Action<CarSaveData, string, double> setName = (d, name, c) => { foreach (var p in d.Parts) if (nameOf(p.Path) == name) p.Condition = (ushort)(65535 * c); };
Action<CarSaveData, string> unmountName = (d, name) => { foreach (var p in d.Parts) if (nameOf(p.Path) == name) p.Unmounted = true; };
Action<CarSaveData, string, double> setGroup = (d, prefix, c) => { foreach (var p in d.Parts) if (p.Path.StartsWith(prefix)) p.Condition = (ushort)(65535 * c); };

var variants = new System.Collections.Generic.List<(string, Action<CarSaveData>)>
{
    ("orig (control)", d => { }),
    ("flag CarWorkingState=No only", d => d.CarWorkingState = Il2Cpp.CarWorking.No),
    ("battery cond 0", d => setName(d, "akumulator", 0)),
    ("battery unmounted", d => unmountName(d, "akumulator")),
    ("starter cond 0", d => setName(d, "r4_rozrusznik_1", 0)),
    ("spark plugs cond 0", d => setName(d, "swieca_2", 0)),
    ("ignition coil cond 0", d => setName(d, "cewka_1", 0)),
    ("fuel pump cond 0", d => setName(d, "pompa_1", 0)),
    ("fuel filter cond 0", d => setName(d, "filtr_paliwa_1", 0)),
    ("ECU cond 0", d => setName(d, "ecu_1", 0)),
    ("timing chain cond 0", d => setName(d, "i4_lancuch", 0)),
    ("injectors cond 0", d => setName(d, "i4_wtrysk", 0)),
    ("all engine 20%", d => setGroup(d, "engine25_i4", 0.20)),
    ("all engine 10%", d => setGroup(d, "engine25_i4", 0.10)),
    ("all engine 3%", d => setGroup(d, "engine25_i4", 0.03)),
    ("fuses+relays cond 0", d => { foreach (var n in new[] { "fuseMedium_1", "fuseMedium_2", "fuseMedium_3", "relay_1", "relay_2", "relay_3" }) setName(d, n, 0); }),
    ("orig (restore)", d => { }),
};

CarLoader place = null;
foreach (var c in UnityEngine.Object.FindObjectsOfType<CarLoader>()) if (!string.IsNullOrEmpty(c.CarID) && c.CarUID == uid) place = c;
if (place == null) { Print($"[probe] car {uid} not found"); return; }
System.Collections.IEnumerator Run(CarLoader pl)
{
    foreach (var (label, change) in variants)
    {
        var d = fresh();
        change(d);
        if (!string.IsNullOrEmpty(pl.CarID)) pl.DeleteCar(Il2Cpp.DeleteCarReason.Generic);
        yield return new WaitForSeconds(0.5f);
        pl.StartCoroutine(pl.LoadCarFromFile(d));
        float t = 10f;
        while (string.IsNullOrWhiteSpace(pl.CarID) && t > 0f) { t -= 0.2f; yield return new WaitForSeconds(0.2f); }
        yield return new WaitForSeconds(1.0f);
        string es = "?"; float avg = -9f;
        try { es = Il2Cpp.CarHelper.CheckEngineState(pl, false, out avg).ToString(); } catch (Exception ex) { es = "ERR " + ex.Message; }
        MelonLoader.MelonLogger.Msg($"[probe] nostart | {label} | engineState={es} avg={avg:F3} working={pl.CarWorkingState} CarID='{pl.CarID}'");
    }
    MelonLoader.MelonLogger.Msg("[probe] nostart done");
}
MelonLoader.MelonCoroutines.Start(Run(place));
Print($"[probe] nostart started: {variants.Count} variants, results in Latest.log");
