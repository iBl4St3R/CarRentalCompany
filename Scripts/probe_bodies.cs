// Części karoserii aut floty: ile jest, które zdjęte (unmounted), okna.
foreach (var c in CarRentalCompany.CompanyStore.Data.Cars)
{
    try
    {
        var sd = CarRentalCompany.CarBridge.Deserialize(c.SaveData);
        var bodies = new System.Collections.Generic.List<Il2CppCMS.SaveSystem.Containers.Car.BodyPartState>(); foreach (var p in sd.CarParts) { var b = new Il2CppSystem.Object(p.Pointer).TryCast<Il2CppCMS.SaveSystem.Containers.Car.BodyPartState>(); if (b != null) bodies.Add(b); }
        var un = bodies.Where(b => b.IsUnmounted).Select(b => b.Id).ToList();
        Print($"[probe] #{c.Id} {c.PlateShown} {c.State} crit='{c.Critical}' bodies={bodies.Count} unmounted={un.Count} [{string.Join(", ", un)}] labels=[{string.Join(", ", c.Labels)}]");
        Print($"[probe]    ids: {string.Join(" ", bodies.Select(b => b.Id))}");
    }
    catch (Exception ex) { Print($"[probe] #{c.Id} error {ex.Message}"); }
}
