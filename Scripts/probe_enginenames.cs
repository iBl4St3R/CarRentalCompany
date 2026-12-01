// Tylko odczyt: nazwy części silnika i osprzętu z pliku oryginału zielonego Mayena (%TEMP%\crc_test_18176_orig.b64).
var mp = AppDomain.CurrentDomain.GetAssemblies().First(a => a.GetName().Name == "Il2CppMemoryPack.Core").GetType("Il2CppMemoryPack.MemoryPackSerializer");
var des = mp.GetMethods().First(m => m.Name == "Deserialize" && !m.IsGenericMethod && m.GetParameters().Length == 3 && m.GetParameters()[1].ParameterType.Name.StartsWith("ReadOnlySpan"));
var spanCtor = des.GetParameters()[1].ParameterType.GetConstructors().First(c => c.GetParameters().Length == 1);
var back = Convert.FromBase64String(System.IO.File.ReadAllText(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "crc_test_18176_orig.b64")));
var il2 = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<byte>(back.Length);
for (int i = 0; i < back.Length; i++) il2[i] = back[i];
var sd = ((Il2CppSystem.Object)des.Invoke(null, new object[] { Il2CppType.Of<CarSaveData>(), spanCtor.Invoke(new object[] { il2 }), null })).TryCast<CarSaveData>();
var names = sd.Parts.Where(p => !p.Path.Contains("Susp/")).Select(p => { var s = p.Path.Split('/'); return s[s.Length - 1]; }).Select(n => { int k = n.IndexOf('('); return k > 0 ? n.Substring(0, k) : n; }).Distinct().ToList();
Print($"[probe] non-suspension part names ({names.Count}): {string.Join(", ", names)}");
Print($"[probe] groups: {string.Join(", ", sd.Parts.Select(p => p.Path.Contains("/") ? p.Path.Substring(0, p.Path.IndexOf('/')) : p.Path).Distinct())}");
