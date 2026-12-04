// Tylko odczyt: szansa wynajmu na godzinę dla każdego wolnego auta (Simulation.Arrivals) i stan zegara symulacji.
var d = CarRentalCompany.CompanyStore.Data;
long now = CarRentalCompany.GameClock.TotalMinutes;
var S = typeof(CarRentalCompany.Simulation);
var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
Func<string, CarRentalCompany.FleetCar, double> call = (n, c) => (double)S.GetMethod(n, bf).Invoke(null, new object[] { c });
Print($"[probe] now {CarRentalCompany.GameClock.FormatMin(now)} lastSim {CarRentalCompany.GameClock.FormatMin(d.LastSimMin)} active={CarRentalCompany.Economy.IsActive} rep={CarRentalCompany.Simulation.ReputationMult:0.000} fame={CarRentalCompany.Marketing.FameMult:0.000}");
double sum = 0;
foreach (var c in d.Cars.Where(c => c.Kind == CarRentalCompany.FleetKind.Rental))
{
    var uses = CarRentalCompany.Usages.Of(c.CarId);
    double trend = uses.Average(u => CarRentalCompany.Simulation.TrendOf(u));
    double pm = call("PriceMult", c), lm = call("LabelMult", c);
    double p = CarRentalCompany.Simulation.BaseRentChancePerHour * trend * CarRentalCompany.Simulation.ReputationMult * CarRentalCompany.Marketing.FameMult * pm * lm;
    sum += p;
    Print($"[probe] #{c.Id} {c.CarId} uses=[{string.Join(",", uses)}] trend={trend:0.00} price={pm:0.00} label={lm:0.00} p/h={p:0.0000} per day(14h)={p * 14:0.00}");
}
Print($"[probe] expected rentals per day, all free cars: {sum * 14:0.00}");
