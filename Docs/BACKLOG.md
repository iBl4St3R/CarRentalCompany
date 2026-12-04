# Backlog

> Otwarte zadania, znaleziska, ryzyka. Zrobione przenoś do `Docs/History/backlog-done.md` (z datą).

## Najbliższe

1. ✔ Decyzje użytkownika (rundy 1–2, 2026-11-30) w `vision.md`. Nowe pytania tylko po badaniach: `Docs/pytania.md`.
2. ✔ Badania w grze (2026-11-30): `Docs/Research/CarStorage.md`.
3. ✔ Format pliku floty (`company.json`, `architecture.md`). Konto firmy i symulacja dnia: etap 4.
4. ✔ (kod 2026-11-30, czeka na test G9–G14) Etap 3: strona, licencja, rejestracja i wyciąganie aut.
5. ✔ (kod 2026-11-30, czeka na G16–G18) Wygląd strony: miniatury aut z gry (`ThumbnailsProvider.GetCarThumb(carId, config)`, wzór wiki `BlastCoreAutoFreaksUI.CarThumb`), "Paste photo" / "Remove photo" (zdjęcie w `CarRental/photos/<id>.png`, `BlastCoreOSAPI.TryGetClipboardImagePng`), odświeżenie wg `BlastCoreOS/Docs/Design/ui.md`.
6. ✔ (kod 2026-11-30, czeka na G19–G24) Etap 4a (`economy.md`): konto firmy i przelewy, kierowcy, rozliczenie o 06:00, stany firmy, laweta 300, rozbudowa placu, likwidacja, pasek przy długu.
7. ✔ (kod 2026-11-30, 0.3.0, czeka na G25–G32) Etap 4b: klienci (avatary, imiona), popyt i wynajem (zastosowania, długość, cena ±5%), zapłata z góry, zużycie wg zastosowania, awarie (części krytyczne, `CarStorage.md` 7), etykiety objawów, zwroty, opinie, paliwo, auto robocze musi odpalać.
8. ✔ (kod 2026-11-30, 0.5.0, czeka na G38–G42) Etap 4c: ubezpieczenia (kradzież, rozbicie, pożar, utonięcie, tygodniowo), zdarzenia krytyczne (skradzione + policja, utonęło, spalone = wrak jak `try_wreck.cs`), opinie i reputacja po zdarzeniach.
9. Balans: pensje vs przychody (ceny 375–1 115 / dobę przy pensji 120), tempo zużycia, częstość awarii, popyt (0,06 / h na auto). Do ustalenia po kilku dniach gry testowej.
10. Nowy model zużycia (`Docs/Design/wear.md`): etap 1 w kodzie 2026-12-02 (G54, G57 czekają), etap 2 w kodzie 2026-12-03 (pożar od części z progiem, awarie z najgorszej części krytycznej, ustawienie "Incidents"; G58–G60).

## Znaleziska

- Paczka avatarów w `Mods/CarRentalCompany/Resources/avatars/` to te same pliki co w OXL (70 male, 45 female). BlastCoreOS planuje wspólną bazę (`BlastCoreOS/Docs/Design/avatars.md`, nic nie zrobione).
- BlastCoreOS przewiduje wynajem aut jako moduł zewnętrzny (`modules.md`, propozycja do potwierdzenia): zgodne z tym repo. Zasada 1 w `modules.md`: nowe moduły raczej przez refleksję albo cienką warstwę. Na start referencja twarda (jak OXL); decyzja przy szkielecie strony.

## Rejestr ryzyk

1. **Utrata auta:** błąd przy rejestracji / wyciąganiu = auto znika ze sceny i z pliku albo się dubluje. Kontrakt w `CLAUDE.md` (twarde zasady 3).
2. **Pełny stan auta w pliku:** jeśli gra nie da się odtworzyć auta 1:1 z danych, mod traci najważniejszą funkcję (`OpenQuestions.md` 1).
3. **Fusion / multiplayer:** `CarInfoData` to struktura sieciowa; spawn i zmiana stanu mogą wymagać autorytetu sieciowego.
4. **Pełna gra:** ponad 100 aut. Zastosowania i prestiż nie mogą być ręczną tabelą (`vision.md` 6).

## Prośby do innych repo (nie edytujemy tamtych repo)

1. ✔ (BlastCoreOS poprawił 2026-11-30, ich G258–G259; minimalna wersja BlastCoreOS z tą poprawką do wpisania w `Release.md`) **BlastCoreOS: UI monitora zostaje na ekranie po wyjściu** (przyczyna: wczytanie auta w trybie 2D -> gra `UnloadUnusedAssets` niszczy world-space `PanelSettings`, który BlastCoreOS trzyma tylko w C#). Poprawka: `hideFlags = DontUnloadUnusedAsset` w `BlastCoreScreenDisplay2D.Show`. Treść: `Docs/ForOtherRepos/BlastCoreOS_ui2dStuck.md`. Dotyczy też kupna auta w OXL. Nasze obejście usunięte po poprawce.
2. ✔ (BlastCoreOS 2026-11-30: `BlastCoreOS.BlastCoreOSAPI.TryGetClipboardImagePng(out byte[] png, out string name, out string error)`, w `modules.md`; najpierw zdjęcie z pulpitu, potem schowek Windows; tylko główny wątek; wersja po 0.2.1; ich goale G260–G262) **BlastCoreOS: zdjęcie ze schowka jako publiczne API**: metoda zwracająca PNG zdjęcia skopiowanego na pulpicie + wpis w `modules.md`. Pod przycisk "Paste photo" na karcie auta. Treść: `Docs/ForOtherRepos/BlastCoreOS_clipboardPhotoAPI.md`. Wdrożone u nas: `CarPhotos.Paste`.
