# Phase 8 performance evidence

The data separates staged rendering, native player execution and normal-input campaign coverage. Timed CSV intervals include long frames. Setup and scene loading are reported outside fixed benchmark windows. The samples do not replace human visual or audio review.

- [Baseline summary](baseline/editor-summary.csv) and [host](baseline/host.txt)
- [Native 720p baseline](baseline/native720-summary.csv) and [raw frames and process memory](baseline/native720/)
- [First optimized Editor summary](optimized/editor-summary.csv)
- [Native 720p optimized](optimized/native720-summary.csv) and [raw frames and process memory](optimized/native720/)
- [Native 720p short capped replay](optimized/native720-capped-summary.csv) and [raw stages and pressure](optimized/native720-capped/)
- [Native 720p locked-console diagnostic](optimized/native720-lock-diagnostic-summary.csv) and [observations](optimized/native720-lock-diagnostic/diagnosis.txt)
- [1440 × 900](optimized/native900-summary.csv), [1920 × 1080](optimized/native1080-summary.csv), [2560 × 1664](optimized/native-retina-summary.csv) and [High and Ultra at 720p](optimized/native-high-ultra-summary.csv)
- [Actual Unity renders](visual-comparison/README.md)
- [Fresh normal-input campaign](campaign-regression/fresh-input.txt), [campaign performance rollups](campaign-regression/fresh-timing.csv) and [desktop regression](campaign-regression/regressions.txt)
- [Connected pursuit](campaign-regression/pursuit-input.txt), [physical interactions](campaign-regression/physical-regression.txt), [cinematic UI](campaign-regression/ui-regression.txt) and [regenerated-scene regression](campaign-regression/regenerated-regression.txt)
- [Shader compilation](shader-compilation/) and [audit](../../performance/SHADER_VARIANT_AUDIT.md)
- [Performance report](../../../LIGHTHOUSE_PHASE8_PERFORMANCE_OPTIMIZATION_REPORT.md) and [profiling runbook](../../performance/PROFILING_RUNBOOK.md)
