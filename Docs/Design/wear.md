# System zużycia aut we flocie (projekt 2026-12-02, wersja 2: reakcja łańcuchowa)

Decyzje użytkownika 2026-12-02: wolna ręka w szczegółach; **bez sztucznego okresu ochronnego, zamiast niego reakcja łańcuchowa**; nic nie jest niezniszczalne, tylko bardzo wolne; Medium = środek ustawień. Dokument ma opisywać działanie tak dokładnie, żeby po wyjściu pełnej gry dało się go sprawdzić i dostroić bez zgadywania. Zastępuje `rentals.md` 4.1, 5, 9 i 10.3 (mnożnik x2,5). Decyzje [U] z `rentals.md` 15.1–15.2 (pożar ze stanu auta, etykiety kasowane po garażu) są tu rozpisane.

Status: **etap 1 w kodzie (2026-12-02, `WearChain.cs`, goale G52–G55):** sekcje 3–7, 10 (zużycie), 11, 13. **Etap 2 w kodzie (2026-12-03, goale G58–G60):** pożar od części z progiem minimalnym (8), awarie z najgorszej części krytycznej (9), ustawienie "Incidents" (10). Liczby sprawdzone symulacją (sekcja 12), balans końcowy po teście w grze.

## 1. Cel (słowa użytkownika)

Gracz oddaje auto w 100%. Długo nic się nie dzieje, mała szansa, że coś "walnie". Jak walnie (np. 3. dnia amortyzator -7%), zaczyna się **reakcja łańcuchowa**: od tej części powoli psują się sąsiednie (tuleje -1%...), a w trakcie może paść też inna, przypadkowa część. Klienci długo nic nie czują: **70% i więcej to dobry stan, 50–70% drobne niedogodności, poniżej 40–45% uciążliwe** (stuka, mało mocy, ściąga w lewo, nadsterowność). W końcu ktoś zgłasza problem; gracz bierze auto do garażu i widzi: większość części ok. 60–80%, ale kilka złych (tuleja 30%, klocek 40%, jakaś pompa, może alternator). Naprawia 3–8 (czasem więcej) części, auto wraca, przez ok. 10 dni nikt się nie skarży, potem znowu. Z czasem całe auto schodzi tak, że trzeba wymienić dużo rzeczy naraz (opony na 50%). **Gracz naprawia całe auto raz, potem je utrzymuje.** Nic nie jest niezniszczalne: blok silnika też się zużywa, ale bardzo, bardzo wolno.

Ustawienia moda (zużycie Low / Medium / High, awarie Low / Medium / High) przesuwają zasady; projektujemy Medium, reszta to mnożniki (sekcja 10).

Skąd zmiana (`rentals.md` 15): WN82ML po 4 wynajmach (8–13 dób): cały silnik równo 22–45%, wnętrze 100% -> 60%. Przyczyny: każda część grupy traciła tyle samo (blok jak świeca), mnożnik x2,5 działał też na wnętrze i karoserię, brak losowości dzień po dniu.

## 2. Pojęcia

- **Część** = wpis `CarSaveData.Parts` (ścieżka `Path`, np. `FLSusp/klockiHamulcowe_1`, `engine25_i4/swieca_2(3)`). Karoseria i wnętrze to osobne listy (`BodyPartState`, `InteriorPartState`), mają własne zasady (sekcja 7).
- **Id części** = ostatni człon ścieżki bez `(n)`, np. `swieca_2`. Tym kluczem pytamy grę o dane sklepu (`BlastCoreGameDataAPI.TryGetPart`): `ShopGroup` (Engine, Gearbox, Suspension, Brakes, Exhaust, Rims, Noinshop) i `Price`.
- **Węzeł** = pierwszy człon ścieżki (`FLSusp`, `engine25_i4`, `#Cooling`, `#FuseBox1`): części zamontowane razem. Reakcja łańcuchowa idzie najpierw po węźle.
- **Układ**: Silnik, Skrzynia/sprzęgło, Zawieszenie przód, Zawieszenie tył, Opony, Felgi, Hamulce, Wydech, Elektryka, Paliwo, Chłodzenie, Inne. Służy do: obciążenia wg zastosowania, łańcucha między układami, etykiet, ryzyka pożaru.
- **Klasa** (jak szybko się zużywa): Eksploatacyjna, Zwykła, Trwała, Bardzo trwała. Nic nie jest wieczne.
- **Ognisko** = część, która "walnęła" i psuje się dalej sama, ciągnąc za sobą sąsiadów. Lista ognisk zapisana w karcie auta (`FleetCar.Faults`, ścieżki części).
- **Odczuwalny stan układu** = co czuje klient (sekcja 6).

## 3. Klasa i układ części: rozpoznanie odporne na nowe części

Nie trzymamy listy wszystkich części. Każdą część rozpoznajemy trzema sposobami po kolei; pierwszy, który da wynik, wygrywa. Wynik zapamiętujemy w słowniku na czas sesji (id -> klasa, układ).

### 3.1 Krok 1: fragment nazwy (nasza tabela)

Twórca gry nazywa części stałym schematem (polskie rdzenie, numer wariantu na końcu: `klockiHamulcowe_3`, `i4_pasek_1`, `r4_filtr_oleju`). Nowy silnik albo auto dostanie te same rdzenie, więc dopasowanie fragmentu (bez wielkości liter) działa dla części, których jeszcze nie ma. Kolejność ma znaczenie (pierwsze trafienie): `obudowa_filtra` trafia w Bardzo trwałą przed filtrem, `tarcza_sprzegla` w sprzęgło przed hamulcem, `tlok_2_pierscienie` w Zwykłą przed tłokiem, `rolka_walka_sohc` w Eksploatacyjną przed wałkiem.

| Fragment nazwy | Klasa | Układ | Uwagi |
|---|---|---|---|
| `korek`, `bagnet`, `_cap`, `klips`, `zaslepka`, `oslona`, `obudowa`, `raczka` | Bardzo trwała | z kroku układu | korki, bagnety, nakrętki, osłony, obudowy |
| `tire` (koniec ścieżki `/tire`) | Eksploatacyjna | Opony | |
| `rim_` | Trwała | Felgi | |
| `klocki`, `szczek` | Eksploatacyjna | Hamulce | |
| `sprzegl`, `docisk`, `lozyskoDociskowe` | Zwykła | Skrzynia/sprzęgło | przed `tarcza` i `lozysko` |
| `tarcza`, `beben`, `zacisk`, `jarzmo`, `serwo`, `abs` | Zwykła | Hamulce | |
| `swieca`, `filtr`, `pasek`, `rolka`, `napinacz`, `akumulator`, `amortyzator`, `tuleja`, `lacznik`, `koncowka`, `lozysko`, `czapka` | Eksploatacyjna | z kroku układu | |
| `sprezyn`, `drazek`, `stabilizator`, `drive_shaft`, `wahacz`, `pompa`, `wtrysk`, `cewka`, `alternator`, `rozrusznik`, `chlodnic`, `wentylator`, `termostat`, `przepustnica`, `turbo`, `lancuch`, `pierscien`, `fuse`, `relay` | Zwykła | z kroku układu | |
| `walek`, `kolektor`, `miska`, `pokrywa`, `gearbox`, `skrzyni`, `zwrotnica`, `piasta`, `sanki`, `przekladnia`, `ecu`, `reservoir`, `tlumik`, `katalizator`, `rura`, `intercooler`, `podstawka`, `kolo_pasowe`, `wkladka`, `belka`, `most`, `dyfer`, `dzwignia`, `popychacz`, `obejma` | Trwała | z kroku układu | |
| `blok`, `glowica`, `walKorbowy`, `tlok`, `korbowod`, `kolo_zamachowe`, `bak` | Bardzo trwała | z kroku układu | konstrukcja: lata, nie tygodnie |

Układ (kolumna "z kroku układu"), też bez listy części:
1. Nazwa: `klocki`, `tarcza` (poza sprzęgłem), `zacisk`, `jarzmo` -> Hamulce; `/tire` -> Opony; `rim_` -> Felgi; `sprzegl`, `docisk`, `gearbox`, `kolo_zamachowe` -> Skrzynia; `pompa_wody`, `chlodnic` -> Chłodzenie; `filtr_paliwa`, `wtrysk` -> Paliwo; `alternator`, `rozrusznik`, `cewka`, `swieca` -> Elektryka (zapłon liczymy do elektryki: pożar i "nie odpala").
2. `ShopGroup` z gry: Brakes -> Hamulce, Exhaust -> Wydech, Gearbox -> Skrzynia, Rims -> Felgi.
3. Węzeł: `FL/FR/FC Susp` -> Zawieszenie przód, `RL/RR/RC Susp` -> Zawieszenie tył, `engine*` -> Silnik, `#Cooling`, `#CoolantReservoir*` -> Chłodzenie, `#FuelTank*` -> Paliwo, `#Battery`, `#FuseBox*`, `#ECU*` -> Elektryka, `#Exhaust*`, `#Muffler*`, `#Downpipe*` -> Wydech, `#ABS`, `#BrakePump` -> Hamulce.
4. Nic z powyższych -> Inne.

### 3.2 Krok 2: dane gry (cena i dział sklepu)

Gdy nazwa nic nie mówi, pytamy `BlastCoreGameDataAPI.TryGetPart(id)`:
- `ShopGroup == "Noinshop"` albo `Price == 0` -> Bardzo trwała (nie da się kupić = nie jest częścią do wymiany).
- `Price >= 1000` -> Bardzo trwała, `>= 400` -> Trwała, `<= 30` -> Eksploatacyjna, pomiędzy -> Zwykła.

Sprawdzone na WN82ML (2026-12-02, `Scripts/probe_partclasses.cs`, 172 różne części, 4 bez danych sklepu): blok 1850, głowica 1400, wał 1150, skrzynia 650, turbo 575, ECU 550; świeca 7, tuleja 15, filtry 25–30. Cena **nie wystarcza sama** (bezpiecznik 10 i klips 9 tanie, a prawie się nie zużywają; pompa ABS 950 droga, a zwykła), dlatego jest krokiem 2, nie 1.

### 3.3 Krok 3: domyślnie

Brak danych gry -> Zwykła, układ z węzła albo Inne. **Jedno ostrzeżenie na sesję na id**: `[CRC:WEAR] unknown part 'xyz' (shop=?, price=?, path=...) -> Normal`. Część rozpoznana z danych gry (krok 2) daje raz na sesję `Msg`, żeby było widać, co dopasowała cena.

## 4. Doba wynajmu

Zużycie liczymy przy zwrocie (auto nie jest w scenie), ale **każda doba wynajmu osobno**, w kolejności: zużycie tła -> nowe ognisko? -> rozwój ognisk -> awaria -> zdarzenia (wypadek, pożar, kradzież, utonięcie: `rentals.md` 11, pożar wg sekcji 8). Po ostatniej dobie: zgłoszenia (sekcja 6), zapis.

Liczby w tej sekcji to Medium przy obciążeniu 1 (Daily). **Obciążenie** = mnożnik układu wg zastosowania (tabela 4.4); mnoży szanse (tła, ogniska, wybór układu ogniska), nie wielkość strat.

### 4.1 Zużycie tła (każda część, każda doba)

Każda część rzuca kością: czy w tej dobie się zużyje, a jeśli tak, o ile. Większość dni większość części stoi w miejscu.

| Klasa | Szansa na dobę | Strata | Średnio na dobę | Po 100 dobach Daily |
|---|---|---|---|---|
| Eksploatacyjna | 25% | 1–3% | 0,5% | ok. 50% |
| Zwykła | 30% | 0,5–2% | 0,37% | ok. 63% |
| Trwała | 12% | 0,3–1% | 0,08% | ok. 92% |
| Bardzo trwała | 6% | 0,3–1% | 0,04% | ok. 96% |

Szansa razy obciążenie układu, górna granica 90%. Najniżej 3% (część nie znika).

### 4.2 Nowe ognisko ("coś walnęło")

Szansa na dobę zależy od średniego stanu wszystkich części auta (zadbane auto rzadko, zaniedbane często):

`szansa = (10% + 10% x min(1, (1 - średnia) / 0,5)) x obciążenie zastosowania`

100% auta: 10% na dobę, 75%: 15%, 50% i mniej: 20%. Gdy wypadnie: losujemy część (waga układu wg zastosowania z tabeli 4.4 x waga klasy: Eksploatacyjna 3, Zwykła 2, Trwała 0,4, Bardzo trwała 0,1), traci **5–11%** i staje się ogniskiem (jeśli ognisk jest mniej niż limit: 4).

Większość ognisk na początku jest niewidoczna (część na 90%); widać je dopiero, gdy łańcuch się rozwinie.

### 4.3 Rozwój ogniska (reakcja łańcuchowa)

Każde ognisko na każdą dobę:
1. **Samo się psuje:** 90% szansy na -3..-6% x współczynnik klasy (Eksploatacyjna 1, Zwykła 0,6, Trwała 0,25, Bardzo trwała 0,1).
2. **Psuje sąsiadów:** 2 próby, każda 60% szansy. Sąsiad losowany: 65% z tego samego węzła (amortyzator -> tuleje, sprężyna, łącznik tej samej osi), 25% z układów powiązanych (tabela 4.5), 10% z dowolnego miejsca auta (to "przy okazji padło coś innego"). Sąsiad traci 1–3% x współczynnik klasy.
3. **Łańcuch się rozgałęzia:** sąsiad, który spadnie poniżej 60%, sam staje się ogniskiem (jeśli jest miejsce w limicie; Bardzo trwałe nie zostają ogniskami).
4. Ognisko na 3% (najniżej) dalej psuje sąsiadów.

Ognisko gaśnie tylko w garażu (sekcja 5).

### 4.4 Obciążenie układów wg zastosowania (Daily = 1)

Wyprowadzone z dawnych profili `Usages.Wear` (stosunek do Daily), **złagodzone po teście w grze 2026-12-02: wartości powyżej 1 dostają połowę nadwyżki** (przy x5 off-road zjeżdżał całe zawieszenie naraz: naprawa 15–48 części co 3–9 dób). Mnoży szansę zużycia tła części układu i wagę układu przy losowaniu ogniska; całkowita szansa ogniska x obciążenie zastosowania (ostatni wiersz).

| Układ | Daily | Tourism | Cargo | Offroad | Ceremony |
|---|---|---|---|---|---|
| Silnik, Elektryka, Paliwo, Chłodzenie | 1 | 1,6 | 1,25 | 1,5 | 0,5 |
| Skrzynia/sprzęgło | 1 | 1,25 | 1,5 | 1,5 | 0,5 |
| Zawieszenie przód | 1 | 1,25 | 1,1 | 3 | 0,5 |
| Zawieszenie tył | 1 | 1,25 | 2,5 | 3 | 0,5 |
| Opony | 1 | 1,5 | 1,3 | 2,7 | 0,4 |
| Hamulce | 1 | 1,1 | 1,7 | 1,3 | 0,4 |
| Wydech | 1 | 1,15 | 1,15 | 3 | 0,3 |
| Felgi, Inne | 1 | 1 | 1 | 1,5 | 0,5 |
| **Szansa ogniska (całe auto)** | 1 | 1,2 | 1,25 | 1,5 | 0,4 |

### 4.5 Układy powiązane (łańcuch między układami)

| Ognisko w | Psuje też |
|---|---|
| Zawieszenie przód / tył | Opony, Hamulce (ta sama oś, gdy da się ustalić z węzła) |
| Opony, Felgi | Zawieszenie, Hamulce |
| Hamulce | Hamulce (klocki -> tarcze -> zaciski), Opony |
| Silnik | Chłodzenie, Wydech, Skrzynia |
| Chłodzenie | Silnik (też Trwałe i Bardzo trwałe: przegrzanie niszczy głowicę) |
| Paliwo | Silnik, Wydech (wtryski -> katalizator) |
| Elektryka | Elektryka, Silnik, Paliwo |
| Wydech | Silnik |
| Skrzynia/sprzęgło | Silnik |
| Inne | Inne |

Tabela jest na poziomie układów, nie części: działa dla każdego auta.

## 5. Garaż: gaszenie ognisk i start od nowa

Przy wejściu do floty (rejestracja albo powrót z garażu):
1. Ognisko gaśnie, gdy jego część ma co najmniej 70% (naprawiona albo wymieniona).
2. Część poniżej 45%, której gracz nie naprawił, **staje się ogniskiem** (do limitu, najgorsze pierwsze): zaniedbana usterka dalej psuje sąsiadów.
3. Etykiety kasowane [U] (sekcja 6). Zostaje tylko "Won't start".
4. Rejestracja auta: ogniska z kroku 2 (złom wstawiony do floty od razu "żyje").

## 6. Co czuje klient: zgłoszenia i etykiety

1. Dla każdego układu **odczuwalny stan** = min(średnia układu, najgorsza część układu + 20). Bardzo trwałe części nie liczą się do "najgorszej" (korek na 40% nie stuka).
2. Przy zwrocie:
   - odczuwalny >= 70%: klient nic nie czuje,
   - 45–70%: klient zgłasza z szansą 60% x (70 - odczuwalny) / 25 -> **etykieta żółta** (drobne niedogodności),
   - < 45%: zgłasza zawsze -> **etykieta czerwona** (uciążliwe).
3. Zgłoszona etykieta zostaje do garażu (nie znika sama), może przejść z żółtej w czerwoną.
4. **Kasowane przy wejściu z garażu** [U], wracają po pierwszym kliencie. Raport na karcie (wiedza mechanika) bez zmian.
5. Teksty objawów wg układu (żółta / czerwona), np.: Silnik "Engine lacks power" / "Engine runs very badly"; Zawieszenie przód "Car pulls to one side" / "Front suspension knocks loudly"; Zawieszenie tył "Rear end squeaks" / "Rear suspension knocks, car is unstable"; Opony "Tires are worn" / "Tires almost bald"; Hamulce "Brakes squeal" / "Brakes are weak"; Skrzynia "Clutch slips a bit" / "Gears are hard to change"; Chłodzenie "Engine runs hot" / "Engine overheats"; Elektryka "Hard to start in the morning" / "Electrical problems"; Paliwo "Engine hesitates" / "Engine stalls"; Wydech "Exhaust is loud" / "Exhaust is falling apart". Ostateczne teksty przy implementacji (po angielsku, bez myślników).
6. Karoseria i wnętrze: jak dziś (średnie, progi 65% / 35%).

## 7. Karoseria, wnętrze, brud, przebieg

1. **Bez mnożnika mechaniki** (błąd `rentals.md` 15.4).
2. Wnętrze: rzut na dobę, siedzenia 10% szansy, strata 1–3% (Cargo x2, Offroad x1,5, Ceremony x0,5); reszta wnętrza 5%, strata 1–2%. Średnio ok. 0,2% / dobę.
3. Karoseria: osobny rzut, Offroad 6% / dobę, Cargo 3%, reszta 1%: jeden losowy panel -3..-10% (rysa). Wypadek jak dziś (`ApplyCrash`).
4. Brud, przebieg, mycie i odkurzanie przez kierowców: bez zmian (`rentals.md` 10).

## 8. Pożar ze stanu auta [U]

Szansa na dobę = **0,2% x Incidents + 0,03% x ryzyko x Breakdowns** (Medium; dawniej stałe 0,03%; podniesione 2026-12-03 do celu 1–4 zdarzeń / miesiąc, `rentals.md` 11.2). Pierwszy składnik to próg minimalny niezależny od auta: zamieszki, podpalenie na ulicy (decyzja użytkownika 2026-12-03). Ryzyko = suma składników (0 dla zadbanego auta, do 18; każdy liniowo od progu do zera; `WearChain.FireRisk`):

| Składnik | Od progu | Maks. dodaje |
|---|---|---|
| Paliwo (najgorsza: pompa, filtr, wtryski) | < 50% | +6 |
| Elektryka (najgorsza: akumulator, alternator, bezpieczniki, przekaźniki, ECU, rozrusznik) | < 50% | +4 |
| Silnik (średnia) | < 50% | +3 |
| Chłodzenie (średnia) | < 50% | +3 |
| Hamulce (najgorsza: klocki, tarcze, zaciski) | < 25% | +2 |

Zadbane auto: 0,2% / dobę (pożar na ulicy, ok. 0,1 na miesiąc dla floty 7 aut). Całkowicie zaniedbane: ok. 0,74% / dobę. Szanse ukryte (vision.md 9); w logu przy zwrocie `[CRC:WEAR] ... | fire risk x3.2` (1 + ryzyko).
Test w grze (2026-12-03, ok. 95 dni gry, 96 zwrotów, wszystko Medium): `fire risk` x1.0 przy 74 zwrotach, reszta x1.6–x5.4 (auta z zaniedbanymi świecami, akumulatorem, chłodzeniem). 1 awaria: OXL 7777, cewka na 3% (szansa 17,5% na wynajem), auto wróciło z "Cranks but won't start" i "Electrical problems". Zero wypadków, kradzieży i pożarów (oczekiwane ok. 1 wypadek przy ok. 250 dobach wynajmu). Auta nienaprawiane od dawna: UBYMCLV6 79%, 107 części poniżej 80%, 4 czerwone i żółte zgłoszenia; ocena firmy 3,45 (opinie: spóźnienia i objawy).

## 9. Awarie (nie odpala)

Części krytyczne jak dziś (`CarStorage.md` 7, `CarWear.IsNoCrankPart` / `IsNoStartPart`). Szansa na dobę z **najgorszej części krytycznej**:
- część >= 50%: 0,1% / dobę (czysty pech: przepalony bezpiecznik),
- poniżej 50%: liniowo do 4% / dobę przy 0%.

Awaria zeruje najgorszą część krytyczną (70%) albo losową krytyczną (30%). Reszta bez zmian (`rentals.md` 4.2: koniec wynajmu, laweta, opinia). Szansa x ustawienie "Breakdowns". Auto odzyskane przez policję: bez awarii.

## 10. Ustawienia gracza (Medium = wszystko wyżej)

| Parametr | Low | Medium | High |
|---|---|---|---|
| Zużycie: szansa tła (4.1) i wnętrza (7) | x0,8 | x1,6 | x2,88 |
| Zużycie: szansa nowego ogniska (4.2) i karoserii (7.3) | x0,8 | x1,6 | x2,88 |
| Zużycie: limit ognisk naraz | 3 | 4 | 5 |
| Awarie: szansa awarii (9) | x0,4 | x1 | x2 |
| Awarie: pożar od części (8) | x0,4 | x1 | x2 |
| Zdarzenia ("Incidents", 2026-12-03): wypadek, kradzież, utonięcie, pożar na ulicy (`rentals.md` 11.2) | x0,5 | x1 | x2 |
**Mnożnik x1,6 na Medium** (decyzja użytkownika 2026-12-02, `rentals.md` 15.5): po teście z tabelą x1 auta po ok. 34 dniach gry miały 92–96%. Liczby w sekcjach 4.1, 4.2, 6, 7 to wartości przed mnożnikiem; sekcja 12 (symulacja) liczona przed nim (x1,6 odpowiada `load=1.6`: pierwsze zgłoszenie po ok. 20 dobach, potem co ok. 9).
Test x1,6 w grze (2026-12-03, zapis testowy, dni 55 -> 69, 2 x addtime 168): auta naprawione do 100% (UBYMCLV6, MVQ6L2W) po 2 tygodniach gry i ok. 10 dobach wynajmu mają 98%, 1–2 ukryte ogniska, zero zgłoszeń. Auta z nienaprawionymi ogniskami (XSUM4C, EW6207DW, WB7XM75) zjeżdżają do 86–90%, XSUM4C ma 59 części poniżej 80% i świecę na 2% (czerwone "Electrical problems" od tygodnia, auto dalej wynajmowane). Saldo 74 085 -> 99 965 w 14 dni (ok. +1 850 / dzień netto, 7 aut, 4 kierowców). Wynajmy w większości 1–3 doby.

Ustawienia zostają te same (`WearLevel`, `BreakdownLevel` w `company.json`), zmienia się tylko, co mnożą.

## 11. Auto robocze

Jedno zlecenie = 1/8 doby Daily x0,15: tylko zużycie tła, bez ognisk, awarii i zgłoszeń (`rentals.md` 4.3).

## 12. Symulacja (sprawdzenie liczb bez gry)

`Scripts/wearsim/` (konsola .NET, nie wchodzi do DLL): 1000 aut na liście części WN82ML, 200 dób wynajmu bez przerw, zwrot co 3 doby. Gracz w symulacji: po pierwszym zgłoszeniu naprawia wszystkie części poniżej 55% do 100%. Uproszczenie: jedno obciążenie na całe auto (`load=`), bez tabeli 4.4. Uruchomienie: `dotnet run -c Release --project Scripts/wearsim [klucz=wartość ...]` (klucze w kodzie, np. `load=2`, `trig=0.1`, `cap=4`).

Wyniki z liczbami z tego dokumentu (2026-12-02; doby = doby u klienta):

| | Daily (1) | Ceremony (0,4) | Offroad/Cargo (2) |
|---|---|---|---|
| Pierwsze zgłoszenie (nowe auto) | ok. 25 dób (15–36) | ok. 42 (18–72) | ok. 18 (12–24) |
| Spokój po naprawie | ok. 11 dób (6–18) | ok. 22 (6–45) | ok. 8 (3–12) |
| Części do naprawy na wizytę (< 55%) | ok. 10 (2–21) | ok. 3 (1–7) | ok. 16 (4–28) |
| Najgorsza część przy zgłoszeniu | ok. 32% | ok. 32% | ok. 32% |
| Średnia auta przy zgłoszeniu | ok. 80% | ok. 84% | ok. 77% |
| Blok silnika po 200 dobach | ok. 92% | ok. 97% | ok. 84% |

Zakresy to 10. i 90. percentyl. Liczba części na wizytę zależy od gracza (naprawa tylko złych vs wszystkiego poniżej 55%); duże liczby (20+) to moment "trzeba zrobić całe auto".
**Test w grze 2026-12-02** (`Scripts/try_wearsim.cs`: kod moda na kopii danych 2 aut floty naprawionych w pamięci do 100%, 60 dób po 3, naprawa części poniżej 55% przy zgłoszeniu; nic nie zapisuje). Pierwsza wersja tabeli 4.4: Daily pierwsze zgłoszenie po 21–30 dobach, potem 12–21 dób spokoju, 1–5 części na wizytę, blok 99% (zgodnie z celem); Offroad naprawa 15–48 części co 3–9 dób (za ostro, tabela złagodzona). Po złagodzeniu (drugi test tego dnia): Daily pierwsze zgłoszenie po 15–24 dobach, potem co 12–18 dób, 1–4 części na wizytę, blok 98–99%; Offroad pierwsze zgłoszenie po 18–27 dobach, potem co 3–12 dób, 6–33 części (po ok. 30 dobach dużo części zjeżdża do 50–55%: moment "trzeba zrobić całe auto"), blok 93–94%. Prawdziwe wynajmy na wyremontowanej flocie (6 dni gry, 9 zwrotów): auta 100% wracają z 96–100%, bez etykiet, pierwsze ogniska po 2–3 dobach (świeca, opona, pierścienie). Kasowanie etykiet i gaszenie ognisk po garażu działa (log `entry (garage) ... faults healed 4`). Części dema: brak `unknown part`.

## 13. Log i diagnostyka (do balansu)

1. Przy rejestracji i każdym wejściu z garażu: `[CRC:WEAR] #4 entry: engine 95 susp 100/100 tires 100 brakes 100 ... worst swieca_2 88, faults [FLSusp/tuleja_1 41]`. Prawdziwy stan, nie raport: pozwala odtworzyć sytuację jak z WN82ML.
2. Przy zwrocie: stan układów przed i po, nowe ogniska (`new fault FLSusp/amortyzatorPrzod_1 -7%`), rozgałęzienia, zgłoszenia z odczuwalnym stanem, ryzyko pożaru.
3. Skrypty: `Scripts/probe_wear.cs` (stan auta w scenie po węzłach, rozkład, najgorsze części), `Scripts/probe_partclasses.cs` (id, dział sklepu, cena).

## 14. Po wyjściu pełnej gry (checklista)

1. Zarejestrować po jednym aucie z każdego nowego silnika / nadwozia, uruchomić `Scripts/probe_partclasses.cs` i zebrać ostrzeżenia `unknown part` z `Latest.log`.
2. Nowe rdzenie nazw dopisać do tabeli 3.1. Nowe wartości `ShopGroup` i nowe węzły (`#Cos`) dopisać do mapy układów 3.1.
3. Sprawdzić progi ceny 30 / 400 / 1000 na kilku autach (inna waluta lub ceny = przesunąć progi).
4. Puścić `Scripts/wearsim` na liście części nowego auta (podmienić listę w kodzie) i porównać z tabelą 12.

Bez żadnej zmiany kodu nowa część dostaje sensowną klasę (krok 2 albo 3) i układ z węzła, więc mod się nie wywraca, a auta nie gniją szybciej; dopisywanie poprawia tylko realizm.
