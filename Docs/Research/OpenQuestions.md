# Do zbadania w grze (CMS 2027 Demo)

> Pytania techniczne, od których zależy projekt (`Docs/Design/vision.md`). Legenda: ✔ potwierdzone (skrypt/log, data), ? nie sprawdzone, ✘ obalone. Wynik badania: wpis tutaj + krótka notatka w `Docs/History/log.md`. Najpierw szukaj w wiedzy wspólnej (CLAUDE.md), potem zrzut grepem, na końcu skrypt REPL w `Scripts/`.

**Stan 2026-11-30:** punkty 1–5 i 8 zbadane, wyniki w `Docs/Research/CarStorage.md` (1–2: sekcje 1–6, 3: sekcja 7, 4: sekcja 8, 5: sekcje 4–5, 8: sekcja 9, czeka G6). Otwarte: 6 (zdarzenie zmiany dnia, przewijanie czasu) i 7 (typ nadwozia; po decyzji o ręcznej tabeli zastosowań mniej ważny).

## 1. Pełny stan auta: odczyt, zapis, usunięcie ze sceny, spawn z danych (najważniejsze)

Rejestracja auta = zapis wszystkiego do pliku moda i usunięcie auta ze sceny; wyciągnięcie = spawn identycznego auta. Bez tego nie ma moda.

- ? Czy gra ma gotową serializację auta (format zapisu gry: `Il2CppCMS.SaveSystem.Containers.Car.*`, `CarInfoData`) i czy da się z niej odtworzyć auto (`CarLoader` z danych zapisu zamiast z configu).
- ? Co trzeba zapisać, żeby auto wróciło 1:1: model, wersja (config), kolor, przebieg, rok, stan każdej części karoserii i mechaniki, wnętrze, felgi/opony, silnik (części, swap), tuning, tablice, brud.
- ? Usunięcie auta ze sceny tak, żeby zapis gry go nie miał (`DeleteCar`?) i żeby nie zostawić "pustego" CarLoadera (pułapka z OXL: `GetPlaceForLoadCar` przy pełnym parkingu, `CMS2026_OXL/Docs/History/log.md` 2026-11-28).
- Punkt wyjścia: `CMS2026_OXL/GameBridge.cs` + `GameCarAccess.cs` (spawn i ustawianie zużycia w 2027, `CarInfoData` z interopu to kopia: obejście natywnym getterem), `CMS2026_OXL/Docs/Research/Port2027.md` pkt 6, `BlastCoreOS/Docs/Research/Parking.md`.

## 2. Tablice rejestracyjne

- ✔ (z `Port2027.md` OXL) `SetNewLicensePlateNumber(string, CarLoader.LicensePlateSide)` z `Front` / `Rear`.
- ? Odczyt numeru przedniej i tylnej tablicy z auta w scenie; co, gdy tablicy nie ma (zdjęta), pusta, inna przód/tył. Typy do sprawdzenia: `Il2CppCMS/Core/Car/Body/CarLicensePlatePart.cs`, `Containers/CarLicensePlatePartData.cs`, `Il2Cpp/LicensePlate.cs`.
- ? Czy auto ma inny stały identyfikator (VIN, UID w zapisie) przydatny jako odcisk przy wykrywaniu podmiany (`vision.md` 3).

## 3. Kiedy auto nie odpala

- ? Jakie warunki sprawdza gra przed uruchomieniem silnika (brak części, zużycie, akumulator, paliwo?). Typy do sprawdzenia: `Il2Cpp/EngineStartupTester.cs`, `Il2Cpp/CarHelper.cs`, `Il2Cpp/EngineAudioController.cs`. Sprawdzić też stare mody użytkownika i skrypty konsoli (`CMS2026_OXL/Docs/Research/ConsoleScripts.md`).
- ? Które części trzeba zepsuć/zdjąć, żeby gra uczciwie odmówiła odpalenia (awaria "AUTO NIE ODPALA" ma się zgadzać z tym, co gracz znajdzie w garażu).

## 4. Wnętrze: zniszczenie czy brud

- ? Co oznacza stan wnętrza (`CarLoaderExtension.SetInteriorCondition(car, float)`, ✔ istnieje wg portu konsoli) i czy jest osobne pole brudu (`Item.Dirtness`, `Dust`; myjnia `Il2CppCMS/CarWash/CarWashController.cs`).

## 5. Zużycie części

- ✔ (OXL, port konsoli) `CarLoaderExtension.SetRandomPartsConditions(car, min, max)`, `car.SetConditionOnDetails(float)`. OXL ma klasyfikację części po grupach (silnik, zawieszenie, hamulce, karoseria): `CMS2026_OXL/Docs/Research/Market.md`.
- ? Zużycie wybranych grup części na danych zapisanych w pliku (bez auta w scenie), żeby symulacja działała, gdy auto jest "u klienta".

## 6. Czas gry

- ✔ (`BlastCoreOS/Docs/Research/GameInternals.md` 84) `TimeManager.GetCurrentTime()`, dzień gry liczony od roku 1. Autozapis co 5 minut (`SaveManager.OnSaveEnded`).
- ? Jak przewijanie czasu (sen, `addtime`) wpływa na licznik dni; zdarzenie zmiany dnia.

## 7. Dane aut do zastosowań i prestiżu

- ✔ `BlastCoreGameDataAPI` (`BlastCoreOS/Docs/Design/modules.md`): auta, wersje, wartość, rocznik, waga, napęd.
- ? Czy gra ma typ nadwozia (pickup, sedan, hatchback) albo trzeba go wyprowadzić z innych pól.

## 8. Stały komunikat w grze (prompt)

- ? Jak wyświetlić komunikat gry (dialog / prompt), który zostaje na ekranie, dopóki warunek trwa (ujemne saldo firmy, `vision.md` 11). Użytkownik: Simple Console wie, jak go wywołać, i jest tryb stałego wyświetlania. Sprawdzić w `CMS2026-Simple-Console` (grep po prompt / notification) i we Frameworku (`UIPrompt.cs`, `UIShortcutBar.cs`).
