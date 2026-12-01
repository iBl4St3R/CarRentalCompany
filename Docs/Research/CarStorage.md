# Przechowywanie auta poza sceną (CMS 2027 Demo)

> Wyniki badań do `OpenQuestions.md` 1–2. Legenda: ✔ potwierdzone (skrypt, data), ? nie sprawdzone, ✘ obalone.

## 1. Identyfikacja aut w scenie (2026-11-30, `Scripts/probe_cars.cs`)

- ✔ Auta w scenie: `Object.FindObjectsOfType<CarLoader>()` (10 loaderów w garażu, puste mają `CarID` pusty). `transform.position` loadera = (0,0,0), nie pozycja auta.
- ✔ **`CarLoader.CarUID` (ulong) jest unikalny dla każdego auta**, także dla dwóch identycznych modeli (dwa Mayeny M5 cfg 1 ze spawnu: 18176 i 18178). Nowe auta dostają kolejne numery (18176, 18177, 18178). Ten sam numer jest w `CarSaveData.CarUID`. **Kandydat na odcisk auta** (`vision.md` 3); ? czy przetrwa zapis i wczytanie gry oraz `LoadCarFromFile` (test w `try_restore.cs`).
- ✔ Tablice: `cl.FrontLicensePlate` / `cl.RearLicensePlate` (`CarLicensePlatePart`): `Number`, `HasNumber()`, `IsFactoryNumber()`. Numer fabryczny: `cl.FactoryLicensePlateNumber` (NetworkString, `ToString()` działa) i `CarSaveData.FactoryLicensePlateNumber`. Auto z tablicą zmienioną przez gracza: `IsFactoryNumber()=False`, numer fabryczny zostaje stary.
- ✔ Tablica może mieć małe litery i spację (`'w3f 1x1t'`, fabryczny `'W3F 1X1T'`): porównanie tablic po normalizacji (wielkie litery, bez spacji) **[P]**.
- ? Auto bez tablicy / z pustą / z różną przód-tył (nie było w scenie).

## 2. Serializacja auta (2026-11-30, `Scripts/probe_mp_roundtrip.cs`)

- ✔ **`CarLoader.TryCreateCarSave(out CarSaveData)`**: pełny stan auta w formacie zapisu gry (`Il2CppCMS.SaveSystem.Containers.Car.CarSaveData`): `CarID`, `Config`, `UID` (np. `MayenM5_1` = model_wersja, nie unikalny), `CarUID`, `Parts` (233 dla Mayena), `CarParts` (32: karoseria, wnętrze, tablice), `Wheels`, `EngineSwap`, `EngineData`, lakier, `CarInfoData` (przebieg, rok), `CarWorkingState` (enum `Il2Cpp.CarWorking`: Yes / No / Unknown), ustawienia geometrii i świateł, tuning ECU.
- ✔ **Gra serializuje to MemoryPackiem** (`Il2CppMemoryPack.Core.dll`). Działa wersja niegeneryczna przez interop: `MemoryPackSerializer.Serialize(Il2CppType.Of<CarSaveData>(), sd, null)` -> `Il2CppStructArray<byte>`; z powrotem `MemoryPackSerializer.Deserialize(Il2CppType.Of<CarSaveData>(), new Il2CppSystem.ReadOnlySpan<byte>(il2cppArray), null)` -> `TryCast<CarSaveData>()`. Konsola nie ma referencji do tego DLL (w skryptach refleksja), mod ma ją w csproj.
- ✔ Rozmiar: Mayen M5 = 47 205 bajtów (63 KB w base64). Obieg bajty -> base64 -> bajty -> `CarSaveData` zgodny (CarID, cfg, CarUID, liczba części, tablica, przebieg, kolor).
- ✔ Gra ma też `CarLoader.LoadCarFromFile(CarSaveData)` (korutyna IL2CPP: startować przez `carLoader.StartCoroutine(...)`), `DeleteCar(Il2Cpp.DeleteCarReason)`, `CarLoaderPlaces.Get().GetPlaceForLoadCar()`, `GameDataManager.TryGetCarData(carUID, ...)`.
- ✔ Wniosek: **nie piszemy własnego zapisu części**. Plik floty trzyma bajty `CarSaveData` z gry (base64) + nasze dane (status, etykiety, zastosowania). Format odporny na nowe auta pełnej gry. Ryzyko: zmiana formatu zapisu w aktualizacji gry psuje stare dane (MemoryPack ma wersjonowanie pól, ? do sprawdzenia przy aktualizacji).
- ✔ `CarWorkingState` = `No` dla jednego Lacroixa, `Yes` / `Unknown` dla innych: ? czy to wynik testu uruchomienia w grze (`OpenQuestions.md` 3).

## 3. Usunięcie ze sceny i odtworzenie (2026-11-30, `Scripts/try_store.cs`, `try_restore.cs`)

- ✔ `try_store.cs`: dane czarnego Mayena (18178) do `%TEMP%\crc_test_18178.b64`, odczyt i weryfikacja pliku, potem `DeleteCar(Il2Cpp.DeleteCarReason.Generic)`: auto znika ze sceny od razu. **Po usunięciu loader ma `CarID=''`, ale `IsCarLoaded()=True`** (ta sama pułapka co w OXL: wolne miejsce rozpoznawać po pustym `CarID`, nie po `IsCarLoaded`).
- ✔ `try_restore.cs`: `GetPlaceForLoadCar()` dał ten sam `#CarLoader6`, `place.StartCoroutine(place.LoadCarFromFile(sd))`: auto w scenie po ok. 1 s. **Ten sam `CarUID` 18178**, tablice `ME5BG74` przód i tył (fabryczne), 233 części, 32 części karoserii, kolor, przebieg 0, cfg 1. Bez błędów w `Latest.log` i `Player.log`.
- ✔ Wniosek: rejestracja = `TryCreateCarSave` + MemoryPack + plik + weryfikacja + `DeleteCar`; wyciągnięcie = plik + `LoadCarFromFile` na wolne miejsce. `CarUID` przetrwał obieg, więc nadaje się na odcisk auta.
- ? Wygląd i stan po odtworzeniu (ocena użytkownika, G2). ? Zapis gry z odtworzonym autem i ponowne wczytanie (G3). ? Auto ze zużytymi częściami (czy stan części wraca 1:1, nie tylko auto 100%). ? Miejsce na parkingu vs w garażu (`ReturnPlaceIndex`, `HasCustomPosition`).

## 4. Skala stanów i wrak z danych (2026-11-30, `Scripts/probe_partstates.cs`, `try_wreck.cs`)

- ✔ G2 (użytkownik): odtworzony Mayen wygląda normalnie, jeździ. ✔ G3: po zapisie i wczytaniu gry auto jest, ten sam CarUID 18178.
- ✔ Skala: `PartState.Condition`, `Dirtness`, `BodyPartState.Dent`, `Dust`, `WashFactor` to `ushort`, **65535 = 100%**. Nowe auto: wszystko 65535, `Dent=0`, `Dust=0`, `WashFactor=65535`.
- ✔ `CarSaveData.Parts` (233 dla Mayena): mechanika, `Path` np. `FCSusp/tuleja_1(3)` (grupa/część(numer)), `Unmounted`, `Examined`, `Quality`. `CarParts` (`ICarPartState`, rzutowanie przez `new Il2CppSystem.Object(cpi.Pointer).TryCast<...>()`): `BodyPartState` 25 (Id np. `body`, `bumper_front`, `door_front_left`; `Condition`, `Dent`, `Dust`, rdza `OutsideRustEnabled`, `IsUnmounted`), `InteriorPartState` 5 (`details`, `seatLeft`, `seatRight`, `bench`, `steeringWheel`), `LicensePlatePartState` 2. Właściwości `Condition`/`OutsideRustEnabled` są wirtualne tylko do odczytu: zapis przez `_Condition_k__BackingField` itd.
- ✔ Lacroix 15427 (`CarWorkingState=No`): części 20–45%, 3 zdjęte, karoseria 6–21% z wgnieceniami i rdzą, wnętrze `details` 8%.
- ✔ `try_wreck.cs` (zielony Mayen 18176): oryginał w `%TEMP%\crc_test_18176_orig.b64`. W danych z pliku: 85% części 0–3%, reszta 25–60%, karoseria 0–5% + wgniecenia 75–100% + rdza, wnętrze 0–3%, `CarWorkingState=No`. Usunięcie i wczytanie: auto jest, ten sam CarUID i tablica, średnio 7% stanu części, bez błędów w logach. **Wrak da się zrobić na samych danych, bez auta w scenie.**
- ? Wygląd wraku i czy gra uznaje go za niesprawny (G4). ? Czy `CarWorkingState` ustawione ręcznie coś zmienia, czy gra liczy je sama.

## 5. Zdejmowanie części z danych: "crash" (2026-11-30, `Scripts/probe_partids.cs`, `try_crash.cs`)

- ✔ G4 (użytkownik): wrak z `try_wreck.cs` wygląda na zniszczony i zakurzony, **nie odpala**.
- ✔ Id karoserii Salema Aries MK3 (34 `CarParts`): `body`, `bumper_front/rear`, `door_front_left/right`, `door_rear_left/right`, `fender_front_left/right`, `headlight_left/right`, `hood`, `mirror_left/right`, `sideskirt_left/right`, `taillight_left/right`, `trunk`, **szyby jako osobne części**: `window_front`, `window_back`, `window_body_left_1`, `window_body_right_1`, `window_door_front_left/right`, `window_door_rear_left/right`; wnętrze `details`, `seatLeft`, `seatRight`, `bench`, `steeringWheel`; tablice `license_plate_front/rear`. Mayen ma 25 części karoserii (inny zestaw): listę brać z danych auta, nie z tabeli.
- ✔ Koła w `Parts`: `FLSusp/rim_7` (felga) i `FLSusp/rim_7/tire` (opona), tak samo `FR`, `RL`, `RR`. Grupy `Parts`: zawieszenia `FCSusp/FLSusp/FRSusp/RCSusp/RLSusp/RRSusp`, silnik `engine25_v6_231/...`, osprzęt `#Cooling2`, `#Battery4`, `#FuelTank`, `#ABS`, `#ECU3`, `#FuseBox1`, wydech `#ExhaustSet_H-12`, `#Muffler_O-3` itd.
- ✔ `try_crash.cs` (czerwony Salem 18177, oryginał `%TEMP%\crc_test_18177_orig.b64`): `BodyPartState._IsUnmounted_k__BackingField = true` dla 9 części (zderzak przedni, maska, oba reflektory, lewy błotnik, lewe przednie drzwi, przednia szyba, szyba lewych drzwi, tylna szyba), `PartState.Unmounted = true` dla opony `FLSusp/rim_7/tire`, uszkodzone prawy błotnik, prawe drzwi, karoseria, przednie lewe zawieszenie, chłodzenie. Po wczytaniu gra zgłasza dokładnie te 10 zdjętych części, ten sam CarUID i tablica, bez błędów w logach.
- ? Wygląd (G5). ? Czy zdjęta część trafia gdzieś jako przedmiot (nie powinna: auto po wypadku jej nie ma).

## 6. Miejsce auta i podnośnik (2026-11-30, `Scripts/probe_places.cs`)

- ✔ G5 (użytkownik): Salem po `try_crash.cs` wygląda jak wrak po crashu.
- ✔ `cl.placeNo` (`Il2Cpp.CarPlace`: `Entrance1–3`, `CarLifter1–3`, `PaintShop`, `Dyno`, `DiagnosticPath`, `CarWash`, `GarageParking`, `AdditionalGarageParking`, `None`). `cl.IsCarOnLifter()`, `cl.GetLifterState()` (`Floor`, `Middle`, ...), `cl.GetConnectedLifter()`. Salem przeniesiony przez użytkownika na podnośnik: `place=CarLifter1 onLifter=True lifterState=Middle lifter=Car_lift_c2(Clone)`.
- ✔ `CarLoaderPlaces.Get()`: `IsCarOnLifter(CarPlace)`, `LifterExists`, `IsLifterMoving`, `CarIsOnGarageParkingPlace(cl, false)`. Uwaga: `GetCarLoaderForPlace(CarLifter2/3)` zwraca jakieś auto, choć podnośnika nie ma (`exists=False`): nie ufać bez `LifterExists`.
- ✔ Dwa auta mają `place=None` i nie stoją na parkingu garażu (Lacroix 15427, Bolt 168272): ? gdzie są (wolne ustawienie, inny teren). Mayen 10252 (`#CarLoader2`) zniknął z listy od poprzedniego odczytu (? usunięty / sprzedany przez użytkownika).
- ✔ (2026-11-30, test użytkownika) Bolt 168272 stał luzem na ulicy (`place=None onGarageParking=False`); użytkownik wjechał nim na parking: `place=None onGarageParking=True`. **`placeNo` nie zmienia się przy jeździe gracza** (ustawia je tylko gra przy przestawianiu), więc o tym, czy auto stoi na parkingu, decyduje `CarLoaderPlaces.Get().CarIsOnGarageParkingPlace(cl, false)`. Lacroix 15427 zniknął (sprzedany przez użytkownika); Mayen 10252 też zniknął wcześniej.
- ? Czy `CarIsOnGarageParkingPlace(cl, true)` (sprawdzanie narożników) odrzuca auto stojące krzywo / w połowie miejsca. ? Parking dodatkowy (`AdditionalGarageParking`) i miejsce przed biurem: czy `CarIsOnGarageParkingPlace` je obejmuje.

## 7. Kiedy auto nie odpala (2026-11-30, `Scripts/probe_engine.cs`, `try_nostart.cs`)

- ✔ Gra liczy to sama: `Il2Cpp.CarHelper.CheckEngineState(carLoader, updateWorkingState: false, out float avg)` -> `Il2Cpp.EngineState`: `OnlyKeys` (brak reakcji, `avg=-2`), `OnlyStarter` (kręci rozrusznik, nie zapala, `avg=-1`), `EngineWorking` (`avg` = średni stan silnika), `None`, `ForceStarterLoop`. Działa tylko dla auta w scenie.
- ✔ Flaga `CarWorkingState` (Yes / No / Unknown) **nie wpływa** na odpalanie (sprawne auto z `No` dalej `EngineWorking`). To tylko zapamiętany wynik / informacja dla UI i wyceny (`CarValueHelper.GetCarOperationalStatusModifier`).
- ✔ Zużycie samo nie unieruchamia: Lacroix i Bolt ze średnią 26% odpalają; Mayen z całym silnikiem na 20% odpala (`avg=0.515`).
- ✔ Test na zielonym Mayenie (cfg 1, silnik i4), jedna zmiana naraz w danych, wczytanie, `CheckEngineState`:

| Usterka (stan 0 albo zdjęte) | Wynik | Objaw dla gracza (propozycja etykiety) |
|---|---|---|
| akumulator (`akumulator`) 0% lub zdjęty | OnlyKeys | "Won't start, nothing happens" |
| rozrusznik (`r4_rozrusznik_1`) 0% | OnlyKeys | jw. |
| ECU (`ecu_1`) 0% | OnlyKeys | jw. |
| bezpieczniki i przekaźniki (`fuseMedium_*`, `relay_*`) 0% | OnlyKeys | jw. |
| cały silnik 10% / 3% | OnlyKeys | jw. (próg między 10% a 20%, ? dokładnie) |
| świece (`swieca_2`) 0% | OnlyStarter | "Cranks but won't start" |
| cewka zapłonowa (`cewka_1`) 0% | OnlyStarter | jw. |
| pompa paliwa (`pompa_1`) 0% | OnlyStarter | jw. |
| filtr paliwa (`filtr_paliwa_1`) 0% | OnlyStarter | jw. |
| wtryskiwacze (`i4_wtrysk`) 0% | OnlyStarter | jw. |
| łańcuch rozrządu (`i4_lancuch`) 0% | EngineWorking | (nie unieruchamia) |

- ✔ Wniosek do modu: awaria "nie odpala" = jedna z części krytycznych na 0% (albo zdjęta) w danych auta. Gracz znajdzie dokładnie tę usterkę w garażu. Nazwy części zależą od silnika (np. `r4_rozrusznik_1` w i4 Mayena): dobierać po rodzaju (akumulator, rozrusznik, świece, cewka, pompa, filtr, wtrysk, ECU, bezpieczniki), nie po stałej nazwie. Przy powrocie auta do floty mod może sprawdzić `CheckEngineState` (auto jest wtedy w scenie), żeby ustawić status czerwony "Won't start".
- Zielony Mayen 18176 po teście wrócił do oryginału (sprawny, nie wrak).

## 8. Wnętrze (2026-11-30, dane z `probe_partstates.cs`)

- ✔ Wnętrze w zapisie to tylko `InteriorPartState.Condition` (5 części: `details`, `seatLeft`, `seatRight`, `bench`, `steeringWheel`). Nie ma osobnego pola brudu wnętrza: "zniszczone / wytarte wnętrze" = niski `Condition`. Brud jest tylko na zewnątrz (`BodyPartState.Dust`, `WashFactor`) i na częściach mechanicznych (`PartState.Dirtness`). Metody auta: `GetDustValue`, `SetDustOnAllParts`, `GetWashFactorValue`, `SetWashFactorOnAllParts`.
- ? Jak niski `Condition` siedzeń wygląda w grze (wytarte czy porwane) i czy da się go naprawić / wymienić. Etykieta "Dirty seats" z wizji = niski stan siedzeń.

## 9. Stały komunikat w grze (2026-11-30)

- ✔ Framework (`UIPrompt.Show/Warning/Error`) ma tylko komunikaty z czasem (`duration`), bez trybu stałego. Simple Console używa ich i `Il2CppCMS.UI.UIManager.Get().ShowPopup(text, Il2Cpp.PopupType, unique)`.
- ✔ Gra ma popupy stałe (np. `ShowDeliveryWaitingPopup`, `ShowNewCarWaitingPopup`, ukrywane osobno) i `HidePopup(instant, PopupType)`. Typy: `Normal`, `Moving`, `GameMode`, `Buy`, `Tutorial`.
- ✘ `try_popup.cs` (GameMode) znika, niżej pasek przewijany.
- ✘ (G6, użytkownik) `UIManager.ShowPopup(..., PopupType.GameMode, true)`: komunikat widoczny, ale **znika** po chwili. Nie nadaje się na stały komunikat.
- ✔ Stały komunikat gry ("NEW CAR AT PICKUP POINT", przewijany tekst przez cały czas) to **pasek przewijany**: `Il2CppCMS.UI.Popup.PopupManager25` (`Object.FindObjectOfType`), `ShowScrollingPopup(byte id, string text, bool force)`, `HideScrollingPopup(byte id, bool force)`, `IsScrollingPopupActive(byte id)`, `UpdateScrollingPopupText(byte id, string)`. Gra używa numeru **1** dla "NEW CAR AT PICKUP POINT" (jedyny aktywny 2026-11-30). `try_scrollpopup.cs`: nasz pasek na numerze **200** (`IsScrollingPopupActive(200)=True`), ukrycie `try_scrollpopup_hide.cs` (G8 zaliczony: pasek żółty, tekst przewija się, wielkie litery, **dwa paski widoczne naraz**, nie znika sam). ? Czy pasek przetrwa zmianę sceny / wczytanie (raczej nie: mod pokazuje go ponownie po wejściu do garażu, póki saldo < 0).

## 10. CarUID tuż po wczytaniu (2026-11-30, test etapu 3)

- ✔ **`DeleteCar` i `LoadCarFromFile` uruchamiają w grze `Resources.UnloadUnusedAssets`** (`Player.log`: "Unloading N unused Assets" po każdej rejestracji i wczytaniu). Niszczy to obiekty Unity trzymane tylko w C# (np. world-space `PanelSettings` BlastCoreOS w trybie 2D): od 2026-11-30 chroni je sam BlastCoreOS (`BlastCoreScreenDisplay2D.Show`, ich goale G258, G259); nasze obejście `CarBridge.ProtectPanelSettings` usunięte po poprawce (test bez obejścia: G15).
- ✔ Bolt 168272 po `LoadCarFromFile`: w chwili ustawienia `CarID` gra pokazała `CarUID=18527`, kilka sekund później (rejestracja #4) znowu `168272`. CarUID trzeba czytać dopiero, gdy się ustabilizuje: `CarBridge.DoSpawn` czeka do 6 s na oczekiwany numer.

## 11. Obejrzane części (2026-11-30)

- ✔ `PartState.Examined` (bool, z setterem) jest w `CarSaveData.Parts`, więc przechodzi przez zapis moda. Na scenie odpowiada mu `PartScript.IsExamined` i metoda `PartScript.Examine(float)`.
- ✔ `Scripts/probe_examined.cs` i `probe_examined2.cs`: 3 auta w scenie (Lacroix, Luxor, Salem), 0 obejrzanych części w zapisie i 0 z 667 `PartScript` na scenie.
- ? Czy gra ustawia flagę przy oglądaniu części w trybie inspekcji i czy po `LoadCarFromFile` z `Examined=false` pokazuje stan jako nieznany: do sprawdzenia (G50).
