// JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
using System.Text;
using System.Text.RegularExpressions;
using JPEmuRenamer.Models;

namespace JPEmuRenamer.Emulation;

/// <summary>
/// 改造コード（libretro の retro_cheat_set）に対応するコアと、使える形式の表。
/// 2026-11 に各コアのソースで retro_cheat_set の中身を確かめた結果（JPEmu-notes の調査表）。
/// 中身が空のコアは載せない（メニューを灰色にする）。
/// </summary>
public static class CheatSupport
{
    // 形式の名前（表示にもそのまま使う。製品名なので訳さない。Raw だけは訳す）
    public const string GameGenie = "Game Genie";
    public const string ProActionReplay = "Pro Action Replay";
    public const string GameShark = "GameShark";
    public const string ActionReplay = "Action Replay";
    public const string CodeBreaker = "CodeBreaker";
    public const string CWCheat = "CWCheat";
    public const string Gecko = "Gecko";
    public const string Mcf = "blueMSX MCF";
    public const string Pok = "POK";
    public const string Raw = "Raw";

    /// <param name="Formats">選べる形式（Raw は最後に必ず足す）</param>
    /// <param name="SplitLines">true なら1行ずつ別のコードとして渡す（"+" でつないだ文字列を読めないコア）</param>
    private sealed record Info(string[] Formats, bool SplitLines = false);

    private static readonly Dictionary<string, Info> Cores = new(StringComparer.OrdinalIgnoreCase)
    {
        // 任天堂
        ["mesen"] = new(new[] { GameGenie, ProActionReplay }),
        ["fceumm"] = new(new[] { GameGenie, ProActionReplay }),
        ["nestopia"] = new(new[] { GameGenie, ProActionReplay }),
        ["snes9x"] = new(new[] { GameGenie, ProActionReplay }),   // GoldFinger は今の Snes9x では読めない
        ["bsnes"] = new(new[] { GameGenie, ProActionReplay }, SplitLines: true),
        ["mesen-s"] = new(new[] { GameGenie, ProActionReplay }, SplitLines: true),
        ["mupen64plus_next"] = new(new[] { GameShark }),
        ["parallel_n64"] = new(new[] { GameShark }),
        ["gambatte"] = new(new[] { GameGenie, GameShark }),
        ["mgba"] = new(new[] { GameShark, ActionReplay, CodeBreaker, GameGenie }),
        ["gpsp"] = new(new[] { GameShark, ProActionReplay, CodeBreaker }),
        ["melonds"] = new(new[] { ActionReplay }),
        ["desmume"] = new(new[] { ActionReplay }),
        ["melondsds"] = new(new[] { ActionReplay }),
        ["dolphin"] = new(new[] { Gecko, ActionReplay }),
        // セガ
        ["genesis_plus_gx"] = new(new[] { GameGenie, ProActionReplay }),
        ["picodrive"] = new(new[] { GameGenie, ProActionReplay }),
        ["mednafen_saturn"] = new(new[] { ProActionReplay }),
        ["yabause"] = new(new[] { ActionReplay }, SplitLines: true),
        ["kronos"] = new(new[] { ActionReplay }, SplitLines: true),
        // NEC
        ["mednafen_pce_fast"] = new(Array.Empty<string>()),
        ["mednafen_supergrafx"] = new(Array.Empty<string>()),
        // ソニー
        ["pcsx_rearmed"] = new(new[] { GameShark, ProActionReplay }),
        ["swanstation"] = new(new[] { GameShark }),
        ["ppsspp"] = new(new[] { CWCheat }),
        // その他
        ["mednafen_wswan"] = new(Array.Empty<string>()),
        ["virtualjaguar"] = new(new[] { ProActionReplay }),
        ["bluemsx"] = new(new[] { Mcf }, SplitLines: true),
        ["fuse"] = new(new[] { Pok }, SplitLines: true),
    };

    public static bool Supports(string coreName) => !string.IsNullOrEmpty(coreName) && Cores.ContainsKey(coreName);

    /// <summary>そのコアで選べる形式（Raw を最後に含む）。非対応なら空</summary>
    public static IReadOnlyList<string> FormatsFor(string coreName) =>
        Cores.TryGetValue(coreName ?? "", out var i) ? i.Formats.Append(Raw).Distinct().ToList() : Array.Empty<string>();

    /// <summary>同じ機種で、改造コードに対応しているほかのコア（非対応のときの案内に使う）</summary>
    public static IReadOnlyList<string> SupportedAlternatives(SystemConfig sys) =>
        CoreCatalog.CandidatesFor(sys).Select(c => c.Name).Where(Supports).ToList();

    /// <summary>コアの設定を自動で ON にしないと効かないコア（改造コードが1つでも ON のときだけ上書きする）</summary>
    public static string? RequiredOption(string coreName, string key) => (coreName.ToLowerInvariant(), key) switch
    {
        ("ppsspp", "ppsspp_cheats") => "enabled",
        ("dolphin", "dolphin_cheats_enabled") => "enabled",
        ("dolphin", "dolphin_cheats_import") => "enabled",
        _ => null
    };

    // ---------- 入力されたコードの扱い ----------

    /// <summary>入力欄の文字を、1行に1つのコードの並びにする（空行・前後の空白を除く）</summary>
    public static List<string> Lines(string text) =>
        (text ?? "").Replace("\r", "").Split('\n').Select(l => Regex.Replace(l.Trim(), @"\s+", " ")).Where(l => l.Length > 0).ToList();

    /// <summary>ON のチートをすべて、コアに渡す順に並べる</summary>
    public static List<string> AllForCore(string coreName, IEnumerable<CheatEntry> cheats)
    {
        var all = cheats.Where(c => c.Enabled).SelectMany(c => ForCore(coreName, c)).ToList();
        // genesis_plus_gx は合計150個で落ちる（2026-12-26 に確認）。入る分だけ渡す
        if (!string.Equals(coreName, "genesis_plus_gx", StringComparison.OrdinalIgnoreCase)) return all;
        var kept = new List<string>();
        int left = 149;
        foreach (var codes in all.Select(s => s.Split('+')))
        {
            if (left <= 0) break;
            kept.Add(string.Join("+", codes.Take(left)));
            left -= codes.Length;
        }
        return kept;
    }

    /// <summary>コアに渡す文字列。ふつうは1つのコードの行を "+" でつなぐ（libretro の決まり）。読めないコアには1つずつ渡す</summary>
    public static IEnumerable<string> ForCore(string coreName, CheatEntry entry)
    {
        var codes = Lines(entry.Code).SelectMany(l => Parse(coreName, l).Codes).ToList();
        if (codes.Count == 0) yield break;
        if (Cores.TryGetValue(coreName, out var i) && i.SplitLines)
            foreach (var c in codes) yield return c;
        else
            foreach (var part in Chunks(coreName.ToLowerInvariant(), codes)) yield return string.Join("+", part);
    }

    /// <summary>
    /// 長さを確かめずに決まった大きさの入れ物へ写すコアがあり、行の多いチートで落ちる（または後ろの行が消える）ので、分けて渡す。
    /// 2026-12-26 に確認：snes9x・nestopia・picodrive は256文字以上で落ち、genesis_plus_gx・mednafen_pce_fast は後ろの行が消えた
    /// </summary>
    private static IEnumerable<List<string>> Chunks(string core, List<string> codes)
    {
        (int maxChars, int maxLines) = core switch
        {
            "snes9x" or "nestopia" or "genesis_plus_gx" or "picodrive" or "mednafen_pce_fast" or "mednafen_supergrafx" => (250, int.MaxValue),
            "mupen64plus_next" or "parallel_n64" => (int.MaxValue, 100),   // 数字256個まで（ソース）
            "melonds" or "desmume" => (1000, 50),                          // 64行まで、1024文字まで（ソース）
            _ => (int.MaxValue, int.MaxValue)
        };
        // 分けてはいけない行のまとまりを、先に作る
        var units = new List<List<string>>();
        bool open = false;
        foreach (var c in codes)
        {
            if (!open) units.Add(new());
            units[^1].Add(c);
            open = core switch
            {
                // 条件の行（D）は、次の行とひと組
                "mupen64plus_next" or "parallel_n64" => c[0] == 'D',
                // 条件・繰り返し・番地の移動は「D2000000」で終わるまで続く。0〜2 はその行だけで済む書き込み
                "melonds" or "desmume" => !c.StartsWith("D2") && (open || c[0] is not ('0' or '1' or '2')),
                _ => false
            };
        }
        var part = new List<string>();
        int chars = 0;
        foreach (var u in units)
        {
            int len = u.Sum(c => c.Length + 1);
            // 分けられないのに入りきらないものは、落ちるよりは渡さないほうがよい
            if (u.Count > maxLines || len > maxChars) continue;
            if (part.Count > 0 && (part.Count + u.Count > maxLines || chars + len > maxChars))
            {
                yield return part;
                part = new();
                chars = 0;
            }
            part.AddRange(u);
            chars += len;
        }
        if (part.Count > 0) yield return part;
    }

    /// <summary>そのコアでは読めない形の行（追加するときに知らせる）。形を確かめられないコアでは空</summary>
    public static List<string> UnreadableLines(string coreName, string text) =>
        Lines(text).Where(l => !Parse(coreName, l).Readable).ToList();

    // 1行の中のコードの形と、コアが読める形への直し方。
    // 番地と値の間の空白は、たいていのコアで区切りとみなされて両方とも捨てられる（2026-12 に各コアのソースで確認）。
    // 逆に GameShark などの「8桁 4桁」は空白が要る。上から順に試すので、長い形を先に書く
    private static (Regex, string)[] Rules(params (string Pattern, string Replace)[] rules) =>
        rules.Select(r => (new Regex(@"\G(?:" + r.Pattern.Replace("h", "[0-9A-F]") + @")(?![0-9A-Z:?=\-])", RegexOptions.CultureInvariant), r.Replace)).ToArray();

    private static readonly (Regex, string)[] NesRules = Rules(
        (@"(h{4})\?(h{2}):(h{2})", "$1?$2:$3"),
        (@"(h{4})[ :](h{2})", "$1:$2"),
        (@"(h{6}) (h{2})", "$1$2"),
        (@"(h{4}) (h{4})", "$1$2"),
        (@"(h{8})", "$1"),
        (@"([APZLGITYEOXUKSVN]{8}|[APZLGITYEOXUKSVN]{6})", "$1"));

    private static readonly (Regex, string)[] SnesRules = Rules(
        (@"(h{6}=h{2}\?h{2})", "$1"),
        (@"(h{6})[ :=](h{2})", "$1$2"),
        (@"(7[EF]h{2}) (h{4})", "$1$2"),
        (@"(h{4}-h{4})", "$1"),
        (@"(h{8})", "$1"));

    private static readonly (Regex, string)[] GameBoyRules = Rules(
        (@"(h{3})[ \-](h{3})[ \-](h{3})", "$1-$2-$3"),
        (@"(h{3})[ \-](h{3})", "$1-$2"),
        (@"(h{2}) ?(h{2}) ?(h{2}) ?(h{2})", "$1$2$3$4"));

    private static readonly (Regex, string)[] Hex8And4Or8 = Rules(
        (@"(h{8})[ :]?(h{8}|h{4})", "$1 $2"));

    private static readonly (Regex, string)[] Hex8And4 = Rules((@"(h{8})[ :]?(h{4})", "$1 $2"));

    private static readonly (Regex, string)[] Hex8And8 = Rules((@"(h{8})[ :]?(h{8})", "$1 $2"));

    // メガドライブと、マスターシステム・ゲームギアの両方
    private static readonly (Regex, string)[] SegaRules = Rules(
        (@"(h{3})[ \-](h{3})[ \-](h{3})", "$1-$2-$3"),
        (@"(h{3})[ \-](h{3})", "$1-$2"),
        (@"(00[C-F]h)(h{2}) (h{2})", "$1-$2$3"),
        (@"(h{6})[ :](h{4}|h{2})", "$1:$2"),
        (@"(h{4})[ :](h{2})", "$1:$2"),
        (@"([0-9A-Z]{4})[ \-]([0-9A-Z]{4})", "$1-$2"));

    private static readonly Dictionary<string, (Regex, string)[]> LineRules = new(StringComparer.OrdinalIgnoreCase)
    {
        ["mesen"] = NesRules, ["fceumm"] = NesRules, ["nestopia"] = NesRules,
        ["snes9x"] = SnesRules, ["bsnes"] = SnesRules, ["mesen-s"] = SnesRules,
        ["gambatte"] = GameBoyRules,
        ["mgba"] = Hex8And4Or8.Concat(GameBoyRules).ToArray(),
        ["gpsp"] = Hex8And4Or8,
        ["mupen64plus_next"] = Hex8And4, ["parallel_n64"] = Hex8And4,
        ["pcsx_rearmed"] = Hex8And4Or8, ["swanstation"] = Hex8And4Or8,
        ["melonds"] = Hex8And8, ["desmume"] = Hex8And8, ["melondsds"] = Hex8And8,
        ["genesis_plus_gx"] = SegaRules, ["picodrive"] = SegaRules,
        ["mednafen_saturn"] = Hex8And4, ["yabause"] = Hex8And4, ["kronos"] = Hex8And4,
        ["mednafen_pce_fast"] = Rules((@"(h{6})[ :](h{2})", "$1:$2")),
        ["mednafen_supergrafx"] = Rules((@"(h{6})[ :](h{2})", "$1:$2")),
        ["mednafen_wswan"] = Rules((@"(h{1,5})[ :](h{2})", "$1:$2")),
    };

    /// <summary>
    /// 1行を、コアが読める形のコードに分ける。行の後ろの注釈（※ や全角の文字、かっこ、# など）は落とす。
    /// 入力された文字（表示と保存）は変えない
    /// </summary>
    private static (List<string> Codes, bool Readable) Parse(string coreName, string line)
    {
        // Dolphin は、ゲームの INI に書いたコードと文字が完全に同じものだけを ON にする
        if (string.Equals(coreName, "dolphin", StringComparison.OrdinalIgnoreCase)) return (new() { DolphinLine(line) }, true);
        // CWCheat・MCF・POK などは、空白にも注釈にも意味があるのでそのまま渡す
        if (!LineRules.TryGetValue(coreName ?? "", out var rules)) return (new() { line }, true);

        var text = line.Normalize(NormalizationForm.FormKC).ToUpperInvariant();   // 全角の英数字・空白・コロンも読む
        text = Regex.Replace(text, @"\s*([:=])\s*", "$1");   // 「7E3EA2 : 9F」のように、コロンの両側に空白がある書き方
        var codes = new List<string>();
        int pos = 0;
        while (true)
        {
            while (pos < text.Length && (char.IsWhiteSpace(text[pos]) || text[pos] is '+' or ',' or ';')) pos++;
            if (pos >= text.Length || IsNote(text, pos)) break;
            var (match, replace) = rules.Select(r => (Match: r.Item1.Match(text, pos), r.Item2)).FirstOrDefault(r => r.Match.Success);
            if (match == null)
            {
                // 読めないものを渡すと、続きのコードまで巻き込むコアがある（mupen64plus は数字の組がずれ、picodrive は残りを捨てる）
                return (codes, false);
            }
            codes.Add(match.Result(replace));
            pos = match.Index + match.Length;
        }
        // コードが1つも無い行は、説明だけの行なら知らせない。「所持金 7E3EA29F」のように後ろにコードがあれば知らせる
        return (codes, codes.Count > 0 || !Regex.IsMatch(text, "[0-9A-F]{4}"));
    }

    private static bool IsNote(string text, int pos) =>
        text[pos] > '\u007E' || text[pos] is '(' or '#' or '*' or '[' || string.CompareOrdinal(text, pos, "//", 0, 2) == 0;

    /// <summary>Dolphin の書き方（"XXXXXXXX YYYYYYYY" の大文字）にそろえる</summary>
    public static string DolphinLine(string line)
    {
        var m = Regex.Match(line, @"^([0-9A-Fa-f]{8})[\s:]*([0-9A-Fa-f]{8})$");
        return m.Success ? (m.Groups[1].Value + " " + m.Groups[2].Value).ToUpperInvariant() : line;
    }

    private const string GgNes = "APZLGITYEOXUKSVN";

    /// <summary>コードの見た目から形式を当てる。そのコアに無い形式になったら Raw</summary>
    public static string Detect(string coreName, string text)
    {
        var formats = FormatsFor(coreName);
        var lines = Lines(text);
        if (lines.Count == 0 || formats.Count == 0) return Raw;
        // 空白入りや注釈つきでも、コアに渡す形で判定する
        var l = (lines.SelectMany(x => Parse(coreName, x).Codes).FirstOrDefault() ?? lines[0]).ToUpperInvariant();
        string guess = Guess(coreName.ToLowerInvariant(), l);
        return formats.Contains(guess) ? guess : Raw;
    }

    private static string Guess(string core, string l)
    {
        bool Hex(string s) => s.Length > 0 && s.All(Uri.IsHexDigit);
        var compact = l.Replace(" ", "").Replace("-", "").Replace(":", "");
        switch (core)
        {
            case "mesen" or "fceumm" or "nestopia":
                if ((compact.Length is 6 or 8) && compact.All(c => GgNes.Contains(c)) && !l.Contains(':')) return GameGenie;
                if (compact.Length == 8 && Hex(compact) && !l.Contains(':')) return ProActionReplay;
                return Raw;
            case "snes9x" or "bsnes" or "mesen-s":
                if (Regex.IsMatch(l, @"^[0-9A-F]{4}-[0-9A-F]{4}$")) return GameGenie;
                if (Regex.IsMatch(l, @"^[0-9A-F]{8}$")) return ProActionReplay;
                return Raw;
            case "gambatte":
                if (Regex.IsMatch(l, @"^[0-9A-F]{3}-[0-9A-F]{3}(-[0-9A-F]{3})?$")) return GameGenie;
                if (Regex.IsMatch(l, @"^[0-9A-F]{8}$")) return GameShark;
                return Raw;
            case "mgba" or "gpsp":
                if (Regex.IsMatch(l, @"^[0-9A-F]{3}-[0-9A-F]{3}(-[0-9A-F]{3})?$")) return GameGenie;
                if (Regex.IsMatch(l, @"^[0-9A-F]{8} ?[0-9A-F]{4}$")) return CodeBreaker;
                if (Regex.IsMatch(l, @"^[0-9A-F]{8} ?[0-9A-F]{8}$")) return GameShark;
                if (Regex.IsMatch(l, @"^[0-9A-F]{8}$")) return GameShark;   // ゲームボーイの GameShark
                return Raw;
            case "mupen64plus_next" or "parallel_n64" or "pcsx_rearmed" or "swanstation":
                if (Regex.IsMatch(l, @"^[0-9A-F]{8} ?[0-9A-F]{4}$")) return GameShark;
                return Raw;
            case "melonds" or "desmume" or "melondsds":
                if (Regex.IsMatch(l, @"^[0-9A-F]{8} ?[0-9A-F]{8}$")) return ActionReplay;
                return Raw;
            case "dolphin":
                if (Regex.IsMatch(l, @"^[0-9A-Z]{4}-[0-9A-Z]{4}-[0-9A-Z]{5}$")) return ActionReplay;   // 暗号化された AR（そのままでは読めない）
                if (Regex.IsMatch(l, @"^[0-9A-F]{8} ?[0-9A-F]{8}$")) return Gecko;
                return Raw;
            case "genesis_plus_gx" or "picodrive":
                // マスターシステム・ゲームギア・SG-1000：Game Genie は XXX-XXX、Action Replay は 00XX-XXXX
                if (Regex.IsMatch(l, @"^[0-9A-F]{3}-[0-9A-F]{3}(-[0-9A-F]{3})?$")) return GameGenie;
                if (Regex.IsMatch(l, @"^00[0-9A-F]{2}-[0-9A-F]{4}$")) return ProActionReplay;
                if (Regex.IsMatch(l, @"^[0-9A-Z]{4}-[0-9A-Z]{4}$")) return GameGenie;
                if (Regex.IsMatch(l, @"^[0-9A-F]{6}:[0-9A-F]{2,4}$")) return ProActionReplay;
                return Raw;
            case "mednafen_saturn":
                if (Regex.IsMatch(l, @"^(14|16|18|34|36|38)[0-9A-F]{6} [0-9A-F]{4}$")) return ProActionReplay;
                return Raw;
            case "yabause" or "kronos":
                if (Regex.IsMatch(l, @"^[0-9A-F]{8} ?[0-9A-F]{4}$")) return ActionReplay;
                return Raw;
            case "ppsspp":
                if (l.StartsWith("_L") || Regex.IsMatch(l, @"^0X[0-9A-F]{8} 0X[0-9A-F]{8}$")) return CWCheat;
                return Raw;
            case "virtualjaguar":
                if (Regex.IsMatch(l, @"^[0-9A-F]{6} ?[0-9A-F]{4}$")) return ProActionReplay;
                return Raw;
            case "bluemsx":
                if (Regex.IsMatch(l, @"^\d+,\d+,\d+")) return Mcf;
                return Raw;
            case "fuse":
                if (Regex.IsMatch(l, @"^[MZ]\s")) return Pok;
                return Raw;
        }
        return Raw;
    }

    /// <summary>形式ごとの書き方の例（入力欄の下に出す）</summary>
    /// <param name="systemKey">機種（CoreCatalog.SystemKeyOf）。同じコアでも機種で書き方が違うものに使う</param>
    public static string Example(string coreName, string format, string? systemKey = null) => (coreName.ToLowerInvariant(), format) switch
    {
        // マスターシステムの仲間は、メガドライブと書き方が違う（メガドライブの形では読めない）
        ("genesis_plus_gx" or "picodrive", GameGenie) when IsMasterSystemFamily(systemKey) => "3A1-0BF-E66",
        ("genesis_plus_gx" or "picodrive", ProActionReplay) when IsMasterSystemFamily(systemKey) => "00C0-DE05",
        ("genesis_plus_gx" or "picodrive", Raw) when IsMasterSystemFamily(systemKey) => "C0DE:05",
        ("mesen" or "fceumm" or "nestopia", GameGenie) => "SXIOPO",
        ("mesen" or "fceumm" or "nestopia", ProActionReplay) => "0075FF09",
        ("mesen" or "fceumm" or "nestopia", Raw) => "0075:09",
        (_, GameGenie) when coreName is "snes9x" or "bsnes" or "mesen-s" => "C2AB-6DA4",
        (_, GameGenie) when coreName is "genesis_plus_gx" or "picodrive" => "AJBT-AA4L",
        (_, GameGenie) => "00A-17B-C49",
        ("genesis_plus_gx" or "picodrive", ProActionReplay) => "FFF4A3:0063",
        ("snes9x" or "bsnes" or "mesen-s", ProActionReplay) => "7E0DBE05",
        ("mednafen_saturn", ProActionReplay) => "16046C4E 0063",
        ("virtualjaguar", ProActionReplay) => "003D00 00FF",
        ("gpsp", ProActionReplay) => "XXXXXXXX YYYYYYYY",
        (_, GameShark) when coreName is "gambatte" => "01FFC2D0",
        (_, GameShark) when coreName is "mgba" or "gpsp" => "XXXXXXXX YYYYYYYY",
        (_, GameShark) => "8009C6E4 03E7",
        (_, CodeBreaker) => "XXXXXXXX YYYY",
        (_, ActionReplay) when coreName is "yabause" or "kronos" => "1606B2E2 0063",
        (_, ActionReplay) when coreName is "dolphin" => "XXXXXXXX YYYYYYYY",
        (_, ActionReplay) => "0209F4C8 000003E7",
        (_, Gecko) => "04XXXXXX YYYYYYYY",
        (_, CWCheat) => "_L 0x2089F4C8 0x000003E7",
        (_, Mcf) => "0,49152,99",
        (_, Pok) => "M 0 32768 99 0",
        ("mednafen_pce_fast" or "mednafen_supergrafx", Raw) => "1F0045:09",
        ("mednafen_wswan", Raw) => "0A3C0:09",
        _ => ""
    };

    private static bool IsMasterSystemFamily(string? systemKey) =>
        systemKey is "マスターシステム" or "ゲームギア" or "SG-1000" or "SC-3000";
}
