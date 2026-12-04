// RentalSiteStaff.cs
// Dół zakładki Staff (decyzje użytkownika 2026-11-30): opieka nad autami przy dowozie (mycie, odkurzanie: przełączniki, domyślnie włączone;
// tankowanie zawsze) i dziennik pracy kierowców (ostatnie 200 akcji).

using System;
using System.Linq;
using BlastCoreOS;
using CMS2026UITKFramework;
using UnityEngine;

namespace CarRentalCompany
{
    public static partial class RentalSite
    {
        private static float StaffExtras(UIPanel panel, BlastCoreWebPageContext ctx, object root, float cx, float cw, float y)
        {
            var d = CompanyStore.Data;
            CrcUi.Text(panel, root, "Car care", cx, y, cw, 30f, Ink, 20, true);
            CrcUi.Text(panel, root, "Clean cars make customers happy. Drivers clean a car on the way back from a pickup, so the next customer does not wait for it.", cx, y + 30f, cw, 22f, Muted, 13);
            y += 62f;
            float tw = (cw - 2 * Gap) / 3f;
            void Opt(float x, string name, string note, bool on, bool locked, Action toggle)
            {
                CrcUi.Box(root, x, y, tw, 104f, on ? CrcUi.Hex("#EAF6EE") : Card, 10f, on ? OkInk : Line, on ? 2f : 1f);
                CrcUi.Text(panel, root, name, x + 14f, y + 10f, tw - 28f, 24f, Ink, 15, true);
                CrcUi.Text(panel, root, note, x + 14f, y + 34f, tw - 28f, 30f, Muted, 12, false, TextAnchor.UpperLeft, true);
                if (locked) CrcUi.Text(panel, root, "ALWAYS ON", x + 14f, y + 68f, tw - 28f, 28f, OkInk, 13, true);
                else CrcUi.Button(panel, ctx, root, on ? "ON" : "OFF", x + 14f, y + 66f, tw - 28f, 30f, on ? OkInk : Gray, on ? CrcUi.Hex("#17552E") : GrayHover, on ? Color.white : Ink, 14, toggle, 15f);
            }
            Opt(cx, "Wash dirty cars", "After a pickup (+20 to 35 min for the crew). Off: customers complain about a dirty car.", d.WashCars, false,
                () => { d.WashCars = !d.WashCars; Done(ctx, CompanyStore.Save() ? "" : "Could not save company data.", d.WashCars ? "Drivers wash dirty cars again." : "Drivers stop washing cars."); });
            Opt(cx + tw + Gap, "Vacuum the interior", "After a pickup, when the inside is dirty (+10 to 20 min). Off: customers complain about a dirty interior.", d.VacuumCars, false,
                () => { d.VacuumCars = !d.VacuumCars; Done(ctx, CompanyStore.Save() ? "" : "Could not save company data.", d.VacuumCars ? "Drivers vacuum cars again." : "Drivers stop vacuuming."); });
            Opt(cx + 2 * (tw + Gap), "Fill the tank", "Before every delivery (+5 to 10 min). Fuel is paid when the car comes back.", true, true, null);
            y += 104f + 24f;

            // Dziennik pracy kierowców
            var log = d.StaffLog.AsEnumerable().Reverse().Take(Simulation.MaxStaffLog).ToList();
            CrcUi.Text(panel, root, $"Staff log ({log.Count})", cx, y, cw, 30f, Ink, 20, true);
            y += 38f;
            if (log.Count == 0)
            {
                CrcUi.Box(root, cx, y, cw, 64f, Card, 10f, Line, 1f);
                CrcUi.Text(panel, root, "Nothing yet. Drivers write here what they do.", cx + 24f, y, cw - 48f, 64f, Muted, 15);
                return y + 64f;
            }
            const float rh = 30f;
            CrcUi.Box(root, cx, y, cw, log.Count * rh + 10f, Card, 10f, Line, 1f);
            float ry = y + 5f;
            foreach (var e in log)
            {
                CrcUi.Text(panel, root, GameClock.FormatMin(e.Min), cx + 16f, ry, 140f, rh, Muted, 12);
                CrcUi.Text(panel, root, e.Text, cx + 160f, ry, cw - 176f, rh, Ink, 13);
                ry += rh;
            }
            return y + log.Count * rh + 10f;
        }
    }
}
