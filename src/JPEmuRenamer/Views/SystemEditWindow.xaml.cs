// JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
using System.Windows;
using System.Windows.Controls;
using JPEmuRenamer.Emulation;
using JPEmuRenamer.Models;
using JPEmuRenamer.Services;
using JPEmuRenamer.Ui;
using Microsoft.Win32;

namespace JPEmuRenamer.Views;

/// <summary>機種の追加・編集</summary>
public partial class SystemEditWindow : Window
{
    private readonly SystemConfig config;
    private readonly bool isNew;
    private bool loading = true;
    private const string AutoIconTag = "auto";
    /// <summary>「自動」のとき、実機の絵が無い機種に出す線画の種類</summary>
    private string fallbackKind = "cart";

    public SystemConfig? Result { get; private set; }
    public bool Deleted { get; private set; }


    /// <summary>BIOSフォルダ（説明と「開く」ボタンに使う）</summary>
    private readonly string biosDir;

    public SystemEditWindow(SystemConfig? existing, string? biosDir = null)
    {
        InitializeComponent();
        this.biosDir = string.IsNullOrWhiteSpace(biosDir) ? Storage.DefaultBiosDir : biosDir;
        isNew = existing == null;
        config = existing?.Clone() ?? new SystemConfig { Name = "", Extensions = new List<string> { ".zip" } };
        DeleteButton.Visibility = isNew ? Visibility.Collapsed : Visibility.Visible;

        origin = SystemPresets.JapaneseNameOf(config.Name) ?? config.Preset;
        PresetBox.ItemsSource = SystemPresets.All;
        // アイコンの名前は Loc の Icon_cart などから
        AddItem(IconBox, AutoIconTag, Loc.T("IconAuto"));
        foreach (var kind in SystemPresets.IconKinds)
            IconBox.Items.Add(new ComboBoxItem { Content = Loc.T("Icon_" + kind), Tag = kind });
        AddItem(HeaderBox, "Auto", Loc.T("HeaderAuto"));
        AddItem(HeaderBox, "Include", Loc.T("HeaderInclude"));
        AddItem(HeaderBox, "Exclude", Loc.T("HeaderExclude"));
        AddItem(LaunchModeBox, "Core", Loc.T("ModeCore"));
        AddItem(LaunchModeBox, "External", Loc.T("ModeExternal"));

        Fill(config);
        loading = false;
        LaunchModeBox.SelectionChanged += (_, _) => { if (!loading) UpdateCoreStatus(); };
        UpdateIconPreview();
        RefreshCores(config.CoreName);
    }

    /// <summary>元の機種（候補の日本語名）。候補を選んだときに替わる。名前を打っている途中では替えない</summary>
    private string origin = "";

    /// <summary>いま入力している内容の機種（コアや実機の絵を決めるのに使う）</summary>
    private SystemConfig Probe() =>
        new() { Name = NameBox.Text.Trim(), Preset = origin, Extensions = SystemPresets.ParseExtensions(ExtBox.Text) };

    // ---------- 内蔵コア ----------

    /// <summary>入力中のハード名・拡張子から、選べるコアの一覧を作り直す</summary>
    private void RefreshCores(string? select)
    {
        var probe = Probe();
        var candidates = CoreCatalog.CandidatesFor(probe);
        var current = select ?? (CoreBox.SelectedItem as CoreInfo)?.Name;
        loading = true;
        CoreBox.ItemsSource = candidates;
        CoreBox.SelectedItem = candidates.FirstOrDefault(c => c.Name == current) ?? candidates.FirstOrDefault();
        loading = false;
        UpdateCoreStatus();
    }

    private void UpdateCoreStatus()
    {
        // BIOSの説明は、選んでいるコアによって変わることがある
        var probe = Probe();
        UpdateBiosPanel(probe, (CoreBox.SelectedItem as CoreInfo)?.Name);
        UpdateOnline(probe);
        if (CoreBox.SelectedItem is not CoreInfo core)
        {
            CoreStatus.Text = "";
            CoreDownloadButton.IsEnabled = false;
            CoreDownloadButton.Content = Loc.T("CoreDownload");
            return;
        }
        bool installed = CoreCatalog.IsInstalled(core.Name);
        CoreDownloadButton.IsEnabled = true;
        CoreDownloadButton.Content = installed ? Loc.T("CoreUpdate") : Loc.T("CoreDownload");
        CoreStatus.Text = (installed ? Loc.T("CoreInstalled") : Loc.T("CoreNotInstalled"))
                          + (core.HardwareRendered ? "\n" + Loc.T("CoreHwNote") : "");
    }

    /// <summary>
    /// この機種に要るBIOSの説明。ファイルごとに「ある・ない」を出し、BIOSフォルダの直下にその名前で入れればよいことを書く
    /// </summary>
    private void UpdateBiosPanel(SystemConfig probe, string? coreName)
    {
        BiosList.Children.Clear();
        var files = Selected(LaunchModeBox, "Core") == "External" ? new List<BiosFile>() : BiosCatalog.For(probe, coreName);
        if (files.Count == 0)
        {
            BiosPanel.Visibility = Visibility.Collapsed;
            return;
        }
        BiosPanel.Visibility = Visibility.Visible;
        var core = string.IsNullOrEmpty(coreName) ? CoreCatalog.CoreNameFor(probe) : coreName;
        var extra = CoreCatalog.SystemKeyOf(probe) is "ネオジオ" or "アーケード"
            ? RomBox.Text.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(Storage.ResolvePath).ToList()
            : null;
        BiosTitle.Text = Loc.T(files.Any(f => f.Required) ? "BiosPanelTitle" : "BiosPanelTitleOptional");
        BiosHint.Text = Loc.F("BiosPanelHowTo", biosDir);
        foreach (var f in files)
        {
            var loc = BiosCatalog.Locate(f, biosDir, core, extra);
            bool found = loc != null;
            // 名前は合っているが、中身が知られている版のどれとも違う
            bool wrong = loc is { ByContent: false } && !f.Folder && BiosHashes.LooksWrong(loc.Path, loc.Name);
            var name = f.Folder ? f.Path.Replace('/', '\\') + "\\" : f.FileName;
            var line = new TextBlock { TextWrapping = TextWrapping.Wrap, FontSize = 12.5, Margin = new Thickness(0, 2, 0, 0) };
            line.Inlines.Add(new System.Windows.Documents.Run((wrong ? "⚠ " : found ? "✓ " : f.Required ? "✗ " : "– ") + name)
            {
                FontWeight = FontWeights.SemiBold,
                Foreground = (System.Windows.Media.Brush)FindResource(wrong ? "WarnFgBrush" : found ? "OkFgBrush" : f.Required ? "ErrFgBrush" : "MutedBrush"),
            });
            var notes = new List<string>();
            if (loc is { ByContent: true }) notes.Add(Loc.F("BiosByContent", System.IO.Path.GetFileName(loc.Path)));
            if (wrong) notes.Add(Loc.T("BiosLooksWrong"));
            if (!f.Required) notes.Add(Loc.T("BiosOptionalMark"));
            var others = f.Alternatives.Select(System.IO.Path.GetFileName).Where(n => !string.Equals(n, f.FileName, StringComparison.OrdinalIgnoreCase))
                .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (others.Count > 0) notes.Add(Loc.F("BiosAlternatives", string.Join(", ", others)));
            if (f.Note.Length > 0) notes.Add(Loc.T(f.Note));
            if (notes.Count > 0)
                line.Inlines.Add(new System.Windows.Documents.Run("  " + string.Join(" ", notes)) { Foreground = (System.Windows.Media.Brush)FindResource("MutedBrush") });
            BiosList.Children.Add(line);
        }
    }

    /// <summary>「インターネットにつなぐ」は、ネット機能のあるコアを持つ機種（DS・ドリームキャスト・PSP）だけに出す</summary>
    private void UpdateOnline(SystemConfig probe)
    {
        var onlineCore = Selected(LaunchModeBox, "Core") == "External" ? null : CoreCatalog.OnlineCoreFor(probe);
        OnlineCheck.Visibility = onlineCore != null ? Visibility.Visible : Visibility.Collapsed;
        if (onlineCore == null)
        {
            OnlineNote.Visibility = Visibility.Collapsed;
            return;
        }
        var how = onlineCore switch { "melondsds" => "OnlineHowDs", "flycast" => "OnlineHowDc", _ => "OnlineHowPsp" };
        OnlineNote.Text = Loc.T(how) + "\n" + Loc.T("OnlineNote");
        OnlineNote.Visibility = Visibility.Visible;
    }

    /// <summary>つなぐときは、ネット機能のあるコアに切り替える（DS は melonDS DS）</summary>
    private void OnOnlineChanged(object sender, RoutedEventArgs e)
    {
        if (loading || OnlineCheck.IsChecked != true) return;
        var probe = Probe();
        if (CoreCatalog.OnlineCoreFor(probe) is string core && CoreBox.ItemsSource is IEnumerable<CoreInfo> list
            && list.FirstOrDefault(c => c.Name == core) is CoreInfo info)
            CoreBox.SelectedItem = info;
    }

    private void OnOpenBiosFolder(object sender, RoutedEventArgs e)
    {
        BiosCatalog.EnsureDir(biosDir);
        try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("explorer.exe", "\"" + biosDir + "\"") { UseShellExecute = true }); }
        catch { }
    }

    private void OnCoreChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!loading) UpdateCoreStatus();
    }

    private void OnNameOrExtChanged(object sender, RoutedEventArgs e)
    {
        RefreshCores(null);
        UpdateIconPreview();
    }

    private async void OnDownloadCore(object sender, RoutedEventArgs e)
    {
        if (CoreBox.SelectedItem is not CoreInfo core) return;
        if (MessageWindow.Show(this, Loc.F("ConfirmDownloadCoreManual", core.DisplayName, CoreCatalog.BuildbotBase), "JPEmu Renamer",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;
        CoreDownloadButton.IsEnabled = false;
        CoreBox.IsEnabled = false;
        try
        {
            var progress = new Progress<double>(p => CoreStatus.Text = Loc.F("CoreDownloading", core.DisplayName, (int)(p * 100)));
            await CoreCatalog.DownloadAsync(core.Name, progress, CancellationToken.None);
            UpdateCoreStatus();
        }
        catch (Exception ex)
        {
            CoreStatus.Text = Loc.F("CoreDownloadFailed", core.DisplayName, ex.Message);
        }
        finally
        {
            CoreBox.IsEnabled = true;
            CoreDownloadButton.IsEnabled = true;
        }
    }

    private static void AddItem(ComboBox box, string value, string label) =>
        box.Items.Add(new ComboBoxItem { Content = label, Tag = value });

    private static void Select(ComboBox box, string value)
    {
        foreach (ComboBoxItem item in box.Items)
        {
            if ((string)item.Tag == value) { box.SelectedItem = item; return; }
        }
        if (box.Items.Count > 0) box.SelectedIndex = 0;
    }

    private static string Selected(ComboBox box, string fallback) =>
        (box.SelectedItem as ComboBoxItem)?.Tag as string ?? fallback;

    private void Fill(SystemConfig c)
    {
        NameBox.Text = c.Name;
        fallbackKind = c.IconKind;
        Select(IconBox, c.AutoIcon ? AutoIconTag : c.IconKind);
        CustomIconBox.Text = c.CustomIconPath;
        DatBox.Text = c.DatPath;
        RomBox.Text = string.Join(";", c.RomFolders);
        OwnShotBox.Text = c.OwnShotFolder;
        ExtBox.Text = string.Join(";", c.Extensions);
        Select(HeaderBox, c.HeaderMode);
        DisplayOnlyCheck.IsChecked = c.DisplayRenameOnly;
        OnlineCheck.IsChecked = c.Online;
        Select(LaunchModeBox, c.LaunchMode);
        ExeBox.Text = c.EmulatorPath;
        ArgsBox.Text = c.EmulatorArgs;
    }

    private void OnPresetChanged(object sender, SelectionChangedEventArgs e)
    {
        if (loading || PresetBox.SelectedItem is not SystemPreset p) return;
        origin = p.Name;
        NameBox.Text = p.DisplayName;
        ExtBox.Text = p.Extensions;
        fallbackKind = p.Icon;
        choosingPreset = true;
        Select(IconBox, AutoIconTag);
        choosingPreset = false;
        config.Color = p.Color;
        DisplayOnlyCheck.IsChecked = p.DisplayRenameOnly;
        // 内蔵コアで動かない機種は、外部のエミュレーターで起動する（exe は利用者が選ぶ）
        Select(LaunchModeBox, p.ExternalArgs != null && !CoreCatalog.HasCoreFor(p.Name) ? "External" : "Core");
        if (p.ExternalArgs != null) ArgsBox.Text = p.ExternalArgs;
        RefreshCores("");
    }

    private void OnIconChanged(object sender, SelectionChangedEventArgs e)
    {
        // 自作アイコンがあるとそちらが使われるので、アイコンを選び直したら自作アイコンは外す
        if (!loading && !choosingPreset && CustomIconBox != null) CustomIconBox.Text = "";
        UpdateIconPreview();
    }

    private bool choosingPreset;

    private void OnNameChanged(object sender, TextChangedEventArgs e) => UpdateIconPreview();

    private void UpdateIconPreview()
    {
        if (IconPreview == null || IconBox == null || NameBox == null || CustomIconBox == null) return;
        if (BrushUtil.LoadImage(CustomIconBox.Text.Trim().Trim('"')) is { } custom)
        {
            IconPreview.Source = custom;
            return;
        }
        var choice = Selected(IconBox, AutoIconTag);
        bool auto = choice == AutoIconTag;
        IconPreview.Source = OrbIcon.Get(SystemPresets.KeyOf(Probe()), auto ? fallbackKind : choice, auto);
    }

    private void OnBrowseIcon(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog { Filter = "Image|*.png;*.ico;*.jpg;*.jpeg;*.bmp|All|*.*" };
        if (dlg.ShowDialog(this) == true) CustomIconBox.Text = dlg.FileName;
    }

    private void OnBrowseDat(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog { Filter = "DAT|*.xml;*.dat;*.zip|All|*.*" };
        if (dlg.ShowDialog(this) == true) DatBox.Text = dlg.FileName;
    }

    private void OnBrowseRom(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFolderDialog { Multiselect = true };
        if (dlg.ShowDialog(this) != true) return;
        var current = RomBox.Text.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
        foreach (var f in dlg.FolderNames)
            if (!current.Contains(f, StringComparer.OrdinalIgnoreCase)) current.Add(f);
        RomBox.Text = string.Join(";", current);
    }

    private void OnBrowseOwnShot(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFolderDialog();
        if (System.IO.Directory.Exists(OwnShotBox.Text.Trim())) dlg.InitialDirectory = OwnShotBox.Text.Trim();
        if (dlg.ShowDialog(this) == true) OwnShotBox.Text = dlg.FolderName;
    }

    private void OnBrowseExe(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog { Filter = "exe|*.exe|All|*.*" };
        if (dlg.ShowDialog(this) != true) return;
        ExeBox.Text = dlg.FileName;
        if (Selected(LaunchModeBox, "Core") != "External" &&
            MessageWindow.Show(this, Loc.T("SetDefaultExe"), "JPEmu Renamer", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
        {
            Select(LaunchModeBox, "External");
        }
    }

    private void OnDelete(object sender, RoutedEventArgs e)
    {
        if (MessageWindow.Show(this, Loc.F("ConfirmDelete", config.Name), "JPEmu Renamer", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return;
        Deleted = true;
        DialogResult = false;
    }

    private void OnOk(object sender, RoutedEventArgs e)
    {
        var name = NameBox.Text.Trim();
        if (name.Length == 0)
        {
            MessageWindow.Show(this, Loc.T("NameRequired"), "JPEmu Renamer", MessageBoxButton.OK, MessageBoxImage.Information);
            NameBox.Focus();
            return;
        }

        // 前から入っていた画像が無くなっているだけなら、そのままにして止めない
        var customIcon = CustomIconBox.Text.Trim().Trim('"');
        bool keepIcon = customIcon == config.CustomIconPath;
        if (customIcon.Length > 0 && !keepIcon && BrushUtil.LoadImage(customIcon) == null)
        {
            MessageWindow.Show(this, Loc.F("IconUnreadable", customIcon), "JPEmu Renamer", MessageBoxButton.OK, MessageBoxImage.Information);
            CustomIconBox.Focus();
            return;
        }
        // 名前や拡張子を変えて、そのまま Enter で OK にすると、コアの候補が前の名前のままになっている
        RefreshCores(null);

        config.Name = name;
        config.Preset = SystemPresets.KeyOf(Probe()) ?? "";
        var icon = Selected(IconBox, AutoIconTag);
        config.AutoIcon = icon == AutoIconTag;
        config.IconKind = config.AutoIcon ? fallbackKind : icon;
        if (!keepIcon) config.CustomIconPath = CopyCustomIcon(customIcon);
        config.DatPath = Storage.FromInput(DatBox.Text.Trim().Trim('"'));
        config.RomFolders = RomBox.Text.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(f => Storage.FromInput(f.Trim('"'))).ToList();
        config.OwnShotFolder = Storage.FromInput(OwnShotBox.Text.Trim().Trim('"'));
        config.Extensions = SystemPresets.ParseExtensions(ExtBox.Text);
        config.HeaderMode = Selected(HeaderBox, "Auto");
        config.DisplayRenameOnly = DisplayOnlyCheck.IsChecked == true;
        config.Online = OnlineCheck.IsChecked == true && OnlineCheck.Visibility == Visibility.Visible;
        config.LaunchMode = Selected(LaunchModeBox, "Core");
        config.EmulatorPath = Storage.FromInput(ExeBox.Text.Trim().Trim('"'));
        config.EmulatorArgs = string.IsNullOrWhiteSpace(ArgsBox.Text) ? "\"{rom}\"" : ArgsBox.Text.Trim();
        // 候補の先頭（既定）を選んでいるときは空にして、候補の変更に追従させる
        var probe = new SystemConfig { Name = config.Name, Preset = config.Preset, Extensions = config.Extensions, Online = config.Online };
        var chosen = (CoreBox.SelectedItem as CoreInfo)?.Name ?? "";
        config.CoreName = chosen == CoreCatalog.CoreNameFor(probe) ? "" : chosen;

        Result = config;
        DialogResult = true;
    }

    /// <summary>自作アイコンはアプリのデータフォルダにコピーして使う（元画像を消しても表示が残る）</summary>
    private string CopyCustomIcon(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return "";
        try
        {
            path = path.Trim('"');
            if (!File.Exists(path)) return "";
            Directory.CreateDirectory(Storage.IconDir);
            if (System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(path))!
                .Equals(System.IO.Path.GetFullPath(Storage.IconDir), StringComparison.OrdinalIgnoreCase))
                return path;
            var dest = System.IO.Path.Combine(Storage.IconDir, config.Id + System.IO.Path.GetExtension(path).ToLowerInvariant());
            File.Copy(path, dest, true);
            return dest;
        }
        catch
        {
            return path;
        }
    }
}
