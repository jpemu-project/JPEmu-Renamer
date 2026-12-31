# JPEmu Renamer

自分で吸い出したROMを **管理・リネーム・起動** まで1本で扱う、Windows用の無料・ポータブルなエミュレーターランチャーです。
A free, portable Windows emulator launcher that manages, renames (by CRC32 against No-Intro / OfflineList DATs) and plays your own ROM dumps with built-in libretro cores.

- 公式サイト / Website：**https://jpemu-project.github.io/**
- ダウンロード / Download：[最新版 / Latest release](../../releases/latest)（`JPEmuRenamer-win-x64.zip`、インストール不要）
- 日本語DAT / Japanese DATs：[公式サイトで配布](https://jpemu-project.github.io/#download)

## 最新版（2.0）でできること

- **148機種**に対応（ScummVM・Doom・Quake などの昔のパソコンのゲーム、TIC-80・WASM-4・Vircon32・LowRes NX、アーケードのCPS1〜3・NAOMI・アトミスウェイブ・Model 3・ST-V・Hikaru・DICE、RPGツクール2000/2003のゲーム、MSX2+・MSX turbo R を含む。PS Vita・Xbox・Xbox 360 は外部エミュレーターで起動。ファミコンからプレイステーション2・プレイステーション3・ゲームキューブ・Wii・Wii U・ドリームキャスト・PSP、アタリ・3DO・PC-FX、MSX・PC-8801・PC-9801・X68000・FM TOWNS などのパソコンまで）。表示は**16言語**、テーマは7種類
- **BIOS**：exe と同じフォルダの `bios` に入れるだけ。名前が違っても中身で見分けて使い、機種の設定で必要なファイルとあるかどうかを確認できる
- **パッケージ・タイトル・ゲーム画面**：TVの下のボタンで、自動プレビューのかわりにパッケージなどの画像を表示。画像は libretro の画像集から ROM の CRC で探して自動で取ってくる（所有している ROM の分をまとめて取ることも可）
- **インターネットにつなぐ**：DS・ドリームキャスト・PSP の機種の設定に、有志が運営するサーバーを使うネット機能の切り替えを用意（遊べるかはゲームとサーバーによる）
- **持ち運び**：「持ち運びの基準フォルダ」を決めると、exe のフォルダの外にある ROM・DAT・BIOS も、フォルダごと USB メモリなどにコピーしてそのまま使える（読み込み済みの ROM も読み直しにならない）
- **改造コード**：ゲーム一覧の右クリック、または遊んでいる最中のメニュー（F1）から、ゲームごとに改造コード（Game Genie・Pro Action Replay・GameShark・Action Replay など）を登録して ON/OFF できる。コード集は同梱しない
- **ROM管理**：機種ごとにROMフォルダとDAT（OfflineList形式、または No-Intro などの clrmamepro 形式。ZIPのままでも可）を登録し、CRC32を計算して照合（ZIP・7z・RAR 内のROM、iNES/FDSヘッダー込み・除外の両方に対応。分割・パスワード付きの圧縮ファイルは対象外）
- **未所有の表示**：DATにあって手元に無いタイトルも一覧に表示（すべて／所有のみ／未所有のみ）。左の機種一覧に所有／未所有の本数を表示
- **評価**：一覧の☆を押して、ゲームに★1〜★3を付けられる。「評価順」に並べ替えると、★の多いゲームから順に出る。リネームしても評価は残る
- **並び替え**：あいうえお順・評価順・発売日順・メーカー順・ジャンル順・価格順・状態順。発売地域の国旗も表示
- **リネーム**：CRC32が一致したファイルだけをDATの名前に変更。ZIP内のROM名も変更可。実行前に一覧で確認、「元に戻す」で1回分を丸ごと戻せる。DATに無いファイルや重複ファイルは、指定したフォルダへ移動できる
- **自動プレビュー**：タイトルを選ぶと、テレビ風の画面でゲームの冒頭を早送りで流す。自分で撮ったスクリーンショットも表示できる
- **ツール**：ゲームリストの保存（全部／所有／未所有）、全ROMの一括解凍・圧縮、内蔵コアの一括ダウンロード・更新
- **内蔵コアで起動**：libretroコアをアプリ内で動かして遊べる（外部エミュレーター不要）
  - コアは機種ごとに候補から選び、libretro公式の配布サイトから利用者の操作でダウンロード（アプリには同梱しない）
  - ウィンドウ／全画面、表示サイズ（等倍〜3倍・画面に合わせる）、縦横比、整数倍拡大、補間、走査線・CRT風シェーダー、垂直同期
  - キーボードとゲームパッド（SDL2：XInput・DirectInput・Switch Proコントローラー・DualSenseなど）、プレイヤー1〜4、連射、振動、ホットキー
  - バッテリーバックアップの自動保存、クイックセーブ・クイックロード（Alt+F2・Alt+F3、スロット切り替え）、スクリーンショット、倍速（2倍・3倍・4倍・最速）、スロー（0.75倍・0.5倍・0.25倍）
  - プレイ中のメニュー（F1）から設定を変えるとその場で反映。設定は「全体→機種→ゲーム」の順に上書きでき、コア固有の設定も変更可
  - OpenGLで描画するコア（N64など）にも対応
- **外部exeで起動**：機種ごとに外部exe（エミュレーター）と引数（`{rom}` `{romdir}` `{romname}`）を指定して起動。右クリックで起動方法を切り替え可
- **表示**：16言語（日本語・英語ほか）、7種類のテーマ（Light Mode・Dark Mode・Aqua Blue・Solid Metal・Bitter Choco・Strawberry Choco・China Red）、表示倍率75〜200%（Ctrl＋マウスホイール）、文字サイズ変更、ウィンドウ位置の記憶
- **機種アイコン**：テーマの色の水玉に、描き起こしの実機の絵（全148機種。線画9種にも変更可）。自作アイコン画像（PNG/ICO/JPG）も可
- **パソコン系の機種**：キーボードをそのままゲームに送る（メニューは F12）。Amiga・X68000・PC-9801 などでは、ゲーム画面をクリックするとマウスも使える。ディスクが2枚以上のゲームは、メニューから入れ替えられる
- **ポータブル**：設定やセーブはexeの横の `data\` に保存。フォルダごとUSBメモリに入れて持ち運べる
- **ヘルプ**：アプリ内に使い方の説明（F1）

日本で発売されたゲームのタイトルを日本語で収めたDATを[公式サイト](https://jpemu-project.github.io/)で配布しています。ダウンロードして、「機種の設定」でDATとして指定してください。

## 使い方

1. [Releases](../../releases) または Actions の成果物から `JPEmuRenamer-win-x64.zip` をダウンロードして展開
2. `JPEmuRenamer.exe` を起動（インストール不要）
3. 「機種の設定」でDATファイル（OfflineList形式、または No-Intro などの clrmamepro 形式）とROMフォルダを指定
4. 「リネーム」タブで照合結果を確認し、「リネームを実行」
5. 「プレイ」タブでタイトルを選んで「起動」。初めて使うコアは、その場でダウンロードするか確認します

BIOSが必要な機種（ディスクシステム、メガCD、PCエンジンCD-ROM²、ネオジオなど）は、プレイ設定の「BIOSフォルダ」（既定は設定フォルダの `system`）にBIOSファイルを置いてください。

設定やコア、セーブデータは、exeと同じフォルダの `data\` に保存されます。フォルダごとUSBメモリなどに入れて持ち運べます（ポータブル版）。exeのフォルダの中にあるROMやDATなどの場所は相対パスで覚えるので、USBメモリのドライブ文字が変わってもそのまま使えます。1.1.0 までの `%APPDATA%\JPEmuRenamer` の設定は、初めて起動したときに自動で引き継ぎます（元のフォルダは残ります）。exeのフォルダに書き込めないとき（Program Files など）は、これまでどおり `%APPDATA%\JPEmuRenamer` を使います。

## ビルド

.NET 8 SDK（Windows）で次を実行します。

```
dotnet publish src/JPEmuRenamer/JPEmuRenamer.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish
```

`main` へのpushで GitHub Actions が自動ビルドし、`v*` のタグを付けると Releases にzipを添付します。

## ライセンス

GPL-3.0-or-later（[LICENSE](LICENSE)）。

利用しているライブラリ：CommunityToolkit.Mvvm（MIT）、System.IO.Hashing（MIT）、NAudio（MIT）、Silk.NET（MIT）、SDL2（zlib。配布の zip に SDL2.dll を同梱）、SharpCompress（MIT）。
内蔵コア（libretroコア）はアプリに含まれず、利用者がダウンロードしたものを使います。各コアのライセンスはそれぞれのコアに従います。
アプリアイコンとロゴの画像は、Dancing Script（SIL Open Font License 1.1）で描いた文字を画像化したものです（`tools/make_icon.py`）。
BIOSの指紋の表（`src/JPEmuRenamer/Emulation/BiosHashes.txt`）は、libretro の [libretro-database](https://github.com/libretro/libretro-database) の `dat/System.dat` から作ったもので、[CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/) に従います（`tools/gen-bioshashes.ps1`）。
