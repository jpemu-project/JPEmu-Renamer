// JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
namespace JPEmuRenamer.Services;

// Manual（Español）。書式は HelpContent を参照
internal static class HelpEs
{
    public const string Play = """
# Primeros pasos
JPEmu Renamer organiza las ROM que tú mismo has extraído y te permite jugarlas al momento, con el emulador integrado (núcleo integrado) o con un emulador propio (exe).

## De la configuración al juego
- Al principio no hay sistemas. Usa "+ Añadir sistema" abajo a la izquierda para crear uno con el nombre que quieras (p. ej., Famicom, NES)
- Selecciónalo y configura su carpeta de ROM en "Ajustes del sistema"
- En la pestaña "Jugar", elige un juego
- Pulsa "▶ Iniciar". Si el núcleo aún no está instalado, se te pregunta si quieres descargarlo
- Pulsa `Esc` para volver al lanzador

> Usa ROM extraídas de software que tengas.

# Ajustes del sistema
Elige un sistema a la izquierda y abre "Ajustes del sistema" arriba a la derecha. Añade sistemas con "+ Añadir sistema". Al elegir una plantilla se rellenan las extensiones, el icono y el núcleo integrado.

| Opción | Descripción |
| Nombre del sistema | Nombre que aparece en la lista |
| Icono | Icono de la lista de sistemas (el color sigue el tema). Se admiten imágenes propias (PNG/ICO/JPG) |
| Arcade | Los sistemas con «Mantener los nombres de archivo» se comparan con el DAT por el nombre del ZIP del set (p. ej. sf2.zip). En los juegos que faltan solo aparecen los sets principales, no los clones (versiones regionales o revisadas) |
| Emuladores externos | PS Vita, Xbox y Xbox 360 no funcionan con núcleos integrados. Consigue tú mismo un emulador como Vita3K, xemu o Xenia y elígelo como exe externo (la plantilla rellena los argumentos) |
| Archivo DAT | Lista de juegos usada para renombrar (formato OfflineList / No-Intro). Opcional si solo vas a jugar |
| Carpetas de ROM | Carpetas que contienen las ROM. Sepáralas con `;` |
| Extensiones | Extensiones que se leen (p. ej., `.nes;.zip`) |
| Método de inicio predeterminado | Núcleo integrado o emulador |
| Núcleo integrado | Núcleo usado para este sistema. Consíguelo con "Descargar" / "Actualizar" |
| Emulador / argumentos | Se usan al jugar con un emulador externo |

## Juegos de RPG Maker 2000 / 2003
Pon la carpeta de cada juego (la que tiene `RPG_RT.ldb`) dentro de una carpeta de ROM y activa "Ajustes" → "Leer también las subcarpetas". La lista muestra los nombres de las carpetas. Los juegos comprimidos en ZIP también funcionan.
Para los juegos que usan el RTP (paquete de ejecución), coloca su contenido en `rtp\2000` o `rtp\2003` dentro de la carpeta BIOS. `RPG_RT.ldb` nunca se renombra ni se mueve como archivo que no está en el DAT.

## ScummVM, Doom y Quake
Pon la carpeta de cada juego dentro de una carpeta de ROM y activa "Leer también las subcarpetas", como arriba.
- ScummVM: crea un archivo vacío llamado `nombre del juego.scummvm` dentro de la carpeta del juego. Ese archivo aparece en la lista y el núcleo identifica el juego.
- Doom: usa los archivos `.wad`. Pon los WAD adicionales en la misma carpeta que el WAD principal (como `doom2.wad`).
- Quake: deja la carpeta `id1` con `pak0.pak` tal cual, sin cambiarle el nombre.

Los archivos `.scummvm` y `.pak` nunca se comprimen ni se mueven como archivos que no están en el DAT.

## Wii U
Los juegos de Wii U funcionan con el núcleo integrado (Cemu). Necesita gráficos con OpenGL 4.5 y un PC potente. El guardado rápido no está disponible.
- Archivos compatibles: `.wua`, `.wud`, `.wux`, `.iso` y `.rpx`. Con `.rpx`, deja la carpeta completa del juego (con `code`, `content` y `meta`) y activa "Leer también las subcarpetas".
- Los juegos cifrados necesitan una clave: escríbela en `Cemu\keys.txt` de la carpeta BIOS o pon un archivo `.key` con el mismo nombre junto al juego.
- Para usar el propio Cemu, cambia la forma de inicio predeterminada al exe externo.

## PS3
Los juegos de PS3 funcionan con el núcleo integrado (RPCS3). Necesita gráficos con OpenGL 4.5 y un PC aún más potente que para Wii U. No hay guardado rápido ni vista previa automática.
- Se necesita el software del sistema `PS3UPDAT.PUP`. Descárgalo del sitio oficial de PlayStation y ponlo en la carpeta BIOS. Se instala en el primer inicio y tarda un poco.
- Se admiten `.iso`, `.pkg` y carpetas de juego. Deja la carpeta completa (la que tiene `PS3_DISC.SFB` o `PARAM.SFO`) y activa "Leer también las subcarpetas".
- Para un `.iso` cifrado, pon al lado un archivo `.dkey` o `.key` con el mismo nombre. La licencia (`.rap`) de un juego `.pkg` también va al lado.

## MSX2+ y MSX turbo R
Usan el núcleo openMSX. MSX2+ funciona con el C-BIOS gratuito, así que no hace falta BIOS. Para turbo R, coloca las ROM de sistema reales (FS-A1GT) en `openmsx\share\systemroms` dentro de la carpeta BIOS (cualquier nombre sirve). Sin ellas, se inicia el MSX2+ con C-BIOS.

## Conectar a internet (DS, Dreamcast, PSP)
Activa "Conectar a internet (juego en línea)" en "Ajustes del sistema" para usar funciones en línea antiguas mediante servidores mantenidos por la comunidad.
- Nintendo DS: se conecta a un servidor que sustituye a Nintendo Wi-Fi Connection. Usa el núcleo melonDS DS.
- Dreamcast: usa DCNet, un servicio de internet para Dreamcast.
- PSP: el modo ad hoc pasa por un servidor en línea (socom.cc). Los demás jugadores necesitan el mismo ajuste.
Que funcione depende del juego y del servidor. Tu dirección IP se comparte con los demás jugadores y el servidor. Si el Firewall de Windows pregunta, elige "Permitir".

## Sistemas que necesitan BIOS
Famicom Disk System, Mega-CD, PC Engine CD-ROM², Saturn, Neo Geo y otros necesitan archivos BIOS. Bajo el núcleo integrado, en "Ajustes del sistema", aparecen los nombres de archivo y si se ha encontrado cada uno. Colócalos, con esos nombres, directamente en "Ajustes de juego" → "Avanzado" → "Carpeta BIOS" (por defecto: `bios` junto a la aplicación; se crea al iniciar la app y se abre con "Abrir carpeta BIOS" en "Ajustes del sistema"). Los archivos que un núcleo busca en una subcarpeta (como `Mupen64plus`) los copia la app allí al iniciar, así que basta con una carpeta.

# Iniciar un juego
## Cómo iniciar
- Selecciona un juego y pulsa "▶ Iniciar"
- Haz doble clic en un juego
- Selecciona un juego y pulsa `Intro`

## Cambiar el método de inicio
Haz clic derecho en un juego para elegir "Iniciar con el núcleo integrado" o "Iniciar con el emulador". El método predeterminado se ajusta en "Ajustes del sistema".

## Valorar juegos
Pulsa las ☆ de la columna «Valoración» para dar a un juego de ★1 a ★3. Pulsa la misma ★ otra vez para quitarla. También puedes hacer clic derecho en un título → «Valoración». Con «Ordenar» → «Valoración», los juegos con más ★ aparecen primero. La valoración se conserva aunque renombres el archivo.

## Leer mejor la lista y el texto
Si los títulos largos se cortan, usa «Columnas» encima de la lista para ocultar «Editora», «Valoración» y «Estado» y dejar más espacio a los títulos.

En «Ajustes» → «Fuente» puedes elegir entre cinco fuentes. El cambio se aplica al momento. Los caracteres que falten se muestran con otra fuente.

## Argumentos del emulador
| Marcador | Se sustituye por |
| `{rom}` | Ruta completa de la ROM |
| `{romdir}` | Carpeta de la ROM |
| `{romname}` | Nombre del archivo ROM sin extensión |

# Controles
## Distribución de teclado predeterminada
Los nombres de los botones siguen la distribución del Super Famicom (A a la derecha, B abajo).

| Control | Tecla |
| Cruceta | `↑` `↓` `←` `→` |
| A / B | `X` / `Z` |
| X / Y | `S` / `A` |
| L / R | `Q` / `W` |
| L2 / R2 | `E` / `R` |
| Select / Start | `Mayús derecha` / `Intro` |

## Mandos
Los mandos conectados se detectan automáticamente y reciben una distribución estándar: Xbox (XInput), mandos USB genéricos (DirectInput), Switch Pro Controller, DualSense y otros. El jugador 1 usa el primer mando conectado y el jugador 2 el segundo. El stick izquierdo también funciona como cruceta. La vibración funciona en los juegos que la admiten.

## Atajos
| Acción | Tecla | Mando |
| Menú | `F1` | Back+Start a la vez |
| Avance rápido (mantener) | `Tab` | |
| Avance rápido (activar/desactivar) | `F8` | Back+R1 (RB) a la vez |
| Cámara lenta (activar/desactivar) | `F9` | Back+L1 (LB) a la vez |
| Guardado rápido | `Alt+F2` | |
| Carga rápida | `Alt+F3` | |
| Ranura − / + | `F6` / `F7` | |
| Captura de pantalla | `F12` | |
| Pantalla completa sí/no | `F11` o `Alt+Intro` | |
| Pausa | `P` | |
| Reiniciar | `F10` × 2 | |
| Salir | `Esc` | |

> Todas las teclas y botones se cambian en "Ajustes de juego". En pantalla completa, `Esc` vuelve primero a la ventana.

> La velocidad del avance rápido (2x, 3x, 4x o máxima; 2x al principio) se elige en los ajustes de juego. También puedes asignar un botón que no uses para acelerar solo mientras lo mantienes pulsado. Durante el avance rápido no hay sonido y aparece una marca arriba a la derecha. Los sistemas exigentes pueden no alcanzar la velocidad elegida. No lo uses durante el juego en línea.

> La cámara lenta hace que el juego avance más despacio. La velocidad (0.75x, 0.5x o 0.25x; 0.5x al principio) se elige en «Ajustes de juego». También puedes asignar un botón para ralentizar solo mientras lo mantienes pulsado. Tampoco hay sonido durante la cámara lenta. Al activar el avance rápido se desactiva la cámara lenta, y al revés.

## Sistemas de ordenador (teclado)
En sistemas de ordenador como MSX, PC-8801, PC-9801, X68000 y X1, el teclado va directamente al juego (para escribir en BASIC y para juegos que se controlan con el teclado).

| Acción | Tecla |
| Menú | `F12` (Back+Start a la vez en el mando) |
| Pantalla completa | `F11` |

- Las teclas combinadas con Alt, como el guardado rápido (`Alt+F2`) y la carga rápida (`Alt+F3`), siguen funcionando. Usa el menú para los demás atajos. El mando sigue funcionando como joystick.
- En Amiga, X68000, PC-9801, FM TOWNS, Atari ST, Macintosh y MS-DOS, haz clic en la pantalla del juego para usar el ratón en el juego. Abre el menú con F12 o cambia a otra ventana para liberarlo.
- Para juegos con varios discos, crea un archivo `.m3u` con un nombre de archivo de disco por línea y ábrelo; "Cambiar disco" en el menú cambia de disco.
- Coloca los archivos BIOS (ROM) directamente en la carpeta BIOS con los nombres que se muestran en los ajustes del sistema. No hacen falta subcarpetas.
# Menú del juego
`F1` (o Back+Start a la vez en el mando) abre el menú y pausa el juego. Usa `↑` `↓` para elegir, `Intro` (A) para aceptar y `Esc` (B) para cerrar.

| Opción | Descripción |
| Volver al juego | Cierra el menú |
| Guardado rápido / carga rápida | En la ranura actual |
| Cambiar ranura | Pasa de una ranura a otra |
| Avance rápido | Cambia con cada pulsación: no → 2x → 3x → 4x → máxima. Dura hasta que cierras el juego |
| Cámara lenta | Cambia con cada pulsación: no → 0.75x → 0.5x → 0.25x. Dura hasta que cierras el juego |
| Captura de pantalla | Guarda la pantalla del juego en PNG |
| Pantalla completa / ventana | Cambia la visualización |
| Ajustes de juego… | Cambia ajustes mientras juegas; se aplican al momento |
| Reiniciar | Reinicia el juego |
| Salir al lanzador | Termina el juego |

# Partidas guardadas y guardados rápidos
## Partidas guardadas (batería)
Las partidas que guardas dentro del juego se almacenan automáticamente (cada 10 segundos aprox. y al salir) y se cargan la próxima vez.

## Guardados rápidos
Guardan el instante exacto del juego. `Alt+F2` guarda, `Alt+F3` carga y `F6` / `F7` cambian de ranura (10 ranuras, de 0 a 9, por defecto).

## Ubicaciones
| Tipo | Ubicación predeterminada |
| Partidas guardadas | `saves\<sistema>` en la carpeta de ajustes |
| Guardados rápidos | `states\<sistema>` en la carpeta de ajustes |
| Capturas de pantalla | `screenshots\<sistema>` en la carpeta de ajustes |

La carpeta de ajustes es `data` junto al exe, así que puedes llevar toda la carpeta en una memoria USB (`%APPDATA%\JPEmuRenamer` solo si no se puede escribir en la carpeta del exe). Las ubicaciones se cambian en "Ajustes de juego".
También puedes llevarte las ROM, los DAT y las BIOS que estén fuera de la carpeta del exe: en "Ajustes", elige como "Carpeta base portátil" una carpeta que contenga la del exe (por ejemplo, la que lo guarda todo). Las ubicaciones dentro de ella se guardan en relación con el exe, así que todo sigue funcionando si copias la carpeta entera a una memoria USB, y las ROM ya leídas no se vuelven a leer.

# Ajustes de juego
Ábrelos con el botón "Ajustes de juego" de la pestaña Jugar, con clic derecho en un juego, desde el menú del juego o desde los "Ajustes" de la aplicación.

## Todos, sistema y juego
Los ajustes se superponen en el orden "Todos → Sistema → Juego". Elige arriba el nivel que quieres editar. Un nivel superior puede sustituir el valor del inferior. Las opciones sustituidas muestran ●, y ↺ deshace la sustitución. Por ejemplo: ventana para todo y pantalla completa para un solo juego.

## Pestaña Básico
| Categoría | Descripción |
| Mando y teclado | Controles del jugador 1. Haz clic en una opción y pulsa un botón o una tecla (`Esc` cancela, `Supr` borra) |
| Ubicaciones de guardado | Carpetas de partidas, guardados rápidos y capturas |
| Vídeo | Ventana/pantalla completa, tamaño de ventana (1x/2x/3x/ajustar), relación de aspecto |
| Audio | Volumen, silencio, dispositivo de salida |

## Pestaña Avanzado
| Categoría | Descripción |
| Mando y teclado | Jugadores 1–4, turbo y su velocidad, zona muerta de los sticks, atajos. Se admiten combinaciones de teclas (p. ej., `Alt+Intro`) |
| Ubicaciones de guardado | Subcarpetas (ninguna/por sistema/por juego), guardar junto a la ROM, número de ranuras, carpeta BIOS |
| Vídeo | Resolución y frecuencia en pantalla completa, escala entera, filtrado, shaders (líneas de barrido/CRT), V-Sync |
| Audio | Frecuencia de muestreo, modo de salida (WASAPI compartido/exclusivo), latencia, sincronía de audio |
| Opciones del núcleo | Opciones propias del núcleo (p. ej., paleta de NES, relación de aspecto, overclock). Aparecen tras iniciar una vez un juego con ese núcleo |

"Restablecer esta pestaña" devuelve la pestaña a los valores predeterminados del nivel seleccionado.

# Vista previa automática
En la pestaña "Jugar", selecciona un juego y espera un momento: arriba a la derecha empiezan a reproducirse imágenes del juego. El núcleo integrado se ejecuta sin sonido ni controles y muestra la demo que aparece tras la pantalla de título. El núcleo integrado del sistema debe estar instalado.

| Opción | Predeterminado |
| Inicio | Tras 0,3 segundos en la selección (no al desplazarse rápido) |
| Velocidad | 4x |
| Saltar el inicio | Los primeros 10 segundos (logotipos, etc.) |
| Reiniciar tras | 60 segundos |
| Sonido / controles | Ninguno (las partidas guardadas no se tocan) |

Cambia estos valores, o desactiva la vista previa, en "Ajustes" → "Vista previa automática".

## Carátula, pantalla de título y de juego
Los botones bajo la televisión eligen qué muestra: "Vista previa", "Carátula", "Título" o "Juego". Tu elección se mantiene al cambiar de sistema o reiniciar la app.
Las imágenes vienen de la colección de miniaturas de libretro (libretro-thumbnails, la misma que usa RetroArch) y se buscan por el CRC de la ROM. La app se conecta a internet la primera vez que muestra una imagen (la primera vez de cada sistema tarda un poco más) y guarda las imágenes en `thumbnails` dentro de la carpeta de ajustes. Los juegos que no están en la colección muestran "No se encontró imagen".

## Capturas
- Durante una vista previa, "Guardar esta pantalla" abajo a la derecha guarda ese instante como captura
- Clic derecho en un juego → "Crear capturas de este sistema…" inicia cada ROM del sistema en segundo plano y guarda la pantalla en un momento fijo (30 segundos por defecto). Se pueden omitir los juegos que ya tienen captura
- Las capturas se muestran antes de que empiece la vista previa y en juegos cuya pantalla no se mueve
- Se guardan como `snapshots\<sistema>\<título>.png` en la carpeta de ajustes

> Iniciar un juego durante una vista previa o la creación de capturas detiene antes la vista previa.

# Descargar y actualizar núcleos
Abre "Ajustes" → "Descargar / actualizar núcleos…".

- La lista muestra para cada núcleo sus sistemas, su tamaño y su estado (no instalado / al día / con actualización)
- Selecciona núcleos con "Núcleos de mis sistemas", "No instalados", "Con actualización", etc., y pulsa "Descargar"
- "Actualizar todo" actualiza todos los núcleos que tienen actualización

> Los núcleos se descargan del sitio oficial de libretro. Un núcleo en uso por un juego no se puede actualizar.

# Solución de problemas
| Problema | Qué revisar |
| No arranca / "no se pudo cargar el juego" | Si el sistema necesita BIOS, revisa la carpeta BIOS. Otro núcleo puede funcionar |
| "OpenGL no está disponible" | El núcleo usa OpenGL (p. ej., N64). Actualiza el controlador gráfico o elige otro núcleo |
| El sonido chirría o va con retraso | Aumenta la latencia o activa la sincronía de audio en "Ajustes de juego" → "Avanzado" → "Audio" |
| Movimiento a tirones | Desactiva el V-Sync o cierra otras aplicaciones. Los núcleos exigentes como N64 necesitan un PC rápido |
| El mando no responde | Los mandos detectados aparecen arriba en "Ajustes de juego". Reconéctalo si no está. El primer mando es el jugador 1 |
| La resolución se queda cambiada | Sal del juego o pulsa `Esc` para volver a la ventana |
| La primera pulsación se ignora | Algunos juegos ignoran los controles unos segundos tras arrancar. Espera un momento |
| No hay vista previa automática | Comprueba que el núcleo integrado del sistema está instalado y que la vista previa automática está activada en "Ajustes". Se pausa cuando la aplicación está en segundo plano |
""";

    public const string Rename = """
# Cómo funciona el renombrado
La aplicación calcula el CRC32 (una huella del contenido) de cada ROM y lo compara con el archivo DAT (una lista de títulos y CRC32). Solo los archivos que coinciden se renombran con el nombre correcto del DAT, se llamen como se llamen ahora.

> Siempre revisas la lista antes de renombrar, y "Deshacer" restaura después una ejecución entera.

# Preparación
## Conseguir un archivo DAT
Usa un DAT por sistema: OfflineList (XML) o formato clrmamepro como No-Intro (XML o texto). El DAT puede seguir dentro de su ZIP. También se admiten DAT antiguos en Shift-JIS.

## Configurar el sistema
Elige el sistema a la izquierda y configura lo siguiente en "Ajustes del sistema".

| Opción | Descripción |
| Archivo DAT | El archivo DAT |
| Carpetas de ROM | Carpetas que contienen las ROM (separadas por `;`) |
| Extensiones | Extensiones que se leen (p. ej., `.nes;.zip`) |
| Tratamiento de la cabecera | Si se incluyen las cabeceras iNES/FDS en el CRC32 (normalmente "Automático") |

La lectura y la comparación empiezan automáticamente. A partir de la segunda vez se saltan los archivos sin cambios, así que es rápido.

# La pestaña Renombrar
Cambia a la pestaña "Renombrar" de arriba para ver la tabla.

| Columna | Descripción |
| ✓ | Si se renombra (solo se pueden marcar las filas "Por renombrar") |
| Estado | Resultado de la comparación (ver abajo) |
| Nombre de archivo actual | El nombre actual |
| → Nombre en el DAT | El nombre tras renombrar |
| CRC32 / tamaño / formato | Información de la ROM |

## Estados
| Estado | Significado | Se renombra |
| Correcto | El CRC32 coincide y el nombre ya es correcto | No hace falta |
| Por renombrar | El CRC32 coincide pero el nombre es distinto | Sí |
| Duplicado | Ya existe un archivo para el mismo título | No |
| No está en el DAT | El CRC32 no está en el DAT | No |
| Falta | Está en el DAT, pero no tienes el archivo | ― |

# Renombrar paso a paso
- En la pestaña "Renombrar", revisa las filas "Por renombrar" (al principio están todas marcadas)
- Desmarca las que no quieras renombrar. La casilla de la cabecera las cambia todas
- A la derecha aparecen "Antes" y "Después" de la fila seleccionada
- Pulsa "Renombrar" abajo y confirma con "Sí"
- Se muestra el número y la lista se actualiza sola

> Solo se modifican los archivos cuyo CRC32 coincide con el DAT. Un archivo se omite si ya existe uno con el nuevo nombre.

## Nombres de ROM dentro de los ZIP
Con "Ajustes" → "Renombrar también la ROM dentro de los ZIP" activado, la ROM de cada ZIP se renombra junto con el ZIP.

## Caracteres que Windows no admite
`\` `/` `:` `*` `?` `"` `<` `>` `|` se sustituyen por sus equivalentes de ancho completo.

# Deshacer
"Deshacer" al pie de la pestaña "Renombrar" restaura entera la última ejecución. Púlsalo otra vez para restaurar la anterior (hasta las últimas 50).

> "Deshacer" restaura la ejecución más reciente sea cual sea el sistema. La confirmación muestra su fecha y el número de archivos.

# Funciones útiles
| Función | Cómo se usa |
| Los que tengo / Todos / Los que faltan | Filtra la lista. "Los que faltan" muestra los juegos que aún no tienes |
| Buscar | Escribe en el cuadro de búsqueda para filtrar por título o nombre de archivo. No distingue entre hiragana y katakana, y los títulos japoneses en kanji también se encuentran por su lectura en kana |
| Volver a comparar | Úsalo tras añadir o quitar ROM |
| Ocultar extensiones | "Ajustes" → "Ocultar las extensiones (.zip, etc.) en la lista" |
| Leer subcarpetas | "Ajustes" → "Leer también las subcarpetas" |
| Mostrar solo los nombres del DAT | Para arcade, donde renombrar los archivos impide que funcionen los emuladores. Actívalo en "Ajustes del sistema" para mantener los nombres de archivo y mostrar los nombres del DAT en la lista |

# Solución de problemas
| Problema | Qué revisar |
| Nada coincide | Comprueba que el DAT es del sistema correcto. Cambiar "Tratamiento de la cabecera" a "Incluir cabecera" o "Excluir cabecera" puede ayudar |
| "No se puede leer el archivo DAT" | Asegúrate de que es un DAT OfflineList / No-Intro |
| "Duplicado" | Tienes dos o más ROM del mismo título. Mueve una a otra carpeta |
| Omitido con "(ya existe)" | Ya existe un archivo con el nuevo nombre. Decide cuál conservar y ordénalos a mano |
| El nombre dentro del ZIP no cambió | Si el nombre del ZIP ya es correcto, el nombre interior se deja igual |
""";
}
