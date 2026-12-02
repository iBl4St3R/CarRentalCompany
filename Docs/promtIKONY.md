# Prompty do ikon strony carrental.com (Gemini)

> Agent 2026-12-02. Kolory z `RentalSite.cs`: granat nagłówka `#102A46`, złoto-pomarańczowy akcent `#F2A81D`, niebieski marki `#1F5FAE`, biel.
> Gemini nie robi przezroczystego tła, więc obie ikony mają pełne tło (kafelek). Duża ikona ma narożniki wypełnione granatem nagłówka, żeby zlewała się z paskiem.
> Wynik zapisz jako PNG. Miejsce: `Mods/CarRentalCompany/Resources/Images/site_icon.png` i `logo_mark.png`. Od 1.0.0 kod je wczytuje (`CrcUi.Image`, `BlastCoreWebPage.Icon`, nagłówek w `RentalSite.cs`); brak pliku = litera w polu adresu i napis "CR".
> Wyszło źle? Popraw w tej samej rozmowie ("same image but ...").

## 1. Mała ikona w polu adresu: `site_icon.png` (256 x 256)

Widoczna w przeglądarce BlastCoreOS przy adresie (ok. 20 px) i w katalogu stron. Musi być czytelna w bardzo małym rozmiarze: jeden prosty kształt, bez napisów.

```
Website favicon for a fictional car rental company, square 1:1, 256x256 pixels. A rounded square tile filled with warm golden orange (#F2A81D). In the center a simple bold silhouette of a car key with a round head, in deep navy blue (#102A46), the key head has a small round hole. Flat vector style, thick shapes, high contrast, perfectly centered, generous margin around the key. Must stay readable at 16 to 24 pixels. No text, no letters, no gradients, no shadows, no 3D, no outline glow, no watermark, no real brand logos.
```

Wariant, jeśli klucz będzie nieczytelny (zamień środkowe zdanie):

```
In the center a simple bold side silhouette of a compact sedan car in deep navy blue (#102A46), wheels as two solid circles.
```

## 2. Duża ikona w nagłówku strony: `logo_mark.png` (512 x 512)

Zastępuje pomarańczowo-złoty kwadrat z napisem "CR" na lewo od nazwy firmy (na stronie 40 x 40 px, na granatowym pasku nagłówka). Może mieć więcej szczegółu niż favicon, ale dalej ma działać mała.

```
Logo mark for a fictional car rental company, square 1:1, 512x512 pixels. The whole image background is solid deep navy blue (#102A46). In the center a rounded square badge (corner radius about 20 percent) in warm golden orange (#F2A81D) with a subtle slightly lighter top half, like a sun lit metal plate. On the badge the bold letters "CR" in deep navy blue (#102A46), modern geometric sans serif, heavy weight, tightly spaced. A simple car key is integrated into the design: the leg of the letter R ends as the blade of a key with two small teeth. Flat vector style, crisp edges, high contrast, centered with a small margin around the badge. Readable at 40 pixels. No other text, no tagline, no shadows outside the badge, no 3D, no watermark, no real brand logos.
```

Wariant bez liter (gdy Gemini psuje napis):

```
Logo mark for a fictional car rental company, square 1:1, 512x512 pixels. The whole image background is solid deep navy blue (#102A46). In the center a rounded square badge in warm golden orange (#F2A81D). On the badge a bold navy (#102A46) car key whose round head contains a tiny white side silhouette of a car, the key slightly tilted at 45 degrees. Flat vector style, crisp edges, high contrast, readable at 40 pixels. No text, no letters, no shadows outside the badge, no 3D, no watermark, no real brand logos.
```
