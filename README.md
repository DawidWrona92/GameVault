# GameVault

Prywatna biblioteka gier na Windows. Dane są przechowywane lokalnie i aplikacja działa bez konta oraz połączenia z internetem.

## Uruchomienie w Visual Studio 2022

1. W Visual Studio Installer zaznacz obciążenie **Programowanie aplikacji klasycznych dla platformy .NET**. Sprawdź, czy są zainstalowane **pakiet docelowy .NET Framework 4.8** oraz **SDK .NET 8**. SDK .NET 8 jest potrzebne do drugiego wariantu testów. Wymaga Visual Studio 2022 w wersji 17.8 lub nowszej z obsługą zainstalowanego SDK.
2. Otwórz `GameVault.sln`. W Eksploratorze rozwiązań ustaw projekt **GameVault** jako startowy, jeśli VS go jeszcze nie wybrał.
3. Naciśnij **F5**. Testy można uruchomić z menu **Test → Uruchom wszystkie testy**.

## Biblioteka i import

- W zakładce platformy użyj **Dodaj grę**. Czas przyjmuje ułamki, np. `12,5`. Dwuklik w wiersz otwiera edycję.
- W widoku **Wszystkie gry** możesz wyszukiwać tytuły oraz filtrować gry po platformie, ukończeniu i posiadaniu kopii na kilku platformach.
- Wiersz gry na kilku platformach pokazuje je razem. Kliknij strzałkę przy tytule albo naciśnij Enter na wierszu, aby wyświetlić poszczególne kopie i edytować ich postęp.
- **Statystyki** pokazują liczbę unikalnych tytułów, liczbę kopii, sumę godzin ze wszystkich kopii, liczby gier na platformach oraz listę tytułów posiadanych na kilku platformach.
- **Importuj CSV…** w widoku zbiorczym przyjmuje plik z kolumnami `title;platform` i opcjonalnie `hours;completed`. W konkretnej zakładce wystarczy kolumna `title`. Plik ma kodowanie UTF-8, separator średnik, kropkę w liczbie godzin i status `true` lub `false`. Podgląd pokazuje wpisy do dodania i powody pominięcia pozostałych.
- **Wishlist** porównuje tytuły z całą biblioteką. Przy dopasowaniu pokazuje posiadane platformy, a różnice w nazwach niektórych edycji zgłasza jako sugestie.
- Pliki `library.csv` i `wishlist.csv` znajdują się w `%LOCALAPPDATA%\GameVault`. Do ręcznej edycji lub skopiowania danych zamknij aplikację.

Przykładowe pliki do importu są w katalogu [examples](examples). Dostępne identyfikatory platform i logikę duplikatów opisują [wymagania](docs/wymagania.md).
