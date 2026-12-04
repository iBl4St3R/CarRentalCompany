// Tylko odczyt: zastosowania wolnych aut i wygląd (Visual), od którego zależy wynajem na uroczystość (próg 0,9).
var d = CarRentalCompany.CompanyStore.Data;
foreach (var c in d.Cars.Where(c => c.Kind == CarRentalCompany.FleetKind.Rental))
{
    var cond = CarRentalCompany.CarWear.Analyze(c.SaveData);
    Print($"[probe] #{c.Id} {c.CarId} {c.PlateShown} {c.State} uses=[{string.Join(",", CarRentalCompany.Usages.Of(c.CarId))}] visual={cond.Visual:0.000} dust={c.Dust:0.00}");
}
Print($"[probe] missed today: {string.Join(", ", d.MissedToday.Select(kv => kv.Key + "=" + kv.Value))}");
