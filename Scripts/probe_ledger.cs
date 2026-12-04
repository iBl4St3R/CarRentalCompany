// Księga firmy od dnia 97: suma per rodzaj wpisu (pierwsze słowa tekstu).
var D = CarRentalCompany.CompanyStore.Data;
long from = 96 * 24;
var g = D.Ledger.Where(e => e.Hour >= from).GroupBy(e => { var t = e.Text; int i = t.IndexOf(':'); return i > 0 ? t.Substring(0, i) : t; }).Select(x => (k: x.Key, n: x.Count(), s: x.Sum(e => e.Amount))).OrderBy(x => x.s);
foreach (var x in g) Print($"[probe] {x.s,9} x{x.n} {x.k}");
Print($"[probe] total {D.Ledger.Where(e => e.Hour >= from).Sum(e => e.Amount)} entries {D.Ledger.Count} oldest {CarRentalCompany.GameClock.Format(D.Ledger.Count > 0 ? D.Ledger[0].Hour : -1)}");
