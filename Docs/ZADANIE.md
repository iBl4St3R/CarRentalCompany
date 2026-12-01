[ tu wpisz swoimi słowami, co robimy. do tego czasu agent niczego nie implementuje ]

## Zadanie (przygotowane przez agenta 2026-11-30)

Stan: repo ustawione na wzór OXL (csproj net6 z referencjami gry, `Scripts/`, `Docs/`, `/zadanie`), szkielet pluginu, wizja w `Docs/Design/vision.md`.

1. ✔ Pytania rundy 1 i 2 (2026-11-30) odpowiedziane i wpisane do `vision.md`.
2. Badania `Docs/Research/OpenQuestions.md` 1–4 skryptami REPL przez Agent Bridge.
3. Na tej podstawie projekt danych i etap 3 z `vision.md` 15.

## Wynik

- 2026-11-30, pkt 2: badania zamknięte (`Docs/Research/CarStorage.md`), skrypty `probe_*.cs`, `try_*.cs`, goale G2–G8 zaliczone.
- 2026-11-30, etap 3 (kod, `_build_check` OK): `CarRentalPlugin.cs` (0.1.0), `CompanyStore.cs`, `CarBridge.cs`, `FleetService.cs`, `RentalSite.cs`, `CrcUi.cs`, csproj (MemoryPack, AudioModule), `Docs/Design/architecture.md`. Strona `carrental.com`. Goale G9–G14. Tymczasowe: darmowe dowiezienie (`Release.md`).
- 2026-11-30: G9–G18 zaliczone; wygląd strony i zdjęcia aut (`CarPhotos.cs`, BlastCoreOS `TryGetClipboardImagePng`).
- 2026-11-30, etap 4a (0.2.0, `_build_check` OK): `GameClock.cs`, `Economy.cs`, `Staff.cs`, `RentalSiteCompany.cs`, zmiany w `CompanyStore.cs`, `FleetService.cs` (laweta), `RentalSite.cs` (zakładki, pasek stanu), `CarRentalPlugin.cs` (tick 1 s). Projekt liczb: `Docs/Design/economy.md`. Goale G19–G24.
- 2026-11-30, etap 4b (0.3.0, _build_check OK): Usages.cs, Simulation.cs, CarWear.cs, RentalSiteRentals.cs, zmiany w CompanyStore.cs, FleetService.cs, RentalSite.cs, RentalSiteCompany.cs, Economy.cs, GameClock.cs, CarRentalPlugin.cs. Projekt Docs/Design/rentals.md. Goale G25–G32.
