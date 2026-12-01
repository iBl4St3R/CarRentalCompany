// Economy.cs
// Konto firmy, stan firmy, rozliczenie o 06:00, przelewy, rozbudowa placu, likwidacja (Docs/Design/economy.md).
// Każda akcja gracza zwraca "" albo komunikat (angielski). Pieniądze nie mogą zniknąć: zmiana salda i zapis razem, bank po udanym zapisie.

using System;
using System.Linq;

namespace CarRentalCompany
{
    public static class Economy
    {
        public const long DriverWagePerDay = 120;
        public const long TowCost = 300;

        public const int BillingHourOfDay = 6;
        public const int MinDrivers = 2;
        public const int MaxLedger = 100;
        public const int ScrollPopupId = 200;   // stały pasek gry (CarStorage.md 9)

        private static CompanyData D => CompanyStore.Data;

        // ── Wymagania i stan ──────────────────────────────────────────────
        public static int RentalCars => D.Cars.Count(c => c.Kind == FleetKind.Rental);



        // Auto robocze liczy się, gdy stoi na placu i nie ma awarii (economy.md 2.4, rentals.md 4.3).
        public static int WorkCarsReady => D.Cars.Count(c => c.Kind == FleetKind.Work && c.State == FleetState.Available && string.IsNullOrEmpty(c.Critical));
        public static int Drivers => D.Employees.Count;

        /// <summary>Dlaczego firma nie przyjmuje klientów ("" = Active). Kolejność: zamknięta, dług, minimum ludzi i aut.</summary>
        public static string DisabledReason()
        {
            if (D.Closed) return "The company is closed.";
            if (D.Balance < 0) return "The company account is below zero. Transfer money in Finance.";
            if (Drivers < MinDrivers) return $"Hire at least {MinDrivers} drivers.";
            if (WorkCarsReady < 1) return "Register at least 1 work car and keep it in the yard.";
            return "";
        }

        public static bool IsActive => DisabledReason() == "";

        public static long DailyCosts => Drivers * DriverWagePerDay + Marketing.DailyCost;
        public static long WeeklyInsurance => Incidents.WeeklyCostAll;

        public static long YardExpandCost => 7500L * Math.Max(1, D.YardLevel);

        // ── Historia ──────────────────────────────────────────────────────
        public static void Book(string text, long amount)
        {
            D.Ledger.Add(new LedgerEntry { Hour = GameClock.TotalHours, Text = text, Amount = amount });
            if (D.Ledger.Count > MaxLedger) D.Ledger.RemoveRange(0, D.Ledger.Count - MaxLedger);
        }

        // ── Rozliczenie dzienne (economy.md 4) ──────────────────────────────
        /// <summary>Co sekundę w garażu: każda minięta 06:00 od ostatniego rozliczenia (sen i przewijanie czasu też). True = coś rozliczono.</summary>
        /// <summary>untilHour >= 0: rozliczenie tylko do tej godziny gry (Simulation.ProcessStep, kolejność zdarzeń w historii przy przewijaniu czasu).</summary>
        public static bool TickBilling(long untilHour = -1)
        {
            if (!CompanyStore.Ready || !D.Founded) return false;
            long now = untilHour >= 0 ? untilHour : GameClock.TotalHours;
            if (now < 0) return false;
            if (D.LastBillingHour < 0)
            {
                // Pierwszy raz: ostatnia minięta 06:00, bez opłat wstecz.
                D.LastBillingHour = LastBillingAtOrBefore(now);
                CompanyStore.Save();
                return false;
            }
            bool any = false;
            int guard = 0;
            while (D.LastBillingHour + 24 <= now && guard++ < 400)
            {
                D.LastBillingHour += 24;
                long wages = Drivers * DriverWagePerDay;
                if (wages > 0)
                {
                    D.Balance -= wages;
                    Book($"Wages ({Drivers} drivers)", -wages);
                }
                Marketing.DailyTick();
                if ((D.LastBillingHour / 24) % 7 == 0) Incidents.WeeklyTick();   // dzień 0 gry = poniedziałek (GameInternals.md "Czas gry")
                any = true;
                CarRentalPlugin.Log.Msg($"[CRC:ECO] daily billing {GameClock.Format(D.LastBillingHour)}: wages {wages}, balance {D.Balance}");
            }
            if (any) CompanyStore.Save();
            return any;
        }

        private static long LastBillingAtOrBefore(long hour)
        {
            long day = hour / 24, at = day * 24 + BillingHourOfDay;
            return at <= hour ? at : at - 24;
        }

        // ── Przelewy (vision.md 11) ─────────────────────────────────────────
        public static string Deposit(long amount)
        {
            if (amount <= 0) return "Enter an amount.";
            string reason;
            try { if (!BlastCoreOS.BlastCoreBankAPI.TryCharge(FleetService.BankModId, amount, $"Transfer to {D.Name}", out reason)) return string.IsNullOrEmpty(reason) ? "Payment failed." : reason; }
            catch (Exception ex) { CarRentalPlugin.Log.Warning($"[CRC:BANK] deposit failed: {ex.Message}"); return "Bank is not available."; }
            D.Balance += amount;
            Book("Transfer from your bank account", amount);
            if (!CompanyStore.Save())
            {
                D.Balance -= amount; D.Ledger.RemoveAt(D.Ledger.Count - 1);
                try { BlastCoreOS.BlastCoreBankAPI.Credit(FleetService.BankModId, amount, $"Refund from {D.Name}"); } catch { }
                return "Could not save company data. Money returned.";
            }
            CarRentalPlugin.Log.Msg($"[CRC:BANK] deposit {amount}, company balance {D.Balance}");
            return "";
        }

        public static string Withdraw(long amount)
        {
            if (amount <= 0) return "Enter an amount.";
            if (amount > D.Balance) return $"The company has only ${Math.Max(0, D.Balance):N0}.";
            D.Balance -= amount;
            Book("Transfer to your bank account", -amount);
            if (!CompanyStore.Save()) { D.Balance += amount; D.Ledger.RemoveAt(D.Ledger.Count - 1); return "Could not save company data."; }
            bool ok = false;
            try { ok = BlastCoreOS.BlastCoreBankAPI.Credit(FleetService.BankModId, amount, $"Transfer from {D.Name}"); } catch (Exception ex) { CarRentalPlugin.Log.Warning($"[CRC:BANK] withdraw failed: {ex.Message}"); }
            if (!ok)
            {
                D.Balance += amount; D.Ledger.RemoveAt(D.Ledger.Count - 1); CompanyStore.Save();
                return "The bank did not accept the transfer.";
            }
            CarRentalPlugin.Log.Msg($"[CRC:BANK] withdraw {amount}, company balance {D.Balance}");
            return "";
        }

        // ── Opłaty z konta firmy (laweta, rozbudowa) ─────────────────────────
        /// <summary>Pobranie z konta firmy (nie poniżej zera). "" = pobrano i zapisano.</summary>
        public static string Pay(long amount, string what)
        {
            if (amount > D.Balance) return $"Not enough money on the company account for {what} (${amount:N0}).";
            D.Balance -= amount;
            Book(what, -amount);
            if (!CompanyStore.Save()) { D.Balance += amount; D.Ledger.RemoveAt(D.Ledger.Count - 1); return "Could not save company data."; }
            return "";
        }

        public static string ExpandYard()
        {
            long cost = YardExpandCost;
            string err = Pay(cost, $"Yard expansion to {5 * (D.YardLevel + 1)} cars");
            if (err != "") return err;
            D.YardLevel++;
            if (!CompanyStore.Save()) CarRentalPlugin.Log.Warning("[CRC:ECO] yard level save failed");
            CarRentalPlugin.Log.Msg($"[CRC:ECO] yard level {D.YardLevel} ({CompanyStore.Capacity} cars) for {cost}");
            return "";
        }

        // ── Stan firmy ───────────────────────────────────────────────────
        public static string SetClosed(bool closed)
        {
            D.Closed = closed;
            if (!CompanyStore.Save()) { D.Closed = !closed; return "Could not save company data."; }
            CarRentalPlugin.Log.Msg($"[CRC:ECO] company {(closed ? "closed" : "opened")} by the player");
            return "";
        }

        public static string CanLiquidate()
        {
            if (D.Cars.Count > 0) return "Unregister all cars first.";
            if (D.Employees.Count > 0) return "Dismiss all employees first.";
            if (D.Balance < 0) return "Pay the company debt first.";
            return "";
        }

        /// <summary>Likwidacja: saldo firmy na konto bankowe, firma znika (strona wraca do zakładania).</summary>
        public static string Liquidate()
        {
            string why = CanLiquidate();
            if (why != "") return why;
            long rest = D.Balance;
            if (rest > 0)
            {
                bool ok = false;
                try { ok = BlastCoreOS.BlastCoreBankAPI.Credit(FleetService.BankModId, rest, $"Liquidation of {D.Name}"); } catch { }
                if (!ok) return "The bank did not accept the transfer.";
            }
            string name = D.Name;
            var fresh = new CompanyData { NextCarId = D.NextCarId, NextEmployeeId = D.NextEmployeeId };
            var old = CompanyStore.Data;
            CompanyStore.Replace(fresh);
            if (!CompanyStore.Save()) { CompanyStore.Replace(old); return "Could not save company data."; }
            CarRentalPlugin.Log.Msg($"[CRC:ECO] company '{name}' liquidated, {rest} returned to the bank");
            return "";
        }

        // ── Stały pasek przy ujemnym saldzie (vision.md 11) ─────────────────────
        private static bool _barShown;

        public static void UpdateDebtBar()
        {
            bool want = CompanyStore.Ready && D.Founded && D.Balance < 0;
            if (want == _barShown) return;
            try
            {
                var pm = UnityEngine.Object.FindObjectOfType<Il2CppCMS.UI.Popup.PopupManager25>();
                if (pm == null) return;
                if (want) pm.ShowScrollingPopup((byte)ScrollPopupId, $"{D.Name.ToUpperInvariant()}: COMPANY ACCOUNT IS BELOW ZERO. TRANSFER MONEY IN THE FINANCE TAB.", false);
                else pm.HideScrollingPopup((byte)ScrollPopupId, false);
                _barShown = want;
                CarRentalPlugin.Log.Msg($"[CRC:ECO] debt bar {(want ? "shown" : "hidden")} (balance {D.Balance})");
            }
            catch (Exception ex) { CarRentalPlugin.Log.Warning($"[CRC:ECO] debt bar failed: {ex.Message}"); }
        }

        /// <summary>Nowa scena: pasek gry zniknął razem ze sceną, trzeba go pokazać od nowa.</summary>
        public static void ResetDebtBar() => _barShown = false;
    }
}
