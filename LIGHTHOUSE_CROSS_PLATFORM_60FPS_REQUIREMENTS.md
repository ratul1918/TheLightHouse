# The LightHouse desktop release and 60 FPS requirements

The release target is **sustained 60 FPS at 16.67 ms per frame**. The reference Mac is an 8 GB MacBook Air M3, running a native Apple Silicon player at 1280 × 720 on optimized Low and Medium. Qualify Windows independently on a real Windows system with its CPU, GPU, RAM, driver and OS recorded.

## Build configurations

| Build | Architecture and graphics | Output | Installed Unity 6000.6.6f1 support |
| --- | --- | --- | --- |
| Windows | x86-64, DirectX 11, Mono player | Builds/windows/TheLightHouse.exe | Windows Build Support (Mono) installed during this pass |
| macOS native | Apple Silicon arm64, Metal, Mono player | Builds/macOS/TheLightHouse.app | Native nondevelopment Mono player support present |
| macOS Universal | Apple Silicon and Intel, Metal, Mono player | Builds/macOS-universal/TheLightHouse.app | Universal Mono player support present. Confirm the executable and all native dependencies carry compatible slices. |

Run the matching build entry point with Unity 6000.6.6f1 from a clean or isolated project. In batch mode pass the matching initial build target because Unity cannot asynchronously switch the active import target within the build method. Each entry uses Main Menu plus all five Acts. Unity’s platform architecture API defines the underlying x64 and arm64 settings. [Unity macOS architecture](https://docs.unity.com/en-us/engine/6000.3/script-reference/unityeditor/osxstandalone/userbuildsettings/architecture) · [Unity Windows architecture](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityeditor/windowsstandalone/userbuildsettings/architecture)

| Initial target argument | Execute method |
| --- | --- |
| `-buildTarget Win64` | `TheLightHouse.Editor.BuildFullGameScenes.BuildWindowsPlayer` |
| `-buildTarget OSXUniversal` | `TheLightHouse.Editor.BuildFullGameScenes.BuildStandalonePlayer` |
| `-buildTarget OSXUniversal` | `TheLightHouse.Editor.BuildFullGameScenes.BuildMacUniversalPlayer` |

Use `-batchmode -nographics -quit -projectPath <project> -buildTarget <target> -executeMethod <method> -logFile <log>`. Use one invocation per platform. Preserve the full Windows output directory, including TheLightHouse_Data, UnityPlayer.dll and the generated Mono runtime and dependencies. On macOS preserve the application bundle and executable permissions. Check the declared bundle executable and use `file` or `lipo -archs` on the executable and native libraries. Validate release signing and distribution on the intended channel. Keep artist tools and developer credentials out of the player. Configure LIGHTHOUSE_API_URL and LIGHTHOUSE_WS_URL for the deployment or configure the shipped environment asset at build time. Authenticate through the menu and test offline fallback separately. Automated demos can provide account credentials through process environment variables.

## Graphics and controls

The menu offers Auto, Low, Medium, High and Ultra. Low caps internal render scale at 0.75. Resolution, display mode, VSync, render scale and 30, 60, 120 and uncapped modes are selectable. Test keyboard and mouse on both platforms and trackpad look and interaction on macOS. DirectX 12 requires a separate Windows compatibility run before it becomes a production option. [Graphics presets](docs/performance/QUALITY_PRESETS.md)

## Standalone acceptance and profiling

Phase 8B passed a full native arm64 Metal campaign and connected pursuit on the reference M3. The 782.6-second campaign was foreground, awake and unlocked in all 250 macOS samples. At 720p Low, per-act P95 stayed at 17.49–17.82 ms and 1% lows stayed below 50 FPS. The developer kept the 20-minute foreground gate open. Windows runtime and human review retain separate acceptance gates. [Phase 8B report](LIGHTHOUSE_PHASE8B_FINAL_PERFORMANCE_ACCEPTANCE_REPORT.md)

Phase 8 supplies the current reference-device traces. At 720p on the M3 Metal player, optimized Low logged uncapped P95 of 6.34 ms in the storm and 6.95 ms in the finale. Medium logged 20.68 and 20.98 ms. Eight short capped windows across both tiers averaged 59.52–59.80 FPS with VSync off. The 20-minute staged trace was affected by a locked macOS console. Release acceptance still requires a foreground endurance run, sustained normal gameplay on the native player, platform-specific evidence and human review. [Phase 8 report](LIGHTHOUSE_PHASE8_PERFORMANCE_OPTIMIZATION_REPORT.md) · [Profiling runbook](docs/performance/PROFILING_RUNBOOK.md)

1. Launch the packaged player outside Unity. Check rendering and spatial audio, New Game, Continue, local and connected saves, then complete all five acts on each platform. Test the Windows release with DX11. Verify Metal and arm64 for the primary Mac run.
2. Measure at 1280 × 720 on Low and Medium. Use a synchronized 60 FPS run for visible pacing and a repeat with VSync disabled and the cap lifted to identify headroom. Include real Act 3 storm, live pursuit, beacon maintenance, the development reveal on an isolated opt-in build, Act 5 with all fourteen Drowned, and scene loads. Run for at least twenty minutes after warm-up to expose thermal changes.
3. Log build revision, configuration, quality, actual resolution, API, hardware, driver, OS, test segment and duration. Capture mean FPS, median/P95/P99 frame time and 1% low FPS, CPU and GPU timings where supported, peak process memory and Unity allocations, GC stalls and sustained thermal behavior. Capture separate steady-gameplay and load-transition samples.
4. Treat 16.67 ms as the gameplay frame-time budget. Inspect P95, P99 and the raw trace for hitches. A 60 FPS cap alone is a configuration choice. The normal campaign remains the release configuration until the reveal gets separate approval.

Measure frame pacing on the nondevelopment player first. Use a matching Development Build only to attribute spikes with the Unity CPU, GPU, Rendering and Memory profiler modules. Record profiling overhead separately. Export frame samples and calculate percentiles from frame intervals. Define 1% low as 1000 divided by the mean interval of the slowest 1% of frames. Use OS process memory and thermal readings alongside Unity memory counters. Keep the optional F4 debug overlay closed during formal samples.

## Build bottleneck and Act 5 investigation

The previous Metal builds were stopped during the URP Lit ForwardLit fragment pass, with 640 variants surviving stripping. This pass removed Unity Inference from the manifest and lockfile after checking 1,358 package asset GUIDs and finding no project references, models or code imports. The separate URP Lit compile remains on the follow-up list. The 1280 × 720 Editor baseline showed 44.74 ms P95 in Act 3 and 38.13 ms in Act 5, with long Act 5 stalls influencing the mean. These are Editor measurements. Neither platform has a demonstrated sustained 60 FPS release result.

Follow-up profiling should inventory real material keywords and URP renderer features across every quality level and audit fog, light maps, lighting, decals and instancing against actual scene usage. Compare cold and warm shader-cache builds on Metal and DX11, then run first-launch traces against the full campaign. Strip variants only after representative material, skin, weather and effect coverage validates the removal. Separate Act 5 CPU, renderer submissions, character animation, GPU, shader compilation and GC measurements on the identical fourteen-Drowned route. Compare post-processing, shadows, LOD cutoffs and render scale at fixed resolutions before selecting further changes. [Prior environment measurements](LIGHTHOUSE_FINAL_ENVIRONMENT_GEOMETRY_POLISH_REPORT.md)

## Current M3 Editor sample

The regenerated project was tested on an Apple M3 MacBook Air with 8 GB using Metal and a 1280 × 720 render target. The probe selected the Mac/Medium pipeline at full render scale, disabled VSync and removed the cap. It staged a dock view in each act, warmed for 60 frames and measured 240 frames per scene. This sample measures the Editor with a fixed camera.

| Workload | Mean frame | P95 frame | Effective FPS | Unity allocated at sample |
| --- | ---: | ---: | ---: | ---: |
| Act 3, peak storm | 18.80 ms | 37.20 ms | 53.2 | 419.4 MiB |
| Act 5, predawn | 16.75 ms | 20.97 ms | 59.7 | 416.6 MiB |

Both P95 values exceed 16.67 ms. Compare against a matching standalone route before attributing the difference from the earlier samples to any individual change. Local timing output is /tmp/lh-crane-editor-timing.log.

## Verification status for this pass

- The Apple Silicon player built successfully and launched outside the Editor on an Apple M3 using Metal at 1280 × 720. The Universal build completed and contains arm64 and x86_64 slices in both the player executable and Burst plugin. The installed Unity 6000.6.6f1 copy had a non-executable Burst `llvm-lipo`. The successful rebuild used an isolated Editor copy with the executable bit restored on that signed tool.
- The nine desktop batch checks passed. They include the 34-beat campaign, audio and voice catalogs, saves, controls, movement and AI. The backend passed all six tests.
- The Windows x86-64 DirectX 11 player built successfully. The cold URP Lit ForwardLit fragment pass compiled all 640 variants, and a second build completed from the warm cache. The packaged executable, Unity runtime DLL, managed game assembly and Mono runtime were verified on disk. Windows launch and rendering acceptance still require a real Windows host. DX12, native full-campaign acceptance, distribution signing and sustained 60 FPS acceptance remain open.

## Navigation chart verification

The eight-sheet chart is integrated into the campaign HUD. The integration report records the isolated Mac QA configuration, rendered evidence, tested routes and outstanding acceptance. The existing desktop release gates still apply. [Mini-map integration](LIGHTHOUSE_MINIMAP_INTEGRATION_REPORT.md)

The M3 comparison at 1280×720 Low includes four pre-feature windows and two visible-chart windows. The dock benchmark, total memory measurements and timing conditions are recorded alongside the per-window results. [Measurements](docs/reference-previews/minimap-production/native-before-after.csv)

## Keeper goods benchmark

The living-space pass adds 19 imported renderers per act with 19,446 mesh triangles before culling, one shared opaque 2048² BC1 atlas, one chair box collider and no new lights or update loops. The native comparison uses the same Apple Silicon Metal input driver, fresh QA profiles, 1280 × 720 Low and the 60 FPS cap. The matched native camera probe averaged 59.51–59.67 FPS after dressing at the dining, cellar, storm and courtyard views. Its maximum measured P99 was 18.58 ms. Sustained 60 FPS and Windows DX11 acceptance remain open. [Integration and measurements](LIGHTHOUSE_LIVING_ENVIRONMENT_PROPS_INTEGRATION_REPORT.md) · [Native camera summary](docs/reference-previews/living-environment-props/native-camera-summary.csv)

## Interactive device panels

Device artwork is baked. Campaign panels use a single lightweight screen-space canvas and leave the existing storm, stamina and AI time rules active. The isolated demonstration reuses the menu camera. The focused native Act 3 replay averaged 30.44 FPS with the panel open and 33.12 FPS closed on the reference Mac. Sustained 60 FPS acceptance remains open. [Interactive device report](LIGHTHOUSE_INTERACTIVE_MINIGAMES_SHOWCASE_REPORT.md)

## Standalone mini-game measurement

Use the native QA player and the [input fixture](tools/minigame-showcase/qa/standalone/StandaloneMiniGameInputQa.cs) to sample all seven boards. The [campaign adapter](tools/minigame-showcase/qa/standalone/stage_campaign.py) tags board-open samples during the normal five-act route. Treat scripted or background samples as diagnostic. Reference-Mac endurance, native Windows DX11 and human pacing acceptance remain separate requirements.
