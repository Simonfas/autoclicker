# SF Autoclicker

MIT-licensed, local-first Windows 10/11 mouse and keyboard automation. Native WinForms; no browser engine, account or telemetry. English is the default for new installations; Danish is optional.

## Features

- 1–1,000 target CPS, absolute scheduling, completed-event CPS and adjustable jitter. New profiles use a 0 ms press duration. Existing profiles preserve their own settings.
- Five mouse buttons, repeated clicks, sustained hold and hold/release cycles; keyboard repetition or hold via **Automation and safety → Keyboard automation**.
- Fixed points and ordered sequences, each step with a mouse button, count and delay variation. Optional foreground-client coordinates track a moving target window. Choose a target process and pick points in its client area; changing coordinate mode does not convert saved coordinates.
- Record physical mouse clicks for 15 seconds and replay as a repeating sequence. Recording captures click positions, buttons and approximate inter-click timing, not drags, mouse movement, keyboard text or exact press lengths.
- Physical hotkeys, optional suppression of matching hotkeys, foreground restriction, emergency stop, movement stop and corner failsafe. Modifiers themselves still reach the foreground application.
- Named profiles, tray, optional startup, CSV statistics, GUI and CLI profile import/export, optional release checks and reproducible benchmarks.

Actual rates depend on Windows, hardware and the target. Applications may reject synthetic input. No anti-cheat bypass is included. Only automate where allowed.

## Build and install

On Windows 10/11 with .NET Framework 4.x, run `build.bat` or `powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -Test`. This compiles `sf-autoclicker.exe` and `sf-autoclicker-cli.exe`. The source archive is not a prebuilt executable. Run `test-profiles.bat` for desktop regression checks in an interactive session.

An optional .NET SDK build targeting net48 is available via `build-sdk.ps1 -Test` (includes xUnit). See [architecture](docs/ARCHITECTURE.md).

For an installer, install Inno Setup 6 and run `package.bat`, or `powershell -NoProfile -ExecutionPolicy Bypass -File .\package.ps1 -Repository OWNER/REPO`. See [release guide](RELEASING.md). Uninstall via Windows Installed apps, or delete the portable folder after backing up its `data/` directory. Installed profiles remain in AppData. The portable ZIP includes `portable.flag` and stores profiles, settings and statistics in adjacent `data/`.

## Getting started

Choose CPS or interval, output button, and Repeat or Hold. F6 starts/toggles or acts as the hold trigger; Escape stops. Open **Automation** for keyboard output, point sequences, recording, window-relative coordinates and optional hotkey suppression. For keyboard output select a key other than the configured shortcuts. Stop automation before editing profiles. Set press duration to 0 for maximum repeat rate; longer presses and double-click mode can limit speed.

## Command-line interface

Close the GUI including its tray icon before changing profiles with the CLI.

```powershell
.\sf-autoclicker-cli.exe list
.\sf-autoclicker-cli.exe export "My profile" .\profile.json
.\sf-autoclicker-cli.exe import .\profile.json
.\sf-autoclicker-cli.exe import .\profile.json --replace
.\sf-autoclicker-cli.exe benchmark .\scheduler.csv --repeats 3 --seconds 10
.\sf-autoclicker-cli.exe benchmark .\live.csv --live --repeats 3 --seconds 10
```

Live benchmarks generate real clicks in a dedicated receiver window. Run on a disposable interactive Windows desktop; don't touch the mouse, and press Escape to abort. See [benchmark protocol](benchmarks/README.md).

## Performance & benchmarks

For the 1.2.0 candidate, run `benchmarks/Run-Matrix.ps1` to collect new complete trials, raw intervals and p99 absolute error. No 1.2.0 benchmark numbers are claimed here. The GUI also displays recent scheduler p99 absolute error for simple fixed-rate runs; it is not the independent receiver measurement.

Preliminary Windows measurements for 1.1.0 (one machine, 16 logical processors; median of three completed runs except the single 500 CPS run):

| Target CPS | Window | Timer opt-out | Measured CPS | Process CPU (normalized) |
|---:|---|---|---:|---:|
| 10 | Visible | On | 9.999 | 0.068% |
| 10 | Minimized | On | 9.999 | 0.059% |
| 100 | Visible | On | 99.995 | 0.273% |
| 100 | Minimized | On | 99.991 | 0.166% |
| 500 | Visible | Off | 499.990 | 0.498% |

All 18,200 completed live-test events were received in 25 completed trials, with no skipped slots. The 500 CPS result has only one complete repeat; 1,000 CPS is not yet measured. CPU excludes the dedicated receiver process. These are aggregate rates, not individual click-interval accuracy or guarantees for other applications.

![Timer policy comparison at 100 CPS](benchmarks/results/1.1.0/timer-comparison.svg)

[Full results, limitations and raw CSV data](benchmarks/results/1.1.0/README.md) · [Reproduction method](benchmarks/README.md).

## Distribution and code signing policy

The public repository is [Simonfas/autoclicker](https://github.com/Simonfas/autoclicker). This is a source candidate; release assets, signed binaries and WinGet/Scoop listings are not yet verified or available. Release workflows prepare SHA-256 and provenance attestations; signing and SmartScreen reputation are distinct. See [code signing policy](docs/CODE_SIGNING.md) and [privacy policy](PRIVACY.md).

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md), [roadmap](ROADMAP.md) and [testing](docs/TESTING.md). Built-in English and Danish files are embedded during compilation; additional locale files can be placed in a `languages/` folder beside the executable and selected in the language menu. License: [MIT](LICENSE).
