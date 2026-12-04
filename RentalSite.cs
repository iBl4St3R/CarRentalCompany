// RentalSite.cs
// Strona firmy w przeglądarce BlastCoreOS (vision.md 2). Etap 3: założenie firmy (nazwa + licencja), Flota (karty aut ze zdjęciem i akcjami),
// Register car (auta z parkingu garażu). Podstrony przez ctx.Path: "" / "fleet", "register". Komunikat po akcji (flash) nad treścią.
// Wygląd: jasna strona firmowa (nie motyw okien BlastCoreOS), karta auta = zdjęcie po lewej, dane w środku, akcje po prawej.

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
        public const string Host = "carrental.com";

        private static readonly Color PageBg = CrcUi.Hex("#EEF1F5"), Card = Color.white, Ink = CrcUi.Hex("#1B2430"), Muted = CrcUi.Hex("#667384"),
            Line = CrcUi.Hex("#D8DEE6"), Brand = CrcUi.Hex("#1F5FAE"), BrandHover = CrcUi.Hex("#184C8C"), HeaderBg = CrcUi.Hex("#102A46"), HeaderHover = CrcUi.Hex("#1A3A5E"),
            Accent = CrcUi.Hex("#F2A81D"), Ok = CrcUi.Hex("#E3F4E8"), OkInk = CrcUi.Hex("#1E6B3A"), Bad = CrcUi.Hex("#FBE5E5"), BadInk = CrcUi.Hex("#A12A2E"),
            Gray = CrcUi.Hex("#E6EAEF"), GrayHover = CrcUi.Hex("#D5DBE2"), Yellow = CrcUi.Hex("#F6C343"), PhotoBg = CrcUi.Hex("#E9EDF2"),
            WorkTag = CrcUi.Hex("#5B6878"), Plate = CrcUi.Hex("#FAFAF7");

        private const float MaxContentW = 960f, Gap = 16f, HeaderH = 72f;
        private const float CardH = 156f, PicW = 210f, PicH = 128f, ActW = 190f;

        private static string _flash = "";
        private static bool _flashOk;

        public static void Register()
        {
            BlastCoreWebAPI.RegisterPage(new BlastCoreWebPage
            {
                Url = Host,
                DisplayName = "Car Rental",
                Description = "Run your own car rental company next to the garage.",
                Keywords = new[] { "car", "rental", "rent", "fleet", "company", "business" },
                HandlesSubpaths = true,
                ShowInDirectory = true,
                Icon = CrcUi.Image("site_icon.png"),   // ikona w polu adresu i katalogu stron; brak pliku = litera nazwy (BlastCoreOS)
                Build = ctx => { try { Build(ctx); } catch (Exception ex) { CarRentalPlugin.Log.Warning($"[CRC:SITE] Build '{ctx?.Url}' failed: {ex}"); } },
            });
        }

        private static void Flash(string msg, bool ok) { _flash = msg ?? ""; _flashOk = ok; }

        // Wynik akcji: "" = sukces (komunikat okMsg), inaczej błąd dla gracza. Potem odświeżenie strony.
        private static void Done(BlastCoreWebPageContext ctx, string err, string okMsg)
        {
            if (string.IsNullOrEmpty(err)) Flash(okMsg, true); else Flash(err, false);
            ctx.Refresh?.Invoke();
        }

        private static void Build(BlastCoreWebPageContext ctx)
        {
            var panel = ctx.Panel;
            object root = ctx.ContentContainer;
            float W = ctx.Width;
            var bg = CrcUi.Box(root, 0f, 0f, W, Math.Max(ctx.Height, 2000f), PageBg);
            float cw = Math.Min(MaxContentW, W - 2 * Gap), cx = (W - cw) / 2f;
            string path = (ctx.Path ?? "").Trim('/').ToLowerInvariant();
            var d = CompanyStore.Data;
            bool founded = CompanyStore.Ready && d.Founded;

            Header(panel, ctx, root, W, cx, cw, founded ? d.Name : "Car Rental", founded, path);
            float y = HeaderH + 24f;

            if (!CompanyStore.Ready)
            {
                CrcUi.Text(panel, root, "Loading company data...", cx, y, cw, 40f, Muted, 16);
                ctx.SetContentHeight?.Invoke(y + 60f);
                return;
            }

            if (_flash != "")
            {
                CrcUi.Box(root, cx, y, cw, 48f, _flashOk ? Ok : Bad, 6f, _flashOk ? OkInk : BadInk, 1f);
                CrcUi.Text(panel, root, _flash, cx + 18f, y, cw - 36f, 48f, _flashOk ? OkInk : BadInk, 15, true);
                _flash = "";
                y += 48f + Gap;
            }

            if (!founded) y = SetupPage(panel, ctx, root, cx, cw, y);
            else if (path == "register") y = RegisterPage(panel, ctx, root, cx, cw, y);
            else if (path == "staff") y = StaffPage(panel, ctx, root, cx, cw, y);
            else if (path == "finance") y = FinancePage(panel, ctx, root, cx, cw, y);
            else if (path == "company") y = CompanyPage(panel, ctx, root, cx, cw, y);
            else if (path == "reviews") y = ReviewsPage(panel, ctx, root, cx, cw, y);
            else if (path == "trends") y = TrendsPage(panel, ctx, root, cx, cw, y);
            else y = FleetPage(panel, ctx, root, cx, cw, y);
            bool onFleet = founded && (path == "" || path == "fleet");
            if (onFleet && _modal != "") { DrawCarModal(panel, ctx, root, cx, cw); y = Math.Max(y, _modalY + 720f); }   // okno niżej niż koniec listy: przewijanie musi do niego sięgać
            else if (!onFleet) { _modal = ""; _modalCar = -1; }

            y += 48f;
            S.Height(UIRuntime.GetStyle(bg), Math.Max(ctx.Height, y));
            ctx.SetContentHeight?.Invoke(y);
        }

        // ── Nagłówek: znak firmy, nazwa, zakładki ─────────────────────────────────
        private static void Header(UIPanel panel, BlastCoreWebPageContext ctx, object root, float W, float cx, float cw, string title, bool founded, string path)
        {
            ctx.SetTitle?.Invoke(title);
            CrcUi.Box(root, 0f, 0f, W, HeaderH, HeaderBg);
            CrcUi.Box(root, 0f, HeaderH - 4f, W, 4f, Accent);
            // Logo z pliku; bez niego dawny znak "CR" na złoto-pomarańczowym kwadracie
            if (!CrcUi.Photo(root, CrcUi.Image("logo_mark.png"), cx, 16f, 40f, 40f, 8f))
            {
                CrcUi.Box(root, cx, 16f, 40f, 40f, Accent, 8f);
                CrcUi.Text(panel, root, "CR", cx, 16f, 40f, 40f, HeaderBg, 17, true, TextAnchor.MiddleCenter);
            }
            CrcUi.Text(panel, root, title, cx + 54f, 10f, cw * 0.28f, 30f, Color.white, 21, true);
            CrcUi.Text(panel, root, founded ? "Car rental company" : "Start your own car rental", cx + 54f, 38f, cw * 0.28f, 22f, CrcUi.Hex("#AFC3DA"), 13);
            if (!founded) return;
            float bx = cx + cw;
            foreach (var (label, sub) in new[] { ("Company", "company"), ("Trends", "trends"), ("Reviews", "reviews"), ("Finance", "finance"), ("Staff", "staff"), ("Fleet", "") })
            {
                bool active = sub == "" ? (path == "" || path == "fleet" || path == "register") : path == sub;
                string url = sub == "" ? Host : Host + "/" + sub;
                bx -= 106f;
                CrcUi.Button(panel, ctx, root, label, bx, 17f, 100f, 38f, active ? Brand : HeaderBg, active ? BrandHover : HeaderHover, Color.white, 15, () => ctx.Navigate?.Invoke(url));
            }
        }

        // ── Założenie firmy (vision.md 1) ───────────────────────────────────────────
        private static float SetupPage(UIPanel panel, BlastCoreWebPageContext ctx, object root, float cx, float cw, float y)
        {
            float h = 320f;
            CrcUi.Box(root, cx, y, cw, h, Card, 10f, Line, 1f);
            CrcUi.Box(root, cx, y, 6f, h, Accent, 0f);
            CrcUi.Text(panel, root, "Start your car rental company", cx + 32f, y + 24f, cw - 64f, 36f, Ink, 26, true);
            CrcUi.Text(panel, root, $"Choose a name and buy a business license for ${FleetService.LicensePrice:N0}. The license is paid once from your Redline bank account. Then register cars from your garage parking and hire drivers.", cx + 32f, y + 66f, cw - 64f, 60f, Muted, 15, false, TextAnchor.UpperLeft, true);
            CrcUi.Text(panel, root, "Company name", cx + 32f, y + 140f, 300f, 24f, Ink, 15, true);
            var tf = CrcUi.TextField(root, cx + 32f, y + 168f, Math.Min(440f, cw - 64f), 44f, "", Color.white, Ink, Line);
            CrcUi.Button(panel, ctx, root, $"Pay ${FleetService.LicensePrice:N0} and start", cx + 32f, y + 238f, 280f, 48f, Brand, BrandHover, Color.white, 16, () =>
            {
                string err = FleetService.Found(CrcUi.FieldValue(tf));
                Done(ctx, err, "Company founded. Register your first cars.");
            });
            return y + h;
        }

        // ── Flota (vision.md 2, 3.1, rentals.md) ───────────────────────────────────
        private static float FleetPage(UIPanel panel, BlastCoreWebPageContext ctx, object root, float cx, float cw, float y)
        {
            var d = CompanyStore.Data;
            int rental = d.Cars.Count(c => c.Kind == FleetKind.Rental), outNow = d.Cars.Count(c => c.Kind == FleetKind.Rental && (c.State == FleetState.Rented || c.State == FleetState.WaitingDelivery || c.State == FleetState.WaitingPickup));
            y = StatusBanner(panel, ctx, root, cx, cw, y);
            float tw = (cw - 3 * Gap) / 4f;
            Tile(panel, root, cx, y, tw, "COMPANY ACCOUNT", Money(d.Balance), d.Balance < 0 ? "below zero" : "available", d.Balance < 0 ? BadInk : Ink);
            Tile(panel, root, cx + (tw + Gap), y, tw, "YARD", $"{d.Cars.Count} / {CompanyStore.Capacity}", "cars in the company");
            Tile(panel, root, cx + 2 * (tw + Gap), y, tw, "RENTED NOW", $"{outNow} / {rental}", "rental cars with customers");
            Tile(panel, root, cx + 3 * (tw + Gap), y, tw, "RATING", d.Reviews.Count == 0 ? "-" : $"{Simulation.Rating:0.0} / 5", $"{d.Reviews.Count} reviews");
            y += 92f + Gap;

            // Utraceni klienci dzisiaj (rentals.md 2.3): podpowiedź, jakich aut brakuje.
            // Osobno klienci na uroczystość, którym wolne auto nie wyglądało dość dobrze: auto było, brakowało wyglądu (test 2026-12-03).
            if (d.MissedToday.Count > 0 || d.LooksMissedToday > 0)
            {
                var parts = new List<string>();
                if (d.MissedToday.Count > 0) parts.Add("no free car: " + string.Join(", ", d.MissedToday.OrderByDescending(kv => kv.Value).Select(kv => $"{Usages.Name(kv.Key)} x{kv.Value}")));
                if (d.LooksMissedToday > 0) parts.Add($"Ceremony x{d.LooksMissedToday} turned your cars down, the body or interior was not in top shape");
                CrcUi.Box(root, cx, y, cw, 44f, CrcUi.Hex("#FFF6E0"), 8f, CrcUi.Hex("#E9C46A"), 1f);
                CrcUi.Text(panel, root, $"Missed customers today. {string.Join(". ", parts)}.", cx + 18f, y, cw - 36f, 44f, CrcUi.Hex("#7A5A00"), 14, true);
                y += 44f + Gap;
            }

            CrcUi.Text(panel, root, "Your fleet", cx, y, 300f, 40f, Ink, 20, true);
            CrcUi.Button(panel, ctx, root, "Register car", cx + cw - 180f, y, 180f, 40f, Brand, BrandHover, Color.white, 14, () => ctx.Navigate?.Invoke(Host + "/register"));
            y += 54f;
            if (d.Cars.Count == 0)
            {
                CrcUi.Box(root, cx, y, cw, 96f, Card, 10f, Line, 1f);
                CrcUi.Text(panel, root, "No cars yet. Park a car on the garage parking, then press Register car.", cx + 28f, y, cw - 56f, 96f, Muted, 16);
                return y + 96f;
            }
            // "Show car" z opinii (?car=Id): przeglądarka nie przewija do elementu, więc to auto stoi na górze listy z wyróżnieniem.
            int focus = int.TryParse(ctx.GetQuery("car"), out var f) ? f : -1;
            var focused = d.Cars.Find(c => c.Id == focus);
            if (focused != null)
            {
                CrcUi.Box(root, cx, y, cw, 44f, CrcUi.Hex("#E3EDFB"), 8f, Brand, 2f);
                CrcUi.Text(panel, root, $"Showing the car from a review: {focused.Name} {focused.PlateShown}", cx + 18f, y, cw - 220f, 44f, BrandHover, 14, true);
                CrcUi.Button(panel, ctx, root, "Show all cars", cx + cw - 180f, y + 6f, 166f, 32f, Brand, BrandHover, Color.white, 13, () => ctx.Navigate?.Invoke(Host));
                y += 44f + 10f;
                y = CarCard(panel, ctx, root, cx, cw, y, focused) + 28f;
            }
            foreach (var car in d.Cars.Where(c => c != focused).OrderBy(c => c.Kind).ThenBy(c => c.Id)) y = CarCard(panel, ctx, root, cx, cw, y, car) + 14f;
            return y;
        }

        private static void Tile(UIPanel panel, object root, float x, float y, float w, string label, string value, string note, Color? valueColor = null)
        {
            CrcUi.Box(root, x, y, w, 92f, Card, 10f, Line, 1f);
            CrcUi.Text(panel, root, label, x + 18f, y + 12f, w - 36f, 18f, Muted, 12, true);
            CrcUi.Text(panel, root, value, x + 18f, y + 30f, w - 36f, 34f, valueColor ?? Ink, 26, true);
            CrcUi.Text(panel, root, note, x + 18f, y + 64f, w - 36f, 18f, Muted, 13);
        }

        // Obrazek auta: zdjęcie gracza (przycięte do ramki) albo miniatura z gry na jasnym tle, albo napis.
        private static void CarPicture(UIPanel panel, object root, float x, float y, float w, float h, int photoId, string carId, int config)
        {
            if (photoId > 0 && CrcUi.Photo(root, CarPhotos.Photo(photoId), x, y, w, h, 8f)) return;
            CrcUi.Box(root, x, y, w, h, PhotoBg, 8f);
            if (!CrcUi.Sprite(root, CarPhotos.GameThumb(carId, config), x + 8f, y + 6f, w - 16f, h - 12f))
                CrcUi.Text(panel, root, "No photo", x, y, w, h, Muted, 13, false, TextAnchor.MiddleCenter);
        }

        private static void PlateChip(UIPanel panel, object root, float x, float y, string plate)
        {
            float w = Math.Max(96f, 14f + plate.Length * 11f);
            CrcUi.Box(root, x, y, w, 26f, Plate, 4f, Ink, 1.5f);
            CrcUi.Box(root, x + 1.5f, y + 1.5f, 10f, 23f, Brand, 0f);
            CrcUi.Text(panel, root, plate.ToUpperInvariant(), x + 12f, y, w - 12f, 26f, Ink, 14, true, TextAnchor.MiddleCenter);
        }

        private static void Tag(UIPanel panel, object root, float x, float y, float w, string text, Color bg, Color fg)
        {
            CrcUi.Box(root, x, y, w, 24f, bg, 12f);
            CrcUi.Text(panel, root, text, x, y, w, 24f, fg, 12, true, TextAnchor.MiddleCenter);
        }

        private const float FleetCardH = 236f;
        private static readonly Color RentalTint = CrcUi.Hex("#F3F8FF"), WorkTint = CrcUi.Hex("#FFFBEF"), WorkLine = CrcUi.Hex("#E3B23C");

        // Karta auta (vision.md 2, 5, 8; uwagi użytkownika 2026-11-30): tło wg rodzaju (niebieskie = do wynajmu, żółta przerywana linia = robocze),
        // Auto enable zawsze widoczny, pasek stanu na dole mówi od razu, co się dzieje z autem.
        private static float CarCard(UIPanel panel, BlastCoreWebPageContext ctx, object root, float cx, float cw, float y, FleetCar car)
        {
            bool busy = FleetService.IsBusy(car.Id);
            bool hasPhoto = CarPhotos.HasPhoto(car.Id);
            bool critical = !string.IsNullOrEmpty(car.Critical);
            bool rental = car.Kind == FleetKind.Rental;
            float h = FleetCardH;
            CrcUi.Box(root, cx, y, cw, h, rental ? RentalTint : WorkTint, 12f, critical ? BadInk : (rental ? CrcUi.Hex("#BFD3EE") : CrcUi.Hex("#EAD7A0")), critical ? 2f : 1f);
            if (rental) CrcUi.Box(root, cx, y + 12f, 5f, h - 24f, Brand, 2f);
            else { CrcUi.DashedLine(root, cx + 12f, y + 3f, cw - 24f, 4f, WorkLine); CrcUi.DashedLine(root, cx + 12f, y + h - 7f, cw - 24f, 4f, WorkLine); }

            CarPicture(panel, root, cx + 16f, y + 16f, PicW, PicH, hasPhoto ? car.Id : 0, car.CarId, car.Config);
            if (critical)
            {
                CrcUi.Box(root, cx + 16f, y + 44f, PicW, 70f, new Color(0.63f, 0.16f, 0.18f, 0.9f), 6f);
                CrcUi.Text(panel, root, car.Critical, cx + 16f, y + 44f, PicW, 70f, Color.white, 22, true, TextAnchor.MiddleCenter);
            }

            // Auto enable: zawsze widoczny przełącznik pod zdjęciem (auta do wynajmu).
            float sy = y + 16f + PicH + 8f;
            if (rental)
            {
                bool on = car.AutoEnable;
                CrcUi.Button(panel, ctx, root, on ? "Renting   ON" : "Renting   OFF", cx + 16f, sy, PicW, 30f, on ? CrcUi.Hex("#DDF1E3") : CrcUi.Hex("#FBE3C4"), on ? CrcUi.Hex("#CBE9D4") : CrcUi.Hex("#F5D4A8"), on ? OkInk : CrcUi.Hex("#8A4B00"), 13,
                    () => Done(ctx, FleetService.ToggleAutoEnable(car.Id), on ? (car.State == FleetState.Available ? $"{car.PlateShown} is on hold and is not offered to customers." : $"{car.PlateShown} stays on hold when it comes back.") : $"{car.PlateShown} is offered to customers again."), 15f);
            }
            else CrcUi.Text(panel, root, "WORK CAR: used by the crews", cx + 16f, sy, PicW, 30f, CrcUi.Hex("#8A6A10"), 13, true, TextAnchor.MiddleCenter);

            // Dane auta
            float ix = cx + 16f + PicW + 20f, iw = cw - (ix - cx) - ActW - 32f;
            CrcUi.Text(panel, root, car.Name, ix, y + 14f, iw - 110f, 30f, Ink, 20, true);
            Tag(panel, root, ix + iw - 100f, y + 18f, 100f, rental ? "RENTAL" : "WORK CAR", rental ? Brand : WorkLine, rental ? Color.white : Ink);
            PlateChip(panel, root, ix, y + 50f, car.PlateShown);
            CrcUi.Text(panel, root, $"{car.Year}  |  {car.Mileage:N0} km  |  rented {car.TimesRented}x  |  earned {Money(car.Earned)}", ix + 130f, y + 50f, iw - 130f, 26f, Muted, 13);
            if (rental)
            {
                CrcUi.Text(panel, root, $"{Money(Simulation.PricePerDay(car))} / day", ix, y + 84f, 150f, 30f, Ink, 18, true);
                if (FleetService.PriceLocked(car)) CrcUi.Text(panel, root, "price locked while rented", ix + 156f, y + 84f, 220f, 30f, Muted, 13);
                else
                {
                    CrcUi.Text(panel, root, $"{car.PricePct}% of base", ix + 156f, y + 84f, 100f, 30f, Muted, 13);
                    CrcUi.Button(panel, ctx, root, "-5%", ix + 258f, y + 85f, 50f, 28f, Gray, GrayHover, Ink, 13, () => Done(ctx, FleetService.ChangePrice(car.Id, -5), $"{car.PlateShown}: price lowered."));
                    CrcUi.Button(panel, ctx, root, "+5%", ix + 314f, y + 85f, 50f, 28f, Gray, GrayHover, Ink, 13, () => Done(ctx, FleetService.ChangePrice(car.Id, 5), $"{car.PlateShown}: price raised."));
                }
            }
            Labels(panel, root, ix, y + 116f, iw, car.Labels);

            // Raport: ostatni znany stan z chwili wstawienia do floty (decyzja użytkownika 2026-11-30), szczegóły w oknie.
            if (car.Known == null && car.State != FleetState.Lost) car.Known = CarWear.Snapshot(CarWear.Analyze(car.SaveData), "registered");
            if (car.Known != null)
            {
                int ov = car.Known.Overall;
                string rep = ov < 0 ? "Report   not checked" : car.Known.Estimated ? $"Report   about {ov}%" : $"Report   {ov}%";
                CrcUi.Button(panel, ctx, root, rep, cx + 16f, sy + 38f, PicW, 30f, Card, Gray, ov < 0 ? Muted : ov < 50 ? BadInk : ov < 75 ? CrcUi.Hex("#7A5A00") : Ink, 13, () => OpenModal(ctx, "report", car.Id), 15f);
            }

            // Akcje (przyciski 32 px co 38 px, żeby zmieściły się 4 rzędy nad paskiem stanu)
            float bx = cx + cw - ActW - 16f, by = y + 16f;
            void Btn(string label, Color bg, Color hover, Color fg, Action click) { CrcUi.Button(panel, ctx, root, label, bx, by, ActW, 32f, bg, hover, fg, 13, click); by += 38f; }
            if (car.State == FleetState.Lost)
            {
                if (car.Critical == "STOLEN" && !car.PoliceTried) Btn("Report to the police", Brand, BrandHover, Color.white, () => Done(ctx, Incidents.Police(car.Id, PoliceRnd), $"The police found {car.PlateShown}! It is back in the yard."));
                Btn("Write off", Bad, CrcUi.Hex("#F5CFCF"), BadInk, () => Done(ctx, Incidents.WriteOff(car.Id), $"{car.PlateShown} was written off."));
            }
            else if (!busy && car.State == FleetState.Available)
            {
                string bringLabel = car.Critical == "BURNED" ? $"Tow the wreck ${Economy.TowCost}" : FleetService.CanDriveMyself(car) ? "Drive it myself" : FleetService.NeedsTow(car) ? $"Tow to garage ${Economy.TowCost}" : "Bring to garage";
                // Auto robocze w drodze z załogą: przycisk zablokowany (decyzja użytkownika 2026-11-30).
                if (car.Kind == FleetKind.Work && Simulation.WorkCarOnJob(car.Id)) Btn("Out with a crew", Gray, Gray, Muted, () => { });
                else Btn(bringLabel, critical ? BadInk : Brand, BrandHover, Color.white, () =>
                {
                    string err = FleetService.BringToGarage(car.Id, res => Done(ctx, res, $"{car.PlateShown} is on the garage parking."));
                    if (err != "") Done(ctx, err, ""); else ctx.Refresh?.Invoke();
                });
            }
            else if (!busy && car.State == FleetState.InGarage)
            {
                Btn("Return to fleet", Brand, BrandHover, Color.white, () => Done(ctx, FleetService.ReturnToFleet(car.Id), $"{car.PlateShown} is back in the yard."));
                Btn("Unregister", Bad, CrcUi.Hex("#F5CFCF"), BadInk, () => Done(ctx, FleetService.Unregister(car.Id), $"{car.PlateShown} is no longer part of the company."));
            }
            if (car.State != FleetState.Lost)
            {
                int n = car.Insurance.Count;
                // Basic liability zawsze włączone: pomarańczowo, gdy auto ma tylko podstawę (bez ochrony własnego auta).
                bool onlyBasic = car.Insurance.All(p => p == Incidents.Basic);
                Btn(onlyBasic ? "Insurance: basic only" : $"Insurance: {n} ({Money(Incidents.WeeklyCost(car))}/wk)", onlyBasic ? CrcUi.Hex("#FBE9D0") : Gray, onlyBasic ? CrcUi.Hex("#F5DDB8") : GrayHover, onlyBasic ? CrcUi.Hex("#7A4A00") : Ink, () => OpenModal(ctx, "insurance", car.Id));
            }
            if (!busy && (car.State == FleetState.Available || car.State == FleetState.InGarage) && !critical && by < y + 130f)
                Btn(rental ? "Make it a work car" : "Make it a rental car", Gray, GrayHover, Ink, () => Done(ctx, FleetService.SwitchKind(car.Id), $"{car.PlateShown} changed."));
            if (car.State != FleetState.InGarage && car.State != FleetState.Lost && CarPhotos.PasteAvailable && by + 32f <= y + 170f)
            {
                float half = (ActW - 8f) / 2f;
                if (hasPhoto)
                {
                    CrcUi.Button(panel, ctx, root, "New photo", bx, by, half, 32f, Gray, GrayHover, Ink, 13, () => Done(ctx, CarPhotos.Paste(car.Id), "Photo updated."));
                    CrcUi.Button(panel, ctx, root, "Remove", bx + half + 8f, by, half, 32f, Gray, GrayHover, Ink, 13, () => Done(ctx, CarPhotos.Remove(car.Id), "Photo removed."));
                }
                else CrcUi.Button(panel, ctx, root, "Paste photo", bx, by, ActW, 32f, Gray, GrayHover, Ink, 13, () => Done(ctx, CarPhotos.Paste(car.Id), "Photo added. Copy a photo on the desktop to change it."));
            }
            if (_modalCar == car.Id) _modalY = y;

            StatusStrip(panel, root, cx + 16f + PicW + 20f, y + h - 62f, cw - PicW - 52f, car, busy);
            return y + h;
        }

        // Pasek stanu na dole karty: kolor i jedno zdanie, przy wynajmie avatar klienta i postęp.
        private static void StatusStrip(UIPanel panel, object root, float x, float y, float w, FleetCar car, bool busy)
        {
            long now = GameClock.TotalMinutes;
            var r = car.Rental;
            string title, text;
            Color bg, ink;
            float progress = -1f;
            if (busy) { title = "ON ITS WAY"; text = "A driver is bringing the car to your garage."; bg = CrcUi.Hex("#FFF1C9"); ink = CrcUi.Hex("#7A5A00"); }
            else if (!string.IsNullOrEmpty(car.Critical) && r == null)
            {
                title = car.Critical; bg = CrcUi.Hex("#F8D3D3"); ink = BadInk;
                // Ubezpieczone straty wypłacane od razu (Incidents.SettleClaims): tu zostają tylko auta bez polisy.
                string claim = " No insurance for this.";
                text = car.Critical switch
                {
                    "STOLEN" => (car.PoliceTried ? "The police did not find the car." : "The car was stolen. Report it to the police.") + claim,
                    "SUNK" => "The car sank on an off-road trip." + claim,
                    "BURNED" => "The car burned. Tow the wreck to the garage.",
                    CarCondition.MissingPartsText => "Parts are missing after an accident. Tow the car to the garage and mount them.",
                    _ => "The car cannot be rented. Tow it to the garage and repair it.",
                };
            }
            else switch (car.State)
            {
                case FleetState.WaitingDelivery:
                    title = "WAITING FOR DRIVER";
                    text = $"{r?.Customer} ordered for {r?.Days} day(s), {Usages.Name(r?.Usage ?? Usage.Daily).ToLowerInvariant()}. Waiting {GameClock.Duration((int)Math.Max(0, now - (r?.OrderedMin ?? now)))}.";
                    bg = CrcUi.Hex("#DCE9FA"); ink = BrandHover; break;
                case FleetState.Rented:
                    title = "RENTED";
                    long left = Math.Max(0, (r?.EndMin ?? now) - now);
                    text = $"{r?.Customer}, {Usages.Name(r?.Usage ?? Usage.Daily).ToLowerInvariant()}, paid {Money(r?.Paid ?? 0)}. Back {GameClock.FormatMin(r?.EndMin ?? -1)} (in {GameClock.Duration((int)Math.Min(int.MaxValue, left))}).";
                    if (r != null && r.EndMin > r.DeliveredMin && r.DeliveredMin >= 0) progress = Mathf.Clamp01((float)(now - r.DeliveredMin) / (r.EndMin - r.DeliveredMin));
                    bg = CrcUi.Hex("#DCE9FA"); ink = BrandHover; break;
                case FleetState.WaitingPickup:
                    title = "WAITING FOR PICKUP";
                    text = $"The rental of {r?.Customer} ended. A crew will bring the car back.";
                    bg = CrcUi.Hex("#E7E0F7"); ink = CrcUi.Hex("#4B3A86"); break;
                case FleetState.InGarage:
                    title = "IN YOUR GARAGE";
                    text = "Check or repair it, then press Return to fleet.";
                    bg = CrcUi.Hex("#FFF1C9"); ink = CrcUi.Hex("#7A5A00"); break;
                default:
                    if (car.Kind == FleetKind.Work) { title = "READY FOR THE CREWS"; text = "The work car waits in the yard."; bg = CrcUi.Hex("#F6EED3"); ink = CrcUi.Hex("#7A5A00"); }
                    else if (car.OnHold) { title = "ON HOLD"; text = "Renting is off. The car waits in the yard and is not offered to customers."; bg = CrcUi.Hex("#FBE3C4"); ink = CrcUi.Hex("#8A4B00"); }
                    else { title = "IN THE YARD"; text = Economy.IsActive ? "Waiting for customers." : "The company does not take customers now."; bg = CrcUi.Hex("#DFF1E5"); ink = OkInk; }
                    break;
            }
            CrcUi.Box(root, x, y, w, 46f, bg, 8f);
            float tx = x + 12f;
            if (r != null && (car.State == FleetState.WaitingDelivery || car.State == FleetState.Rented || car.State == FleetState.WaitingPickup))
            {
                if (!CrcUi.Photo(root, Staff.Avatar(r.Avatar), x + 6f, y + 5f, 36f, 36f, 18f)) CrcUi.Box(root, x + 6f, y + 5f, 36f, 36f, PhotoBg, 18f);
                tx = x + 50f;
            }
            CrcUi.Text(panel, root, title, tx, y, 170f, progress >= 0 ? 34f : 46f, ink, 13, true);
            CrcUi.Text(panel, root, text, tx + 170f, y, w - (tx - x) - 180f, progress >= 0 ? 34f : 46f, ink, 13, false, TextAnchor.MiddleLeft, true);
            if (progress >= 0)
            {
                CrcUi.Box(root, tx, y + 34f, w - (tx - x) - 12f, 6f, CrcUi.Hex("#BFD3EE"), 3f);
                CrcUi.Box(root, tx, y + 34f, Math.Max(6f, (w - (tx - x) - 12f) * progress), 6f, Brand, 3f);
            }
        }

        // Etykiety: żółte i czerwone pigułki z objawem, w dwóch rzędach.
        private static void Labels(UIPanel panel, object root, float x, float y, float w, System.Collections.Generic.List<string> labels)
        {
            if (labels == null || labels.Count == 0) { CrcUi.Text(panel, root, "No complaints about this car.", x, y, w, 26f, OkInk, 13); return; }
            float lx = x, ly = y;
            foreach (var l in labels.OrderBy(l => l.StartsWith("R:") ? 0 : 1))
            {
                bool red = l.StartsWith("R:");
                string t = l.Length > 2 ? l.Substring(2) : l;
                float lw = 22f + t.Length * 7.2f;
                if (lx + lw > x + w) { lx = x; ly += 26f; }
                if (ly > y + 30f) break;
                CrcUi.Box(root, lx, ly, lw, 22f, red ? CrcUi.Hex("#F8D3D3") : CrcUi.Hex("#FCEFC7"), 11f, red ? BadInk : CrcUi.Hex("#C9A227"), 1f);
                CrcUi.Text(panel, root, t, lx, ly, lw, 22f, red ? BadInk : CrcUi.Hex("#6B5200"), 12, true, TextAnchor.MiddleCenter);
                lx += lw + 6f;
            }
        }

        // ── Rejestracja aut z parkingu (vision.md 3.1 pkt 1) ──────────────────────────────
        private static float RegisterPage(UIPanel panel, BlastCoreWebPageContext ctx, object root, float cx, float cw, float y)
        {
            CrcUi.Text(panel, root, "Cars in your garage", cx, y, cw, 30f, Ink, 20, true);
            CrcUi.Text(panel, root, "Only cars parked on the garage parking, with the same plate on the front and the rear, can join the company.", cx, y + 32f, cw, 24f, Muted, 14);
            y += 70f;
            List<SceneCar> cars;
            try { cars = CarBridge.SceneCars(); } catch (Exception ex) { CarRentalPlugin.Log.Warning($"[CRC:SITE] scene cars failed: {ex.Message}"); cars = new List<SceneCar>(); }
            cars = cars.Where(c => { var f = CompanyStore.FindByUid(c.Uid); return f == null || f.State != FleetState.InGarage; }).ToList();
            if (cars.Count == 0)
            {
                CrcUi.Box(root, cx, y, cw, 96f, Card, 10f, Line, 1f);
                CrcUi.Text(panel, root, "No cars found in the garage.", cx + 28f, y, cw - 56f, 96f, Muted, 16);
                return y + 96f;
            }
            const float h = 118f, pw = 150f, ph = 90f;
            foreach (var sc in cars.OrderByDescending(c => c.OnParking).ThenBy(c => c.Name))
            {
                string why = FleetService.CanRegister(sc);
                CrcUi.Box(root, cx, y, cw, h, Card, 10f, Line, 1f);
                int config = 0;
                try { if (sc.Loader.TryCreateCarSave(out var sd) && sd != null) config = sd.Config; } catch { }
                CarPicture(panel, root, cx + 14f, y + 14f, pw, ph, 0, sc.CarId, config);
                float ix = cx + 14f + pw + 20f;
                CrcUi.Text(panel, root, sc.Name, ix, y + 14f, cw * 0.45f, 28f, Ink, 18, true);
                if (sc.HasFront) PlateChip(panel, root, ix, y + 48f, sc.FrontPlate); else CrcUi.Text(panel, root, "No license plate", ix, y + 48f, 200f, 26f, Muted, 14);
                if (why != "")
                {
                    CrcUi.Text(panel, root, why, ix, y + 80f, cw - (ix - cx) - 20f, 26f, BadInk, 14, true);
                }
                else
                {
                    float bx = cx + cw - ActW - 14f;
                    ulong uid = sc.Uid;
                    string plate = sc.FrontPlate;
                    CrcUi.Button(panel, ctx, root, "Add as rental car", bx, y + 14f, ActW, 40f, Brand, BrandHover, Color.white, 14, () => Done(ctx, FleetService.Register(uid, FleetKind.Rental), $"{plate} joined the rental fleet."));
                    CrcUi.Button(panel, ctx, root, "Add as work car", bx, y + 62f, ActW, 40f, Gray, GrayHover, Ink, 14, () => Done(ctx, FleetService.Register(uid, FleetKind.Work), $"{plate} joined the work cars."));
                }
                y += h + 14f;
            }
            return y;
        }
    }
}
