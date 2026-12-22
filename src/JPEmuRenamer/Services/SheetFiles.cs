// JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
using System.Text;
using System.Text.RegularExpressions;

namespace JPEmuRenamer.Services;

/// <summary>
/// 複数のファイルで1本になるゲーム（.cue と .bin、.gdi とトラック、.ccd と .img、.m3u とディスク）の組を調べる。
/// 組の一部だけ名前や場所を変えると、読み込めなくなるため
/// </summary>
public sealed class SheetFiles
{
    private static readonly HashSet<string> SheetExtensions = new(StringComparer.OrdinalIgnoreCase) { ".cue", ".gdi", ".ccd", ".m3u" };

    private readonly Dictionary<string, List<string>> parts = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, List<string>> sheetsOf = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>この ROM の一覧に関わる組を調べる（一覧に出ない拡張子のシートも、同じフォルダにあれば見る）</summary>
    public static SheetFiles For(IEnumerable<string> romPaths)
    {
        var result = new SheetFiles();
        foreach (var dir in romPaths.Select(Path.GetDirectoryName).Where(d => !string.IsNullOrEmpty(d)).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            try
            {
                if (!Directory.Exists(dir)) continue;
                foreach (var f in Directory.EnumerateFiles(dir!).Where(f => SheetExtensions.Contains(Path.GetExtension(f)))) result.Add(f);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
        return result;
    }

    private void Add(string sheet)
    {
        var list = References(sheet).Where(File.Exists).Distinct(StringComparer.OrdinalIgnoreCase)
            .Where(f => !string.Equals(f, sheet, StringComparison.OrdinalIgnoreCase)).ToList();
        if (list.Count == 0) return;
        parts[sheet] = list;
        foreach (var f in list)
        {
            if (!sheetsOf.TryGetValue(f, out var s)) sheetsOf[f] = s = new();
            s.Add(sheet);
        }
    }

    /// <summary>このシートが使っているファイル（書いてある順。シートでなければ空）</summary>
    public IReadOnlyList<string> PartsOf(string sheet) => parts.TryGetValue(sheet, out var l) ? l : Array.Empty<string>();

    /// <summary>このファイルを使っているシート（無ければ空）</summary>
    public IReadOnlyList<string> SheetsOf(string file) => sheetsOf.TryGetValue(file, out var l) ? l : Array.Empty<string>();

    /// <summary>ディスクの一覧（.m3u）か。中のディスクはそれぞれ1つのゲームとして一覧に出す</summary>
    public static bool IsPlaylist(string path) => Path.GetExtension(path).Equals(".m3u", StringComparison.OrdinalIgnoreCase);

    /// <summary>シートに書いてあるファイルの場所</summary>
    public static List<string> References(string sheet)
    {
        var result = new List<string>();
        try
        {
            var ext = Path.GetExtension(sheet).ToLowerInvariant();
            var dir = Path.GetDirectoryName(sheet) ?? "";
            void Take(string name)
            {
                try { result.Add(Path.GetFullPath(Path.Combine(dir, name.Trim().Trim('"')))); }
                catch (Exception ex) when (ex is ArgumentException or NotSupportedException or IOException) { }
            }
            if (ext == ".ccd")
            {
                // .ccd は中に名前を書かず、同じ名前の .img と .sub を使う
                Take(Path.GetFileNameWithoutExtension(sheet) + ".img");
                Take(Path.GetFileNameWithoutExtension(sheet) + ".sub");
                return result;
            }
            // 拡張子だけが同じ、大きな別のファイルは読まない
            if (new FileInfo(sheet).Length > 1 << 20) return result;
            var lines = Decode(File.ReadAllBytes(sheet)).Replace("\r\n", "\n").Split('\n');
            foreach (var line in lines)
            {
                if (ext == ".m3u")
                {
                    if (line.Trim().Length > 0 && !line.TrimStart().StartsWith('#')) Take(line);
                    continue;
                }
                var m = ext == ".cue"
                    ? Regex.Match(line, "^\\s*FILE\\s+(?:\"([^\"]+)\"|(\\S+))", RegexOptions.IgnoreCase)
                    : Regex.Match(line, "^\\s*\\d+\\s+\\d+\\s+\\d+\\s+\\d+\\s+(?:\"([^\"]+)\"|(\\S+))");
                if (m.Success) Take(m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        return result;
    }

    private static string Decode(byte[] raw)
    {
        // 日本語のファイル名を書いた古いシートは Shift-JIS のことがある
        var text = Archives.NameEncoding.GetString(raw);
        return text.TrimStart('\uFEFF');
    }
}
