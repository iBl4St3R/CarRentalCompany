# Wizja moda: wypożyczalnia aut (CarRentalCompany)

> Źródło: opis użytkownika z pierwszego `CLAUDE.md` (2026-11-30) i odpowiedzi na pytania (runda 1, 2026-11-30, `Docs/History/pytania-runda1.md`). Oznaczenia: **[U]** decyzja użytkownika, **[P]** propozycja agenta do potwierdzenia, **[?]** do zbadania w grze (`Docs/Research/OpenQuestions.md`). Oryginalny tekst bez zmian: sekcja 16. Otwarte pytania: `Docs/pytania.md`. Nowe decyzje wpisujemy w sekcje 1–13 z datą.

## 1. Czym jest mod

- **[U]** Strona internetowa w przeglądarce BlastCoreOS, na której gracz prowadzi wypożyczalnię aut: drugi biznes obok warsztatu.
- **[U]** Start: gracz wybiera nazwę wypożyczalni i płaci licencję **5 000** na start. **Licencja jednorazowa** (2026-11-30).
- **[U] 2026-11-30** Tylko gra solo. Multiplayer (Fusion) nie jest obsługiwany.
- **[U] 2026-11-30** Stan moda zapisuje się razem z zapisem gry: gracz zapisuje grę = zapisuje stan firmy; wyjście bez zapisu = powrót do ostatniego zapisu. Realizacja: `BlastCoreProfileStorage` (kopia robocza `Session/` zatwierdzana przy zapisie gry, kontrakt w `BlastCoreOS/Docs/Design/modules.md`), folder `DataRoot/CarRental/`.
- **[P]** Płatności przez bank Redline (`BlastCoreBankAPI`), powiadomienia przez pocztę (`BlastCoreMailAPI`).
- **[P]** Furtka na przyszłość: podatek dochodowy (użytkownik rozważa, na razie nie wprowadzamy). Finanse projektujemy tak, żeby dało się go dodać jako kolejny rachunek.

## 2. Zakładki strony

| Zakładka | Zawartość |
|---|---|
| **Flota** (główna) **[U]** | Karta każdego auta: zdjęcie, etykiety żółte i czerwone, status (wolne / wypożyczone na N dni przez klienta z avatarem / wyłączone), cena za dobę z przyciskami +5% / -5%, przełącznik **Auto enable** (sekcja 5), przeniesienie do aut roboczych, krytyczny błąd na całej karcie. |
| **Obsługa** (wymagania) **[U]** | Kierowcy i auta robocze: ile jest, ile potrzeba przy obecnej liczbie aut. Zatrudnianie i zwalnianie. Karty aut roboczych (sprawne / nie odpala). |
| **Trendy** **[U]** | Aktualny popyt na zastosowania aut, zmienia się co tydzień. |
| **Opinie** **[U]** | Oceny klientów z avatarami. |
| **Finanse** **[U]** | Konto firmy, przelewy, przychody, pensje, paliwo, ubezpieczenia, rozbudowa, godzina rozliczenia. |
| **Ubezpieczenia** **[P]** | Część karty auta albo osobna zakładka. |
| **Firma / ustawienia** **[U]** | Status firmy (czynna / zamknięta / likwidacja, sekcja 11). Ustawienia moda: zużycie części małe / średnie (domyślne) / duże; częstotliwość awarii mała / średnia (domyślna) / częsta. |

## 3. Auta w systemie: rejestracja, przechowywanie, wyciąganie

- **[U]** Nie używamy parkingu gry jako magazynu floty (nie mamy dostępu do danych auta stojącego na parkingu). Auto zarejestrowane w firmie znika ze sceny garażu, jego dane zapisujemy w pliku moda.
- **[U]** Auto przed rejestracją: należy do gracza (nie do klienta), stoi na parkingu.
- **[U] 2026-11-30** Do floty można wstawić auto z wadą (nie odpala, wybita szyba, zużyte). Auto, które nie odpala, od razu ma status czerwony; widoczne wady (np. wybita szyba) od razu dają negatywne opinie klientów.
- **[U] 2026-12-03** Wyjątek: auto bez części karoserii, przedniej szyby albo koła nie wejdzie do floty (rejestracja i powrót z garażu), bo nie da się nim jeździć. Wybite boczne i tylna szyba nie blokują. Auto, któremu wypadek zdjął takie części, dostaje błąd krytyczny "MISSING PARTS": nie da się go wynająć, trzeba je odholować i złożyć.
- **[U]** Dwa rodzaje rejestracji: **do wypożyczania** albo **robocze** (dla kierowców).
- **[U] 2026-11-30** Auto można **przesunąć między flotą do wypożyczania a autami roboczymi** (np. auto z wybitą szybą czy brudnym wnętrzem tymczasowo służy pracownikom, gracz naprawi je później).
- **[U]** Gracz może wyciągnąć auto, gdy nie jest w użyciu (sprawdzić, naprawić). Auta robocze: można wyciągnąć tyle, ile jest ponad minimum potrzebne do działania firmy.
- **[U]** Identyfikacja auta przy ponownym wstawieniu: **tablica rejestracyjna**. Auto nie może trafić do systemu, gdy:
  - nie ma tablicy albo tablica jest pusta,
  - tablica przednia różni się od tylnej,
  - tablica jest już w systemie (duplikat). **Wyjątek:** to samo auto wraca po edycji (wyciągnięte z systemu, tablica się zgadza).
- **[U]** Gdy gracz podmieni auto i przełoży tablicę, system ma to wykryć i pokazać błąd (tablica się zgadza, ale to nie to auto).
- **[P]** Wykrycie podmiany: przy wyciągnięciu zapisujemy "odcisk" auta (model, wersja, numer VIN jeśli gra go ma **[?]**, kolor, przebieg), przy powrocie porównujemy. Inny model = twardy błąd. Wymiana części to normalna naprawa, nie podmiana.
- **[P]** Kontrakt: auto nigdy nie znika (zapis danych przed usunięciem ze sceny, spawn przed usunięciem wpisu). Zasady w `CLAUDE.md`.
- **[U] 2026-11-30** Dwie drogi do systemu: **rejestracja od zera** (nowe auto) i **powrót auta wyciągniętego** (np. po naprawie). Auto wyciągnięte dalej zajmuje miejsce na placu (sekcja 12). Gdy auto jest w garażu, gracz może je **wyrejestrować**: znika z listy firmy, miejsce się zwalnia; później można je zarejestrować od nowa. Szczegóły przepływu zostawione agentowi.

### 3.1 Cykl życia auta w firmie (projekt agenta, 2026-11-30, na bazie decyzji użytkownika)

| Stan karty | Gdzie jest auto | Akcje na karcie |
|---|---|---|
| **Available** | Plik moda (na placu) | Wypożyczanie, cena ±5%, Auto enable, przenieś do roboczych / do floty, ubezpieczenia, **Bring to garage**. |
| **Rented** | Plik moda (u klienta) | Auto enable, ubezpieczenia. Wyciągnąć się nie da. |
| **Disabled** | Plik moda (na placu) | Jak Available, ale nie jest wypożyczane (Auto enable wyłączony albo zwrócone z wyłączonym). |
| **Critical** (nie odpala / spalone / skradzione / utonęło) | Plik moda albo nigdzie | Akcja z tabeli w sekcji 8. |
| **In garage** | Parking gry (scena) | **Return to fleet**, **Unregister**. Miejsce na placu dalej zajęte. |

1. **Rejestracja od zera** (przycisk "Register car" na stronie): lista aut gracza stojących w scenie, których tablic nie ma w systemie. Walidacja tablicy (sekcja 3), wybór: flota albo robocze, wymagane wolne miejsce na placu. Zapis pełnego stanu do pliku, dopiero potem usunięcie ze sceny.
2. **Bring to garage:** auto z pliku pojawia się na parkingu gry. Dowiezienie jak w sekcji 8 (za darmo pracownik albo laweta 300). Zapamiętujemy tablicę i odcisk auta. **[U] 2026-11-30 Transakcja jak kupno w OXL:** brak wolnego miejsca albo nieudane wczytanie = wyciągnięcie się nie udaje, stan karty się cofa, laweta nie jest pobierana, gracz dostaje komunikat (np. "Garage parking is full"). Opłata dopiero po udanym pojawieniu się auta. Wzór: `CMS2026_OXL/GameBridge.cs` `DoSpawn` (czekanie na `CarID`, kolejne puste miejsca, na końcu "parking full").
3. **Return to fleet:** mod szuka w scenie auta z tablicą z karty; sprawdza tablice (przód = tył) i odcisk (to samo auto). Zgadza się: zapisuje **nowy** stan (po naprawie) i usuwa auto ze sceny. Nie zgadza się albo brak auta: komunikat z powodem, nic się nie zmienia.
- **[U] 2026-11-30** **Do systemu (rejestracja od zera i Return to fleet) wchodzi tylko auto stojące na parkingu garażu.** Jedyny test: `CarLoaderPlaces.Get().CarIsOnGarageParkingPlace(cl, false)` = fizyczne położenie (nie `placeNo`, które nie zmienia się, gdy gracz sam wjedzie na parking, `CarStorage.md` 6). Krzywe parkowanie nas nie obchodzi: gra widzi auto na parkingu = wystarczy. Tym samym odpadają auta na podnośniku, w lakierni, na hamowni, w myjni i rzucone luzem na ulicy. Gracz widzi powód ("Park the car on the garage parking first").

4. **Unregister:** tylko w stanie In garage. Wpis znika, miejsce się zwalnia, auto zostaje na parkingu jako zwykłe auto gracza. Gdy gracz sprzedał albo rozebrał auto w garażu, karta In garage pokazuje "Car not found" i zostaje tylko Unregister.

## 4. Kierowcy i auta robocze

- **[U]** Zasada działania: kierowcy zawożą auto klientowi i wracają razem autem roboczym (oraz odbierają je po wynajmie).
- **[U]** Minimum do działania: **2 kierowców i 1 auto robocze**. Im więcej aut do wypożyczenia, tym więcej kierowców i aut roboczych (skala do zaprojektowania przez agenta).
- **[U]** Pracownicy są jednakowi (różnią się tylko avatarem). Zatrudnienie jednym kliknięciem, pensja płacona codziennie, zwolnienie bez kosztów.
- **[U] 2026-11-30** Auta robocze zużywają się, ale dużo wolniej niż auta klientów (pracownicy o nie dbają). Liczy się tylko to, czy **odpalają**: model, wygląd, szyby, brud nie mają znaczenia (można dać najgorsze auta). Auto robocze, które nie odpala, nie liczy się do minimum.
- **[P]** Skala: 1 załoga (2 kierowców + 1 auto robocze) obsługuje do N wydań/zwrotów dziennie (np. 4).

## 5. Wynajem i klienci

- **[U]** Minimum 24 h. Część klientów bierze na 3 albo 5 dni, zależnie od zastosowania.
- **[U]** Zapłata z góry.
- **[U]** Klient ma losowy avatar (paczka w `Mods/CarRentalCompany/Resources/avatars/{male,female}`, 70 + 45 PNG) i imię; widać go w karcie auta ("wypożyczone na 2 dni przez Jack Waters") i w opiniach.
- **[U]** Cena bazowa za dobę liczona z wartości auta; gracz zmienia ją o ±5% przyciskami przy karcie.
- **[U] 2026-11-30** Auto po powrocie jest **od razu dostępne**, o ile odpala. Etykiety się aktualizują, gracz sam decyduje, czy auto zbadać.
- **[U] 2026-11-30** Przełącznik **Auto enable** na karcie auta: włączony = auto po powrocie samo wraca do wypożyczania; wyłączony = po powrocie czeka wyłączone (np. gracz widzi złe etykiety auta, które jest u klienta, i chce je obejrzeć po powrocie). Status ma być wyraźnie widoczny.
- **[P]** Cena wpływa na popyt (drożej = rzadziej wynajmowane), stan auta też.
- **[U] 2026-11-30** Uroczystość a wygląd (propozycja agenta zaakceptowana): wygląd poniżej ok. 80% (2026-12-03, dawniej 90%) = klient nie weźmie auta (zlecenie przepada), 80–90% = weźmie i oceni słabiej, od 90% zadowolony (2026-12-03, dawniej od 99%), 100% = bez uwag.

## 6. Zastosowania aut i trendy

- **[U]** Auto ma jedno lub więcej zastosowań (np. pickup: ładunek, offroad). Zastosowanie decyduje, jak auto się zużywa w czasie wynajmu.
- **[U] 2026-11-30** Uroczystości bez rozróżnienia (ślub, pogrzeb itd. to jedno zastosowanie **"Uroczystość"**). Liczy się wygląd: auto musi być w bardzo dobrym stanie wizualnym (100% = idealne na uroczystość). Odróżnia się to od użytku własnego (dojazd do pracy, auto zastępcze, turysta), gdzie wygląd ma mniejsze znaczenie.
- **[U] 2026-11-30** **Czarna lista uroczystości**: auta, których klienci nie wezmą na uroczystość, bo to wstyd. W demie tylko **Lacroix Modique R**; reszta aut demo jest OK.
- **[U] 2026-11-30** Zastosowania aut to **ręczna tabela per model** (decyzja użytkownika, którą trzeba będzie uzupełnić przy wyjściu pełnej gry). **[P]** Auto spoza tabeli (np. nowe w pełnej grze) dostaje zastosowania domyślne wyliczone z danych gry, żeby mod się nie wywracał; log ostrzeżenia.
- **[U]** Trendy (popyt na zastosowania) zmieniają się co tydzień, widoczne w osobnym panelu.
- **[U]** Demo ma 7 aut (`Docs/screens/AUTA.png`): Bolt Nevada (pickup), DNB Censor (pickup), Katagiri Tamago BP (hatchback), Lacroix Modique R (mały hatchback), Luxor Streamliner Mk3 (duży sedan), Mayen M5 (sedan premium), Salem Aries MK3 (sedan). Pełna gra: ponad 100 aut.
- **[U] 2026-11-30** Zastosowania (propozycja agenta zaakceptowana):

| Zastosowanie | Wynajem | Co się zużywa najbardziej |
|---|---|---|
| Codzienne (dojazd do pracy, auto zastępcze) | 1–3 dni | Wszystko po trochu, wnętrze |
| Turystyka (wyjazd, długie trasy) | 3–5 dni | Silnik, opony, zawieszenie, wnętrze (brud) |
| Ładunek (przeprowadzka, transport) | 1 dzień | Zawieszenie tylne, hamulce, paka i wnętrze |
| Offroad | 1–3 dni | Zawieszenie, opony, podwozie, wydech; ryzyko utonięcia |
| Uroczystość | 1 dzień | Mało mechaniki; liczy się wygląd przed wynajmem |

- **[U] 2026-11-30** Tabela aut demo (Lacroix Modique R tylko Codzienne: bardzo ekonomiczne, poprawka użytkownika):

| Auto | Codzienne | Turystyka | Ładunek | Offroad | Uroczystość |
|---|---|---|---|---|---|
| Bolt Nevada | tak | nie | tak | tak | tak |
| DNB Censor | tak | nie | tak | tak | tak |
| Katagiri Tamago BP | tak | tak | nie | nie | tak |
| Lacroix Modique R | tak | nie | nie | nie | nie (czarna lista) |
| Luxor Streamliner Mk3 | tak | tak | nie | nie | tak |
| Mayen M5 | tak | tak | nie | nie | tak |
| Salem Aries MK3 | tak | tak | nie | nie | tak |

## 7. Zużycie i awarie

- **[U]** Każde auto zużywa się w czasie wynajmu, zależnie od zastosowania. Klienci nie dbają o auta. Części zużywają się logicznie, auta czasem się psują, wnętrze się wyciera.
- **[U]** Ustawienia: tempo zużycia części i częstotliwość awarii (sekcja 2).
- **[U][?]** Unieruchomienie auta na podstawie tego, kiedy gra nie pozwala go uruchomić.
- **[?]** Wnętrze: sprawdzić, czy pole w grze to zniszczenie, czy zabrudzenie.
- **[U] 2026-11-30** Symulacja biegnie dalej, gdy gracz śpi albo przewija czas (wynajmy, zużycie, zwroty).

## 8. Etykiety i błędy krytyczne na karcie auta

- **[U]** Etykiety żółte (ostrzeżenie) i czerwone (poważne): gracz decyduje, czy wyciągnąć auto do przeglądu. Gracz nie dostaje dokładnych liczb.
- **[U] 2026-11-30** Etykieta to **ogólny objaw** opisany słowami klienta, nie nazwa części: np. "Low engine power", "Dirty seats", "Car bounces strangely", "Pulls to the left", "Broken rear window", "Won't start". Gracz sam szuka przyczyny w garażu.
- **[P]** Objaw wynika z prawdziwego stanu części (np. zużyte amortyzatory = "bounces", zbieżność / opony = "pulls to the left"). Mapa objaw -> grupy części do zaprojektowania po badaniach (`OpenQuestions.md` 5).
- **[U]** Błąd krytyczny = duży napis na całej karcie:

| Błąd | Akcja gracza |
|---|---|
| AUTO NIE ODPALA | Przywieź do garażu lawetą (procedura wczytania auta). |
| SKRADZIONE | Idź na policję (mała szansa odzyskania); z ubezpieczeniem: odzyskaj 100% wartości. |
| UTONĘŁO | Jak kradzież. |
| SPALONE | Auto zamienia się we wrak (większość części zniszczona, niektóre zostają): przywieź wrak do garażu albo, z ubezpieczeniem, odzyskaj pieniądze. |

- **[U] 2026-11-30** Dowiezienie auta do garażu: auto sprawne i firma ma wolnego pracownika = **za darmo** (przywozi pracownik). Auto niesprawne (nie odpala, wrak) **albo** firma zamknięta / wyłączona / bez pracowników = **laweta 300**.
- **[U] 2026-11-30** Awaria u klienta (propozycja agenta zaakceptowana): wynajem kończy się od razu, klient wystawia złą opinię, pieniędzy nie oddajemy, karta pokazuje błąd krytyczny do czasu akcji gracza.

## 9. Ubezpieczenia

- **[U]** Opcjonalne, płatne tygodniowo, osobno na każde ryzyko: kradzież, rozbicie, pożar, utonięcie.
- **[U]** Ubezpieczone zdarzenie = zwrot 100% wartości.
- **[U]** Ukryte reguły (gracz ich nie zna): kradzież rzadka, tanich aut nie opłaca się kraść; utonięcie dotyczy praktycznie tylko wynajmu do offroadu.
- **[P]** Szansa zdarzenia zależy od wartości auta, zastosowania i trendu; składka od wartości auta i ryzyka, tak żeby ubezpieczenie taniego auta od kradzieży było zwykle stratą.

## 10. Opinie

- **[U]** Klienci oceniają firmę po obsłudze i aucie: zniszczone auto, awaria w trakcie, zniszczone wnętrze, widoczne wady = niska ocena.
- **[U] 2026-11-30** Brak kar finansowych (np. wypadek przez zużyte hamulce). Karą jest bardzo negatywna opinia, a złe opinie = mniej klientów.
- **[P]** Średnia ocen wpływa na popyt.

## 11. Finanse i stan firmy

- **[U]** Konto firmowe osobne od konta gracza.
- **[U] 2026-11-30** Przelewy robi **tylko zakładka Finanse moda** (strona banku Redline nie ma przelewu do firmy): w obie strony, natychmiast. Z banku do firmy dowolna dostępna kwota z konta gracza (`BlastCoreBankAPI.TryCharge`), z firmy do banku dostępne saldo firmy (`Credit`).
- **[U]** Widoczne: przychody, pensje, paliwo (auta nie mają paliwa, firma tylko płaci).
- **[U] 2026-11-30** **Rozliczenie raz na dobę o stałej godzinie** (agent wybiera: **[P] 06:00**). Gdy firma nie może opłacić rachunków, przechodzi w status **wyłączona**. Włączyć się da, gdy rachunki są opłacone i saldo jest dodatnie.
- **[U] 2026-11-30** Ujemne saldo firmy: **stały komunikat w grze** (prompt gry, tryb wyświetlany na stałe; Simple Console wie, jak go wywołać **[?]**), aż gracz to naprawi.
- **[U] 2026-11-30** Firma **wyłączona** (z powodu błędów: brak pieniędzy, za mało pracowników lub sprawnych aut roboczych): nie przyjmuje nowych zleceń, ale trwające wynajmy kończą się normalnie i auta wracają (np. wynajem na 5 dni, firma wyłączona drugiego dnia, auto wraca po 5 dniach).
- **[U] 2026-11-30** Firma zamknięta przez gracza to przerwa, nie oszczędność: pensje i ubezpieczenia płacone dalej, dopóki gracz nie zwolni pracowników / nie wyłączy ubezpieczeń.
- **[U] 2026-11-30** Firmę można **zamknąć** (status ustawiany przez gracza; auta zostają w firmie) albo **zlikwidować**. Likwidacja tylko, gdy w firmie nie ma żadnego auta ani pracownika i żaden klient nie ma wypożyczonego auta.

## 12. Plac (pojemność)

- **[U]** Pojemność rośnie poziomami: 5, 10, 15, 20, 25 itd. aut. Każde poszerzenie kosztuje (ceny do zaprojektowania przez agenta).
- **[U] 2026-11-30** Plac liczy **wszystkie auta w firmie**: do wypożyczania, robocze, wypożyczone (fizycznie u klienta) i wyciągnięte do garażu. Miejsce zwalnia dopiero wyrejestrowanie (sekcja 3.1).

## 13. Avatary

- **[U]** Paczka w `Mods/CarRentalCompany/Resources/avatars/{male,female}` (70 + 45 PNG, te same co w OXL). Dla klientów i pracowników.
- Plan wspólnej bazy portretów w BlastCoreOS: `C:\Users\usmat\source\repos\BlastCoreOS\Docs\Design\avatars.md` (nic nie zrobione). Gdy powstanie, mod przechodzi na nią.

## 14. Pytania do użytkownika

Rundy 1 i 2 (2026-11-30) zamknięte, odpowiedzi wpisane wyżej, archiwum: `Docs/History/pytania-runda1.md`, `pytania-runda2.md`. Otwarte pytania (jeśli są): `Docs/pytania.md`.

## 15. Etapy (propozycja)

1. Setup repo (zrobione 2026-11-30).
2. Badania w grze (`Docs/Research/OpenQuestions.md`): odczyt/zapis pełnego stanu auta, usunięcie ze sceny i spawn z danych, tablice, warunki "nie odpala", wnętrze.
3. Szkielet strony w BlastCoreOS + licencja + rejestracja/wyciąganie aut (najbardziej ryzykowne: najpierw).
4. Symulacja: dzień, wynajmy, zużycie, awarie, pracownicy, finanse.
5. Trendy, opinie, ubezpieczenia, zdarzenia krytyczne, rozbudowa placu.
6. Balans, ustawienia, wydanie.

## 16. Oryginalny opis użytkownika (2026-11-30, bez zmian)

> ponizsza tresc bedize do usunieica jest tylko wstepna informacja dla pierwszej sesji czym jest projekt i jak ma dzialac.
>
> w C:\Program Files (x86)\Steam\steamapps\common\Car Mechanic Simulator 2026 Demo\Mods\CarRentalCompany\Resources\avatars
> umiescilem juz avatary npc.
>
> to ma byc mod dodajacy do blastcoreOS strone internetowa na ktorej gracz bedzie zarzadzac swoja wypozyczalnia aut- czyli biznesem obok mechanika. na poczatku wybiera nazwe wypozyczalni. oraz placi licencje 5k na start. mamy glowna zakladke w ktorej widzi swoja flote przydzielona do wypozyczania. kolejna zakladka to cos jak wymagania lub obsluga aut. Chodzi o to ze im wiecej slotow ma otwartych na auto tym potrzebuje wiecej pracownikow i samochodow roboczych chodzi o to ze potrzebuje minimum 2 kierowców by osbłużyć podstawe oraz jeden samochod roboczy. (kierowcy zawożą auto klientowi i wracaja razem roboczym to jest głowna zasada dzialania firmy) im wiecej jest aut do wypożyczenia tym wiecej potrzeba kierowców i aut roboczych - tutaj zostawiam ci dowolnosc jak to rozwiazać.
>
> auto wypużycza sie minimum na 24h
> auta maja rozne zastosowania - jedno auto moze miec kilka zastosowań. np pickup moze słuzyć do transportu ładunku lub offroadu. w zaleznosci do czego auto zostaje wypożyczone to się psuje. klienci nie dbają o auta wypożyczone i używają je w opróc. trzeba logicznie zrobić tak żę czesci w aucie sie uzywają. auta czasem nawet sie psują. Interior sie wyciera.
> a caly proces uzywania aut ma swoja opcje w ustawieniach moda:
>
> uzywanie czesci aut [male,srednie(defualt),duże]
> czestotliwosc psucia aut [male,srednie(default),czeste]
>
> trzeba z innych modow lub z gry zobaczyc kiedy gra nie pozwala uruchomic auta i dlaczego na tej podstawie unieruchamiac auto.
>
> zastanawialem sie nad podejsciem przechowywania auta.
> w grze jest parking ale raczej bym go nie uzywal z tego powodu ze nie mamy dostepu do jego danych podzas gdy jest na parkingu. chyba lepiejbyloby przechowywac auto w jsonie albo podobnej strukturze. Czyli gracz ma auto na parkingu i nalezy do niego a nie do klienta. autem mozna jezdzić - czyli ma stan ze odpala i jezdzi. W panelu mozna zarejestrowac auto jako uzywka lub pracowncicze, wtedy auto niszczymy ze sceny garazu a jego dane wchodza do pliku na ktorym mod pracuje. kiedy gracz chce wyciagnąć auto moze to zrobić jezeli nie jest w uzyciu np by je sprawdzic czy naprawic (w autach pracowniczych mozna zarejestrowac wiele aut ale zawsze jest minium ktore trzeba zapewnic by firma funkcjonowala np. mamy 2 auta pracownicze dostepne. gracz chce naprawic jedno wyciaga je a firma dalej funkcjonuje bo 1 auto to bylo minimum do funcjonowania)
>
> wracajac do zastosowan aut kazde zzastosowanie to tez popyt na wypozyczenie np uroczystosc pogrzeby czy sluby czy inne - mozna to jakos nazwac wtedy prestiz auta sie liczy.
>
> narazie mamy tylko 7 roznych aut w grze bo to demo - pozniej dojdzie w pelnej wersji gry ponad 100 roznych aut. w dokcs screens wrzucam jak te auta wygladaja teraz.(auta.png)
>
> każde auto sie psuje podczas wypożyczenia. w zaleznosci do czego zostalo wypozyczone.
>
> trending decyduje o tym jaki jest aktualny popyt na wypozyczenie,  gracz to widzi w osobnym panelu. trendy zmieniaja sie co tydzien.
> gracz otrzymuje zaplate z gory za wypozyczenie. Klienci wypozyczaja auta na 24h ale tez sa i tacy co wypozycza na 3 dni lub naewt 5 to zalezy do czego wypozycza - tutaj mozesz to jakos zrobic po swojemu.
>
> UBEZPIECZENIE - grac zmoze - nie musi przystapic do ubezpieczenia auta ktore kosztuje tygodniowo. mozna ubezpieczyc auto w roznych trybach . np od kradziezy od rozbicia od pozaru, lub utoniecia. trzeba to jakos zapiac by bylo fajnym system np jest iles procent ze auto moze zostac skradzione. jezeli zostanie skradzione a gracz byl na to ubezpieczony to odzyska 100% wartosci - ale no kradzierz jest żadka no i np tanszych aut nie oplaca sie kraść. Utoniecie raczej tez nie dotyczy aut normalnych tylko np offroad gdzie klient potrzebowal do offroadu i jechal gdzies w dziwne miejsce i myslal ze przejedzie ale nie przejechal - wtedy auto tonie - te zasady sa dla nas oczywisste ale dla gracza juz nie - i nie mowimy mu wprost jak one dzialaja.
>
> w glownym panelu widzimy kazde auto do wypozeczenia w karcie, widzimy jego etykiety -zolte i czerwone. te etykiety gracz widzi i moze zdecydowac np by wyciagnac auto i je przejrzec. tymsamym musimy miec dobra logike i sposob by przy ponownym wsadzaniu auta do wypozyczalni wiedziec ktore auto wkladamy spowrotem nie wiem moze po jego rejestracji ? tym samym nie mozemy nigdy dopuscic by auto wkladane nie mialo rejestracji, jego rejestracja byla puysta, nie zgadzala sie tylna z przednia lub byla zduplikowana z ktoras ktora jest juz w systemie - wyjatek edytujemy auto i wkladamy spworotem do systemu - rejestracja sie zgadza- mysle ze rejestracja jest dorbym zabezpieczeniem ale trzeba tez wyswietlac blad jezeli gracz podmieni auto i rejestracje to system nie rozpozna tez auta z edycji - rozumiesz mnie prawda....
>
> strona opinni o wypozyczalni, klienci opinniuja wypozyczalnie na podstawie tego jak zostali obsluzeni i jakie auta dostali, np jezeli dostana zniszczone auta to oceniaja z niska ocena. jezeli auto przestanie dzialc sa wkurzeni - niska ocena, jezeli dostana auto ze zniszczonym iteriorem to tez sa niezadowoleni - w grze chyba jest system zniszcoznego interioriu ale nie wiem czy to pole to zniszczenie czy zanieczyszczenie trzeba sie przyjrzec.
>
> kada karte auta dopozyczonego mozna ustalic jego koszt wypozyczenia - na paczatku jest koszt bazowy obliczany przez koszt auta, i od tego kosztu bazowego gracz moze % zweikszac luz mniejszac cene per dobe o 5%, ma przyciski obok kart.
>
> zakladka finanse gracz moze przelewac z konta firmowego do bankowego kase, widzi tez finanse firmy ile dostal kasy i ile placi pracownikom. koszty paliwa tez tam sa pokazane - ale auta nie maja statu paliwa dla uproszczenia. to pracownicy sie nimi zajmuja wiec tutaj nie ma ztym problemu, my tylko placimy za paliwo.
>
> ilosc aut -  gracz musi rozbudowywac teren wypozyczalni by zmiescily sie wszystkie auta, pierwszy poziom to 5 aut, pozniej 10, 15 20 25 itd kazde poszerzenie kosztuje sam zdecyduj ile.
>
> w karcie auta moze sie pokazac krytyczny blad - wtedy na calej karci ejest duzy napis z bledem. np AUTO NIE ODPALA - gracz ma opcje przywiezeinia do garazu - czyli procedura wczytania auta.
> ale tez inny krytyczny blad np auto zostalo skradzione - idz na policje - mala szansa ze zostanie odzyskane - a jezeli byl ubezpiecziony - odzyskaj kase 100%
> auto utonelo - to samo jak kdradzież.
> auto sie spalilo - randomowo niszczymy wiekoszosc auta - zamieniamy je we wrak - niektore czesci sie zachowaly - mamy opcje przywiez wrak do garazu lub odzyskaj kase jezeli bylo ubezpieczone.
>
> awatary ludzi sa w paczce z modem je uzyjemy dla klientgow i dla pracownikow.
> narazie nie bedziemy ich rozbudowywac pracownicy sa tacy sami - tak samo pracuja maja tylko inne avatary - czyli jest potrzebne minium 2 do obslugi firmy ? to gracz klika hire i poprostu sa - ich pensje placimy codziennie. mozna ich zwolnic nic to nie kosztuje.
>
> klienci tez maja randomowy avatar i w panelu opiini widac go wlasnie. no i tez widac w karcie pojazdu jako status np wypozyczone na 2 dni przez Jacka Waters i jego avatar.
>
> zastanawiam sie czy pomysallem o wszystkim...
