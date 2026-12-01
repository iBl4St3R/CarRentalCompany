// Tylko odczyt: stan firmy CarRentalCompany (dane moda w pamięci).
var d = CarRentalCompany.CompanyStore.Data;
long now = CarRentalCompany.GameClock.TotalMinutes;
Print($"[probe] {CarRentalCompany.GameClock.FormatMin(now)} ready={CarRentalCompany.CompanyStore.Ready} '{d.Name}' founded={d.Founded} balance={d.Balance} fame={d.Fame:0.0} active={CarRentalCompany.Economy.IsActive} why='{CarRentalCompany.Economy.DisabledReason()}'");
Print($"[probe] drivers={d.Employees.Count} crews={CarRentalCompany.Simulation.Crews} busy={CarRentalCompany.Simulation.CrewsBusy} jobs={d.Jobs.Count} yard={d.Cars.Count}/{CarRentalCompany.CompanyStore.Capacity} reviews={d.Reviews.Count} rating={CarRentalCompany.Simulation.Rating:0.00} ads=[{string.Join(",", d.Ads)}]");
Print($"[probe] trends: {string.Join(", ", d.Trend.Select(kv => kv.Key + "=" + kv.Value.ToString("0.00")))} missed: {string.Join(", ", d.MissedToday.Select(kv => kv.Key + "=" + kv.Value))}");
Print($"[probe] wait7d={CarRentalCompany.Simulation.AvgWait7d(now):0} longestToday={CarRentalCompany.Simulation.LongestWaitToday(now)} workload={CarRentalCompany.Simulation.Workload3d(now)}%");
foreach (var c in d.Cars) Print($"[probe] #{c.Id} {c.Name} {c.PlateShown} {c.Kind} {c.State} hold={c.OnHold} crit='{c.Critical}' price={CarRentalCompany.Simulation.PricePerDay(c)} ({c.PricePct}%) rented={c.TimesRented} earned={c.Earned} labels=[{string.Join("; ", c.Labels)}] rental={(c.Rental == null ? "-" : c.Rental.Customer + " " + c.Rental.Usage + " " + c.Rental.Days + "d end " + CarRentalCompany.GameClock.FormatMin(c.Rental.EndMin))}");
