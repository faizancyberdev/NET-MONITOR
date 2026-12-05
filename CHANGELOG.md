# Changelog

All notable changes to Net Monitor. Releases are published to [GitHub Releases](https://github.com/faizancyberdev/NET-MONITOR/releases).

## [1.2.4] - 2026-09-09
- Self-contained single-file x64 installer — no .NET runtime needed
- Release pipeline via `build.ps1`; source archives attached to each release

## [1.2.3] - 2026-09-09
- Exponential smoothing (tau ~3.5s) so per-program speeds glide instead of jumping
- Programs hold ~6s after going idle before leaving the list
- Stable speed-based sorting

## [1.2.2] - 2026-09-09
- Live tray tooltip that updates in real time while hovering
- Replaces frozen native Windows tooltip; themed, positioned above cursor, auto-hides on leave

## [1.2.1] - 2026-09-09
- Mini menu opens above the widget (never overlays it, maximized too)
- Program rows as bordered cards with a two-line layout
- Real process name shown under each program (e.g. `brave.exe`)

## [1.2.0] - 2026-09-09
- Real per-program speeds via Windows kernel ETW (TraceEvent-based TCP/IP tracing)
- ETW-first monitoring with EStats fallback; works even without active connection stats
- In-app admin hint

## [1.1.3] - 2026-09-08
- Fixed crash on stripped Windows builds (`GetExtendedTcp6Table` missing)
- Graceful IPv6 fallback via `SupportsIPv6` flag
- Anti-aliased filled arrowheads on expand/restore button

## [1.1.2] - 2026-09-08
- Fixed "No active connections" (per-PID list from all connection PIDs)
- Custom expand/restore icon button (GDI+, MDL2 glyphs)
- Clickable sortable column headers (Program / Speed)
- Right-click to maximize/minimize; settings dialog opens beside widget

## [1.1.1] - 2026-09-08
- Full IPv6 (dual-stack) connection support
- Complete 72-byte TCP ESTATS data struct
- Cloudflare WARP / Tunnel and tunnel friendly names

## [1.1.0] - 2026-09-08
- Rewritten network monitoring engine (per-interface sampling)
- Per-app/program speeds with sortable program list panel
- Light theme added; live settings preview dialog
- Flexible units (bytes/bits) and configurable poll interval (200 ms–5 s)

## [1.0.0] - 2026-09-08
- Initial release: always-on-top speed widget, dark theme, tray integration,
  drag to move / dock to tray, auto-start, framework-dependent installer

[1.2.4]: https://github.com/faizancyberdev/NET-MONITOR/releases/tag/v1.2.4
[1.2.3]: https://github.com/faizancyberdev/NET-MONITOR/releases/tag/v1.2.3
[1.2.2]: https://github.com/faizancyberdev/NET-MONITOR/releases/tag/v1.2.2
[1.2.1]: https://github.com/faizancyberdev/NET-MONITOR/releases/tag/v1.2.1
[1.2.0]: https://github.com/faizancyberdev/NET-MONITOR/releases/tag/v1.2.0
[1.1.3]: https://github.com/faizancyberdev/NET-MONITOR/releases/tag/v1.1.3
[1.1.2]: https://github.com/faizancyberdev/NET-MONITOR/releases/tag/v1.1.2
[1.1.1]: https://github.com/faizancyberdev/NET-MONITOR/releases/tag/v1.1.1
[1.1.0]: https://github.com/faizancyberdev/NET-MONITOR/releases/tag/v1.1.0
[1.0.0]: https://github.com/faizancyberdev/NET-MONITOR/releases/tag/v1.0.0