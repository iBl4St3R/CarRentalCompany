// Zadania załóg i kierowcy: dlaczego auto stoi w WaitingPickup / WaitingDelivery.
var D = CarRentalCompany.CompanyStore.Data;
Print($"[probe] now={CarRentalCompany.GameClock.TotalMinutes} ({CarRentalCompany.GameClock.FormatMin(CarRentalCompany.GameClock.TotalMinutes)}) lastSim={D.LastSimMin} ({CarRentalCompany.GameClock.FormatMin(D.LastSimMin)}) jobs={D.Jobs.Count}");
foreach (var j in D.Jobs) Print($"[probe] job car#{j.CarId} {j.Kind} created={CarRentalCompany.GameClock.FormatMin(j.CreatedMin)} start={CarRentalCompany.GameClock.FormatMin(j.StartMin)} oneWay={j.OneWayMin} crew='{j.Crew}' workCar='{j.WorkCar}'");
foreach (var c in D.Cars.Where(c => c.State == CarRentalCompany.FleetState.WaitingPickup || c.State == CarRentalCompany.FleetState.WaitingDelivery)) Print($"[probe] car#{c.Id} {c.PlateShown} {c.State} rental end={(c.Rental == null ? "null" : CarRentalCompany.GameClock.FormatMin(c.Rental.EndMin))}");
