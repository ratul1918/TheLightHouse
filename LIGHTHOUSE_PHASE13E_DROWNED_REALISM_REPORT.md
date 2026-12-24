# Phase 13E · The last tide

**Status — motion and retirement tested in the Editor. Visual approval remains open.** [Gallery](LIGHTHOUSE_PHASE13EF_GALLERY/index.html) · [Campaign finale](LIGHTHOUSE_PHASE13EF_GALLERY/Act5-LastLight.mp4) · [West coast](LIGHTHOUSE_PHASE13EF_GALLERY/ebb.mp4) · [All lanes](LIGHTHOUSE_PHASE13EF_GALLERY/wide.mp4) · [East coast after arm revision](LIGHTHOUSE_PHASE13EF_GALLERY/east.mp4)

## Movement audit and changes

The scene renderer audit counted 4, 8, 8 and 14 Shallows humanoids across Acts II–V. The [Shallows builder](Assets/_Project/Scripts/Editor/ShallowsAssets.cs) uses the existing skinned character with root motion disabled. The controller supplies idle, horror walk, retreat walk, reach and submerge. The direct Act V test found no competing NavMeshAgent on the 14 bodies. The original [lane atlas](Assets/_Project/Resources/HarrowTides.json) already supplies 14 different surveyed routes. No additional enemies or altered campaign prerequisites.

| Finding | Change |
|---|---|
| Every start used a fixed distance regardless of beach slope | [TidalPassage](Assets/_Project/Scripts/Drowned/TidalPassage.cs) finds an individual submerged shelf on the surveyed lane. Each approach begins underwater. The shelf grants no door step. |
| Retreat could travel before facing the sea | A staggered response and heading alignment govern speed in both directions. Travel slows on slopes and under water load. The submerge clip waits until the final deep section. |
| A scheduled final step could trigger before physical arrival | [DrownedFigure](Assets/_Project/Scripts/Drowned/DrownedFigure.cs) separates the logical target from physical door pressure. A diversion cancels pressure. Rejoining cannot repeat the first arrival signal. |
| Reach could exit using the preceding walk cycle’s elapsed time | [ShallowsPresentation](Assets/_Project/Scripts/Drowned/ShallowsPresentation.cs) now verifies the current animation hash before ending reach. |
| A frozen lamp pulse could snap a visible model | Earlier acts retain their logical steps. The visible stride keeps its previous footprint, accounts for remaining displacement, waits for heading and bounds catch-up speed. |
| Close and distant silhouettes were inconsistent | Existing wet material, four full-detail slots and near-foot IK remain. Slope lean, alternating knee clearance, asymmetric arm weight, variable yaw rate and dawn recoil overlay the clips. The final east view also relaxes the low-detail arms. |
| Surface contact used fixed spacing and still water | [ShoreWake](Assets/_Project/Scripts/Drowned/ShoreWake.cs) samples the ferry’s wave field. Boot height changes select a planted foot, with a travel fallback for culled animation. Depth and velocity drive bounded spray, trailing rings and drips. Existing audio routes and cooldowns remain. |

## Evidence boundaries

The silent 1920 × 1080 12 fps observer films use separate Play Mode runs of the tide fixture. It stages an unobserved approach, depleted charge, maintenance and a dawn threshold. These are controlled motion studies. The [continuous six fps player recording](LIGHTHOUSE_PHASE13EF_GALLERY/Journey.mp4) instead uses normal controls. Its gameplay camera includes the HUD, the physical flood, protective intervention, descent, farewell, boat, ledger and credits. The player works the dynamo through much of the approach. The camera does not simultaneously see every shore.

- [West trace](LIGHTHOUSE_PHASE13EF_GALLERY/ebb-tracks.csv) and [lane summary](LIGHTHOUSE_PHASE13EF_GALLERY/ebb-lanes.csv). Peak horizontal displacement ranged from 20.32 to 28.89 m. The nearest sampled pair above the deep threshold had about 1.04 m between model origins.
- [Overhead trace](LIGHTHOUSE_PHASE13EF_GALLERY/wide-tracks.csv) and [summary](LIGHTHOUSE_PHASE13EF_GALLERY/wide-lanes.csv). Dawn was requested around 33.67 seconds. The first retirement was at 51.75 seconds and the last at 60.25 seconds. All 14 ended at Y = −2.96 m. No actor remained on the beach.
- [East trace](LIGHTHOUSE_PHASE13EF_GALLERY/east-tracks.csv) and [summary](LIGHTHOUSE_PHASE13EF_GALLERY/east-lanes.csv). This pass includes the final arm and reach changes. Each observer file decoded to 738 frames.
- [Direct test](LIGHTHOUSE_PHASE13EF_GALLERY/door.txt) passed 23 assertions. The first attempt exposed an early reach exit. After the state guard, the rerun covered gaze, shelf, side lanes, arrival, reach, diversion, rejoining, repulsion and all fourteen retiring without a step discontinuity.
- [Checkpoint comparisons](LIGHTHOUSE_PHASE13EF_GALLERY/reload.txt) and [Crane fixture](LIGHTHOUSE_PHASE13EF_GALLERY/CraneEncounterValidation.txt) cover the flood, lure, dawn, skip, boarding and finished Continue. A committed dawn restores an empty shore. Reloading every frame of the retreat or interrupting every cinematic was not tested.

## Preliminary profile

A separate capture-free 1920 × 1080 Metal run used the Mac preset. Unity reported 3,683 renders and one generation-zero collection. [Frame samples](LIGHTHOUSE_PHASE13EF_GALLERY/tide-frames.csv) · [Editor summary](LIGHTHOUSE_PHASE13EF_GALLERY/tideTrace1080.txt)

| Window | Frames | Mean FPS | Median ms | P95 ms | P99 ms | 1% low FPS | Worst ms |
|---|---:|---:|---:|---:|---:|---:|---:|
| Advance | 2,012 | 59.93 | 16.68 | 16.80 | 17.31 | 47.17 | 59.29 |
| All 14 active | 3,097 | 59.95 | 16.68 | 16.82 | 17.08 | 50.16 | 59.29 |
| Retreat | 1,671 | 60.00 | 16.68 | 16.87 | 17.03 | 56.66 | 21.47 |
| Entire run | 3,683 | 59.96 | 16.68 | 16.83 | 17.10 | 50.77 | 59.29 |

Wall intervals include the Editor. The slowest one percent of intervals were averaged before inversion. This profile precedes the last reach-state guard. Sustained 16.67 ms is unproven. GPU attribution, peak memory, thermals and standalone targets remain open.

## Human review and rights

Inspect rock transitions, the dark overhead silhouettes, finger and coat intersections, dampness and the pivot at half speed. Existing walk animation still reaches forward in some views. Root separation cannot prove clearance of every limb. The turn uses rotation blending, without a dedicated mocap pivot. The seabed uses surveyed samples, without per-vertex collision. Water disturbance is a surface effect. The restricted IK budget means distant feet use animation. Reduced motion can suppress secondary overlays. Earlier chapters retain their logical step system. The fallback for unbound routes is outside the tested 14-lane finale.

No new external assets, paid content or animation downloads. The existing [character files](Assets/_Project/Art/Characters/Drowned_Shallows) and [prior provenance record](LIGHTHOUSE_PHASE13C_FREE_ASSET_MANIFEST.md) remain authoritative. Redistribution rights were not independently re-cleared. No audible playback, build, commit, push or merge.
