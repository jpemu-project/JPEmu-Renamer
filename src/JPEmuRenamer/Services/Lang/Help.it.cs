// JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
namespace JPEmuRenamer.Services;

// Manuale（Italiano）。書式は HelpContent を参照
internal static class HelpIt
{
    public const string Play = """
# Per iniziare
JPEmu Renamer gestisce le ROM che hai estratto tu stesso e ti permette di giocarle subito, con l'emulatore integrato (core integrato) o con un emulatore tuo (exe).

## Dalla configurazione al gioco
- All'inizio non ci sono sistemi. Usa "+ Aggiungi sistema" in basso a sinistra per crearne uno con il nome che preferisci (es. Famicom, NES)
- Selezionalo e imposta la sua cartella ROM in "Impostazioni sistema"
- Nella scheda "Gioca", scegli un gioco
- Premi "▶ Avvia". Se il core non è ancora installato, ti viene chiesto se scaricarlo
- Premi `Esc` per tornare al launcher

> Usa ROM estratte da software che possiedi.

# Impostazioni sistema
Scegli un sistema a sinistra e apri "Impostazioni sistema" in alto a destra. Aggiungi sistemi con "+ Aggiungi sistema". Scegliendo un modello vengono compilati estensioni, icona e core integrato.

| Voce | Descrizione |
| Nome del sistema | Nome mostrato nell'elenco |
| Icona | Icona nell'elenco dei sistemi (il colore segue il tema). Sono supportate immagini personalizzate (PNG/ICO/JPG) |
| Arcade | I sistemi con «Mantieni i nomi file» vengono confrontati con il DAT tramite il nome dello ZIP del set (es. sf2.zip). Tra i giochi mancanti compaiono solo i set principali, non i cloni (versioni regionali o riviste) |
| Emulatori esterni | PS Vita, Xbox e Xbox 360 non funzionano con i core integrati. Procurati un emulatore come Vita3K, xemu o Xenia e impostalo come exe esterno (il modello compila gli argomenti) |
| File DAT | Elenco dei giochi usato per rinominare (formato OfflineList / No-Intro). Facoltativo se vuoi solo giocare |
| Cartelle ROM | Cartelle che contengono le ROM. Separale con `;` |
| Estensioni | Estensioni da leggere (es. `.nes;.zip`) |
| Metodo di avvio predefinito | Core integrato o emulatore |
| Core integrato | Core usato per questo sistema. Ottienilo con "Scarica" / "Aggiorna" |
| Emulatore / argomenti | Usati per giocare con un emulatore esterno |

## Giochi di RPG Maker 2000 / 2003
Metti la cartella di ogni gioco (quella con `RPG_RT.ldb`) dentro una cartella delle ROM e attiva "Impostazioni" → "Leggi anche le sottocartelle". L'elenco mostra i nomi delle cartelle. Funzionano anche i giochi compressi in ZIP.
Per i giochi che usano l'RTP (pacchetto di runtime), metti il suo contenuto in `rtp\2000` o `rtp\2003` nella cartella BIOS. `RPG_RT.ldb` non viene mai rinominato né spostato come file non presente nel DAT.

## ScummVM, Doom e Quake
Metti la cartella di ogni gioco dentro una cartella delle ROM e attiva "Leggi anche le sottocartelle", come sopra.
- ScummVM: crea un file vuoto chiamato `nome del gioco.scummvm` nella cartella del gioco. Questo file appare nell'elenco e il core riconosce il gioco.
- Doom: usa i file `.wad`. Metti i WAD aggiuntivi nella stessa cartella del WAD principale (ad esempio `doom2.wad`).
- Quake: lascia la cartella `id1` con `pak0.pak` così com'è, senza rinominarla.

I file `.scummvm` e `.pak` non vengono mai compressi né spostati come file assenti dal DAT.

## Wii U
I giochi Wii U funzionano con il core integrato (Cemu). Servono una grafica con OpenGL 4.5 e un PC potente. Il salvataggio rapido non è disponibile.
- File supportati: `.wua`, `.wud`, `.wux`, `.iso` e `.rpx`. Per `.rpx`, lascia intera la cartella del gioco (con `code`, `content` e `meta`) e attiva "Leggi anche le sottocartelle".
- I giochi cifrati richiedono una chiave: scrivila in `Cemu\keys.txt` nella cartella BIOS, oppure metti un file `.key` con lo stesso nome accanto al gioco.
- Per usare Cemu stesso, imposta il metodo di avvio predefinito sull'exe esterno.

## PS3
I giochi PS3 funzionano con il core integrato (RPCS3). Servono una grafica con OpenGL 4.5 e un PC ancora più potente che per Wii U. Salvataggio rapido e anteprima automatica non sono disponibili.
- Serve il software di sistema `PS3UPDAT.PUP`. Scaricalo dal sito ufficiale PlayStation e mettilo nella cartella BIOS. Viene installato al primo avvio, che richiede tempo.
- Sono supportati `.iso`, `.pkg` e cartelle di gioco. Lascia intera la cartella (quella con `PS3_DISC.SFB` o `PARAM.SFO`) e attiva "Leggi anche le sottocartelle".
- Per un `.iso` cifrato, metti accanto un file `.dkey` o `.key` con lo stesso nome. Anche la licenza (`.rap`) di un gioco `.pkg` va messa accanto.

## MSX2+ e MSX turbo R
Usano il core openMSX. L'MSX2+ funziona con il C-BIOS gratuito, quindi non serve un BIOS. Per il turbo R, metti le ROM di sistema vere (FS-A1GT) in `openmsx\share\systemroms` nella cartella BIOS (nomi file liberi). Senza, si avvia l'MSX2+ con C-BIOS.

## Connettersi a internet (DS, Dreamcast, PSP)
Attiva "Connetti a internet (gioco online)" in "Impostazioni sistema" per usare vecchie funzioni online tramite server gestiti dalla community.
- Nintendo DS: si connette a un server che sostituisce la Nintendo Wi-Fi Connection. Usa il core melonDS DS.
- Dreamcast: usa DCNet, un servizio internet per Dreamcast.
- PSP: il gioco ad hoc passa da un server online (socom.cc). Gli altri giocatori devono avere la stessa impostazione.
Il funzionamento dipende dal gioco e dal server. Il tuo indirizzo IP viene condiviso con gli altri giocatori e il server. Se Windows Firewall lo chiede, scegli "Consenti".

## Sistemi che richiedono un BIOS
Famicom Disk System, Mega-CD, PC Engine CD-ROM², Saturn, Neo Geo e altri richiedono file BIOS. I nomi dei file, e se ognuno è stato trovato, sono indicati sotto il core integrato in "Impostazioni sistema". Mettili, con quei nomi, direttamente in "Impostazioni di gioco" → "Avanzate" → "Cartella BIOS" (predefinita: `bios` accanto all'app; viene creata all'avvio e si apre con "Apri cartella BIOS" in "Impostazioni sistema"). I file che un core cerca in una sottocartella (come `Mupen64plus`) vengono copiati lì dall'app all'avvio del gioco, quindi basta una sola cartella.

# Avviare un gioco
## Come avviare
- Seleziona un gioco e premi "▶ Avvia"
- Fai doppio clic su un gioco
- Seleziona un gioco e premi `Invio`

## Cambiare metodo di avvio
Fai clic destro su un gioco per scegliere "Avvia con il core integrato" o "Avvia con l'emulatore". Il metodo predefinito si imposta in "Impostazioni sistema".

## Votare i giochi
Fai clic sulle ☆ della colonna «Voto» per dare a un gioco da ★1 a ★3. Fai di nuovo clic sulla stessa ★ per toglierlo. Puoi anche fare clic destro su un titolo → «Voto». Con «Ordina» → «Voto», i giochi con più ★ vengono mostrati per primi. Il voto resta anche dopo la rinomina.

## Rendere più leggibili elenco e testo
Se i titoli lunghi vengono tagliati, usa «Colonne» sopra l'elenco per nascondere «Editore», «Voto» e «Stato» e dare più spazio ai titoli.

In «Impostazioni» → «Carattere» puoi scegliere tra cinque caratteri. La modifica è immediata. I simboli mancanti vengono mostrati con un altro carattere.

## Argomenti dell'emulatore
| Segnaposto | Sostituito con |
| `{rom}` | Percorso completo della ROM |
| `{romdir}` | Cartella della ROM |
| `{romname}` | Nome del file ROM senza estensione |

# Comandi
## Disposizione predefinita della tastiera
I nomi dei pulsanti seguono la disposizione del Super Famicom (A a destra, B in basso).

| Comando | Tasto |
| Croce direzionale | `↑` `↓` `←` `→` |
| A / B | `X` / `Z` |
| X / Y | `S` / `A` |
| L / R | `Q` / `W` |
| L2 / R2 | `E` / `R` |
| Select / Start | `Maiusc destro` / `Invio` |

## Controller
I controller collegati vengono rilevati automaticamente e ricevono una disposizione standard: Xbox (XInput), USB generici (DirectInput), controller Switch Pro, DualSense e altri. Il giocatore 1 usa il primo controller collegato, il giocatore 2 il secondo. Anche la levetta sinistra funziona come croce direzionale. La vibrazione funziona nei giochi che la supportano.

## Scorciatoie
| Azione | Tasto | Controller |
| Menu | `F1` | Back+Start insieme |
| Avanti veloce (tenere premuto) | `Tab` | |
| Avanti veloce (attiva/disattiva) | `F8` | Back+R1 (RB) insieme |
| Rallentatore (attiva/disattiva) | `F9` | Back+L1 (LB) insieme |
| Salvataggio rapido | `Alt+F2` | |
| Caricamento rapido | `Alt+F3` | |
| Slot − / + | `F6` / `F7` | |
| Screenshot | `F12` | |
| Attiva/disattiva schermo intero | `F11` o `Alt+Invio` | |
| Pausa | `P` | |
| Reset | `F10` × 2 | |
| Esci | `Esc` | |

> Tutti i tasti e i pulsanti si cambiano in "Impostazioni di gioco". A schermo intero, `Esc` torna prima alla finestra.

> La velocità dell'avanti veloce (2x, 3x, 4x o massima; all'inizio 2x) si sceglie nelle impostazioni di gioco. Puoi anche assegnare un pulsante inutilizzato per accelerare solo mentre lo tieni premuto. Durante l'avanti veloce l'audio è disattivato e in alto a destra appare un'indicazione. I sistemi più pesanti potrebbero non raggiungere la velocità scelta. Non usarlo durante il gioco online.

> Il rallentatore fa procedere il gioco più lentamente. La velocità (0.75x, 0.5x o 0.25x; all'inizio 0.5x) si sceglie nelle impostazioni di gioco. Puoi anche assegnare un pulsante per rallentare solo mentre lo tieni premuto. Anche con il rallentatore l'audio è disattivato. Attivando l'avanti veloce si disattiva il rallentatore, e viceversa.

## Sistemi computer (tastiera)
Sui sistemi computer come MSX, PC-8801, PC-9801, X68000 e X1, la tastiera va direttamente al gioco (per scrivere in BASIC e per i giochi controllati da tastiera).

| Azione | Tasto |
| Menu | `F12` (Back+Start insieme sul controller) |
| Schermo intero | `F11` |

- I tasti combinati con Alt, come il salvataggio rapido (`Alt+F2`) e il caricamento rapido (`Alt+F3`), funzionano ancora. Usa il menu per le altre scorciatoie. Il controller funziona ancora come joystick.
- Su Amiga, X68000, PC-9801, FM TOWNS, Atari ST, Macintosh e MS-DOS, fai clic sullo schermo di gioco per usare il mouse nel gioco. Apri il menu con F12 o passa a un'altra finestra per rilasciarlo.
- Per i giochi con più dischi, crea un file `.m3u` con un nome di file disco per riga e avvialo; "Cambia disco" nel menu cambia disco.
- Metti i file BIOS (ROM) direttamente nella cartella BIOS con i nomi indicati nelle impostazioni del sistema. Non servono sottocartelle.
# Menu di gioco
`F1` (o Back+Start insieme sul controller) apre il menu e mette in pausa il gioco. Usa `↑` `↓` per scegliere, `Invio` (A) per confermare ed `Esc` (B) per chiudere.

| Voce | Descrizione |
| Riprendi | Chiude il menu |
| Salvataggio rapido / caricamento rapido | Nello slot attuale |
| Cambia slot | Passa da uno slot all'altro |
| Avanti veloce | Cambia a ogni pressione: no → 2x → 3x → 4x → massima. Resta attivo finché chiudi il gioco |
| Rallentatore | Cambia a ogni pressione: no → 0.75x → 0.5x → 0.25x. Resta attivo finché chiudi il gioco |
| Screenshot | Salva la schermata del gioco in PNG |
| Schermo intero / finestra | Cambia la visualizzazione |
| Impostazioni di gioco… | Cambia le impostazioni mentre giochi; si applicano subito |
| Reset | Riavvia il gioco |
| Esci al launcher | Termina il gioco |

# Salvataggi e salvataggi rapidi
## Salvataggi (batteria)
I salvataggi fatti nel gioco vengono memorizzati automaticamente (circa ogni 10 secondi e all'uscita) e caricati la volta successiva.

## Salvataggi rapidi
Salvano l'istante esatto del gioco. `Alt+F2` salva, `Alt+F3` carica, `F6` / `F7` cambiano slot (10 slot, da 0 a 9, per impostazione predefinita).

## Percorsi
| Tipo | Percorso predefinito |
| Salvataggi | `saves\<sistema>` nella cartella delle impostazioni |
| Salvataggi rapidi | `states\<sistema>` nella cartella delle impostazioni |
| Screenshot | `screenshots\<sistema>` nella cartella delle impostazioni |

La cartella delle impostazioni è `data` accanto all'exe, così puoi portare l'intera cartella su una chiavetta USB (`%APPDATA%\JPEmuRenamer` solo se la cartella dell'exe non è scrivibile). I percorsi si cambiano in "Impostazioni di gioco".
Puoi portare con te anche ROM, DAT e BIOS che si trovano fuori dalla cartella dell'exe: in "Impostazioni" scegli come "Cartella base portatile" una cartella che contiene quella dell'exe (ad esempio quella in cui tieni tutto). Le posizioni al suo interno vengono salvate in modo relativo all'exe, così tutto funziona anche dopo aver copiato l'intera cartella su una chiavetta USB, e le ROM già lette non vengono rilette.

# Impostazioni di gioco
Puoi aprirle dal pulsante "Impostazioni di gioco" della scheda Gioca, dal clic destro su un gioco, dal menu di gioco o dalle "Impostazioni" dell'app.

## Tutti, sistema e gioco
Le impostazioni si sovrappongono nell'ordine "Tutti → Sistema → Gioco". Scegli in alto il livello da modificare. Un livello superiore può sostituire il valore di quello inferiore. Le voci sostituite mostrano ●, e ↺ annulla la sostituzione. Ad esempio: finestra per tutto, schermo intero per un solo gioco.

## Scheda Base
| Categoria | Descrizione |
| Controller e tastiera | Comandi del giocatore 1. Fai clic su una voce, poi premi un pulsante o un tasto (`Esc` annulla, `Canc` cancella) |
| Percorsi di salvataggio | Cartelle di salvataggi, salvataggi rapidi e screenshot |
| Video | Finestra/schermo intero, dimensione della finestra (1x/2x/3x/adatta), proporzioni |
| Audio | Volume, muto, dispositivo di uscita |

## Scheda Avanzate
| Categoria | Descrizione |
| Controller e tastiera | Giocatori 1–4, turbo e sua velocità, zona morta delle levette, scorciatoie. Sono supportate combinazioni di tasti (es. `Alt+Invio`) |
| Percorsi di salvataggio | Sottocartelle (nessuna/per sistema/per gioco), salvataggi accanto alla ROM, numero di slot, cartella BIOS |
| Video | Risoluzione e frequenza a schermo intero, scala intera, filtro, shader (linee di scansione/CRT), V-Sync |
| Audio | Frequenza di campionamento, modalità di uscita (WASAPI condiviso/esclusivo), latenza, correzione sincronia audio |
| Opzioni del core | Opzioni del core (es. palette NES, proporzioni, overclock). Compaiono dopo aver avviato una volta un gioco con quel core |

"Ripristina questa scheda" riporta la scheda ai valori predefiniti per il livello selezionato.

# Anteprima automatica
Nella scheda "Gioca", seleziona un gioco e aspetta un attimo: in alto a destra parte un filmato del gioco. Il core integrato gira senza audio né comandi e mostra la demo che parte dopo la schermata del titolo. Il core integrato del sistema deve essere installato.

| Voce | Predefinito |
| Avvio | Dopo 0,3 secondi sulla selezione (non durante lo scorrimento veloce) |
| Velocità | 4x |
| Salta l'inizio | I primi 10 secondi (loghi ecc.) |
| Ricomincia dopo | 60 secondi |
| Audio / comandi | Nessuno (i salvataggi non vengono toccati) |

Cambia questi valori, o disattiva l'anteprima, in "Impostazioni" → "Anteprima automatica".

## Copertina, schermata del titolo e di gioco
I pulsanti sotto la TV scelgono cosa mostra: "Anteprima", "Copertina", "Titolo" o "In gioco". La scelta resta quando cambi sistema o riavvii l'app.
Le immagini provengono dalla raccolta di miniature di libretro (libretro-thumbnails, la stessa usata da RetroArch) e vengono cercate in base al CRC della ROM. L'app si connette la prima volta che mostra un'immagine (la prima volta per un sistema richiede un po' di più) e salva le immagini in `thumbnails` nella cartella delle impostazioni. I giochi assenti dalla raccolta mostrano "Nessuna immagine trovata".

## Istantanee
- Durante un'anteprima, "Salva questa schermata" in basso a destra salva quell'istante come istantanea
- Clic destro su un gioco → "Crea istantanee per questo sistema…" avvia ogni ROM del sistema in background e salva la schermata a un momento stabilito (30 secondi per impostazione predefinita). I giochi che hanno già un'istantanea possono essere saltati
- Le istantanee vengono mostrate prima che parta l'anteprima e per i giochi con schermata ferma
- Vengono salvate come `snapshots\<sistema>\<titolo>.png` nella cartella delle impostazioni

> Avviare un gioco durante un'anteprima o la creazione di istantanee ferma prima l'anteprima.

# Scaricare e aggiornare i core
Apri "Impostazioni" → "Scarica / aggiorna i core…".

- L'elenco mostra per ogni core i sistemi, la dimensione e lo stato (non installato / aggiornato / aggiornamento disponibile)
- Seleziona i core con "Core dei miei sistemi", "Non installati", "Con aggiornamenti" e così via, poi premi "Scarica"
- "Aggiorna tutto" aggiorna tutti i core che hanno un aggiornamento

> I core vengono scaricati dal sito ufficiale di libretro. Un core usato da un gioco in corso non può essere aggiornato.

# Risoluzione dei problemi
| Problema | Cosa controllare |
| Non si avvia / "non è riuscito a caricare il gioco" | Se il sistema richiede un BIOS, controlla la cartella BIOS. Un altro core potrebbe funzionare |
| "OpenGL non è disponibile" | Il core usa OpenGL (es. N64). Aggiorna il driver grafico o scegli un altro core |
| L'audio gracchia o è in ritardo | Aumenta la latenza o attiva la correzione sincronia audio in "Impostazioni di gioco" → "Avanzate" → "Audio" |
| Movimento a scatti | Disattiva il V-Sync o chiudi altre app. I core impegnativi come N64 richiedono un PC veloce |
| Il controller non risponde | I controller rilevati sono elencati in alto in "Impostazioni di gioco". Ricollegalo se manca. Il primo controller è il giocatore 1 |
| La risoluzione resta cambiata | Esci dal gioco o premi `Esc` per tornare alla finestra |
| La prima pressione viene ignorata | Alcuni giochi ignorano i comandi per qualche secondo dopo l'avvio. Aspetta un attimo |
| Nessuna anteprima automatica | Controlla che il core integrato del sistema sia installato e che l'anteprima automatica sia attiva in "Impostazioni". Si mette in pausa quando l'app è in background |
""";

    public const string Rename = """
# Come funziona la rinomina
L'app calcola il CRC32 (un'impronta del contenuto) di ogni ROM e lo confronta con il file DAT (un elenco di titoli e CRC32). Solo i file corrispondenti vengono rinominati con il nome corretto del DAT, comunque si chiamino ora.

> Controlli sempre l'elenco prima di rinominare, e "Annulla" ripristina poi un'intera esecuzione.

# Preparazione
## Procurarsi un file DAT
Usa un DAT per ogni sistema: OfflineList (XML) o formato clrmamepro come No-Intro (XML o testo). Il DAT può restare nel suo ZIP. Sono supportati anche i vecchi DAT in Shift-JIS.

## Configurare il sistema
Scegli il sistema a sinistra e imposta quanto segue in "Impostazioni sistema".

| Voce | Descrizione |
| File DAT | Il file DAT |
| Cartelle ROM | Cartelle che contengono le ROM (separate da `;`) |
| Estensioni | Estensioni da leggere (es. `.nes;.zip`) |
| Gestione dell'header | Se includere gli header iNES/FDS nel CRC32 (di solito "Auto") |

Lettura e confronto partono automaticamente. Dalla seconda volta i file invariati vengono saltati, quindi è veloce.

# La scheda Rinomina
Passa alla scheda "Rinomina" in alto per vedere la tabella.

| Colonna | Descrizione |
| ✓ | Se rinominare (selezionabili solo le righe "Da rinominare") |
| Stato | Risultato del confronto (vedi sotto) |
| Nome file attuale | Il nome attuale |
| → Nome nel DAT | Il nome dopo la rinomina |
| CRC32 / dimensione / formato | Informazioni sulla ROM |

## Stati
| Stato | Significato | Rinominato |
| Corretto | Il CRC32 corrisponde e il nome è già giusto | Non serve |
| Da rinominare | Il CRC32 corrisponde ma il nome è diverso | Sì |
| Duplicato | Esiste già un file per lo stesso titolo | No |
| Non nel DAT | Il CRC32 non è nel DAT | No |
| Mancante | Nel DAT, ma non hai il file | ― |

# Rinominare passo per passo
- Nella scheda "Rinomina", controlla le righe "Da rinominare" (all'inizio sono tutte spuntate)
- Togli la spunta da quelle da non rinominare. La casella dell'intestazione le cambia tutte
- A destra compaiono "Prima" e "Dopo" per la riga selezionata
- Premi "Rinomina" in basso e conferma con "Sì"
- Viene mostrato il numero e l'elenco si aggiorna da solo

> Vengono modificati solo i file il cui CRC32 corrisponde al DAT. Un file viene saltato se esiste già un file con il nuovo nome.

## Nomi delle ROM nei file ZIP
Con "Impostazioni" → "Rinomina anche la ROM nei file ZIP" attivo, la ROM dentro ogni ZIP viene rinominata insieme allo ZIP.

## Caratteri non ammessi da Windows
`\` `/` `:` `*` `?` `"` `<` `>` `|` vengono sostituiti da equivalenti a larghezza piena.

# Annulla
"Annulla" in fondo alla scheda "Rinomina" ripristina per intero l'ultima esecuzione. Premilo di nuovo per ripristinare quella precedente (fino alle ultime 50).

> "Annulla" ripristina l'esecuzione più recente indipendentemente dal sistema. La conferma ne mostra data e numero di file.

# Funzioni utili
| Funzione | Come si usa |
| Posseduti / Tutti / Mancanti | Filtra l'elenco. "Mancanti" mostra i giochi che non hai ancora |
| Cerca | Scrivi nella casella di ricerca per filtrare per titolo o nome file. Hiragana e katakana sono equivalenti e i titoli giapponesi in kanji si trovano anche con la lettura in kana |
| Ripeti scansione | Da usare dopo aver aggiunto o rimosso ROM |
| Nascondi estensioni | "Impostazioni" → "Nascondi le estensioni nell'elenco" |
| Leggi sottocartelle | "Impostazioni" → "Leggi anche le sottocartelle" |
| Mostra solo i nomi del DAT | Per l'arcade, dove rinominare i file impedisce agli emulatori di funzionare. Attivalo in "Impostazioni sistema" per mantenere i nomi file e mostrare i nomi del DAT nell'elenco |

# Risoluzione dei problemi
| Problema | Cosa controllare |
| Nessuna corrispondenza | Controlla che il DAT sia del sistema giusto. Cambiare "Gestione dell'header" in "Includi" o "Escludi" può aiutare |
| "Impossibile leggere il file DAT" | Assicurati che sia un DAT OfflineList / No-Intro |
| "Duplicato" | Hai due o più ROM per lo stesso titolo. Sposta una in un'altra cartella |
| Saltato con "(esiste già)" | Esiste già un file con il nuovo nome. Decidi quale tenere e sistemali a mano |
| Il nome dentro lo ZIP non è cambiato | Se il nome dello ZIP è già corretto, il nome interno resta invariato |
""";
}
