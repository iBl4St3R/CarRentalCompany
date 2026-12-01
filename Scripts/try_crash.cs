// ZMIENIA SCENĘ. Test "mocny czołowy crash" na danych z pliku: zdjęte części karoserii, szyby, reflektory, opona; uszkodzony przód.
// Czerwony Salem 18177: oryginał -> %TEMP%\crc_test_18177_orig.b64, crash -> crc_test_18177_crash.b64, usunięcie ze sceny, wczytanie.
ulong uid = 18177UL;
string tmp = System.IO.Path.GetTempPath();
var mp = AppDomain.CurrentDomain.GetAssemblies().First(a => a.GetName().Name == "Il2CppMemoryPack.Core").GetType("Il2CppMemoryPack.MemoryPackSerializer");
var ser = mp.GetMethods().First(m => m.Name == "Serialize" && !m.IsGenericMethod && m.GetParameters().Length == 3);
var des = mp.GetMethods().First(m => m.Name == "Deserialize" && !m.IsGenericMethod && m.GetParameters().Length == 3 && m.GetParameters()[1].ParameterType.Name.StartsWith("ReadOnlySpan"));
var spanCtor = des.GetParameters()[1].ParameterType.GetConstructors().First(c => c.GetParameters().Length == 1);
Func<CarSaveData, string> toB64 = s => { var b = (Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<byte>)ser.Invoke(null, new object[] { Il2CppType.Of<CarSaveData>(), s, null }); var m = new byte[b.Length]; for (int i = 0; i < m.Length; i++) m[i] = b[i]; return Convert.ToBase64String(m); };
Func<string, CarSaveData> fromB64 = t => { var back = Convert.FromBase64String(t); var il2 = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<byte>(back.Length); for (int i = 0; i < back.Length; i++) il2[i] = back[i]; return ((Il2CppSystem.Object)des.Invoke(null, new object[] { Il2CppType.Of<CarSaveData>(), spanCtor.Invoke(new object[] { il2 }), null }))?.TryCast<CarSaveData>(); };

CarLoader target = null;
foreach (var c in UnityEngine.Object.FindObjectsOfType<CarLoader>()) if (!string.IsNullOrEmpty(c.CarID) && c.CarUID == uid) target = c;
if (target == null || !target.TryCreateCarSave(out CarSaveData orig)) { Print($"[probe] car {uid} not found, nothing done"); return; }
string origFile = System.IO.Path.Combine(tmp, $"crc_test_{uid}_orig.b64"), crashFile = System.IO.Path.Combine(tmp, $"crc_test_{uid}_crash.b64");
System.IO.File.WriteAllText(origFile, toB64(orig));
var sd = fromB64(System.IO.File.ReadAllText(origFile));
if (sd == null || sd.CarUID != uid) { Print("[probe] verify FAILED, car stays"); return; }

// Zdjęte (brak na aucie): przedni zderzak, maska, oba reflektory, lewy błotnik, lewe przednie drzwi, przednia szyba, szyba lewych przednich drzwi, tylna szyba.
var removeBody = new System.Collections.Generic.HashSet<string> { "bumper_front", "hood", "headlight_left", "headlight_right", "fender_front_left", "door_front_left", "window_front", "window_door_front_left", "window_back" };
// Uszkodzone, ale na aucie: prawy błotnik, prawe przednie drzwi, karoseria.
var damageBody = new System.Collections.Generic.Dictionary<string, double> { { "fender_front_right", 0.15 }, { "door_front_right", 0.40 }, { "body", 0.45 } };
int removed = 0, damaged = 0;
foreach (var cpi in sd.CarParts)
{
    var b = new Il2CppSystem.Object(cpi.Pointer).TryCast<BodyPartState>();
    if (b == null) continue;
    if (removeBody.Contains(b.Id)) { b._IsUnmounted_k__BackingField = true; removed++; }
    else if (damageBody.TryGetValue(b.Id, out var c)) { b._Condition_k__BackingField = (ushort)(65535 * c); b.Dent = (ushort)(65535 * (1 - c)); damaged++; }
}
// Mechanika: zdjęta opona lewego przedniego koła, przednie zawieszenie lewe 10–30%, chłodzenie 5%.
var rnd = new System.Random(18177);
int tire = 0, susp = 0, cool = 0;
foreach (var p in sd.Parts)
{
    if (p.Path == "FLSusp/rim_7/tire") { p.Unmounted = true; tire++; }
    else if (p.Path.StartsWith("FLSusp/")) { p.Condition = (ushort)(65535 * (0.10 + rnd.NextDouble() * 0.20)); susp++; }
    else if (p.Path.StartsWith("#Cooling")) { p.Condition = (ushort)(65535 * 0.05); cool++; }
}
System.IO.File.WriteAllText(crashFile, toB64(sd));
var w = fromB64(System.IO.File.ReadAllText(crashFile));
if (w == null || w.CarUID != uid) { Print("[probe] crash verify FAILED, car stays"); return; }
Print($"[probe] crash data: body removed={removed} damaged={damaged}, tire removed={tire}, FL susp={susp}, cooling={cool}");

string place = target.gameObject.name;
target.DeleteCar(Il2Cpp.DeleteCarReason.Generic);
System.Collections.IEnumerator Run(CarLoader pl, CarSaveData data)
{
    yield return new WaitForSeconds(0.5f);
    pl.StartCoroutine(pl.LoadCarFromFile(data));
    float t = 10f;
    while (string.IsNullOrWhiteSpace(pl.CarID) && t > 0f) { t -= 0.2f; yield return new WaitForSeconds(0.2f); }
    yield return new WaitForSeconds(1.5f);
    if (pl.TryCreateCarSave(out CarSaveData now))
    {
        var unm = new System.Collections.Generic.List<string>();
        foreach (var cpi in now.CarParts) { var b = new Il2CppSystem.Object(cpi.Pointer).TryCast<BodyPartState>(); if (b != null && b.IsUnmounted) unm.Add(b.Id); }
        foreach (var p in now.Parts) if (p.Unmounted) unm.Add(p.Path);
        MelonLoader.MelonLogger.Msg($"[probe] crash result: {pl.gameObject.name} CarID='{pl.CarID}' CarUID={pl.CarUID} plate='{pl.FrontLicensePlate?.Number}' unmounted={unm.Count}: {string.Join(", ", unm)}");
    }
    else MelonLoader.MelonLogger.Msg($"[probe] crash result: no car in {pl.gameObject.name}");
}
MelonLoader.MelonCoroutines.Start(Run(target, w));
Print($"[probe] deleted from {place}, loading crashed car; result in Latest.log ([probe] crash result)");
