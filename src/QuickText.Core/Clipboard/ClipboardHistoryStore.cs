using System.Text.Json;
using QuickText.Core.Persistence;

namespace QuickText.Core.Clipboard;

/// <summary>Persists recent text clipboard entries next to machine settings.
/// Bounds memory with a 3-day window, a configurable row cap (default 100, absolute max 300),
/// and a per-entry char ceiling.</summary>
public sealed class ClipboardHistoryStore
{
    public const int DefaultMaxEntries = 100;
    /// <summary>Hard ceiling — settings and hand-edited JSON cannot go above this.</summary>
    public const int AbsoluteMaxEntries = 300;
    /// <summary>Hard ceiling per entry so a huge paste cannot blow RAM or the JSON file.</summary>
    public const int MaxTextChars = 32 * 1024;
    private static readonly TimeSpan Retention = TimeSpan.FromDays(3);

    private readonly string _path;
    private int _maxEntries;
    private List<ClipboardHistoryEntry> _items;

    public ClipboardHistoryStore(string path, int maxEntries = DefaultMaxEntries)
    {
        _path = path;
        _maxEntries = ClampMaxEntries(maxEntries);
        _items = Load();
        // Persist immediately when load-time prune drops rows (oversized / expired file).
        if (Prune(DateTime.UtcNow)) Save();
    }

    public IReadOnlyList<ClipboardHistoryEntry> Items => _items;

    public int MaxEntries => _maxEntries;

    /// <summary>Clamp to 1..<see cref="AbsoluteMaxEntries"/>; non-positive → default.</summary>
    public static int ClampMaxEntries(int value) =>
        value <= 0 ? DefaultMaxEntries : Math.Clamp(value, 1, AbsoluteMaxEntries);

    /// <summary>Live settings change: update the cap and rewrite the file if rows were dropped.</summary>
    public void ApplyMaxEntries(int maxEntries)
    {
        _maxEntries = ClampMaxEntries(maxEntries);
        if (Prune(DateTime.UtcNow))
            Save();
    }

    public void Record(string text, DateTime? utcNow = null)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        var now = utcNow ?? DateTime.UtcNow;
        if (now.Kind == DateTimeKind.Unspecified)
            now = DateTime.SpecifyKind(now, DateTimeKind.Utc);
        else if (now.Kind == DateTimeKind.Local)
            now = now.ToUniversalTime();

        text = text.Length > MaxTextChars ? text[..MaxTextChars] : text;

        if (_items.Count > 0 && string.Equals(_items[0].Text, text, StringComparison.Ordinal))
        {
            _items[0].CreatedUtc = now;
            Prune(now);
            Save();
            return;
        }

        _items.Insert(0, new ClipboardHistoryEntry
        {
            Id = Guid.NewGuid().ToString("N"),
            Text = text,
            CreatedUtc = now,
        });
        Prune(now);
        Save();
    }

    public void Clear()
    {
        _items = new List<ClipboardHistoryEntry>();
        Save();
    }

    /// <returns>True when at least one entry was removed.</returns>
    private bool Prune(DateTime utcNow)
    {
        var before = _items.Count;
        var cutoff = utcNow - Retention;
        _items.RemoveAll(i => i.CreatedUtc < cutoff);
        if (_items.Count > _maxEntries)
            _items.RemoveRange(_maxEntries, _items.Count - _maxEntries);
        return _items.Count != before;
    }

    private List<ClipboardHistoryEntry> Load()
    {
        try
        {
            if (!File.Exists(_path)) return new List<ClipboardHistoryEntry>();
            var file = JsonSerializer.Deserialize<ClipboardHistoryFile>(File.ReadAllText(_path), JsonConfig.Read);
            return file?.Items ?? new List<ClipboardHistoryEntry>();
        }
        catch
        {
            return new List<ClipboardHistoryEntry>();
        }
    }

    private void Save()
    {
        var dir = Path.GetDirectoryName(_path);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        var json = JsonSerializer.Serialize(new ClipboardHistoryFile { Items = _items }, JsonConfig.Write);
        var tmp = _path + ".tmp";
        File.WriteAllText(tmp, json);
        if (File.Exists(_path)) File.Replace(tmp, _path, null);
        else File.Move(tmp, _path);
    }

    private sealed class ClipboardHistoryFile
    {
        public List<ClipboardHistoryEntry> Items { get; set; } = new();
    }
}
