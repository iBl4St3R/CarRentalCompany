// Tylko odczyt (kopia danych, nic nie zapisuje): nowe zużycie (wear.md) na prawdziwych danych auta z floty. Auto naprawione do 100% w pamięci,
// 60 dób wynajmu po 3 doby, co zwrot zgłoszenia klientów. Przy pierwszym zgłoszeniu "naprawa" części poniżej 55%. Sprawdza G53–G55 bez czekania na addtime.
var D = CarRentalCompany.CompanyStore.Data;
var rnd = new System.Random(7);
foreach (var usage in new[] { CarRentalCompany.Usage.Daily, CarRentalCompany.Usage.Offroad })
foreach (var car in D.Cars.Where(c => c.Kind == CarRentalCompany.FleetKind.Rental && c.State != CarRentalCompany.FleetState.Lost).Take(2))
{
    var sd = CarRentalCompany.CarBridge.Deserialize(car.SaveData);
    if (sd == null) { Print($"[probe] #{car.Id} no data"); continue; }
    foreach (var p in sd.Parts) if (!p.Unmounted) p.Condition = 65535;
    var faults = new System.Collections.Generic.List<string>();
    var labels = new System.Collections.Generic.List<string>();
    Print($"[probe] === #{car.Id} {car.PlateShown} {usage} start: {CarRentalCompany.WearChain.Summary(sd)}");
    for (int day = 3; day <= 60; day += 3)
    {
        var log = new System.Collections.Generic.List<string>();
        CarRentalCompany.WearChain.Rental(sd, faults, usage, 3, rnd, log);
        labels = CarRentalCompany.WearChain.Complaints(sd, labels, rnd, log);
        if (log.Count > 0 || day % 15 == 0) Print($"[probe] d{day}: {string.Join("; ", log)} | labels [{string.Join(", ", labels)}]" + (day % 15 == 0 ? " | " + CarRentalCompany.WearChain.Summary(sd) : ""));
        if (labels.Count > 0)
        {
            var bad = sd.Parts.Where(p => !p.Unmounted && p.Condition < 0.55 * 65535).Select(p => $"{CarRentalCompany.WearChain.IdOf(p.Path)} {p.Condition * 100 / 65535}").ToList();
            Print($"[probe] d{day} REPAIR {bad.Count}: {string.Join(", ", bad)}");
            foreach (var p in sd.Parts) if (!p.Unmounted && p.Condition < 0.55 * 65535) p.Condition = 65535;
            faults.RemoveAll(f => true); labels.Clear();
        }
    }
    var blk = sd.Parts.FirstOrDefault(p => (p.Path ?? "").Contains("blok"));
    Print($"[probe] #{car.Id} end: {CarRentalCompany.WearChain.Summary(sd)}, block {(blk == null ? -1 : blk.Condition * 100 / 65535)}%");
}
