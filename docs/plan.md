# GameVault — plan realizacji

Plan zakłada lokalną aplikację Windows w C# z Windows Forms i .NET Framework 4.8. Zakres pierwszej wersji określają [wymagania MVP](wymagania.md).

| Etap | Prace | Warunek zakończenia |
| --- | --- | --- |
| 1. Szkielet | Utworzyć `GameVault.sln`, projekt Windows Forms i projekt testów MSTest. Dodać zakładki i wspólny widok tabeli. | Rozwiązanie kompiluje się i uruchamia pod debuggerem VS2022 na Windows. |
| 2. Model i zapis | Dodać modele wpisu biblioteki, pozycji Wishlist i platformy oraz odczyt, walidację i zapis CSV. Umieścić pliki w katalogu użytkownika `%LOCALAPPDATA%\GameVault`. Zastępować plik docelowy dopiero po poprawnym zapisaniu pliku tymczasowego w tym samym katalogu. | Testy odczytu i zapisu obejmują pustą bibliotekę, polskie znaki, cytowane pola oraz błąd zapisu. |
| 3. Biblioteka | Podłączyć formularz dodawania i edycji, usuwanie z potwierdzeniem oraz widok „Wszystkie gry”. Trzymać wspólną kolekcję wpisów i wyświetlać ją z filtrami w poszczególnych zakładkach. | Można dodać grę, ustawić 12,5 godziny, zmienić status ukończenia i odczytać wynik po restarcie. |
| 4. Duplikaty i Wishlist | Zaimplementować jedną usługę porównywania tytułów używaną przez bibliotekę, import i Wishlist. Pokazywać konkretne platformy oraz odróżnić konflikty od sugestii. | Testy weryfikują konflikt w obrębie platformy, kopie na kilku platformach, różne edycje i kontynuacje. |
| 5. Import | Zbudować podgląd CSV i raport z numerami wierszy. Porównywać rekordy zarówno z biblioteką, jak i z poprzednimi poprawnymi wierszami w tym samym imporcie. Zapisać zatwierdzone wpisy razem. | Można zaimportować listę pojedynczej platformy i cały katalog. Ponowny import zachowuje ręcznie ustawiony postęp. |
| 6. Odbiór | Na Windows uruchomić testy w Test Explorerze, zweryfikować scenariusze z wymagań i sprawdzić działanie F5. Dołączyć krótki opis uruchomienia i przykładowy CSV. | Scenariusze akceptacyjne są zaliczone i można odtworzyć konfigurację na drugim komputerze z VS2022. |

Logikę CSV i porównywanie tytułów warto umieścić poza formularzami, żeby testy mogły je uruchomić bez otwierania okien. Środowisko chmurowe z Linuksem nadaje się do edycji repozytorium. Odbiór aplikacji Windows Forms i debugowanie w VS2022 wymagają środowiska Windows.

## Pomysły po MVP

1. **Ręczne aliasy i łączenie tytułów.** Zapamiętanie, że „Wiedźmin 3” i „The Witcher 3: Wild Hunt” to ta sama gra. Przydatne przy mieszaniu polskich i angielskich list.
2. **Przeniesienie zakupu z Wishlist.** Wybór platformy, utworzenie wpisu w bibliotece i opcjonalne usunięcie pozycji z Wishlist w jednym kroku.
3. **Kopie zapasowe i eksport.** Kopia dwóch plików CSV z datą oraz możliwość przywrócenia starszego stanu.
4. **Dodatkowe pola i podsumowania.** Rozróżnienie gier kupionych, dostępnych w abonamencie i posiadanych na płycie. Licznik ukończonych gier, godzin i unikalnych tytułów według platform.
