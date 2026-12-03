# The LightHouse — Phase 8 performance optimization

**Reference configuration:** Apple M3 MacBook Air, 8 GB unified memory, Unity 6000.6.6f1, Metal. 720p native-player performance and sustained acceptance are recorded separately from Editor results. Windows x86-64 remains on the existing DX11 target. The performance test builds are disposable. [Hardware and settings](docs/performance/BASELINE_BENCHMARKS.md) · [Reproduction](docs/performance/PROFILING_RUNBOOK.md)

## Baseline and measured bottlenecks

The baseline used revision `71268324e`. The first current uncapped Editor pass rendered the 2560 × 1398 camera surface. At Medium, Act 3 registered 48.59 FPS and 22.21 ms P95, while Act 5 registered 44.94 FPS and 29.19 ms P95. Mean submitted GPU timings were 25.77 ms and 28.26 ms respectively. Act 5 showed fourteen active Drowned and allowed the actual runtime LOD and presentation behavior. The same Low staging showed 113.65 FPS for Act 3 and 112.88 FPS for Act 5. Sustained performance and normal-input testing carry separate evidence. [Baseline CSV](docs/reference-previews/phase8-performance/baseline/editor-summary.csv)

The dominant observed costs were the high-resolution Medium GPU load, the Metal Lit compilation/cache path and excessive rendering work at low settings. The old Act 3 27.98 ms and Act 5 130.32 ms mean frame times came from earlier Editor workloads. The current short baseline did not reproduce the extreme Act 5 mean. A code audit also found a checkpoint path that bypassed the scale ceiling, repeated allocations for Drowned camera planes and per-signal HUD fade coroutine churn. [Baseline and historical context](docs/performance/BASELINE_BENCHMARKS.md)

## Optimization changes

| System | Implementation and safeguards |
| --- | --- |
| URP and graphics presets | Low uses a dedicated renderer without SSAO, camera-opaque color copy or punctual shadow maps. It keeps depth for the sea and lighting for the flashlight and beacon. Medium caps shading at 0.90 with moderated shadow distance and filtering. High retains the PC feature set. Ultra exposes a distinct longer-range, higher-resolution directional shadow preset. |
| Settings persistence | The existing saved values select Low, Medium, High and Ultra. Both options and checkpoint restoration use the same scale ceiling. Existing frame caps, desktop VSync and display preview authority remain in their existing paths. |
| Environment and lighting | Lower-cost presets reduce shadow cost through the pipeline. The desktop assets strip unused LOD dithering while keeping the authored LOD thresholds, geometry, colliders and navigation. The camera output and depth texture still support the physical environment and shore intersection. |
| Ocean and weather | Deep water skips the foam trigonometry where the authored result is exactly zero. Depth absorption, near-shore foam and the Actor farewell mask retain their existing terms. Weather simulation, rain presentation, flash handling and network modulation keep their authorities. |
| Characters, AI and physics | Drowned observation, pulse and lure reuse one camera frustum per pass. Figure angles, occlusion rules, step and freeze rules and existing sort order are retained. Cached detail sorting removes repeated closure allocations. The motion rigs, bone budgets, surface colliders and Crane navigation remain intact. |
| C# and UI | Lamp and stamina gauges reuse frame-updated fade deadlines, and lamp text updates on a state change. Composure uses cached scene actors with active-state checks. The settings fixture covers Low depth, Medium scale and Ultra selection. |
| Audio and networking | The mixer and network transports keep their existing runtime paths. The phase evaluates the changed rendering and UI paths without altering voice, weather authority, autosave or server dispatch. |
| Loading and asset memory | Benchmark instrumentation records scene-load durations separately and snapshots allocated and reserved Unity memory. The phase avoids sweeping texture, mesh and audio changes without an isolated measurement supporting them. |

[Preset settings](docs/performance/QUALITY_PRESETS.md) · [Event and quality contracts](docs/events.md)

The importer audit found Read/Write disabled on the sampled Daniel, Crane, Boatman and Drowned rigged meshes. The sampled character textures and interim photograph also disable Read/Write. The photograph retains mipmaps and its existing 2K Standalone import ceiling. The authored ocean ambience and Resources fallback share identical audio bytes, but they have separate serialized GUIDs and importer settings. The scenes use the streaming authoring asset and the cue catalog can resolve the Resources asset. The phase preserves those bindings. The full native build logs and stage traces measure aggregate memory. Per-asset audio, texture and mesh residency would require a separate memory capture.

## Metal shader compilation

The baseline retained **704** Lit ForwardLit fragment variants for Metal. The cold attempt had 33 variants ready at 157 seconds with roughly 6 GiB of occupied swap. The warmed baseline produced a 231.0 MiB disposable arm64 app in 142.7 seconds, with 652 cache hits and 52 compilations in that pass.

The first multi-tier trial retained **1,408** variants and took 18.3 minutes to build. Removing unused LOD cross-fade support through URP’s standard settings brought the final build back to **704** variants with all four presets present. The fully cached final candidate built in **17.3 seconds**, with a 0.05-second fragment pass and a **229.0 MiB arm64 Metal player**. Cold-cache speedup remains unmeasured. [Shader audit](docs/performance/SHADER_VARIANT_AUDIT.md) · [Build extracts](docs/reference-previews/phase8-performance/shader-compilation/)

## Phase 8 results

Detailed matched measurements, actual rendered comparisons and native-player results are linked from the benchmark index. CPU, render-thread and GPU timing fields depend on the counters returned by Unity. The summary leaves unavailable counters blank. The camera benchmark includes all timed frames and records scene loading separately. [Benchmark index](docs/reference-previews/phase8-performance/README.md) · [Optimized benchmark conditions](docs/performance/OPTIMIZED_BENCHMARKS.md)

The first optimized Editor run reached 65.47 FPS in the Low storm and 59.82 FPS in the Low finale. Draw calls fell by roughly 44% and 41%, respectively, while P95 rose to 34.41 and 42.33 ms. Medium finale advanced from 44.94 to 52.71 FPS and from 29.19 to 21.24 ms P95. First-use stalls include a 10.14-second Main Menu frame and two multi-second Act 1 intervals. The limited staged captures cannot distinguish asset, driver, Editor or host memory pressure as the cause of those individual stalls. [First optimized raw intervals](docs/reference-previews/phase8-performance/optimized/editor/)

The matched Low screenshots show rain, tower lighting and the finale’s extinguished beacon indicator. In the sampled frames, the shadow changes retain the major forms and lighting cues. Subtle differences in contact shadows and fine silhouettes remain subject to the human review gates. [Matched Unity renders](docs/reference-previews/phase8-performance/visual-comparison/README.md)

At native 720p with the cap off, optimized Low averaged **230.27 FPS** in the storm and **235.13 FPS** in the fourteen-Drowned finale. P95 fell from 12.34 to **6.34 ms** and from 10.30 to **6.95 ms**. Medium's P95 stayed above budget at **20.68 and 20.98 ms**, despite lower mean GPU timing. Medium showed lower uncapped averages and a worse finale P99. These short stages establish headroom and expose remaining tails. The capped endurance series has a separate acceptance gate. Peak sampled RSS was **394.3 MiB optimized and 515.7 MiB baseline**. [Native comparison with CPU, GPU and tail timings](docs/performance/OPTIMIZED_BENCHMARKS.md#native-720p-headroom)

In the short capped native test, every window averaged **59.52–59.80 FPS** and P95 ranged from 17.01 to 17.42 ms. The separate endurance series completed all 24 planned 50-second timing windows. The first short intervals ran about 60 FPS, then pacing dropped. The macOS console reported locked during the affected portion. The later Low windows averaged 19.91–23.32 FPS and Medium averaged 17.08–21.53 FPS. GPU means in those windows were 5.20–5.96 ms for Low and 8.12–8.82 ms for Medium. An OS sample found the main thread mostly waiting in the AppKit run loop. Peak sampled RSS was 495.2 MiB. The lock interfered with foreground and thermal qualification, which remains open. [Short capped data](docs/reference-previews/phase8-performance/optimized/native720-capped-summary.csv) · [Locked-console diagnostic](docs/reference-previews/phase8-performance/optimized/native720-lock-diagnostic/diagnosis.txt)

The Act 4 photograph remains interim artwork. This phase leaves the scene light, glass, authored inspection and evidence texture as previously verified. Photograph glare, likeness and fine-contact review remain human acceptance items. The playable review gallery and its export retain their existing behavior. [Human acceptance](docs/qa/HUMAN_VISUAL_AUDIO_ACCEPTANCE.md)

### Measurement scope

| Workload | Capture path |
| --- | --- |
| Cinematic Main Menu and dawn ferry | Dedicated Main Menu and Act 1 benchmark windows, with the real ferry camera for Act 1. |
| Act 1 approach, tower interior and Act 2 stalking | Normal-input campaign through the island and tower, with per-scene frame and memory rollups. The staged Act 2 sample measures a representative view. |
| Act 3 generator failure, transformation, pursuit and dynamo | Exterior storm stages plus separate normal-input campaign and earned-checkpoint pursuit traces. Moving-camera stages exercise rendering while the live inputs exercise progression, contact checks and the real dynamo. |
| Act 4 radio and investigation | Staged render measurement and normal-input investigation. The live backend fixture has separate service and UI evidence. |
| Act 5 finale, intervention, sunrise and farewell | Dedicated exterior render workload with fourteen active figures, followed by normal-input finale and ending coverage in the campaign. Focused Crane and physical interaction fixtures verify the shore transition and ledger. |
| Scene transitions, credits and return to Main Menu | Asynchronous load durations in the stage CSVs, with campaign trace markers for normal loading and completion. |

Wall frame intervals, timing counters, scene marker rollups and process RSS are recorded separately. The measurements do not provide an isolated per-action GPU cost, a Memory Profiler snapshot per asset type, or a native audio DSP breakdown.

## Fresh campaign and regression

The optimized Unity Play Mode run completed from New Game through all five acts, the final ledger, the credits and the real Main Menu in **785.1 wall-clock seconds**, with **zero deaths and zero retries**. Normal input committed 32 story beats, including the supernatural transformation, protective revelation, authorized sunrise and farewell. Scripted release validation separately passed **34/34 canonical beats, 29 objectives and six transition checks**. The two beats absent from the normal route were A3-B05 and A3-B08. All nine desktop groups passed, including 51 movement and AI checks, 25 interior navigation routes, save hardening, voice and spatial audio, and controls. [Normal-input log](docs/reference-previews/phase8-performance/campaign-regression/fresh-input.txt) · [Desktop regression](docs/reference-previews/phase8-performance/campaign-regression/regressions.txt)

| Act | Editor gameplay FPS from frame counts | Peak tracked Unity allocations | Frames over 50 ms |
| --- | ---: | ---: | ---: |
| 1 | 59.42 | 408.5 MiB | 5 |
| 2 | 59.70 | 413.1 MiB | 4 |
| 3 | 59.69 | 420.3 MiB | 2 |
| 4 | 59.74 | 425.4 MiB | 2 |
| 5 | 59.97 | 417.8 MiB | 1 |

The campaign ran with the fresh profile’s default Low settings. The frame trace includes boundary stalls, including roughly 426 ms at the Act 3 exit and 502 ms in Act 4’s slowest window. Unity reserved up to 1,266.9 MiB in the Editor rollups. Act 5’s five-second P95 readings ranged from 16.79 to 16.86 ms. The 883.89 ms Main Menu startup interval is also in the trace. [Campaign frame and memory rollups](docs/reference-previews/phase8-performance/campaign-regression/fresh-timing.csv)

The isolated scene builder regenerated Main Menu and all five acts. The regenerated content passed all nine desktop groups again and retained the 41 None fade-mode entries and the recorded pipeline settings. Focused Play Mode passed 44 atmosphere assertions and 77 Crane assertions. The authored audio startup audit reported no play-on-awake sources missing a clip. The native player logs retain the post-processing and NavMesh initialization warnings for review. [Regeneration acceptance](docs/reference-previews/phase8-performance/campaign-regression/regenerated-regression.txt) · [Regenerated graphics settings](docs/reference-previews/phase8-performance/campaign-regression/regenerated-render-settings.txt) · [Atmosphere](docs/reference-previews/phase8-performance/campaign-regression/atmosphere.txt) · [Crane](docs/reference-previews/phase8-performance/campaign-regression/crane-regression.txt) · [Startup diagnostics](docs/reference-previews/phase8-performance/standalone/)

All **13 physical interaction scenarios** and **47 cinematic and gameplay UI assertions** passed on the regenerated project. The UI fixture includes 13 menu and display checks, the focus-independent 15-second rollback, the Keep action, settings persistence, loading over actual Act 1 geometry, and camera and movement recovery after skip. The physical fixture includes the torch and axe, generator and dynamo, observation rules, evidence inspection and investigation through credits. [Physical interactions](docs/reference-previews/phase8-performance/campaign-regression/physical-regression.txt) · [UI and cinematics](docs/reference-previews/phase8-performance/campaign-regression/ui-regression.txt)

The earned-checkpoint Act 3 Continue used normal input from the lower storage route through the courtyard and the lantern room, with the generator failure, dynamo lure, cabinet entry and exit, and the escape down the stairs. It finished in **132.5 seconds**, **15.10 metres** from Crane, with zero deaths and retries. The earlier pursuit results remain in the handoff history. [Connected pursuit trace](docs/reference-previews/phase8-performance/campaign-regression/pursuit-input.txt) · [Pursuit rollups](docs/reference-previews/phase8-performance/campaign-regression/pursuit-timing.csv)

The separate pointer fixture passed **75 assertions**. Maven passed all ten tests on H2 and again on isolated PostgreSQL 16.15, including concurrency and WebSocket-related suites. The Unity fixture passed live cloud-only Continue, bounded authenticated weather, offline dynamo operation and checkpoint writing during a real Spring Boot stop, reconnection after restart against the same database, and logout socket closure. Those runs verify functional continuity. Dedicated network dispatch and audio DSP timing profiles remain open. [Pointer test](docs/reference-previews/phase8-performance/campaign-regression/ui-pointer.txt) · [H2](docs/reference-previews/phase8-performance/campaign-regression/backend-h2.txt) · [PostgreSQL](docs/reference-previews/phase8-performance/campaign-regression/backend-postgres-maven.txt) · [Unity service interruption](docs/reference-previews/phase8-performance/campaign-regression/backend-unity.txt)

The current ordinary-movement defense fixtures passed **46 raw guard and light-hit assertions**, **46 raw guard and heavy-hit assertions**, **44 raw guard and shove assertions**, and **34 staged defense assertions**. The heavy and shove tests included both forms, stamina and durability costs, safe separation and recovery. An older cue-driven fixture timed out before contact. Its failure is retained alongside the successful ordinary-movement restaging. [Older cue-driven attempt](docs/reference-previews/phase8-performance/campaign-regression/raw-guard.txt) · [Raw light](docs/reference-previews/phase8-performance/campaign-regression/raw-light-retest.txt) · [Raw heavy](docs/reference-previews/phase8-performance/campaign-regression/heavy-guard.txt) · [Raw shove](docs/reference-previews/phase8-performance/campaign-regression/raw-shove.txt) · [Staged defense](docs/reference-previews/phase8-performance/campaign-regression/staged-defense-34.txt)

## Acceptance checklist

| Requirement | Review gate |
| --- | --- |
| Current hardware, Editor and native baselines | Measured on the reference M3/8 GB Metal machine with actual output sizes and render scales recorded. |
| Four graphics tiers and display settings | Verified in the settings fixtures, native captures and regeneration audit. |
| Metal shader preparation | Warm final build and repeat verified at 704 Lit fragment variants. Fully cold timing and independent first-use costs remain open. |
| Active fourteen-Drowned finale, Crane behavior and completed interactions | Fourteen active in the native Act 5 traces. Atmosphere, Crane, defensive combat, connected pursuit and 13 physical scenarios passed. |
| Native 720p 60 FPS and pacing | Short staged windows averaged near 60 on both tiers. Medium's uncapped tails and the locked-console endurance trace leave foreground acceptance open. |
| Thermal behavior and stable memory | Collected RSS and OS telemetry across the 20-minute staged diagnostic. An unlocked reference-device run is required for thermal qualification. |
| Canonical campaign, saves, audio and UI | Fresh normal input reached credits and Main Menu. Scripted story, release, backend outage and UI checks passed. |
| Windows 60 FPS qualification | Requires measured Windows DX11 performance. |
| Human visual and audio decisions | Remain open for explicit human review. |

## Implementation and reproduction

| Change area | Files |
| --- | --- |
| Pipeline assets | `PC_RPAsset.asset`, `URP_Low.asset`, new `URP_Low_Renderer.asset`, `URP_Mac.asset`, new `URP_Ultra.asset`, and `QualitySettings.asset`. |
| Settings and scene generation | `GameSettingsManager.cs`, `SaveSystem.cs`, `SettingsMenuUI.cs`, `ApplyGraphics1.cs`, and `SettingsControlsVerificationTest.cs`. |
| Runtime | `DrownedManager.cs`, `DrownedFigure.cs`, `HudRoot.cs`, `ReferenceRain.cs`, `AtmosphereController.cs`, and `HarrowSea.shader`. |
| Evidence and handoff | `tools/performance/`, `docs/performance/`, `docs/reference-previews/phase8-performance/`, the master and desktop handoffs, the event contract, and the two QA documents. |

The project’s checked-in scenes retained their existing files. Reproduction uses an isolated project copy, production scenes and a gated timing component. The C# probe and launcher write raw intervals, render counters and stage diagnostics. [Reproduction and measurement definitions](docs/performance/PROFILING_RUNBOOK.md)

Medium frame-time tails, clean-cache Metal cost, first-use and transition stalls, and full native normal-input qualification remain release blockers. Windows DX11 performance requires a Windows host. Photograph likeness and glare, fine grip and deformation, Boatman contact, farewell contact, subjective audio and first-time pacing retain their human acceptance gates. [Desktop requirements](LIGHTHOUSE_CROSS_PLATFORM_60FPS_REQUIREMENTS.md) · [Human acceptance checklist](docs/qa/HUMAN_VISUAL_AUDIO_ACCEPTANCE.md)
