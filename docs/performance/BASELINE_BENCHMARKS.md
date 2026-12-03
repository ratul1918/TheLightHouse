# Phase 8 baseline benchmarks

Baseline source revision `71268324e`, Unity 6000.6.6f1, Apple M3 MacBook Air, 8 GB unified memory, macOS 27.0.1, Metal and external power. The isolated project used the checked-in campaign scenes and an opt-in capture component. No other Unity workload ran during the sample. [Host evidence](../reference-previews/phase8-performance/baseline/host.txt)

## Editor baseline

The batch Editor used a **2560 × 1398 camera target**. These figures apply to that target, with uncapped output and VSync disabled. Low shaded at scale 0.75. Medium shaded at full scale. A movable staged camera sampled the real scenes at their live rendering settings. Act 5 included fourteen active Drowned. The camera did not place all fourteen in view. The ferry used the actual arrival camera. These staged samples are separate from the normal-input campaign.

| Preset | Workload | FPS | P95 ms | P99 ms | Mean GPU ms |
| --- | --- | ---: | ---: | ---: | ---: |
| Low | Act 3 | 113.65 | 10.85 | 12.00 | 7.12 |
| Medium | Act 3 | 48.59 | 22.21 | 25.25 | 25.77 |
| Low | Act 5 | 112.88 | 11.17 | 13.67 | 7.23 |
| Medium | Act 5 | 44.94 | 29.19 | 31.46 | 28.26 |

[All scenes, CPU/GPU and draw counters](../reference-previews/phase8-performance/baseline/editor-summary.csv) · [Raw staged samples](../reference-previews/phase8-performance/baseline/editor/)

The historical 27.98 ms storm and 130.32 ms finale means came from earlier Editor scenes and configurations. The current Editor samples do not reproduce the extreme finale mean. They reproduce a different Medium GPU limit at this camera resolution. GPU timestamps describe submitted rendering and may lag wall intervals. No Windows performance is inferred from this sample.

## Native Apple Silicon baseline

The disposable non-development arm64 build launched on Metal. The stage trace confirms **1280 × 720** throughout, VSync off and uncapped output. The first window was observed about eight seconds from process launch, including stage setup and settling. The 133-second observed session peaked at 515.7 MiB sampled process RSS.

| Preset | Workload | FPS | Median ms | P95 ms | P99 ms | 1% low FPS | Mean GPU ms |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Low | Act 3 | 129.97 | 6.70 | 12.34 | 18.28 | 39.72 | 5.63 |
| Low | Act 5 | 147.25 | 6.13 | 10.30 | 12.92 | 67.28 | 5.04 |
| Medium | Act 3 | 101.78 | 7.14 | 22.42 | 48.60 | 17.87 | 10.68 |
| Medium | Act 5 | 108.20 | 7.74 | 22.30 | 33.04 | 27.40 | 9.87 |

Medium's average throughput obscured its long-frame tail. Its Act 3 window had five intervals over 50 ms. The 14-figure Act 5 staged counts remained present in both presets. [All native scenes and counters](../reference-previews/phase8-performance/baseline/native720-summary.csv) · [Raw frames, host and RSS](../reference-previews/phase8-performance/baseline/native720/)
