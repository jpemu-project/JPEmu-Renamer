// JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
using System.IO;
using System.Text;
using JPEmuRenamer.Models;

namespace JPEmuRenamer.Emulation;

/// <summary>
/// Dolphin（ゲームキューブ・Wii）の改造コード。
/// Dolphin の retro_cheat_set は「ゲームの INI に書いてあるコード」を ON/OFF するだけで、新しいコードを足せない。
/// そこで、ユーザーのコードを Dolphin のユーザーフォルダの GameSettings\{ゲームID}.ini に書いてから渡す。
/// JPEmu が書いたものは名前の頭に "JPEmu: " を付け、それ以外の行（ユーザーが自分で書いたもの）には触れない。
/// </summary>
public static class DolphinCheats
{
    private const string Prefix = "JPEmu: ";

    /// <summary>ディスクの先頭にあるゲームID（6文字）。読めない形式なら null</summary>
    public static string? GameId(string path)
    {
        try
        {
            using var f = File.OpenRead(path);
            var head = new byte[0x260];
            int n = f.Read(head, 0, head.Length);
            string ext = Path.GetExtension(path).ToLowerInvariant();
            int at = -1;
            if (n >= 4 && head[0] == 'R' && head[1] == 'V' && head[2] == 'Z' && head[3] == 1) at = 0x58;      // RVZ
            else if (n >= 4 && head[0] == 'W' && head[1] == 'I' && head[2] == 'A' && head[3] == 1) at = 0x58; // WIA
            else if (n >= 4 && head[0] == 'W' && head[1] == 'B' && head[2] == 'F' && head[3] == 'S') at = 0x200;
            else if (n >= 4 && head[0] == 'C' && head[1] == 'I' && head[2] == 'S' && head[3] == 'O')
            {
                f.Position = 0x8000;
                n = f.Read(head, 0, 6);
                at = n == 6 ? 0 : -1;
            }
            else if (ext is ".iso" or ".gcm") at = 0;
            if (at < 0 || at + 6 > head.Length) return null;
            var id = Encoding.ASCII.GetString(head, at, 6);
            return id.All(c => char.IsAsciiLetterOrDigit(c)) ? id : null;
        }
        catch { return null; }
    }

    private static string NameOf(CheatEntry e, int i) =>
        Prefix + (string.IsNullOrWhiteSpace(e.Name) ? "#" + (i + 1) : e.Name.Replace("\r", " ").Replace("\n", " ").Trim());

    /// <summary>ゲームの INI に JPEmu の分のコードを書き直す（ON のものは _Enabled にも書く）</summary>
    public static void Write(string userDir, string gameId, IReadOnlyList<CheatEntry> entries)
    {
        var dir = Path.Combine(userDir, "GameSettings");
        var path = Path.Combine(dir, gameId + ".ini");
        var sections = new List<(string name, List<string> lines)>();
        if (File.Exists(path))
        {
            (string, List<string>) cur = ("", new List<string>());
            sections.Add(cur);
            foreach (var raw in File.ReadAllLines(path))
            {
                var t = raw.Trim();
                if (t.StartsWith('[') && t.EndsWith(']')) { cur = (t[1..^1], new List<string>()); sections.Add(cur); }
                else cur.Item2.Add(raw);
            }
        }
        List<string> Section(string name)
        {
            var s = sections.FirstOrDefault(x => x.name.Equals(name, StringComparison.OrdinalIgnoreCase));
            if (s.lines == null) { s = (name, new List<string>()); sections.Add(s); }
            return s.lines;
        }
        // 前に JPEmu が書いた分を消す
        foreach (var sec in new[] { "ActionReplay", "Gecko" })
        {
            var lines = Section(sec);
            var keep = new List<string>();
            bool ours = false;
            foreach (var l in lines)
            {
                var t = l.TrimStart();
                if (t.StartsWith('$')) ours = t[1..].StartsWith(Prefix);
                if (!ours) keep.Add(l);
            }
            lines.Clear(); lines.AddRange(keep);
        }
        foreach (var sec in new[] { "ActionReplay_Enabled", "Gecko_Enabled" })
            Section(sec).RemoveAll(l => l.TrimStart().StartsWith("$" + Prefix));

        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            var codeLines = CheatSupport.Lines(e.Code).Select(CheatSupport.DolphinLine).ToList();
            if (codeLines.Count == 0) continue;
            string kind = e.Format == CheatSupport.ActionReplay ? "ActionReplay" : "Gecko";
            // 同じ名前が2つあると Dolphin で ON/OFF が混ざるので、2つ目からは番号を付ける
            var name = NameOf(e, i);
            for (int n = 2; !used.Add(name); n++) name = NameOf(e, i) + " (" + n + ")";
            var body = Section(kind);
            body.Add("$" + name);
            body.AddRange(codeLines);
            if (e.Enabled) Section(kind + "_Enabled").Add("$" + name);
        }

        var sb = new StringBuilder();
        foreach (var (name, lines) in sections)
        {
            while (lines.Count > 0 && string.IsNullOrWhiteSpace(lines[^1])) lines.RemoveAt(lines.Count - 1);
            if (name.Length == 0) { foreach (var l in lines) sb.AppendLine(l); continue; }
            if (lines.Count == 0 && (name.EndsWith("_Enabled") || name is "ActionReplay" or "Gecko")) continue;
            sb.AppendLine("[" + name + "]");
            foreach (var l in lines) sb.AppendLine(l);
        }
        Directory.CreateDirectory(dir);
        File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
    }
}
