# Phase 8 profiling runbook

Use an isolated project copy and Unity 6000.6.6f1. Rename the copy’s Product Name to a unique value ending in ` Performance QA` before using the probe. Enable Frame Timing Stats on that copy. Preserve the tracked scenes for an exact before/after comparison. Confirm sufficient disk headroom and AC or battery state. Run one Unity workload at a time.

Copy [PhaseEightProbe.cs](../../tools/performance/PhaseEightProbe.cs) to the disposable project’s `Assets/_Project/Scripts/Core/`. To sample the Editor, launch Unity from a shell with `LIGHTHOUSE_PHASE8_PROBE` set to an absolute capture directory. Enter Play Mode from Main Menu. For batch playback, copy [PhaseEightEditorEntry.cs](../../tools/performance/PhaseEightEditorEntry.cs) into the disposable project’s Editor scripts, then pass `-batchmode -executeMethod TheLightHouse.Editor.PhaseEightEntry.Run`. The effective Game view size depends on the editor layout. Use the captured dimensions when reporting Editor results. The probe writes counters and exits the Editor when complete. For a native comparison, build a temporary arm64 Metal player using the existing macOS build method. Run its executable directly.

```sh
LIGHTHOUSE_PHASE8_PRESETS=Low,Mac LIGHTHOUSE_PHASE8_CAP=60 \
  sh tools/performance/run-player.sh /absolute/path/to/TheLightHouse /absolute/capture/directory \
  -screen-width 1280 -screen-height 720
python3 tools/performance/summarize.py /absolute/capture/directory /absolute/summary.csv
```

Optional probe values include `LIGHTHOUSE_PHASE8_PRESETS=Low,Mac,PC,Ultra`, comma-separated `LIGHTHOUSE_PHASE8_SCENES`, `LIGHTHOUSE_PHASE8_SECONDS`, `LIGHTHOUSE_PHASE8_REPEATS`, `LIGHTHOUSE_PHASE8_WIDTH`, `LIGHTHOUSE_PHASE8_HEIGHT` and `LIGHTHOUSE_PHASE8_SCREENSHOTS=1`. Leave the cap unset for a headroom run. Inspect the actual recorded dimensions in `stages.csv`.

## Method

Sample consecutive rendered-loop intervals after a two-second settle period, plus the Act 3 startup allowance. The stage log records separate asynchronous scene-load latency. The probe stages selected scene state and camera motion. Use a separate normal-input campaign to measure real play and preserve story progression. The optional stage screenshot is written after the timed window. Long frames remain in the data.

Average FPS is 1000 divided by the mean elapsed frame interval in milliseconds. Percentiles use nearest rank. The 1% low takes the inverse mean of the slowest ceiling-one-percent of observed intervals. FrameTimingManager reports CPU and GPU times when available. Zero or inactive instrument counters that cannot identify a valid sample are blank in the summary. Unity memory is recorded after each scene settles. The macOS launcher records process RSS and host swap and thermal signals. It polls for the first stage at two-second intervals, which includes the initial scene load and settle. RSS excludes some shared or compressed allocations.

The punctual-shadow column counts enabled authored light components with shadows selected. Whether a preset actually submits those maps depends on its pipeline. The actor column counts active Drowned GameObjects. It can include off-screen actors. Use submitted draw and SetPass counters to interpret GPU work, and use the authority regression for observation and movement.

Enable `LIGHTHOUSE_VERIFY_FOREGROUND=1` for foreground measurements. The launcher holds a temporary macOS sleep assertion, requests activation of the supplied app bundle and samples the frontmost PID, console lock and display sleep into `desktop.csv`. A Unity `Application.isFocused` value alone is insufficient. Archive focus losses with the original timing data and repeat any compromised qualification session.

The Phase 8B disposable native input fixture records foreground campaign and checkpoint paths separately from staged camera profiling. Keep timing-only passes free of screenshot capture. Summarize the archived frame CSV with `python3 tools/performance/summarize-campaign.py frames.csv summary.csv`. Its all-frame groups include transitions. The loading-overlay groups are labeled from one-second samples and can include adjacent frames. [Phase 8B harness and launch flags](../reference-previews/phase8b-final-performance/harness/README.md)

For shader work, capture a cold attempt and a repeat with Unity’s project shader cache. Record the compiler count, cache hits, Metal pass, variant counts, elapsed build time and whether the built player launched. Compare cold only with cold, and warm only with equivalent warmed caches. A long-running compile with advancing variant progress is different from a fixed or failed compiler.

For sustained validation, use six 50-second rounds per tier across Act 3 and Act 5 with the desktop unlocked and the game visible. This collects 20 minutes of timed native frames plus scene loading and settling. Check the console lock status in the host logs when reviewing frame-time changes. Compare early, middle and late stages within each tier. Run the normal-input campaign separately through the healthy-light objectives and ending. Windows timing and diagnostics require an actual Windows DX11 run.

```sh
LIGHTHOUSE_VERIFY_FOREGROUND=1 LIGHTHOUSE_PHASE8_PRESETS=Low,Mac LIGHTHOUSE_PHASE8_CAP=60 \
LIGHTHOUSE_PHASE8_SECONDS=50 LIGHTHOUSE_PHASE8_REPEATS=6 \
LIGHTHOUSE_PHASE8_SCENES=Act3,Act5 \
  sh tools/performance/run-player.sh "/absolute/path/to/TheLightHouse.app/Contents/MacOS/The LightHouse" /absolute/sustained/capture \
  -screen-width 1280 -screen-height 720
```

## Phase 8C native capture

Use the [8B driver and display monitor](../reference-previews/phase8b-final-performance/harness/) in a disposable project with a unique product name ending in ` Native Campaign QA`. Apply the [8C driver patch](../reference-previews/phase8c-frame-stability/harness/native-driver.patch). Preserve an empty isolated save slot for the New Game run. For endurance, point `LIGHTHOUSE_PHASE8B_REPLAY` at the individually earned, byte-preserved `A3-B02.json` (carried axe) and `A5-B01.json`. Keep the local save directory in place when rotating QA saves. Archive primary, backup and fallback files together. Inspect the continue checkpoint, active actor state and run summary.

For development profiling, build the same scenes with `BuildOptions.Development` and copy the [runtime capture](../reference-previews/phase8c-frame-stability/harness/PhaseEightCTrace.cs) into the disposable project. Set `LIGHTHOUSE_8C_PROFILE` to an existing empty directory. CPU recording spans the initial menu and Act 1 draw, then restarts at A2-B02 through the encounter. Import each raw capture with [the Editor reader](../reference-previews/phase8c-frame-stability/harness/ReadPhaseEightProfile.cs) and `LIGHTHOUSE_8C_CAPTURE=startup` or `act2`. Account for profiler screenshots, external sampling and development shader creation when comparing with release wall times.

Use a nondevelopment player with profiling disabled for acceptance. Run the [macOS launcher](../reference-previews/phase8c-frame-stability/harness/run-native.sh) with the directory containing `display-state.py`, a fresh output directory and the app bundle. It samples the macOS frontmost PID, display and console while the player's sleep assertion is in force. Keep the player frontmost throughout. Review pauses, deaths and all checkpoint boundaries before accepting endurance. To reproduce the tables, run `python3 docs/reference-previews/phase8c-frame-stability/harness/frame-summary.py frames.csv.gz output-directory`. Retain all intervals. Log camera, scale, warm-up, order and frontmost state for both orders of the separate Medium comparison.

For native development measurements of offline serialization and network callbacks, apply [the diagnostic markers](../reference-previews/phase8c-frame-stability/harness/development-markers.patch) under the disposable project's runtime scripts and include [their collector](../reference-previews/phase8c-frame-stability/harness/PhaseEightCOperation.cs). Inspect invocation counts alongside durations. A zero-count path has no timing measurement. The [earned checkpoint fixtures and SHA-256 manifest](../reference-previews/phase8c-frame-stability/checkpoints/) are available for this isolated QA profile.
