// RentalSiteModals.cs
// Okna modalne karty auta (decyzje użytkownika 2026-11-30): raport ostatniego znanego stanu (z chwili wstawienia do floty) z opisanymi
// etykietami oraz ubezpieczenie auta (przełączniki polis, składka tygodniowa). Rysowane na końcu strony Floty, na wysokości karty.

using System;
using System.Collections.Generic;
using System.Linq;
using BlastCoreOS;
using CMS2026UITKFramework;
using UnityEngine;

namespace CarRentalCompany
{
    public static partial class RentalSite
    {
        private static string _modal = "";
        private static int _modalCar = -1;
        private static float _modalY;
        private static readonly System.Random PoliceRnd = new System.Random();

        private static void OpenModal(BlastCoreWebPageContext ctx, string kind, int carId) { _modal = kind; _modalCar = carId; ctx.Refresh?.Invoke(); }
        private static void CloseModal(BlastCoreWebPageContext ctx) { _modal = ""; _modalCar = -1; ctx.Refresh?.Invoke(); }

        private static void DrawCarModal(UIPanel panel, BlastCoreWebPageContext ctx, object root, float cx, float cw)
        {
            var car = CompanyStore.FindById(_modalCar);
            if (_modal == "" || car == null) { _modal = ""; _modalCar = -1; return; }
            CrcUi.Button(panel, ctx, root, "", -2000f, -200f, 6000f, _modalY + 4000f, new Color(0.05f, 0.08f, 0.12f, 0.55f), new Color(0.05f, 0.08f, 0.12f, 0.55f), Color.white, 12, () => CloseModal(ctx), 0f);
            float mw = Math.Min(700f, cw), mx = cx + (cw - mw) / 2f, my = Math.Max(HeaderH + 20f, _modalY - 10f);
            if (_modal == "report") ReportModal(panel, ctx, root, mx, my, mw, car);
            else if (_modal == "insurance") InsuranceModal(panel, ctx, root, mx, my, mw, car);
        }

        private static float ModalFrame(UIPanel panel, BlastCoreWebPageContext ctx, object root, float mx, float my, float mw, float mh, string title, string subtitle)
        {
            CrcUi.Box(root, mx, my, mw, mh, Card, 12f, Line, 1f);
            CrcUi.Box(root, mx, my, mw, 6f, Accent, 0f);
            CrcUi.Text(panel, root, title, mx + 24f, my + 16f, mw - 140f, 30f, Ink, 20, true);
            CrcUi.Text(panel, root, subtitle, mx + 24f, my + 46f, mw - 48f, 22f, Muted, 13);
            CrcUi.Button(panel, ctx, root, "Close", mx + mw - 104f, my + 16f, 80f, 32f, Gray, GrayHover, Ink, 13, () => CloseModal(ctx));
            return my + 80f;
        }

        // ── Raport (ostatni znany stan + zgłoszenia) ───────────────────────────────
        private static readonly Dictionary<string, string> LabelHelp = new Dictionary<string, string>
        {
            // Zgłoszenia klientów (WearChain.Symptoms, wear.md 6): żółte = drobne niedogodności, czerwone = uciążliwe.
            ["Engine lacks power"] = "Customers say the car is slow to speed up. Engine parts are getting worn.",
            ["Engine runs very badly"] = "The engine shakes and stalls. It needs work soon.",
            ["Clutch slips a bit"] = "The engine revs up, but the car is slow to follow: clutch parts.",
            ["Gears are hard to change"] = "The clutch or gearbox is badly worn.",
            ["Car pulls to one side"] = "The car does not drive straight: front suspension, steering or alignment.",
            ["Front suspension knocks loudly"] = "Something in the front suspension is badly worn or loose.",
            ["Rear end squeaks"] = "The rear suspension makes noise on bumps.",
            ["Rear suspension knocks, the car is unstable"] = "The rear suspension is badly worn. The car feels unsafe in turns.",
            ["Tires are worn"] = "The tires grip less than they should.",
            ["Tires almost bald"] = "The tires are almost worn out.",
            ["Steering wheel shakes"] = "A wheel is not round anymore. Check the rims.",
            ["A wheel is badly bent"] = "A rim is badly damaged.",
            ["Brakes squeal"] = "The brakes are noisy and wear out.",
            ["Brakes are weak"] = "The car needs a long way to stop. Dangerous.",
            ["Exhaust is loud"] = "The exhaust is louder than it should be.",
            ["Exhaust is falling apart"] = "Parts of the exhaust are broken.",
            ["Hard to start in the morning"] = "The engine needs a few tries to start: battery, spark plugs or ignition.",
            ["Electrical problems"] = "Lights flicker and the car sometimes does not start.",
            ["Engine hesitates"] = "The engine stumbles when speeding up: fuel filter, pump or injectors.",
            ["Engine stalls"] = "The engine dies while driving. The fuel system needs work.",
            ["Engine runs hot"] = "The temperature goes up in traffic: cooling parts.",
            ["Engine overheats"] = "The engine overheats. Driving on can damage it badly.",
            ["Worn seats"] = "The seats look used.",
            ["Torn seats"] = "The seats are torn. Customers notice it at once.",
            ["Worn interior"] = "The interior looks old and used.",
            ["Interior is ruined"] = "The interior is badly damaged.",
            ["Scratched body"] = "The body has scratches and dents.",
            ["Damaged body panels"] = "Body panels are badly damaged.",
            ["Broken window"] = "A window is missing or broken.",
            ["Missing body parts"] = "Body parts are missing.",
            ["Missing wheel"] = "A wheel or tire is missing.",
            ["Won't start, nothing happens"] = "Turning the key does nothing: battery, starter or electrics.",
            ["Cranks but won't start"] = "The starter turns, but the engine does not run: ignition or fuel.",
        };

        private static void ReportModal(UIPanel panel, BlastCoreWebPageContext ctx, object root, float mx, float my, float mw, FleetCar car)
        {
            var k = car.Known;
            int rows = 8;
            float listH = Math.Max(1, car.Labels.Count) * 42f;
            float mh = 80f + 30f + rows * 30f + 20f + 34f + listH + 24f;
            float y = ModalFrame(panel, ctx, root, mx, my, mw, mh, $"Report: {car.Name} {car.PlateShown}",
                k == null ? "No inspection data." : $"Last known condition, checked when the car {k.Source} ({GameClock.FormatMin(k.AtMin)}).");
            if (k != null)
            {
                // Mechanik zna tylko części obejrzane w garażu (decyzja użytkownika 2026-11-30): wartości przybliżone, reszta "not checked".
                string note = k.Estimated ? $"What your mechanic knew when the car joined the fleet ({k.CheckedParts} of {k.TotalParts} parts checked). Values are rough. Examine parts in the garage to know more."
                    : "This is how the car looked when it joined the fleet. Wear since then shows only as problems reported below.";
                CrcUi.Text(panel, root, note, mx + 24f, y - 6f, mw - 48f, 30f, Muted, 12, false, TextAnchor.UpperLeft, true);
                y += 30f;
                foreach (var (name, v) in new[] { ("Overall", k.Overall), ("Engine", k.Engine), ("Suspension", k.Suspension), ("Tires", k.Tires), ("Brakes", k.Brakes), ("Exhaust", k.Exhaust), ("Body", k.Body), ("Interior", k.Interior) })
                {
                    bool bold = name == "Overall";
                    CrcUi.Text(panel, root, name, mx + 24f, y, 140f, 26f, Ink, 14, bold);
                    float bw = mw - 24f - 160f - 110f;
                    CrcUi.Box(root, mx + 170f, y + 8f, bw, 10f, Gray, 5f);
                    if (v < 0) { CrcUi.Text(panel, root, "not checked", mx + 170f + bw + 10f, y, 100f, 26f, Muted, 13); y += 30f; continue; }
                    var col = v < 35 ? BadInk : v < 65 ? CrcUi.Hex("#C9A227") : OkInk;
                    CrcUi.Box(root, mx + 170f, y + 8f, Math.Max(6f, bw * v / 100f), 10f, col, 5f);
                    bool approx = k.Estimated && name != "Body" && name != "Interior";
                    CrcUi.Text(panel, root, approx ? $"about {v}%" : $"{v}%", mx + 170f + bw + 10f, y, 100f, 26f, col, 14, true);
                    y += 30f;
                }
            }
            y += 20f;
            CrcUi.Text(panel, root, "Reported by customers and drivers", mx + 24f, y, mw - 48f, 28f, Ink, 16, true);
            y += 34f;
            if (car.Labels.Count == 0) { CrcUi.Text(panel, root, "Nobody complained about this car.", mx + 24f, y, mw - 48f, 30f, OkInk, 14); return; }
            foreach (var l in car.Labels.OrderBy(l => l.StartsWith("R:") ? 0 : 1))
            {
                bool red = l.StartsWith("R:");
                string t = l.Length > 2 ? l.Substring(2) : l;
                CrcUi.Box(root, mx + 24f, y + 4f, 10f, 30f, red ? BadInk : CrcUi.Hex("#C9A227"), 3f);
                CrcUi.Text(panel, root, t, mx + 44f, y, 230f, 38f, red ? BadInk : CrcUi.Hex("#6B5200"), 14, true);
                CrcUi.Text(panel, root, LabelHelp.TryGetValue(t, out var help) ? help : "", mx + 280f, y, mw - 304f, 38f, Ink, 13, false, TextAnchor.MiddleLeft, true);
                y += 42f;
            }
        }

        // ── Ubezpieczenie (vision.md 9) ─────────────────────────────────────────────
        private static void InsuranceModal(UIPanel panel, BlastCoreWebPageContext ctx, object root, float mx, float my, float mw, FleetCar car)
        {
            float mh = 80f + Incidents.Policies.Length * 70f + 70f;
            float y = ModalFrame(panel, ctx, root, mx, my, mw, mh, $"Insurance: {car.Name} {car.PlateShown}", $"Car value {Money(Incidents.CarValue(car))}. Weekly cost: {Money(Incidents.WeeklyCost(car))}.");
            foreach (var p in Incidents.Policies)
            {
                bool on = car.Insurance.Contains(p.Id);
                CrcUi.Box(root, mx + 16f, y, mw - 32f, 62f, on ? CrcUi.Hex("#EAF6EE") : CrcUi.Hex("#F6F8FA"), 8f, on ? OkInk : Line, 1f);
                CrcUi.Text(panel, root, p.Name, mx + 30f, y + 6f, 220f, 26f, Ink, 15, true);
                CrcUi.Text(panel, root, p.Covers, mx + 30f, y + 32f, mw - 300f, 24f, Muted, 12, false, TextAnchor.UpperLeft, true);
                CrcUi.Text(panel, root, $"{Money(Incidents.Premium(car, p))} / week", mx + mw - 270f, y + 6f, 140f, 50f, Ink, 14, true, TextAnchor.MiddleRight);
                string id = p.Id, name = p.Name;
                // Basic liability obowiązkowe (decyzja użytkownika 2026-11-30): bez przełącznika.
                if (p.Id == Incidents.Basic) CrcUi.Text(panel, root, "REQUIRED", mx + mw - 116f, y + 14f, 84f, 34f, OkInk, 13, true, TextAnchor.MiddleCenter);
                else CrcUi.Button(panel, ctx, root, on ? "ON" : "OFF", mx + mw - 116f, y + 14f, 84f, 34f, on ? OkInk : Gray, on ? CrcUi.Hex("#17552E") : GrayHover, on ? Color.white : Ink, 14,
                    () => Done(ctx, Incidents.Toggle(car.Id, id), car.Insurance.Contains(id) ? $"{name} is active." : $"{name} cancelled."), 17f);
                y += 70f;
            }
            CrcUi.Text(panel, root, "Turning a policy on pays the first week now. Then every Monday at 06:00 from the company account.", mx + 24f, y + 4f, mw - 48f, 40f, Muted, 12, false, TextAnchor.UpperLeft, true);
        }
    }
}
