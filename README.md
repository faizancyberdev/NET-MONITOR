# Net Monitor

![.NET](https://img.shields.io/badge/.NET-10.0-%23512BD4) ![Windows](https://img.shields.io/badge/Windows-10%2F11-x64-0078D6) ![License](https://img.shields.io/badge/License-MIT-green)

Lightweight always-on-top network speed widget for Windows. Live ↓ download / ↑ upload speeds, per-app usage, ping, themes, and a system tray presence. Ships as a self-contained single-file installer — no runtime required.

## Features

- Real-time total ↓ / ↑ speeds
- Per-app speeds via kernel ETW (smoothed for stable readings)
- Live-updating tray tooltip
- Themes: Dark, Light, Dark Purple, Follow System
- Dock to tray, lock position, always on top, auto-start
- Bytes or bits; 200 ms–5 s sampling interval

## Install

Grab the latest installer from [Releases](https://github.com/faizancyberdev/NET-MONITOR/releases) and run it.

- **OS:** Windows 10 / 11 (x64)
- **Runtime:** none (self-contained)
- **Admin rights:** required for per-app speeds (ETW); otherwise total speeds still work

## Build

Requires the [.NET SDK 10](https://dotnet.microsoft.com/download/dotnet/10.0).

```powershell
dotnet run -c Release
```

## Release

```powershell
.\build.ps1 -Version x.y.z   # installer + source zip → releases\
git tag vx.y.z && git push origin vx.y.z
gh release create vx.y.z dist/NetMonitorSetup-x.y.z.exe dist/NetMonitor-x.y.z-src.zip --title "Net Monitor x.y.z"
```

Requires [Inno Setup 6](https://jrsoftware.org/isinfo.php) for the installer step.

## Project structure

| File | Purpose |
|---|---|
| `Form1.cs` | Widget UI, tray, menus, drag, themes |
| `NetworkMonitor.cs` | NIC speed sampling |
| `ProcessNetworkMonitor.cs` | Per-app speeds (ETW-first, EStats fallback) |
| `EtTraceMonitor.cs` | Real-time per-PID ETW accounting |
| `LatencyMonitor.cs` | Ping sampling |
| `AppTheme.cs` | Themes + WinForms theming |
| `Settings.cs` / `SettingsForm.cs` | Persisted settings + dialog |
| `AutoStart.cs` | Registry startup |
| `UnitHelper.cs` | Byte/bit formatting |
| `build.ps1` | Build/release pipeline |

## License

[MIT](LICENSE)