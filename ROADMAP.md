# Roadmap and release gates

Status: development candidate 1.2.0. No promise of completion dates. Do not mark an acceptance gate complete until evidence is linked.

| Phase | Deliverables and acceptance evidence | Status |
|---|---|---|
| 0 — Foundation | CLI manifest, final translations, full 48-trial scheduler and live matrices, real media, English/Danish website, Windows 10/11 multi-DPI manual testing | Source changes made; Windows evidence pending |
| 1 — Trust | Public source, SHA-256, attestations, pinned workflows, security and conduct, portable data, minimal packages, WinGet/Scoop, approved signing | Source/config changes made; distribution and signing pending |
| 2 — Modernization | net48 SDK, separate Core/Windows/App/CLI boundaries, deterministic clock/random tests, scheduler decomposition, versioning and profile migration | SDK path, partial scheduler/safety split and migration started; assembly boundaries and deterministic scheduler pending |
| 3 — Measurement | Receiver timestamps, p50/p95/p99/max, loss, optional high-resolution timer, AC/battery and load tests, 3–5 independent machines, comparable competitor protocol and app warnings | Interval logging, scheduler p99 display and experimental timer added; measurements pending |
| 4 — Accessibility | Simple/advanced modes, system/light/high contrast, Narrator and full keyboard navigation, dynamic localization, status and overlay | Dynamic language loading added; remaining UI/accessibility pending |
| 5 — Automation | Explicitly initiated macro timeline (keys, click/drag/wheel, press length, waits), longer recordings and stop shortcut, scancodes, stop zones and allow/block lists, automatic app profiles, conditional waits and run/stop/status CLI | Pending |
| 6 — Community | Genuine media, labels, Discussions, documentation recipes, launch after trust/measurement gates, timely issue responses and independent coverage | Pending |
| 7 — Platforms | Consider shared modern .NET core/Avalonia, X11 then Wayland research, macOS permission/notarization, ARM64 on demand | Deferred until active Windows community |

## Long-term acceptance criteria
- Signed artifacts, verified install/uninstall via WinGet and Scoop; Authenticode and attestations verified separately.
- Public raw results from 3–5 machines, including p99 absolute interval error. Initial goal: below 1 ms at 100 CPS idle; revise based on evidence.
- No known stuck-input defects after regression and manual failure-path testing; do not promise impossibility of stuck input.
- Keyboard, screen reader and high-contrast testing; ten languages, with at least five native-reviewed before accessibility phase sign-off.
- At least three recurring human contributors, independent coverage and organic download growth. No artificial activity or fabricated reviews.
- Never implement anti-cheat evasion or hidden input.
