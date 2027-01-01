// JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
namespace JPEmuRenamer.Models;

/// <summary>アプリ全体の設定（settings.json に保存）</summary>
public class AppSettings
{
    /// <summary>"" = OSの言語に合わせる / "ja" / "en"</summary>
    public string Language { get; set; } = "";
    /// <summary>テーマ："Light" / "Dark" / "Aqua" / "Metal" / "BitterChoco" / "StrawberryChoco" / "ChinaRed"（前の版の名前は ThemeManager.Normalize で直す）</summary>
    public string Theme { get; set; } = "Light";
    /// <summary>UI全体の表示倍率（0.75〜2.0）</summary>
    public double UiScale { get; set; } = 1.0;
    /// <summary>文字サイズ（px）</summary>
    public double FontSize { get; set; } = 14;
    /// <summary>画面のフォント（空なら標準。FontManager.Fonts のキー）</summary>
    public string UiFont { get; set; } = "";
    /// <summary>All / Owned / Missing</summary>
    public string ListFilter { get; set; } = "All";
    /// <summary>一覧の並び順（空ならDATの順。DateOld / DateNew / Kana / Publisher / Genre / Price / Status）</summary>
    public string ListSort { get; set; } = "";
    /// <summary>一覧にメーカーの列を出すか（null なら自動：一覧が狭いときだけ隠す）</summary>
    public bool? ShowPublisher { get; set; }
    /// <summary>一覧に評価の列を出すか</summary>
    public bool ShowRating { get; set; } = true;
    /// <summary>一覧に状態の列を出すか</summary>
    public bool ShowStatus { get; set; } = true;
    /// <summary>ZIP内のROM名もリネームする</summary>
    public bool RenameInsideZip { get; set; } = true;
    /// <summary>サブフォルダも走査する</summary>
    public bool ScanSubfolders { get; set; } = true;
    /// <summary>タイトル一覧でファイル名の拡張子を表示しない</summary>
    public bool HideExtensions { get; set; }
    /// <summary>タイトルの前に発売地域の国旗を出す</summary>
    public bool ShowFlags { get; set; } = true;

    public double? WindowWidth { get; set; }
    public double? WindowHeight { get; set; }
    public double? WindowLeft { get; set; }
    public double? WindowTop { get; set; }
    public bool WindowMaximized { get; set; }

    public string? LastSystemId { get; set; }
    public bool FirstRunDone { get; set; }
    /// <summary>移動先が未設定の機種に、ほかの機種の移動先を一度だけ当てはめたか</summary>
    public bool MoveDefaultsApplied { get; set; }
    /// <summary>クイックセーブ・ロードの初期キーを Alt+F2・Alt+F3 に替えたか（1.13 で一度だけ）</summary>
    public bool QuickKeysMigrated { get; set; }
    /// <summary>メニューのパッドの割り当てを Guide から Back＋Start に替えたか（1.16 で一度だけ）</summary>
    public bool MenuButtonMigrated { get; set; }

    /// <summary>BIOSなどを置くフォルダ（空ならデータフォルダの system）</summary>
    public string BiosDir { get; set; } = "";
    /// <summary>
    /// 持ち運びの基準フォルダ（exe のフォルダからの相対。例：..\..）。exe のフォルダを含むフォルダだけ。
    /// この中にある ROM・BIOS などの場所は、exe のフォルダからの相対パスで保存する（USB メモリに丸ごとコピーしても使える）。
    /// 空なら今までどおり（exe のフォルダの中だけ相対）
    /// </summary>
    public string PortableRoot { get; set; } = "";
    /// <summary>内蔵コアのプレイ設定（全体）</summary>
    public PlaySettings Play { get; set; } = new();
    /// <summary>自動プレビュー</summary>
    public PreviewSettings Preview { get; set; } = new();

    public List<SystemConfig> Systems { get; set; } = new();
}

/// <summary>自動プレビューの設定</summary>
public class PreviewSettings
{
    public bool Enabled { get; set; } = true;
    /// <summary>選んでから再生を始めるまでの待ち（ミリ秒）</summary>
    public int DelayMs { get; set; } = 300;
    /// <summary>再生速度（倍）</summary>
    public int Speed { get; set; } = 4;
    /// <summary>起動から表示せずに進める秒数（メーカーロゴなどを飛ばす）</summary>
    public int SkipSeconds { get; set; } = 10;
    /// <summary>冒頭から繰り返すまでの秒数</summary>
    public int LoopSeconds { get; set; } = 60;
    /// <summary>スクショの一括作成で、何秒の時点の画面を保存するか</summary>
    public int SnapshotSeconds { get; set; } = 30;
    /// <summary>自分で撮ったスクリーンショットのフォルダ（"" = 使わない）。直下か「機種名」フォルダの中を探す</summary>
    public string OwnShotFolder { get; set; } = "";
    /// <summary>ROMと同じ名前の画像があれば、自動プレビューより優先して表示する</summary>
    public bool PreferOwnShot { get; set; } = true;
    /// <summary>TV に出すもの："Preview"（自動プレビュー）/ "Boxart"（パッケージ）/ "Title"（タイトル画面）/ "Snap"（ゲーム画面）</summary>
    public string Display { get; set; } = "Preview";
}

/// <summary>機種ごとの設定</summary>
public class SystemConfig
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "";
    /// <summary>元の機種（候補の日本語名。分からなければ空）。名前を好きに変えても、実機の絵やコアが変わらないように覚えておく。使うときは SystemPresets.KeyOf</summary>
    public string Preset { get; set; } = "";
    /// <summary>cart / diskcard / disc / handV / handH / dual / arcade / pc / pad</summary>
    public string IconKind { get; set; } = "cart";
    /// <summary>機種名に合う実機の絵があれば、IconKind の線画の代わりに使う（この項目が無い古い設定も自動）</summary>
    public bool AutoIcon { get; set; } = true;
    /// <summary>アイコンの色（#RRGGBB）</summary>
    public string Color { get; set; } = "#F06B70";
    /// <summary>自作アイコン画像のパス（空なら内蔵アイコン）</summary>
    public string CustomIconPath { get; set; } = "";
    public List<string> RomFolders { get; set; } = new();
    /// <summary>対象拡張子（".nes" など、小文字）</summary>
    public List<string> Extensions { get; set; } = new();
    public string DatPath { get; set; } = "";
    /// <summary>リネームのときに、DATに無いファイルを UnknownFolder へ移動する</summary>
    public bool MoveUnknown { get; set; }
    /// <summary>DATに無いファイルの移動先</summary>
    public string UnknownFolder { get; set; } = "";
    /// <summary>この機種の自分で撮ったスクリーンショットのフォルダ（空なら設定画面の共通フォルダを使う）</summary>
    public string OwnShotFolder { get; set; } = "";
    /// <summary>Auto / Include / Exclude（iNESヘッダーなどの扱い）</summary>
    public string HeaderMode { get; set; } = "Auto";
    /// <summary>ファイル名を変えない「表示リネーム」（アーケード系向け）</summary>
    public bool DisplayRenameOnly { get; set; }
    /// <summary>インターネットにつなぐ（DS・ドリームキャスト・PSP の、有志のサーバーを使うネット機能）</summary>
    public bool Online { get; set; }
    /// <summary>Core / External</summary>
    public string LaunchMode { get; set; } = "Core";
    public string EmulatorPath { get; set; } = "";
    public string EmulatorArgs { get; set; } = "\"{rom}\"";
    public string EmulatorWorkDir { get; set; } = "";
    /// <summary>内蔵コアの名前（"mesen" など。空なら候補の既定コア）</summary>
    public string CoreName { get; set; } = "";
    /// <summary>内蔵コアのプレイ設定（この機種で上書きする分）</summary>
    public PlaySettings Play { get; set; } = new();

    public SystemConfig Clone()
    {
        var c = (SystemConfig)MemberwiseClone();
        c.RomFolders = new List<string>(RomFolders);
        c.Extensions = new List<string>(Extensions);
        c.Play = Play.Clone();
        return c;
    }

    /// <summary>
    /// 編集した内容を取り込む。遊ぶ画面などがこの設定を持ったまま動いているので、入れ物は替えずに中身だけを替える
    /// </summary>
    public void CopyFrom(SystemConfig other)
    {
        var c = other.Clone();
        foreach (var p in typeof(SystemConfig).GetProperties())
            if (p.CanRead && p.CanWrite) p.SetValue(this, p.GetValue(c));
    }
}

/// <summary>DATの1エントリ（1タイトル×1CRC）</summary>
public class DatEntry
{
    public string Title { get; set; } = "";
    public uint? Crc { get; set; }
    public string Extension { get; set; } = "";
    public string Publisher { get; set; } = "";
    public string ReleaseNumber { get; set; } = "";
    public string Genre { get; set; } = "";
    public string ReleaseDate { get; set; } = "";
    public string Price { get; set; } = "";
    public string Comment { get; set; } = "";
    /// <summary>OfflineList の発売地域の番号（7 = 日本 など）。無ければ null</summary>
    public int? Location { get; set; }

    // ---------- アーケードのDAT（Logiqx / clrmamepro）だけにある情報 ----------
    /// <summary>ROMセットの名前（例：sf2）。ZIPのファイル名と同じになる</summary>
    public string SetName { get; set; } = "";
    /// <summary>説明（例：Street Fighter II: The World Warrior (World 910522)）</summary>
    public string Description { get; set; } = "";
    /// <summary>親セットの名前（クローン＝地域違い・版違いのとき）</summary>
    public string CloneOf { get; set; } = "";
    public bool IsBios { get; set; }
    /// <summary>動かすドライバー（例：capcom/d_cps1.cpp）。基板ごとの機種に分けるときに使う</summary>
    public string SourceFile { get; set; } = "";
}

/// <summary>走査したROMファイル（キャッシュにも使う）</summary>
public class RomFile
{
    public string Path { get; set; } = "";
    public long Size { get; set; }
    public long LastWriteTicks { get; set; }
    /// <summary>ファイル全体（ZIPなら中のROM）のCRC32</summary>
    public uint Crc { get; set; }
    /// <summary>ヘッダー（iNESなど）を除いたCRC32。ヘッダーが無ければ null</summary>
    public uint? CrcNoHeader { get; set; }
    /// <summary>ZIP内のROMのエントリ名（ZIPでなければ null）</summary>
    public string? InnerName { get; set; }
    public long RomSize { get; set; }

    /// <summary>場所だけを替えた複製</summary>
    public RomFile WithPath(string path)
    {
        var copy = (RomFile)MemberwiseClone();
        copy.Path = path;
        return copy;
    }
}

/// <summary>リネーム1回分の履歴</summary>
public class RenameRun
{
    public DateTime At { get; set; } = DateTime.Now;
    public string SystemId { get; set; } = "";
    public List<RenameRecord> Records { get; set; } = new();

    /// <summary>名前を変えたファイルの数（名前を入れ替えるときの、途中の一時の名前は数えない）</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public int FileCount => Records.Count == 0 ? 0 : Math.Max(1, Records.Count(r => !r.IsStep));
}

public class RenameRecord
{
    public string From { get; set; } = "";
    public string To { get; set; } = "";
    /// <summary>ZIP内エントリ名の変更（変更しなかった場合は null）</summary>
    public string? InnerFrom { get; set; }
    public string? InnerTo { get; set; }
    /// <summary>ゲームごとの設定のキー（CRC）。元に戻すときに、セーブの置き場所を決めるのに使う（2.0.1 までの記録には無い）</summary>
    public string? GameKey { get; set; }
    /// <summary>名前を入れ替える途中の、一時の名前への変更か</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool IsStep { get; set; }
}
