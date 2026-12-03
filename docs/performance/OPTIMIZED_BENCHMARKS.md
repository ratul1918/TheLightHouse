# Phase 8 optimized benchmarks

Phase 8B passed a 782.6-second native normal-input campaign at 1280 × 720 Low. MacOS sampled the player foreground, unlocked and awake throughout the recorded check. The per-act P95 range was 17.49–17.82 ms. The highest per-act 1% low was 48.58 FPS. The 20-minute foreground acceptance gate remains open. [Phase 8B acceptance report](../../LIGHTHOUSE_PHASE8B_FINAL_PERFORMANCE_ACCEPTANCE_REPORT.md) · [Native per-act timing](../reference-previews/phase8b-final-performance/full-retest/summary.csv)

The Phase 8B matched Editor repeats improved Low frame time and throughput in both staged acts. The uncapped Medium variants isolated SSAO submission cost and left the timing benefit of downsampling inconclusive. The isolated cold native build took 21 minutes 36 seconds with 704 freshly compiled Lit fragment variants. Its comparable warm build took 52 seconds. [Matched Editor and Medium measurements](../../LIGHTHOUSE_PHASE8B_FINAL_PERFORMANCE_ACCEPTANCE_REPORT.md#matched-editor-rerun) · [Cold and warm build conditions](../../LIGHTHOUSE_PHASE8B_FINAL_PERFORMANCE_ACCEPTANCE_REPORT.md#cold-and-warm-metal-builds)

The optimized capture is a separate run after the graphics, HUD and Drowned changes. Comparisons label Editor versus native arm64 Metal playback, actual output dimensions, scale, cap and workload. The first optimized Editor capture is retained even when it contains startup stalls. Later warm measurements carry a separate label.

[Experiment evidence](../reference-previews/phase8-performance/README.md) · [Baseline](BASELINE_BENCHMARKS.md) · [Reproduction](PROFILING_RUNBOOK.md)

## First optimized Editor run

These 2560 × 1398 stages were collected immediately after moving from the baseline build and updating the scratch project. Medium uses a 0.90 shading scale here and 1.00 in the baseline. Low keeps 0.75 in both. The timings include outliers inside the capture window.

| Workload | Baseline → optimized FPS | Baseline → optimized P95 | Optimized P99 | Optimized 1% low | Optimized submitted GPU mean |
| --- | ---: | ---: | ---: | ---: | ---: |
| Low Act 3 | 113.65 → 65.47 | 10.85 → 34.41 ms | 89.16 ms | 8.87 FPS | 13.77 ms |
| Low Act 5 | 112.88 → 59.82 | 11.17 → 42.33 ms | 137.43 ms | 6.38 FPS | 15.69 ms |
| Medium Act 3 | 48.59 → 47.63 | 22.21 → 30.61 ms | 33.45 ms | 28.86 FPS | 18.65 ms |
| Medium Act 5 | 44.94 → 52.71 | 29.19 → 21.24 ms | 22.99 ms | 37.93 FPS | 24.02 ms |

Low storm draw calls fell from roughly 3,722 to 2,072 and Low finale draw calls fell from roughly 3,101 to 1,827. The first optimized Editor session still hit a 10.14-second Main Menu frame and two multi-second Act 1 intervals. Main Menu’s 139 sampled frames and Act 1’s two frames are retained in the raw data. The run confirms less submission work in Low and a mixed frame-time outcome under first-use conditions. It does not isolate a single cause for the long frames. [First optimized Editor CSV](../reference-previews/phase8-performance/optimized/editor-summary.csv) · [Per-frame rows](../reference-previews/phase8-performance/optimized/editor/)

A warmed Editor repeat with the final configuration still showed 34.74 ms P95 in the Low finale and 32.86–42.60 ms P95 in the Medium stress scenes. This confirms that warming alone did not eliminate the high-resolution Editor frame-time problem. [Warm Editor sample](../reference-previews/phase8-performance/optimized/editor-warm-summary.csv)

## Native 720p headroom

These six-second measurement windows use 1280 × 720 output, VSync off and an uncapped non-development arm64 Metal player. Low shades at 0.75 in both builds. Medium uses 1.00 in the baseline and 0.90 in the optimized player.

| Preset and workload | Baseline → optimized FPS | Baseline → optimized median ms | Baseline → optimized P95 ms | Baseline → optimized P99 ms | Baseline → optimized 1% low FPS |
| --- | ---: | ---: | ---: | ---: | ---: |
| Low storm | 129.97 → 230.27 | 6.70 → 4.09 | 12.34 → 6.34 | 18.28 → 9.25 | 39.72 → 87.23 |
| Low finale | 147.25 → 235.13 | 6.13 → 3.81 | 10.30 → 6.95 | 12.92 → 9.73 | 67.28 → 81.60 |
| Medium storm | 101.78 → 84.10 | 7.14 → 10.53 | 22.42 → 20.68 | 48.60 → 35.33 | 17.87 → 21.26 |
| Medium finale | 108.20 → 91.23 | 7.74 → 9.41 | 22.30 → 20.98 | 33.04 → 46.69 | 27.40 → 17.57 |

Low drew about 2,070 calls in the storm and 1,835 in the finale, down from 3,726 and 3,104. Mean submitted GPU timings improved from 5.63 to 3.50 ms and from 5.04 to 3.25 ms, respectively. Medium lowered submitted GPU times in both workloads, but logged higher main-thread times and the finale’s 1% low regressed. Its 20.68–20.98 ms P95 still exceeds the frame budget. The optimized staged session peaked at 394.3 MiB sampled RSS, compared with 515.7 MiB for the baseline. Both launches reached the first staged window at the eight-second poll. Process RSS and host memory pressure vary across these sequential runs. [Native 720p optimized data](../reference-previews/phase8-performance/optimized/native720-summary.csv) · [Raw timing, pressure and memory](../reference-previews/phase8-performance/optimized/native720/)

## Short capped 720p comparison

The 255-second process run timed two 25-second storm and finale windows per tier at a 60 FPS cap with VSync off. The eight windows averaged **59.52–59.80 FPS**. Median was 16.68–16.70 ms, P95 17.01–17.42 ms and P99 17.58–18.07 ms. The 1% lows ranged from 45.91 to 53.14 FPS. A Low storm interval measured 53.83 ms. The other seven windows had no intervals above 50 ms. Peak RSS was 405.4 MiB. The OS reported no thermal warning during or after the run. [Capped stages and counters](../reference-previews/phase8-performance/optimized/native720-capped-summary.csv) · [Extended system samples](../reference-previews/phase8-performance/optimized/native720-capped/)

## Endurance diagnostic

The longer player series initially ran near 60 FPS for the first three five-second bins, then fell to roughly 20 FPS. macOS reported the console locked during the slow stretch. Early affected Low windows showed about 83–85 ms P95 and 91–92 ms P99, while submitted GPU means stayed near 6 ms. An OS stack sample found the main thread mostly waiting in the AppKit run loop, and macOS reported no thermal warning. The exact lock onset was outside the recorded system snapshots. Those windows describe a locked desktop and are unsuitable for foreground gameplay or thermal acceptance. [Diagnostic data](../reference-previews/phase8-performance/optimized/native720-lock-diagnostic-summary.csv) · [Lock and event-loop observations](../reference-previews/phase8-performance/optimized/native720-lock-diagnostic/diagnosis.txt)

The diagnostic completed all 24 50-second windows, including twelve Act 5 windows with fourteen active figures each. Excluding the mixed first stage, Low ranged from 19.91 to 23.32 FPS with 82.53–87.43 ms P95. Medium ranged from 17.08 to 21.53 FPS with 84.00–91.86 ms P95. Peak sampled RSS was 495.2 MiB. Unity reserved about 558 MiB during Low and 560 MiB during Medium. Those process and Unity figures describe different memory measurements. [Raw frames, RSS and OS observations](../reference-previews/phase8-performance/optimized/native720-lock-diagnostic/)

## Alternate outputs and higher presets

| Actual output and tier | Act 3 FPS / P95 | Act 5 FPS / P95 |
| --- | ---: | ---: |
| 1440 × 900 Low | 462.96 / 2.78 ms | 458.21 / 2.74 ms |
| 1440 × 900 Medium | 197.79 / 6.29 ms | 163.07 / 9.75 ms |
| 1920 × 1080 Low | 101.97 / 16.25 ms | 103.78 / 13.77 ms |
| 1920 × 1080 Medium | 69.72 / 16.56 ms | 76.71 / 14.79 ms |
| 2560 × 1664 Low | 104.32 / 16.87 ms | 110.09 / 10.36 ms |
| 2560 × 1664 Medium | 51.08 / 20.85 ms | 54.29 / 19.49 ms |
| 1280 × 720 High | 39.25 / 34.79 ms | 62.07 / 27.30 ms |
| 1280 × 720 Ultra | 62.83 / 24.16 ms | 72.16 / 21.11 ms |

These are short uncapped runs launched sequentially. The surprisingly high 900p numbers are recorded as observed. The tests were not interleaved and cannot isolate resolution from host state, first use and load order. High’s storm included a 3.07-second interval. High and Ultra exceeded the frame budget at P95 in both workloads. At the panel’s native pixel dimensions, Medium also fell below 60 FPS on average in both scenes. [900p data](../reference-previews/phase8-performance/optimized/native900-summary.csv) · [1080p data](../reference-previews/phase8-performance/optimized/native1080-summary.csv) · [2560 × 1664 data](../reference-previews/phase8-performance/optimized/native-retina-summary.csv) · [High and Ultra data](../reference-previews/phase8-performance/optimized/native-high-ultra-summary.csv)
