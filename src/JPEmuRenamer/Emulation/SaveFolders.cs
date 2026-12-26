// JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
using JPEmuRenamer.Models;
using JPEmuRenamer.Services;

namespace JPEmuRenamer.Emulation;

/// <summary>ゲームのセーブ・クイックセーブ・スクリーンショットの置き場所（設定から決める）</summary>
public readonly record struct SaveFolders(string SaveDir, string StateDir, string ScreenshotDir)
{
    public static SaveFolders Resolve(PlaySettings settings, string systemName, string romPath)
    {
        string sysName = Matcher.SafeFileName(systemName);
        string game = Matcher.SafeFileName(Path.GetFileNameWithoutExtension(romPath));
        string Apply(string? configured, string fallback)
        {
            var root = string.IsNullOrWhiteSpace(configured) ? fallback : configured!;
            return settings.FolderMode switch
            {
                "Shared" => root,
                "PerGame" => Path.Combine(root, sysName, game),
                _ => Path.Combine(root, sysName)
            };
        }
        return new(
            settings.SaveNextToRom == true
                ? Path.GetDirectoryName(romPath) ?? Storage.DefaultSaveDir
                : Apply(settings.SaveDir, Storage.DefaultSaveDir),
            Apply(settings.StateDir, Storage.DefaultStateDir),
            Apply(settings.ScreenshotDir, Storage.DefaultScreenshotDir));
    }

    /// <summary>機種の名前のフォルダ（セーブ・クイックセーブ・スクリーンショット）。機種で分けない設定なら空</summary>
    public static IEnumerable<string> SystemDirs(PlaySettings settings, string systemName)
    {
        if (settings.FolderMode == "Shared") yield break;
        var name = Matcher.SafeFileName(systemName);
        string Root(string? configured, string fallback) => string.IsNullOrWhiteSpace(configured) ? fallback : configured!;
        if (settings.SaveNextToRom != true) yield return Path.Combine(Root(settings.SaveDir, Storage.DefaultSaveDir), name);
        yield return Path.Combine(Root(settings.StateDir, Storage.DefaultStateDir), name);
        yield return Path.Combine(Root(settings.ScreenshotDir, Storage.DefaultScreenshotDir), name);
    }
}
