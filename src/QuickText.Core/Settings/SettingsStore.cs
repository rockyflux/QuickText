using System.Text.Json;
using QuickText.Core.Persistence;

namespace QuickText.Core.Settings;

public sealed class SettingsStore
{
    private readonly string _path;
    public SettingsStore(string path) => _path = path;

    // %APPDATA%\QuickText\settings.json normally; <exeDir>\Data\settings.json in portable mode.
    public static string DefaultPath => AppPaths.SettingsPath;

    public AppSettings Load()
    {
        try
        {
            if (!File.Exists(_path)) return new AppSettings();
            var json = File.ReadAllText(_path);
            var s = JsonSerializer.Deserialize<AppSettings>(json, JsonConfig.Read) ?? new AppSettings();
            // CheckUpdates defaults ON for a brand-new AppSettings(), but an older settings.json that
            // never persisted the field must keep the prior OFF behaviour — otherwise upgrading
            // would silently start contacting GitHub for every long-time offline user.
            if (!JsonPropertyPresent(json, "CheckUpdates"))
                s.CheckUpdates = false;
            Normalize(s);
            return s;
        }
        catch { return new AppSettings(); }
    }

    /// <summary>True when <paramref name="name"/> appears on the JSON root (case-insensitive).</summary>
    private static bool JsonPropertyPresent(string json, string name)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object) return false;
            foreach (var prop in doc.RootElement.EnumerateObject())
            {
                if (string.Equals(prop.Name, name, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }
        catch { return false; }
    }

    public void Save(AppSettings s)
    {
        Normalize(s);
        var dir = Path.GetDirectoryName(_path)!;
        Directory.CreateDirectory(dir);
        var json = JsonSerializer.Serialize(s, JsonConfig.Write);
        var tmp = _path + ".tmp";
        File.WriteAllText(tmp, json);
        if (File.Exists(_path)) File.Replace(tmp, _path, null);
        else File.Move(tmp, _path);
    }

    private static void Normalize(AppSettings s) =>
        s.ClipboardHistoryMaxEntries =
            Clipboard.ClipboardHistoryStore.ClampMaxEntries(s.ClipboardHistoryMaxEntries);
}
