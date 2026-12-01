// ZMIENIA SCENĘ (zapisz grę przed). Test wyciągnięcia: auto z pliku %TEMP%\crc_test_18178.b64 na wolne miejsce gry (LoadCarFromFile(CarSaveData)).
ulong uid = 18178UL;
string file = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"crc_test_{uid}.b64");
if (!System.IO.File.Exists(file)) { Print($"[probe] no file {file}"); return; }
foreach (var cl in UnityEngine.Object.FindObjectsOfType<CarLoader>()) if (!string.IsNullOrEmpty(cl.CarID) && cl.CarUID == uid) { Print($"[probe] car {uid} already in scene ({cl.gameObject.name}), nothing done"); return; }
var mp = AppDomain.CurrentDomain.GetAssemblies().First(a => a.GetName().Name == "Il2CppMemoryPack.Core").GetType("Il2CppMemoryPack.MemoryPackSerializer");
var des = mp.GetMethods().First(m => m.Name == "Deserialize" && !m.IsGenericMethod && m.GetParameters().Length == 3 && m.GetParameters()[1].ParameterType.Name.StartsWith("ReadOnlySpan"));
var spanCtor = des.GetParameters()[1].ParameterType.GetConstructors().First(c => c.GetParameters().Length == 1);
var back = Convert.FromBase64String(System.IO.File.ReadAllText(file));
var il2 = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<byte>(back.Length);
for (int i = 0; i < back.Length; i++) il2[i] = back[i];
var sd = ((Il2CppSystem.Object)des.Invoke(null, new object[] { Il2CppType.Of<CarSaveData>(), spanCtor.Invoke(new object[] { il2 }), null }))?.TryCast<CarSaveData>();
if (sd == null) { Print("[probe] deserialize failed"); return; }
var place = Il2CppCMS.Garage.CarLoaderPlaces.Get().GetPlaceForLoadCar();
if (place == null) { Print("[probe] no free place"); return; }
Print($"[probe] loading {sd.CarID} uid={sd.CarUID} into {place.gameObject.name}");
System.Collections.IEnumerator Wait(CarLoader pl)
{
    float t = 10f;
    while (string.IsNullOrWhiteSpace(pl.CarID) && t > 0f) { t -= 0.2f; yield return new WaitForSeconds(0.2f); }
    yield return new WaitForSeconds(1f);
    string fr = "?", rr = "?";
    try { fr = pl.FrontLicensePlate?.Number; rr = pl.RearLicensePlate?.Number; } catch { }
    MelonLoader.MelonLogger.Msg($"[probe] restore result: {pl.gameObject.name} CarID='{pl.CarID}' CarUID={pl.CarUID} plates='{fr}'/'{rr}' loaded={pl.IsCarLoaded()}");
}
place.StartCoroutine(place.LoadCarFromFile(sd)); // korutyna IL2CPP: startuje ją sam CarLoader (MonoBehaviour gry)
MelonLoader.MelonCoroutines.Start(Wait(place));
Print("[probe] load started, result in Latest.log ([probe] restore result)");
