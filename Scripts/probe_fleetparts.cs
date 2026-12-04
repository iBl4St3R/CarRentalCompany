// Tylko odczyt: stan części aut floty z danych w pliku (wear.md, balans 2026-12-02): układy, najgorsze części, ogniska, etykiety, przebieg wynajmów.
var D = CarRentalCompany.CompanyStore.Data;
Print($"[probe] day {CarRentalCompany.GameClock.FormatMin(CarRentalCompany.GameClock.TotalMinutes)} balance={D.Balance}");
foreach (var c in D.Cars.Where(c => c.Kind == CarRentalCompany.FleetKind.Rental))
{
    var sd = string.IsNullOrEmpty(c.SaveData) ? null : CarRentalCompany.CarBridge.Deserialize(c.SaveData);
    if (sd == null) { Print($"[probe] #{c.Id} {c.PlateShown} {c.State} no data"); continue; }
    var worst = sd.Parts.Where(p => !p.Unmounted && p.Condition < 0.80 * 65535).OrderBy(p => p.Condition).Select(p => $"{CarRentalCompany.WearChain.IdOf(p.Path)} {p.Condition * 100 / 65535}").ToList();
    Print($"[probe] #{c.Id} {c.PlateShown} {c.State} rented={c.TimesRented} earned={c.Earned} price/day={CarRentalCompany.Simulation.PricePerDay(c)} | {CarRentalCompany.WearChain.Summary(sd)}");
    Print($"[probe]    <80%: {worst.Count} [{string.Join(", ", worst.Take(14))}] faults={c.Faults.Count} labels=[{string.Join(", ", c.Labels)}]");
}
