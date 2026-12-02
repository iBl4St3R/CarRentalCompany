# Goale do sprawdzenia w grze

## Zasady

- Goal = co zrobić w grze i co ma się stać. Numeracja ciągła od G1, numerów nie używamy ponownie.
- Agent sam sprawdza przez Agent Bridge i logi wszystko, czego nie trzeba widzieć. Na resztę są **pytania na dole pliku**: użytkownik odpowiada tylko tam (po `Odp:`).
- Goal działa: agent go usuwa, wniosek idzie do `Docs/Design/` albo `Docs/Research/`, notatka do `Docs/History/log.md`. Nie działa: poprawka z nowym goalem albo `Docs/BACKLOG.md`.
- Nowy skrypt badawczy = goal z dopiskiem `OUA:` (co agent odczytał z wyniku).
- Przed testem po zmianie kodu: zamknij grę, zbuduj w VS, uruchom grę przez Steam, włącz Agent Bridge.

Następny numer: **G52**

## Otwarte goale

| Goal | Co ma działać | Kto sprawdza |
|---|---|---|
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





