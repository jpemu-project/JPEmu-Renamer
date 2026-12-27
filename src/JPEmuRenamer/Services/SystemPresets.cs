// JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
using JPEmuRenamer.Models;

namespace JPEmuRenamer.Services;

/// <summary>
/// 機種追加時の候補（拡張子・アイコン・色を自動で入れる）。日本語以外の表示では英語名を使う。
/// ExternalArgs は、外部のエミュレーターで起動するときの引数。内蔵コアが無い機種（PS Vita など）は、はじめから外部で起動する設定にする
/// </summary>
public record SystemPreset(string Name, string NameEn, string Extensions, string Icon, string Color, bool DisplayRenameOnly = false,
    string? ExternalArgs = null)
{
    public string DisplayName => Loc.Instance.Language == "ja" ? Name : NameEn;
    public override string ToString() => DisplayName;
}

public static class SystemPresets
{
    public static readonly IReadOnlyList<SystemPreset> All = new List<SystemPreset>
    {
        // 任天堂
        new("ファミコン", "Famicom / NES", ".nes;.zip;.7z;.rar", "cart", "#F06B70"),
        new("ディスクシステム", "Famicom Disk System", ".fds;.zip;.7z;.rar", "diskcard", "#F5A524"),
        new("スーパーファミコン", "Super Famicom / SNES", ".sfc;.smc;.zip;.7z;.rar", "cart", "#A78BFA"),
        new("サテラビュー", "Satellaview", ".bs;.zip;.7z;.rar", "cart", "#A78BFA"),
        new("スーファミターボ", "Sufami Turbo", ".st;.zip;.7z;.rar", "cart", "#A78BFA"),
        new("スーパーゲームボーイ", "Super Game Boy", ".gb;.zip;.7z;.rar", "cart", "#A78BFA"),
        new("NINTENDO64", "Nintendo 64", ".z64;.n64;.v64;.zip;.7z;.rar", "cart", "#5B9BFF"),
        new("64DD", "Nintendo 64DD", ".ndd;.zip;.7z;.rar", "diskcard", "#5B9BFF"),
        new("ゲームボーイ", "Game Boy", ".gb;.zip;.7z;.rar", "handV", "#7CC96A"),
        new("ゲームボーイカラー", "Game Boy Color", ".gbc;.zip;.7z;.rar", "handV", "#4FC3D9"),
        new("ゲームボーイアドバンス", "Game Boy Advance", ".gba;.zip;.7z;.rar", "handH", "#8B9CFF"),
        new("バーチャルボーイ", "Virtual Boy", ".vb;.zip;.7z;.rar", "pad", "#E8D35C"),
        new("ポケモンミニ", "Pokémon mini", ".min;.zip;.7z;.rar", "handV", "#F5A524"),
        new("ゲーム&ウオッチ", "Game & Watch", ".mgw;.zip;.7z;.rar", "handH", "#E8D35C"),
        new("ニンテンドーDS", "Nintendo DS", ".nds;.zip;.7z;.rar", "dual", "#C58BF0"),
        new("ニンテンドーDSiウェア", "Nintendo DSiWare", ".nds;.zip;.7z;.rar", "dual", "#8B9CFF"),
        new("ニンテンドー3DS", "Nintendo 3DS", ".3ds;.cci;.cxi;.3dsx", "dual", "#F06B70"),
        new("ゲームキューブ", "GameCube", ".iso;.gcm;.gcz;.rvz;.ciso;.wia;.m3u", "disc", "#A78BFA"),
        new("Wii", "Wii", ".iso;.wbfs;.rvz;.wia;.gcz;.wad;.m3u", "disc", "#B8C2D1"),
        new("Wii U", "Wii U", ".wud;.wux;.wua;.rpx;.iso", "disc", "#4FC3D9", ExternalArgs: "-g \"{rom}\""),
        // セガ
        new("SG-1000", "SG-1000", ".sg;.zip;.7z;.rar", "cart", "#B8C2D1"),
        new("SC-3000", "SC-3000", ".sc;.sg;.bin;.zip;.7z;.rar", "pc", "#B8C2D1"),
        new("マスターシステム", "Master System", ".sms;.zip;.7z;.rar", "cart", "#F06B70"),
        new("メガドライブ", "Mega Drive / Genesis", ".md;.gen;.bin;.zip;.7z;.rar", "cart", "#5B9BFF"),
        new("スーパー32X", "Super 32X", ".32x;.zip;.7z;.rar", "cart", "#E8D35C"),
        new("メガCD", "Mega-CD / Sega CD", ".cue;.chd", "disc", "#8B9CFF"),
        new("キッズコンピュータ ピコ", "Sega Pico", ".md;.bin;.zip;.7z;.rar", "pad", "#7CC96A"),
        new("ゲームギア","Game Gear", ".gg;.zip;.7z;.rar", "handH", "#4FC3D9"),
        new("セガサターン", "Sega Saturn", ".cue;.chd", "disc", "#B8C2D1"),
        new("ドリームキャスト", "Dreamcast", ".gdi;.cdi;.chd;.cue;.m3u", "disc", "#F5A524"),
        new("ビジュアルメモリ", "Sega VMU", ".vms;.dci;.bin", "handV", "#B8C2D1"),
        new("NAOMI", "Sega NAOMI", ".zip;.7z", "arcade", "#B8C2D1", true),
        new("NAOMI 2", "Sega NAOMI 2", ".zip;.7z", "arcade", "#8B9CFF", true),
        new("Model 3", "Sega Model 3", ".zip", "arcade", "#7CC96A", true),
        new("セガ Hikaru", "Sega Hikaru", ".zip;.7z", "arcade", "#F06B70", true),
        new("セガ ST-V", "Sega ST-V (Titan)", ".zip", "arcade", "#B8C2D1", true),
        // NEC・ハドソン
        new("PCエンジン", "PC Engine / TurboGrafx-16", ".pce;.zip;.7z;.rar", "cart", "#FF8A5B"),
        new("PCエンジン スーパーグラフィックス", "PC Engine SuperGrafx", ".sgx;.pce;.zip;.7z;.rar", "cart", "#B8C2D1"),
        new("PCエンジン CD-ROM²","PC Engine CD-ROM²", ".cue;.chd", "disc", "#FF8A5B"),
        new("PC-FX", "PC-FX", ".cue;.chd", "disc", "#B8C2D1"),
        // ソニー
        new("プレイステーション", "PlayStation", ".cue;.chd;.pbp", "disc", "#B8C2D1"),
        new("ポケットステーション", "PocketStation", ".gme;.mcd;.mcr;.mcs;.pss;.bin;.zip;.7z;.rar", "handV", "#B8C2D1"),
        new("プレイステーション2", "PlayStation 2", ".iso;.chd;.cso;.zso;.cue;.bin;.gz;.m3u", "disc", "#5B9BFF"),
        new("PSP", "PSP", ".iso;.cso;.pbp;.chd", "handH", "#5B9BFF"),
        new("プレイステーション3", "PlayStation 3", ".iso;.sfb;.sfo;.pkg", "disc", "#5B9BFF", ExternalArgs: "--no-gui \"{rom}\""),
        new("PS Vita", "PlayStation Vita", ".vpk;.zip;.7z;.rar", "handH", "#5B9BFF", ExternalArgs: "\"{rom}\""),
        // SNK
        new("ネオジオ", "Neo Geo", ".zip", "arcade", "#FF8A5B", true),
        new("ネオジオCD", "Neo Geo CD", ".cue;.chd", "disc", "#FF8A5B"),
        new("ネオジオポケット", "Neo Geo Pocket", ".ngp;.zip;.7z;.rar", "handH", "#E8D35C"),
        new("ネオジオポケットカラー", "Neo Geo Pocket Color", ".ngc;.zip;.7z;.rar", "handH", "#F5A524"),
        // バンダイ
        new("ワンダースワン", "WonderSwan", ".ws;.zip;.7z;.rar", "handH", "#B8C2D1"),
        new("ワンダースワンカラー", "WonderSwan Color", ".wsc;.zip;.7z;.rar", "handH", "#4FC3D9"),
        new("プレイディア", "Playdia", ".cue;.iso;.bin;.zip;.7z;.rar", "disc", "#F5A524"),
        new("Super A'Can", "Super A'Can", ".bin;.rom;.zip;.7z;.rar", "cart", "#A78BFA"),
        // アーケード
        new("アーケード", "Arcade", ".zip;.7z", "arcade", "#F5A524", true),
        new("DICE（初期のアーケード）", "DICE (early arcade)", ".zip", "arcade", "#B8C2D1", true),
        new("CPS1", "CPS-1 / CP System", ".zip;.7z", "arcade", "#F06B70", true),
        new("CPS2", "CPS-2 / CP System II", ".zip;.7z", "arcade", "#5B9BFF", true),
        new("CPS3", "CPS-3 / CP System III", ".zip;.7z", "arcade", "#A78BFA", true),
        new("アトミスウェイブ", "Atomiswave", ".zip;.7z", "arcade", "#4FC3D9", true),
        // エポック社
        new("カセットビジョン", "Cassette Vision", ".bin777;.zip;.7z;.rar", "cart", "#F06B70"),
        new("スーパーカセットビジョン", "Super Cassette Vision", ".bin;.rom;.0;.zip;.7z;.rar", "cart", "#F06B70"),
        // アタリ
        new("アタリ2600", "Atari 2600", ".a26;.bin;.zip;.7z;.rar", "cart", "#F5A524"),
        new("アタリ5200", "Atari 5200", ".a52;.bin;.zip;.7z;.rar", "cart", "#B8C2D1"),
        new("アタリ7800", "Atari 7800", ".a78;.bin;.zip;.7z;.rar", "cart", "#F06B70"),
        new("アタリ リンクス", "Atari Lynx", ".lnx;.zip;.7z;.rar", "handH", "#E8D35C"),
        new("アタリ ジャガー", "Atari Jaguar", ".j64;.jag;.zip;.7z;.rar", "cart", "#F06B70"),
        new("アタリ ジャガーCD", "Atari Jaguar CD", ".cue;.cdi;.chd", "disc", "#F06B70"),
        new("Atari 800", "Atari 8-bit", ".atr;.xex;.xfd;.atx;.cas;.car;.rom;.zip;.7z;.rar", "pc", "#F5A524"),
        new("Atari ST", "Atari ST", ".st;.msa;.stx;.dim;.ipf;.m3u;.zip;.7z;.rar", "pc", "#B8C2D1"),
        new("Atari STE", "Atari STE", ".st;.msa;.stx;.ipf;.m3u;.zip;.7z;.rar", "pc", "#5B9BFF"),
        new("Atari TT", "Atari TT", ".st;.msa;.stx;.ipf;.hd;.m3u;.zip;.7z;.rar", "pc", "#A78BFA"),
        new("Atari Falcon", "Atari Falcon", ".st;.msa;.stx;.ipf;.m3u;.zip;.7z;.rar", "pc", "#8B9CFF"),
        // マイクロソフト
        new("Xbox", "Microsoft Xbox", ".iso;.xiso", "disc", "#7CC96A", ExternalArgs: "-dvd_path \"{rom}\""),
        new("Xbox 360", "Microsoft Xbox 360", ".iso;.xex;.zar", "disc", "#7CC96A", ExternalArgs: "\"{rom}\""),
        new("MS-DOS", "MS-DOS", ".zip;.dosz;.exe;.com;.bat;.iso;.img;.cue;.m3u", "pc", "#5B9BFF"),
        new("PC/XT", "IBM PC/XT", ".img;.zip;.7z;.rar", "pc", "#B8C2D1"),
        // 家庭用ゲーム機（そのほか）
        new("3DO", "3DO", ".cue;.chd;.iso", "disc", "#E8D35C"),
        new("コレコビジョン", "ColecoVision", ".col;.zip;.7z;.rar", "cart", "#5B9BFF"),
        new("コレコ アダム", "Coleco ADAM", ".ddp;.dsk;.m3u;.zip;.7z;.rar", "pc", "#5B9BFF"),
        new("インテレビジョン", "Intellivision", ".int;.bin;.zip;.7z;.rar", "cart", "#E8D35C"),
        new("ベクトレックス", "Vectrex", ".vec;.zip;.7z;.rar", "pad", "#B8C2D1"),
        new("オデッセイ²", "Odyssey² / Videopac", ".bin;.zip;.7z;.rar", "cart", "#8B9CFF"),
        new("ビデオパック+", "Videopac+", ".bin;.zip;.7z;.rar", "cart", "#8B9CFF"),
        new("チャンネルF", "Channel F", ".chf;.bin;.zip;.7z;.rar", "cart", "#FF8A5B"),
        new("アルカディア2001", "Arcadia 2001", ".bin;.tvc;.zip;.7z;.rar", "cart", "#4FC3D9"),
        new("VC 4000", "Interton VC 4000", ".bin;.zip;.7z;.rar", "cart", "#F06B70"),
        new("クリエイティビジョン", "CreatiVision", ".rom;.bin;.zip;.7z;.rar", "cart", "#5B9BFF"),
        new("マイビジョン", "My Vision", ".myv;.bin;.zip;.7z;.rar", "pad", "#E8D35C"),
        new("ハイパースキャン", "HyperScan", ".cue;.bin;.zip;.7z;.rar", "disc", "#7CC96A"),
        new("NUON", "NUON", ".cue;.iso;.chd;.run;.cof;.nuon", "disc", "#A78BFA"),
        new("CD-i", "Philips CD-i", ".chd;.iso;.cue", "disc", "#A78BFA"),
        new("レーザーディスク", "Laserdisc / DirkSimple", ".dirksimple;.ogv", "disc", "#A78BFA"),
        new("メガダック", "Mega Duck", ".bin;.zip;.7z;.rar", "handV", "#4FC3D9"),
        new("スーパービジョン", "Supervision", ".sv;.bin;.zip;.7z;.rar", "handV", "#7CC96A"),
        new("たまごっち", "Tamagotchi", ".b;.bin;.rom;.zip;.7z;.rar", "handV", "#F5A524"),
        new("P/ECE", "P/ECE", ".pfi;.zip;.7z;.rar", "handH", "#4FC3D9"),
        new("Dingoo A320", "Dingoo A320", ".app;.sim", "handH", "#7CC96A"),
        new("GameTank", "GameTank", ".gtr", "cart", "#4FC3D9"),
        new("Uzebox", "Uzebox", ".uze;.zip;.7z;.rar", "pad", "#7CC96A"),
        new("Arduboy", "Arduboy", ".hex;.arduboy;.zip;.7z;.rar", "handH", "#B8C2D1"),
        new("Java の携帯ゲーム", "Java ME / J2ME", ".jar;.jad;.jam;.zip;.7z;.rar", "handV", "#F06B70"),
        new("TI-83", "TI-83", ".8xp;.8xk;.8xg", "handV", "#B8C2D1"),
        new("Palm OS", "Palm OS", ".prc;.pqa;.img;.zip;.7z;.rar", "handV", "#7CC96A"),
        // 日本のパソコン
        new("MSX", "MSX", ".rom;.mx1;.dsk;.cas;.m3u;.zip;.7z;.rar", "pc", "#5B9BFF"),
        new("MSX2", "MSX2", ".rom;.mx2;.dsk;.m3u;.zip;.7z;.rar", "pc", "#A78BFA"),
        new("MSX2+", "MSX2+", ".rom;.mx2;.dsk;.cas;.m3u;.zip;.7z;.rar", "pc", "#E86AA8"),
        new("MSX turboR", "MSX turbo R", ".rom;.mx2;.dsk;.m3u;.zip;.7z;.rar", "pc", "#D8343C"),
        new("スペクトラビデオ", "Spectravideo", ".cas;.rom;.dsk;.zip;.7z;.rar", "pc", "#F06B70"),
        new("PC-8801", "PC-8801", ".d88;.88d;.t88;.cmt;.m3u;.zip;.7z;.rar", "pc", "#7CC96A"),
        new("PC-9801", "PC-9801", ".d98;.98d;.fdi;.hdi;.hdm;.fdd;.nhd;.d88;.m3u;.zip;.7z;.rar", "pc", "#B8C2D1"),
        new("X1", "X1", ".2d;.2hd;.d88;.88d;.hdm;.tfd;.m3u;.zip;.7z;.rar", "pc", "#F5A524"),
        new("X68000", "X68000", ".dim;.xdf;.hdm;.2hd;.d88;.hdf;.m3u;.zip;.7z;.rar", "pc", "#F06B70"),
        new("FM TOWNS", "FM Towns", ".cue;.chd;.iso;.d88;.m3u", "pc", "#5B9BFF"),
        // 海外のパソコン
        new("コモドール64", "Commodore 64", ".d64;.t64;.prg;.crt;.tap;.m3u;.zip;.7z;.rar", "pc", "#8B9CFF"),
        new("コモドール128", "Commodore 128", ".d64;.d71;.d81;.prg;.t64;.crt;.tap;.m3u;.zip;.7z;.rar", "pc", "#5B9BFF"),
        new("VIC-20", "Commodore VIC-20", ".prg;.d64;.crt;.tap;.20;.40;.60;.a0;.b0;.zip;.7z;.rar", "pc", "#F5A524"),
        new("Plus/4", "Commodore Plus/4", ".prg;.d64;.t64;.tap;.crt;.zip;.7z;.rar", "pc", "#B8C2D1"),
        new("PET", "Commodore PET", ".prg;.d64;.tap;.zip;.7z;.rar", "pc", "#7CC96A"),
        new("CBM-II", "Commodore CBM-II", ".prg;.d80;.d82;.crt;.zip;.7z;.rar", "pc", "#B8C2D1"),
        new("CBM-500", "Commodore CBM-500 / P500", ".prg;.d80;.d82;.crt;.zip;.7z;.rar", "pc", "#E8D35C"),
        new("Amiga", "Amiga", ".adf;.hdf;.ipf;.lha;.m3u;.zip;.7z;.rar", "pc", "#FF8A5B"),
        new("Amiga CD32", "Amiga CD32", ".cue;.chd;.iso;.m3u", "disc", "#FF8A5B"),
        new("CDTV", "Commodore CDTV", ".cue;.chd;.iso;.m3u", "disc", "#B8C2D1"),
        new("ZX Spectrum", "ZX Spectrum", ".tzx;.tap;.z80;.sna;.dsk;.zip;.7z;.rar", "pc", "#4FC3D9"),
        new("ZX81", "ZX81", ".p;.tzx;.t81;.zip;.7z;.rar", "pc", "#B8C2D1"),
        new("Amstrad CPC", "Amstrad CPC", ".dsk;.sna;.cdt;.zip;.7z;.rar", "pc", "#E8D35C"),
        new("BBC Micro", "BBC Micro", ".ssd;.dsd;.zip;.7z;.rar", "pc", "#F06B70"),
        new("Apple II", "Apple II", ".dsk;.do;.po;.nib;.woz;.2mg;.hdv;.zip;.7z;.rar", "pc", "#7CC96A"),
        new("マッキントッシュ", "Macintosh", ".dsk;.img;.hfv;.zip;.7z;.rar", "pc", "#B8C2D1"),
        new("Thomson MO/TO", "Thomson MO/TO", ".fd;.sap;.k7;.m5;.m7;.rom;.zip;.7z;.rar", "pc", "#5B9BFF"),
        new("Enterprise 128", "Enterprise 128", ".img;.dsk;.tap;.com;.trn;.128;.bas;.zip;.7z;.rar", "pc", "#5B9BFF"),
        new("P2000T", "Philips P2000T", ".cas;.zip;.7z;.rar", "pc", "#B8C2D1"),
        new("TV-Computer", "Videoton TV-Computer", ".cas;.tvcwav;.dsk;.zip;.7z;.rar", "pc", "#F5A524"),
        new("BK-0010", "Elektronika BK", ".bin;.zip;.7z;.rar", "pc", "#F06B70"),
        new("Galaksija", "Galaksija", ".gal", "pc", "#F5A524"),
        new("Commander X16", "Commander X16", ".prg;.img;.bas;.crt;.zip;.7z;.rar", "pc", "#8B9CFF"),
        // ゲームを作る仕組み
        new("PICO-8", "PICO-8", ".p8;.png", "pad", "#F06B70"),
        new("RPGツクール 2000・2003", "RPG Maker 2000 and 2003", ".ldb;.zip;.lzh;.easyrpg", "pc", "#F5A524"),
        new("CHIP-8", "CHIP-8", ".ch8;.sc8;.xo8;.zip;.7z;.rar", "pc", "#7CC96A"),
        new("Z-Machine", "Z-Machine / Infocom", ".z1;.z3;.z5;.z8;.dat", "pc", "#E8D35C"),
        // 昔のパソコンのゲーム（ゲームのデータを読むエンジン）と、ゲーム制作用の仮想のゲーム機
        new("ScummVM", "ScummVM", ".scummvm", "pc", "#7CC96A"),
        new("Doom", "Doom", ".wad;.iwad;.pwad;.pk3;.zip;.7z;.rar", "pc", "#F06B70"),
        new("Quake", "Quake", ".pak", "pc", "#F5A524"),
        new("TIC-80", "TIC-80", ".tic;.zip;.7z;.rar", "pad", "#5B9BFF"),
        new("WASM-4", "WASM-4", ".wasm;.zip;.7z;.rar", "pad", "#7CC96A"),
        new("Vircon32", "Vircon32", ".v32;.zip;.7z;.rar", "cart", "#A78BFA"),
        new("LowRes NX", "LowRes NX", ".nx;.zip;.7z;.rar", "handH", "#4FC3D9"),
        new("その他", "Other", ".zip", "pad", "#E8D35C"),
    };

    /// <summary>
    /// 候補の名前（日本語・英語のどちらでも）から、日本語の名前を返す。
    /// 書き方の違い（全角・半角、「²」と「2」、大文字・小文字、空白・「-」「・」の有無）は同じとみなす。
    /// 英語名は「Famicom / NES」の「NES」のように、「/」で区切ったどちらでもよい。
    /// </summary>
    public static string? JapaneseNameOf(string name)
    {
        var n = NormalizeName(name);
        if (n.Length == 0) return null;
        return All.FirstOrDefault(p => NormalizeName(p.Name) == n || NormalizeName(p.NameEn) == n
                                       || p.NameEn.Split('/').Any(e => NormalizeName(e) == n))?.Name;
    }

    /// <summary>
    /// この機種が候補のどれか（日本語名。分からなければ null）。名前が候補と同じならそれ、違えば覚えておいた元の機種。
    /// 拡張子を元の機種とまったく違うものに変えたときは、別の機種に作り替えたとみて、元の機種は使わない
    /// </summary>
    public static string? KeyOf(SystemConfig sys)
    {
        if (JapaneseNameOf(sys.Name) is string named) return named;
        if (string.IsNullOrEmpty(sys.Preset) || All.FirstOrDefault(p => p.Name == sys.Preset) is not { } origin) return null;
        var own = GameExtensions(sys.Extensions);
        var known = GameExtensions(ParseExtensions(origin.Extensions));
        return own.Count == 0 || known.Count == 0 || own.Overlaps(known) ? origin.Name : null;
    }

    /// <summary>
    /// 元の機種を覚えていない古い設定に補う。名前が候補と違うときは、拡張子の組が1つの候補とだけ同じときに限る（決まらなければ空のまま）
    /// </summary>
    public static void FillPreset(SystemConfig sys)
    {
        if (JapaneseNameOf(sys.Name) is string named) { sys.Preset = named; return; }
        if (!string.IsNullOrEmpty(sys.Preset)) return;
        sys.Preset = "";
        var own = GameExtensions(sys.Extensions);
        if (own.Count == 0) return;
        var same = All.Where(p => own.SetEquals(GameExtensions(ParseExtensions(p.Extensions)))).Take(2).ToList();
        if (same.Count == 1) sys.Preset = same[0].Name;
    }

    /// <summary>圧縮ファイルの拡張子は、どの機種にもあるので、見分ける手がかりにしない</summary>
    private static HashSet<string> GameExtensions(IEnumerable<string> extensions) =>
        extensions.Select(e => e.ToLowerInvariant()).Where(e => e is not (".zip" or ".7z" or ".rar")).ToHashSet();

    private static string NormalizeName(string s) =>
        new string(s.Normalize(System.Text.NormalizationForm.FormKC).ToLowerInvariant()
                    .Where(c => !char.IsWhiteSpace(c) && c is not ('-' or '・' or '.' or '_')).ToArray());

    public static readonly IReadOnlyList<string> IconKinds = new[]
    {
        "cart", "diskcard", "disc", "handV", "handH", "dual", "arcade", "pc", "pad"
    };

    public static List<string> ParseExtensions(string text) =>
        text.Split(new[] { ';', ',', ' ' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(e => e.Trim().ToLowerInvariant())
            .Select(e => e.StartsWith('.') ? e : "." + e)
            .Distinct()
            .ToList();
}
