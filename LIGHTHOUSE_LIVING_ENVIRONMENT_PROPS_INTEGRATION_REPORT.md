# Harrow Rock living environment integration

The keeper’s table now holds vegetable stew, bread, an enamel mug, the original spoon and a kettle. The visible meal sits on the same table as its existing inspection target. A single chair marks the place setting. The other rooms share the same authored arrangement across all five production acts.

![The served meal in the authored Act 1 scene](docs/reference-previews/living-environment-props/after/01-meal.jpg)

## Source, processing and organization

Blender separated the combined Tripo FBX into 36 reusable models. Its 37 disconnected geometry islands included both pieces of one lantern. The models retain the source UVs. Thin implements and papers were leveled before scaling, normals were recalculated, and the decimated meshes were seated on bottom-center pivots. The source contained 618,232 triangles. The complete derivative library contains 36,078. The bed, chair, bread and stew use 2,600, 1,698, 1,450 and 1,480 triangles respectively. Full counts, dimensions, classifications, rejected substitutions and source hashes are recorded per asset. [Asset manifest](docs/art/LIVING_ENVIRONMENT_ASSET_MANIFEST.md) · [Blender triangle ledger](tools/living-environment/meshes.csv)

The original FBX, 4096² base color and catalog image are retained outside Unity. The editable blend contains the packed atlas, full-detail separated meshes and decimation modifiers. The runtime library uses individual FBXs and prefabs, one opaque URP/Lit material and a shared 2048² BC1 atlas with mipmaps. Single low-poly meshes and static batching suit these interior viewing distances. The 18 unique placed models produce 19 instances and 19,446 imported triangles in each act. [Editable source](tools/living-environment/) · [Unity assets](Assets/_Project/Art/Props/LivingEnvironment/)

## Placement, interaction and continuity

| Location | Implementation |
|---|---|
| Keeper’s dining table | The scene builder places the dishes relative to the repaired tabletop. It disables the breadboard, sphere loaf, plain cylinders and tea surface. It repositions the two pieces of the pewter spoon. Act 1 uses the existing steam emitter at the stew surface with shorter, smaller particles and the shared transparent smoke material. Subsequent acts show the cold setting. |
| Kitchen and pantry | A frying pan and lidded cooking pot occupy free burners on the existing range. A preserve jar sits between existing provisions. The existing stove and provision tins remain in use. |
| Crane’s quarters | The textured iron bed takes the footprint of the primitive mattress, pillow and end boards. Their original collision remains. The folded blanket, medicine bottle and bandage rest on the sea chest, away from the photograph and diary. |
| Cellar storage | The burlap sack rests on the coal bin lid. The first placement inside the volume of an existing hiding cabinet was corrected during the Unity inspection. |
| Maintenance | A toolbox, wrench and gear sit on a shallow ledge fixed to the existing utility tool board. The ledge uses the production timber material. |
| Boat shed and dock | An imported crate uses the original crate footprint and collision. One coil rests on the crate and another on an existing dock barrel. The boarding lane, boat, shoreline, hiding spot and Drowned routes retain their original owners. |

The A1-B04 target still uses a tap to inspect. The original story signal, dialogue and Marta follow-up own progression. The chair has one box collider. The other new decorations have no collider, Rigidbody, light or gameplay script. The chart, evidence readers, generator, panels, fuel can, room key, axe and lanterns retain their existing production presentations and mechanics. [Story contract](docs/story-beats.md)

## Rendered evidence

The paired 1280 × 720 images use the same camera positions, lens and production scenes. The room stills are Unity Editor renders. The native recordings use Daniel’s first-person camera. The meal clips begin outside the cottage, show Daniel walking to the table and tapping the existing inspection prompt, and include the objective changing to the radio.

| Room or detail | Original | Integrated |
|---|---|---|
| Meal | [Before](docs/reference-previews/living-environment-props/before/01-meal.jpg) | [After](docs/reference-previews/living-environment-props/after/01-meal.jpg) |
| Dining | [Before](docs/reference-previews/living-environment-props/before/02-dining.jpg) | [After](docs/reference-previews/living-environment-props/after/02-dining.jpg) |
| Kitchen | [Before](docs/reference-previews/living-environment-props/before/03-kitchen.jpg) | [After](docs/reference-previews/living-environment-props/after/03-kitchen.jpg) |
| Quarters | [Before](docs/reference-previews/living-environment-props/before/04-quarters.jpg) | [After](docs/reference-previews/living-environment-props/after/04-quarters.jpg) |
| Personal belongings | [Before](docs/reference-previews/living-environment-props/before/05-personal-belongings.jpg) | [After](docs/reference-previews/living-environment-props/after/05-personal-belongings.jpg) |
| Storage | [Before](docs/reference-previews/living-environment-props/before/06-storage.jpg) | [After](docs/reference-previews/living-environment-props/after/06-storage.jpg) |
| Maintenance | [Before](docs/reference-previews/living-environment-props/before/07-maintenance.jpg) | [After](docs/reference-previews/living-environment-props/after/07-maintenance.jpg) |
| Boat shed | [Before](docs/reference-previews/living-environment-props/before/08-boat-shed.jpg) | [After](docs/reference-previews/living-environment-props/after/08-boat-shed.jpg) |
| Dock | [Before](docs/reference-previews/living-environment-props/before/09-dock.jpg) | [After](docs/reference-previews/living-environment-props/after/09-dock.jpg) |
| Chair | [Before](docs/reference-previews/living-environment-props/before/10-chair.jpg) | [After](docs/reference-previews/living-environment-props/after/10-chair.jpg) |
| Storm interior | [Before](docs/reference-previews/living-environment-props/before/11-storm-interior.jpg) | [After](docs/reference-previews/living-environment-props/after/11-storm-interior.jpg) |
| Hot Meal in the player | [Before clip](docs/reference-previews/living-environment-props/before-meal.mp4) | [After clip](docs/reference-previews/living-environment-props/after-meal.mp4) |
| Investigation | [Before](docs/reference-previews/living-environment-props/before/12-investigation.jpg) | [After](docs/reference-previews/living-environment-props/after/12-investigation.jpg) |
| Photograph in the player | [Before](docs/reference-previews/living-environment-props/before/17-runtime-photo.jpg) | [After](docs/reference-previews/living-environment-props/after/17-runtime-photo.jpg) |
| Dynamo under storm pressure | [Before](docs/reference-previews/living-environment-props/before/13-runtime-storm.jpg) | [After](docs/reference-previews/living-environment-props/after/13-runtime-storm.jpg) |
| First light in Act 5 | [Before](docs/reference-previews/living-environment-props/before/14-runtime-dawn.jpg) | [After](docs/reference-previews/living-environment-props/after/14-runtime-dawn.jpg) |
| Shoreline farewell | [Before](docs/reference-previews/living-environment-props/before/15-runtime-farewell.jpg) | [After](docs/reference-previews/living-environment-props/after/15-runtime-farewell.jpg) |
| Ferry ledger | [Before](docs/reference-previews/living-environment-props/before/18-runtime-ledger.jpg) | [After](docs/reference-previews/living-environment-props/after/18-runtime-ledger.jpg) |

An early player capture exposed opaque white billboards from the steam emitter’s fallback material. The room builder now assigns the project’s existing textured transparent material and tunes the bowl emitter for a short plume. The corrected player frame shows the meal and the radio objective after inspection. [Corrected first-person frame](docs/reference-previews/living-environment-props/after/16-runtime-meal.jpg)

## Modified files and reproduction

- The production scene builder invokes the new living-space pass after final environment dressing. It also works independently on saved campaign scenes. The five saved act scenes include the resulting prefab references and presentation changes. [Full builder](Assets/_Project/Scripts/Editor/BuildFullGameScenes.cs) · [Room placement](Assets/_Project/Scripts/Editor/LivingEnvironmentPass.cs) · [Asset preparation](Assets/_Project/Scripts/Editor/LivingEnvironmentAssets.cs) · [Steam emitter](Assets/_Project/Scripts/Environment/SteamEmitter.cs)
- The original models, reference, atlas, editable blend, export/check scripts and QA utilities live under the authoring folder. The manifest, story contract, campaign matrix, bug tracker, master handoff and desktop performance requirements describe this change. [Authoring and QA](tools/living-environment/)
- Open the project in Unity 6000.6.6f1. The saved acts are ready to play. To rebuild the library, run Blender with `--background --factory-startup --python-exit-code 1 --python tools/living-environment/prepare.py`. The single runtime atlas is a Lanczos downsample of the supplied base color, saved as RGB JPEG at quality 93 with chroma subsampling disabled. Run **TheLightHouse → Art → Prepare Keeper Goods Prefabs**, followed by **TheLightHouse → Environment → Dress Keeper Living Spaces**. The full campaign rebuild includes the same dressing step.
- To reproduce the gameplay check, start a fresh QA profile at New Game, walk from the dock to the cottage and inspect the served bowl, then follow the radio, circuit repair and lamp objectives. The disposable native driver uses the regular menu, movement, look and interaction controls. The automated story simulation and staged physical scenarios are separate tests. The live campaign uses production survival timers.

### Reproducing the measured route

1. Use an isolated copy of the Unity project with the disposable product name `The LightHouse Living Native Campaign QA`. Run `python3 tools/living-environment/qa/stage.py "/absolute/path/to/qa-project"` and copy `LivingQaBuild.cs` into its Editor script folder. This installs the existing campaign input driver, enables Unity frame timing in the QA player and adds capture and measurement hooks.
2. For the control, copy the five original act files from revision `c9011c255` into an alternate scene folder inside the QA project. Keep their original filenames and let Unity generate independent meta files there. The main menu is shared. Set `LIGHTHOUSE_VIEW_SCENES` to this alternate asset folder for the original build, or use the standard production scene folder for the dressed build.
3. Set `LIGHTHOUSE_QA_PLAYER` to a different temporary absolute app path for each variant. Run Unity in batch mode with `-buildTarget StandaloneOSX -executeMethod TheLightHouse.Editor.LivingQaBuild.Build -quit`. The builds are test instruments outside the distribution folders.
4. With a fresh disposable save profile for each run, invoke `tools/living-environment/qa/campaign.sh "/absolute/path/to/TheLightHouse.app" "/absolute/path/to/trace"`. Retain the first QA profile before the second run. The production profile is separate. Pass the original and dressed trace directories, in that order, to `qa/summarize.py` followed by the destination CSV filename.
5. To compare managed allocations, place `LivingAllocationProbe.cs` in the disposable project’s Core script folder. Build with `LIGHTHOUSE_LIVING_DEVELOPMENT=1` and the control scenes under `Assets/LivingBefore`. Launch the development player with `LIGHTHOUSE_LIVING_ALLOCATIONS=/absolute/path/to/probe.csv` and the same 1280 × 720 arguments. Run `qa/summarize_probe.py` with the raw and output CSV paths. It compares two 180-frame samples per variant in each of the four regions. The probe verifies the loaded scene path and the presence or absence of the dressing root before each sample.
6. For the regeneration and scripted checks, use a disposable project with a product name ending in ` Release QA` and a copy of the project’s `docs` contracts. Place `LivingEnvironmentValidation.cs` in the Editor folder and run `TheLightHouse.Editor.LivingEnvironmentValidation.Regenerate`. Run `TheLightHouse.Editor.MiniGameValidation.Run` separately in Play Mode. The room-still utility accepts `LIGHTHOUSE_LIVING_VIEWS` for its output directory and `LIGHTHOUSE_VIEW_SCENES` for alternate scenes.

## Verified checks

| Check | Observed result |
|---|---|
| FBX round trips | Blender reimported all 36 FBXs. Each matched its recorded triangle count, retained one UV layer in atlas bounds, and passed the ground-contact, translation and metric-size checks. [Round-trip results](docs/reference-previews/living-environment-props/blender-roundtrip.txt) |
| Full scene regeneration | All five acts reproduced the original placement signature after rebuilding from scratch. All 19 imported instances per act had valid material and mesh references. The chair was the only added collider. The bowl rested on the tabletop within 3 mm and its center was inside the Act 1 inspection target. [Regeneration and release checks](docs/reference-previews/living-environment-props/regeneration-and-release.txt) |
| Story, routes, AI and saves | All nine release groups passed after regeneration. The story simulation covered 34/34 beats, 29 objectives, six transitions, Retry and the ending. All 25 navigation routes passed. The route report includes distances and head clearance per act. [Interior routes](docs/reference-previews/living-environment-props/interior-routes.md) |
| Physical scenarios | All 13 Play Mode scenarios passed on the authored layouts. These included the Act 1 fuse and fuel, axe pickup and use, live pursuit and catch, checkpoint Retry, fourteen Drowned advances, photograph framing and investigation through credits. On this staged route the distance rose from 0.23 to 2.95 m. A separate lantern-deck contact caught Daniel at 0.79 m. [Physical scenarios](docs/reference-previews/living-environment-props/physical-scenarios.txt) |
| Defensive input and evidence | Six focused grip scenarios passed. The fixture exercised the real block, light and heavy swing input, recorded the axe’s pickup and palm contact, and read the final diary after the photo checkpoint. [Focused results](docs/reference-previews/living-environment-props/axe-and-grip.txt) |

The first disposable release run omitted the story contract required by the spatial-audio check. Including the project contracts allowed all nine groups to finish. No production audio change was needed.

## Native Apple Silicon performance

The comparison used the MacBook Air M3 with 8 GiB of memory on macOS 27.0.1, Unity 6000.6.6f1, Metal, 1280 × 720 Low at 100% render scale, VSync off and a 60 FPS cap. The development-player camera probe used the same two views, quality settings and scene logic for each pair. For each region it measured 180 frames twice per layout, in original–dressed–dressed–original order. Only the additional QA camera was positioned. The full campaign exercise uses the regular player camera and records a separate set of frame times and resident-memory samples.

| Region | Mean FPS before → after | P95 / P99 ms before → after | 1% low FPS before → after | Main / GPU mean ms before → after |
|---|---:|---:|---:|---:|
| Act 1 dining | 59.33 → 59.52 | 17.52 / 18.85 → 17.50 / 18.28 | 41.89 → 50.32 | 2.65 / 8.73 → 2.73 / 8.86 |
| Act 2 cellar interior | 59.51 → 59.51 | 17.51 / 18.98 → 17.62 / 18.58 | 49.96 → 50.14 | 2.92 / 5.98 → 2.82 / 6.11 |
| Act 3 storm interior | 59.35 → 59.51 | 17.58 / 20.14 → 17.52 / 18.15 | 39.51 → 47.87 | 3.08 / 6.87 → 3.18 / 7.34 |
| Act 5 courtyard | 59.79 → 59.67 | 17.03 / 17.55 → 17.37 / 17.77 | 52.14 → 53.50 | 2.91 / 6.91 → 2.90 / 6.81 |

| Region | Mean draw calls before → after | Mean SetPass before → after | Rendered triangles before → after | Managed B/frame before → after | Peak Mono heap MiB before → after |
|---|---:|---:|---:|---:|---:|
| Act 1 dining | 2146.88 → 2133.08 | 105.53 → 105.41 | 536,147 → 548,886 | 2351 → 2365 | 6.42 → 6.42 |
| Act 2 cellar interior | 509.31 → 511.73 | 67.85 → 68.04 | 228,430 → 229,915 | 3533 → 3533 | 6.50 → 6.39 |
| Act 3 storm interior | 411.43 → 403.59 | 77.94 → 77.57 | 211,769 → 215,758 | 5441 → 4799 | 7.01 → 7.06 |
| Act 5 courtyard | 1015.17 → 1016.17 | 87.51 → 87.51 | 307,498 → 310,756 | 4997 → 4997 | 7.47 → 7.48 |

Dining rendered about 12,739 extra triangles across both views and added 0.13 ms of mean GPU time. The largest measured GPU increase was 0.47 ms in the storm probe. Mean FPS remained within 0.19 FPS of the control across all four samples. The maximum measured P99 was 18.58 ms after integration. These short, fixed views leave sustained 60 FPS acceptance open. [Native camera summary](docs/reference-previews/living-environment-props/native-camera-summary.csv) · [Raw probe samples](docs/reference-previews/living-environment-props/native-camera-probe.csv.gz)

The alternating camera probe was repeated to sample the player’s process resident memory with macOS `ps`. Each reported cell covers eight readings in the last 2.6 seconds of the two scored windows. Scene loads and warm-up are excluded. The largest peak increase in the matched scenes was 31.47 MiB in the storm view. The dining and cellar peaks fell, while the courtyard peak rose by 13.25 MiB. [Matched process memory readings](docs/reference-previews/living-environment-props/native-camera-rss.csv)

| Region | Median resident MiB before → after | Peak resident MiB before → after |
|---|---:|---:|
| Act 1 dining | 349.65 → 364.56 | 445.72 → 396.83 |
| Act 2 cellar interior | 225.38 → 220.81 | 261.14 → 235.47 |
| Act 3 storm interior | 215.59 → 244.92 | 246.81 → 278.28 |
| Act 5 courtyard | 202.12 → 210.23 | 211.56 → 224.81 |

### Gameplay traces and memory

The instrumented control replay stopped at the Act 2 locker after a real catch. The first integrated run reached A5-B03, including the Act 3 crank and lantern-cabinet escape. Its raw capture averaged 59.33 FPS with P95 17.54 ms and P99 18.39 ms. Process resident peaks were 362.12 MiB in the shorter control replay and 545.95 MiB in the integrated run. The respective Unity allocated peaks were 367.54 and 386.10 MiB. The runs cover different scenes and the integrated trace includes the Act 5 pause. Use the fixed views for a like-for-like cost comparison. Release-player managed allocation data was unavailable. The matched development probe reports the observed managed bytes. [Campaign timing summary](docs/reference-previews/living-environment-props/native-summary.csv) · [Control frame data](docs/reference-previews/living-environment-props/before-frames.csv.gz) · [Integrated frame data](docs/reference-previews/living-environment-props/after-frames.csv.gz) · [Finale Continue frame data](docs/reference-previews/living-environment-props/finale-continue-frames.csv.gz)

## Fresh normal-input campaign and remaining checks

The integrated run started at New Game with a fresh disposable profile. Daniel completed the Hot Meal and first beacon with the standard controls, hid from Crane in Act 2, restored the lamp in the storm, found the evidence in Act 4 and reached A5-B03 with all fourteen Drowned. The finale was paused and resumed using the actual Resume button. The test driver’s real-time deadline expired before A5-B04. A relaunch used the normal Continue button on the same profile’s A5-B03 checkpoint and completed dawn, the dock farewell, ferry boarding, the final ledger and the credits return to Main Menu. The two sessions took 765.5 and 104.0 seconds. They recorded **zero deaths and zero gameplay retries**. The route committed 32 distinct beats. The 34-beat scripted regression separately exercised A3-B05 and A3-B08. A separate original-scene playthrough reached the credits in 812.0 seconds. [New Game trace](docs/reference-previews/living-environment-props/after-campaign.txt) · [Finale Continue trace](docs/reference-previews/living-environment-props/finale-continue.txt) · [Original full campaign trace](docs/reference-previews/living-environment-props/before-full-campaign.txt)

| Acceptance check | Status |
|---|---|
| Blender source, optimized FBXs and reusable prefabs | 36 of 36 round trips passed. The asset manifest records installed and library-only props. |
| Meal, continuity and collision | Verified in the saved acts, the full rebuild and Daniel’s first-person Act 1 run. |
| Scripted story, objectives, transitions and route safety | 34/34 beats, 29 objectives, six transitions and 25/25 interior routes passed. |
| Physical interactions, Retry and evidence | 13/13 scenarios and six focused input and grip checks passed. |
| New Game to credits with the earned save | Completed through the real A5-B03 Continue after the paused runner timed out. The run used two player sessions. |
| Crane pursuit | The campaign hide and staged pursuit, catch and Retry passed. The extra connected route on the earned Act 3 save caught Daniel on the initial descent before reaching the cellar. [Connected pursuit attempt](docs/reference-previews/living-environment-props/continue-pursuit.txt) |
| Performance and release hardware | The four short native Metal views complete the before-and-after sample. Sustained 60 FPS and native Windows DX11 acceptance remain open. |
