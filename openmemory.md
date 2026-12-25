# QuickText — OpenMemory Guide

Windows-only WPF / .NET 10 tray app: snippet manager + text expander (single-file portable exe). No web stack.

## Overview

- **Solution:** `QuickText.sln` — `src/QuickText.App` (UI + interop), `src/QuickText.Core` (settings, snippets, search, localization), `tests/QuickText.Core.Tests`
- **Entry:** `App.xaml.cs` — single-instance, tray, hotkeys, `--smoke` / `--shots`
- **User data:** installed → `%APPDATA%\QuickText\`; portable → `<exeDir>\Data\` when `QuickText.portable` exists
- **Release assets:** self-contained zip, Inno `*-win-x64-setup.exe` (same exe, no portable marker), framework-dependent zip, bare `QuickText.exe`, `SHA256SUMS.txt`. winget stays on the zip (external; not this repo). Scoop: personal bucket [`rockyflux/scoop-bucket`](https://github.com/rockyflux/scoop-bucket) (`quicktext` → self-contained zip; installed mode / AppData).

## Architecture

- Search panel (`Ui/SearchPanel`) is a process-lifetime singleton (Show/Hide)
- Autostart: `Interop.Autostart` — HKCU Run when installed; Startup-folder shortcut when portable
- Themes: `Theme.xaml` (dark) + `Theme.Light.xaml` overlays; localization via `Strings*.resx` (18 languages)
- Optional installer: `packaging/innosetup/QuickText.iss` — per-user default (`{autopf}`), directory page enabled, optional all-users; CI installs Inno Setup 6 if missing

## Components

- **Quick search (Alt+/)** — `AppSettings.QuickSearchHotkey` (default `Alt+/`, VK_OEM_2); independent of F1/tap summon. Same `SearchPanel` singleton with `_quickMode`: numbered list + side preview, caret-anchored via `Interop.CaretLocator` (GUIThreadInfo → UIA TextPattern → mouse → window). Empty = disabled; Settings under Summon.
- **Default summon hotkey** — `AppSettings.DefaultHotkey` = `F1` (bare function key); site/`README` document F1 + `Alt+/` quick search (v1.1.4). Persisted `Hotkey` in existing settings.json is unchanged.
- **ClipboardHistoryStore** — `%APPDATA%\QuickText\clipboard-history.json` (or portable `Data\`); text-only; 3-day window + configurable row cap (`AppSettings.ClipboardHistoryMaxEntries`, default 100, absolute max 300 via `ClampMaxEntries`); load/settings apply prune rewrite when oversized
- **ClipboardHistoryPanel** — tray + floating-ball context menus open it (`Tray.ClipboardHistory`); header pin (same SearchPanel keep-open glyphs, session-only); footer `FooterSwitch` “show time” (default off); header/footer chrome `DragMove` (skips `ButtonBase`); list-item padding mid-density (`10,5` + template `4,2`); `RelativeTime` shows clock + relative (`HH:mm · …` today, `yyyy/MM/dd HH:mm · …` otherwise)
- **SearchPanel header** — new / manager / settings / pin / **website** (globe → `UpdateService.SiteUrl`); search icon + chrome drag (`OnChromeDrag` → `DragMove`); real move sets `PanelPlacement=fixed` + saves `PanelX/Y`
- **SearchPanel footer** — keyboard hints (↑↓ / esc / …) + result count; **FooterSwitch** autostart toggle sits immediately after the esc hint; footer chrome also drags (skips CheckBox / Thumb)
- **SettingsWindow** — also exposes Autostart via `DarkCheckBox` (same `Interop.Autostart` path)
- **Settings · About** (`SectionAbout`) — version chip (Abbr* brushes), recessed WinBg notes panel from embedded `docs/release-notes/v{ver}.md` via `ReleaseNotes.TryLoad` + `FormatForDisplay`; missing file → `Settings.WhatsNewMissing`
- **UpdateApplier** (`Core/Updates`) — `--apply-update` helper: wait for old PID, copy staged `QuickText.exe` over install path with IO retries, relaunch; paired with `App.OfferInstallUpdate` / tray balloon click
- **FooterSwitch** (`Theme.xaml`) — compact CheckBox track/thumb for chrome that cannot spare a full checkbox

## Patterns

- Caret placement: prefer `CaretLocator.TryLocate` (explicit `AnchorKind`); never claim mouse/window fallback is a real caret. Quick mode always uses it; classic `PanelPlacement=caret` also falls through to it after GUITHREADINFO fails. `PlaceNear` parks the HWND on the **caret’s** monitor (`MonitorFromPoint` + `SetWindowPos` NOZORDER) before DIP math so mixed-DPI secondary screens don’t straddle; compensates SearchPanel chrome inset (18); tries below → above → right → left and clamps the whole window into one work area. Do not use UIA `DocumentRange` as a caret.
- Marketing promo banner: source `docs/images/QuickText高效文本管理工具.png` (README); site copy `site/assets/promo.png` (hero, after interactive stage)
- Persist settings through `AppState.Current.SettingsStore.Save`; for autostart also call `Autostart.Enable/Disable`
- Custom interactive styles must include `IsEnabled` opacity trigger + `AppFocusVisual` (enforced by `--smoke` `RequireDisabledState`)
- Sync live OS autostart state with `Autostart.IsEnabled()`, not only the settings field
- About "本版更新" requires `docs/release-notes/vX.Y.Z.md` matching the assembly version (embedded at Core build); do not delete notes when bumping marketing site version
- In-app updates: `CheckUpdates` defaults ON for fresh installs; existing settings.json missing the field stay OFF (`SettingsStore.Load`). When on, startup runs `CheckForUpdatesAsync`. `UpdateService` stages the zip under Updates (checksum + `.complete`). UI offers confirm install-and-restart; staged exe runs `--apply-update <pid> <targetExe>` (`UpdateApplier`) to wait/copy/relaunch. Never overwrite the running image in place.

## User Defined Namespaces

- [Leave blank - user populates]
