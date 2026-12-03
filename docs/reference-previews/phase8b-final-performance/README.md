# Phase 8B native performance evidence

The evidence separates the uninterrupted normal-input campaign, earned-checkpoint endurance and controlled rendering diagnostics. All timing groups retain the measured frame stalls. Foreground state is recorded separately from Unity application focus. No timed test needs an external capture process.

- [Phase 8B acceptance report](../../../LIGHTHOUSE_PHASE8B_FINAL_PERFORMANCE_ACCEPTANCE_REPORT.md)
- [Warm Metal build extract](warm-metal-build.txt)
- [Cold Metal build extract](cold-metal-build.txt), [host pressure](cold-host.txt) and [compiler process samples](cold-procs.csv)
- [Cold-built Metal launch](cold-launch/runtime.txt)
- [Disposable campaign and diagnostic harness](harness/README.md)
- [First native campaign timings](campaign/summary.csv), [input trace](campaign/events.txt) and [foreground state](campaign/foreground.csv)
- [Passed full native retest](full-retest/events.txt), [per-act and early/middle/late timings](full-retest/summary.csv) and [desktop samples](full-retest/host-process.csv)
- [Native finale Continue](ending/events.txt), [timing](ending/summary.csv) and [macOS foreground samples](ending/host-process.csv)
- [Native connected pursuit](pursuit/events.txt), [timing](pursuit/summary.csv) and [macOS foreground samples](pursuit/host-process.csv)
- [Sunrise](ending/real-act5-first-light.jpg), [farewell](ending/real-act5-shoreline.jpg), [physical ledger](ending/real-act5-ledger.jpg) and [credits](ending/real-act5-credits.jpg)
- [Compromised checkpoint attempt](endurance/events.txt) and [desktop telemetry](endurance/host-process.csv)
- [Medium render variants](medium-isolation/summary.csv), [staged dimensions and actors](medium-isolation/stages.csv) and [native recorder catalog](medium-isolation/profiler-counters.txt)
- [Stock Act 5 stage showing pause](medium-isolation/Mac-Act5-round-01.jpg) and [Act 5 SSAO-off stage](medium-isolation/Mac-Act5-round-01-no-ssao.jpg)
- [Medium stock and downsample repeats](medium-half-repeat/summary.csv), [desktop state](medium-half-repeat/host-process.csv) and [residency](medium-half-repeat/runtime.txt)
- [Matched baseline Editor measurements](editor-baseline/summary.csv) and [optimized Editor measurements](editor-optimized/summary.csv). Each directory includes its individual stage CSVs in a compressed frame archive.
- [Regression logs](regression/)
- [Profiling runbook](../../performance/PROFILING_RUNBOOK.md)
