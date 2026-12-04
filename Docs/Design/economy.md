# Ekonomia i działanie firmy (etap 4a, 2026-11-30)

> Liczby to propozycja agenta (użytkownik zostawił je do decyzji agenta, `vision.md` 4, 11, 12). Do zmiany po testach balansu. Stałe w kodzie: `Economy.cs`.

## 1. Konto firmy

1. Osobne saldo firmy w `company.json` (`Balance`, liczby całkowite). Start po założeniu: 0.
2. **Przelewy tylko w zakładce Finance** (`vision.md` 11): "Deposit" = z konta gracza w banku Redline do firmy (`BlastCoreBankAPI.TryCharge`, odmowa banku = nic się nie zmienia), "Withdraw" = z firmy do banku (`Credit`, tylko dostępne saldo firmy, nie poniżej 0). Natychmiast.
3. Historia operacji firmy (ostatnie 100): czas gry, opis, kwota. W banku Redline widać tylko przelewy firma <-> bank (od "Car Rental").

## 2. Pracownicy (kierowcy)

1. Wszyscy jednakowi, losowe imię i avatar (paczka `Mods/CarRentalCompany/Resources/avatars/{male,female}`). Hire bez kosztu, Fire bez kosztu.
2. **Pensja 120 za dobę na kierowcę**, pobierana z konta firmy przy rozliczeniu o 06:00. Pierwsze rozliczenie: najbliższa 06:00 po zatrudnieniu (pierwszy dzień bez opłaty).
3. **(Zmienione przez `rentals.md` 1, etap 4b: obciążenie z symulacji dowozów, ok. 12 aut na załogę.)** Etap 4a: załoga = 2 kierowców + 1 auto robocze, obsługuje do 4 aut do wypożyczania. Potrzeba załóg: `max(1, ceil(auta do wypożyczania / 4))`. Za mało załóg (ale powyżej minimum): firma działa, w etapie 4b część klientów czeka dłużej (gorsze opinie, mniej wynajmów).
4. Auto robocze liczy się, gdy jest na placu (nie wyciągnięte do garażu). Od etapu 4b także: odpala.

## 3. Stan firmy

| Stan | Kiedy | Skutek |
|---|---|---|
| **Active** | ustawienie gracza "otwarta", saldo >= 0, min. 2 kierowców i 1 auto robocze na placu | Przyjmuje klientów (4b). |
| **Disabled** | otwarta, ale saldo < 0 albo poniżej minimum | Nie przyjmuje nowych klientów; trwające wynajmy kończą się normalnie. Powód na stronie. Wraca do Active sama, gdy warunek zniknie (np. po wpłacie). |
| **Closed** | gracz zamknął | Jak Disabled, ale z wyboru. Pensje i ubezpieczenia płacone dalej (przerwa, nie oszczędność). |

- Ujemne saldo: **stały pasek przewijany gry** (numer 200, `CarStorage.md` 9), aż saldo >= 0. Także po wczytaniu gry.
- **Likwidacja**: tylko gdy firma nie ma aut, pracowników i trwających wynajmów; saldo firmy wraca na konto bankowe gracza (ujemne saldo = najpierw spłata). Potem strona znowu pokazuje zakładanie firmy (licencja od nowa).

## 4. Rozliczenie dzienne

1. **Codziennie o 06:00 czasu gry**: pensje (później też paliwo i ubezpieczenia tygodniowe w 4b). Kwota zawsze schodzi z salda, także poniżej zera (dług).
2. Sen i przewijanie czasu: mod liczy każdą minioną 06:00 (pętla po godzinach od ostatniego rozliczenia), więc nic nie przepada.
3. Czas: `TimeManager.GetCurrentTime().Ticks` (godziny od 0001-01-01 00:00). Pierwsze uruchomienie firmy ustawia znacznik na ostatnią minioną 06:00 (bez opłaty wstecz).

## 5. Dowiezienie auta do garażu (Bring to garage)

- Firma Active i co najmniej 1 kierowca: **za darmo** (przywozi pracownik).
- Inaczej (Closed, Disabled, brak kierowców): **laweta 300** z konta firmy. Brak 300 na koncie firmy = odmowa z komunikatem. Opłata dopiero po udanym pojawieniu się auta.
- Etap 4b: auto, które nie odpala, zawsze laweta.
- **Wyjątek (decyzja użytkownika 2026-12-03):** firma nie działa i na koncie firmy nie ma 300 (np. saldo poniżej zera po kosztach), a auto jest sprawne (bez błędu krytycznego): przycisk "Drive it myself", gracz przyprowadza auto sam, za darmo i bez upływu czasu. Inaczej gracz nie mógłby wyciągnąć auta, żeby je sprzedać i spłacić dług. Auto z błędem krytycznym dalej tylko lawetą.

## 6. Plac

- Poziom n = 5n miejsc. **Rozbudowa do poziomu n+1 kosztuje 7 500 x n** (5->10: 7 500, 10->15: 15 000, 15->20: 22 500...), z konta firmy.
