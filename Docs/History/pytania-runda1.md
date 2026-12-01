# Pytania do decyzji (2026-11-30)

Luki w opisie moda (`Docs/Design/vision.md`). Odpowiadaj po `Odp:` pod każdym punktem. Jeśli nie masz zdania, wpisz "decyduj sam". Agent przeniesie odpowiedzi do `vision.md` jako Twoje decyzje.

## 1. Upływ czasu
Wynajmy, pensje i trendy liczą się w dniach gry. Co, gdy gracz śpi albo przewija czas? Co z autami w trakcie wynajmu, gdy gracz wychodzi z garażu albo wczytuje inny zapis?

Odp: zapisujemy w momencie gdy zapisuje sie save wiec trzymamym sie tego zapisu z gry, gracz zapisuje stan gry to zapisuje też stan moda. jezeli gracz spi lub przewija czas symulacja dalej biegnie tak jak powinna, czyli auta sie wypozyczaja i uzywaja.... wszystko sie dalej odbywa w tle do czasu gdy sa bledy, bledy sprawiaja ze firma przestaje dzialac, np nie ma wystarczajacej liczby pracownikow wtedy wchodzi w tryb wylaczenia gdzie zadne nowe zlecenie od klienta nie zostanie zrealizowane. (jezeli pracownikow zabraknie to mimo wszystko kazde zlecenie dobiega normalnie do konca auto samo wroci do firmy np kilent wypozycza auto na 5 dni, a drugiego dnia firma weszla na nieczynna mimo to za 3 dni dni auto normalnie wroci do firmy.)

## 2. Brak pieniędzy na koncie firmy
Czy pensje mogą zejść w debet, czy pracownicy odchodzą po kilku dniach bez wypłaty?

Odp: jezeli firma ma minusowe saldo gracz otrzymuje powiadomenie w dialogu gry - ten promt gry - simple console chyba wie jak go odpalac. tyle ze my potrzebujemy stale wyswietlanie - jest taki tryb. 
o ktorejs godzinie jest sesja zaplaty np o 6 rano lub innej godzinie sam zdecyduj. Jezeli o tej godzinie mod nie ma jak oplacic rachunki wchodzi na status wylaczona firma - a wlaczyc sie da kiedy zostana oplacone rachunki i jest dostepne saldo.

## 3. Auto wraca z wynajmu
Jest od razu dostępne znowu, czy wymaga "przeglądu" (czas, koszt)? Czy pracownicy mogą sami umyć wnętrze albo zrobić drobny serwis za opłatą?

Odp: jest dostepne odrazu - o ile odpala, etykiety sa zaktualizowane gracz sam decyduje czy je zbadac czy nie, w panelu glownym w kazdym aucie jest przycisk auto enable - czy cos podobnego ktore wystawi auto spowrotem dostepne do wypozyczenia automatycznie gdy wroci, wiec np auto jest wypozyczone i wroci za 3 dni, gracz widzi jego etykiety z problemami, ale tez rozne opcje i jedna z tych opcji jest auto enable moze przelaczyc na to ze nie zostanie przywrocone jak wroci - widac wyrazie te statusy.

## 4. Etykiety a prawda
Czy etykieta na karcie auta zawsze jest prawdziwa, czy pokazuje tylko to, co zgłosił klient (a część usterek gracz znajdzie dopiero w garażu)?

Odp: etykieta jest ogolna, np mala moc silnika, albo zabrudzone siedzenia, albo auto dziwnie skacze, lub skreca na lewo, auto ma wybita szybe tylna, auto nie odpala

## 5. Kary
Wypadek z winy auta (np. zużyte hamulce): czy klient żąda zwrotu pieniędzy albo odszkodowania?

Odp: nie, klient napisze wtedy bardzo negatywna opinnie - negatywna opinnia sprawia ze jest mniej klientow wiec to jest gorsze niz kara finansowa.

## 6. Auta robocze
Czy auta robocze też się zużywają (trzeba je serwisować), czy są tylko licznikiem?

Odp: trzeba je serwisowac ale nie uzywaja sie tak mocno jak te uzywane. pracownicy dbaja o nie i nie trzeba ich czesto naprawiac - ale musza byc sprawne by dzialaly oczywiscie, nie ma zadnego wplywu na dzialanie jaki typ auta jest przydzielony - wiec mozna przydzielac najgorsze modele - wazne by byly sprawne. moga miec powybijane szyby czy brudne byc to jest niewazne. wazne by odpalaly. fajniebyloby miec mozliwosc przesuwania aut od wypozyczania do auta pracowniczego wtedy gracz moglby fajnie zarzadzac, auto ma wybita szybe czy jest brudny interior - dobra nie mam czasu go naprawic przesuwam go na pracownicze tymczasowo narazie posluzy pracownikom pozniej je naprawie. 


## 7. Rejestracja auta z wadą
Czy można wstawić do floty auto, które nie odpala albo jest mocno zużyte (ryzyko złych opinii), czy mod ma to blokować?

Odp: mozna wstawic takie auto, ale no wiadomo auto ktore nie odpala odrazu ma status czerwony, auto ktore ma wybita szybe tez odrazu produkuje negatywne opinnie.

## 8. Licencja i zamknięcie firmy
Licencja 5k jest jednorazowa czy odnawialna (np. co miesiąc)? Czy można zamknąć firmę i co wtedy z autami?

Odp: zastanawialem sie nad podatkiem dochodowym, ale narazie tego nie wprowadzamy - moze zostawmy furtke. licencja jest jednorazowa. mozna zmienci status firmy na zamknieta, auta dalej w niej sa, mozna zlikwidować firme . aby zlikwidowac firme nie moze byc w niej zadne auto ani praciwnik oraz zaden klient ni emoze miec wypozyczonego auta. 

## 9. Prestiż
Prestiż to cecha modelu auta, czy zależy też od stanu (brudne luksusowe auto na ślub = słaby prestiż)?

Odp: prestiz zalezy od stanu auta - stan 100% nadaje sie na slub czy inna uroczystosć. wyslalem ci rodzaje aut jakie sa w demie - duzego wyboru nie mamy. wiec zrobmy to w trybie podstawowym. Moze nie okreslajmy na jaka uroczystosc jest zabierane auto ale ustalmy ze to chodzi o uroczystosc. bo musimy odroznic auto od uzytku wlasnego np dojazd do pracy auto zastepcze czy turysta od wypozyczenia na uroczystosc gdzie jego stan wizualny jest bardzo wazny. niektore auta wstyd jest zabierac na uroczystosci. np lacrolx modique R to auto bardzo slabe i na uroczystosci bedzie raczej wstydem - wiec mamy blackliste aut ktorych nie wezma na uroczystosc. (wszystkie inne sa ok przynajmniej te co sa teraz) to miedzyinnymi sprawia ze moda bedzie trzeba naprawiac przy wyjsciu podstawowej gry, bedzie trzeba zdecydowac ktore auta jak klienci - doczego wypozyczaja.

## 10. Multiplayer
Gra 2027 ma tryb sieciowy (Fusion). Zakładamy tylko jednego gracza?

Odp: tak gramy tylko solo, multipalyer jest zbedy. mod go nie obsluguje
