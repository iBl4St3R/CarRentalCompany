Przeczytaj Docs/ZADANIE.md i wykonaj opisane tam zadania zgodnie z CLAUDE.md.

- Pierwsza linia pliku w nawiasach kwadratowych `[ … ]` to wiadomość ode mnie (moimi słowami, co robimy). Czytaj ją pierwszą i nigdy jej nie zmieniaj ani nie usuwaj; resztę pliku tworzysz i aktualizujesz Ty.
- Najpierw krótko wypisz plan: co zrobisz i które pliki ruszysz. Jeśli coś jest niejasne albo wymaga mojej decyzji, zapytaj, zanim zaczniesz zmieniać kod.
- Jeśli zadanie odwołuje się do testu, przeczytaj MelonLoader/Latest.log (ścieżka w CLAUDE.md) grepem po słowach z opisu, po `[CRC` (prefiksy `[CRC]`, `[CRC:TAG]`), `[probe]`, `[CMS2027_Simple__Console]` i numerach goali oraz odpowiedziach w Docs/playtestGoals.md.
- Gdy gra działa (`game.sh status` daje `inGame:true`), testuj sam przez Agent Bridge. Gdy zachowania gry nie da się ustalić z sygnatur, najpierw sprawdź wiedzę wspólną (CLAUDE.md, "Wiedza wspólna"), potem napisz skrypt REPL w Scripts/, sprawdź go `bash Scripts/_check.sh Scripts/<nazwa>.cs` i uruchom przez `game.sh eval` (albo daj mi pełną komendę `runfile C:\Users\usmat\source\repos\CarRentalCompany\Scripts\<nazwa>.cs`).
- Przed oddaniem zmian w kodzie uruchom `bash Scripts/_build_check.sh`.
- Do każdej zmiany zachowania dopisz goal w Docs/playtestGoals.md (zasady na górze pliku). Zmiana w rejestracji / wyciąganiu auta albo w pieniądzach = goal na kontrakt "auto i pieniądze nigdy nie giną" (CLAUDE.md, twarde zasady).
- Jeśli zadanie wymaga zmiany w BlastCoreOS albo innym repo, nie edytuj tamtego repo: opisz potrzebę w Docs/BACKLOG.md (sekcja próśb) i w raporcie; dłuższą treść dla tamtego agenta w Docs/ForOtherRepos/.
- Na koniec dopisz w Docs/ZADANIE.md sekcję "## Wynik": zmienione pliki (1 linia na plik), nowe komendy konsoli, nowe skrypty REPL i numery nowych goali.
- Zaktualizuj Docs/BACKLOG.md: odhacz zrobione, dopisz nowe znaleziska.
- Po etapie czekaj na "dalej".
