# Etap 4b: klienci, wynajem, dowozy i zużycie (projekt 2026-11-30)

> Propozycja agenta na podstawie `vision.md` i uwagi użytkownika z 2026-11-30: liczba kierowców ma wynikać z realnego obciążenia (czas dostarczenia auta klientowi), widocznego dla gracza; jedna załoga ma dawać radę do ok. 12 aut. Liczby do zmiany po testach (stałe w kodzie). Oznaczenia [P] = do potwierdzenia.

## 1. Zasada: obciążenie kierowców z symulacji dowozów, nie z tabeli

1. Każdy wynajem to dwa **zlecenia dla załogi**: **dowóz** auta do klienta (na start wynajmu) i **odbiór** od klienta (na koniec). Załoga = 2 kierowców + 1 sprawne auto robocze na placu. Liczba załóg = `min(kierowcy / 2, sprawne auta robocze)`.
2. Zlecenie trwa: dojazd do klienta (15–45 min gry, losowo: odległość) + powrót tym samym czasem. Średnio ok. 1 h na zlecenie.
3. Załogi pracują **07:00–22:00**. Zlecenia spoza tych godzin czekają do rana (klienci zamawiają w dzień, więc to rzadkie).
4. Wolna załoga bierze najstarsze zlecenie z kolejki. Za mało załóg = kolejka rośnie = klienci czekają dłużej. Nic nie jest blokowane sztywną liczbą.
5. **Czas oczekiwania klienta** = od zamówienia do przyjazdu auta (czas w kolejce + dojazd). To główna statystyka i powód opinii.
6. Spóźniony odbiór: auto dłużej stoi u klienta (bez dodatkowego zużycia), nie można go wynająć: tracony przychód.
7. Kalibracja: przy normalnym popycie 1 załoga obsługuje ok. 12 aut do wypożyczania ze średnim oczekiwaniem poniżej 45 min. Przy 16+ autach oczekiwanie wyraźnie rośnie.

**Minimum do działania zostaje:** 2 kierowców + 1 auto robocze (`economy.md` 3). Stała "4 auta na załogę" z etapu 4a znika (zostaje tylko jako informacja "zalecane").

### 1.1 Co widzi gracz (zakładka Staff)

| Kafel | Treść |
|---|---|
| Crews | Załogi dostępne teraz / zajęte teraz |
| Average wait | Średni czas oczekiwania klienta, ostatnie 7 dni gry |
| Longest wait | Najdłuższe oczekiwanie dzisiaj |
| Crew workload | Zajętość załóg w godzinach pracy, ostatnie 3 dni (%) |

Ocena słowami pod kafelkami: średnio < 45 min "Your drivers keep up.", 45–120 min "Customers start to wait. Consider another crew.", > 120 min "Customers wait too long. Hire more drivers and add a work car." Lista "Today's jobs": dowozy i odbiory w kolejce i w drodze (auto, klient, od kiedy czeka).

### 1.2 Opinie z czekania

- < 60 min: bez wpływu. 60–150 min: "The car came late." (ocena -1). > 150 min: "I waited for hours for my car." (ocena -2, mocniej obniża popyt).

## 2. Klienci i popyt

1. Zamówienia przychodzą **07:00–21:00**, co godzinę gry losowo. Każde zamówienie ma **zastosowanie** (Codzienne, Turystyka, Ładunek, Offroad, Uroczystość; `vision.md` 6) i długość wynajmu wg tabeli z `vision.md` 6 (1–5 dni).
2. Liczba zamówień na godzinę = baza x trend tygodnia dla zastosowania x reputacja (średnia ocen) x liczba aut, które pasują. Firma niedziałająca (Disabled / Closed) nie dostaje zamówień.
3. Klient bierze **wolne auto na placu** z tym zastosowaniem (tabela aut, `vision.md` 6). Gdy kilka pasuje: wybiera wg ceny (tańsze chętniej), stanu (etykiety odstraszają) i prestiżu (uroczystość: wygląd). Brak pasującego auta = **utracony klient** (statystyka "Missed customers" na Flocie: podpowiedź, jakich aut brakuje). Klient na uroczystość, któremu wolne auto nie wygląda dość dobrze (wygląd < 80%: karoseria 55%, wnętrze 45%), liczony osobno jako "turned your cars down" (decyzja 2026-12-03, wcześniej wpadał do "no free car", gdy auta stały wolne).
4. Uroczystość: wygląd < 80% (2026-12-03, dawniej 90%) = klient nie bierze, 80–90% = bierze i ocenia słabiej (opinia -1), od 90% zadowolony (2026-12-03, dawniej od 99%) (`vision.md` 5).
5. **Zapłata z góry** przy zamówieniu: cena za dobę x dni, na konto firmy (historia: "Rental: Mayen M5, 3 days, Jack Waters").
6. Cena bazowa za dobę = 1,92% wartości auta z gry (`carValue`), min 64 (decyzja użytkownika 2026-12-02: +60%, dawniej 1,2% i min 40), razy ustawienie "Rental rates" (Low x0,6, Medium x1, High x1,5; `rentals.md` 15.5). Gracz zmienia ją przyciskami -5% / +5% na karcie (`vision.md` 5). Wyższa cena = mniej zamówień na to auto.
7. Klient ma losowe imię i avatar (`Staff.RandomPerson`). Karta auta w czasie wynajmu: "Rented for 3 days by Jack Waters" + avatar + kiedy wraca.

## 3. Wynajem i zwrot

1. Stan auta: `Waiting delivery` (zamówione, czeka na załogę) -> `Rented` (u klienta) -> `Waiting pickup` (koniec wynajmu, czeka na załogę) -> `Available` (na placu) albo `Disabled` (Auto enable wyłączony, `vision.md` 5).
2. Przy zwrocie mod zmienia **dane auta w pliku** (`CarSaveData`, jak w testach wraku i crashu, `CarStorage.md` 4–5): zużycie wg zastosowania i dni, czasem awaria, wnętrze. Auto nie jest w scenie.
3. Paliwo [P]: koszt na dobę wynajmu (np. 25) księgowany przy zwrocie ("Fuel").

## 4. Zużycie i awarie (wg zastosowania)

1. Na każdą dobę wynajmu grupy części tracą stan wg tabeli zastosowania (`vision.md` 6: np. Offroad: zawieszenie, opony, podwozie, wydech; Ładunek: tył zawieszenia, hamulce, paka i wnętrze). Ustawienie moda "zużycie części" mnoży tempo: małe x0,5, średnie x1, duże x1,8.
2. Awaria (ustawienie "częstotliwość awarii": mała / średnia / częsta): przy zwrocie losowo jedna część krytyczna na 0% (`CarStorage.md` 7): akumulator / rozrusznik / ECU / bezpieczniki = "Won't start, nothing happens"; świece / cewka / pompa / filtr paliwa / wtryski = "Cranks but won't start". Częściej w autach z częściami już zużytymi. Awaria w trakcie wynajmu = koniec wynajmu, zła opinia, błąd krytyczny na karcie, tylko laweta (`vision.md` 8).
3. Auto robocze zużywa się dużo wolniej (x0,15) przy każdym zleceniu; liczy się do załóg tylko, gdy nie ma awarii krytycznej.

## 5. Etykiety na karcie

Po zwrocie mod porównuje stan grup części z progami i dokłada etykiety objawów (bez liczb): żółta (< 50%), czerwona (< 25% albo awaria). Przykłady: silnik "Low engine power", amortyzatory "Car bounces strangely", zbieżność / opony "Pulls to the left", hamulce "Brakes squeak", wydech "Loud exhaust", wnętrze "Dirty seats" / "Worn interior", szyba zdjęta "Broken rear window", awaria "Won't start". Etykiety obniżają chęć klientów i oceny.

## 6. Opinie (zakładka Reviews)

Po zwrocie klient wystawia ocenę 1–5 z krótkim tekstem: start 5, minus za czekanie (1.2), etykiety czerwone / żółte, awarię w trakcie (ocena 1), zły wygląd na uroczystości; plus za szybki dowóz i auto bez etykiet. Średnia z ostatnich 20 opinii = reputacja (mnożnik popytu 0,5–1,3). Lista z avatarami klientów.

## 7. Trendy (zakładka Trends)

Co tydzień gry (poniedziałek 00:00) każde zastosowanie dostaje mnożnik popytu 0,6–1,6 (losowo, z wygładzeniem). Zakładka pokazuje słupki i strzałkę względem poprzedniego tygodnia.

## 8. Poza 4b (etap 4c)

Ubezpieczenia (kradzież, rozbicie, pożar, utonięcie), zdarzenia krytyczne (skradzione, utonęło, spalone, policja), ustawienia moda w BlastCoreOS.

## 9. Zmiany po pierwszym teście 4b (decyzje użytkownika 2026-11-30)

1. Zastosowanie "Ceremony" na stronie nazywa się **"Events"** (śluby, pogrzeby, imprezy; liczy się wygląd). W kodzie dalej `Usage.Ceremony`.
2. **Cena zablokowana, gdy auto jest u klienta** (czeka na dowóz, wynajęte, czeka na odbiór): przyciski -5% / +5% tylko na placu i w garażu.
3. **Rozpoznawalność firmy (fame, 0–100, start 10)** obok reputacji: popyt x(0,4 + fame/100 x 1,2). Fame rośnie z kampanii reklamowych i z poczty pantoflowej (opinia 5: +1, 4: +0,5, 3: 0, 2: -1, 1: -2), co dzień zostaje 98,5% (zapominanie).
4. **Kampanie reklamowe** (zakładka Reviews, przełączniki, płatne od włączenia za pierwszy dzień i potem codziennie o 06:00 z konta firmy): gazeta 150/dzień (+0,3 fame/dzień), banery w internecie 250 (+0,5), billboardy w mieście 400 (+0,8), radio 700 (+1,2), telewizja 1500 (+2,0). Równowaga samej reklamy = przyrost / 0,015 (gazeta ok. 20, wszystko razem do 100).
5. Szansa wynajmu co godzinę 07–21 na każde wolne auto: 0,06 x trend x reputacja x fame x cena x etykiety (balans po testach, BACKLOG).
6. **Ustawienia moda w oknie modalnym** (przycisk na samym dole Company): zużycie części, awarie, **zwroty aut w kalendarzu BlastCoreOS** (domyślnie wyłączone; `BlastCoreCalendarAPI`, zwrot jako "przesyłka" z datą końca wynajmu, "arrived" = czeka na odbiór).
7. **Mail po założeniu firmy** (`BlastCoreMailAPI`, nadawca = nazwa firmy) z datą założenia i pierwszymi krokami. Na razie jedyny mail.
8. Karta auta: tło wg rodzaju (niebieskie = do wynajmu, żółta przerywana linia = robocze), przełącznik Auto enable zawsze widoczny pod zdjęciem, pasek stanu na dole karty (kolor + zdanie + avatar klienta + postęp wynajmu), etykiety w karcie.
9. Gwiazdki ocen rysowane w kodzie (wzór OXL `OXLUi.Stars`, bez emoji i bez pliku).

## 10. Etykiety, mycie, raport (decyzje użytkownika 2026-11-30, po teście 16 dni)

1. **Brud nie jest etykietą.** Kierowcy myją brudne auto (brud > 30%, 20–35 min). Od 2026-12-03 (decyzja użytkownika) po odbiorze od klienta, w drodze do bazy: dłużej zajęta jest załoga, następny klient nie czeka (szczegóły 13.3). Wygląd (Events) liczony bez brudu.
2. **Etykiety = objawy zgłaszane przez klientów i kierowców**, nie stan części. Drobne (żółte) poniżej 65% stanu grupy, poważne (czerwone) poniżej 35%: "Engine lacks power" / "Engine runs very badly", "Shock absorbers squeak" / "Suspension knocks loudly", "Car pulls to one side" / "Tires almost bald", "Brakes squeal" / "Brakes are weak", "Exhaust is loud" / "Exhaust is falling apart", "Worn seats" / "Torn seats", "Worn interior" / "Interior is ruined", "Scratched body" / "Damaged body panels", brakujące szyby, części, koła, awarie.
3. **Zużycie mechaniki x2,5** (test: po 16 dniach na High zero etykiet). Cel: nowe auto bez problemów, po ok. tygodniu intensywnych wynajmów pierwsze drobne objawy.
4. **Raport na karcie** (przycisk "Report NN%" pod Auto enable): okno z ostatnim znanym stanem z chwili wstawienia do floty (rejestracja albo powrót z garażu; procenty grup i ogólny), poniżej wszystkie zgłoszone etykiety z opisem. Gracz nie widzi aktualnego stanu części, tylko objawy.

## 11. Ubezpieczenia i zdarzenia (vision.md 8–9, decyzje użytkownika 2026-11-30)

1. Przycisk "Insurance" na karcie otwiera okno z przełącznikami polis, składki tygodniowe (włączenie płaci od razu za tydzień, potem w poniedziałek 06:00 z konta firmy):

| Polisa | Składka / tydzień | Co pokrywa |
|---|---|---|
| Basic liability | 50 (2026-12-03: dawniej 100) | zdrowie klienta i cudze auta przy wypadku; nie pokrywa naszego auta |
| Accident damage | 0,575% wartości auta (2026-12-03: 2,3%, potem 1,15%, potem połowa, bo wciąż za drogo; dawniej 0,6%) | 25% wartości auta przy wypadku (auto zostaje, rozbite) |
| Theft | 0,15% | 100% wartości przy kradzieży |
| Fire | 0,125% | 100% wartości przy pożarze |
| Water damage | 0,1375% | 100% wartości przy utonięciu |

2. **Zdarzenia** (rozstrzygane przy zwrocie, szanse ukryte przed graczem; decyzje użytkownika 2026-12-03): **cel Medium 1–4 zdarzenia na miesiąc gry** przy flocie ok. 7 aut (ok. 55 dób wynajmu / miesiąc; więcej aut = więcej zdarzeń). Głównie wypadki (auto wraca rozbite: praca w garażu), straty całego auta rzadkie. Wypadek 3%/dobę (x1,8 off-road, x1,3 ładunek, x1,2 turystyka), niezależny od stanu auta: ok. 2 / miesiąc; kradzież 0,15%/dobę x (wartość/60 000)^2 w granicach x0,25–x4: ok. 0,1 / miesiąc; utonięcie 1,2%/dobę tylko off-road: ok. 0,1; pożar: próg 0,2%/dobę (zamieszki, ulica) plus ryzyko od zaniedbanych części (`wear.md` 8): ok. 0,1 plus zaniedbane auta. Wypadek, kradzież, utonięcie i próg pożaru x ustawienie "Incidents" (Rare x0,5, Medium x1, Frequent x2); pożar od części x "Breakdowns". Składki (tabela wyżej): połowa wyliczenia 1,3 x spodziewana wypłata przy 2 dobach wynajmu na tydzień (decyzja użytkownika 2026-12-03, w teście pełny pakiet kosztował więcej, niż auto zarabiało). Basic liability zostaje 100 (obowiązkowa).
3. **Wypadek:** auto wraca rozbite (przód pognieciony, część zdjęta, przednie zawieszenie i chłodzenie uszkodzone, wzór `try_crash.cs`). Bez Basic: koszty 1 500–6 000 z konta firmy. Z Accident damage: 25% wartości wypłacone od razu (pkt 7). Zdjęte części karoserii, przednia szyba albo koło: karta MISSING PARTS, holowanie i naprawa (`vision.md` 3). Opinia 3.
4. **Kradzież:** auto znika (karta STOLEN). Z Theft: 100% wartości wypłacone od razu, auto przechodzi na ubezpieczyciela (pkt 7). Bez polisy: "Report to the police" raz (20% szans, auto wraca poobijane) albo "Write off". Opinia 3.
5. **Utonięcie:** karta SUNK. Z Water damage: wypłata od razu, auto przechodzi na ubezpieczyciela; bez polisy "Write off". Opinia 2.
6. **Pożar:** auto staje się wrakiem (wzór `try_wreck.cs`). Z Fire: wypłata od razu, auto przechodzi na ubezpieczyciela; bez polisy karta BURNED i "Tow the wreck $300". Opinia 2.
7. **Wypłata ubezpieczenia (decyzja użytkownika 2026-12-03):** bez przycisku "Claim". Kwota od razu na konto firmy (wpis w Finance "Insurance payout"), ubezpieczyciel "Bluebolt Mutual Insurance" (wymyślony) wysyła mail bez odpowiedzi: auto, co się stało, polisa, wartość auta, wypłacona kwota, czy auto zostaje we flocie. Zaległe wypłaty ze starych zapisów wypłacane tak samo po wczytaniu.

## 12. Samoregulacja (odpowiedź na pytanie użytkownika 2026-11-30)

Przy dużej flocie wąskim gardłem są: naprawy gracza (auta z etykietami tracą klientów i oceny), załogi (czas dowozu) i pieniądze (pensje, reklamy, ubezpieczenia). Gdy gracz nie nadąża z naprawami, spadają ocena i fame, klientów jest mniej, mniej aut się zużywa: firma sama dochodzi do poziomu, który gracz obsłuży. Wymaga testów balansu przed wydaniem (BACKLOG 9).

## 13. Poprawki po teście 0.5.0 (decyzje użytkownika 2026-11-30, `Docs/screens/wersja4.png`)

1. **Basic liability obowiązkowe** dla każdego auta (dodawane przy rejestracji i przy wczytaniu starych danych), bez przełącznika ("REQUIRED"), składka w poniedziałek. Przycisk na karcie: "Insurance: basic only" (pomarańczowy) albo "Insurance: N ($X/wk)".
2. **"Auto enable" zastąpione przez "Renting ON / OFF"**: OFF = auto nie jest oferowane klientom (na placu od razu ON HOLD, u klienta zostaje ON HOLD po zwrocie), ON = od razu wraca do wynajmu. Przycisk "Offer for rent" usunięty. Pasek ON HOLD pomarańczowy.
3. **Opieka nad autami** (Staff, przełączniki, domyślnie włączone): mycie (brud karoserii > 30%, +20–35 min), odkurzanie (brud wnętrza > 30%, +10–20 min; brud wnętrza to model moda: rośnie przy zwrocie wg zastosowania, gra go nie ma), tankowanie zawsze przed dowozem (+5–10 min). **Od 2026-12-03 (decyzja użytkownika) mycie i odkurzanie po odbiorze**: załoga ocenia brud zaraz po zwrocie i sprząta w drodze do bazy (wydłuża tylko powrót załogi, czyste auto na placu po jej powrocie). Przy dowozie myte jest tylko auto, które wciąż jest brudne (klient oddał je sam bez załóg, opcja była wyłączona, auto po garażu albo inna załoga zabrała je do klienta przed końcem sprzątania). **Bring to garage z włączonym myciem** (decyzja użytkownika 2026-12-03): kierowca przywozi auto umyte, nawet z kurzem poniżej progu 30%; laweta i "Drive it myself" bez mycia. Wyłączone mycie / odkurzanie = krótsza praca kierowców, ale klient dostaje brudne auto: opinia -1 ("The car was dirty." / "The inside was dirty."). Etykiety brudu nie istnieją.
4. **Dziennik pracy kierowców** (dół Staff, ostatnie 200): kto wyjechał jakim autem do kogo (z tankowaniem, myciem, odkurzaniem), przekazanie auta klientowi z czasem oczekiwania, powrót autem roboczym, odbiór i przywiezienie auta na plac, klient bez załogi odbiera / oddaje sam.
5. **Popyt w ustawieniach moda** ("Customer demand"): Low 0,2–0,6, **Medium 0,4–1,0 (domyślne, średnio ok. 0,7)**, High 0,6–1,6 (dawne zachowanie). Zmiana ustawienia losuje trendy od razu.
6. **Etykiety na karcie wyżej** i mniejsze (2 rzędy nad paskiem stanu).
7. **Opinie: tablica po lewej od zdjęcia auta** i przycisk "Show car": Flota z tym autem na górze (wyróżnione, "Show all cars"). Przeglądarka BlastCoreOS nie ma API przewijania do elementu.

## 14. Poprawki po teście 0.6.0 (decyzje użytkownika 2026-11-30, `Docs/sprawdzic.md`)

1. **Raport = wiedza mechanika.** Stan grup mechanicznych (silnik, zawieszenie, opony, hamulce, wydech) jest znany tylko z części obejrzanych w garażu (flaga gry `PartState.Examined` w danych auta), w przybliżeniu co 5% ("about 60%"). Nieobejrzana grupa = "not checked"; nic nie obejrzane = na karcie "Report not checked". Karoseria i wnętrze widać zawsze. Zdjęta część jest widoczna (liczy się jako znana). Auto, które nie odpala, mechanik zauważy zawsze (ogólny wynik najwyżej 20%). Po każdym wynajmie flagi obejrzenia są zerowane: po Bring to garage trzeba oglądać od nowa. Stare raporty (sprzed 0.6.1) zostają z pełną wiedzą.
2. **Auto robocze w drodze z załogą** nie może być wyciągnięte do garażu ani przeniesione do wynajmu ("Out with a crew"). Zlecenie pamięta parę kierowców i auto robocze; nowa załoga dostaje wolną parę i wolne auto.
3. **Dziennik Staff**: imiona i nazwiska kierowców (błąd: numer załogi liczony po starcie zlecenia dawał "Driver and Driver"), auta jako "Nazwa [TABLICA]".

## 15. Balans po wydaniu 1.0.0 (rozmowa z użytkownikiem 2026-12-02)

Pomiar w grze (WN82ML, 4 wynajmy, ok. 8–13 dni, zużycie "średnie"): silnik z raportu 95% -> 41% (równo 22–45% na wszystkich 74 częściach), zawieszenie ~80%, reszta układów 84–88%, wnętrze 100% -> 60%, karoseria 91%. Użytkownik: "jakby był na wojnie, przesadzone".

1. **[U] Pożar zależy od stanu auta.** Zaniedbany silnik, układ paliwowy (pompa, filtr, wtryski), elektryka, uszkodzone hamulce podnoszą szansę; zadbane auto prawie się nie pali. Szanse dalej ukryte (vision.md 9). Kradzież zostaje losowa.
2. **[U] Etykiety po garażu kasowane.** Bring to fleet z garażu czyści etykiety (zostaje tylko błąd krytyczny "won't start": kierowcy widzą od razu). Etykiety wracają przy zwrocie po pierwszym kliencie, z prawdziwego stanu części. Powód: nagłówek "Reported by customers and drivers" przed jakimkolwiek wynajmem mylił (ST4343SE: raport 87% z 26/185 obejrzanych części, a czerwone etykiety z nieobejrzanych).
3. **[U] Nowy model zużycia: `wear.md`** (wolna ręka 2026-12-02; użytkownik odrzucił okres ochronny: zamiast niego reakcja łańcuchowa od losowej części, odczuwalny stan 70 / 50–70 / poniżej 45%, nic nie jest niezniszczalne, Medium = środek ustawień; liczby sprawdzone symulacją `Scripts/wearsim`).
4. **Błąd do poprawy:** mnożnik mechaniki x2,5 (sekcja 10.3) działa też na karoserię i wnętrze (`CarWear.ApplyRental`), choć miał tylko na mechanikę. Stąd wnętrze -40% w kilka dni.
5. **[U] Balans po teście 2026-12-02 (zapis testowy, dzień 20 -> 55):** po ok. 34 dniach gry i 7–27 wynajmach auta miały średnio 92–96%, po 2–12 części poniżej 80% i najwyżej 3–4 wyraźnie złe (zgodne z modelem: usterki skupione, reszta lekko zużyta). Użytkownik: za mało pracy i za mało pieniędzy. Zużycie x1,6 we wszystkich ustawieniach (`wear.md` 10), stawki x1,6 (sekcja 2.6) i nowe ustawienie **"Rental rates"** Low / Medium / High (x0,6 / x1 / x1,5 ceny bazowej) w oknie ustawień moda.
