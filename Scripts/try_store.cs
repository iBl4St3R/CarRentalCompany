// ZMIENIA SCENĘ (zapisz grę przed). Test rejestracji: dane czarnego Mayena (CarUID 18178) do pliku, sprawdzenie odczytu pliku, dopiero potem usunięcie auta ze sceny.
// Plik testowy poza folderem gry: %TEMP%\crc_test_18178.b64
ulong uid = 18178UL;
string file = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"crc_test_{uid}.b64");
var mp = AppDomain.CurrentDomain.GetAssemblies().First(a => a.GetName().Name == "Il2CppMemoryPack.Core").GetType("Il2CppMemoryPack.MemoryPackSerializer");
var ser = mp.GetMethods().First(m => m.Name == "Serialize" && !m.IsGenericMethod && m.GetParameters().Length == 3);
var des = mp.GetMethods().First(m => m.Name == "Deserialize" && !m.IsGenericMethod && m.GetParameters().Length == 3 && m.GetParameters()[1].ParameterType.Name.StartsWith("ReadOnlySpan"));
var spanCtor = des.GetParameters()[1].ParameterType.GetConstructors().First(c => c.GetParameters().Length == 1);
CarLoader target = null;
foreach (var cl in UnityEngine.Object.FindObjectsOfType<CarLoader>()) if (!string.IsNullOrEmpty(cl.CarID) && cl.CarUID == uid) target = cl;
if (target == null) { Print($"[probe] car {uid} not found, nothing done"); return; }
if (!target.TryCreateCarSave(out CarSaveData sd) || sd == null) { Print("[probe] TryCreateCarSave failed, nothing done"); return; }
var bytes = (Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<byte>)ser.Invoke(null, new object[] { Il2CppType.Of<CarSaveData>(), sd, null });
var managed = new byte[bytes.Length];
for (int i = 0; i < managed.Length; i++) managed[i] = bytes[i];
System.IO.File.WriteAllText(file, Convert.ToBase64String(managed));
// Kontrakt: auto znika ze sceny dopiero, gdy plik da się odczytać i zdeserializować do tego samego auta.
var back = Convert.FromBase64String(System.IO.File.ReadAllText(file));
var il2 = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<byte>(back.Length);
for (int i = 0; i < back.Length; i++) il2[i] = back[i];
var sd2 = ((Il2CppSystem.Object)des.Invoke(null, new object[] { Il2CppType.Of<CarSaveData>(), spanCtor.Invoke(new object[] { il2 }), null }))?.TryCast<CarSaveData>();
if (sd2 == null || sd2.CarUID != uid || sd2.CarID != sd.CarID) { Print("[probe] verify FAILED, car stays in scene"); return; }
Print($"[probe] saved {back.Length} bytes to {file}, verify OK ({sd2.CarID} cfg={sd2.Config} uid={sd2.CarUID})");
string name = target.gameObject.name;
target.DeleteCar(Il2Cpp.DeleteCarReason.Generic);
Print($"[probe] DeleteCar called on {name}; CarID now '{target.CarID}' loaded={target.IsCarLoaded()}");
