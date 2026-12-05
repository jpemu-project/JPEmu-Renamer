// JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
using System.IO.Compression;
using JPEmuRenamer.Models;
using JPEmuRenamer.Services;

namespace JPEmuRenamer.Tests;

/// <summary>リネーム・移動・元に戻す（ユーザーのファイルを動かすので、消えたり上書きされたりしないことを確かめる）</summary>
public class RenamerTests
{
    [Fact]
    public void Rename_then_undo_restores_the_original_name_and_content()
    {
        using var t = new TempDir();
        var data = Roms.Data(1);
        var from = t.File("game (old).nes", data);
        var sys = Roms.Sys(t.Path);
        var items = Roms.ScanAndMatch(sys, new() { Roms.Dat("スーパーゲーム", data) });

        var r = Renamer.Execute(items, sys, renameInsideZip: false);

        var to = Path.Combine(t.Path, "スーパーゲーム.nes");
        Assert.Empty(r.Errors);
        Assert.False(File.Exists(from));
        Assert.Equal(data, File.ReadAllBytes(to));
        Assert.Single(r.Run.Records);

        var errors = new List<string>();
        Assert.Equal(1, Renamer.Undo(r.Run, errors));
        Assert.Empty(errors);
        Assert.Equal(data, File.ReadAllBytes(from));
        Assert.False(File.Exists(to));
        Assert.Empty(r.Run.Records);
    }

    [Fact]
    public void Rename_never_overwrites_an_existing_file()
    {
        using var t = new TempDir();
        var data = Roms.Data(2);
        var from = t.File("a.nes", data);
        var sys = Roms.Sys(t.Path);
        var items = Roms.ScanAndMatch(sys, new() { Roms.Dat("Target", data) });
        // 照合のあとで、同じ名前のファイルが現れた
        var other = t.File("Target.nes", Roms.Data(99));

        var r = Renamer.Execute(items, sys, false);

        Assert.Equal(1, r.Skipped);
        Assert.Single(r.Errors);
        Assert.Equal(data, File.ReadAllBytes(from));
        Assert.Equal(Roms.Data(99), File.ReadAllBytes(other));
        Assert.Empty(r.Run.Records);
    }

    [Fact]
    public void Only_checked_items_are_renamed()
    {
        using var t = new TempDir();
        var data = Roms.Data(3);
        var from = t.File("a.nes", data);
        var sys = Roms.Sys(t.Path);
        var items = Roms.ScanAndMatch(sys, new() { Roms.Dat("B", data) });
        foreach (var i in items) i.IsChecked = false;

        var r = Renamer.Execute(items, sys, false);

        Assert.True(File.Exists(from));
        Assert.Empty(r.Run.Records);
    }

    [Fact]
    public void Case_only_rename_works_and_undoes()
    {
        using var t = new TempDir();
        var data = Roms.Data(4);
        var from = t.File("mario.nes", data);
        var sys = Roms.Sys(t.Path);
        var items = Roms.ScanAndMatch(sys, new() { Roms.Dat("Mario", data) });

        var r = Renamer.Execute(items, sys, false);

        Assert.Empty(r.Errors);
        Assert.Contains("Mario.nes", Directory.GetFiles(t.Path).Select(Path.GetFileName));
        Assert.Equal(1, Renamer.Undo(r.Run, new List<string>()));
        Assert.Contains("mario.nes", Directory.GetFiles(t.Path).Select(Path.GetFileName));
        Assert.Equal(data, File.ReadAllBytes(from));
    }

    [Fact]
    public void Rename_inside_zip_and_undo_restores_the_entry_name()
    {
        using var t = new TempDir();
        var data = Roms.Data(5);
        var zipPath = t.Zip("old.zip", "old.nes", data);
        var sys = Roms.Sys(t.Path);
        var items = Roms.ScanAndMatch(sys, new() { Roms.Dat("New Game", data) });

        var r = Renamer.Execute(items, sys, renameInsideZip: true);

        var newZip = Path.Combine(t.Path, "New Game.zip");
        Assert.Empty(r.Errors);
        using (var z = ZipFile.OpenRead(newZip))
        {
            var e = Assert.Single(z.Entries);
            Assert.Equal("New Game.nes", e.FullName);
            using var s = e.Open();
            using var ms = new MemoryStream();
            s.CopyTo(ms);
            Assert.Equal(data, ms.ToArray());
        }

        Assert.Equal(1, Renamer.Undo(r.Run, new List<string>()));
        using (var z = ZipFile.OpenRead(zipPath))
            Assert.Equal("old.nes", Assert.Single(z.Entries).FullName);
    }

    [Fact]
    public void Move_numbers_the_name_when_the_destination_exists_and_undo_moves_back()
    {
        using var t = new TempDir();
        var src = t.File("in\\unknown.nes", Roms.Data(6));
        var dest = Path.Combine(t.Path, "moved");
        var existing = t.File("moved\\unknown.nes", Roms.Data(7));
        var r = new Renamer.Result(new RenameRun(), 0, new List<string>());

        Renamer.MoveFiles(new[] { src }, dest, r);

        var numbered = Path.Combine(dest, "unknown (2).nes");
        Assert.Equal(Roms.Data(6), File.ReadAllBytes(numbered));
        Assert.Equal(Roms.Data(7), File.ReadAllBytes(existing));
        Assert.Equal(new[] { numbered }, r.Moved);

        Assert.Equal(1, Renamer.Undo(r.Run, new List<string>()));
        Assert.Equal(Roms.Data(6), File.ReadAllBytes(src));
        Assert.Equal(Roms.Data(7), File.ReadAllBytes(existing));
    }

    [Fact]
    public void Undo_does_not_overwrite_a_file_that_took_the_original_name()
    {
        using var t = new TempDir();
        var data = Roms.Data(8);
        var from = t.File("a.nes", data);
        var sys = Roms.Sys(t.Path);
        var r = Renamer.Execute(Roms.ScanAndMatch(sys, new() { Roms.Dat("B", data) }), sys, false);
        // 元の名前に、別のファイルが置かれた
        t.File("a.nes", Roms.Data(9));

        var errors = new List<string>();
        Assert.Equal(0, Renamer.Undo(r.Run, errors));

        Assert.Single(errors);
        Assert.Equal(Roms.Data(9), File.ReadAllBytes(from));
        Assert.Equal(data, File.ReadAllBytes(Path.Combine(t.Path, "B.nes")));
        Assert.Single(r.Run.Records);   // 戻せなかった分は記録に残す
        Assert.False(Renamer.CanUndoAny(r.Run));
    }

    [Fact]
    public void Undo_skips_records_whose_file_is_gone()
    {
        using var t = new TempDir();
        var data = Roms.Data(10);
        t.File("a.nes", data);
        var sys = Roms.Sys(t.Path);
        var r = Renamer.Execute(Roms.ScanAndMatch(sys, new() { Roms.Dat("B", data) }), sys, false);
        File.Delete(Path.Combine(t.Path, "B.nes"));

        var errors = new List<string>();
        Assert.Equal(0, Renamer.Undo(r.Run, errors));
        Assert.Single(errors);
        Assert.Empty(Directory.GetFiles(t.Path));
    }
}
