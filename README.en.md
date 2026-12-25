# QuickText

> A tray snippet manager and text expander for Windows

[简体中文](README.md) · **English**

Lives in the tray. Store email, signatures, templates, replies, prompts, Skills, images once — then in **any input box**, search or type an abbreviation and paste at the cursor.

- Single portable exe — **no account**; update check on startup is on by default (can turn off); AI generate stays opt-in
- Data is local **JSON** (sync-drive friendly; plain text — use a password manager for secrets)
- Dark / light / follow Windows; **18 UI languages**; settings apply instantly

![QuickText — efficient text and prompt manager](docs/images/QuickText高效文本管理工具.png)

## Download

Site: [rockyflux.github.io/QuickText](https://rockyflux.github.io/QuickText/) · **[⬇ Get the latest release](https://github.com/rockyflux/QuickText/releases)** — Windows x64; portable zip and wizard installer both ship.

| File | Needs | Notes |
| --- | --- | --- |
| `QuickText-<version>-win-x64.zip` | nothing | **take this if unsure** (unzip and run) |
| `QuickText-<version>-win-x64-setup.exe` | nothing | wizard installer (default per-user, path editable; optional all-users) |
| `QuickText-<version>-win-x64-needs-dotnet10.zip` | [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0) | much smaller |
| `QuickText.exe` | same as above | no zip — run or overwrite to update |

Unsigned: SmartScreen → **More info → Run anyway**.

Or install with [Scoop](https://scoop.sh):

```powershell
scoop bucket add rockyflux https://github.com/rockyflux/scoop-bucket
scoop install rockyflux/quicktext
```

## Quick start

1. Double-click `QuickText.exe` (stays in the tray; first run seeds a starter library)
2. `F1` opens the full search panel → search → Enter pastes at the cursor; or `Alt+/` opens a caret-anchored quick search panel
3. Tray → **Manager** to edit snippets; **Settings** for hotkey, theme, language, …

Same library also supports **text commands** (abbreviations), `{variable}` templates, optional **clipboard history** (default `Ctrl+Shift+V`), and **AI generate** in the Manager (bring your own key).

## Features

- **Search**: name / pinyin / abbreviation / body; browse by category; favorites and recent
- **Content**: text and images; per-snippet variable placeholders; optional code highlighting
- **Extras**: text commands, clipboard history (text, 3 days / default 100 entries, max 300), Skills import, AI generate
- **Data**: local JSON, export/import backup, daily auto-backup, portable mode (data next to the exe)

## Build

Run `build.bat` from the repo root (menu: build / test / smoke / publish / setup; or `build.bat 1`…`9` to pick directly). The setup target needs [Inno Setup 6](https://jrsoftware.org/isinfo.php) installed. Or:

```bash
dotnet build QuickText.sln -c Debug
dotnet test  tests/QuickText.Core.Tests/QuickText.Core.Tests.csproj
dotnet run  --project src/QuickText.App
dotnet publish src/QuickText.App -c Release -p:PublishProfile=win-x64                 # runtime bundled
dotnet publish src/QuickText.App -c Release -p:PublishProfile=win-x64-needs-dotnet10  # needs .NET 10 Desktop Runtime
```

Requires the .NET 10 SDK. Windows only.
