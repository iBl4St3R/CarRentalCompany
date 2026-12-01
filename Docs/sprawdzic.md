# Do sprawdzenia w grze (nowy zapis, 0.6.0)

Wpisz wynik w `Wynik:` (OK / nie działa / uwagi). Numery G odpowiadają `Docs/playtestGoals.md`.
Na końcu zapisz grę, jeśli mam potem coś przewijać `addtime`.

## Start na nowym zapisie

1. Załóż firmę (licencja $5,000). Przychodzi mail o założeniu firmy?
   Wynik:tak
2. Zarejestruj auto z parkingu garażu (rental) i auto robocze. Auto z podnośnika albo spoza parkingu jest odrzucane? (G11)
   Wynik:tak
3. Bring to garage / Return to fleet / Unregister działają, auto wraca z tymi samymi zmianami i tablicą? (G12, G13)
   Wynik:tak
4. Zapis gry, wyjście do menu, wczytanie: firma, auta, saldo zostają? Wyjście bez zapisu cofa rejestrację? (G14)
   Wynik:raczej dziala ale to bede testowac jeszcze podczas rozgrywki

## Nowości 0.6.0

5. (G43) Okno Insurance: Basic liability z napisem REQUIRED, bez przełącznika. Przycisk na karcie "Insurance: basic only" (pomarańczowy). Pozostałe polisy włączają się i wyłączają.
   Wynik:to dziala
6. (G44) Renting ON / OFF: OFF na aucie na placu od razu daje pomarańczowy pasek ON HOLD; ON od razu wraca do wynajmu. OFF przy wynajętym aucie: po zwrocie ON HOLD.
   Wynik:dziala
7. (G45) Staff, dół strony: 3 kafle (Wash, Vacuum, Fill the tank ALWAYS ON), przełączniki działają. Staff log zapełnia się akcjami kierowców (wyjazd, przekazanie z czasem, powrót, odbiór). Po wyłączeniu mycia pojawiają się opinie "The car was dirty."?
   Wynik: dziala
8. (G46) Mod settings: Customer demand Low / Medium / High. Po zmianie trendy w zakładce Trends od razu inne. Nigdzie nie ma "Very dirty car".
   Wynik:git
9. (G47) Karta auta: etykiety w 2 rzędach, nie nachodzą na pasek stanu. Reviews: tablica po lewej od zdjęcia auta, "Show car" otwiera Flotę z tym autem na górze i przyciskiem "Show all cars".
   Wynik:git

## Wynajmy i symulacja

10. (G26, G27) Przy firmie OPEN (2 kierowców, auto robocze, saldo >= 0) w godzinach 07–21 przychodzą zamówienia, auto jest dowożone, wraca, jest opinia i wpis paliwa w Finance.
    Wynik:dziala le panel logow kierowcow mowi drive and driver came back to the office in bolt nevada a powinno byc jego imie i nazwisko. tak samo podpis rejestracji auta ktore zostalo wziete np Bolt Vevada [rejestracja]
11. (G28) Auto po kilku wynajmach: po Bring to garage widać zużyte części, brud, większy przebieg.
    Wynik:tak widac
12. (G29) Przy Breakdowns: Frequent któreś auto wraca z WON'T START, przycisk Tow to garage $300; w garażu nie odpala; po naprawie Return to fleet zdejmuje błąd.
    Wynik:to raczej dziala bo ostatnio zadzialalo
13. (G30) Dużo aut i 1 załoga: rośnie czas oczekiwania, opinie "The car came late."; po zatrudnieniu kolejnych kierowców czekanie spada.
    Wynik:to przetestuje podczas gry
14. (G31) Trends zmieniają się w poniedziałek. Żółty pasek Missed customers, gdy brak wolnego auta.
    Wynik:do przetestowania
15. (G38) Brudne auto: kierowcy myją je przed dowozem (dłuższe zlecenie), po dowozie czyste. Nowe nazwy etykiet (Shock absorbers squeak, Car pulls to one side...) po kilku dniach wynajmów.
    Wynik:raczej git
16. (G41) Zdarzenia: wypadek, kradzież (STOLEN, Police, Claim, Write off), utonięcie (SUNK), pożar (BURNED, wrak w garażu). Wymuszę je skryptem, jeśli nie trafią się same.
    Wynik:narazie nie wymuszaj troche pogram sobie w swoim playthrou

## Firma

17. (G24) Expand yard za $7,500 (brak środków = komunikat). Liquidate dopiero bez aut i pracowników, po likwidacji saldo w banku.
    Wynik:

## Wygląd i inne uwagi

18. Co wygląda źle, jest nieczytelne albo przeszkadza (możesz dorzucić zrzuty do `Docs/screens/`):
    Wynik:nie rzucam screena bo wgyalda juz dobrze
19. Pomysły i zmiany na następną wersję:
    Wynik: ogolnie ten stan auta powinien byc znany tylko jezeli znamy go jako mechanik. czyli mamy auto w garazu i nie wiemy np jak wgylada stan silnika, i wkladamy auto do rental company to raport nie mowi nic o stanie bo go nie sprawdzilisy, tak samo jak wezniemy auto do garazu to nie znamy stanu czesci tego auta mimo jak znalismy wczesniej. nie wiemy co sie dziala z tym samochodem wiec powinnismy go sprawdzic. jezeli np jest usterka lub wymieniamy tylko olej albo opony to czesc czesci odkryjemy ale nie wszystko wiec raport moze pokazywac mniej wiecej stan wiadomo. (chodzi o orentacyjny stan a nie dokladny)

jezeli auto jest uzywane - work car to nie mozemy go przyzwac do garazu - przycisk bring to garage powinien byc zablokowany
