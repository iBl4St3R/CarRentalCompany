# Dla agenta BlastCoreOS: obraz monitora zostaje na ekranie po wyjściu (2026-11-30)

Zgłoszenie z testu moda CarRentalCompany (strona `carrental.com`). Użytkownik kilka razy wchodził i wychodził z komputera, po ostatnim wyjściu (Esc) **UI monitora zostało na ekranie i zasłaniało widok**; pomógł dopiero restart gry. CarRentalCompany nie rusza paneli, kursora ani kamery (tylko `BlastCoreWebAPI.RegisterPage` i `ctx.Refresh` po kliknięciu).

Log (`Latest.log`, kopia: scratchpad agenta CarRentalCompany `latest_stage3_crash.log`), BlastCoreOS:

```
[11:54:23.942] [BlastCoreOS:UI2D] Hidden: back on the monitor
[11:54:38.531] [BlastCoreOS:VIEW] Enter: no panel input collider found under anchor.
[11:54:39.153] [BlastCoreOS:UI2D] Show: panel is not world-space (ScreenSpaceOverlay)
[11:54:40.098] [BlastCoreOS:VIEW] Exit target = ...
[11:54:40.919] [BlastCoreOS:VIEW] Enter: no panel input collider found under anchor.
[11:54:41.520] [BlastCoreOS:UI2D] Show: panel is not world-space (ScreenSpaceOverlay)
[11:54:51.517] [BlastCoreOS:VIEW] Exit target = ...
[11:54:52.276] [BlastCoreOS:VIEW] Enter: no panel input collider found under anchor.
[11:54:52.877] [BlastCoreOS:UI2D] Show: panel is not world-space (ScreenSpaceOverlay)
[11:55:02.025] [BlastCoreOS:VIEW] Exit target = ...
```

Obserwacja: po pierwszym wyjściu jest `UI2D Hidden: back on the monitor`. Po kolejnych trzech wejściach (każde z `Enter: no panel input collider found under anchor` i `UI2D Show: ... ScreenSpaceOverlay`) przy wyjściu **nie ma już `UI2D Hidden`**: panel 2D w trybie ScreenSpaceOverlay zostaje na ekranie. Wcześniej przy wejściu do garażu: 2x `[CursorManager] Release() called with count already 0`.

Do sprawdzenia w BlastCoreOS: czemu po pierwszym wyjściu nie ma kolidera panelu ("no panel input collider"), i czy wyjście z komputera zawsze chowa panel UI2D (także gdy wejście poszło ścieżką bez kolidera).

## Przyczyna (ustalona 2026-11-30)

Powtarzalne: w trybie 2D (pełny ekran) strona wczytuje auto (`CarLoader.LoadCarFromFile`, CarRentalCompany "Bring to garage"; to samo robi OXL przy kupnie auta), potem ESC: pulpit zostaje na pełnym ekranie.

1. Gra po wczytaniu auta woła `Resources.UnloadUnusedAssets` (`Player.log`: `LoadCarFromFile Finish load car: car_boltnevada`, zaraz potem `Unloading 3539 unused Assets`).
2. W trybie 2D `BlastCoreScreenDisplay2D.Show` przestawia `doc.panelSettings` na `_screenPs`. World-space `PanelSettings` monitora (z `UIRuntime.CreateWorldSpacePanelSettings` Frameworka) wisi wtedy tylko w polu C# `_worldPs`, a Unity nie widzi referencji: unload go niszczy.
3. `Hide` przypisuje zniszczony `_worldPs`: dokument zostaje na `ScreenSpaceOverlay`. Kolejne wejście: `Enter: no panel input collider found under anchor` i `Show: panel is not world-space (ScreenSpaceOverlay)`.

Odczyt w grze (`Scripts/probe_panelsettings.cs` w CarRentalCompany): `BlastCoreOS_Screen2D` ma `hideFlags=DontUnloadUnusedAsset`, wszystkie inne (w tym `WorldSpace`) `None`.

**Proponowana poprawka w BlastCoreOS:** w `Show` przed podmianą `worldPs.hideFlags |= HideFlags.DontUnloadUnusedAsset` (albo w Frameworku przy tworzeniu world-space `PanelSettings`). Dodatkowo w `Hide`: jeśli `_worldPs == null` (zniszczony), odtworzyć world-space panel albo przynajmniej zalogować błąd.

CarRentalCompany ma obejście: przed każdym wczytaniem auta oznacza wszystkie `PanelSettings` jako `DontUnloadUnusedAsset` (`CarBridge.ProtectPanelSettings`). OXL tego nie ma.

**Uzupełnienie (2026-11-30, drugi test):** `CarLoader.DeleteCar` też kończy się `UnloadUnusedAssets` (3 rejestracje auta w CarRentalCompany = 3x `Unloading ... unused Assets` w `Player.log`). Wystarczy więc dowolne usunięcie albo wczytanie auta przy komputerze w trybie 2D (także przez grę, np. sprzedaż auta?), żeby po ESC pulpit został na ekranie. Zrzut: `CarRentalCompany/Docs/screens/bug.png` (pulpit bez przesunięcia i czarnego tła = `Hide` zadziałał poza przypisaniem `_worldPs`, który był już zniszczony; `_worldPs != null` po stronie Unity zwraca false, więc przypisanie zostało pominięte bez logu).
