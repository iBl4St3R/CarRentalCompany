// Tylko odczyt: serializacja CarSaveData do bajtów MemoryPackiem gry i z powrotem (bez zmian w scenie). Auto: czarny Mayen (CarUID 18178).
// Konsola nie ma referencji do Il2CppMemoryPack.Core, więc wywołania przez refleksję (mod będzie miał referencję w csproj).
var mp = AppDomain.CurrentDomain.GetAssemblies().First(a => a.GetName().Name == "Il2CppMemoryPack.Core").GetType("Il2CppMemoryPack.MemoryPackSerializer");
var ser = mp.GetMethods().First(m => m.Name == "Serialize" && !m.IsGenericMethod && m.GetParameters().Length == 3);
var des = mp.GetMethods().First(m => m.Name == "Deserialize" && !m.IsGenericMethod && m.GetParameters().Length == 3 && m.GetParameters()[1].ParameterType.Name.StartsWith("ReadOnlySpan"));
Print($"[probe] ser={ser} | des={des} | spanType={des.GetParameters()[1].ParameterType.FullName}");
CarLoader target = null;
foreach (var cl in UnityEngine.Object.FindObjectsOfType<CarLoader>()) if (cl.CarUID == 18178UL) target = cl;
Print($"[probe] target={(target == null ? "null" : target.gameObject.name)}");
if (target != null && target.TryCreateCarSave(out CarSaveData sd))
{
    var bytes = (Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<byte>)ser.Invoke(null, new object[] { Il2CppType.Of<CarSaveData>(), sd, null });
    Print($"[probe] serialized bytes={bytes.Length}");
    var managed = new byte[bytes.Length];
    for (int i = 0; i < managed.Length; i++) managed[i] = bytes[i];
    string b64 = Convert.ToBase64String(managed);
    Print($"[probe] base64 len={b64.Length}");
    var back = Convert.FromBase64String(b64);
    var il2 = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<byte>(back.Length);
    for (int i = 0; i < back.Length; i++) il2[i] = back[i];
    try
    {
        var spanType = des.GetParameters()[1].ParameterType;
        var ctor = spanType.GetConstructors().FirstOrDefault(c => c.GetParameters().Length == 1);
        Print($"[probe] span ctors: {string.Join(" | ", spanType.GetConstructors().Select(c => string.Join(",", c.GetParameters().Select(p => p.ParameterType.Name))))}");
        var span = ctor.Invoke(new object[] { il2 });
        var obj = (Il2CppSystem.Object)des.Invoke(null, new object[] { Il2CppType.Of<CarSaveData>(), span, null });
        var sd2 = obj == null ? null : obj.TryCast<CarSaveData>();
        Print($"[probe] deserialized: {(sd2 == null ? "null" : $"CarID={sd2.CarID} cfg={sd2.Config} CarUID={sd2.CarUID} parts={sd2.Parts?.Length} carParts={sd2.CarParts?.Length} plate={sd2.FactoryLicensePlateNumber} mileage={sd2.CarInfoData?.Mileage} color={sd2.FactoryColor}")}");
    }
    catch (Exception ex) { Print("[probe] deserialize ERR " + (ex.InnerException ?? ex)); }
}
