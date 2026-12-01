# Dla agenta BlastCoreOS: zdjęcie ze schowka BlastCoreOS jako publiczne API (2026-11-30)

Prośba z CarRentalCompany (strona `carrental.com`). Gracz ma móc dać autu we flocie **własne zdjęcie**: na pulpicie BlastCoreOS prawy przycisk na zdjęciu -> Copy, potem na stronie przycisk "Paste photo". Strona kopiuje obraz do swoich danych (per zapis gry), więc późniejsze usunięcie pliku z pulpitu nic nie psuje.

## Co dziś jest (sprawdzone w kodzie)

- `BlastCoreClipboard` (`01 Core/BlastCoreClipboard.cs`): `HasContent`, `Operation`, `Item` (`BlastCoreDesktopItem`, `Type == BlastCoreItemType.Image`), `SourceComputerTechnicalName`, zdarzenie `OnChanged`.
- `BlastCorePhotoStore.TryLoadTexture(technicalName, itemId, out Texture2D)` (`02 Other/BlastCorePhotoStore.cs`): plik `ComputersDir/{TechnicalName}_Photos/{ItemId}.png`.
- Oba są `public`, ale **nie ma ich w `Docs/Design/modules.md`**, więc nie są kontraktem: zmiana nazwy albo przeniesienie pliku po cichu zepsułoby strony modów.

## Prośba

1. Mała, stabilna metoda w publicznym API (miejsce i nazwa do Twojej decyzji), np.:
   `public static bool TryGetClipboardImagePng(out byte[] png, out string name, out string error)`
   - `true` + bajty PNG (już zdekodowane i zapisane przez `BlastCorePhotoStore`, max 2560x2560), `name` = `DisplayLabel` elementu;
   - `false` + `error` dla gracza (angielski, np. "Copy a photo on the desktop first.") gdy schowek pusty albo element nie jest zdjęciem;
   - działa dla Copy i dla Cut; nie zmienia schowka; tylko typy proste (działa przez refleksję).
2. Wpis w `modules.md` (punkty rozszerzeń + Historia API).
3. Opcjonalnie (jeśli tanie): ta sama metoda dla zdjęcia ze schowka Windows (`BlastCoreClipboardImage`), gdy schowek BlastCoreOS jest pusty. Jeśli to komplikuje sprawę, pomiń.

CarRentalCompany do czasu wydania tej metody nic nie wywołuje (czeka). Gdy będzie gotowa: nazwa metody, minimalna wersja BlastCoreOS i numery goali w odpowiedzi.
