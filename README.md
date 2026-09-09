# Net Monitor

![.NET](https://img.shields.io/badge/.NET-10.0-%23512BD4) ![Windows](https://img.shields.io/badge/Windows-10%2F11-x64-0078D6) ![License](https://img.shields.io/badge/License-MIT-green)

A tiny always-on-top **network speed widget** for Windows. Shows live ↓ download / ↑ upload speeds, per-app speeds, ping, themes, and a system tray presence. No runtime to install, no bloat.

## Features

- **Real-time speeds** — total ↓ / ↑ sampled continuously
- **Per-app speeds** — live per-process download/upload with smoothed, stable numbers (ETW-based)
- **Live tray tooltip** — hover the tray icon for updating speeds
- **Themes** — Dark, Light, Dark Purple, or Follow System
- **Dock to tray / lock position / always on top** — place it wherever you want
- **System tray** — show/hide, settings, theme, auto-start, exit
- **Auto-start with Windows**
- **Flexible units** — bytes/s or bits/s; configurable 200 ms–5 s interval
- **Minimal footprint** — WinForms, single small executable

## Requirements

| | |
|---|---|
| OS | Windows 10 / 11, x64 (ARM64 build also supported) |
| Runtime | None — installer is self-contained |
| SDK (only to build) | [.NET SDK 10](https://dotnet.microsoft.com/download/dotnet/10.0) |

> Per-app speeds read kernel ETW data and require the app to run **as administrator**. You'll see a hint in-app if it isn't.

## Download

Prebuilt installers: [`releases/`](releases/) (each release ships an installer + source zip).

**Latest — v1.2.4**

| File | SHA-256 |
|---|---|
| [`NetMonitorSetup-1.2.4.exe`](releases/NetMonitorSetup-1.2.4.exe) | `A89B41FB7C29A66C54F1B25DC17D4C08BBFC35B1764FA6820401A1AB327F2955` |
| [`NetMonitor-1.2.4-src.zip`](releases/NetMonitor-1.2.4-src.zip) | `2FCD44965E9A74A1E037BA37EC11E6186B545BE5F9BFE4C7FD6BF2927D74488C` |

Verify: `Get-FileHash .\NetMonitorSetup-1.2.4.exe -Algorithm SHA256`

## Build from source

```powershell
git clone <repo-url>
dotnet run -c Release
```

## Make a release

One command builds (self-contained, single-file), compiles the installer, and creates the source archive:

```powershell
.\build.ps1                 # uses the <Version> in NetMonitor.csproj
.\build.ps1 -Version 1.2.4
```

Outputs: `dist\NetMonitorSetup-<ver>.exe` + `dist\NetMonitor-<ver>-src.zip`, copied to `releases\`.

On GitHub, pushing a tag builds and publishes automatically:

```powershell
git tag v1.2.4 && git push --tags
```

Requires: .NET SDK 10 + [Inno Setup 6](https://jrsoftware.org/isinfo.php) (CI installs both itself).

## Project structure

| File | Purpose |
|---|---|
| `Form1.cs` | Widget UI, tray, menus, drag, themes |
| `Form1.Designer.cs` | Tray icon / tray menu wiring |
| `NetworkMonitor.cs` | NIC interface speed sampling |
| `ProcessNetworkMonitor.cs` | Per-app speeds (ETW-first, EStats fallback) |
| `EtTraceMonitor.cs` | Real-time per-PID ETW accounting |
| `LatencyMonitor.cs` | Ping / latency sampling |
| `AppTheme.cs` | Theme definitions + WinForms theming |
| `Settings.cs` / `SettingsForm.cs` | Persisted settings + dialog |
| `AutoStart.cs` | Registry startup entry |
| `UnitHelper.cs` | Byte/bit formatting |
| `Program.cs` | Entry point |
| `NetMonitor.iss` | Inno Setup installer script |
| `build.ps1` | One-command build/release pipeline |
| `.github/workflows/ci.yml` | CI build + tag-based releases |

## Contributing

1. Fork, then `git clone` your fork.
2. Branch: `git checkout -b feat/your-feature`.
3. Commit, push, open a pull request.

Keep it minimal and fast — small footprint is the point.

## License

[MIT](LICENSE)