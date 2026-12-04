// RentalSiteRentals.cs
// Zakładki etapu 4b (Docs/Design/rentals.md): Reviews (opinie z avatarami, średnia), Trends (popyt tygodnia na zastosowania),
// statystyki dowozów w Staff (rentals.md 1.1) i ustawienia symulacji w Company (vision.md 7).

using System;
using System.Linq;
using BlastCoreOS;
using CMS2026UITKFramework;
using UnityEngine;

namespace CarRentalCompany
{
    public static partial class RentalSite
    {
        // Gwiazdki rysowane w kodzie (CrcUi.Stars, wzór OXL).
        private static void StarRow(object root, float x, float y, float stars, float size = 16f) => CrcUi.Stars(root, stars, x, y, size);

        // ── Reviews i marketing (vision.md: opinie, rentals.md 6; kampanie i fame: decyzja użytkownika 2026-11-30) ─────
        private static float ReviewsPage(UIPanel panel, BlastCoreWebPageContext ctx, object root, float cx, float cw, float y)
        {
            var d = CompanyStore.Data;
            float tw = (cw - 2 * Gap) / 3f;
            // Ocena z gwiazdkami
            CrcUi.Box(root, cx, y, tw, 92f, Card, 10f, Line, 1f);
            CrcUi.Text(panel, root, "RATING", cx + 18f, y + 12f, tw - 36f, 18f, Muted, 12, true);
            if (d.Reviews.Count == 0) CrcUi.Text(panel, root, "no reviews yet", cx + 18f, y + 34f, tw - 36f, 30f, Muted, 15);
            else
            {
                float sw = CrcUi.Stars(root, (float)Simulation.Rating, cx + 18f, y + 38f, 22f);
                CrcUi.Text(panel, root, $"{Simulation.Rating:0.0}", cx + 26f + sw, y + 32f, 80f, 34f, Ink, 24, true);
            }
            CrcUi.Text(panel, root, $"{d.Reviews.Count} reviews, last 20 count", cx + 18f, y + 66f, tw - 36f, 18f, Muted, 13);
            // Rozpoznawalność (fame)
            CrcUi.Box(root, cx + tw + Gap, y, tw, 92f, Card, 10f, Line, 1f);
            CrcUi.Text(panel, root, "FAME", cx + tw + Gap + 18f, y + 12f, tw - 36f, 18f, Muted, 12, true);
            CrcUi.Text(panel, root, $"{d.Fame:0} / 100", cx + tw + Gap + 18f, y + 30f, tw - 36f, 30f, Ink, 22, true);
            CrcUi.Box(root, cx + tw + Gap + 18f, y + 62f, tw - 36f, 8f, Gray, 4f);
            CrcUi.Box(root, cx + tw + Gap + 18f, y + 62f, Math.Max(8f, (tw - 36f) * (float)(d.Fame / 100.0)), 8f, Accent, 4f);
            CrcUi.Text(panel, root, Marketing.FameWord, cx + tw + Gap + 18f, y + 72f, tw - 36f, 18f, Muted, 12);
            string rep = d.Reviews.Count == 0 ? "no reviews yet" : Simulation.ReputationMult >= 1.05 ? "customers like you" : Simulation.ReputationMult <= 0.9 ? "customers avoid you" : "average";
            Tile(panel, root, cx + 2 * (tw + Gap), y, tw, "CUSTOMERS", $"x{Simulation.ReputationMult * Marketing.FameMult:0.00}", $"demand from fame and reviews ({rep})", Simulation.ReputationMult * Marketing.FameMult < 0.7 ? BadInk : Ink);
            y += 92f + 24f;

            // Kampanie reklamowe: przełączniki, płatne od włączenia i codziennie o 06:00 z konta firmy.
            CrcUi.Text(panel, root, "Advertising", cx, y, 300f, 30f, Ink, 20, true);
            CrcUi.Text(panel, root, $"Campaigns cost {Money(Marketing.DailyCost)} per day. Fame also grows when happy customers recommend you, and fades when nobody hears about you.", cx, y + 30f, cw, 22f, Muted, 13);
            y += 62f;
            float aw = (cw - 4 * 10f) / 5f;
            int ai = 0;
            foreach (var c in Marketing.Campaigns)
            {
                float ax = cx + ai * (aw + 10f);
                bool on = Marketing.IsOn(c.Id);
                CrcUi.Box(root, ax, y, aw, 132f, on ? CrcUi.Hex("#EAF6EE") : Card, 10f, on ? OkInk : Line, on ? 2f : 1f);
                CrcUi.Text(panel, root, c.Name, ax + 12f, y + 10f, aw - 24f, 24f, Ink, 14, true);
                CrcUi.Text(panel, root, c.Note, ax + 12f, y + 34f, aw - 24f, 34f, Muted, 12, false, TextAnchor.UpperLeft, true);
                CrcUi.Text(panel, root, $"{Money(c.CostPerDay)} / day", ax + 12f, y + 68f, aw - 24f, 22f, Ink, 14, true);
                string id = c.Id, name = c.Name;
                CrcUi.Button(panel, ctx, root, on ? "ON" : "OFF", ax + 12f, y + 94f, aw - 24f, 30f, on ? OkInk : Gray, on ? CrcUi.Hex("#17552E") : GrayHover, on ? Color.white : Ink, 14,
                    () => Done(ctx, Marketing.Toggle(id), Marketing.IsOn(id) ? $"{name} started." : $"{name} stopped."), 15f);
                ai++;
            }
            y += 132f + 24f;
            CrcUi.Text(panel, root, "What customers say", cx, y, cw, 30f, Ink, 20, true);
            y += 40f;
            if (d.Reviews.Count == 0)
            {
                CrcUi.Box(root, cx, y, cw, 80f, Card, 10f, Line, 1f);
                CrcUi.Text(panel, root, "No reviews yet. Customers write a review when they return the car.", cx + 24f, y, cw - 48f, 80f, Muted, 15);
                return y + 80f;
            }
            // Opinia z autem, którego dotyczy (decyzja użytkownika 2026-11-30): zdjęcie gracza albo miniatura z gry i tablica.
            const float h = 108f, pw = 150f, ph = 84f;
            foreach (var r in d.Reviews.AsEnumerable().Reverse().Take(25))
            {
                CrcUi.Box(root, cx, y, cw, h, Card, 10f, Line, 1f);
                if (!CrcUi.Photo(root, Staff.Avatar(r.Avatar), cx + 16f, y + 20f, 64f, 64f, 32f)) CrcUi.Box(root, cx + 16f, y + 20f, 64f, 64f, PhotoBg, 32f);
                CrcUi.Text(panel, root, r.Customer, cx + 96f, y + 14f, 240f, 24f, Ink, 15, true);
                StarRow(root, cx + 96f, y + 42f, r.Stars);
                CrcUi.Text(panel, root, GameClock.FormatMin(r.Min), cx + 96f, y + 66f, 240f, 20f, Muted, 12);
                CrcUi.Text(panel, root, r.Text, cx + 340f, y + 12f, cw - 340f - pw - 180f, h - 24f, r.Stars <= 2 ? BadInk : Ink, 14, false, TextAnchor.MiddleLeft, true);
                float px = cx + cw - pw - 16f;
                bool own = r.CarFleetId > 0 && CompanyStore.FindById(r.CarFleetId) != null && CarPhotos.HasPhoto(r.CarFleetId);
                if (!string.IsNullOrEmpty(r.CarId) || own) CarPicture(panel, root, px, y + 10f, pw, h - 20f, own ? r.CarFleetId : 0, r.CarId, r.Config);
                else CrcUi.Text(panel, root, r.CarName, px, y + 10f, pw, h - 20f, Muted, 13, false, TextAnchor.MiddleCenter);
                // Tablica po lewej od auta (lepiej widać zdjęcie) i przycisk do karty auta na Flocie.
                if (!string.IsNullOrEmpty(r.Plate)) PlateChip(panel, root, px - 140f, y + 18f, r.Plate);
                int fid = r.CarFleetId;
                if (fid > 0 && CompanyStore.FindById(fid) != null) CrcUi.Button(panel, ctx, root, "Show car", px - 140f, y + 56f, 124f, 30f, Gray, GrayHover, Ink, 13, () => ctx.Navigate?.Invoke(BlastCoreWebAPI.BuildUrl(Host, "car", fid.ToString())));
                y += h + 10f;
            }
            return y;
        }

        // ── Trends (vision.md: trendy co tydzień, rentals.md 7) ─────────────────────────
        private static float TrendsPage(UIPanel panel, BlastCoreWebPageContext ctx, object root, float cx, float cw, float y)
        {
            var d = CompanyStore.Data;
            CrcUi.Text(panel, root, $"Demand this week (week {Math.Max(1, d.TrendWeek + 1)})", cx, y, cw, 30f, Ink, 20, true);
            CrcUi.Text(panel, root, "Trends change every Monday. More demand means more customers for cars that fit.", cx, y + 32f, cw, 22f, Muted, 14);
            y += 66f;
            const float h = 74f;
            foreach (var u in Usages.All)
            {
                double t = Simulation.TrendOf(u), prev = d.TrendPrev.TryGetValue(u, out var p) ? p : t;
                int cars = d.Cars.Count(c => c.Kind == FleetKind.Rental && Usages.Of(c.CarId).Contains(u));
                d.MissedToday.TryGetValue(u, out int missed);
                int looks = u == Usage.Ceremony ? d.LooksMissedToday : 0;
                CrcUi.Box(root, cx, y, cw, h, Card, 10f, Line, 1f);
                CrcUi.Text(panel, root, Usages.Name(u), cx + 20f, y + 10f, 200f, 28f, Ink, 17, true);
                CrcUi.Text(panel, root, Usages.Description(u), cx + 20f, y + 40f, 260f, 22f, Muted, 13);
                float bx = cx + 290f, bw = cw - 290f - 300f;
                CrcUi.Box(root, bx, y + 26f, bw, 22f, Gray, 11f);
                float fill = (float)Math.Max(0.04, Math.Min(1, t / 1.6));
                CrcUi.Box(root, bx, y + 26f, bw * fill, 22f, t >= 1.0 ? OkInk : t <= 0.5 ? CrcUi.Hex("#C9A227") : Brand, 11f);
                string arrow = t > prev + 0.05 ? "rising" : t < prev - 0.05 ? "falling" : "steady";
                CrcUi.Text(panel, root, $"x{t:0.00}  {arrow}", bx + bw + 14f, y + 10f, 140f, 28f, Ink, 15, true);
                CrcUi.Text(panel, root, $"your cars: {cars}" + (missed > 0 ? $", no free car: {missed}" : "") + (looks > 0 ? $", looks: {looks}" : ""), bx + bw + 14f, y + 40f, 280f, 22f, missed + looks > 0 ? CrcUi.Hex("#7A5A00") : Muted, 13);
                y += h + 10f;
            }
            return y;
        }

        // ── Statystyki dowozów (rentals.md 1.1), wstawiane w Staff ──────────────────────
        private static float DeliveryStats(UIPanel panel, BlastCoreWebPageContext ctx, object root, float cx, float cw, float y)
        {
            long now = GameClock.TotalMinutes;
            float tw = (cw - 3 * Gap) / 4f;
            double avg = Simulation.AvgWait7d(now);
            int longest = Simulation.LongestWaitToday(now), load = Simulation.Workload3d(now);
            Tile(panel, root, cx, y, tw, "CREWS", $"{Simulation.Crews - Math.Min(Simulation.Crews, Simulation.CrewsBusy)} / {Simulation.Crews}", $"free now, {Simulation.CrewsBusy} on the road");
            Tile(panel, root, cx + tw + Gap, y, tw, "AVERAGE WAIT", avg < 0 ? "-" : GameClock.Duration((int)avg), "last 7 days", avg > 120 ? BadInk : Ink);
            Tile(panel, root, cx + 2 * (tw + Gap), y, tw, "LONGEST WAIT", longest < 0 ? "-" : GameClock.Duration(longest), "today", longest > 150 ? BadInk : Ink);
            Tile(panel, root, cx + 3 * (tw + Gap), y, tw, "CREW WORKLOAD", $"{load}%", "working hours, last 3 days", load > 85 ? BadInk : Ink);
            y += 92f + 10f;
            string verdict = avg < 0 ? "No deliveries yet." : avg < 45 ? "Your drivers keep up." : avg <= 120 ? "Customers start to wait. Consider another crew (2 drivers and a work car)." : "Customers wait too long. Hire more drivers and add a work car.";
            CrcUi.Text(panel, root, verdict, cx, y, cw, 26f, avg > 120 ? BadInk : avg >= 45 ? CrcUi.Hex("#7A5A00") : OkInk, 15, true);
            y += 36f;

            var jobs = CompanyStore.Data.Jobs.OrderBy(j => j.StartMin < 0 ? 1 : 0).ThenBy(j => j.CreatedMin).ToList();
            CrcUi.Text(panel, root, $"Jobs now ({jobs.Count})", cx, y, cw, 28f, Ink, 17, true);
            y += 34f;
            if (jobs.Count == 0) { CrcUi.Text(panel, root, "No deliveries or pickups waiting.", cx, y, cw, 24f, Muted, 14); return y + 34f; }
            const float rh = 36f;
            CrcUi.Box(root, cx, y, cw, Math.Min(jobs.Count, 12) * rh + 8f, Card, 10f, Line, 1f);
            float ry = y + 4f;
            foreach (var j in jobs.Take(12))
            {
                var car = CompanyStore.FindById(j.CarId);
                string who = car?.Rental?.Customer ?? "";
                string kind = j.Kind == JobKind.Delivery ? "Delivery" : "Pickup";
                string st = j.StartMin >= 0 ? $"on the road, back {GameClock.FormatMin(j.BackAt())}" : $"waiting {GameClock.Duration((int)Math.Max(0, now - j.CreatedMin))}";
                CrcUi.Text(panel, root, kind, cx + 16f, ry, 90f, rh, j.Kind == JobKind.Delivery ? Brand : WorkTag, 13, true);
                CrcUi.Text(panel, root, $"{car?.Name} {car?.PlateShown}  {who}", cx + 110f, ry, cw - 420f, rh, Ink, 13);
                CrcUi.Text(panel, root, st, cx + cw - 310f, ry, 294f, rh, j.StartMin >= 0 ? OkInk : Muted, 13, false, TextAnchor.MiddleRight);
                ry += rh;
            }
            return y + Math.Min(jobs.Count, 12) * rh + 8f + Gap;
        }

        // ── Ustawienia moda w oknie modalnym (uwaga użytkownika 2026-11-30): przycisk na samym dole Company ─────
        private static bool _settingsOpen;

        private static float SettingsButton(UIPanel panel, BlastCoreWebPageContext ctx, object root, float cx, float cw, float y)
        {
            CrcUi.Button(panel, ctx, root, "Mod settings", cx, y, 200f, 40f, Gray, GrayHover, Ink, 14, () => { _settingsOpen = true; ctx.Refresh?.Invoke(); });
            CrcUi.Text(panel, root, "Wear of parts, breakdowns, calendar.", cx + 214f, y, cw - 214f, 40f, Muted, 13);
            float end = y + 40f;
            if (_settingsOpen) SettingsModal(panel, ctx, root, cx, cw, y);
            return end;
        }

        private static void SettingsModal(UIPanel panel, BlastCoreWebPageContext ctx, object root, float cx, float cw, float anchorY)
        {
            var d = CompanyStore.Data;
            // Przyciemnienie całej strony; klik poza oknem zamyka.
            CrcUi.Button(panel, ctx, root, "", -2000f, -200f, 6000f, anchorY + 3000f, new Color(0.05f, 0.08f, 0.12f, 0.55f), new Color(0.05f, 0.08f, 0.12f, 0.55f), Color.white, 12, () => { _settingsOpen = false; ctx.Refresh?.Invoke(); }, 0f);
            float mw = Math.Min(640f, cw), mh = 486f, mx = cx + (cw - mw) / 2f, my = Math.Max(HeaderH + 20f, anchorY - mh - 20f);
            CrcUi.Box(root, mx, my, mw, mh, Card, 12f, Line, 1f);
            CrcUi.Box(root, mx, my, mw, 6f, Accent, 0f);
            CrcUi.Text(panel, root, "Mod settings", mx + 24f, my + 18f, mw - 120f, 30f, Ink, 20, true);
            CrcUi.Button(panel, ctx, root, "Close", mx + mw - 104f, my + 18f, 80f, 32f, Gray, GrayHover, Ink, 13, () => { _settingsOpen = false; ctx.Refresh?.Invoke(); });
            void Row(float ry, string label, string[] options, int current, Action<int> set)
            {
                CrcUi.Text(panel, root, label, mx + 24f, ry, 200f, 36f, Ink, 14);
                float bw = (mw - 248f - 2 * 8f) / options.Length;
                for (int i = 0; i < options.Length; i++)
                {
                    int v = i;
                    bool on = i == current;
                    CrcUi.Button(panel, ctx, root, options[i], mx + 224f + i * (bw + 8f), ry, bw, 34f, on ? Brand : Gray, on ? BrandHover : GrayHover, on ? Color.white : Ink, 13, () => { set(v); Done(ctx, CompanyStore.Save() ? "" : "Could not save company data.", "Settings saved."); });
                }
            }
            Row(my + 70f, "Wear of car parts", new[] { "Low", "Medium", "High" }, d.WearLevel, v => d.WearLevel = v);
            Row(my + 118f, "Breakdowns", new[] { "Rare", "Medium", "Frequent" }, d.BreakdownLevel, v => d.BreakdownLevel = v);
            // Zdarzenia niezależne od stanu auta (decyzja użytkownika 2026-12-03): wypadek, kradzież, utonięcie, pożar na ulicy.
            Row(my + 166f, "Incidents", new[] { "Rare", "Medium", "Frequent" }, d.IncidentLevel, v => d.IncidentLevel = v);
            Row(my + 214f, "Customer demand", new[] { "Low", "Medium", "High" }, d.TrendLevel, v => { d.TrendLevel = v; Simulation.ResetTrends(); });
            // Stawki za doby (decyzja użytkownika 2026-12-02): mnożą cenę bazową wszystkich aut; procent ceny na karcie zostaje.
            Row(my + 262f, "Rental rates", new[] { "Low", "Medium", "High" }, d.RateLevel, v => d.RateLevel = v);
            Row(my + 310f, "Returns in the calendar", new[] { "Off", "On" }, d.CalendarEvents ? 1 : 0, v => d.CalendarEvents = v == 1);
            CrcUi.Text(panel, root, "Demand: weekly trends Low 0.2 to 0.6, Medium 0.4 to 1.0, High 0.6 to 1.6. Calendar: shows when rented cars come back.", mx + 24f, my + 358f, mw - 48f, 22f, Muted, 12);
            CrcUi.Text(panel, root, "Rates: base price per day Low 0.6x, Medium 1x, High 1.5x. Cars already rented keep their price.", mx + 24f, my + 384f, mw - 48f, 22f, Muted, 12);
            CrcUi.Text(panel, root, "Breakdowns: worn parts cause breakdowns and fires. Incidents: accidents, theft, floods, street fires.", mx + 24f, my + 410f, mw - 48f, 22f, Muted, 12);
            CrcUi.Text(panel, root, "Settings are saved with this game save.", mx + 24f, my + 436f, mw - 48f, 22f, Muted, 12);
        }
    }
}
