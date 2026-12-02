// CrcUi.cs
// Klocki UI strony (wzór CMS2026_OXL/OXLUi.cs): pudełka, teksty, przyciski, pole tekstowe. Absolutne pozycje w kontenerze przeglądarki
// BlastCoreOS. Tylko ASCII w tekstach (CLAUDE.md zasada 10: font UI Toolkitu nie ma emoji i symboli).

using System;
using BlastCoreOS;
using CMS2026UITKFramework;
using UnityEngine;

namespace CarRentalCompany
{
    internal static class CrcUi
    {
        private static Font _font, _plainFont;
        private static bool _fontResolved;

        // Pogrubione: Rubik z gry; zwykły tekst: LiberationSans (ostrzejszy w małych rozmiarach na monitorze w grze, doświadczenie z OXL).
        private static void ApplyFont(object style, bool bold)
        {
            if (!_fontResolved)
            {
                _fontResolved = true;
                try { _font = UIRuntime.FindFont("Rubik-VariableFont_wght"); } catch { _font = null; }
                try { _plainFont = UIRuntime.FindFont("LiberationSans"); } catch { _plainFont = null; }
            }
            var f = bold ? _font : (_plainFont ?? _font);
            if (f != null) S.Font(style, f); else S.Font(style);
        }

        public static object Box(object parent, float x, float y, float w, float h, Color bg, float radius = 0f, Color? border = null, float borderWidth = 0f)
        {
            var ve = UIRuntime.NewVE();
            var s = UIRuntime.GetStyle(ve);
            S.Position(s, "Absolute");
            S.Left(s, x); S.Top(s, y); S.Width(s, w); S.Height(s, h);
            S.BgColor(s, bg);
            if (radius > 0f) S.BorderRadius(s, radius);
            if (border.HasValue && borderWidth > 0f) { S.BorderColor(s, border.Value); S.BorderWidth(s, borderWidth); }
            S.Overflow(s, "Hidden");
            UIRuntime.AddChild(parent, ve);
            return ve;
        }

        public static UILabelHandle Text(UIPanel panel, object parent, string text, float x, float y, float w, float h, Color color, int size, bool bold = false, TextAnchor align = TextAnchor.MiddleLeft, bool wrap = false)
        {
            var lbl = panel.AddLabelToContainer(parent, text ?? "", x, y, w, h, color);
            lbl.SetFontSize(size);
            var s = UIRuntime.GetStyle(UIRuntime.WrapVE(lbl.GetRawPtr()));
            ApplyFont(s, bold);
            S.FontBold(s, bold);
            S.TextAlign(s, align);
            if (wrap) S.WhiteSpaceNormal(s);
            return lbl;
        }

        public static IntPtr Button(UIPanel panel, BlastCoreWebPageContext ctx, object parent, string text, float x, float y, float w, float h, Color bg, Color hover, Color fg, int size, Action onClick, float radius = 6f)
        {
            Action click = onClick == null ? null : BlastCoreSoundLibrary.WithClick(ctx.AudioSource, onClick);
            var ptr = panel.AddButtonToContainer(parent, text ?? "", x, y, w, h, bg, click);
            var s = UIRuntime.GetStyle(UIRuntime.WrapVE(ptr));
            ApplyFont(s, true);
            S.FontSize(s, size);
            S.FontBold(s, true);
            S.Color(s, fg);
            S.BorderWidth(s, 0f);
            S.BorderRadius(s, radius);
            panel.WireHover(ptr, bg, hover, hover);
            return ptr;
        }

        public static object TextField(object parent, float x, float y, float w, float h, string initial, Color bg, Color fg, Color border)
        {
            var tf = Activator.CreateInstance(UIRuntime.TextFieldType);
            var s = UIRuntime.GetStyle(tf);
            S.Position(s, "Absolute");
            S.Left(s, x); S.Top(s, y); S.Width(s, w); S.Height(s, h);
            S.BgColor(s, bg);
            S.BorderRadius(s, 6f);
            S.BorderWidth(s, 1f);
            S.BorderColor(s, border);
            S.Padding(s, 8f);
            S.Color(s, fg);
            ApplyFont(s, false);
            S.FontSize(s, 16);
            UIRuntime.TextFieldType.GetProperty("value")?.SetValue(tf, initial ?? "");
            UIRuntime.AddChild(parent, tf);
            // Zasada BlastCoreOS ui.md 2.10: właściwe pole wpisywania (unity-text-input) ma własne tło i ramkę, poprawia je motyw BlastCoreOS.
            try { BlastCoreTheme.FixTextInput(tf); } catch { }
            return tf;
        }

        public static string FieldValue(object tf) => (string)(UIRuntime.TextFieldType.GetProperty("value")?.GetValue(tf) ?? "");

        public static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;

        /// <summary>Sprite z gry wpisany w prostokąt z zachowaniem proporcji, wyśrodkowany. false = brak sprite'a (rysuje wołający).</summary>
        public static bool Sprite(object parent, Sprite sprite, float x, float y, float w, float h)
        {
            if (sprite == null) return false;
            float sw = sprite.rect.width, sh = sprite.rect.height;
            float k = Math.Min(w / Math.Max(1f, sw), h / Math.Max(1f, sh));
            var ve = Box(parent, x + (w - sw * k) / 2f, y + (h - sh * k) / 2f, sw * k, sh * k, new Color(0f, 0f, 0f, 0f));
            UIRuntime.SetBackgroundSprite(ve, sprite);
            return true;
        }

        /// <summary>Zdjęcie przycięte tak, żeby wypełniło prostokąt (jak zdjęcie w ogłoszeniu): skalujemy do większego boku, nadmiar ukrywa ramka.</summary>
        public static bool Photo(object parent, Texture2D tex, float x, float y, float w, float h, float radius = 0f)
        {
            if (tex == null) return false;
            var frame = Box(parent, x, y, w, h, new Color(0f, 0f, 0f, 1f), radius);
            float k = Math.Max(w / Math.Max(1f, tex.width), h / Math.Max(1f, tex.height));
            float dw = tex.width * k, dh = tex.height * k;
            var img = Box(frame, (w - dw) / 2f, (h - dh) / 2f, dw, dh, new Color(0f, 0f, 0f, 0f));
            UIRuntime.SetBackgroundImage(img, tex);
            return true;
        }

        // ── Grafiki moda z Mods/CarRentalCompany/Resources/Images (ikona strony, logo). Brak pliku = null, strona rysuje zastępstwo. ──
        private static readonly Dictionary<string, Texture2D> _images = new Dictionary<string, Texture2D>();
        public static string ImagesDir => System.IO.Path.Combine(Application.dataPath, "..", "Mods", "CarRentalCompany", "Resources", "Images");

        public static Texture2D Image(string file)
        {
            if (_images.TryGetValue(file, out var cached)) return cached;
            Texture2D tex = null;
            string path = System.IO.Path.Combine(ImagesDir, file);
            try
            {
                if (!System.IO.File.Exists(path)) CarRentalPlugin.Log.Warning($"[CRC:SITE] Image missing: {path} (drawn fallback)");
                else
                {
                    byte[] bytes = System.IO.File.ReadAllBytes(path);
                    var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    var il2 = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<byte>(bytes.Length);
                    for (int i = 0; i < bytes.Length; i++) il2[i] = bytes[i];
                    if (ImageConversion.LoadImage(t, il2))
                    {
                        t.wrapMode = TextureWrapMode.Clamp;
                        t.hideFlags = HideFlags.DontUnloadUnusedAsset;   // DeleteCar / LoadCarFromFile wołają UnloadUnusedAssets (CarStorage.md 10)
                        tex = t;
                    }
                    else CarRentalPlugin.Log.Warning($"[CRC:SITE] Image could not be decoded: {path}");
                }
            }
            catch (Exception ex) { CarRentalPlugin.Log.Warning($"[CRC:SITE] Image {file}: {ex.Message}"); }
            _images[file] = tex;
            return tex;
        }

        // ── Gwiazdki oceny (wzór CMS2026_OXL/OXLUi.Stars): rysowane w kodzie, bo font UI Toolkitu nie ma znaku gwiazdki ──
        private static Texture2D _starFull, _starHalf, _starEmpty;

        /// <summary>5 gwiazdek (połówki od 0,5) w rzędzie od (x, y); zwraca szerokość rzędu.</summary>
        public static float Stars(object parent, float rating, float x, float y, float size)
        {
            if (_starFull == null) { _starFull = StarTexture(1f); _starHalf = StarTexture(0.5f); _starEmpty = StarTexture(0f); }
            float step = size + 3f;
            for (int i = 0; i < 5; i++)
            {
                float fill = Mathf.Clamp01(rating - i);
                var tex = fill >= 0.75f ? _starFull : fill >= 0.25f ? _starHalf : _starEmpty;
                var ve = Box(parent, x + i * step, y, size, size, new Color(0f, 0f, 0f, 0f));
                UIRuntime.SetBackgroundImage(ve, tex);
            }
            return 5f * step - 3f;
        }

        // Gwiazda 64x64 z wygładzaniem (4x4 próbki na piksel); fill = jaka część od lewej jest złota.
        private static Texture2D StarTexture(float fill)
        {
            const int N = 64;
            var gold = Hex("#F2B01E");
            var gray = Hex("#D3D8DE");
            var pts = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float a = Mathf.PI / 2f + i * Mathf.PI / 5f;
                float r = (i % 2 == 0) ? 30f : 12.2f;
                pts[i] = new Vector2(N / 2f + r * Mathf.Cos(a), N / 2f - 1.5f + r * Mathf.Sin(a));
            }
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
            for (int py = 0; py < N; py++)
                for (int px = 0; px < N; px++)
                {
                    int hits = 0;
                    for (int sy = 0; sy < 4; sy++)
                        for (int sx = 0; sx < 4; sx++)
                            if (InPolygon(pts, px + (sx + 0.5f) / 4f, py + (sy + 0.5f) / 4f)) hits++;
                    var c = (px + 0.5f) / N <= fill ? gold : gray;
                    c.a = hits / 16f;
                    tex.SetPixel(px, py, c);
                }
            tex.Apply(false, true);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.hideFlags = HideFlags.DontUnloadUnusedAsset;
            return tex;
        }

        private static bool InPolygon(Vector2[] p, float x, float y)
        {
            bool inside = false;
            for (int i = 0, j = p.Length - 1; i < p.Length; j = i++)
                if ((p[i].y > y) != (p[j].y > y) && x < (p[j].x - p[i].x) * (y - p[i].y) / (p[j].y - p[i].y) + p[i].x) inside = !inside;
            return inside;
        }

        /// <summary>Linia przerywana pozioma (np. oznaczenie auta roboczego): odcinki dash, przerwy gap.</summary>
        public static void DashedLine(object parent, float x, float y, float w, float thick, Color c, float dash = 14f, float gap = 8f)
        {
            for (float px = x; px < x + w; px += dash + gap) Box(parent, px, y, Math.Min(dash, x + w - px), thick, c);
        }
    }
}
