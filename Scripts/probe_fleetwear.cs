// Tylko odczyt: karty floty po nowym zużyciu (wear.md, G52–G55): stan, etykiety, ogniska, wynajem.
var D = CarRentalCompany.CompanyStore.Data;
Print($"[probe] wear={D.WearLevel} breakdown={D.BreakdownLevel} balance={D.Balance} cars={D.Cars.Count}");
foreach (var c in D.Cars) Print($"[probe] #{c.Id} {c.PlateShown} {c.Kind} {c.State} hold={c.OnHold} auto={c.AutoEnable} rented={c.TimesRented} crit='{c.Critical}' labels=[{string.Join(", ", c.Labels)}] faults=[{string.Join(", ", c.Faults ?? new System.Collections.Generic.List<string>())}] rental={(c.Rental == null ? "-" : c.Rental.Usage + " " + c.Rental.Days + "d")}");
