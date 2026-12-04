# CarRentalCompany: instrukcja dla agenta

Mod do gry **Car Mechanic Simulator 2027** (Demo; Unity 6000.3, **IL2CPP**, MelonLoader 0.7.2, net6). **Wypożyczalnia aut** jako strona w przeglądarce **BlastCoreOS**: gracz rejestruje swoje auta we flocie (auto znika ze sceny, dane idą do pliku moda), zatrudnia kierowców, ustala ceny, reaguje na trendy, awarie, kradzieże i opinie klientów. Płatności przez bank Redline. Pełna wizja: `Docs/Design/vision.md`. Stan: **1.0.0 (wydane 2026-12-02), 1.1.0 przygotowane (2026-12-03: nowe zużycie, zdarzenia, ekonomia, wypłaty ubezpieczeń z mailem)**: strona `carrental.com`, firma, flota, zdjęcia, konto firmy, kierowcy, rozliczenie o 06:00, klienci i dowozy (czas oczekiwania), zużycie i awarie na danych auta, etykiety, opinie, trendy, fame i kampanie reklamowe, zwroty w kalendarzu BlastCoreOS, mail po założeniu, ubezpieczenia i zdarzenia (kradzież, wypadek, pożar, utonięcie), raport stanu auta (tylko części obejrzane przez mechanika), opieka nad autami i dziennik kierowców, Renting ON/OFF, popyt w ustawieniach. Projekt: `Docs/Design/economy.md`, `rentals.md`. Dalej: poprawki po wydaniu i balans. Badania gry: `Docs/Research/CarStorage.md`.

- **Z użytkownikiem rozmawiaj po polsku.** Krótko i konkretnie.
- **Teksty widoczne dla gracza i logi moda po angielsku. Komentarze w kodzie po polsku.** Dokumenty w `Docs/` po polsku.
- **Nie zgaduj.** To IL2CPP: zrzut gry ma tylko sygnatury, bez ciał metod. Nazwy bierz ze zrzutu albo z kompilacji (`Scripts/_build_check.sh`); zachowanie sprawdzaj skryptem REPL w grze, nie z pamięci.
- **"CMS2026" w nazwach zależności to nie błąd** (gra zmieniła nazwę na 2027): `CMS2026SimpleConsole.ConsoleAPI`, `_CMS2026_UITK_Framework`, `CMS2026UITKFramework`, folder gry `…Car Mechanic Simulator 2026 Demo`. Nie poprawiaj.

## Gdzie co jest

| Ścieżka | Co tam jest |
|---|---|
| `*.cs` (root) | Kod moda, płasko (21 plików). **Mapa i przepływ danych: `Docs/Design/architecture.md`.** |
| `Scripts/` | `_build_check.sh` (kompilacja bez gry), `_check.sh` (kompilacja skryptu REPL), skrypty REPL `probe_*.cs` / `try_*.cs`. **Wyłączone z kompilacji w csproj.** |
| `Docs/Design/vision.md` | **Wizja moda od użytkownika** (uporządkowana, z oznaczeniem decyzji [U] / propozycji [P] / do zbadania [?]), luki do decyzji (14, pytania w `Docs/pytania.md`), etapy (15), oryginalny tekst (16). |
| `Docs/Design/` | Decyzje i zasady działania (bez kodu). |
| `Docs/Research/CarStorage.md` | **Wiedza o aucie w grze**: CarUID, tablice, zapis stanu (TryCreateCarSave + MemoryPack), DeleteCar / LoadCarFromFile, skala stanów, wrak i crash z danych, parking i podnośnik, "nie odpala" (CheckEngineState), wnętrze, stały pasek komunikatu. |
| `Docs/Research/OpenQuestions.md` | Pytania badawcze (większość zamknięta, otwarte: zmiana dnia, przewijanie czasu). |
| `Docs/Research/` | Wiedza o grze zdobyta w tym repo (z datą i legendą ✔/?/✘). |
| `Docs/BACKLOG.md` | Otwarte zadania, znaleziska, ryzyka, prośby do innych repo. Zrobione idą do `Docs/History/backlog-done.md`. |
| `Docs/playtestGoals.md` | Goale do sprawdzenia w grze (`G<n>`). Zasady na górze pliku. |
| `Docs/ZADANIE.md` | Bieżące zadanie (komenda `/zadanie`). |
| `Docs/Release.md` | Checklista publikacji, lista tymczasowych rzeczy w kodzie. |
| `Docs/ForOtherRepos/` | Treści dla agentów innych repo (użytkownik przenosi ręcznie). |
| `Docs/History/` | Archiwum (dziennik odkryć `log.md`, zrobione zadania). Tylko grepem. |
| `Docs/screens/` | Zrzuty od użytkownika (`AUTA.png`: 7 aut dema). |

**Nie czytaj i nie zmieniaj:** `bin/`, `obj/`, `.vs/`, `.git/`, `*.sln`. `CarRentalCompany.csproj` tylko, gdy zadanie tego wymaga.

### Wiedza wspólna (tylko odczyt, w innych repo użytkownika)

| Plik | Co tam jest |
|---|---|
| `C:\Users\usmat\source\repos\BlastCoreOS\Docs\Design\modules.md` | **Publiczne API BlastCoreOS dla modułów**: `BlastCoreWebAPI` (strony), `BlastCoreBankAPI` (jedyna droga płatności), `BlastCoreMailAPI` (poczta), `BlastCoreCalendarAPI`, `BlastCoreGameDataAPI` (auta, wersje, części z gry), `BlastCoreProfileStorage` (dane per zapis gry: kontrakt w sekcji "Dane modułów per zapis gry"). Czytaj przed każdą zmianą integracji. |
| `C:\Users\usmat\source\repos\BlastCoreOS\Docs\Design\web.md`, `ui.md`, `bank.md`, `mail.md`, `avatars.md` | Przeglądarka (adresy, podstrony, wysokość treści), zasady UI (motyw `01 Core/BlastCoreTheme.cs`), bank, poczta, plan wspólnej bazy portretów. |
| `C:\Users\usmat\source\repos\BlastCoreOS\Docs\Research\GameInternals.md` | Wiedza o grze 2027 (gracz, wejście, UI, czas gry, zapis, dane aut i części, tablice). Duży: tylko grepem. |
| `C:\Users\usmat\source\repos\BlastCoreOS\Docs\Research\Parking.md`, `Port2027.md`, `Ecosystem.md` | Parking gry, port 2027, ekosystem modów i wersje zależności. |
| `C:\Users\usmat\source\repos\CMS2026_OXL\` | **Najbliższy wzorzec**: moduł-strona BlastCoreOS. `GameBridge.cs` i `GameCarAccess.cs` (spawn auta, zużycie części w 2027, pułapki interopu), `OXLSite.cs` (strona), `SellerProfile.cs` (avatary), `OXLSaveSlot.cs` (dane per zapis), `Docs/Research/Port2027.md`, `Market.md`, `ConsoleScripts.md` (archiwum ~100 starych skryptów REPL). Duże pliki tylko grepem. |
| `C:\Users\usmat\source\repos\GlideRail\Docs\Research\Repl.md` | Skrypty REPL: szablon, pułapki, co działa w Roslynie konsoli. |
| `C:\Users\usmat\source\repos\GlideRail\GlideUi.cs`, `Docs\Design\decisions.md` | Wzór `CursorManager` (bilansowanie paneli frameworka). |
| `C:\Users\usmat\source\repos\_CMS2026_UITK_Framework\BasicAPI.md`, `ProAPI.md` | API frameworka UI (panele, `UIPrompt`). |
| `C:\Users\usmat\source\repos\CMS2026-Simple-Console\apiReadme.md`, `Docs\AgentBridge_ForAgents.md` | API konsoli (rejestracja komend) i Agent Bridge. |

### Poza repo (tylko odczyt)

| Ścieżka | Co to jest |
|---|---|
| `C:\Users\usmat\source\repos\cms2027assembly\` | Zrzut `Assembly-CSharp` gry 2027 (tylko sygnatury). `Il2CppCMS/Core/Car/CarLoader.cs` 900 KB, `Il2Cpp/CarDebug.cs`: tylko grep. Nigdy całych katalogów. |
| `C:\Users\usmat\source\repos\BlastCoreOS\`, `CMS2026_OXL\`, `GlideRail\`, `_CMS2026_UITK_Framework\`, `CMS2026-Simple-Console\` | Inne mody użytkownika. **Nie edytuj.** Potrzebna zmiana = wpis w `Docs/BACKLOG.md` (prośby), treść w `Docs/ForOtherRepos/`, informacja w raporcie. |
| `C:\Program Files (x86)\Steam\steamapps\common\Car Mechanic Simulator 2026 Demo\` | Gra (folder ma starą nazwę, exe i `_Data` są "2027"). `Mods/CarRentalCompany/Resources/avatars/{male,female}` (70 + 45 PNG od użytkownika), `MelonLoader/Latest.log`, `Player.log` w `%USERPROFILE%\AppData\LocalLow\Red Dot Games\Car Mechanic Simulator 2027 Demo\`. **Nie zmieniaj niczego w folderze gry** (DLL kopiuje build w VS). |

Zakazy edycji poza repo są też w `.claude/settings.json`. Nowe repo w tabelach = nowy wpis deny.

## Jak szukać (oszczędnie)

1. Po zimnym starcie: ten plik, **pierwsza linia `Docs/ZADANIE.md`** (`[ … ]`, wiadomość użytkownika, ma pierwszeństwo), to, co zadanie wskazuje.
2. Funkcja moda: `Docs/Design/vision.md` (sekcja tematu), potem dokumenty w `Docs/Design/`.
3. Gra: najpierw wiedza wspólna (wyżej) i `Docs/Research/`, potem zrzut grepem, potem kod OXL (jak to już zrobiono), na końcu skrypt REPL.

## Twarde zasady moda (naruszenie = mod się nie włączy, psuje grę albo gubi rzeczy gracza)

1. **`MelonGame` musi wskazywać "Car Mechanic Simulator 2027 Demo" / "Car Mechanic Simulator 2027"** (`CarRentalPlugin.cs`). Z "2026" MelonLoader odrzuca mod.
2. **Typy gry z interop** (`Il2CppCMS.*`, `Il2Cpp.*`). Nazwy po stringach i refleksja: potwierdź w zrzucie albo skryptem. Każde wywołanie gry w `try/catch` z logiem.
3. **Auto i pieniądze nigdy nie giną.** Rejestracja: najpierw pełny zapis danych auta na dysk i weryfikacja odczytu, dopiero potem usunięcie ze sceny. Wyciągnięcie to transakcja (wzór OXL `GameBridge.DoSpawn`): najpierw udany spawn (`CarID` ustawione), dopiero potem zmiana stanu karty i opłata; brak miejsca albo błąd = cofnięcie i komunikat. Do systemu tylko auto na parkingu garażu (`CarIsOnGarageParkingPlace`). Opłata (licencja, rozbudowa, pensje) pobierana tylko, gdy akcja się udała. Każda zmiana w tym obszarze dostaje goal.
4. **Tablica rejestracyjna jest kluczem auta.** Nie wpuszczamy auta bez tablicy, z pustą, z różną przód/tył albo z duplikatem tablicy z systemu (wyjątek: to samo auto wraca po wyciągnięciu). Podmiana auta pod tą samą tablicą = błąd dla gracza (`vision.md` 3).
5. **Ukryte reguły zostają ukryte.** Szanse kradzieży, utonięcia, pożaru i awarii nie są pokazywane graczowi liczbowo (`vision.md` 9). Gracz widzi skutki i etykiety.
6. **Zastosowania aut: ręczna tabela per model** (decyzja użytkownika 2026-11-30, `vision.md` 6) plus czarna lista uroczystości. Auto spoza tabeli (pełna gra: ponad 100 aut) nie może wywrócić moda: dostaje zastosowania domyślne z danych gry i ostrzeżenie w logu. Ceny bazowe z wartości auta z gry.
7. **Dane graczy** (plik floty, konto firmy, ustawienia): per zapis gry przez `BlastCoreProfileStorage` (folder `DataRoot/CarRental/`, kontrakt w `modules.md`), zapis do kopii roboczej od razu po zmianie; zapis gry je zatwierdza, wyjście bez zapisu porzuca (decyzja użytkownika). Tylko gra solo (bez multiplayera). Format zmieniamy ze zgodnością wstecz. Nieznane auta/części z pliku pomijać z logiem, nie wywracać wczytania. Liczby w zapisie `InvariantCulture`.
8. **Zależności:** BlastCoreOS i Framework twarde (csproj), Konsola miękka (refleksja po `CMS2026SimpleConsole.ConsoleAPI`, mod działa bez niej). Płatności tylko przez `BlastCoreBankAPI`. Po aktualizacji `BlastCoreOS.dll` mod trzeba przebudować.
9. **Unity API tylko na głównym wątku. Sesja w scenie z "garage".** Nie trzymaj referencji do obiektów gry przez zmianę sceny. Panele frameworka bilansują `CursorManager`.
10. **UI: angielski, bez emoji i symboli Unicode** (font UI Toolkitu rysuje je jako kwadraty).
11. **`Scripts/**` nie trafia do DLL** (`<Compile Remove="Scripts/**" />`, nie usuwaj). Tymczasowe flagi testowe wpisuj do `Docs/Release.md`.

## Zasady kodu

- **C# bez łamania argumentów** w nowym kodzie (jedna linia, nawet długa). LangVersion 10, net6.0, `Nullable` wyłączone.
- **Pełne ścieżki plików** w każdej odpowiedzi.
- **Komentarze po polsku**, mówią "dlaczego" i "co gracz widzi".
- **Logi:** `Log.Msg/Warning` z prefiksem `[CRC]` albo `[CRC:TAG]` (istniejące: `SAVE`, `BANK`, `SITE`, `CAR`, `FLEET`, `PHOTO`, `ECO`, `STAFF`, `SIM`, `WEAR`, `ADS`, `MAIL`, `CAL`, `INS`), po angielsku, z konkretnymi wartościami. Błędy rejestracji aut, zapisu i pieniędzy logowane zawsze.
- **Bez myślników** (`—`, `–`, ` - ` jako myślnik) w tekstach dla gracza (UI, README, Nexus). Nie dotyczy komentarzy ani `Docs/`.
- **Nie zostawiaj martwego kodu.** Usuwając coś, usuń też wpisy w dokumentach albo wpisz to do `BACKLOG.md`.
- Nie przerabiaj na zapas: jedna funkcja na raz, zgodnie z etapami `vision.md` 15.

## Skrypty REPL i test w grze

Szczegóły i pułapki: `C:\Users\usmat\source\repos\GlideRail\Docs\Research\Repl.md`. Skrót:
- Plik `Scripts/<nazwa>.cs` = **ciało metody** `__Repl.Execute()` (bez `using`, bez klas; pomocniki jako delegaty). Wynik przez `Print("…")`. Długie operacje przez `MelonLoader.MelonCoroutines.Start(...)`.
- **Przed uruchomieniem sprawdź kompilację:** `bash Scripts/_check.sh Scripts/<nazwa>.cs` (harness w `%TEMP%`; skrypt używający niezbudowanego kodu moda: `CRC_DLL=<ścieżka DLL>`).
- **Agent Bridge (Simple Console 1.4.0+):** `bash C:/Users/usmat/source/repos/CMS2026-Simple-Console/Scripts/game.sh status` (`inGame:true` = testuj sam), `game.sh cmd "<komenda>"`, `game.sh eval C:/Users/usmat/source/repos/CarRentalCompany/Scripts/<nazwa>.cs`. Wynik w JSON, logi moda w `Latest.log`. Nie odpowiada = poproś o uruchomienie gry i `agent_bridge on` + `agent_bridge confirm`.
- Prosząc użytkownika o uruchomienie: pełna komenda w osobnej linii, `runfile C:\Users\usmat\source\repos\CarRentalCompany\Scripts\<nazwa>.cs` (nie sama nazwa, nie `run`).
- **Przewijanie czasu do testów symulacji: `game.sh cmd "addtime N"`** (nie `settime`: nie przesuwa kalendarza). `addtime` ma animację słońca, im dłuższe przewinięcie, tym dłużej trwa (sekundy): czas gry czytany zaraz po komendzie jest jeszcze w trakcie zmiany, czekać, aż przestanie rosnąć (użytkownik 2026-11-30, też OXL `log.md`).
- **Skrypt, który zmienia stan auta, parkingu albo pieniądze:** najpierw zapytaj i poproś o zapis gry. Użytkownik jest potrzebny do oceny wyglądu i restartu gry po buildzie.

## Przebieg pracy

1. Użytkownik opisuje zadanie w `Docs/ZADANIE.md` (komenda `/zadanie`) albo w rozmowie. Punkty numerowane, odwołuj się do numerów. Wynik w sekcji `## Wynik`.
2. **Każda zmiana zachowania w grze = implementacja + goal** w `Docs/playtestGoals.md`.
3. **Kompilacja:** przed oddaniem zmian `bash Scripts/_build_check.sh` (kompiluje w `%TEMP%`, nie kopiuje DLL). Potem użytkownik buduje w VS; build kopiuje DLL do `Mods` (target `CopyToMods`), więc **gra musi być zamknięta**. Błędy z VS poprawiasz, zanim zaczniesz coś nowego.
4. **Po teście:** `…\Car Mechanic Simulator 2026 Demo\MelonLoader\Latest.log` grepem po `[CRC`, `[probe]` i numerach goali. Ostrzeżenie `[CursorManager] Release() called with count already 0` = błąd do zbadania. Goal działa: usuń, wniosek do `Docs/Design/` albo `Docs/Research/`. Nie działa: poprawka (nowy goal) albo `BACKLOG.md`.
5. **Duże zadania w etapach.** Po etapie raport i czekaj na wynik; dalej dopiero po słowie "dalej". Nowa decyzja użytkownika wygrywa z `Docs/Design/`: zaktualizuj dokument w tej samej partii i napisz o tym.
6. **Dokumenty:** decyzje w `Docs/Design/` (bez kodu), wiedza o grze w `Docs/Research/` (z datą i ✔/?/✘), krótki wpis w `Docs/History/log.md`.
7. **Git:** nie commituj bez prośby. Użytkownik przegląda diff i commituje sam.
8. Nie używaj artefaktów, dokumentów Google ani innych dodatków. Wszystko w plikach projektu.
9. Brak dostępu do pliku (np. po kompresji kontekstu) = przerwij i poproś o niego, nie zgaduj zawartości.
