# Net Monitor

![.NET](https://img.shields.io/badge/.NET-10.0-%23512BD4) ![Windows](https://img.shields.io/badge/Windows-10%2F11-x64-0078D6) ![License](https://img.shields.io/badge/License-MIT-green)

A tiny always-on-top **network speed widget** for Windows: live ↓ download / ↑ upload, per-app speeds, ping, themes, tray. Self-contained installer — no runtime to install.

## Features
- Real-time total ↓ / ↑ speeds
- Per-app speeds (ETW-based, smoothed)
- Live tray tooltip while hovering
- Themes: Dark, Light, Dark Purple, Follow System
- Dock to tray, lock position, always on top, auto-start
- Units: bytes/s or bits/s; 200 ms–5 s interval

## Requirements
| | |
|---|---|
| OS | Windows 10 / 11 (x64) |
| Runtime | None (installer is self-contained) |
| Build only | [.NET SDK 10](https://dotnet.microsoft.com/download/dotnet/10.0) + [Inno Setup 6](https://jrsoftware.org/isinfo.php) |

> Per-app speeds need admin (ETW). App shows a hint if not elevated.

## Download
Each [release](https://github.com/Mrmalik47/NET-MONITOR-/releases) includes an installer + source zip.

**Latest — v1.2.4**: [`NetMonitorSetup-1.2.4.exe`](releases/NetMonitorSetup-1.2.4.exe) • SHA-256 `A89B41FB7C29A66C54F1B25DC17D4C08BBFC35B1764FA6820401A1AB327F2955`

Verify: `Get-FileHash .\NetMonitorSetup-1.2.4.exe -Algorithm SHA256`

## Build & run
```powershell
dotnet run -c Release
```

## Make a release
```powershell
.\build.ps1 -Version 1.2.5   # builds installer + source zip → releases\
git tag v1.2.5 && git push origin v1.2.5
gh release create v1.2.5 dist/NetMonitorSetup-1.2.5.exe dist/NetMonitor-1.2.5-src.zip --title "Net Monitor 1.2.5"
```

## Project structure
| File | Purpose |
|---|---|
| `Form1.cs` | Widget UI, tray, menus, drag, themes |
| `Form1.Designer.cs` | Tray icon / menu wiring |
| `NetworkMonitor.cs` | NIC speed sampling |
| `ProcessNetworkMonitor.cs` | Per-app speeds (ETW-first) |
| `EtTraceMonitor.cs` | Real-time per-PID ETW |
| `LatencyMonitor.cs` | Ping sampling |
| `AppTheme.cs` | Themes + WinForms theming |
| `Settings.cs` / `SettingsForm.cs` | Persisted settings + dialog |
| `AutoStart.cs` | Registry startup |
| `UnitHelper.cs` | Byte/bit formatting |
| `Program.cs` | Entry point |
| `NetMonitor.iss` | Installer script |
| `build.ps1` | Build/release pipeline |

## Contributing
Fork → branch → PR. Keep it minimal and fast.

## License
[MIT](LICENSE)