// JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
namespace JPEmuRenamer.Services;

// Handbuch（Deutsch）。書式は HelpContent を参照
internal static class HelpDe
{
    public const string Play = """
# Erste Schritte
JPEmu Renamer verwaltet die ROMs, die du selbst ausgelesen hast, und lässt dich sie sofort spielen – mit dem eingebauten Emulator (integrierter Core) oder mit deinem eigenen Emulator (exe).

## Von der Einrichtung zum Spiel
- Anfangs gibt es keine Systeme. Lege mit „+ System hinzufügen“ unten links ein System mit beliebigem Namen an (z. B. Famicom, NES)
- Wähle es aus und stelle in den „Systemeinstellungen“ seinen ROM-Ordner ein
- Wähle auf dem Reiter „Spielen“ ein Spiel
- Drücke „▶ Starten“. Ist der Core noch nicht installiert, wirst du gefragt, ob er heruntergeladen werden soll
- Mit `Esc` kehrst du zum Launcher zurück

> Verwende ROMs, die du aus deiner eigenen Software ausgelesen hast.

# Systemeinstellungen
Wähle links ein System und öffne oben rechts die „Systemeinstellungen“. Mit „+ System hinzufügen“ legst du weitere an. Eine Vorlage füllt Dateiendungen, Symbol und integrierten Core aus.

| Eintrag | Beschreibung |
| Systemname | Name in der Liste |
| Symbol | Symbol in der Systemliste (die Farbe folgt dem Design). Eigene Bilder (PNG/ICO/JPG) sind möglich |
| Arcade | Systeme mit „Dateinamen behalten, nur DAT-Namen anzeigen“ werden über den ZIP-Namen des ROM-Sets (z. B. sf2.zip) mit dem DAT abgeglichen. Fehlende Spiele zeigen nur Hauptsets, keine Klone (Regional- oder Revisionsfassungen) |
| Externe Emulatoren | PS Vita, Xbox und Xbox 360 laufen nicht mit integrierten Cores. Besorge dir selbst einen Emulator wie Vita3K, xemu oder Xenia und lege ihn als externe exe fest (eine Vorlage trägt die Argumente ein) |
| DAT-Datei | Spieleliste zum Umbenennen (OfflineList / No-Intro-Format). Zum reinen Spielen nicht nötig |
| ROM-Ordner | Ordner mit den ROMs. Mehrere mit `;` trennen |
| Dateiendungen | Zu lesende Endungen (z. B. `.nes;.zip`) |
| Standard-Startart | Integrierter Core oder Emulator |
| Integrierter Core | Core für dieses System. Mit „Herunterladen“ / „Aktualisieren“ holen |
| Emulator / Argumente | Für das Spielen mit einem externen Emulator |

## Spiele für RPG Maker 2000 / 2003
Lege den Ordner jedes Spiels (den mit `RPG_RT.ldb`) in einen ROM-Ordner und schalte „Einstellungen“ → „Auch Unterordner lesen“ ein. Die Liste zeigt die Ordnernamen. Gezippte Spiele gehen auch.
Für Spiele, die das RTP (Laufzeitpaket) nutzen, lege dessen Inhalt in `rtp\2000` oder `rtp\2003` im BIOS-Ordner. `RPG_RT.ldb` wird nie umbenannt oder als Datei, die nicht im DAT steht, verschoben.

## ScummVM, Doom und Quake
Lege den Ordner jedes Spiels in einen ROM-Ordner und schalte wie oben „Auch Unterordner lesen“ ein.
- ScummVM: Erstelle im Ordner des Spiels eine leere Datei namens `Spielname.scummvm`. Sie erscheint in der Liste, und der Core erkennt das Spiel.
- Doom: Verwende die `.wad`-Dateien. Zusatz-WADs gehören in denselben Ordner wie die Haupt-WAD (z. B. `doom2.wad`).
- Quake: Lass den Ordner `id1` mit `pak0.pak` unverändert und benenne ihn nicht um.

`.scummvm`- und `.pak`-Dateien werden nie komprimiert oder als Dateien, die nicht in der DAT stehen, verschoben.

## Wii U
Wii-U-Spiele laufen mit dem integrierten Core (Cemu). Nötig sind eine Grafik mit OpenGL 4.5 und ein leistungsstarker PC. Schnellspeichern geht nicht.
- Unterstützt werden `.wua`, `.wud`, `.wux`, `.iso` und `.rpx`. Bei `.rpx` lass den ganzen Spielordner (mit `code`, `content` und `meta`) unverändert und schalte „Auch Unterordner lesen“ ein.
- Verschlüsselte Spiele brauchen einen Schlüssel: Trage ihn in `Cemu\keys.txt` im BIOS-Ordner ein oder lege eine gleichnamige `.key`-Datei neben das Spiel.
- Für das eigenständige Cemu stelle die Standard-Startart auf die externe exe.

## PS3
PS3-Spiele laufen mit dem integrierten Core (RPCS3). Nötig sind eine Grafik mit OpenGL 4.5 und ein noch stärkerer PC als für Wii U. Schnellspeichern und automatische Vorschau gehen nicht.
- Die Systemsoftware `PS3UPDAT.PUP` ist erforderlich. Lade sie von der offiziellen PlayStation-Website und lege sie in den BIOS-Ordner. Sie wird beim ersten Start installiert, das dauert etwas.
- Unterstützt werden `.iso`, `.pkg` und Spielordner. Lass den ganzen Spielordner (mit `PS3_DISC.SFB` oder `PARAM.SFO`) unverändert und schalte „Auch Unterordner lesen“ ein.
- Lege bei verschlüsselten `.iso` eine gleichnamige `.dkey`- oder `.key`-Datei daneben. Auch die Lizenz (`.rap`) eines `.pkg`-Spiels gehört daneben.

## MSX2+ und MSX turbo R
Diese Systeme nutzen den Core openMSX. MSX2+ läuft mit dem freien C-BIOS, ein BIOS ist also nicht nötig. Für turbo R lege die echten System-ROMs (FS-A1GT) in `openmsx\share\systemroms` im BIOS-Ordner (Dateinamen beliebig). Ohne sie startet stattdessen das C-BIOS-MSX2+.

## Mit dem Internet verbinden (DS, Dreamcast, PSP)
Schalte in den „Systemeinstellungen“ „Mit dem Internet verbinden (Online-Spiel)“ ein, um alte Online-Funktionen über von der Community betriebene Server zu nutzen.
- Nintendo DS: verbindet sich mit einem Server, der die Nintendo Wi-Fi Connection ersetzt. Nutzt den Core melonDS DS.
- Dreamcast: nutzt DCNet, einen Internetdienst für Dreamcast.
- PSP: Ad-hoc-Spiel läuft über einen Online-Server (socom.cc). Mitspieler brauchen dieselbe Einstellung.
Ob es klappt, hängt von Spiel und Server ab. Deine IP-Adresse wird Mitspielern und dem Server mitgeteilt. Wenn die Windows-Firewall fragt, wähle „Zulassen“.

## Systeme, die ein BIOS brauchen
Famicom Disk System, Mega-CD, PC Engine CD-ROM², Saturn, Neo Geo und andere brauchen BIOS-Dateien. Die Dateinamen – und ob jede Datei gefunden wurde – stehen unter dem integrierten Core in den „Systemeinstellungen“. Lege sie mit genau diesen Namen direkt in „Spieleinstellungen“ → „Erweitert“ → „BIOS-Ordner“ (Standard: `bios` neben der App; wird beim Start angelegt und lässt sich in den „Systemeinstellungen“ über „BIOS-Ordner öffnen“ öffnen). Dateien, die ein Core in einem Unterordner (z. B. `Mupen64plus`) sucht, kopiert die App beim Start dorthin, sodass ein Ordner für alles reicht.

# Spiele starten
## So startest du
- Spiel wählen und „▶ Starten“ drücken
- Auf ein Spiel doppelklicken
- Spiel wählen und `Enter` drücken

## Startart wechseln
Klicke mit der rechten Maustaste auf ein Spiel und wähle „Mit integriertem Core starten“ oder „Mit Emulator (exe) starten“. Die Standard-Startart legst du in den „Systemeinstellungen“ fest.

## Spiele bewerten
Klicke in der Liste unter „Bewertung“ auf die ☆, um einem Spiel ★1 bis ★3 zu geben. Ein erneuter Klick auf denselben ★ entfernt die Bewertung. Du kannst auch einen Titel rechtsklicken → „Bewertung“. Mit „Sortieren“ → „Bewertung“ stehen die Spiele mit den meisten ★ oben. Die Bewertung bleibt auch nach dem Umbenennen erhalten.

## Liste und Text besser lesbar machen
Werden lange Titel abgeschnitten, kannst du über „Spalten“ oberhalb der Liste „Hersteller“, „Bewertung“ und „Status“ ausblenden, damit die Titel mehr Platz haben.

Unter „Einstellungen“ → „Schriftart“ stehen fünf Schriften zur Wahl. Die Änderung gilt sofort. Fehlende Zeichen werden in einer anderen Schrift angezeigt.

## Argumente für den Emulator
| Platzhalter | Wird ersetzt durch |
| `{rom}` | Vollständiger ROM-Pfad |
| `{romdir}` | Ordner des ROMs |
| `{romname}` | ROM-Dateiname ohne Endung |

# Steuerung
## Standardbelegung der Tastatur
Die Tastennamen folgen der Super-Famicom-Anordnung (A rechts, B unten).

| Bedienung | Taste |
| Steuerkreuz | `↑` `↓` `←` `→` |
| A / B | `X` / `Z` |
| X / Y | `S` / `A` |
| L / R | `Q` / `W` |
| L2 / R2 | `E` / `R` |
| Select / Start | `Rechte Umschalttaste` / `Enter` |

## Controller
Angeschlossene Controller werden automatisch erkannt und erhalten eine Standardbelegung: Xbox (XInput), allgemeine USB-Pads (DirectInput), Switch Pro Controller, DualSense und weitere. Spieler 1 nutzt den zuerst angeschlossenen Controller, Spieler 2 den zweiten. Der linke Stick funktioniert auch als Steuerkreuz. Vibration funktioniert in Spielen, die sie unterstützen.

## Tastenkürzel
| Aktion | Taste | Controller |
| Menü | `F1` | Back+Start gleichzeitig drücken |
| Vorspulen (halten) | `Tab` | |
| Vorspulen (ein/aus) | `F8` | Back+R1 (RB) gleichzeitig drücken |
| Zeitlupe (ein/aus) | `F9` | Back+L1 (LB) gleichzeitig drücken |
| Schnellspeichern | `Alt+F2` | |
| Schnellladen | `Alt+F3` | |
| Platz − / + | `F6` / `F7` | |
| Screenshot | `F12` | |
| Vollbild ein/aus | `F11` oder `Alt+Enter` | |
| Pause | `P` | |
| Zurücksetzen | `F10` × 2 | |
| Beenden | `Esc` | |

> Alle Tasten lassen sich in den „Spieleinstellungen“ ändern. Im Vollbild kehrt `Esc` zuerst zum Fenster zurück.

> Das Vorspul-Tempo (2x, 3x, 4x oder Maximum; anfangs 2x) stellst du in den „Spieleinstellungen“ ein. Du kannst auch eine ungenutzte Taste zuweisen, um nur beim Halten vorzuspulen. Beim Vorspulen ist der Ton aus, und oben rechts erscheint eine Anzeige. Anspruchsvolle Systeme erreichen das gewählte Tempo eventuell nicht. Nicht beim Online-Spiel verwenden.

> Die Zeitlupe verlangsamt das Spiel. Das Tempo (0.75x, 0.5x oder 0.25x; anfangs 0.5x) stellst du in den „Spieleinstellungen“ ein. Du kannst auch eine Taste zuweisen, um das Spiel nur beim Halten zu verlangsamen. Auch in der Zeitlupe ist der Ton aus. Vorspulen und Zeitlupe schalten sich gegenseitig aus.

## Computersysteme (Tastatur)
Bei Computersystemen wie MSX, PC-8801, PC-9801, X68000 und X1 geht die Tastatur direkt an das Spiel (für Eingaben in BASIC und für Spiele mit Tastatursteuerung).

| Aktion | Taste |
| Menü | `F12` (am Gamepad Back+Start gleichzeitig) |
| Vollbild umschalten | `F11` |

- Tasten mit Alt, etwa Schnellspeichern (`Alt+F2`) und Schnellladen (`Alt+F3`), funktionieren weiterhin. Andere Tastenkürzel findest du im Menü. Ein Gamepad funktioniert weiterhin als Joystick.
- Bei Amiga, X68000, PC-9801, FM TOWNS, Atari ST, Macintosh und MS-DOS klickst du auf das Spielbild, um die Maus im Spiel zu verwenden. Mit F12 (Menü) oder beim Wechsel zu einem anderen Fenster wird sie freigegeben.
- Für Spiele mit mehreren Disketten erstelle eine `.m3u`-Datei mit einem Dateinamen pro Zeile und starte sie; mit „Disk wechseln“ im Menü wechselst du die Diskette.
- Lege BIOS-Dateien (ROM) mit den in den Systemeinstellungen angezeigten Namen direkt in den BIOS-Ordner. Unterordner sind nicht nötig.
# Spielmenü
`F1` (oder Back+Start gleichzeitig am Gamepad) öffnet das Menü und pausiert das Spiel. Mit `↑` `↓` wählen, mit `Enter` (A) bestätigen, mit `Esc` (B) schließen.

| Eintrag | Beschreibung |
| Weiterspielen | Schließt das Menü |
| Schnellspeichern / Schnellladen | Im aktuellen Platz |
| Platz wechseln | Wechselt den Speicherplatz |
| Vorspulen | Wechselt bei jeder Auswahl: aus → 2x → 3x → 4x → Maximum. Gilt, bis du das Spiel schließt |
| Zeitlupe | Wechselt bei jeder Auswahl: aus → 0.75x → 0.5x → 0.25x. Gilt, bis du das Spiel schließt |
| Screenshot | Speichert das Spielbild als PNG |
| Vollbild / Fenster | Wechselt die Anzeige |
| Spieleinstellungen… | Einstellungen während des Spiels ändern; wirken sofort |
| Zurücksetzen | Startet das Spiel neu |
| Zum Launcher zurück | Beendet das Spiel |

# Spielstände und Schnellspeicherstände
## Spielstände (Batterie)
Was du im Spiel speicherst, wird automatisch gesichert (etwa alle 10 Sekunden und beim Beenden) und beim nächsten Mal geladen.

## Schnellspeicherstände
Sichern genau den aktuellen Moment. `Alt+F2` sichert, `Alt+F3` lädt, `F6` / `F7` wechseln den Platz (standardmäßig 10 Plätze, 0–9).

## Speicherorte
| Art | Standardort |
| Spielstände | `saves\<System>` im Einstellungsordner |
| Schnellspeicherstände | `states\<System>` im Einstellungsordner |
| Screenshots | `screenshots\<System>` im Einstellungsordner |

Der Einstellungsordner ist `data` neben der exe, sodass du den ganzen Ordner auf einem USB-Stick mitnehmen kannst (`%APPDATA%\JPEmuRenamer` nur, wenn der Ordner der exe nicht beschreibbar ist). Die Orte lassen sich in den „Spieleinstellungen“ ändern.
Auch ROMs, DATs und BIOS außerhalb des Ordners der exe lassen sich mitnehmen: Wähle in den „Einstellungen“ unter „Basisordner für die Mitnahme“ einen Ordner, der den Ordner der exe enthält (z. B. den, in dem alles liegt). Orte darin werden dann relativ zur exe gespeichert. So funktioniert alles weiter, wenn du den ganzen Ordner auf einen USB-Stick kopierst, und bereits eingelesene ROMs werden nicht neu eingelesen.

# Spieleinstellungen
Öffne sie über den Knopf „Spieleinstellungen“ auf dem Reiter Spielen, per Rechtsklick auf ein Spiel, über das Spielmenü oder über die „Einstellungen“ der App.

## Alle, System und Spiel
Einstellungen werden in der Reihenfolge „Alle → System → Spiel“ übereinandergelegt. Wähle oben die Ebene, die du ändern willst. Eine höhere Ebene kann den Wert der niedrigeren ersetzen. Ersetzte Einträge zeigen ●, und ↺ hebt das auf. Beispiel: Fenster für alles, Vollbild nur für ein Spiel.

## Reiter „Grundlagen“
| Bereich | Beschreibung |
| Controller & Tastatur | Steuerung von Spieler 1. Eintrag anklicken, dann eine Taste drücken (`Esc` bricht ab, `Entf` löscht) |
| Speicherorte | Ordner für Spielstände, Schnellspeicherstände und Screenshots |
| Video | Fenster/Vollbild, Fenstergröße (1x/2x/3x/anpassen), Seitenverhältnis |
| Audio | Lautstärke, stumm, Ausgabegerät |

## Reiter „Erweitert“
| Bereich | Beschreibung |
| Controller & Tastatur | Spieler 1–4, Turbo und Tempo, Stick-Totzone, Tastenkürzel. Tastenkombinationen (z. B. `Alt+Enter`) sind möglich |
| Speicherorte | Unterordner (keine/pro System/pro Spiel), Spielstände neben dem ROM, Anzahl der Plätze, BIOS-Ordner |
| Video | Vollbild-Auflösung und Bildwiederholrate, ganzzahlige Skalierung, Filterung, Shader (Scanlines/CRT), V-Sync |
| Audio | Abtastrate, Ausgabemodus (WASAPI geteilt/exklusiv), Latenz, Audio-Synchronkorrektur |
| Core-Optionen | Eigene Optionen des Cores (z. B. NES-Palette, Seitenverhältnis, Übertaktung). Erscheinen, nachdem einmal ein Spiel mit diesem Core gestartet wurde |

„Diesen Reiter zurücksetzen“ stellt den Reiter für die gewählte Ebene auf die Standardwerte zurück.

# Automatische Vorschau
Wähle auf dem Reiter „Spielen“ ein Spiel und warte kurz – oben rechts beginnen Spielszenen zu laufen. Der integrierte Core läuft ohne Ton und Eingabe und zeigt die Demo nach dem Titelbild. Dafür muss der integrierte Core des Systems installiert sein.

| Eintrag | Standard |
| Start | 0,3 Sekunden nach der Auswahl (nicht beim schnellen Blättern) |
| Tempo | 4x |
| Anfang überspringen | Die ersten 10 Sekunden (Logos usw.) |
| Neu starten nach | 60 Sekunden |
| Ton / Eingabe | Keine (Spielstände werden nicht verändert) |

Diese Werte änderst du – oder schaltest die Vorschau aus – unter „Einstellungen“ → „Automatische Vorschau“.

## Cover, Titel- und Spielbilder
Die Tasten unter dem Fernseher legen fest, was er zeigt: „Vorschau“, „Cover“, „Titel“ oder „Spielszene“. Die Wahl bleibt erhalten, wenn du das System wechselst oder die App neu startest.
Die Bilder stammen aus der libretro-Bildersammlung (libretro-thumbnails, dieselbe wie bei RetroArch) und werden über die CRC des ROMs gesucht. Beim ersten Anzeigen eines Bildes geht die App online (beim ersten Mal für ein System dauert es etwas länger) und speichert die Bilder in `thumbnails` im Einstellungsordner. Spiele, die nicht in der Sammlung sind, zeigen „Kein Bild gefunden“.

## Schnappschüsse
- Während einer Vorschau speichert „Bild speichern“ unten rechts diesen Moment als Schnappschuss
- Rechtsklick auf ein Spiel → „Schnappschüsse für dieses System erstellen…“ startet jedes ROM des Systems im Hintergrund und speichert das Bild zu einem festen Zeitpunkt (standardmäßig 30 Sekunden). Spiele mit vorhandenem Schnappschuss lassen sich überspringen
- Schnappschüsse werden gezeigt, bevor die Vorschau startet, und bei Spielen mit stehendem Bild
- Sie werden als `snapshots\<System>\<Titel>.png` im Einstellungsordner gespeichert

> Wenn du während einer Vorschau oder beim Erstellen von Schnappschüssen ein Spiel startest, wird die Vorschau zuerst angehalten.

# Cores herunterladen und aktualisieren
Öffne „Einstellungen“ → „Integrierte Cores laden / aktualisieren“.

- Die Liste zeigt für jeden Core die Systeme, die Größe und den Status (nicht installiert / aktuell / Update verfügbar)
- Wähle Cores über „Cores meiner Systeme“, „Nicht installiert“, „Mit Update“ usw. und drücke „Herunterladen“
- „Alle aktualisieren“ aktualisiert alle Cores mit Update

> Cores werden von der offiziellen libretro-Seite geladen. Ein Core, den ein laufendes Spiel nutzt, kann nicht aktualisiert werden.

# Fehlerbehebung
| Problem | Was prüfen |
| Startet nicht / „konnte das Spiel nicht laden“ | Wenn das System ein BIOS braucht, den BIOS-Ordner prüfen. Ein anderer Core kann helfen |
| „OpenGL ist nicht verfügbar“ | Der Core nutzt OpenGL (z. B. N64). Grafiktreiber aktualisieren oder anderen Core wählen |
| Ton knackt oder hinkt hinterher | In „Spieleinstellungen“ → „Erweitert“ → „Audio“ die Latenz erhöhen oder die Audio-Synchronkorrektur einschalten |
| Ruckeln | V-Sync ausschalten oder andere Apps schließen. Anspruchsvolle Cores wie N64 brauchen einen schnellen PC |
| Controller reagiert nicht | Erkannte Controller stehen oben in den „Spieleinstellungen“. Fehlt er, neu anschließen. Der erste Controller ist Spieler 1 |
| Auflösung bleibt verändert | Spiel beenden oder `Esc` drücken, um zum Fenster zurückzukehren |
| Erster Tastendruck wird ignoriert | Manche Spiele nehmen nach dem Start einige Sekunden lang keine Eingaben an. Kurz warten |
| Keine automatische Vorschau | Prüfen, ob der integrierte Core des Systems installiert und die Vorschau in den „Einstellungen“ eingeschaltet ist. Sie pausiert, solange die App im Hintergrund ist |
""";

    public const string Rename = """
# So funktioniert das Umbenennen
Die App berechnet die CRC32 (einen Fingerabdruck des Inhalts) jedes ROMs und vergleicht sie mit der DAT-Datei (einer Liste von Titeln und CRC32). Nur passende Dateien werden in den korrekten Namen aus dem DAT umbenannt – egal, wie sie gerade heißen.

> Du prüfst die Liste immer vor dem Umbenennen, und „Rückgängig“ macht einen ganzen Durchgang wieder rückgängig.

# Vorbereitung
## DAT-Datei besorgen
Verwende für jedes System ein DAT: OfflineList (XML) oder clrmamepro-Format wie No-Intro (XML oder Text). Ein DAT kann auch in seiner ZIP-Datei bleiben. Auch alte DATs in Shift-JIS werden unterstützt.

## System einrichten
Wähle links das System und stelle in den „Systemeinstellungen“ Folgendes ein.

| Eintrag | Beschreibung |
| DAT-Datei | Die DAT-Datei |
| ROM-Ordner | Ordner mit den ROMs (mit `;` trennen) |
| Dateiendungen | Zu lesende Endungen (z. B. `.nes;.zip`) |
| Header-Behandlung | Ob iNES/FDS-Header in die CRC32 eingehen (meist „Automatisch“) |

Lesen und Abgleichen beginnen automatisch. Ab dem zweiten Mal werden unveränderte Dateien übersprungen, daher geht es schnell.

# Der Reiter „Umbenennen“
Wechsle oben auf den Reiter „Umbenennen“, um die Tabelle zu sehen.

| Spalte | Beschreibung |
| ✓ | Ob umbenannt wird (nur Zeilen „Umbenennen“ sind wählbar) |
| Status | Ergebnis des Abgleichs (siehe unten) |
| Aktueller Dateiname | Der jetzige Name |
| → Name im DAT | Der Name nach dem Umbenennen |
| CRC32 / Größe / Format | ROM-Informationen |

## Status
| Status | Bedeutung | Wird umbenannt |
| Korrekt | CRC32 passt, Name ist schon richtig | Nicht nötig |
| Umbenennen | CRC32 passt, Name ist anders | Ja |
| Doppelt | Für denselben Titel gibt es schon eine Datei | Nein |
| Nicht im DAT | Die CRC32 steht nicht im DAT | Nein |
| Fehlend | Im DAT, aber die Datei fehlt dir | ― |

# Umbenennen Schritt für Schritt
- Prüfe auf dem Reiter „Umbenennen“ die Zeilen „Umbenennen“ (anfangs sind alle angehakt)
- Entferne den Haken bei denen, die nicht umbenannt werden sollen. Das Kästchen in der Kopfzeile schaltet alle um
- Rechts erscheinen „Vorher“ und „Nachher“ der gewählten Zeile
- Drücke unten „Umbenennen“ und bestätige mit „Ja“
- Die Anzahl wird angezeigt und die Liste aktualisiert sich selbst

> Es werden nur Dateien geändert, deren CRC32 mit dem DAT übereinstimmt. Eine Datei wird übersprungen, wenn es den neuen Namen schon gibt.

## ROM-Namen in ZIP-Dateien
Ist „Einstellungen“ → „Auch das ROM in ZIP-Dateien umbenennen“ eingeschaltet, wird das ROM in jedem ZIP zusammen mit dem ZIP umbenannt.

## Zeichen, die Windows nicht erlaubt
`\` `/` `:` `*` `?` `"` `<` `>` `|` werden durch Zeichen voller Breite ersetzt.

# Rückgängig
„Rückgängig“ unten auf dem Reiter „Umbenennen“ macht den letzten Durchgang vollständig rückgängig. Nochmals drücken macht den davor rückgängig (bis zu den letzten 50).

> „Rückgängig“ betrifft immer den neuesten Durchgang, unabhängig vom System. Die Rückfrage zeigt Datum und Anzahl der Dateien.

# Nützliche Funktionen
| Funktion | So geht's |
| Vorhanden / Alle / Fehlend | Filtert die Liste. „Fehlend“ zeigt Spiele, die du noch nicht hast |
| Suche | In das Suchfeld tippen, um nach Titel oder Dateiname zu filtern. Hiragana und Katakana werden gleich behandelt; japanische Titel in Kanji lassen sich auch über ihre Lesung in Kana finden |
| Neu abgleichen | Nach dem Hinzufügen oder Entfernen von ROMs verwenden |
| Dateiendungen ausblenden | „Einstellungen“ → „Dateiendungen (.zip usw.) in der Titelliste ausblenden“ |
| Unterordner lesen | „Einstellungen“ → „Auch Unterordner lesen“ |
| Nur DAT-Namen anzeigen | Für Arcade, wo umbenannte Dateien Emulatoren stören. In den „Systemeinstellungen“ einschalten, um die Dateinamen zu behalten und in der Liste die DAT-Namen zu zeigen |

# Fehlerbehebung
| Problem | Was prüfen |
| Nichts passt | Prüfen, ob das DAT zum richtigen System gehört. „Header-Behandlung“ auf „Mit Header“ oder „Ohne Header“ zu stellen kann helfen |
| „Die DAT-Datei konnte nicht gelesen werden“ | Sicherstellen, dass es ein OfflineList / No-Intro-DAT ist |
| „Doppelt“ | Du hast zwei oder mehr ROMs desselben Titels. Eins in einen anderen Ordner verschieben |
| Mit „(existiert)“ übersprungen | Eine Datei mit dem neuen Namen gibt es schon. Entscheiden, welche bleibt, und von Hand aufräumen |
| Name im ZIP hat sich nicht geändert | Ist der ZIP-Name schon richtig, bleibt der innere Name unverändert |
""";
}
