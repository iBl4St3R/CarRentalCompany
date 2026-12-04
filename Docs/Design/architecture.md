# Architektura moda (stan 2026-11-30, 0.6.0)

| Plik | Rola |
|---|---|
| `CarRentalPlugin.cs` | Wejście MelonLoadera (`MelonGame` 2027). W scenie garażu: `RegisterMod` w banku, rejestracja strony (raz), `CompanyStore.Reset`; `OnUpdate` czeka na slot zapisu (`TryActivate`). |
| `CompanyStore.cs` | Dane firmy per zapis gry: `DataRoot/CarRental/company.json` (System.Text.Json, plik tymczasowy + podmiana). Modele `CompanyData`, `FleetCar`, enumy `FleetKind`, `FleetState`. Uszkodzony plik = kopia `.broken_*` i pusta firma. |
| `CarBridge.cs` | Jedyne miejsce dotykające aut w scenie: `SceneCars()` (tablice, `CarUID`, `OnParking` = `CarIsOnGarageParkingPlace`), `Capture` (`TryCreateCarSave` + MemoryPack + weryfikacja odczytu), `RemoveFromScene` (`DeleteCar`), `Spawn` (transakcja jak OXL `DoSpawn`: wolne miejsce = pusty `CarID`, 3 s na przyjęcie auta, potem kolejne). |
| `FleetService.cs` | Operacje firmy, każda zwraca "" albo komunikat dla gracza: `Found` (licencja przez `BlastCoreBankAPI.TryCharge`, zwrot przy błędzie zapisu), `CanRegister`/`Register`, `BringToGarage` (asynchronicznie, blokada podwójnego kliknięcia), `ReturnToFleet` (szukanie po `CarUID`, kontrola tablic), `Unregister`, `SwitchKind`. |
| `RentalSite.cs` | Strona `carrental.com` (`HandlesSubpaths`): założenie firmy, Flota (karty), `register` (auta w scenie z powodem odmowy albo przyciskami). Komunikat po akcji (flash) i `ctx.Refresh`. |
| `CrcUi.cs` | Klocki UI (wzór `OXLUi`): `Box`, `Text`, `Button`, `TextField` (+ `BlastCoreTheme.FixTextInput`), `FieldValue`, `Hex`, `Sprite` (wpasowany), `Photo` (przycięty do ramki). |
| `GameClock.cs` | Czas gry w pełnych godzinach (`TimeManager.GetCurrentTime().Ticks`), `FormatMin` / `Format`: data jak w kalendarzu gry ("04.02.0001 08:30", decyzja użytkownika 2026-12-03). |
| `Economy.cs` | Etap 4a (`economy.md`): wymagania załóg, stan firmy (`DisabledReason`), rozliczenie o 06:00 (`TickBilling`, każda minięta 06:00), przelewy bank <-> firma, `Pay` z konta firmy, rozbudowa placu, zamknięcie, likwidacja, stały pasek gry przy ujemnym saldzie (id 200). |
| `Staff.cs` | Kierowcy: `Hire`/`Fire`, losowe imię i avatar z `Mods/CarRentalCompany/Resources/avatars` (`RandomPerson`, też dla klientów w 4b), tekstury avatarów. |
| `Usages.cs` | Zastosowania (tabela aut demo, `vision.md` 6), długość wynajmu, brud i przebieg na dobę, wartość wersji z `BlastCoreGameDataAPI` (`Value`), cena bazowa (1,92% wartości razy ustawienie stawek). |
| `Simulation.cs` | Etap 4b (`rentals.md`): kroki po 10 min gry od `LastSimMin` (sen / przewijanie = te same zdarzenia), zamówienia 07–21, kolejka zleceń załóg 07–22 (dowóz / odbiór, dojazd 15–45 min), czas oczekiwania, zwrot (zużycie, etykiety, paliwo, opinia), bez załóg klient sam odbiera / oddaje, reputacja, trendy tygodniowe, utraceni klienci, statystyki. Zapis najwyżej co 3 s (`Flush`). |
| `CarWear.cs` | Wynajem na `CarSaveData` z pliku (`ApplyRental`: mechanika przez `WearChain`, karoseria, wnętrze, brud, przebieg, awaria; `ApplyWorkJob`), analiza stanu (`Analyze`: części krytyczne, wygląd, etykiety widoczne od razu i wyglądu, błąd krytyczny, raport). |
| `WearChain.cs` | Zużycie mechaniki: reakcja łańcuchowa (`Docs/Design/wear.md`). Klasa i układ części (nazwa, dane sklepu, domyślnie), doba wynajmu (tło, ogniska, rozwój), ogniska przy wejściu do floty (`OnEntry`, `FleetCar.Faults`), zgłoszenia klientów z odczuwalnego stanu (`Complaints`). |
| `Marketing.cs` | Fame 0–100 (start 10, mnożnik popytu 0,4–1,6, zapominanie 1,5%/dzień), poczta pantoflowa z opinii, 5 kampanii reklamowych (przełączniki, płatne od włączenia i o 06:00). |
| `Notices.cs` | Mail po założeniu firmy (`BlastCoreMailAPI`), zwroty aut w kalendarzu BlastCoreOS (`BlastCoreCalendarAPI`, ustawienie `CalendarEvents`). |
| `Incidents.cs` | Ubezpieczenia (5 polis, składki tygodniowe, włączenie płaci tydzień), zdarzenia przy zwrocie (wypadek, kradzież, pożar, utonięcie; ukryte szanse), wypłata od razu z mailem ubezpieczyciela (`SettleClaims`), policja, Write off. |
| `RentalSiteStaff.cs` | Dół Staff: opieka nad autami (mycie, odkurzanie, tankowanie) i dziennik kierowców (200 akcji). |
| `RentalSiteModals.cs` | Okna karty auta: raport ostatniego znanego stanu z opisami etykiet, ubezpieczenie. |
| `RentalSiteRentals.cs` | Zakładki Reviews (gwiazdki, fame, kampanie), Trends, statystyki dowozów w Staff, okno modalne ustawień moda (dół Company). |
| `RentalSiteCompany.cs` | Zakładki Staff, Finance, Company i pasek stanu firmy (część `RentalSite`). |
| `CarPhotos.cs` | Obrazek auta: miniatura z gry (`ThumbnailsProvider.GetCarThumb(carId, config)`, jak wiki) albo zdjęcie gracza `DataRoot/CarRental/photos/<Id>.png` wklejone przez `BlastCoreOSAPI.TryGetClipboardImagePng` (refleksja; brak metody = brak przycisku). Tekstury z `DontUnloadUnusedAsset`. |

## Przepływ danych

- Auto w firmie (stan `Available`) istnieje **tylko** w `company.json` (`SaveData` = `CarSaveData` gry w base64). Auto `InGarage` istnieje w scenie, a wpis trzyma tablicę i `CarUid` (dane w `SaveData` są nieaktualne do czasu Return to fleet).
- Zapis gry kopiuje `Session/` BlastCoreOS (z `company.json`) do `Saved/`; wyjście bez zapisu porzuca oba: scena i plik zostają zgodne.

## Logi

Prefiks `[CRC]`, tagi: `SAVE`, `BANK`, `SITE`, `CAR`, `FLEET`, `PHOTO`, `ECO`, `STAFF`, `SIM`, `WEAR`, `ADS`, `MAIL`, `CAL`, `INS`.
