# SF Autoclicker 1.1.0 — preliminary benchmark results

These are user-supplied measurements from one Windows machine, not independently replicated results. Both CSV files are included unchanged. The full planned benchmark matrix was not completed.

## Environment and method

- Version: 1.1.0; 16 logical processors (reported by the benchmark).
- OS string: `Microsoft Windows NT 6.2.9200.0` as reported by `Environment.OSVersion`. This legacy API can report a compatibility version; the actual Windows release/build, CPU model, RAM and power plan were not supplied.
- Commands: `sf-autoclicker-cli.exe benchmark scheduler.csv` and `sf-autoclicker-cli.exe benchmark live.csv --live` (default: 3 repeats, 10 seconds per run).
- The scheduler test uses a no-op sender. The live test uses SendInput and counts tagged mouse-up messages in a separate receiver process.
- CPU total is the benchmark process CPU time normalized over 16 logical processors; receiver CPU is excluded. It is not whole-system CPU usage or the GUI application's total CPU usage.
- Window state refers to the benchmark form; console visibility/occlusion was not independently verified. Opt-out success was logged for every recorded opt-out-enabled run.
- Full protocol: [benchmark README](../../README.md).

## Live input

| Target CPS | Window | Opt-out | Runs | Median CPS | Median deviation | Median CPU (total) |
|---:|---|---|---:|---:|---:|---:|
| 10 | visible | Off | 3 | 9.998 | -0.017% | 0.049% |
| 10 | visible | On | 3 | 9.999 | -0.005% | 0.068% |
| 10 | minimized | Off | 3 | 9.996 | -0.038% | 0.117% |
| 10 | minimized | On | 3 | 9.999 | -0.006% | 0.059% |
| 100 | visible | Off | 3 | 99.988 | -0.012% | 0.146% |
| 100 | visible | On | 3 | 99.995 | -0.005% | 0.273% |
| 100 | minimized | Off | 3 | 99.911 | -0.089% | 0.966% |
| 100 | minimized | On | 3 | 99.991 | -0.009% | 0.166% |
| 500 | visible | Off | 1 | 499.990 | -0.002% | 0.498% |

Across 25 completed live trials, 18,200 of 18,200 completed events were received, with zero skipped slots. Including the aborted trial, 19,113 of 19,113 events were received. This is delivery observed in the dedicated receiver, not a guarantee for other applications.

The 500 CPS visible/no-opt-out result is a single completed run, not a three-run median. A second trial was aborted after 1.827 seconds (913/913 received; 499.791 CPS) and is retained in the raw data but excluded from the table. No 1,000 CPS results are available.

## Timer policy comparison

![CPU and timing deviation at 100 CPS, minimized](timer-comparison.svg)

At 100 CPS with the benchmark form minimized, median normalized process CPU fell from 0.966% to 0.166% (82.8% relative reduction), and the absolute median signed rate deviation fell from 0.089% to 0.009% (89.9% relative reduction). With the form visible, median CPU rose from 0.146% to 0.273%. This is a preliminary A/B observation on one machine; it does not establish a universal performance improvement. Rate deviation is aggregate throughput error, not per-click timing jitter.

## Scheduler-only results

| Target CPS | Window | Opt-out | Runs | Median CPS | Median deviation | Median CPU (total) |
|---:|---|---|---:|---:|---:|---:|
| 10 | visible | Off | 3 | 9.999 | -0.013% | 0.098% |
| 10 | visible | On | 3 | 9.999 | -0.007% | 0.029% |
| 10 | minimized | Off | 1 | 9.991 | -0.089% | 0.020% |

Only seven scheduler rows were recorded; the minimized/no-opt-out result has one repeat. The remaining matrix is missing. Do not combine scheduler-only rates with live input results.

## Raw data

- [live.csv](live.csv)
- [scheduler.csv](scheduler.csv)

The CSV `error` column contains normal stop reasons as well as errors. Only rows with `Duration limit reached` are included in the tables. Each metric is summarized independently from the recorded CSV values, so rounding may affect displayed comparisons.
