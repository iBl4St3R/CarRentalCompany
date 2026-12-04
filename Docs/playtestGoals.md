# Goale do sprawdzenia w grze

## Zasady

- Goal = co zrobić w grze i co ma się stać. Numeracja ciągła od G1, numerów nie używamy ponownie.
- Agent sam sprawdza przez Agent Bridge i logi wszystko, czego nie trzeba widzieć. Na resztę są **pytania na dole pliku**: użytkownik odpowiada tylko tam (po `Odp:`).
- Goal działa: agent go usuwa, wniosek idzie do `Docs/Design/` albo `Docs/Research/`, notatka do `Docs/History/log.md`. Nie działa: poprawka z nowym goalem albo `Docs/BACKLOG.md`.
- Nowy skrypt badawczy = goal z dopiskiem `OUA:` (co agent odczytał z wyniku).
- Przed testem po zmianie kodu: zamknij grę, zbuduj w VS, uruchom grę przez Steam, włącz Agent Bridge.

Następny numer: **G72**

## Otwarte goale

| Goal | Co ma działać | Kto sprawdza |
|---|---|---|
| G71 | Missed customers: przy wolnych autach z Ceremony w wyglądzie poniżej 80% pasek na Flocie pisze "Ceremony xN turned your cars down, the body or interior was not in top shape", a "no free car" tylko dla zastosowań bez wolnego auta; w Rentals / Trends wiersz Ceremony "looks: N". OUA: `Scripts/probe_missed.cs` (zastosowania i wygląd wolnych aut). Próg 80%: ST4343SE i PKC-001 (85%) są teraz brane na uroczystość z opinią "Not good enough for our event." (minus 1); auto od 90% wyglądu bez tej uwagi. | Użytkownik + agent (probe) |
| G70 | Mycie włączone (Staff): Bring to garage przywozi auto bez kurzu na karoserii, w logu `[CRC:FLEET] ... washed by the driver on the way to the garage`. Mycie wyłączone, laweta albo "Drive it myself": auto przyjeżdża tak brudne, jak było. | Użytkownik + agent (log) |
| G69 | Ubezpieczenia o połowę: okno Insurance pokazuje Basic liability $50/wk, Accident damage 0,575% wartości auta, Theft 0,15%, Fire 0,125%, Water 0,1375% (minimum $20); przycisk na karcie i koszt tygodniowy w Finance o połowę niższe. Daty: Staff log, Finance, karta wynajmu ("Back ..."), lista zleceń, raport i maile pokazują datę "dd.MM.yyyy HH:mm" (np. 04.02.0001 08:30) zamiast "Day 35, 08:30"; teksty mieszczą się w kolumnach. Logi `[CRC` też z datą. | Użytkownik + agent (log) |
| G68 | Firma z saldem poniżej zera: sprawne auto na placu ma przycisk "Drive it myself" zamiast "Tow to garage $300"; klik = auto na parkingu garażu, saldo bez zmian, czas gry bez zmian, w logu `[CRC:FLEET] ... player drives it to the garage for free`. Auto z błędem krytycznym nadal "Tow to garage $300" z odmową. Po wpłacie na konto (firma działa) wraca "Bring to garage". | Agent (log) + użytkownik |
| G67 | Mycie po odbiorze: Staff log przy odbiorze brudnego auta pisze "picked up ... and will wash it at the car wash" (albo "will vacuum the interior"), przy dowozie tylko "filled the tank". W logu `[CRC:SIM] #N ... cleaned after pickup`. Lista zleceń na Rentals pokazuje godzinę powrotu z myciem. Dowóz krótszy, opinie bez "The car was dirty." przy włączonym myciu. | Agent (log) + użytkownik |
| G66 | Ubezpieczone zdarzenie: bez przycisku Claim; kwota od razu na koncie firmy (Finance: Insurance payout), mail od Bluebolt Mutual Insurance (auto, co się stało, kwota, bez odpowiedzi), w logu `[CRC:INS] paid ...` i `[CRC:MAIL] insurance mail`. Kradzież / pożar / utonięcie z polisą: auto znika z floty. Strona i log po starcie pokazują Loaded 1.1.0. | Agent (log) + użytkownik |
| G65 | Wypadek, który zdjął części: karta po zwrocie ma czerwone MISSING PARTS z tekstem o holowaniu, auto nie jest wynajmowane; przycisk holowania do garażu. | Agent (log) + użytkownik |
| G61 | Zdarzenia na Medium: po 4 tygodniach gry (flota ok. 7 aut) 1–4 zdarzenia w logu `[CRC:INS] incident`, głównie wypadki (auto wraca z pogniecionym przodem). Składki: G69. | Agent (log) + użytkownik |
| G60 | Stary zapis (sprzed etapu 2) wczytuje się z Incidents = Medium (✔ 2026-12-03); zdarzenia (wypadek, kradzież, pożar) dalej się zdarzają i karty STOLEN / BURNED działają jak dawniej. | Agent (log) + użytkownik |
| G56 | Stawki: ceny aut na kartach ok. 1,6x wyższe niż przed zmianą (np. XSUM4C 904 -> ok. 1 450 / dobę przy 100%). Mod settings: nowy wiersz "Rental rates" Low / Medium / High; Low obniża ceny wszystkich kart do ok. 0,6x, High podnosi do 1,5x, po zapisie i wczytaniu gry wybór zostaje. Okno ustawień mieści wszystkie wiersze i 3 linie opisu. | Użytkownik |
| G54 | Po kilkunastu dobach wynajmu Bring to garage: w garażu większość części 60–90%, kilka wyraźnie złych (30–50%) w układach z etykiet; silnik nie jest równo zjechany jak WN82ML (blok i głowica prawie nietknięte), wnętrze nie spada o 40% w tydzień. OUA: `Scripts/probe_wear.cs` (węzły, rozkład, najgorsze części). Szybciej: `Scripts/try_wearsim.cs` (60 dób na kopii danych, Daily i Offroad): po złagodzeniu tabeli 4.4 Offroad ma dawać kilka do kilkunastu części na wizytę, nie 15–48. | Użytkownik + agent (probe) |
| G51 | Ikony z `Mods/CarRentalCompany/Resources/Images`: w polu adresu przy `carrental.com` ikona `site_icon.png` (nie litera), w nagłówku strony na lewo od nazwy firmy `logo_mark.png` zamiast "CR". Bez plików: dawny wygląd i w logu `[CRC:SITE] Image missing`. | Użytkownik |
| G48 | 0.6.1: Staff log podaje imiona i nazwiska kierowców (nie "Driver and Driver") i auta jako "Bolt Nevada [TABLICA]"; dwie załogi naraz to dwie różne pary i dwa różne auta robocze. | Użytkownik + agent (addtime) |
| G49 | Auto robocze w drodze z załogą: zamiast "Bring to garage" szary przycisk "Out with a crew", Switch kind odmawia. Po powrocie załogi Bring działa. | Użytkownik |
| G50 | Raport = wiedza mechanika: auto zarejestrowane bez oglądania części ma "Report not checked", w oknie "not checked" przy mechanice (karoseria i wnętrze widoczne). Po obejrzeniu części w garażu (np. silnik) i Return to fleet raport pokazuje "about NN%" dla obejrzanych grup i "N of M parts checked". Po wynajmie i Bring to garage gra nie zna stanu części. OUA: `Scripts/probe_examined.cs` liczy obejrzane części aut w scenie (2026-11-30: 3 auta, 0 obejrzanych; flaga `PartState.Examined` jest w zapisie auta, nie sprawdzono jeszcze, że gra ją ustawia przy oglądaniu). | Użytkownik + agent (probe) |
| G41 | Zdarzenia (agent wymusza je skryptem albo długim przewijaniem): wypadek (auto rozbite, koszty bez Basic, Claim z Accident damage), kradzież (STOLEN, policja, Claim, Write off), utonięcie (SUNK), pożar (BURNED, wrak, Tow the wreck, w garażu wrak). | Agent + użytkownik (wrak w garażu) |
| G29 | Awaria: przy "Breakdowns: Frequent" po kilku wynajmach któreś auto wraca z napisem WONT START na karcie (błąd krytyczny), opinia 1 gwiazdka, przycisk "Tow to garage $300"; w garażu auto nie odpala, a zepsuta część (akumulator / rozrusznik / świece...) ma 0%. Return to fleet po naprawie zdejmuje błąd. | Użytkownik + agent |
| G30 | Obciążenie: przy wielu autach i 1 załodze średnie oczekiwanie rośnie, Staff pokazuje "Customers start to wait..."; opinie "The car came late." Po zatrudnieniu kolejnej załogi czekanie spada. | Agent |
| G31 | Trends: 5 zastosowań z mnożnikiem i paskiem, zmiana w poniedziałek (log `[CRC:SIM] week N trends`). Missed customers: na Flocie żółty pasek, gdy brak wolnego auta do danego zastosowania. | Agent + użytkownik |
| G24 | Company (Close / Open już sprawdzone 2026-11-30). Expand za $7,500: plac 10 miejsc, opłata z konta firmy (brak środków = komunikat). Liquidate dostępne dopiero bez aut i pracowników; po likwidacji saldo w banku, strona pokazuje zakładanie firmy. | Użytkownik |
| G14 | Zapis gry z autem w firmie, wyjście do menu, wczytanie: karta dalej jest, Bring to garage działa. Wyjście **bez** zapisu po rejestracji: auto z powrotem w garażu, firma go nie ma (stan zgodny). Unregister: karta znika, auto zostaje na parkingu, miejsce na placu wolne. | Użytkownik + agent |

## Pytania (odpowiadaj tutaj, po "Odp:")





