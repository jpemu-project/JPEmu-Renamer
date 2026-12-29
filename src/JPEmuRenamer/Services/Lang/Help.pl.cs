// JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
namespace JPEmuRenamer.Services;

// Instrukcja（Polski）。書式は HelpContent を参照
internal static class HelpPl
{
    public const string Play = """
# Pierwsze kroki
JPEmu Renamer porządkuje ROM-y, które samodzielnie zgrałeś, i pozwala od razu w nie grać – we wbudowanym emulatorze (wbudowany rdzeń) albo we własnym emulatorze (exe).

## Od konfiguracji do gry
- Na początku nie ma żadnych systemów. Przyciskiem „+ Dodaj system” w lewym dolnym rogu utwórz system o dowolnej nazwie (np. Famicom, NES, Pegasus)
- Zaznacz go i ustaw jego folder ROM w „Ustawieniach systemu”
- Na karcie „Graj” wybierz grę
- Naciśnij „▶ Uruchom”. Jeśli rdzeń nie jest jeszcze zainstalowany, pojawi się pytanie o pobranie
- Klawisz `Esc` wraca do launchera

> Używaj ROM-ów zgranych z oprogramowania, które posiadasz.

# Ustawienia systemu
Wybierz system po lewej i otwórz „Ustawienia systemu” w prawym górnym rogu. Kolejne systemy dodasz przyciskiem „+ Dodaj system”. Wybranie szablonu uzupełnia rozszerzenia, ikonę i wbudowany rdzeń.

| Pozycja | Opis |
| Nazwa systemu | Nazwa na liście |
| Ikona | Ikona na liście systemów (kolor zgodny z motywem). Można użyć własnych obrazów (PNG/ICO/JPG) |
| Automaty | Systemy z opcją „Zachowaj nazwy plików” są porównywane z DAT po nazwie pliku ZIP zestawu (np. sf2.zip). Brakujące gry pokazują tylko zestawy główne, bez klonów (wersji regionalnych lub poprawionych) |
| Emulatory zewnętrzne | PS Vita, Xbox i Xbox 360 nie działają na wbudowanych rdzeniach. Zdobądź samodzielnie emulator, np. Vita3K, xemu lub Xenia, i ustaw go jako zewnętrzny exe (szablon wpisze argumenty) |
| Plik DAT | Lista gier do zmiany nazw (format OfflineList / No-Intro). Niepotrzebna, jeśli tylko grasz |
| Foldery ROM | Foldery z ROM-ami. Kilka oddziel `;` |
| Rozszerzenia | Odczytywane rozszerzenia (np. `.nes;.zip`) |
| Domyślny sposób uruchamiania | Wbudowany rdzeń lub emulator |
| Wbudowany rdzeń | Rdzeń dla tego systemu. Pobierz go przyciskiem „Pobierz” / „Aktualizuj” |
| Emulator / argumenty | Używane przy grze w zewnętrznym emulatorze |

## Gry RPG Maker 2000 / 2003
Umieść folder każdej gry (ten z `RPG_RT.ldb`) w folderze z ROM-ami i włącz „Ustawienia” → „Odczytuj też podfoldery”. Lista pokazuje nazwy folderów. Gry spakowane do ZIP też działają.
W grach korzystających z RTP (pakietu uruchomieniowego) umieść jego zawartość w `rtp\2000` lub `rtp\2003` w folderze BIOS. `RPG_RT.ldb` nigdy nie jest przemianowywany ani przenoszony jako plik spoza DAT.

## ScummVM, Doom i Quake
Umieść folder każdej gry w folderze z ROM-ami i włącz „Odczytuj też podfoldery”, jak wyżej.
- ScummVM: utwórz w folderze gry pusty plik o nazwie `nazwa gry.scummvm`. Ten plik pojawi się na liście, a rdzeń rozpozna grę.
- Doom: użyj plików `.wad`. Dodatkowe pliki WAD umieść w tym samym folderze co główny WAD (np. `doom2.wad`).
- Quake: pozostaw folder `id1` z plikiem `pak0.pak` bez zmian i nie zmieniaj jego nazwy.

Pliki `.scummvm` i `.pak` nigdy nie są kompresowane ani przenoszone jako pliki spoza DAT.

## Wii U
Gry Wii U działają na wbudowanym rdzeniu (Cemu). Potrzebna jest grafika z OpenGL 4.5 i wydajny komputer. Szybki zapis nie jest dostępny.
- Obsługiwane pliki: `.wua`, `.wud`, `.wux`, `.iso` i `.rpx`. W przypadku `.rpx` zachowaj cały folder gry (z `code`, `content` i `meta`) i włącz „Odczytuj też podfoldery”.
- Zaszyfrowane gry wymagają klucza: wpisz go w `Cemu\keys.txt` w folderze BIOS albo umieść obok gry plik `.key` o tej samej nazwie.
- Aby używać samego Cemu, ustaw domyślny sposób uruchamiania na zewnętrzny exe.

## PS3
Gry PS3 działają na wbudowanym rdzeniu (RPCS3). Potrzebna jest grafika z OpenGL 4.5 i komputer jeszcze wydajniejszy niż dla Wii U. Szybki zapis i automatyczny podgląd nie są dostępne.
- Wymagane jest oprogramowanie systemowe `PS3UPDAT.PUP`. Pobierz je z oficjalnej strony PlayStation i umieść w folderze BIOS. Instaluje się przy pierwszym uruchomieniu, co chwilę trwa.
- Obsługiwane są `.iso`, `.pkg` i foldery gier. Zachowaj cały folder gry (ten z `PS3_DISC.SFB` lub `PARAM.SFO`) i włącz „Odczytuj też podfoldery”.
- Obok zaszyfrowanego `.iso` umieść plik `.dkey` lub `.key` o tej samej nazwie. Licencję (`.rap`) gry `.pkg` także umieść obok.

## MSX2+ i MSX turbo R
Używają rdzenia openMSX. MSX2+ działa z darmowym C-BIOS, więc BIOS nie jest potrzebny. Dla turbo R umieść prawdziwe ROM-y systemowe (FS-A1GT) w `openmsx\share\systemroms` w folderze BIOS (dowolne nazwy plików). Bez nich uruchomi się MSX2+ z C-BIOS.

## Połączenie z internetem (DS, Dreamcast, PSP)
Włącz „Połącz z internetem (gra online)” w „Ustawieniach systemu”, aby korzystać ze starych funkcji online przez serwery prowadzone przez społeczność.
- Nintendo DS: łączy się z serwerem zastępującym Nintendo Wi-Fi Connection. Używa rdzenia melonDS DS.
- Dreamcast: używa DCNet, usługi internetowej dla Dreamcasta.
- PSP: tryb ad hoc działa przez serwer online (socom.cc). Inni gracze potrzebują tego samego ustawienia.
Działanie zależy od gry i serwera. Twój adres IP trafia do innych graczy i serwera. Gdy Zapora Windows zapyta, wybierz „Zezwól”.

## Systemy wymagające BIOS-u
Famicom Disk System, Mega-CD, PC Engine CD-ROM², Saturn, Neo Geo i inne wymagają plików BIOS. Nazwy plików – i to, czy każdy został znaleziony – są podane pod wbudowanym rdzeniem w „Ustawieniach systemu”. Umieść je pod tymi nazwami bezpośrednio w „Ustawienia gry” → „Zaawansowane” → „Folder BIOS” (domyślnie `bios` obok aplikacji; jest tworzony przy starcie aplikacji i otwiera się przyciskiem „Otwórz folder BIOS” w „Ustawieniach systemu”). Pliki, których rdzeń szuka w podfolderze (np. `Mupen64plus`), aplikacja kopiuje tam przy uruchomieniu gry, więc wszystko mieści się w jednym folderze.

# Uruchamianie gier
## Jak uruchomić
- Wybierz grę i naciśnij „▶ Uruchom”
- Kliknij grę dwukrotnie
- Wybierz grę i naciśnij `Enter`

## Zmiana sposobu uruchamiania
Kliknij grę prawym przyciskiem i wybierz „Uruchom we wbudowanym rdzeniu” albo „Uruchom w emulatorze (exe)”. Domyślny sposób ustawisz w „Ustawieniach systemu”.

## Ocenianie gier
Kliknij ☆ w kolumnie „Ocena”, aby dać grze od ★1 do ★3. Ponowne kliknięcie tej samej ★ usuwa ocenę. Możesz też kliknąć tytuł prawym przyciskiem → „Ocena”. Po wybraniu „Sortuj” → „Ocena” gry z największą liczbą ★ są na górze. Ocena zostaje także po zmianie nazwy.

## Czytelniejsza lista i tekst
Jeśli długie tytuły są ucinane, użyj przycisku „Kolumny” nad listą, aby ukryć „Wydawca”, „Ocena” i „Stan” i zostawić więcej miejsca na tytuły.

W „Ustawienia” → „Czcionka” możesz wybrać jedną z pięciu czcionek. Zmiana działa od razu. Znaki, których brakuje w czcionce, są wyświetlane inną.

## Argumenty emulatora
| Symbol | Zastępowany przez |
| `{rom}` | Pełna ścieżka ROM-u |
| `{romdir}` | Folder ROM-u |
| `{romname}` | Nazwa pliku ROM bez rozszerzenia |

# Sterowanie
## Domyślny układ klawiatury
Nazwy przycisków odpowiadają układowi Super Famicom (A po prawej, B na dole).

| Sterowanie | Klawisz |
| Krzyżak | `↑` `↓` `←` `→` |
| A / B | `X` / `Z` |
| X / Y | `S` / `A` |
| L / R | `Q` / `W` |
| L2 / R2 | `E` / `R` |
| Select / Start | `Prawy Shift` / `Enter` |

## Kontrolery
Podłączone kontrolery są wykrywane automatycznie i dostają standardowy układ: Xbox (XInput), zwykłe pady USB (DirectInput), Switch Pro Controller, DualSense i inne. Gracz 1 używa pierwszego podłączonego kontrolera, gracz 2 drugiego. Lewa gałka działa też jak krzyżak. Wibracje działają w grach, które je obsługują.

## Skróty
| Czynność | Klawisz | Kontroler |
| Menu | `F1` | Back+Start jednocześnie |
| Przewijanie (przytrzymaj) | `Tab` | |
| Przewijanie (wł./wył.) | `F8` | Back+R1 (RB) jednocześnie |
| Zwolnione tempo (wł./wył.) | `F9` | Back+L1 (LB) jednocześnie |
| Szybki zapis | `Alt+F2` | |
| Szybkie wczytanie | `Alt+F3` | |
| Slot − / + | `F6` / `F7` | |
| Zrzut ekranu | `F12` | |
| Pełny ekran wł./wył. | `F11` lub `Alt+Enter` | |
| Pauza | `P` | |
| Reset | `F10` × 2 | |
| Wyjście | `Esc` | |

> Wszystkie klawisze i przyciski zmienisz w „Ustawieniach gry”. W trybie pełnoekranowym `Esc` najpierw wraca do okna.

> Szybkość przewijania (2x, 3x, 4x lub maksymalna; na początku 2x) wybierzesz w ustawieniach gry. Możesz też przypisać nieużywany przycisk, aby przyspieszać tylko podczas przytrzymania. W trakcie przewijania dźwięk jest wyłączony, a w prawym górnym rogu widać znacznik. Wymagające systemy mogą nie osiągnąć wybranej szybkości. Nie używaj podczas gry online.

> Zwolnione tempo spowalnia grę. Szybkość (0.75x, 0.5x lub 0.25x; na początku 0.5x) wybierzesz w ustawieniach gry. Możesz też przypisać przycisk, aby spowalniać tylko podczas przytrzymania. W zwolnionym tempie dźwięk też jest wyłączony. Włączenie przewijania wyłącza zwolnione tempo i odwrotnie.

## Systemy komputerowe (klawiatura)
W systemach komputerowych, takich jak MSX, PC-8801, PC-9801, X68000 i X1, klawiatura trafia bezpośrednio do gry (do pisania w BASIC i gier sterowanych klawiaturą).

| Działanie | Klawisz |
| Menu | `F12` (na padzie Back+Start jednocześnie) |
| Pełny ekran | `F11` |

- Klawisze z Alt, np. szybki zapis (`Alt+F2`) i szybkie wczytanie (`Alt+F3`), nadal działają. Inne skróty są dostępne w menu. Pad nadal działa jako joystick.
- W systemach Amiga, X68000, PC-9801, FM TOWNS, Atari ST, Macintosh i MS-DOS kliknij ekran gry, aby używać myszy w grze. Otwórz menu klawiszem F12 lub przełącz się na inne okno, aby ją zwolnić.
- Dla gier na kilku dyskach utwórz plik `.m3u` z jedną nazwą pliku dysku w każdym wierszu i uruchom go; opcja „Zmień nośnik” w menu zmienia dysk.
- Umieść pliki BIOS (ROM) bezpośrednio w folderze BIOS pod nazwami podanymi w ustawieniach systemu. Podfoldery nie są potrzebne.
# Menu w grze
`F1` (lub Back+Start jednocześnie na padzie) otwiera menu i wstrzymuje grę. `↑` `↓` – wybór, `Enter` (A) – zatwierdzenie, `Esc` (B) – zamknięcie.

| Pozycja | Opis |
| Wróć do gry | Zamyka menu |
| Szybki zapis / szybkie wczytanie | W bieżącym slocie |
| Zmień slot | Przełącza sloty |
| Przewijanie | Zmienia się przy każdym wyborze: wył. → 2x → 3x → 4x → maksymalna. Działa do zamknięcia gry |
| Zwolnione tempo | Zmienia się przy każdym wyborze: wył. → 0.75x → 0.5x → 0.25x. Działa do zamknięcia gry |
| Zrzut ekranu | Zapisuje obraz gry jako PNG |
| Pełny ekran / okno | Przełącza tryb wyświetlania |
| Ustawienia gry… | Zmiana ustawień podczas gry; działa od razu |
| Reset | Uruchamia grę od nowa |
| Wyjdź do launchera | Kończy grę |

# Zapisy gry i szybkie zapisy
## Zapisy gry (bateria)
To, co zapiszesz w samej grze, jest zapisywane automatycznie (mniej więcej co 10 sekund i przy wyjściu) i wczytywane następnym razem.

## Szybkie zapisy
Zapisują dokładny moment gry. `Alt+F2` zapisuje, `Alt+F3` wczytuje, `F6` / `F7` zmieniają slot (domyślnie 10 slotów, 0–9).

## Lokalizacje
| Rodzaj | Domyślna lokalizacja |
| Zapisy gry | `saves\<system>` w folderze ustawień |
| Szybkie zapisy | `states\<system>` w folderze ustawień |
| Zrzuty ekranu | `screenshots\<system>` w folderze ustawień |

Folder ustawień to `data` obok pliku exe, więc cały folder można nosić na pendrivie USB (`%APPDATA%\JPEmuRenamer` tylko wtedy, gdy do folderu exe nie da się zapisywać). Lokalizacje zmienisz w „Ustawieniach gry”.
Można też przenosić ROM-y, DAT-y i BIOS spoza folderu exe: w „Ustawieniach” wybierz jako „Folder bazowy do przenoszenia” folder zawierający folder exe (np. ten, w którym trzymasz wszystko). Lokalizacje w jego wnętrzu są wtedy zapisywane względem exe, więc wszystko działa także po skopiowaniu całego folderu na pendrive, a wczytane już ROM-y nie są czytane ponownie.

# Ustawienia gry
Otworzysz je przyciskiem „Ustawienia gry” na karcie Graj, prawym kliknięciem na grze, z menu w grze lub z „Ustawień” aplikacji.

## Wszystkie, system i gra
Ustawienia nakładają się w kolejności „Wszystkie → System → Gra”. U góry wybierz poziom do edycji. Wyższy poziom może zastąpić wartość niższego. Zastąpione pozycje mają ●, a ↺ cofa zastąpienie. Przykład: okno dla wszystkiego, pełny ekran tylko dla jednej gry.

## Karta „Podstawowe”
| Kategoria | Opis |
| Kontroler i klawiatura | Sterowanie gracza 1. Kliknij pozycję i naciśnij przycisk lub klawisz (`Esc` anuluje, `Delete` czyści) |
| Miejsca zapisu | Foldery zapisów gry, szybkich zapisów i zrzutów ekranu |
| Obraz | Okno/pełny ekran, rozmiar okna (1x/2x/3x/dopasuj), proporcje |
| Dźwięk | Głośność, wyciszenie, urządzenie wyjściowe |

## Karta „Zaawansowane”
| Kategoria | Opis |
| Kontroler i klawiatura | Gracze 1–4, turbo i jego szybkość, martwa strefa gałek, skróty. Obsługiwane są kombinacje klawiszy (np. `Alt+Enter`) |
| Miejsca zapisu | Podfoldery (brak/dla systemu/dla gry), zapisy obok ROM-u, liczba slotów, folder BIOS |
| Obraz | Rozdzielczość i odświeżanie pełnego ekranu, skalowanie całkowite, filtrowanie, shadery (linie skanowania/CRT), V-Sync |
| Dźwięk | Częstotliwość próbkowania, tryb wyjścia (WASAPI współdzielony/wyłączny), opóźnienie, korekta synchronizacji |
| Opcje rdzenia | Własne opcje rdzenia (np. paleta NES, proporcje, podkręcanie). Pojawiają się po jednorazowym uruchomieniu gry w tym rdzeniu |

„Przywróć tę kartę” przywraca domyślne wartości karty na wybranym poziomie.

# Automatyczny podgląd
Na karcie „Graj” wybierz grę i chwilę poczekaj – w prawym górnym rogu zacznie się odtwarzać nagranie z gry. Wbudowany rdzeń działa bez dźwięku i sterowania i pokazuje demo po ekranie tytułowym. Wbudowany rdzeń systemu musi być zainstalowany.

| Pozycja | Domyślnie |
| Start | 0,3 s po wybraniu (nie podczas szybkiego przewijania) |
| Prędkość | 4x |
| Pominięcie początku | Pierwsze 10 sekund (logo itp.) |
| Zacznij od nowa po | 60 sekundach |
| Dźwięk / sterowanie | Brak (zapisy gry nie są zmieniane) |

Te wartości zmienisz – albo wyłączysz podgląd – w „Ustawienia” → „Automatyczny podgląd”.

## Okładka, ekran tytułowy i z gry
Przyciski pod telewizorem wybierają, co pokazuje: „Podgląd”, „Okładka”, „Tytuł” lub „Rozgrywka”. Wybór zostaje po zmianie systemu i ponownym uruchomieniu aplikacji.
Obrazy pochodzą z kolekcji miniatur libretro (libretro-thumbnails, tej samej, której używa RetroArch) i są wyszukiwane po CRC ROM-u. Aplikacja łączy się z internetem przy pierwszym wyświetleniu obrazu (pierwszy raz dla systemu trwa trochę dłużej) i zapisuje obrazy w `thumbnails` w folderze ustawień. Gry spoza kolekcji pokazują „Nie znaleziono obrazu”.

## Zrzuty
- Podczas podglądu przycisk „Zapisz ten ekran” w prawym dolnym rogu zapisuje ten moment jako zrzut
- Prawy klik na grze → „Utwórz zrzuty dla tego systemu…” uruchamia w tle każdy ROM systemu i zapisuje ekran w ustalonym momencie (domyślnie po 30 sekundach). Gry, które mają już zrzut, można pominąć
- Zrzuty są pokazywane przed startem podglądu i w grach, w których obraz się nie zmienia
- Są zapisywane jako `snapshots\<system>\<tytuł>.png` w folderze ustawień

> Uruchomienie gry podczas podglądu lub tworzenia zrzutów najpierw zatrzymuje podgląd.

# Pobieranie i aktualizacja rdzeni
Otwórz „Ustawienia” → „Pobierz / aktualizuj wbudowane rdzenie”.

- Lista pokazuje dla każdego rdzenia systemy, rozmiar i stan (niezainstalowany / aktualny / dostępna aktualizacja)
- Zaznacz rdzenie przyciskami „Rdzenie moich systemów”, „Niezainstalowane”, „Z aktualizacją” itp. i naciśnij „Pobierz”
- „Zaktualizuj wszystkie” aktualizuje wszystkie rdzenie z aktualizacją

> Rdzenie są pobierane z oficjalnej strony libretro. Rdzenia używanego przez uruchomioną grę nie można zaktualizować.

# Rozwiązywanie problemów
| Problem | Co sprawdzić |
| Nie uruchamia się / „nie mógł wczytać gry” | Jeśli system wymaga BIOS-u, sprawdź folder BIOS. Może pomóc inny rdzeń |
| „OpenGL jest niedostępny” | Rdzeń używa OpenGL (np. N64). Zaktualizuj sterownik karty graficznej lub wybierz inny rdzeń |
| Dźwięk trzeszczy lub się opóźnia | W „Ustawienia gry” → „Zaawansowane” → „Dźwięk” zwiększ opóźnienie lub włącz korektę synchronizacji |
| Obraz się przycina | Wyłącz V-Sync lub zamknij inne programy. Wymagające rdzenie, jak N64, potrzebują szybkiego komputera |
| Kontroler nie reaguje | Wykryte kontrolery są wymienione u góry „Ustawień gry”. Jeśli go brak, podłącz ponownie. Pierwszy kontroler to gracz 1 |
| Rozdzielczość się nie przywróciła | Wyjdź z gry lub naciśnij `Esc`, aby wrócić do okna |
| Pierwsze naciśnięcie jest ignorowane | Niektóre gry przez kilka sekund po starcie nie przyjmują sterowania. Poczekaj chwilę |
| Brak automatycznego podglądu | Sprawdź, czy wbudowany rdzeń systemu jest zainstalowany i czy podgląd jest włączony w „Ustawieniach”. Wstrzymuje się, gdy aplikacja jest w tle |
""";

    public const string Rename = """
# Jak działa zmiana nazw
Aplikacja oblicza CRC32 (odcisk zawartości) każdego ROM-u i porównuje go z plikiem DAT (listą tytułów i CRC32). Tylko pasujące pliki dostają poprawną nazwę z DAT – niezależnie od tego, jak nazywają się teraz.

> Przed zmianą nazw zawsze sprawdzasz listę, a „Cofnij” przywraca potem całą operację.

# Przygotowanie
## Plik DAT
Dla każdego systemu użyj jednego DAT: OfflineList (XML) lub format clrmamepro, np. No-Intro (XML lub tekst). DAT może zostać w swoim pliku ZIP. Obsługiwane są też stare pliki DAT w Shift-JIS.

## Konfiguracja systemu
Wybierz system po lewej i w „Ustawieniach systemu” ustaw poniższe pozycje.

| Pozycja | Opis |
| Plik DAT | Plik DAT |
| Foldery ROM | Foldery z ROM-ami (oddziel `;`) |
| Rozszerzenia | Odczytywane rozszerzenia (np. `.nes;.zip`) |
| Obsługa nagłówka | Czy nagłówki iNES/FDS wliczać do CRC32 (zwykle „Automatycznie”) |

Odczyt i porównanie zaczynają się automatycznie. Od drugiego razu niezmienione pliki są pomijane, więc idzie szybko.

# Karta „Zmiana nazw”
Przejdź na kartę „Zmiana nazw” u góry, aby zobaczyć tabelę.

| Kolumna | Opis |
| ✓ | Czy zmienić nazwę (zaznaczać można tylko wiersze „Do zmiany”) |
| Stan | Wynik porównania (patrz niżej) |
| Obecna nazwa pliku | Aktualna nazwa |
| → Nazwa w DAT | Nazwa po zmianie |
| CRC32 / rozmiar / format | Informacje o ROM-ie |

## Stany
| Stan | Znaczenie | Zmiana nazwy |
| Zgodny | CRC32 pasuje, nazwa jest już poprawna | Niepotrzebna |
| Do zmiany | CRC32 pasuje, ale nazwa jest inna | Tak |
| Duplikat | Plik dla tego tytułu już istnieje | Nie |
| Brak w DAT | Tego CRC32 nie ma w DAT | Nie |
| Brakuje | Jest w DAT, ale nie masz pliku | ― |

# Zmiana nazw krok po kroku
- Na karcie „Zmiana nazw” sprawdź wiersze „Do zmiany” (na początku wszystkie są zaznaczone)
- Odznacz te, których nazw nie chcesz zmieniać. Pole w nagłówku przełącza wszystkie
- Po prawej widać „Przed” i „Po” dla wybranego wiersza
- Naciśnij „Zmień nazwy” na dole i potwierdź przyciskiem „Tak”
- Pojawi się liczba plików, a lista odświeży się sama

> Zmieniane są tylko pliki, których CRC32 zgadza się z DAT. Plik jest pomijany, jeśli plik o nowej nazwie już istnieje.

## Nazwy ROM-ów w plikach ZIP
Gdy włączone jest „Ustawienia” → „Zmieniaj też nazwę ROM-u wewnątrz ZIP”, ROM w każdym ZIP-ie dostaje nową nazwę razem z ZIP-em.

## Znaki niedozwolone w Windows
`\` `/` `:` `*` `?` `"` `<` `>` `|` są zastępowane odpowiednikami o pełnej szerokości.

# Cofanie
„Cofnij” na dole karty „Zmiana nazw” przywraca w całości ostatnią operację. Naciśnij ponownie, aby przywrócić wcześniejszą (do 50 ostatnich).

> „Cofnij” zawsze dotyczy najnowszej operacji, niezależnie od systemu. Potwierdzenie pokazuje jej datę i liczbę plików.

# Przydatne funkcje
| Funkcja | Jak użyć |
| Posiadane / Wszystkie / Brakujące | Filtruje listę. „Brakujące” pokazuje gry, których jeszcze nie masz |
| Wyszukiwanie | Wpisz tekst w polu wyszukiwania, aby filtrować po tytule lub nazwie pliku. Hiragana i katakana są traktowane tak samo, a japońskie tytuły w kanji można też znaleźć po ich czytaniu w kanie |
| Porównaj ponownie | Użyj po dodaniu lub usunięciu ROM-ów |
| Ukrywanie rozszerzeń | „Ustawienia” → „Ukryj rozszerzenia plików (.zip itp.) na liście tytułów” |
| Odczyt podfolderów | „Ustawienia” → „Odczytuj też podfoldery” |
| Tylko nazwy z DAT | Dla automatów, gdzie zmiana nazw plików psuje działanie emulatorów. Włącz w „Ustawieniach systemu”, aby zachować nazwy plików i pokazywać na liście nazwy z DAT |

# Rozwiązywanie problemów
| Problem | Co sprawdzić |
| Nic nie pasuje | Sprawdź, czy DAT jest od właściwego systemu. Może pomóc zmiana „Obsługi nagłówka” na „Z nagłówkiem” lub „Bez nagłówka” |
| „Nie udało się odczytać pliku DAT” | Upewnij się, że to DAT OfflineList / No-Intro |
| „Duplikat” | Masz dwa lub więcej ROM-ów tego samego tytułu. Przenieś jeden do innego folderu |
| Pominięto z dopiskiem „(istnieje)” | Plik o nowej nazwie już istnieje. Zdecyduj, który zostawić, i uporządkuj ręcznie |
| Nazwa wewnątrz ZIP się nie zmieniła | Jeśli nazwa samego ZIP-a jest już poprawna, nazwa wewnętrzna zostaje bez zmian |
""";
}
