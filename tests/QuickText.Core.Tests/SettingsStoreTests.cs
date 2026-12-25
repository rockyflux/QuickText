using QuickText.Core.Settings;

namespace QuickText.Core.Tests;

public class SettingsStoreTests
{
    private static string TempFile() =>
        Path.Combine(Path.GetTempPath(), "kh_" + Guid.NewGuid().ToString("N") + ".json");

    [Fact]
    public void Load_missing_file_returns_defaults()
    {
        var store = new SettingsStore(TempFile());
        var s = store.Load();
        Assert.Equal(AppSettings.DefaultHotkey, s.Hotkey);
        Assert.True(s.AbbrEnabled);
        Assert.Equal("/", s.AbbrPrefix);
        Assert.Equal(" \t\r\n", s.TerminatorChars);
        Assert.False(s.RestoreClipboard);
        Assert.False(s.ClipboardHistoryEnabled);
        Assert.Equal(AppSettings.DefaultClipboardHistoryHotkey, s.ClipboardHistoryHotkey);
        Assert.Equal(AppSettings.DefaultClipboardHistoryMaxEntries, s.ClipboardHistoryMaxEntries);
        Assert.Equal("", s.Language);
        Assert.True(s.CheckUpdates);   // fresh install: check on startup by default
    }

    [Fact]
    public void CheckUpdates_survives_a_roundtrip()
    {
        var path = TempFile();
        try
        {
            var store = new SettingsStore(path);
            store.Save(new AppSettings { CheckUpdates = false });
            Assert.False(store.Load().CheckUpdates);
            store.Save(new AppSettings { CheckUpdates = true });
            Assert.True(store.Load().CheckUpdates);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void CheckUpdates_missing_from_an_existing_file_stays_off()
    {
        // Prior default was off. Upgrading must not flip long-lived configs that never wrote the key.
        var path = TempFile();
        try
        {
            File.WriteAllText(path, """{"hotkey":"F1","language":"zh-Hans"}""");
            Assert.False(new SettingsStore(path).Load().CheckUpdates);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void Clipboard_history_settings_survive_a_roundtrip()
    {
        var path = TempFile();
        try
        {
            var store = new SettingsStore(path);
            store.Save(new AppSettings
            {
                ClipboardHistoryEnabled = true,
                ClipboardHistoryHotkey = "Alt+V",
                ClipboardHistoryMaxEntries = 200,
            });
            var s = store.Load();
            Assert.True(s.ClipboardHistoryEnabled);
            Assert.Equal("Alt+V", s.ClipboardHistoryHotkey);
            Assert.Equal(200, s.ClipboardHistoryMaxEntries);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void ClipboardHistoryMaxEntries_is_clamped_on_load_and_save()
    {
        var path = TempFile();
        try
        {
            File.WriteAllText(path, """{"clipboardHistoryMaxEntries":999}""");
            var loaded = new SettingsStore(path).Load();
            Assert.Equal(AppSettings.AbsoluteMaxClipboardHistoryMaxEntries, loaded.ClipboardHistoryMaxEntries);

            var store = new SettingsStore(path);
            store.Save(new AppSettings { ClipboardHistoryMaxEntries = 0 });
            Assert.Equal(AppSettings.DefaultClipboardHistoryMaxEntries, store.Load().ClipboardHistoryMaxEntries);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void TerminatorChars_survive_a_roundtrip()
    {
        var path = TempFile();
        try
        {
            var store = new SettingsStore(path);
            store.Save(new AppSettings { TerminatorChars = " \t" });
            Assert.Equal(" \t", store.Load().TerminatorChars);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void Save_then_load_round_trips()
    {
        var path = TempFile();
        var store = new SettingsStore(path);
        store.Save(new AppSettings { Hotkey = "Ctrl+`", Language = "ja", AbbrEnabled = false });
        var s = store.Load();
        Assert.Equal("Ctrl+`", s.Hotkey);
        Assert.Equal("ja", s.Language);
        Assert.False(s.AbbrEnabled);
        File.Delete(path);
    }

    [Fact]
    public void Load_corrupt_file_returns_defaults()
    {
        var path = TempFile();
        File.WriteAllText(path, "{ not valid json");
        var s = new SettingsStore(path).Load();
        Assert.Equal(AppSettings.DefaultHotkey, s.Hotkey);
        File.Delete(path);
    }

    [Fact]
    public void Editor_settings_default_off_and_survive_a_roundtrip()
    {
        var fresh = new AppSettings();
        Assert.False(fresh.EditorLineNumbers);
        Assert.False(fresh.EditorImageExpanded);
        Assert.Equal(0, fresh.BodyWinX);
        Assert.Equal(0, fresh.BodyWinY);
        Assert.Equal(0, fresh.BodyWinW);
        Assert.Equal(0, fresh.BodyWinH);
        Assert.Equal(0, fresh.FloatBallX);
        Assert.Equal(0, fresh.FloatBallY);

        var path = Path.Combine(Path.GetTempPath(), "quicktext-test-" + Guid.NewGuid().ToString("N") + ".json");
        try
        {
            var store = new SettingsStore(path);
            store.Save(new AppSettings
            {
                EditorLineNumbers = true,
                EditorImageExpanded = true,
                BodyWinX = 120, BodyWinY = 80, BodyWinW = 1000, BodyWinH = 700,
            });
            var back = store.Load();
            Assert.True(back.EditorLineNumbers);
            Assert.True(back.EditorImageExpanded);
            Assert.Equal(120, back.BodyWinX);
            Assert.Equal(80, back.BodyWinY);
            Assert.Equal(1000, back.BodyWinW);
            Assert.Equal(700, back.BodyWinH);
        }
        finally { File.Delete(path); }
    }
}
