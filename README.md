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
- **Eksportuj bibliotekę…** zapisuje wszystkie kopie gier z wszystkich platform, wraz z godzinami i statusem ukończenia, niezależnie od filtrów. Ten CSV można ponownie zaimportować przez **Importuj CSV…**. Wishlist ma osobny plik.
- W **Opcjach** możesz dodać własną platformę lub odznaczyć jej zakładkę. Ukryte zakładki można przywrócić. Gry nadal są w widoku „Wszystkie gry”, statystykach i eksporcie.
- **Importuj CSV…** działa z każdej zakładki. Platformę odczytuje z kolumny `platform`. Podanie nazwy nowej platformy tworzy zakładkę, a import na ukrytą platformę ją przywraca. Dla pustej lub brakującej kolumny wybierz platformę w podglądzie. Po dodaniu kopii aplikacja przełączy się na ich platformę albo na „Wszystkie gry”, jeśli dodano je na kilku platformach.
- CSV ma kodowanie UTF-8 i separator średnik. Kolumna `title` jest wymagana. Opcjonalne kolumny `hours` i `completed` używają kropki dziesiętnej oraz wartości `true` lub `false`. Podgląd pokazuje wpisy do dodania i powody pominięcia pozostałych. Ponowny import zachowuje postęp istniejących wpisów.
- Przycisk **Importuj CSV…** rozpoznaje cel po nagłówku. Kolumny `target_platform` lub `games` oznaczają Wishlist, a `hours` lub `completed` oznaczają bibliotekę. Jeśli plik ma sam `title` albo `title;platform`, wybierz cel w oknie importu. Po zatwierdzeniu pozycji Wishlist aplikacja otwiera tę kartę. Ponowny import pomija ten sam tytuł z tej samej platformy.
- Zestaw zapiszesz pod nazwą sklepową. Przy edycji wpisz jego skład w polu **Gry w zestawie**, po jednej grze w wierszu. Przy imporcie użyj opcjonalnej kolumny `games` z listą tytułów w osobnych liniach w jednym cytowanym polu CSV. Wishlist sprawdza każdą grę zestawu osobno.
- **Powtórzenia na Wishliście** pokazują pozostałe źródła tego samego tytułu. **W bibliotece** pokazuje posiadane platformy oraz możliwe dopasowania, np. inne edycje.
- Pliki `library.csv` i `wishlist.csv` znajdują się w `%LOCALAPPDATA%\GameVault`. Do ręcznej edycji lub skopiowania danych zamknij aplikację.

Przykładowe pliki do importu są w katalogu [examples](examples). Dostępne identyfikatory platform i logikę duplikatów opisują [wymagania](docs/wymagania.md).

## Wygląd

W **Opcje → Wygląd** możesz wybrać motyw **Jasny** lub **Ciemny** i zmienić kolor nagłówka, tła, zaznaczenia oraz każdej zakładki platformy. **Przywróć domyślne** resetuje paletę, a **Zapisz** stosuje ją od razu i zachowuje na następne uruchomienie.
