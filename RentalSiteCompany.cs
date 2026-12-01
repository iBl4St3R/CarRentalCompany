// RentalSiteCompany.cs
// Zakładki firmy (etap 4a, Docs/Design/economy.md): Staff (kierowcy, wymagania załóg), Finance (konto firmy, przelewy, historia),
// Company (stan firmy, zamknięcie, rozbudowa placu, likwidacja) i pasek stanu na Flocie.

using System;
using System.Linq;
using BlastCoreOS;
using CMS2026UITKFramework;
using UnityEngine;

namespace CarRentalCompany
{
    public static partial class RentalSite
    {
        private static string Money(long v) => v < 0 ? $"-${-v:N0}" : $"${v:N0}";

        // Pasek stanu firmy nad Flotą: zielony Active albo czerwony powód (economy.md 3).
        private static float StatusBanner(UIPanel panel, BlastCoreWebPageContext ctx, object root, float cx, float cw, float y)
        {
            string why = Economy.DisabledReason();
            bool ok = why == "";
            CrcUi.Box(root, cx, y, cw, 52f, ok ? Ok : Bad, 8f, ok ? OkInk : BadInk, 1f);
            CrcUi.Text(panel, root, ok ? "OPEN" : (CompanyStore.Data.Closed ? "CLOSED" : "NOT WORKING"), cx + 18f, y, 150f, 52f, ok ? OkInk : BadInk, 15, true);
            string text = ok ? "The company is open and can serve customers." : why + " The company does not take new customers.";
            CrcUi.Text(panel, root, text, cx + 170f, y, cw - 190f, 52f, ok ? OkInk : BadInk, 14);
            return y + 52f + Gap;
        }

        // ── Staff (vision.md 4, economy.md 2) ─────────────────────────────────────
        private static float StaffPage(UIPanel panel, BlastCoreWebPageContext ctx, object root, float cx, float cw, float y)
        {
            var d = CompanyStore.Data;
            // rentals.md 1: obciążenie z symulacji dowozów (czas oczekiwania klientów), nie ze sztywnej tabeli.
            y = DeliveryStats(panel, ctx, root, cx, cw, y);
            float tw = (cw - 2 * Gap) / 3f;
            int drivers = Economy.Drivers, cars = Economy.WorkCarsReady;
            Tile(panel, root, cx, y, tw, "DRIVERS", drivers.ToString(), $"{drivers / 2} crew(s) of 2, minimum {Economy.MinDrivers}", drivers < Economy.MinDrivers ? BadInk : Ink);
            Tile(panel, root, cx + tw + Gap, y, tw, "WORK CARS READY", cars.ToString(), "in the yard and starting", cars < 1 ? BadInk : Ink);
            Tile(panel, root, cx + 2 * (tw + Gap), y, tw, "WAGES PER DAY", Money(Economy.DailyCosts), $"${Economy.DriverWagePerDay} per driver, paid at 06:00");
            y += 92f + Gap;
            CrcUi.Text(panel, root, "A crew is 2 drivers and 1 work car. Drivers take the car to the customer and come back in the work car, and pick it up at the end. Crews work from 07:00 to 22:00. Watch the waiting time: when customers wait too long, hire another crew.", cx, y, cw, 44f, Muted, 14, false, TextAnchor.UpperLeft, true);
            y += 54f;
            CrcUi.Text(panel, root, "Drivers", cx, y, 300f, 40f, Ink, 20, true);
            CrcUi.Button(panel, ctx, root, "Hire a driver", cx + cw - 180f, y, 180f, 40f, Brand, BrandHover, Color.white, 14, () => Done(ctx, Staff.Hire(), "New driver hired."));
            y += 56f;
            if (d.Employees.Count == 0)
            {
                CrcUi.Box(root, cx, y, cw, 80f, Card, 10f, Line, 1f);
                CrcUi.Text(panel, root, $"No drivers yet. The company needs at least {Economy.MinDrivers} to work.", cx + 28f, y, cw - 56f, 80f, Muted, 16);
                return StaffExtras(panel, ctx, root, cx, cw, y + 80f + 24f);
            }
            const float h = 96f;
            float colW = (cw - Gap) / 2f;
            int i = 0;
            foreach (var e in d.Employees)
            {
                float x = cx + (i % 2) * (colW + Gap), yy = y + (i / 2) * (h + 12f);
                CrcUi.Box(root, x, yy, colW, h, Card, 10f, Line, 1f);
                if (!CrcUi.Photo(root, Staff.Avatar(e.Avatar), x + 14f, yy + 14f, 68f, 68f, 34f)) CrcUi.Box(root, x + 14f, yy + 14f, 68f, 68f, PhotoBg, 34f);
                CrcUi.Text(panel, root, e.Name, x + 96f, yy + 18f, colW - 230f, 28f, Ink, 17, true);
                CrcUi.Text(panel, root, $"Driver since {GameClock.Format(e.HiredHour)}", x + 96f, yy + 48f, colW - 230f, 22f, Muted, 13);
                int id = e.Id; string name = e.Name;
                CrcUi.Button(panel, ctx, root, "Dismiss", x + colW - 120f, yy + 29f, 104f, 38f, Bad, CrcUi.Hex("#F5CFCF"), BadInk, 13, () => Done(ctx, Staff.Fire(id), $"{name} left the company."));
                i++;
            }
            return StaffExtras(panel, ctx, root, cx, cw, y + ((d.Employees.Count + 1) / 2) * (h + 12f) + 12f);
        }

        // ── Finance (vision.md 11, economy.md 1) ──────────────────────────────────
        private static float FinancePage(UIPanel panel, BlastCoreWebPageContext ctx, object root, float cx, float cw, float y)
        {
            var d = CompanyStore.Data;
            float tw = (cw - 2 * Gap) / 3f;
            long bank = 0;
            try { bank = BlastCoreBankAPI.GetAvailable(); } catch { }
            Tile(panel, root, cx, y, tw, "COMPANY ACCOUNT", Money(d.Balance), d.Balance < 0 ? "below zero: the company is not working" : "available", d.Balance < 0 ? BadInk : Ink);
            Tile(panel, root, cx + tw + Gap, y, tw, "YOUR BANK ACCOUNT", Money(bank), "Redline Bank, available");
            Tile(panel, root, cx + 2 * (tw + Gap), y, tw, "DAILY COSTS", Money(Economy.DailyCosts), Economy.WeeklyInsurance > 0 ? $"at 06:00, plus {Money(Economy.WeeklyInsurance)} insurance on Mondays" : "paid every day at 06:00");
            y += 92f + Gap;

            // Przelewy: jedno pole kwoty, dwa kierunki.
            CrcUi.Box(root, cx, y, cw, 124f, Card, 10f, Line, 1f);
            CrcUi.Text(panel, root, "Transfer money", cx + 24f, y + 14f, 300f, 28f, Ink, 18, true);
            CrcUi.Text(panel, root, "Amount", cx + 24f, y + 52f, 100f, 24f, Muted, 14);
            var tf = CrcUi.TextField(root, cx + 24f, y + 72f, 200f, 40f, "", Color.white, Ink, Line);
            Func<long> amount = () => long.TryParse(new string(CrcUi.FieldValue(tf).Where(char.IsDigit).ToArray()), out var v) ? v : 0;
            CrcUi.Button(panel, ctx, root, "Bank -> Company", cx + 240f, y + 72f, 190f, 40f, Brand, BrandHover, Color.white, 14, () => { long a = amount(); Done(ctx, Economy.Deposit(a), $"{Money(a)} moved to the company account."); });
            CrcUi.Button(panel, ctx, root, "Company -> Bank", cx + 440f, y + 72f, 190f, 40f, Gray, GrayHover, Ink, 14, () => { long a = amount(); Done(ctx, Economy.Withdraw(a), $"{Money(a)} moved to your bank account."); });
            if (d.Balance > 0) CrcUi.Button(panel, ctx, root, $"Withdraw all", cx + 640f, y + 72f, 150f, 40f, Gray, GrayHover, Ink, 14, () => { long a = CompanyStore.Data.Balance; Done(ctx, Economy.Withdraw(a), $"{Money(a)} moved to your bank account."); });
            y += 124f + 24f;

            CrcUi.Text(panel, root, "Company history", cx, y, cw, 30f, Ink, 20, true);
            y += 40f;
            var rows = d.Ledger.AsEnumerable().Reverse().Take(30).ToList();
            if (rows.Count == 0)
            {
                CrcUi.Box(root, cx, y, cw, 64f, Card, 10f, Line, 1f);
                CrcUi.Text(panel, root, "No operations yet.", cx + 24f, y, cw - 48f, 64f, Muted, 15);
                return y + 64f;
            }
            const float rh = 40f;
            CrcUi.Box(root, cx, y, cw, rows.Count * rh + 8f, Card, 10f, Line, 1f);
            float ry = y + 4f;
            foreach (var r in rows)
            {
                CrcUi.Text(panel, root, GameClock.Format(r.Hour), cx + 20f, ry, 150f, rh, Muted, 14);
                CrcUi.Text(panel, root, r.Text, cx + 170f, ry, cw - 360f, rh, Ink, 14);
                CrcUi.Text(panel, root, (r.Amount > 0 ? "+" : "") + Money(r.Amount), cx + cw - 180f, ry, 160f, rh, r.Amount < 0 ? BadInk : OkInk, 15, true, TextAnchor.MiddleRight);
                ry += rh;
            }
            return y + rows.Count * rh + 8f;
        }

        // ── Company (vision.md 11, 12, economy.md 3, 6) ───────────────────────────
        private static float CompanyPage(UIPanel panel, BlastCoreWebPageContext ctx, object root, float cx, float cw, float y)
        {
            var d = CompanyStore.Data;
            y = StatusBanner(panel, ctx, root, cx, cw, y);

            // Otwarta / zamknięta
            CrcUi.Box(root, cx, y, cw, 110f, Card, 10f, Line, 1f);
            CrcUi.Text(panel, root, d.Closed ? "The company is closed" : "The company is open", cx + 24f, y + 16f, cw - 280f, 28f, Ink, 18, true);
            CrcUi.Text(panel, root, "A closed company takes no new customers. Wages and insurance are still paid.", cx + 24f, y + 50f, cw - 280f, 44f, Muted, 14, false, TextAnchor.UpperLeft, true);
            if (d.Closed) CrcUi.Button(panel, ctx, root, "Open the company", cx + cw - 230f, y + 34f, 206f, 42f, Brand, BrandHover, Color.white, 14, () => Done(ctx, Economy.SetClosed(false), "The company is open."));
            else CrcUi.Button(panel, ctx, root, "Close the company", cx + cw - 230f, y + 34f, 206f, 42f, Gray, GrayHover, Ink, 14, () => Done(ctx, Economy.SetClosed(true), "The company is closed."));
            y += 110f + Gap;

            // Plac
            CrcUi.Box(root, cx, y, cw, 110f, Card, 10f, Line, 1f);
            CrcUi.Text(panel, root, $"Yard: {CompanyStore.Capacity} places ({d.Cars.Count} used)", cx + 24f, y + 16f, cw - 280f, 28f, Ink, 18, true);
            CrcUi.Text(panel, root, $"Every car of the company uses a place: rental cars, work cars, cars at customers and cars in your garage. Next level: {CompanyStore.Capacity + 5} places.", cx + 24f, y + 50f, cw - 280f, 44f, Muted, 14, false, TextAnchor.UpperLeft, true);
            CrcUi.Button(panel, ctx, root, $"Expand for {Money(Economy.YardExpandCost)}", cx + cw - 230f, y + 34f, 206f, 42f, Brand, BrandHover, Color.white, 14, () => Done(ctx, Economy.ExpandYard(), $"The yard has {CompanyStore.Capacity} places now."));
            y += 110f + Gap;



            // Likwidacja
            string why = Economy.CanLiquidate();
            CrcUi.Box(root, cx, y, cw, 110f, Card, 10f, Line, 1f);
            CrcUi.Text(panel, root, "Liquidate the company", cx + 24f, y + 16f, cw - 280f, 28f, BadInk, 18, true);
            CrcUi.Text(panel, root, why == "" ? "The company money goes to your bank account. The license is lost." : why, cx + 24f, y + 50f, cw - 280f, 44f, Muted, 14, false, TextAnchor.UpperLeft, true);
            if (why == "") CrcUi.Button(panel, ctx, root, "Liquidate", cx + cw - 230f, y + 34f, 206f, 42f, Bad, CrcUi.Hex("#F5CFCF"), BadInk, 14, () => { string err = Economy.Liquidate(); Done(ctx, err, "The company was liquidated."); if (err == "") ctx.Navigate?.Invoke(Host); });
            y += 110f + 24f;
            return SettingsButton(panel, ctx, root, cx, cw, y);
        }
    }
}
