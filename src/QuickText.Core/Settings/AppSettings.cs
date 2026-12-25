namespace QuickText.Core.Settings;

public sealed class AppSettings
{
    // Single source for the summon combo: the field default AND the settings-UI fallback (when the
    // user clears the summon box) both read this, so "restore default" can't drift from "new default".
    public const string DefaultHotkey = "F1";
    // How the panel is summoned — the two are mutually exclusive: "hotkey" uses Hotkey (a key
    // combo via RegisterHotKey), "tap" uses SummonTapKey (tap/double-tap a lone modifier).
    public string SummonMode { get; set; } = "hotkey";
    public string Hotkey { get; set; } = DefaultHotkey;
    // The lone modifier for "tap" mode (RegisterHotKey can't express a single modifier):
    // one of RCtrl/LCtrl/RShift/LShift (Alt/Win excluded — they have OS side effects).
    public string SummonTapKey { get; set; } = "";
    public bool SummonTapDouble { get; set; }   // true = double-tap, false = single-tap
    public string CaptureHotkey { get; set; } = "";   // save clipboard as a snippet; empty = disabled
    // Dedicated quick-search summon (caret-anchored panel). Independent of Hotkey / tap mode so
    // F1 (or the user's summon combo) stays available. Empty = disabled. Missing field → default.
    public const string DefaultQuickSearchHotkey = "Alt+/";
    public string QuickSearchHotkey { get; set; } = DefaultQuickSearchHotkey;
    // Opt-in clipboard history (text only, 3-day retention + row cap). Missing Enabled → off.
    public bool ClipboardHistoryEnabled { get; set; }
    public const string DefaultClipboardHistoryHotkey = "Ctrl+Shift+V";
    // Empty = no summon hotkey (recording can still run when Enabled).
    public string ClipboardHistoryHotkey { get; set; } = DefaultClipboardHistoryHotkey;
    // How many recent text copies to keep (also bounded by the 3-day window). Missing field →
    // default 100; AbsoluteMaxEntries on the store is the hard ceiling (300).
    public const int DefaultClipboardHistoryMaxEntries = Clipboard.ClipboardHistoryStore.DefaultMaxEntries;
    public const int AbsoluteMaxClipboardHistoryMaxEntries = Clipboard.ClipboardHistoryStore.AbsoluteMaxEntries;
    public int ClipboardHistoryMaxEntries { get; set; } = DefaultClipboardHistoryMaxEntries;
    // "dark" (the design of record) | "light" | "system" (follow the Windows app-theme preference).
    public string Theme { get; set; } = "dark";
    public string DataFolder { get; set; } = "";
    public bool Autostart { get; set; }
    public bool AbbrEnabled { get; set; } = true;
    public string TerminatorChars { get; set; } = " \t\r\n";
    // Auto-prepended to every abbreviation when matching. Fresh installs default to "/";
    // existing settings.json that already wrote this field keeps whatever the user had (often ";").
    public string AbbrPrefix { get; set; } = "/";
    public string AbbrBlacklist { get; set; } = "";   // process names where expansion is disabled, ";"-separated
    // Off by default: restoring means writing the clipboard again shortly after Ctrl+V, and an app
    // that reads the clipboard late then pastes the restored content instead of the snippet. A
    // clobbered clipboard is a smaller surprise than a paste that silently delivers the wrong text.
    public bool RestoreClipboard { get; set; }
    // One-time upgrade marker: placeholder processing used to be always-on; on first launch
    // after the per-snippet opt-in landed, snippets whose body contains {…} get opted in.
    public bool VarsOptInMigrated { get; set; }
    public bool AutoSend { get; set; }
    public bool ClickToSend { get; set; }
    public bool CopyToClipboardOnly { get; set; }   // true = just copy; false = paste into the active app
    public string Language { get; set; } = "";
    public bool EditorWrap { get; set; } = true;   // Manager body editor: wrap vs horizontal scroll (for code)
    // Manager body editor: show a logical-line-number gutter (off by default — plain-text users
    // don't need it; it's for snippets that hold code/JSON).
    public bool EditorLineNumbers { get; set; }
    // Manager: whether the image section is expanded. Collapsed by default so the body editor
    // gets the height; a snippet that HAS an image expands it regardless.
    public bool EditorImageExpanded { get; set; }

    // Remembered "enlarge body" window bounds (0 = unset -> 80% of the active monitor's work area).
    /// <summary>No longer read or written by the app. The enlarged body editor used to reopen at
    /// this remembered absolute position, but on a multi-monitor desktop that meant it always
    /// reopened on whichever monitor it was last closed on, regardless of where the Manager (its
    /// owner) currently is — so it now always centers on the owner's monitor instead, and only the
    /// size (<see cref="BodyWinW"/>/<see cref="BodyWinH"/>) is remembered. Left in place (not
    /// removed) only so existing users' settings.json keeps round-tripping without churn — do not
    /// wire this back up.</summary>
    public double BodyWinX { get; set; }
    /// <summary>No longer read or written — see <see cref="BodyWinX"/>.</summary>
    public double BodyWinY { get; set; }
    public double BodyWinW { get; set; }
    public double BodyWinH { get; set; }
    // ON by default for fresh installs: contact GitHub Releases at startup, and if a newer version
    // exists download its zip and checksums. Staged under Updates; install-and-restart only after
    // the user confirms. Existing settings.json that never wrote this field stay OFF (see
    // SettingsStore.Load) so prior offline-by-default installs are not flipped. AI generate remains
    // a separate opt-in.
    public bool CheckUpdates { get; set; } = true;

    // Where the summon panel appears: "window" (active window's monitor, default),
    // "caret" (near the text caret, falls back to window), "fixed" (remembered position).
    public string PanelPlacement { get; set; } = "window";

    // Remembered search-panel bounds (0 = unset -> center with default size).
    public double PanelX { get; set; }
    public double PanelY { get; set; }
    public double PanelW { get; set; }
    public double PanelH { get; set; }

    // Floating-ball position (0,0 = unset -> bottom-right of the primary work area with a margin).
    // Hide-for-this-session is not persisted: every launch shows the ball again.
    public double FloatBallX { get; set; }
    public double FloatBallY { get; set; }

    // AI provider endpoints. Empty by default so existing settings.json (field absent) keeps the
    // previous "no AI" behaviour. Index 0 is the default; switching default reorders the list.
    public List<AiProviderConfig> AiConfigs { get; set; } = new();
}
