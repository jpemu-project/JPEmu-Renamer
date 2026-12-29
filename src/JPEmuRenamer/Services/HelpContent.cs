// JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
namespace JPEmuRenamer.Services;

/// <summary>
/// ヘルプ（マニュアル）の本文。簡単な書式で書き、HelpWindow で表示する。
/// # 見出し、## 小見出し、- 箇条書き、| 表 |（1行目は見出し）、&gt; 補足、**太字**、`キー`
/// </summary>
public static class HelpContent
{
    // 日本語・英語以外のマニュアルは Services\Lang の Help.*.cs にある
    public static string Play(string lang) => lang switch
    {
        "ja" => PlayJa, "zh" => HelpZh.Play, "ko" => HelpKo.Play, "fr" => HelpFr.Play, "it" => HelpIt.Play,
        "es" => HelpEs.Play, "pt" => HelpPt.Play, "ru" => HelpRu.Play, "zh-Hant" => HelpZhHant.Play,
        "de" => HelpDe.Play, "pl" => HelpPl.Play, "tr" => HelpTr.Play, "id" => HelpId.Play, "vi" => HelpVi.Play, "th" => HelpTh.Play, _ => PlayEn
    };

    public static string Rename(string lang) => lang switch
    {
        "ja" => RenameJa, "zh" => HelpZh.Rename, "ko" => HelpKo.Rename, "fr" => HelpFr.Rename, "it" => HelpIt.Rename,
        "es" => HelpEs.Rename, "pt" => HelpPt.Rename, "ru" => HelpRu.Rename, "zh-Hant" => HelpZhHant.Rename,
        "de" => HelpDe.Rename, "pl" => HelpPl.Rename, "tr" => HelpTr.Rename, "id" => HelpId.Rename, "vi" => HelpVi.Rename, "th" => HelpTh.Rename, _ => RenameEn
    };

    private const string PlayJa = """
# はじめに
JPEmu Renamer は、自分で吸い出したROMを管理し、そのまま遊べるランチャーです。遊ぶときは、アプリに内蔵したエミュレーター（内蔵コア）か、自分で用意したエミュレーター（外部exe）を使います。

## 遊ぶまでの流れ
- 最初は機種がありません。左下の「＋ 機種を追加」で、機種を好きな名前で作ります（例：ファミコン、Famicom）
- 作った機種を選び、「機種の設定」でROMフォルダを指定します
- 上の「プレイ」タブで、遊びたいタイトルを選びます
- 「▶ 起動」を押します。初めて使うコアは、その場でダウンロードするか確認が出ます
- 遊び終わったら `Esc` でランチャーに戻ります

> ROMは、自分が持っているソフトから吸い出したものを使ってください。

# 機種の設定
左の一覧で機種を選び、右上の「機種の設定」を開きます。新しい機種は「＋ 機種を追加」で増やせます。「候補から選ぶ」で機種を選ぶと、拡張子・アイコン・内蔵コアが自動で入ります。

| 項目 | 内容 |
| ハード名 | 一覧に表示する名前 |
| アイコン | 機種一覧のアイコン（色はテーマに合わせて変わります）。自作の画像（PNG/ICO/JPG）も使えます |
| アーケード | 「ファイル名は変えず、表示名だけDATの名前にする」機種は、ROMセットのZIPの名前（例：sf2.zip）でDATと照合します。未所有には、クローン（地域違い・版違い）を除いた親のゲームだけを出します |
| 外部エミュレーター | PS Vita・Xbox・Xbox 360 は内蔵コアでは動きません。Vita3K・xemu・Xenia などを自分で用意し、「外部exe」に指定してください（候補から選ぶと引数が入ります） |
| DATファイル | リネームに使うタイトル一覧（OfflineList / No-Intro形式）。遊ぶだけなら空でもかまいません |
| ROMフォルダ | ROMを置いたフォルダ。複数あるときは `;` で区切ります |
| 対象拡張子 | 読み込むファイルの拡張子（例：`.nes;.zip`） |
| 既定の起動方法 | 内蔵コアか外部exeか |
| 内蔵コア | この機種で使うコア。「ダウンロード」「更新」で取得します |
| 外部exe・引数 | 外部のエミュレーターで遊ぶときに指定します |

## RPGツクール 2000・2003 のゲーム
ゲームのフォルダ（`RPG_RT.ldb` があるフォルダ）を、ゲームごとに ROM フォルダの中へ置き、「設定」→「サブフォルダの中のROMも読み込む」をオンにしてください。一覧にはフォルダの名前が出ます。ゲームを ZIP に固めて置くこともできます。
RTP（ランタイムパッケージ）を使うゲームは、BIOSフォルダの `rtp\2000` か `rtp\2003` に RTP の中身を入れてください。`RPG_RT.ldb` は、名前を変えたり、DATに無いファイルとして移動したりしません。

## ScummVM・Doom・Quake
ゲームのフォルダを ROM フォルダの中へ置き、上と同じように「サブフォルダの中のROMも読み込む」をオンにしてください。
- ScummVM：ゲームのフォルダの中に、`ゲーム名.scummvm` という空のファイルを作ってください。一覧にはこのファイルが出て、ゲームの種類はコアが見分けます。
- Doom：`.wad` のファイルを置きます。追加データの WAD は、本体の WAD（`doom2.wad` など）と同じフォルダに入れてください。
- Quake：`pak0.pak` の入った `id1` フォルダを、名前を変えずにそのまま置いてください。

`.scummvm` と `.pak` は、DATに無いファイルとして移動したり、圧縮したりしません。

## Wii U
内蔵コア（Cemu）で遊べます。OpenGL 4.5 に対応したグラフィックが必要で、とても重いので、性能の高いパソコン向けです。クイックセーブは使えません。
- 対応するファイルは `.wua`・`.wud`・`.wux`・`.iso`・`.rpx` です。`.rpx` は、`code`・`content`・`meta` の入ったゲームのフォルダをそのまま置き、「サブフォルダの中のROMも読み込む」をオンにしてください。
- 暗号化されたゲームには鍵が必要です。BIOSフォルダの `Cemu\keys.txt` に書くか、ゲームと同じ名前の `.key` ファイルを隣に置いてください。
- 外部の Cemu で遊ぶときは、「既定の起動方法」を外部exeにします。

## PS3
内蔵コア（RPCS3）で遊べます。OpenGL 4.5 に対応したグラフィックが必要で、Wii U よりさらに重いので、性能の高いパソコン向けです。クイックセーブと自動プレビューは使えません。
- 本体ソフト `PS3UPDAT.PUP` が必要です。プレイステーションの公式サイトからダウンロードし、BIOSフォルダに置いてください。初めての起動では本体ソフトを入れるので、時間がかかります。
- 対応するゲームは、`.iso`、`.pkg`、フォルダ形式です。フォルダ形式は、ゲームのフォルダ（`PS3_DISC.SFB` か `PARAM.SFO` のあるフォルダ）をそのまま置き、「サブフォルダの中のROMも読み込む」をオンにしてください。
- 暗号化された `.iso` は、同じ名前の `.dkey` か `.key` ファイルを隣に置いてください。`.pkg` のゲームのライセンス（`.rap`）も隣に置きます。

## MSX2+・MSX turbo R
コアは openMSX を使います。MSX2+ は、無料の BIOS（C-BIOS）で動くので、BIOS は要りません。turbo R は、本物の本体ROM（FS-A1GT）を BIOSフォルダの `openmsx\share\systemroms` に入れてください（ファイル名は自由）。無いと、C-BIOS の MSX2+ で起動します。

## インターネットにつなぐ（DS・ドリームキャスト・PSP）
「機種の設定」の「インターネットにつなぐ（オンライン対応）」をオンにすると、有志が運営するサーバーを使って、昔のネット機能で遊べることがあります。
- ニンテンドーDS：ニンテンドーWi-Fiコネクションの代わりのサーバーにつなぎます。コアは melonDS DS を使います。
- ドリームキャスト：DCNet（ドリームキャスト用のネット接続）を使います。
- PSP：アドホック通信を、ネット上の通信サーバー（socom.cc）を通して行います。一緒に遊ぶ相手も同じ設定が必要です。
遊べるかはゲームとサーバーによります。相手やサーバーに IP アドレスが伝わります。Windows のファイアウォールの確認が出たら「アクセスを許可する」を選んでください。

## BIOSが必要な機種
ディスクシステム、メガCD、PCエンジン CD-ROM²、セガサターン、ネオジオなどは、BIOSファイルが必要です。必要なファイル名と、あるかどうかは「機種の設定」の内蔵コアの下に表示されます。BIOSは、その名前のまま「プレイ設定」→「詳細」→「BIOSフォルダ」に直接入れてください（既定はアプリと同じフォルダの `bios`。アプリを起動すると自動で作られ、「機種の設定」の「BIOSフォルダを開く」で開けます）。コアがサブフォルダ（`Mupen64plus` など）に探すファイルも、起動するときにアプリが写すので、すべて1つのフォルダで管理できます。

# ゲームを起動する
## 起動のしかた
- タイトルを選んで「▶ 起動」を押す
- タイトルをダブルクリックする
- タイトルを選んで `Enter` を押す

## 起動方法を切り替える
タイトルを右クリックすると「内蔵コアで起動」「外部exeで起動」を選べます。既定の起動方法は「機種の設定」で変えられます。外部exeを指定したときに「既定の起動方法を外部exeにしますか？」と聞かれ、「いいえ」なら内蔵コアのままです。

## ゲームに評価を付ける
一覧の「評価」にある☆を押すと、そのゲームに★1〜★3の評価を付けられます。同じ★をもう一度押すと消えます。タイトルの右クリック →「評価」からも付けられます。「並び替え」→「評価順」を選ぶと、★の多いゲームから順に並びます。評価はリネームしても消えません。

## 一覧とフォントを見やすくする
長いタイトルが途中で切れるときは、一覧の上の「表示」で「メーカー」「評価」「状態」の列を消すと、タイトルを広く見せられます。

画面の文字は「設定」→「フォント」で5種類から選べます。選ぶとすぐに変わります。フォントに入っていない文字は、別のフォントで表示します。

## 外部exeの引数
| 書き方 | 置き換わる内容 |
| `{rom}` | ROMのフルパス |
| `{romdir}` | ROMがあるフォルダ |
| `{romname}` | ROMのファイル名（拡張子なし） |

# プレイ中の操作
## キーボードの標準の配置
A/B などの名前は、スーパーファミコンのボタン配置（右がA、下がB）です。

| 操作 | キー |
| 十字キー | `↑` `↓` `←` `→` |
| A / B | `X` / `Z` |
| X / Y | `S` / `A` |
| L / R | `Q` / `W` |
| L2 / R2 | `E` / `R` |
| セレクト / スタート | `右Shift` / `Enter` |

## ゲームパッド
接続したパッドは自動で認識し、標準の配置を割り当てます。Xbox系（XInput）、汎用USBパッド（DirectInput）、Switch Proコントローラー、DualSenseなどに対応しています。プレイヤー1には1番目に接続したパッド、プレイヤー2には2番目のパッドが対応します。左スティックでも十字キーの操作ができます。振動に対応したゲームではパッドが振動します。

## ホットキー
| 操作 | キー | パッド |
| メニュー | `F1` | Back＋Start の同時押し（Xbox のパッドでは ビュー＋メニュー） |
| 倍速（押している間） | `Tab` | |
| 倍速（押すたびに入・切） | `F8` | Back＋R1（RB）の同時押し |
| スロー（押すたびに入・切） | `F9` | Back＋L1（LB）の同時押し |
| クイックセーブ | `Alt+F2` | |
| クイックロード | `Alt+F3` | |
| スロット − / ＋ | `F6` / `F7` | |
| スクリーンショット | `F12` | |
| 全画面の切り替え | `F11` または `Alt+Enter` | |
| 一時停止 | `P` | |
| リセット | `F10` × 2 | |
| 終了 | `Esc` | |

> キーやパッドの割り当ては「プレイ設定」で自由に変えられます。全画面で `Esc` を押すと、まずウィンドウに戻ります。

> 倍速の速さは「プレイ設定」の「詳細」で、2倍・3倍・4倍・最速から選べます（最初は2倍）。使っていないボタンを割り当てて、押している間だけ倍速にすることもできます。倍速の間は音が消え、画面の右上に印が出ます。重い機種では、選んだ速さまで出ないことがあります。ネット対戦の間は使わないでください。

> スローは、ゲームをゆっくり進めます。速さは「プレイ設定」の「詳細」で、0.75倍・0.5倍・0.25倍から選べます（最初は0.5倍）。ボタンを割り当てて、押している間だけスローにすることもできます。スローの間も音は消えます。倍速とスローは、あとから入れたほうに切り替わります。

## パソコン系の機種（キーボード）
MSX・PC-8801・PC-9801・X68000・X1 などのパソコン系の機種では、キーボードがそのままゲームに送られます（BASIC の入力や、キーボードで操作するゲームのため）。

| 操作 | キー |
| メニュー | `F12`（パッドは Back＋Start の同時押し） |
| 全画面の切り替え | `F11` |

- クイックセーブ（`Alt+F2`）・クイックロード（`Alt+F3`）など Alt と組み合わせたキーは使えます。ほかのホットキーはメニューから使ってください。ゲームパッドは、そのままジョイスティックとして使えます。
- Amiga・X68000・PC-9801・FM TOWNS・Atari ST・マッキントッシュ・MS-DOS では、ゲーム画面をクリックするとマウスをゲームで使えます。F12 でメニューを開くか、ほかのウィンドウに切り替えると戻ります。
- ディスクが2枚以上のゲームは、ディスクのファイル名を1行に1つずつ書いた `.m3u` ファイルを作って起動すると、メニューの「ディスクを入れ替える」で入れ替えられます。
- BIOS（ROM）は、機種の設定に表示される名前のまま、BIOSフォルダに直接置いてください。サブフォルダに分ける必要はありません。
# プレイ中のメニュー
`F1`（またはパッドの Back＋Start の同時押し）でメニューを開くと、ゲームが一時停止します。`↑` `↓` で選び、`Enter`（パッドのA）で決定、`Esc`（パッドのB）で閉じます。

| 項目 | 内容 |
| ゲームに戻る | メニューを閉じます |
| クイックセーブ / ロード | いまのスロットに保存・読み込みします |
| スロットを変える | 保存先のスロットを順に切り替えます |
| 倍速 | 選ぶたびに 切 → 2倍 → 3倍 → 4倍 → 最速 と変わります。このゲームを閉じるまで続きます |
| スロー | 選ぶたびに 切 → 0.75倍 → 0.5倍 → 0.25倍 と変わります。このゲームを閉じるまで続きます |
| スクリーンショット | ゲーム画面をPNGで保存します |
| 全画面 / ウィンドウ | 表示を切り替えます |
| プレイ設定… | 遊びながら設定を変えられます。変えた内容はその場で反映されます |
| リセット | ゲームをリセットします |
| 終了してランチャーに戻る | ゲームを終了します |

# セーブとクイックセーブ
## セーブ（バッテリーバックアップ）
ゲーム内でセーブしたデータは自動で保存されます（約10秒ごとと、終了したとき）。次に起動すると自動で読み込みます。

## クイックセーブ
ゲームのその瞬間の状態をまるごと保存します。`Alt+F2` で保存、`Alt+F3` で読み込み、`F6` / `F7` でスロット（既定は0〜9の10個）を切り替えます。

## 保存先
| 種類 | 既定の保存先 |
| セーブ | 設定フォルダの `saves\機種名` |
| クイックセーブ | 設定フォルダの `states\機種名` |
| スクリーンショット | 設定フォルダの `screenshots\機種名` |

設定フォルダは、exeと同じフォルダの `data` です。フォルダごとUSBメモリなどに入れて持ち運べます（exeのフォルダに書き込めないときは `%APPDATA%\JPEmuRenamer`）。保存先は「プレイ設定」で変えられます。
exeのフォルダの外にある ROM・DAT・BIOS も持ち運びたいときは、「設定」の「持ち運びの基準フォルダ」で、exeのフォルダを含む上のフォルダ（全部をまとめて入れているフォルダ）を選んでください。その中の場所は exe からの相対パスで保存されるので、USB メモリに丸ごとコピーしてもそのまま使え、読み込み済みの ROM も読み直しになりません。

# プレイ設定
「プレイ」タブの「プレイ設定」ボタン、タイトルの右クリック、プレイ中のメニュー、アプリの「設定」から開けます。

## 全体・機種・ゲーム
設定は「全体 → 機種 → ゲーム」の順に重なります。画面上部で編集する層を選びます。下の層で決めた値を、上の層で上書きできます。上書きした項目には ● が付き、↺ で上書きをやめられます。たとえば「全体はウィンドウ表示、このゲームだけ全画面」のような使い分けができます。

## 基本タブ
| 分類 | 内容 |
| コントローラー・キーボード | プレイヤー1の割り当て。変えたい項目をクリックして、パッドのボタンかキーを押します（`Esc` で取り消し、`Delete` で削除） |
| 保存先 | セーブ・クイックセーブ・スクリーンショットのフォルダ |
| 画面 | ウィンドウ/全画面、表示サイズ（等倍・2倍・3倍・画面に合わせる）、縦横比 |
| 音声 | 音量、ミュート、出力デバイス |

## 詳細タブ
| 分類 | 内容 |
| コントローラー・キーボード | プレイヤー1〜4の割り当て、連射、連射の速さ、スティックのデッドゾーン、ホットキー。キーボードは同時押し（例：`Alt+Enter`）も割り当てられます |
| 保存先 | フォルダの分け方（分けない/機種ごと/ゲームごと）、セーブをROMと同じフォルダに保存、スロット数、BIOSフォルダ |
| 画面 | 全画面時の解像度とリフレッシュレート、整数倍拡大、補間（くっきり/なめらか）、シェーダー（走査線/CRT風）、垂直同期 |
| 音声 | サンプリングレート、出力方式（WASAPI共有/排他）、遅延、音ずれ補正 |
| コア固有 | コアが持つ設定（例：NESのパレット、画面の縦横比、オーバークロック）。一度そのコアで起動すると表示されます |

各タブの「このタブを初期設定に戻す」で、いま選んでいる層のそのタブの設定を元に戻せます。

# 自動プレビュー
「プレイ」タブでタイトルを選んで少し止まると、右上でそのゲームの映像が自動で流れます。内蔵コアを音・入力なしで動かし、タイトル画面のあとに始まるデモを見せます。プレビューには、その機種の内蔵コアがダウンロードされている必要があります。

| 項目 | 既定値 |
| 再生を始めるまで | 選んで0.3秒止まったら（カーソルを連打している間は始めません） |
| 再生速度 | 4倍速 |
| 冒頭を飛ばす長さ | 起動から10秒（メーカーロゴなどを飛ばします） |
| 冒頭から繰り返すまで | 60秒 |
| 音・入力 | なし（セーブデータにも触れません） |

これらはアプリの「設定」→「自動プレビュー」で変えられます。オフにすることもできます。

## パッケージ・タイトル・ゲーム画面
TVの下のボタンで、TVに出すものを「プレビュー」「パッケージ」「タイトル」「ゲーム画面」から選べます。選んだものは、機種を替えてもアプリを終了しても覚えています。
パッケージなどの画像は、RetroArch と同じ libretro の画像集（libretro-thumbnails）から、ROMのCRCで探して取ってきます（初めて表示するときにインターネットにつなぎます。その機種で初めてのときは少し時間がかかります）。取ってきた画像は設定フォルダの `thumbnails` に保存し、次からはそれを表示します。画像集に無いゲームは「画像が見つかりませんでした」と出ます。

## スナップショット
- プレビュー中に右下の「この画面を保存」を押すと、その瞬間をスナップショットとして保存します
- タイトルの右クリック →「この機種のスナップショットを一括作成…」で、機種内の全ROMを裏で順に起動し、指定の時点（既定は30秒）の画面をまとめて保存します。スナップショットがあるタイトルは飛ばせます
- スナップショットは、プレビューが始まるまでの間と、画面がしばらく動かないゲーム（デモが流れないゲーム）で表示されます
- 保存先は設定フォルダの `snapshots\機種名\タイトル名.png` です

> プレビューやスナップショットの一括作成の最中にゲームを起動すると、先にプレビューを止めてから起動します。

# 内蔵コアの一括ダウンロード・更新
アプリの「設定」→「内蔵コアの一括ダウンロード・更新…」で開きます。

- コアの一覧に、使う機種、大きさ、状態（未ダウンロード/最新/更新あり）が表示されます
- 「登録済みの機種のコア」「未ダウンロードのコア」「更新があるコア」などでまとめて選び、「ダウンロード」を押します
- 「更新をすべて適用」で、更新があるコアをまとめて最新版にします

> コアは libretro 公式の配布サイトからダウンロードします。遊んでいる最中のコアは更新できません。

# 困ったとき
| 症状 | 確認すること |
| 起動できない・「ゲームを読み込めませんでした」 | BIOSが必要な機種なら、BIOSフォルダにファイルがあるか確認してください。別のコアに切り替えると動くこともあります |
| 「OpenGLを使えませんでした」 | N64などOpenGLで描画するコアです。グラフィックドライバーを更新するか、別のコアを選んでください |
| 音が途切れる・遅れる | 「プレイ設定」→「詳細」→「音声」の遅延を大きくするか、音ずれ補正をオンにしてください |
| 動きがカクカクする | 垂直同期をオフにするか、ほかのアプリを閉じてください。N64などの重いコアは性能の高いPCが必要です |
| パッドが反応しない | 「プレイ設定」の上に、認識したパッドが表示されます。表示されないときは接続し直してください。1台目のパッドがプレイヤー1です |
| 全画面の解像度が戻らない | ゲームを終了するか、`Esc` でウィンドウに戻すと元の解像度に戻ります |
| ゲームの最初のボタン入力が効かない | 起動直後の数秒間は入力を受け付けないゲームがあります。少し待ってから押してください |
| 自動プレビューが流れない | その機種の内蔵コアがダウンロードされているか、「設定」で自動プレビューがオンになっているか確認してください。アプリが裏に回っている間は止まります |
""";

    private const string RenameJa = """
# リネームのしくみ
ROMの中身からCRC32（ファイルの指紋のような値）を計算し、DATファイル（タイトルとCRC32の一覧）と照らし合わせます。一致したファイルだけを、DATに書かれた正しい名前に変更します。ファイル名がどんなにバラバラでも、中身が同じなら正しく判定できます。

> リネームの前には必ず一覧で確認でき、実行したあとも「元に戻す」で1回分を丸ごと戻せます。

# 準備
## DATファイルを用意する
DATファイルは、OfflineList形式（XML）と、No-Intro などの clrmamepro 形式（XML・テキスト）を使えます。ZIPに入ったままでも読めます。機種ごとに用意してください。古いShift-JISのDATにも対応しています。

## 機種を設定する
左の機種一覧で機種を選び、「機種の設定」で次を指定します。

| 項目 | 内容 |
| DATファイル | 用意したDATファイル |
| ROMフォルダ | ROMを置いたフォルダ（複数は `;` で区切る） |
| 対象拡張子 | 読み込む拡張子（例：`.nes;.zip`） |
| ヘッダーの扱い | iNES・FDSなどのヘッダーをCRC32の計算に含めるか（ふつうは「自動」） |

設定すると、ROMの読み込みと照合が自動で始まります。2回目からは変わっていないファイルの計算を省くので、すぐ終わります。

# リネームタブの見方
上の「リネーム」タブに切り替えると、管理表が表示されます。

| 列 | 内容 |
| ✓ | リネームするかどうか（名前違いのものだけ選べます） |
| 状態 | 照合の結果（下の表） |
| 現在のファイル名 | いまのファイル名 |
| → DAT上の名前 | リネーム後のファイル名 |
| CRC32・サイズ・形式 | ROMの情報 |

## 状態の意味
| 状態 | 意味 | リネーム |
| 一致 | CRC32が一致し、名前もDATと同じ | 不要 |
| 名前違い | CRC32が一致し、名前がDATと違う | 対象 |
| 重複 | 同じタイトルのファイルがすでにある | しない |
| DATに無し | DATにCRC32が載っていない | しない |
| 未所有 | DATにあるが、手元にファイルが無い | ― |

# リネームの手順
- 「リネーム」タブで、「名前違い」の行を確認します（最初はすべてにチェックが入っています）
- リネームしたくない行はチェックを外します。見出しのチェックで、まとめて切り替えられます
- 右側に選んだ行の「変更前」と「変更後」が表示されるので、内容を確かめます
- 下の「リネームを実行」を押し、確認で「はい」を選びます
- 終わると件数が表示され、一覧が自動で更新されます

> CRC32がDATと一致したファイルだけを変更します。同じ名前のファイルがすでにある場合はスキップします。

## ZIPの中のROM名
「設定」→「ZIP内のROM名もリネームする」がオンのときは、ZIPファイルの名前と一緒に、中のROMの名前もDATの名前に変えます。

## Windowsで使えない文字
`\` `/` `:` `*` `?` `"` `<` `>` `|` は、同じ形の全角文字に置き換えます。

# 元に戻す
「リネーム」タブの下の「元に戻す」で、最後に実行したリネームを1回分まるごと元に戻せます。もう一度押すと、その前の回を戻せます（直近50回分まで）。

> 「元に戻す」は機種に関係なく、最後に実行した回が対象です。確認画面に日時と件数が表示されます。

# 便利な機能
| 機能 | 使い方 |
| すべて / 所有のみ / 未所有のみ | 一覧の上で、表示するタイトルを絞り込みます。未所有のみで、まだ持っていないタイトルが分かります |
| 検索 | 上の検索欄に入力すると、タイトルとファイル名で絞り込みます。ひらがなとカタカナは区別しません。漢字のタイトルは、読みがなでも探せます（例：「でんせつ」で「桃太郎伝説」） |
| 再照合 | ROMを追加・削除したあとに押すと、読み込み直します |
| 拡張子を表示しない | 「設定」→「タイトル一覧でファイル名の拡張子を表示しない」 |
| サブフォルダも読み込む | 「設定」→「サブフォルダの中のROMも読み込む」 |
| 表示名だけDATの名前にする | アーケード系のように、ファイル名を変えるとエミュレーターで動かなくなる機種向けです。「機種の設定」でオンにすると、ファイル名は変えずに一覧の表示だけDATの名前にします |

# 困ったとき
| 症状 | 確認すること |
| 照合が0件になる | DATファイルの機種が合っているか確認してください。「ヘッダーの扱い」を「ヘッダー込み」や「ヘッダー除外」に変えると一致することがあります |
| 「DATファイルを読み込めませんでした」 | OfflineList / No-Intro形式のDATか確認してください |
| 「重複」になる | 同じタイトルのROMが2つ以上あります。片方を別のフォルダに移してください |
| 「（既存あり）」でスキップされた | リネーム後の名前のファイルがすでにあります。どちらを残すか決めてから、手で整理してください |
| ZIPの中の名前が変わらない | ZIPファイルの名前がすでに正しい場合、中の名前は変わりません |
""";

    private const string PlayEn = """
# Getting started
JPEmu Renamer manages ROMs you dumped yourself and lets you play them right away, using either the built-in emulator (built-in core) or an emulator you provide (emulator exe).

## From setup to playing
- There are no systems at first. Use "+ Add system" at the bottom left to create one with any name (e.g. Famicom, NES)
- Select it and set its ROM folder in "System settings"
- On the "Play" tab, choose a title
- Press "▶ Launch". If the core is not installed yet, you are asked whether to download it
- Press `Esc` to return to the launcher

> Use ROMs dumped from software you own.

# System settings
Choose a system on the left and open "System settings" at the top right. Add systems with "+ Add system". Choosing a preset fills in extensions, icon and built-in core.

| Item | Description |
| System name | Name shown in the list |
| Icon | Icon in the system list (its color follows the theme). Custom images (PNG/ICO/JPG) are supported |
| Arcade | Systems set to "Keep file names; show DAT names only" match DAT entries by ROM set ZIP name (e.g. sf2.zip). Missing games list only parent sets, not clones (regional or revised versions) |
| External emulators | PS Vita, Xbox and Xbox 360 do not run on built-in cores. Get an emulator such as Vita3K, xemu or Xenia yourself and set it as the external exe (choosing a preset fills in the arguments) |
| DAT file | Title list used for renaming (OfflineList / No-Intro format). Optional if you only play |
| ROM folders | Folders containing ROMs. Separate several with `;` |
| Extensions | Extensions to read (e.g. `.nes;.zip`) |
| Default launch method | Built-in core or emulator exe |
| Built-in core | Core used for this system. Get it with "Download" / "Update" |
| Emulator exe / arguments | Used when playing with an external emulator |

## RPG Maker 2000 / 2003 games
Put each game's folder (the one with `RPG_RT.ldb`) inside a ROM folder and turn on "Settings" → "Scan subfolders". The list shows the folder names. Zipped games also work.
For games that use the RTP (run-time package), put its contents in `rtp\2000` or `rtp\2003` in the BIOS folder. `RPG_RT.ldb` is never renamed or moved as a file that is not in the DAT.

## ScummVM, Doom and Quake
Put each game's folder inside a ROM folder and turn on "Scan subfolders" as above.
- ScummVM: create an empty file named `game name.scummvm` inside the game's folder. This file appears in the list, and the core identifies the game.
- Doom: use the `.wad` files. Put add-on WADs in the same folder as the main WAD (such as `doom2.wad`).
- Quake: keep the `id1` folder with `pak0.pak` as it is, without renaming it.

`.scummvm` and `.pak` files are never compressed or moved as files that are not in the DAT.

## Wii U
Wii U games run on the built-in core (Cemu). It needs graphics with OpenGL 4.5 and a powerful PC. Quick save is not available.
- Supported files are `.wua`, `.wud`, `.wux`, `.iso` and `.rpx`. For `.rpx`, keep the whole game folder (with `code`, `content` and `meta`) and turn on "Scan subfolders".
- Encrypted games need a key. Write it in `Cemu\keys.txt` in the BIOS folder, or put a `.key` file with the same name next to the game.
- To use Cemu itself instead, set the default launch method to the emulator exe.

## PS3
PS3 games run on the built-in core (RPCS3). It needs graphics with OpenGL 4.5 and an even more powerful PC than Wii U. Quick save and the automatic preview are not available.
- The system software `PS3UPDAT.PUP` is required. Download it from the official PlayStation site and put it in the BIOS folder. It is installed at the first launch, which takes a while.
- Supported games are `.iso`, `.pkg` and game folders. For a folder, keep the whole game folder (the one with `PS3_DISC.SFB` or `PARAM.SFO`) and turn on "Scan subfolders".
- For an encrypted `.iso`, put a `.dkey` or `.key` file with the same name next to it. Put the licence (`.rap`) of a `.pkg` game next to it as well.

## MSX2+ and MSX turbo R
These use the openMSX core. MSX2+ runs on the free C-BIOS, so no BIOS is needed. For turbo R, put the real system ROMs (FS-A1GT) in `openmsx\share\systemroms` in the BIOS folder (any file names). Without them, the C-BIOS MSX2+ starts instead.

## Connecting to the internet (DS, Dreamcast, PSP)
Turn on "Connect to the internet (online play)" in "System settings" to use old online features through community-run servers.
- Nintendo DS: connects to a server that replaces Nintendo Wi-Fi Connection. Uses the melonDS DS core.
- Dreamcast: uses DCNet, an internet service for Dreamcast.
- PSP: runs ad hoc play through an online server (socom.cc). The other players need the same setting.
Whether it works depends on the game and the server. Your IP address is shared with other players and the server. If Windows Firewall asks, choose "Allow access".

## Systems that need a BIOS
Famicom Disk System, Mega-CD, PC Engine CD-ROM², Saturn, Neo Geo and others need BIOS files. The file names, and whether each one is found, are shown under the built-in core in "System settings". Put them, keeping those names, directly in "Play settings" → "Advanced" → "BIOS folder" (default: `bios` next to the app; it is created when the app starts and opens from "Open BIOS folder" in "System settings"). Files a core looks for in a subfolder (such as `Mupen64plus`) are copied there by the app at launch, so one folder holds everything.

# Launching games
## How to launch
- Select a title and press "▶ Launch"
- Double-click a title
- Select a title and press `Enter`

## Switching the launch method
Right-click a title to choose "Launch with built-in core" or "Launch with emulator exe". The default method is set in "System settings".

## Rating games
Click the ☆ in the "Rating" column to give a game ★1 to ★3. Click the same ★ again to clear it. You can also right-click a title → "Rating". Choose "Sort" → "Rating" to list the games with the most ★ first. Ratings stay even after renaming.

## Make the list and text easier to read
If long titles are cut off, use "Columns" above the list to hide the "Publisher", "Rating" and "Status" columns and give titles more room.

Choose from five fonts in "Settings" → "Font". The change takes effect right away. Characters missing from a font are shown in another font.

## Emulator arguments
| Placeholder | Replaced with |
| `{rom}` | Full path of the ROM |
| `{romdir}` | Folder of the ROM |
| `{romname}` | ROM file name without extension |

# Controls
## Default keyboard layout
Button names follow the Super Famicom layout (A on the right, B at the bottom).

| Control | Key |
| D-pad | `↑` `↓` `←` `→` |
| A / B | `X` / `Z` |
| X / Y | `S` / `A` |
| L / R | `Q` / `W` |
| L2 / R2 | `E` / `R` |
| Select / Start | `Right Shift` / `Enter` |

## Gamepads
Connected pads are detected automatically and get a standard layout: Xbox (XInput), generic USB (DirectInput), Switch Pro Controller, DualSense and more. Player 1 uses the first connected pad, player 2 the second. The left stick also works as the D-pad. Rumble works in games that support it.

## Hotkeys
| Action | Key | Pad |
| Menu | `F1` | Back+Start buttons together (View+Menu on an Xbox pad) |
| Fast forward (hold) | `Tab` | |
| Fast forward (on/off) | `F8` | Back+R1 (RB) together |
| Slow motion (on/off) | `F9` | Back+L1 (LB) together |
| Quick save | `Alt+F2` | |
| Quick load | `Alt+F3` | |
| Slot − / + | `F6` / `F7` | |
| Screenshot | `F12` | |
| Toggle full screen | `F11` or `Alt+Enter` | |
| Pause | `P` | |
| Reset | `F10` × 2 | |
| Quit | `Esc` | |

> All keys and buttons can be changed in "Play settings". In full screen, `Esc` first returns to a window.

> Choose the fast-forward speed (2x, 3x, 4x or maximum; 2x by default) under Advanced in "Play settings". You can also assign an unused button to fast forward only while it is held. There is no sound while fast forwarding, and a mark appears at the top right. Demanding systems may not reach the chosen speed. Do not use it during online play.

> Slow motion slows the game down. Choose the speed (0.75x, 0.5x or 0.25x; 0.5x by default) under Advanced in "Play settings". You can also assign a button to slow down only while it is held. There is no sound in slow motion either. Turning on fast forward turns slow motion off, and the other way round.

## Computer systems (keyboard)
On computer systems such as MSX, PC-8801, PC-9801, X68000 and X1, the keyboard goes straight to the game (for typing in BASIC and for keyboard-controlled games).

| Action | Key |
| Menu | `F12` (Back+Start buttons together on a pad) |
| Toggle fullscreen | `F11` |

- Keys combined with Alt, such as quick save (`Alt+F2`) and quick load (`Alt+F3`), still work. Use the menu for the other hotkeys. A gamepad still works as the joystick.
- On Amiga, X68000, PC-9801, FM TOWNS, Atari ST, Macintosh and MS-DOS, click the game screen to use the mouse in the game. Open the menu with F12 or switch to another window to release it.
- For games with two or more disks, make an `.m3u` file listing the disk file names one per line and launch it; then "Swap disk" in the menu changes disks.
- Put BIOS (ROM) files directly in the BIOS folder with the names shown in the system settings. No subfolders are needed.
# In-game menu
`F1` (or the pad's Back+Start buttons together) opens the menu and pauses the game. Use `↑` `↓` to select, `Enter` (pad A) to confirm and `Esc` (pad B) to close.

| Item | Description |
| Resume | Close the menu |
| Quick save / load | Save to or load from the current slot |
| Change slot | Cycle through slots |
| Fast forward | Each press changes it: off → 2x → 3x → 4x → maximum. Lasts until you close the game |
| Slow motion | Each press changes it: off → 0.75x → 0.5x → 0.25x. Lasts until you close the game |
| Screenshot | Save the game screen as PNG |
| Full screen / window | Switch the display |
| Play settings… | Change settings while playing; changes apply immediately |
| Reset | Reset the game |
| Quit to launcher | End the game |

# Saves and quick saves
## Save data (battery backup)
In-game saves are stored automatically (about every 10 seconds and when you quit) and loaded the next time.

## Quick saves
Save the exact moment of the game. `Alt+F2` saves, `Alt+F3` loads, `F6` / `F7` change the slot (10 slots, 0–9, by default).

## Locations
| Type | Default location |
| Save data | `saves\<system>` in the settings folder |
| Quick saves | `states\<system>` in the settings folder |
| Screenshots | `screenshots\<system>` in the settings folder |

The settings folder is `data` next to the exe, so you can carry the whole folder on a USB drive (`%APPDATA%\JPEmuRenamer` is used only when the exe's folder is not writable). Locations can be changed in "Play settings".
ROMs, DATs and BIOS kept outside the exe's folder can travel too: in "Settings", choose a "Portable base folder" that contains the exe's folder (for example the folder that holds everything). Locations inside it are then saved relative to the exe, so the whole folder still works after it is copied to a USB drive, and scanned ROMs are not read again.

# Play settings
Open them from the "Play settings" button on the Play tab, a title's right-click menu, the in-game menu or the app's "Settings".

## All, system and game
Settings stack in the order "All → System → Game". Choose the level to edit at the top. A higher level can override the value from the level below. Overridden items show ●, and ↺ stops overriding. For example: window mode for everything, full screen for just one game.

## Basic tab
| Category | Description |
| Controller & keyboard | Player 1 mappings. Click an item, then press a pad button or key (`Esc` cancels, `Delete` clears) |
| Save locations | Folders for save data, quick saves and screenshots |
| Video | Window/full screen, window size (1x/2x/3x/fit), aspect ratio |
| Audio | Volume, mute, output device |

## Advanced tab
| Category | Description |
| Controller & keyboard | Players 1–4, turbo and turbo speed, stick dead zone, hotkeys. Keyboard combinations (e.g. `Alt+Enter`) are supported |
| Save locations | Subfolders (none/per system/per game), save data next to the ROM, number of slots, BIOS folder |
| Video | Full-screen resolution and refresh rate, integer scaling, filtering, shaders (scanlines/CRT), v-sync |
| Audio | Sample rate, output mode (WASAPI shared/exclusive), latency, audio sync correction |
| Core options | Options of the core (e.g. NES palette, aspect ratio, overclocking). They appear after launching a game with the core once |

"Reset this tab" restores that tab for the selected level.

# Auto preview
On the "Play" tab, select a title and pause for a moment: footage of the game plays at the top right. The built-in core runs without sound or input and shows the demo that starts after the title screen. The system's built-in core must be installed.

| Item | Default |
| Start | After the selection rests for 0.3 seconds (not while scrolling quickly) |
| Speed | 4x |
| Skip at the start | The first 10 seconds (logos and so on) |
| Restart after | 60 seconds |
| Sound / input | None (save data is not touched) |

Change these, or turn the preview off, in "Settings" → "Auto preview".

## Box art, title and in-game images
The buttons under the TV choose what it shows: "Preview", "Box art", "Title" or "In-game". Your choice is kept when you switch systems or restart the app.
The images come from the libretro thumbnail collection (libretro-thumbnails, the same one RetroArch uses), looked up by the ROM's CRC. The app goes online the first time an image is shown (the first time for a system takes a little longer) and saves the images in `thumbnails` in the settings folder. Games not in the collection show "No image found".

## Snapshots
- During a preview, "Save this screen" at the bottom right saves that moment as a snapshot
- Right-click a title → "Create snapshots for this system…" starts every ROM of the system in the background and saves the screen at a set time (30 seconds by default). Titles that already have a snapshot can be skipped
- Snapshots are shown until the preview starts and for games whose screen does not move
- They are saved as `snapshots\<system>\<title>.png` in the settings folder

> Launching a game during a preview or bulk snapshot stops the preview first.

# Downloading and updating cores
Open "Settings" → "Download / update built-in cores…".

- The list shows each core's systems, size and status (not installed / up to date / update available)
- Select cores with "Cores for my systems", "Not installed", "With updates" and so on, then press "Download"
- "Apply all updates" updates every core that has an update

> Cores are downloaded from the official libretro site. A core in use by a running game cannot be updated.

# Troubleshooting
| Problem | What to check |
| Cannot start / "could not load the game" | If the system needs a BIOS, check the BIOS folder. Another core may work |
| "OpenGL is not available" | The core renders with OpenGL (e.g. N64). Update your graphics driver or choose another core |
| Audio crackles or lags | Increase latency or turn on audio sync correction in "Play settings" → "Advanced" → "Audio" |
| Choppy motion | Turn off v-sync or close other apps. Demanding cores such as N64 need a fast PC |
| Pad does not respond | Detected pads are listed at the top of "Play settings". Reconnect if missing. The first pad is player 1 |
| Resolution stays changed | Quit the game or press `Esc` to return to a window |
| The first button press is ignored | Some games ignore input for a few seconds after starting. Wait a moment |
| No auto preview | Check that the system's built-in core is installed and auto preview is on in "Settings". It pauses while the app is in the background |
""";

    private const string RenameEn = """
# How renaming works
The app computes the CRC32 (a fingerprint of the contents) of each ROM and compares it with the DAT file (a list of titles and CRC32 values). Only matching files are renamed to the correct name from the DAT, no matter how they are named now.

> You always review the list before renaming, and "Undo" reverts a whole run afterwards.

# Preparation
## Get a DAT file
Use one DAT per system: OfflineList (XML) or clrmamepro format such as No-Intro (XML or text). A DAT can stay inside its ZIP. Old Shift-JIS DATs are supported.

## Set up the system
Choose the system on the left and set the following in "System settings".

| Item | Description |
| DAT file | The DAT file |
| ROM folders | Folders containing ROMs (separate with `;`) |
| Extensions | Extensions to read (e.g. `.nes;.zip`) |
| Header handling | Whether iNES/FDS headers are included in the CRC32 (usually "Auto") |

Reading and matching start automatically. Unchanged files are skipped from the second time on, so it is quick.

# The Rename tab
Switch to the "Rename" tab at the top to see the table.

| Column | Description |
| ✓ | Whether to rename (only "Name differs" rows can be selected) |
| Status | Result of matching (see below) |
| Current file name | The current name |
| → Name in DAT | The name after renaming |
| CRC32 / size / format | ROM information |

## Status
| Status | Meaning | Renamed |
| Match | CRC32 matches and the name is already correct | No need |
| Name differs | CRC32 matches but the name differs | Yes |
| Duplicate | A file for the same title already exists | No |
| Not in DAT | The CRC32 is not in the DAT | No |
| Missing | In the DAT, but you do not have the file | ― |

# Renaming step by step
- On the "Rename" tab, review the "Name differs" rows (all are checked at first)
- Uncheck rows you do not want to rename. The header checkbox toggles all
- The right side shows "Before" and "After" for the selected row
- Press "Rename" at the bottom and confirm with "Yes"
- The count is shown and the list refreshes automatically

> Only files whose CRC32 matches the DAT are changed. Files are skipped if a file with the new name already exists.

## ROM names inside ZIP files
With "Settings" → "Also rename the ROM inside ZIP files" on, the ROM inside each ZIP is renamed along with the ZIP.

## Characters Windows does not allow
`\` `/` `:` `*` `?` `"` `<` `>` `|` are replaced with full-width look-alikes.

# Undo
"Undo" at the bottom of the "Rename" tab reverts the last run as a whole. Press it again to revert the run before (up to the last 50 runs).

> "Undo" reverts the most recent run regardless of system. The confirmation shows its date and count.

# Handy features
| Feature | How to use |
| All / Owned / Missing | Filters the list. "Missing" shows titles you do not have yet |
| Search | Type in the search box to filter by title or file name. Hiragana and katakana are treated the same, and Japanese titles in kanji can also be found by their reading in kana |
| Rescan | Press after adding or removing ROMs |
| Hide extensions | "Settings" → "Hide file extensions in the title list" |
| Scan subfolders | "Settings" → "Scan subfolders" |
| Show DAT names only | For arcade sets, where renaming files breaks emulators. Turn it on in "System settings" to keep file names and show DAT names in the list |

# Troubleshooting
| Problem | What to check |
| Nothing matches | Check that the DAT is for the right system. Changing "Header handling" to "Include" or "Exclude" may help |
| "Could not read the DAT file" | Make sure it is an OfflineList / No-Intro DAT |
| "Duplicate" | You have two or more ROMs for the same title. Move one to another folder |
| Skipped with "(exists)" | A file with the new name already exists. Decide which to keep and sort them by hand |
| The name inside the ZIP did not change | If the ZIP name is already correct, the inner name is left as is |
""";
}
