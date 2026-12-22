# GameVault — wymagania MVP

## Cel

GameVault to lokalna aplikacja Windows do prowadzenia własnej biblioteki gier i listy planowanych zakupów. Użytkownik może sprawdzić, gdzie ma daną grę, ile czasu spędził w każdej kopii i czy ją ukończył.

## Założenia techniczne

- C# i Windows Forms na .NET Framework 4.8. Rozwiązanie `GameVault.sln` ma się otwierać, kompilować i uruchamiać pod debuggerem (F5) w Visual Studio 2022 na Windows. W instalatorze VS wystarczy obciążenie „Programowanie aplikacji klasycznych dla platformy .NET” oraz pakiet docelowy .NET Framework 4.8.
- Polska wersja interfejsu. Aplikacja działa offline i zapisuje dane lokalnie w CSV. Zakres MVP obejmuje ręczną edycję i import CSV. Integracje z kontami platform są poza zakresem MVP.
- Startowe zakładki to PC, Xbox, Nintendo Switch 2, PlayStation, Steam, Epic Games, GOG, Wszystkie gry i Wishlist. Steam, Epic Games i GOG mają własne zakładki. Zakładka PC służy do wpisów spoza sklepów ujętych osobno lub wpisów bez przypisanego sklepu.

## Wymagania funkcjonalne

| ID | Wymaganie |
| --- | --- |
| F01 | W każdej zakładce platformy można dodać, edytować i usunąć wpis. Po usunięciu aplikacja aktualizuje widok zbiorczy i ostrzeżenia na Wishliście. |
| F02 | Wpis biblioteki ma wymagany tytuł, platformę, liczbę godzin (liczba nieujemna, może być ułamkowa) i status ukończenia (tak/nie). Nowy wpis domyślnie ma 0 godzin i status „nieukończona”. Czas i status są zapisywane osobno dla każdej kopii. |
| F03 | Zakładka „Wszystkie gry” pokazuje wpisy ze wszystkich platform w jednej tabeli. Pozwala wyszukać grę po tytule, sortować kolumny oraz filtrować po platformie, ukończeniu i występowaniu na kilku platformach. |
| F04 | Użytkownik może zaimportować listę do bieżącej zakładki albo plik z wieloma platformami do widoku zbiorczego. Przed zapisem aplikacja pokazuje nowe wpisy, konflikty i błędne wiersze z numerami. Użytkownik może anulować import lub zatwierdzić poprawne, nowe wpisy. Istniejące godziny i status są zachowywane również przy ponownym imporcie tego samego pliku. |
| F05 | Wishlist pozwala dodać, edytować i usunąć tytuł z opcjonalną docelową platformą. Przy każdym tytule aplikacja sprawdza całą bibliotekę i wyświetla „Masz już” wraz z listą platform lub „Możliwe dopasowanie” do ręcznego sprawdzenia. Użytkownik może zachować wpis nawet wtedy, gdy ma już grę. |
| F06 | Dodanie gry uruchamia wykrywanie duplikatów. Wpis na tej samej platformie z tym samym znormalizowanym tytułem jest blokowany i wskazywany do edycji. Gra na innej platformie może zostać dodana po potwierdzeniu ostrzeżenia i pozostaje osobnym wpisem. Przy imporcie analogiczne przypadki są widoczne w podglądzie, a zatwierdzenie importu potwierdza dodanie kopii międzyplatformowych. |

## Zasady dopasowania

1. **Pewne dopasowanie tytułu.** Normalizacja Unicode, usunięcie białych znaków z końców, zamiana ciągów białych znaków na jedną spację i porównanie bez uwzględniania wielkości liter. Cyfry, podtytuły i oznaczenia edycji pozostają częścią tytułu.
2. **Sugestia.** Dodatkowe porównanie pozwala zasugerować tytuły różniące się interpunkcją lub rozpoznanym oznaczeniem edycji, np. „Control” i „Control Ultimate Edition”. Sugestia wymaga sprawdzenia przez użytkownika i pozwala zapisać osobne wpisy.
3. **Przykłady.** „Hades” i „ hades ” na Steam to konflikt. „Hades” na Steam i Switch 2 to dwie kopie gry. „Hades” i „Hades II” to osobne gry. Zakup gry na innej platformie nie przenosi godzin ani statusu.

## Format plików

Główny plik `library.csv` jest w UTF-8. Ma nagłówek `title;platform;hours;completed`. Identyfikatory platform to `pc`, `xbox`, `switch2`, `playstation`, `steam`, `epic` oraz `gog`. Format godzin w zapisie używa kropki dziesiętnej, a w polskim interfejsie można wprowadzić przecinek. Status w pliku ma wartość `true` lub `false`. Pola ze średnikiem lub cudzysłowem są cytowane zgodnie z konwencją CSV.

```csv
title;platform;hours;completed
Hades;steam;42.5;true
Hades;switch2;3;false
```

Import do jednej zakładki obsługuje także plik z samą kolumną `title`. Brak platformy, godzin lub statusu oznacza w tym trybie bieżącą platformę, 0 godzin i status „nieukończona”. Import zbiorczy wymaga kolumn `title` i `platform`. Plik `wishlist.csv` ma nagłówek `title;target_platform`. Pusta platforma docelowa oznacza brak preferencji.

## Kryteria odbioru

- Przy pustym katalogu aplikacja otwiera wszystkie zakładki. Dodane i zmienione dane pojawiają się po restarcie.
- Ponowny import tego samego pliku daje zero nowych wpisów. Błędne godziny i nieznana platforma są zgłaszane z numerami wierszy. Polskie znaki i cytowane tytuły przechodzą zapis i odczyt bez zmian.
- Przykłady dopasowania z tej specyfikacji dają opisane wyniki w bibliotece i na Wishliście. Usunięcie ostatniej kopii usuwa komunikat „Masz już”.
- Jeśli zapis CSV się nie powiedzie, aplikacja zgłasza błąd i zachowuje ostatni poprawny plik. Uszkodzony plik wejściowy pozostaje dostępny do odzyskania.
- Na Windows można otworzyć rozwiązanie w VS2022, uruchomić je klawiszem F5 i zatrzymać wykonanie na punkcie przerwania.
