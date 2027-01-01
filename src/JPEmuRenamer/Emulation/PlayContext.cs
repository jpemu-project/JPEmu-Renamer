// JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
using JPEmuRenamer.Models;
using JPEmuRenamer.Services;

namespace JPEmuRenamer.Emulation;

/// <summary>
/// プレイ設定の3つの層（全体・機種・ゲーム）と、その保存方法をまとめたもの。
/// 設定画面とプレイ画面が同じものを参照し、変更はその場で保存・反映する。
/// </summary>
public sealed class PlayContext
{
    public PlayContext(AppSettings app, SystemConfig? system, string? gameKey, string? gameTitle, Action saveApp)
    {
        App = app;
        System = system;
        GameKey = gameKey;
        GameTitle = gameTitle;
        SaveApp = saveApp;
        Game = gameKey != null ? SharedGame(gameKey) : null;
    }

    private static readonly Dictionary<string, WeakReference<GameOverrides>> OpenGames = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// 同じゲームの設定を、遊ぶ画面とメイン画面で同時に開いても、同じものを使う。
    /// 別々に読んで持つと、あとで保存したほうが、先に変えた内容を古い内容で上書きしてしまう
    /// </summary>
    private static GameOverrides SharedGame(string gameKey)
    {
        var loaded = Storage.LoadGame(gameKey);
        var id = Storage.DataDir + "|" + gameKey;
        lock (OpenGames)
        {
            foreach (var dead in OpenGames.Where(x => !x.Value.TryGetTarget(out _)).Select(x => x.Key).ToList()) OpenGames.Remove(dead);
            if (OpenGames.TryGetValue(id, out var known) && known.TryGetTarget(out var open))
            {
                // ファイルが新しくなっていれば（同期ソフトなど）、その内容に合わせる。読めなかったときは、いま持っている内容を使う
                if (!loaded.LoadFailed)
                {
                    open.Play = loaded.Play;
                    open.Cheats = loaded.Cheats;
                }
                return open;
            }
            if (!loaded.LoadFailed) OpenGames[id] = new(loaded);
            return loaded;
        }
    }

    public AppSettings App { get; }
    /// <summary>機種（保存されている設定そのもの。複製ではない）</summary>
    public SystemConfig? System { get; }
    public string? GameKey { get; }
    public string? GameTitle { get; }
    public GameOverrides? Game { get; }
    private Action SaveApp { get; }

    public string CoreName => System != null ? CoreCatalog.CoreNameFor(System) : "";

    /// <summary>"Global" / "System" / "Game" の層</summary>
    public PlaySettings Layer(string scope) => scope switch
    {
        "Game" when Game != null => Game.Play,
        "System" when System != null => System.Play,
        _ => App.Play
    };

    /// <summary>指定した層より下の層だけを重ねた値（上書きしていないときに表示する値）</summary>
    public PlaySettings Inherited(string scope) => scope switch
    {
        "Game" => PlaySettings.Resolve(App.Play, System?.Play),
        "System" => PlaySettings.Resolve(App.Play),
        _ => PlaySettings.Defaults()
    };

    public PlaySettings Resolve() => PlaySettings.Resolve(App.Play, System?.Play, Game?.Play);

    public string BiosDir => BiosCatalog.DirOf(App);

    public void Save()
    {
        SaveApp();
        if (GameKey == null || Game == null) return;
        // 読めなかったゲームの設定は、上書きしないように保存しない。変えた内容が残らないことは知らせる
        if (Game.LoadFailed && !Game.IsEmpty && !warned)
        {
            warned = true;
            Warn(Loc.T("GameSettingsLocked"));
        }
        Storage.SaveGame(GameKey, Game);
    }

    private bool warned;
    /// <summary>保存できないことを知らせる方法</summary>
    public Action<string> Warn { get; set; } = m =>
        Views.MessageWindow.Show(m, "JPEmu Renamer", global::System.Windows.MessageBoxButton.OK, global::System.Windows.MessageBoxImage.Warning);
}
