// JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
namespace JPEmuRenamer.Services;

// Panduan（Bahasa Indonesia）。書式は HelpContent を参照
internal static class HelpId
{
    public const string Play = """
# Memulai
JPEmu Renamer merapikan ROM hasil dump Anda sendiri dan memungkinkan Anda langsung memainkannya – dengan emulator bawaan (core bawaan) atau emulator Anda sendiri (exe).

## Dari pengaturan sampai bermain
- Awalnya belum ada sistem. Gunakan "+ Tambah sistem" di kiri bawah untuk membuat sistem dengan nama apa pun (mis. Famicom, NES)
- Pilih sistem itu lalu atur folder ROM-nya di "Pengaturan sistem"
- Di tab "Main", pilih sebuah game
- Tekan "▶ Mainkan". Jika core belum terpasang, Anda akan ditanya apakah ingin mengunduhnya
- Tekan `Esc` untuk kembali ke peluncur

> Gunakan ROM yang Anda dump dari software milik Anda sendiri.

# Pengaturan sistem
Pilih sistem di kiri lalu buka "Pengaturan sistem" di kanan atas. Tambahkan sistem dengan "+ Tambah sistem". Memilih templat akan mengisi ekstensi, ikon, dan core bawaan.

| Item | Keterangan |
| Nama sistem | Nama yang tampil di daftar |
| Ikon | Ikon di daftar sistem (warnanya mengikuti tema). Gambar sendiri (PNG/ICO/JPG) juga bisa |
| Arkade | Sistem dengan "Pertahankan nama file" dicocokkan dengan DAT memakai nama ZIP set ROM (mis. sf2.zip). Daftar game yang belum dimiliki hanya menampilkan set induk, tanpa klon (versi wilayah atau revisi) |
| Emulator eksternal | PS Vita, Xbox, dan Xbox 360 tidak berjalan di core bawaan. Siapkan sendiri emulator seperti Vita3K, xemu, atau Xenia lalu atur sebagai exe eksternal (templat mengisi argumennya) |
| File DAT | Daftar game untuk penggantian nama (format OfflineList / No-Intro). Tidak perlu jika hanya bermain |
| Folder ROM | Folder berisi ROM. Pisahkan dengan `;` jika lebih dari satu |
| Ekstensi | Ekstensi yang dibaca (mis. `.nes;.zip`) |
| Cara menjalankan bawaan | Core bawaan atau emulator |
| Core bawaan | Core untuk sistem ini. Dapatkan dengan "Unduh" / "Perbarui" |
| Emulator / argumen | Dipakai saat bermain dengan emulator eksternal |

## Game RPG Maker 2000 / 2003
Taruh folder tiap game (yang berisi `RPG_RT.ldb`) di dalam folder ROM dan nyalakan "Pengaturan" → "Baca juga subfolder". Daftar menampilkan nama foldernya. Game yang dijadikan ZIP juga bisa.
Untuk game yang memakai RTP (paket runtime), taruh isinya di `rtp\2000` atau `rtp\2003` di folder BIOS. `RPG_RT.ldb` tidak pernah diganti namanya atau dipindahkan sebagai file yang tidak ada di DAT.

## ScummVM, Doom, dan Quake
Taruh folder tiap game di dalam folder ROM dan nyalakan "Baca juga subfolder" seperti di atas.
- ScummVM: buat file kosong bernama `nama game.scummvm` di dalam folder game. File ini muncul di daftar, dan core mengenali gamenya.
- Doom: gunakan file `.wad`. Taruh WAD tambahan di folder yang sama dengan WAD utama (misalnya `doom2.wad`).
- Quake: biarkan folder `id1` yang berisi `pak0.pak` apa adanya, jangan ganti namanya.

File `.scummvm` dan `.pak` tidak pernah dikompres atau dipindahkan sebagai file yang tidak ada di DAT.

## Wii U
Game Wii U berjalan di core bawaan (Cemu). Butuh grafis dengan OpenGL 4.5 dan PC yang kuat. Simpan cepat tidak tersedia.
- File yang didukung: `.wua`, `.wud`, `.wux`, `.iso`, dan `.rpx`. Untuk `.rpx`, biarkan folder game utuh (berisi `code`, `content`, dan `meta`) dan nyalakan "Baca juga subfolder".
- Game terenkripsi butuh kunci: tulis di `Cemu\keys.txt` dalam folder BIOS, atau taruh file `.key` dengan nama yang sama di samping game.
- Untuk memakai Cemu sendiri, ubah cara menjalankan bawaan ke exe eksternal.

## PS3
Game PS3 berjalan di core bawaan (RPCS3). Butuh grafis dengan OpenGL 4.5 dan PC yang lebih kuat lagi daripada untuk Wii U. Simpan cepat dan pratinjau otomatis tidak tersedia.
- Perangkat lunak sistem `PS3UPDAT.PUP` diperlukan. Unduh dari situs resmi PlayStation dan taruh di folder BIOS. Pemasangannya terjadi saat pertama kali dijalankan dan butuh waktu.
- Yang didukung: `.iso`, `.pkg`, dan folder game. Biarkan folder game utuh (yang berisi `PS3_DISC.SFB` atau `PARAM.SFO`) dan nyalakan "Baca juga subfolder".
- Untuk `.iso` terenkripsi, taruh file `.dkey` atau `.key` dengan nama yang sama di sampingnya. Lisensi (`.rap`) game `.pkg` juga ditaruh di sampingnya.

## MSX2+ dan MSX turbo R
Keduanya memakai core openMSX. MSX2+ berjalan dengan C-BIOS gratis, jadi tidak perlu BIOS. Untuk turbo R, taruh ROM sistem asli (FS-A1GT) di `openmsx\share\systemroms` di folder BIOS (nama file bebas). Tanpanya, MSX2+ dengan C-BIOS yang berjalan.

## Menyambung ke internet (DS, Dreamcast, PSP)
Nyalakan "Sambungkan ke internet (main online)" di "Pengaturan sistem" untuk memakai fitur online lama lewat server yang dikelola komunitas.
- Nintendo DS: menyambung ke server pengganti Nintendo Wi-Fi Connection. Memakai core melonDS DS.
- Dreamcast: memakai DCNet, layanan internet untuk Dreamcast.
- PSP: mode ad hoc lewat server online (socom.cc). Pemain lain perlu pengaturan yang sama.
Bisa tidaknya tergantung game dan server. Alamat IP Anda diketahui pemain lain dan server. Jika Windows Firewall bertanya, pilih "Izinkan".

## Sistem yang butuh BIOS
Famicom Disk System, Mega-CD, PC Engine CD-ROM², Saturn, Neo Geo, dan lainnya membutuhkan file BIOS. Nama file dan apakah file sudah ditemukan ditampilkan di bawah core bawaan pada "Pengaturan sistem". Taruh file itu dengan nama yang sama langsung di "Pengaturan permainan" → "Lanjutan" → "Folder BIOS" (bawaan: `bios` di samping aplikasi; dibuat saat aplikasi dimulai dan bisa dibuka dengan "Buka folder BIOS" di "Pengaturan sistem"). File yang dicari core di subfolder (seperti `Mupen64plus`) disalin aplikasi ke sana saat game dijalankan, jadi semuanya cukup di satu folder.

# Menjalankan game
## Cara menjalankan
- Pilih game lalu tekan "▶ Mainkan"
- Klik dua kali sebuah game
- Pilih game lalu tekan `Enter`

## Mengganti cara menjalankan
Klik kanan sebuah game lalu pilih "Jalankan dengan core bawaan" atau "Jalankan dengan emulator (exe)". Cara bawaan diatur di "Pengaturan sistem".

## Memberi rating game
Klik ☆ di kolom "Rating" untuk memberi game ★1 sampai ★3. Klik ★ yang sama sekali lagi untuk menghapusnya. Bisa juga klik kanan judul → "Rating". Dengan "Urutkan" → "Rating", game dengan ★ terbanyak tampil paling atas. Rating tetap ada meski file diganti nama.

## Membuat daftar dan teks lebih mudah dibaca
Jika judul panjang terpotong, gunakan "Kolom" di atas daftar untuk menyembunyikan "Penerbit", "Rating", dan "Status" agar judul mendapat ruang lebih.

Pilih dari lima font di "Pengaturan" → "Font". Perubahan langsung berlaku. Karakter yang tidak ada di font ditampilkan dengan font lain.

## Argumen emulator
| Penanda | Diganti dengan |
| `{rom}` | Jalur lengkap ROM |
| `{romdir}` | Folder ROM |
| `{romname}` | Nama file ROM tanpa ekstensi |

# Kontrol
## Tata letak keyboard bawaan
Nama tombol mengikuti tata letak Super Famicom (A di kanan, B di bawah).

| Kontrol | Tombol |
| Tombol arah | `↑` `↓` `←` `→` |
| A / B | `X` / `Z` |
| X / Y | `S` / `A` |
| L / R | `Q` / `W` |
| L2 / R2 | `E` / `R` |
| Select / Start | `Shift kanan` / `Enter` |

## Kontroler
Kontroler yang terhubung dikenali otomatis dan diberi tata letak standar: Xbox (XInput), kontroler USB umum (DirectInput), Switch Pro Controller, DualSense, dan lainnya. Pemain 1 memakai kontroler yang pertama terhubung, pemain 2 yang kedua. Stik kiri juga berfungsi sebagai tombol arah. Getaran berfungsi pada game yang mendukungnya.

## Pintasan
| Aksi | Tombol | Kontroler |
| Menu | `F1` | Tekan Back+Start bersamaan |
| Percepat (tahan) | `Tab` | |
| Percepat (nyala/mati) | `F8` | Back+R1 (RB) bersamaan |
| Gerak lambat (nyala/mati) | `F9` | Back+L1 (LB) bersamaan |
| Simpan cepat | `Alt+F2` | |
| Muat cepat | `Alt+F3` | |
| Slot − / + | `F6` / `F7` | |
| Tangkapan layar | `F12` | |
| Layar penuh hidup/mati | `F11` atau `Alt+Enter` | |
| Jeda | `P` | |
| Reset | `F10` × 2 | |
| Keluar | `Esc` | |

> Semua tombol bisa diubah di "Pengaturan permainan". Saat layar penuh, `Esc` kembali ke jendela terlebih dahulu.

> Kecepatan percepatan (2x, 3x, 4x, atau maksimum; awalnya 2x) dipilih di pengaturan permainan. Anda juga bisa menetapkan tombol yang tidak dipakai agar game dipercepat hanya selama tombol ditahan. Saat dipercepat, suara dimatikan dan tanda muncul di kanan atas. Sistem yang berat mungkin tidak mencapai kecepatan yang dipilih. Jangan digunakan saat bermain online.

> Gerak lambat membuat game berjalan lebih pelan. Kecepatannya (0.75x, 0.5x, atau 0.25x; awalnya 0.5x) dipilih di pengaturan permainan. Anda juga bisa menetapkan tombol agar game melambat hanya selama tombol ditahan. Saat gerak lambat, suara juga dimatikan. Menyalakan percepatan akan mematikan gerak lambat, dan sebaliknya.

## Sistem komputer (keyboard)
Pada sistem komputer seperti MSX, PC-8801, PC-9801, X68000, dan X1, keyboard langsung dikirim ke game (untuk mengetik di BASIC dan game yang dikendalikan dengan keyboard).

| Aksi | Tombol |
| Menu | `F12` (tekan Back+Start bersamaan pada gamepad) |
| Layar penuh | `F11` |

- Tombol yang dikombinasikan dengan Alt, seperti simpan cepat (`Alt+F2`) dan muat cepat (`Alt+F3`), tetap berfungsi. Gunakan menu untuk hotkey lain. Gamepad tetap berfungsi sebagai joystick.
- Pada Amiga, X68000, PC-9801, FM TOWNS, Atari ST, Macintosh, dan MS-DOS, klik layar game untuk memakai mouse di game. Buka menu dengan F12 atau pindah ke jendela lain untuk melepasnya.
- Untuk game dengan dua disk atau lebih, buat file `.m3u` yang berisi satu nama file disk per baris lalu jalankan; "Ganti disk" di menu mengganti disk.
- Letakkan file BIOS (ROM) langsung di folder BIOS dengan nama yang ditampilkan di pengaturan sistem. Tidak perlu subfolder.
# Menu dalam game
`F1` (atau tekan Back+Start bersamaan di kontroler) membuka menu dan menjeda game. Gunakan `↑` `↓` untuk memilih, `Enter` (A) untuk konfirmasi, dan `Esc` (B) untuk menutup.

| Item | Keterangan |
| Lanjutkan | Menutup menu |
| Simpan cepat / muat cepat | Di slot saat ini |
| Ganti slot | Berpindah slot |
| Percepat | Berubah setiap kali dipilih: mati → 2x → 3x → 4x → maksimum. Berlaku sampai game ditutup |
| Gerak lambat | Berubah setiap kali dipilih: mati → 0.75x → 0.5x → 0.25x. Berlaku sampai game ditutup |
| Tangkapan layar | Menyimpan layar game sebagai PNG |
| Layar penuh / jendela | Mengganti tampilan |
| Pengaturan permainan… | Mengubah pengaturan saat bermain; langsung berlaku |
| Reset | Memulai ulang game |
| Keluar ke peluncur | Mengakhiri game |

# Data simpanan dan simpan cepat
## Data simpanan (baterai)
Simpanan yang Anda buat di dalam game disimpan otomatis (sekitar setiap 10 detik dan saat keluar) dan dimuat lagi lain kali.

## Simpan cepat
Menyimpan saat persis di dalam game. `Alt+F2` menyimpan, `Alt+F3` memuat, `F6` / `F7` mengganti slot (bawaan 10 slot, 0–9).

## Lokasi
| Jenis | Lokasi bawaan |
| Data simpanan | `saves\<sistem>` di folder pengaturan |
| Simpan cepat | `states\<sistem>` di folder pengaturan |
| Tangkapan layar | `screenshots\<sistem>` di folder pengaturan |

Folder pengaturan adalah `data` di sebelah exe, jadi seluruh folder bisa dibawa di flashdisk USB (`%APPDATA%\JPEmuRenamer` hanya dipakai jika folder exe tidak bisa ditulisi). Lokasi bisa diubah di "Pengaturan permainan".
ROM, DAT, dan BIOS di luar folder exe juga bisa dibawa: di "Pengaturan", pilih "Folder dasar portabel" yang berisi folder exe (misalnya folder yang memuat semuanya). Lokasi di dalamnya lalu disimpan relatif terhadap exe, sehingga tetap berfungsi setelah seluruh folder disalin ke flashdisk USB, dan ROM yang sudah dibaca tidak dibaca ulang.

# Pengaturan permainan
Buka lewat tombol "Pengaturan permainan" di tab Main, klik kanan pada game, menu dalam game, atau "Pengaturan" aplikasi.

## Semua, sistem, dan game
Pengaturan bertumpuk dengan urutan "Semua → Sistem → Game". Pilih di atas level yang ingin diubah. Level yang lebih tinggi bisa menggantikan nilai level di bawahnya. Item yang digantikan ditandai ●, dan ↺ membatalkannya. Contoh: jendela untuk semua, layar penuh hanya untuk satu game.

## Tab "Dasar"
| Kategori | Keterangan |
| Kontroler & keyboard | Kontrol pemain 1. Klik item lalu tekan tombol (`Esc` membatalkan, `Delete` menghapus) |
| Lokasi penyimpanan | Folder data simpanan, simpan cepat, dan tangkapan layar |
| Video | Jendela/layar penuh, ukuran jendela (1x/2x/3x/sesuaikan), rasio aspek |
| Audio | Volume, bisukan, perangkat keluaran |

## Tab "Lanjutan"
| Kategori | Keterangan |
| Kontroler & keyboard | Pemain 1–4, turbo dan kecepatannya, zona mati stik, pintasan. Kombinasi tombol (mis. `Alt+Enter`) didukung |
| Lokasi penyimpanan | Subfolder (tidak ada/per sistem/per game), simpan di sebelah ROM, jumlah slot, folder BIOS |
| Video | Resolusi dan refresh rate layar penuh, skala bilangan bulat, pemfilteran, shader (garis pindai/CRT), V-Sync |
| Audio | Sample rate, mode keluaran (WASAPI bersama/eksklusif), latensi, koreksi sinkron audio |
| Opsi core | Opsi milik core (mis. palet NES, rasio aspek, overclock). Muncul setelah game dijalankan sekali dengan core itu |

"Setel ulang tab ini" mengembalikan tab ke nilai bawaan untuk level yang dipilih.

# Pratinjau otomatis
Di tab "Main", pilih game lalu tunggu sebentar – cuplikan game mulai diputar di kanan atas. Core bawaan berjalan tanpa suara dan input, dan menampilkan demo setelah layar judul. Core bawaan sistem harus sudah terpasang.

| Item | Bawaan |
| Mulai | 0,3 detik setelah dipilih (tidak saat menggulir cepat) |
| Kecepatan | 4x |
| Lewati awal | 10 detik pertama (logo, dll.) |
| Ulang setelah | 60 detik |
| Suara / input | Tidak ada (data simpanan tidak diubah) |

Ubah nilai ini, atau matikan pratinjau, di "Pengaturan" → "Pratinjau otomatis".

## Sampul, layar judul, dan layar game
Tombol di bawah TV memilih apa yang ditampilkan: "Pratinjau", "Sampul", "Judul", atau "Dalam game". Pilihan Anda tetap tersimpan saat berganti sistem atau memulai ulang aplikasi.
Gambar diambil dari koleksi gambar libretro (libretro-thumbnails, yang juga dipakai RetroArch) dan dicari berdasarkan CRC ROM. Aplikasi tersambung ke internet saat gambar pertama kali ditampilkan (pertama kali untuk tiap sistem sedikit lebih lama) dan menyimpan gambar di `thumbnails` di folder pengaturan. Game yang tidak ada di koleksi menampilkan "Gambar tidak ditemukan".

## Cuplikan
- Saat pratinjau, "Simpan layar ini" di kanan bawah menyimpan saat itu sebagai cuplikan
- Klik kanan game → "Buat cuplikan untuk sistem ini…" menjalankan setiap ROM sistem di latar belakang dan menyimpan layar pada waktu tertentu (bawaan 30 detik). Game yang sudah punya cuplikan bisa dilewati
- Cuplikan ditampilkan sebelum pratinjau dimulai dan pada game yang layarnya tidak bergerak
- Disimpan sebagai `snapshots\<sistem>\<judul>.png` di folder pengaturan

> Menjalankan game saat pratinjau atau pembuatan cuplikan akan menghentikan pratinjau terlebih dahulu.

# Mengunduh dan memperbarui core
Buka "Pengaturan" → "Unduh / perbarui core bawaan".

- Daftar menampilkan sistem, ukuran, dan status setiap core (belum terpasang / terbaru / ada pembaruan)
- Pilih core dengan "Core sistem saya", "Belum terpasang", "Ada pembaruan", dll., lalu tekan "Unduh"
- "Perbarui semua" memperbarui semua core yang punya pembaruan

> Core diunduh dari situs resmi libretro. Core yang dipakai game yang sedang berjalan tidak bisa diperbarui.

# Pemecahan masalah
| Masalah | Yang perlu diperiksa |
| Tidak mau jalan / "tidak dapat memuat game" | Jika sistem butuh BIOS, periksa folder BIOS. Core lain mungkin berhasil |
| "OpenGL tidak tersedia" | Core memakai OpenGL (mis. N64). Perbarui driver grafis atau pilih core lain |
| Suara pecah atau tertinggal | Naikkan latensi atau aktifkan koreksi sinkron audio di "Pengaturan permainan" → "Lanjutan" → "Audio" |
| Gerakan patah-patah | Matikan V-Sync atau tutup aplikasi lain. Core berat seperti N64 butuh PC yang cepat |
| Kontroler tidak merespons | Kontroler yang dikenali tercantum di bagian atas "Pengaturan permainan". Sambungkan ulang jika tidak ada. Kontroler pertama adalah pemain 1 |
| Resolusi tidak kembali | Keluar dari game atau tekan `Esc` untuk kembali ke jendela |
| Tekanan pertama diabaikan | Beberapa game tidak menerima input selama beberapa detik setelah mulai. Tunggu sebentar |
| Tidak ada pratinjau otomatis | Pastikan core bawaan sistem terpasang dan pratinjau otomatis aktif di "Pengaturan". Pratinjau dijeda saat aplikasi di latar belakang |
""";

    public const string Rename = """
# Cara kerja penggantian nama
Aplikasi menghitung CRC32 (sidik jari isi file) setiap ROM dan membandingkannya dengan file DAT (daftar judul dan CRC32). Hanya file yang cocok yang diganti namanya menjadi nama yang benar dari DAT, apa pun namanya sekarang.

> Anda selalu memeriksa daftar sebelum mengganti nama, dan "Urungkan" mengembalikan seluruh proses setelahnya.

# Persiapan
## Mendapatkan file DAT
Gunakan satu DAT untuk setiap sistem: OfflineList (XML) atau format clrmamepro seperti No-Intro (XML atau teks). DAT boleh tetap di dalam ZIP-nya. DAT lama berkode Shift-JIS juga didukung.

## Mengatur sistem
Pilih sistem di kiri lalu atur hal berikut di "Pengaturan sistem".

| Item | Keterangan |
| File DAT | File DAT |
| Folder ROM | Folder berisi ROM (pisahkan dengan `;`) |
| Ekstensi | Ekstensi yang dibaca (mis. `.nes;.zip`) |
| Penanganan header | Apakah header iNES/FDS ikut dihitung di CRC32 (biasanya "Otomatis") |

Pembacaan dan perbandingan dimulai otomatis. Mulai kali kedua, file yang tidak berubah dilewati sehingga cepat.

# Tab "Ganti nama"
Beralih ke tab "Ganti nama" di atas untuk melihat tabel.

| Kolom | Keterangan |
| ✓ | Apakah diganti namanya (hanya baris "Perlu diganti" yang bisa dicentang) |
| Status | Hasil perbandingan (lihat di bawah) |
| Nama file saat ini | Nama sekarang |
| → Nama di DAT | Nama setelah diganti |
| CRC32 / ukuran / format | Informasi ROM |

## Status
| Status | Arti | Diganti namanya |
| Cocok | CRC32 cocok dan nama sudah benar | Tidak perlu |
| Perlu diganti | CRC32 cocok tetapi namanya berbeda | Ya |
| Duplikat | Sudah ada file untuk judul yang sama | Tidak |
| Tidak ada di DAT | CRC32 tidak ada di DAT | Tidak |
| Belum punya | Ada di DAT, tetapi Anda tidak punya filenya | ― |

# Mengganti nama langkah demi langkah
- Di tab "Ganti nama", periksa baris "Perlu diganti" (awalnya semua dicentang)
- Hapus centang pada yang tidak ingin diganti. Kotak di judul kolom mengubah semuanya
- Di kanan tampil "Sebelum" dan "Sesudah" untuk baris yang dipilih
- Tekan "Ganti nama" di bawah lalu konfirmasi dengan "Ya"
- Jumlahnya ditampilkan dan daftar diperbarui sendiri

> Hanya file yang CRC32-nya cocok dengan DAT yang diubah. File dilewati jika file dengan nama baru sudah ada.

## Nama ROM di dalam ZIP
Jika "Pengaturan" → "Ganti juga nama ROM di dalam file ZIP" aktif, ROM di dalam setiap ZIP diganti namanya bersama ZIP-nya.

## Karakter yang tidak diizinkan Windows
`\` `/` `:` `*` `?` `"` `<` `>` `|` diganti dengan karakter lebar penuh.

# Urungkan
"Urungkan" di bawah tab "Ganti nama" mengembalikan seluruh proses terakhir. Tekan lagi untuk mengembalikan proses sebelumnya (hingga 50 terakhir).

> "Urungkan" selalu mengembalikan proses terbaru, apa pun sistemnya. Konfirmasi menampilkan tanggal dan jumlah filenya.

# Fitur praktis
| Fitur | Cara pakai |
| Dimiliki / Semua / Belum punya | Menyaring daftar. "Belum punya" menampilkan game yang belum Anda miliki |
| Cari | Ketik di kotak pencarian untuk menyaring berdasarkan judul atau nama file. Hiragana dan katakana dianggap sama, dan judul Jepang dalam kanji juga bisa dicari dengan cara bacanya dalam kana |
| Bandingkan ulang | Gunakan setelah menambah atau menghapus ROM |
| Sembunyikan ekstensi | "Pengaturan" → "Sembunyikan ekstensi file (.zip dll.) di daftar judul" |
| Baca subfolder | "Pengaturan" → "Baca juga subfolder" |
| Hanya tampilkan nama DAT | Untuk arkade, yang emulatornya tidak jalan jika nama file diubah. Aktifkan di "Pengaturan sistem" untuk mempertahankan nama file dan menampilkan nama DAT di daftar |

# Pemecahan masalah
| Masalah | Yang perlu diperiksa |
| Tidak ada yang cocok | Pastikan DAT untuk sistem yang benar. Mengubah "Penanganan header" ke "Dengan header" atau "Tanpa header" bisa membantu |
| "File DAT tidak dapat dibaca" | Pastikan itu DAT OfflineList / No-Intro |
| "Duplikat" | Anda punya dua ROM atau lebih untuk judul yang sama. Pindahkan salah satunya ke folder lain |
| Dilewati dengan "(sudah ada)" | File dengan nama baru sudah ada. Tentukan mana yang disimpan lalu rapikan secara manual |
| Nama di dalam ZIP tidak berubah | Jika nama ZIP-nya sudah benar, nama di dalamnya dibiarkan |
""";
}
