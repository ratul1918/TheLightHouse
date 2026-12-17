# Campaign storm performance

This pass starts from the completed shoreline and pier. The baseline already includes the fitted landing, shingle, wet ground, surf and new ocean grid.

## Changes

- The scene processor groups 364 fixed tower stair, railing and tread pieces into 62 nearby batches per act. The pieces share the same iron material and compatible renderer settings. The original transforms and colliders remain in place. The processor changes the copy Unity prepares for Play Mode and the player build. Authored scenes stay intact.
- The two color atlases for keeper goods and gameplay props import at 1024² with 11 mip levels and BC1 compression. The 2048² sources remain intact. Fine color detail on these props can look softer at very close range. Labels and instrument markings retain their separate 1024² map. No coastal, dock, character or water map was resized.
- The interior material bake restores CPU read access to its original setting after reading roughness and occlusion. The ten source maps have read access disabled. No separate savings for CPU copies are included below.

## Texture snapshots

Unity reported exactly 4,194,304 fewer bytes in each comparison. The highest sampled usage moved from 1.97 MB over budget to 2.22 MB under. These are snapshots of `Texture.currentTextureMemory`, with decimal MB. They do not establish peak process or total GPU memory. The fixture switches presets for accessibility checks after the Act 3 storm.

| Act and scene | Preset | Before MB | After MB | Remaining to 105 MB |
|---|---|---:|---:|---:|
| 1 · Dock | Mac | 95.78 | 91.59 | 13.41 |
| 2 · Drizzle | Mac | 103.48 | 99.28 | 5.72 |
| 3 · Peak storm | Mac | 104.35 | 100.16 | 4.84 |
| 4 · Investigation | Low | 103.48 | 99.28 | 5.72 |
| 5 · Predawn finale | Low | 106.97 | 102.78 | 2.22 |

[Texture bytes by act](textures.csv) · [Frame statistics](frames.csv) · [Unity checks](validation.txt)

## Frame results

Each link opens the corresponding raw samples. Durations are in milliseconds. Lower times and fewer draws are better.

| Run | Version | FPS | Median | P95 | P99 | Worst | 1% low FPS | Mean main thread | Draws |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|
| Dock · campaign | [Before](before/dock.csv) | 60.00 | 16.67 | 16.78 | 16.82 | 21.10 | 57.28 | 6.16 | 4,007 |
| Dock · campaign | [After](after/dock.csv) | 60.00 | 16.67 | 16.77 | 16.92 | 17.20 | 58.68 | 5.97 | 3,173 |
| Storm · campaign | [Before](before/storm.csv) | 60.00 | 16.66 | 16.84 | 17.07 | 18.13 | 57.63 | 6.67 | 3,967 |
| Storm · campaign | [After](after/storm.csv) | 60.00 | 16.68 | 16.76 | 16.94 | 21.56 | 56.75 | 6.41 | 3,267 |
| Storm · repeat | [Before](before/storm-repeat.csv) | 60.00 | 16.69 | 16.81 | 16.87 | 20.64 | 58.02 | 6.45 | 3,961 |
| Storm · repeat | [After](after/storm-repeat.csv) | 60.00 | 16.68 | 16.83 | 16.95 | 21.69 | 57.70 | 6.25 | 3,260 |
| Uncapped | [Before](before/storm-uncapped.csv) | 162.53 | 6.07 | 6.83 | 7.57 | 9.13 | 124.27 | 5.91 | 3,967 |
| Uncapped | [After](after/storm-uncapped.csv) | 176.57 | 5.59 | 6.30 | 6.92 | 8.81 | 132.42 | 5.42 | 3,267 |
| Matched strike · uncapped | [Before](before/storm-strike.csv) | 163.72 | 6.03 | 6.70 | 7.50 | 8.83 | 126.29 | 5.87 | 3,967 |
| Matched strike · uncapped | [After](after/storm-strike.csv) | 174.85 | 5.62 | 6.47 | 7.07 | 9.43 | 132.45 | 5.48 | 3,267 |

In the matched strike test, P99 fell by 5.7% and average draw calls by 17.6%. The before and after runs captured 26 and 27 flash frames respectively. The worst frame increased from 8.83 to 9.43 ms. During the capped campaign test storm P99 improved, but in the longer capped repeat it rose by 0.08 ms. Both repeats had two intervals over 18 ms and one over 20 ms. There is a repeatable reduction in rendering work, with no consistent reduction in capped wall-time spikes.

## How to read the results

Unity 6000.6.6f1 ran in batch Play Mode on an 8 GB M3 MacBook Air with Metal. The game camera rendered to a 1280 × 720 target with a 65° field of view. The Mac preset retained its normal render scale, weather, lighting and shadows. The storm camera looked from the pier toward the tower at midnight with 0.85 wetness. The live generator failure and peak rain checks passed before sampling.

- **Campaign** used the existing environment fixture with 90 warm-up frames and 720 measured frames at the dock and again during the storm. A temporary probe logged texture usage in the remaining acts after the screenshot readback had cleared. The fixture creates a save, so all tests ran in a copy with a separate product name ending in `Environment QA`.
- **Repeat** went directly from New Game to the Act 3 fixture. The test warmed up for 180 frames and recorded 2,400 frames at normal game speed. This and the uncapped tests buffered numeric samples and wrote CSV data after measurement. Compare each row only to its paired version.
- **Uncapped** used that same route, temporarily setting `vSyncCount` to 0 and `targetFrameRate` to −1 in the test process. Random timing produced 25 frames with lightning before and none after. The **matched strike** test set the storm's first lightning countdown to five seconds just before warm-up in both copies, retaining normal flash duration, intensity, rain and thunder. Production settings and storm logic are unchanged.
- Wall time is the elapsed real time between consecutive Unity updates. Statistics use nearest-rank P95/P99, 1% low FPS from the mean of the slowest 1% of intervals rounded up, and decimal milliseconds. Main-thread time comes from Unity frame timings and draws from UnityStats. Timing counters can lag a frame. GPU and total batch counters were incomplete, so they are excluded from conclusions. Unity logged the same Editor SearchDatabase startup exception in both versions.
- None of these short Editor samples establishes sustained 60 FPS, thermals or peak memory in the macOS and Windows players. The uncapped measurements show the amount of work in this test. The capped measurements show how unevenly it reached the 60 FPS target.

## Preservation checks

All 46 environment assertions passed before and after, including generator failure, thunder masking, reduced flashing, shelter, the fourteen-Drowned finale and the morning boat. The campaign check covered 34 beats. Surface and waterline checks passed in all five acts. No scene, gameplay, shader, lighting or quality asset was edited in this pass.

A separate Editor check processed the surface library in authoring mode and confirmed the stair pieces were still separate. It then applied the play/build batching path to the already-bound materials. Across all five acts, each set of 25,092 affected triangles retained its winding, vertex order and UVs. The largest measured world position difference was 0.00000216 m, and the maximum Euclidean difference between unit normals was 0.00001042. All three prop maps retained their full mip chains. The temporary CPU access test read the iron occlusion and roughness pixels and verified that both importers returned to non-readable mode.

### Visual comparisons

These 1280 × 720 frames use matched camera poses from the campaign runs. Water, clouds and rain continue to animate. The last column shows the mean absolute RGB channel difference between the JPEG frames on a 0–255 scale. It includes motion and compression differences.

| Camera | Before | After | Mean difference |
|---|---|---|---:|
| Pier | [Before](before/01-dock.jpg) | [After](after/01-dock.jpg) | 0.674 |
| Deck | [Before](before/02-planks.jpg) | [After](after/02-planks.jpg) | 0.853 |
| Shore | [Before](before/10-shore.jpg) | [After](after/10-shore.jpg) | 1.913 |
| Storm | [Before](before/14-storm.jpg) | [After](after/14-storm.jpg) | 0.558 |
