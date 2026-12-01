// ZMIENIA SCENĘ. Test "auto spłonęło" na danych z pliku (jak w modzie: auto u klienta istnieje tylko w pliku).
// Zielony Mayen 18176: kopia oryginału -> %TEMP%\crc_test_18176_orig.b64, wrak -> crc_test_18176_wreck.b64, usunięcie ze sceny, wczytanie wraku.
// Wrak: ok. 85% części mechanicznych 0–3%, reszta 25–60% (część ocalała); karoseria 0–5%, wgniecenia 75–100%, rdza; wnętrze 0–3%. Tablice bez zmian.
ulong uid = 18176UL;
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
string origFile = System.IO.Path.Combine(tmp, $"crc_test_{uid}_orig.b64"), wreckFile = System.IO.Path.Combine(tmp, $"crc_test_{uid}_wreck.b64");
System.IO.File.WriteAllText(origFile, toB64(orig));
var sd = fromB64(System.IO.File.ReadAllText(origFile));
if (sd == null || sd.CarUID != uid) { Print("[probe] verify FAILED, car stays"); return; }

var rnd = new System.Random(18176);
Func<double, double, ushort> pct = (a, b) => (ushort)(65535 * (a + rnd.NextDouble() * (b - a)));
int burned = 0, kept = 0;
for (int i = 0; i < sd.Parts.Length; i++)
{
    var p = sd.Parts[i];
    if (rnd.NextDouble() < 0.85) { p.Condition = pct(0.0, 0.03); burned++; } else { p.Condition = pct(0.25, 0.60); kept++; }
    p.Dirtness = pct(0.7, 1.0);
}
int body = 0, inter = 0;
foreach (var cpi in sd.CarParts)
{
    var o = new Il2CppSystem.Object(cpi.Pointer);
    var b = o.TryCast<BodyPartState>();
    if (b != null) { b._Condition_k__BackingField = pct(0.0, 0.05); b.Dent = pct(0.75, 1.0); b.Dust = pct(0.7, 1.0); b._OutsideRustEnabled_k__BackingField = true; body++; continue; }
    var it = o.TryCast<InteriorPartState>();
    if (it != null) { it._Condition_k__BackingField = pct(0.0, 0.03); inter++; }
}
sd.CarWorkingState = Il2Cpp.CarWorking.No;
System.IO.File.WriteAllText(wreckFile, toB64(sd));
var w = fromB64(System.IO.File.ReadAllText(wreckFile));
if (w == null || w.CarUID != uid) { Print("[probe] wreck verify FAILED, car stays"); return; }
Print($"[probe] wreck data: parts burned={burned} kept={kept}, body={body}, interior={inter}; first part cond={w.Parts[0].Condition}");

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
        long sum = 0; for (int i = 0; i < now.Parts.Length; i++) sum += now.Parts[i].Condition;
        MelonLoader.MelonLogger.Msg($"[probe] wreck result: {pl.gameObject.name} CarID='{pl.CarID}' CarUID={pl.CarUID} plate='{pl.FrontLicensePlate?.Number}' avgPart={sum / Math.Max(1, now.Parts.Length) * 100 / 65535}% working={now.CarWorkingState}");
    }
    else MelonLoader.MelonLogger.Msg($"[probe] wreck result: no car in {pl.gameObject.name}");
}
MelonLoader.MelonCoroutines.Start(Run(target, w));
Print($"[probe] deleted from {place}, loading wreck; result in Latest.log ([probe] wreck result)");
