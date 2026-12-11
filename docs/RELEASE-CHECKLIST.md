# Release evidence checklist

Use one copy per candidate with the exact source commit and SHA-256. A blank entry is untested, not passed.

| Evidence | Windows 10 | Windows 11 | Notes / artifact link |
|---|---|---|---|
| Legacy regression tests | | | |
| SDK build and xUnit | | | |
| UI regression tests | | | |
| 2 monitors, mixed scaling, negative coordinates | | | |
| Fixed / relative points and sequence recording | | | |
| Hotkeys and physical/emergency stop | | | |
| Key-up and button-up across failure paths | | | |
| Old profiles preserved, future schema rejected | | | |
| Portable data stays adjacent | | | |
| Install / upgrade / uninstall | | | |
| Keyboard-only and Narrator | | | |
| High contrast and 100–200% scaling | | | |
| Full scheduler / live benchmark, p99 and raw intervals | | | |
| High-resolution A/B comparison | | | |
| Signed publisher, SHA-256 and attestation | | | |

Public package verification: WinGet install/uninstall, Scoop install/update/uninstall, exact release URL and hash, verified publisher. Collect results from at least three independent hardware configurations. Review real screenshots/GIF and privacy. No known stuck-input incidents is a release goal, not a guarantee of immunity from all failures.
