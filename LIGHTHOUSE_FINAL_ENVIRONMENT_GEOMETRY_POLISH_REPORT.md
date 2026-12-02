# The LightHouse final environment geometry and level art

## Environment audit

The December 2, 2026 baseline was the existing Unity 6000.6.6f1 working tree. An isolated project and save profile kept production saves out of the verification runs. The baseline passed the weather fixture and all 25 interior route checks.

| Classification | What the project already had | Production decision |
| --- | --- | --- |
| Production-ready | Ferry and rope dressing, repaired tower and cellar, lantern controls, Fresnel, emergency dynamo, fuses, radio, reel recorder, fuel cans, evidence and story furnishings | Reuse production meshes and authored room layouts. |
| Geometry improvement | Simplified tidal silhouette, exposed cove, rectangular courtyard masonry, squared dock edges and handrails | Add geological layers with distant LODs, beveled timber, and jointed masonry fitted to existing collision. |
| Material improvement | Dark approach path, uniform wave basin with rectangular sides, limited exterior wetness, plain glass | Refine the terrain shader, water, glazing, and wetness coverage. |
| Placeholder | Rectangular Act 3 diesel housing | Fit a locally modeled engine to the existing Flooded Generator interaction root. |
| Missing | Supplied diesel mesh and rain trails on lantern glazing | The gameplay prop source collection has the Fresnel and the emergency dynamo. The diesel and glazing were authored locally. |
| Collision or navigation correction | Previously reported upper-landing gap | The baseline has a complete baked route and standing-capsule clearance. Existing stair collision and navigation remain authoritative. |
| Deliberately dormant | Crane's alternate production form | Activation remains tied to the prior approval requirement. |

## Exterior geometry and surfaces

- Eight coastline sectors use three Blender-authored stratified profiles, seeded placement and shared coastal PBR. Terrain contacts locate the strata at the tidal edge. The dock berth and walkable approach retain their coordinates. Recessed scree adds smaller fractured shapes to the cove.
- The trail, driftwood, photogrammetry, grasses and ferry remain in place. Beveled planks, piles and bearers reuse the dock's material and footprints. One combined iron mesh supplies recessed fasteners.
- Jointed masonry replaces rendered courtyard boxes against the original wall bounds. The stone reuses the project's masonry maps. Existing tower stonework, entrance geometry and architectural trims remain visible.
- The terrain shader uses the existing soil, rock, mask and normal textures. Patchy scree and gravel break up the slope and cart path. The tidal threshold varies across the flat shoreline. The path remains rougher when dry. The pass uses existing runtime texture imports.

## Interiors and machinery

The repaired ceilings, stair ramps, landings and safety rails keep their collision. Iron risers and beveled handrails add finish to the stairs. Decorative stair sconces use short-range shadowless lighting.

The engine contains a crankcase, cylinder head and cooling fins, electrical generator casing, starter station, brass fittings, feed lines, manifold and exhaust. The lean-to uses an overhead box collider and has open south and west approaches. An oil work light stays readable in the authorized blackout. The original generator owns its restart collider, electric light, noise and audio source, failure events and checkpoint path. The production dynamo stays at the beacon.

The reserve cabinet gets an oil task light. The investigation rooms, hidden recorder and keeper quarters retain their clues, furniture, acoustics and unlock order. The lantern room retains the production Fresnel and its power and rotation. The gallery uses one double-faced rain surface per pane in the existing frames.

## Weather, flooding and audio

The glass uses a procedural falling trail mask and a dry border haze. The existing atmospheric rain intensity supplies the shader, including authorized Act 3 variation. A single pass shades the mesh from its UVs and rain intensity. Particle shelter still uses room membership and overhead geometry. A property block adjusts smoothness on exposed surfaces with shared materials.

Act 5 uses a single thin animated water surface at the authored height and footprint. Irregular faded edges and ripples follow the existing ocean presentation. Canonical dawn, flood progression, beacon power and Drowned behavior continue to use their existing authority.

Room boundaries, existing environmental emitters, machinery loops, dialogue routing, thunder delay and masking, and the networking fallback stay in place.

## Authoring and source

The final environment pass runs after the production prop and mini-game bindings in the campaign builder. It can be applied through **TheLightHouse → Environment → Apply Final Environment to All Acts**. It rebuilds its hierarchy and updates its generated mesh assets in place. The art pass reuses scene gameplay and baked navigation. [Authoring source](Assets/_Project/Scripts/Editor/FinalEnvironmentPass.cs)

The editable Blender file and generation script live outside Unity's runtime asset tree. Use Blender's background mode and run the Python script to regenerate the FBXs. The modules use meters and centered pivots. The diesel uses a floor datum and is batched by five materials in Unity. Shore meshes are grouped in two LOD ranges. The runtime exports live under Assets/_Project/Art/FinalEnvironment/Models. [Blender source](tools/final-environment/HarrowRockEnvironment.blend) · [Generation script](tools/final-environment/build.py)

## Manual verification

Start New Game from the menu and follow the dock ramp into the courtyard. Compare the cove and masonry in morning and storm conditions. Climb the last flight, approach the independent dynamo, and look across and through the wet glass. In Act 3, check that the original restart prompt remains reachable and fails, and that the work light reveals the controls after the electric light drops. In Act 2, test incorrect and correct reserve codes. In Act 4, verify the radio, hidden recorder, photo and diary remain accessible in their authorized order. In Act 5, cross the flooded courtyard after the beacon hold and verify the retreat, farewell, ferry and ledger at first light.

## Geometry inventory

| Scene | Added renderers | Added triangles including both coastline LODs | Explicit wet surface bindings |
| --- | ---: | ---: | ---: |
| Act 1 | 35 | 45,204 | 101 |
| Act 2 | 37 | 45,420 | 101 |
| Act 3 | 53 | 51,768 | 101 |
| Act 4 | 35 | 45,204 | 101 |
| Act 5 | 36 | 45,206 | 101 |

The engine has 5,160 triangles across five material batches. The renderer counts are the new authoring hierarchy totals. The combined meshes include stone footing and both LOD levels, and the LOD group selects a single level for each coastline sector at runtime. The pass also rebinds existing dock and stair renderers. Eighteen byte-identical coastal and masonry meshes are shared across all five scenes. Sharing reduced the serialized art folder from 42 MiB to 11 MiB on disk. This is a source asset measurement.

## Change inventory and diff scope

- Scenes. Act 1 through Act 5 contain the art and surface bindings. Main Menu is outside the applied art pass.
- Authoring and QA. BuildFullGameScenes, FinalEnvironmentPass, WorldRoomsBuilder, EnvironmentCampaignValidation, FinalEnvironmentCameraCoverage and MiniGameValidation.
- Runtime. AtmosphereController, WetLookController, LogbookPickup, CoastalIsland, StormWindow and CourtyardFlood.
- Art. The five Blender exports, their model metadata, shared baked rock and exterior masonry, diesel batches, and reusable URP materials under Assets/_Project/Art/FinalEnvironment.
- Source and handoff. The Blender source, regeneration script, standalone probe, environment contract, report, camera evidence and master handoff.

The affected scene files were copied from an isolated, art-only authoring run on the working-tree scenes. Compared with the copied pre-pass scene files, Unity serialized 26,217 added and 3,918 removed lines across the five acts. The changed lines include regenerated renderer records, root links and material and mesh references. Existing working-tree changes were used as the baseline.

## Before-and-after camera review

The comparison directory holds 20 before-and-after pairs from the live first-person camera at 1000 × 560. The pairs include the opening ferry and dock, the approach and tower, cellar and stairs, machinery, rain glass, reserve storage, radio and quarters, the midnight storm, flooded courtyard, farewell location and morning ferry. [Comparison directory](docs/reference-previews/final-environment/README.md) · [Views 01–10](docs/reference-previews/final-environment/comparison-01-10.jpg) · [Views 11–20](docs/reference-previews/final-environment/comparison-11-20.jpg)

The largest visible changes are at the diesel station, reserve cabinet, waterfront masonry, coastline and storm glass. The broad tower architecture, canonical rooms and most furnishings use their previous production art. The coastline retains some angular distant terrain profiles, and the darker finale lanes rely on environmental contrast and practical lights.

## Regression evidence

| Check | Result |
| --- | --- |
| Compilation and authoring | Zero C# or shader compilation errors in the final scene runs. The final full builder regenerated Main Menu and Acts 1–5 with the normalized module scale, shared meshes, active storm glazing and diary authoring. |
| Interior collision and NavMesh | 25/25 on the final scenes. The Act 3 standing capsule covered 108.93 m from courtyard to lantern room. The route fixture checked at least 2.40 m clearance at 703 supported Act 3 samples and found complete baked paths from the entry hall to the lantern room, Crane's room and cellar. |
| Canonical simulation | 34/34 story beats, 29 objectives, six transition checks, Retry and ending. The campaign verifier stages event inputs. |
| Movement, enemies and saves | 51/51 behavior assertions. Local slots, damaged save recovery, checkpoint reload, offline fallback and race-condition coverage passed. Production prop, character and puzzle bindings passed. |
| Live interaction regression | 13/13 input-driven cases against the final authored scenes, including fuse, pour, reserve padlock, hands and equipment, generator restart, both dynamo modes, radio, catches and Retry, Drowned pressure, evidence and credits. Individual test stances are staged. |
| Atmosphere | 44 Play Mode assertions. These include generator failure, rain and thunder masking, reduced flashing, exterior masonry wetness, new roof shelter, window response, checkpoint storm and sunrise, 14 Drowned, retreat and morning ferry boarding. |

### Live route and regeneration findings

An isolated input-driven campaign reached Acts 2 and 3 through the normal gates, completed the storm objective, then reached the Act 4 photo checkpoint. The regenerated Act 4 had put the diary at the former 10.17 m lantern landing. The room builder now authors the diary on the nightstand. The loader also recognizes both former landing placements for older scenes. Unity authored the position at (0.60, 7.28, 1.71). On Continue from A4-B05, the view ray focused the page from the restored standing position 2.02 m away. Reading it through normal input committed A4-B06 and started Act 5. The same save then completed the beacon hold, first light, farewell, ferry, final ledger and credits. Across both input-driven segments, 32 distinct beats were observed. The scripted regression covered all 34, including conditional A3-B05 and A3-B08.

In a separate staged Act 3 test, Crane's actual NavMeshAgent walked from the cottage entry at 0.25 m to the 26.52 m upper landing. With AI door handling bypassed for the path probe, it stopped at the closed balcony door. The baked path into the lantern room passed the interior regression. The live crank test independently verified detection, pursuit, catch and Retry in the storm.

## Target-hardware profiling

The Play Mode timing probe ran on an Apple M3 MacBook Air with 8 GB unified memory and Metal. It warmed up for 60 frames and then sampled 240 frames at 1280 × 720 with the Mac preset. The timed viewpoints show the Act 3 storm from the dock and the Act 5 predawn shoreline.

| Workload | Mean frame | P95 frame | Effective FPS | Unity allocated |
| --- | ---: | ---: | ---: | ---: |
| Act 3, full rain | 27.98 ms | 44.74 ms | 35.7 | 436.9 MiB |
| Act 5, predawn | 130.32 ms | 38.13 ms | 7.7 | 427.0 MiB |

The Act 5 mean was sensitive to long stalls, and both p95 values exceed the 33.33 ms budget for stable 30 FPS. These timings include Editor workload and background QA activity during the sample. The normal standalone build recorded 16 of 640 URP Lit Metal fragment variants after 303 seconds. A profiling build limited to the menu and Acts 3 and 5 recorded 69 of 640 variants after 202 seconds and reached the same compilation bottleneck. Both builds were stopped during compilation. The repeatable sampling probe is available for an isolated build. [Standalone sampling probe](tools/final-environment/StandaloneEnvironmentProbe.cs)

## Remaining work

Stable 30 FPS on the target Mac still requires a standalone profiling run and attention to the Act 5 frame-time stalls. Some distant coastal terrain and trees retain angular silhouettes. The older furniture and room layouts remain the baseline in the retained production interiors. An uninterrupted run remains open. The input-driven run reached the credits on the same save across the two segments.

The local evidence logs are the final authoring and rebuild logs under /tmp/lh-final-apply3.log and /tmp/lh-final-rebuild-final.log, the authored scene route and campaign regression under /tmp/lh-final-regression3.log, the environment and mini-game runs under /tmp/lh-final-environment-verification.log and /tmp/lh-final-live-minigames.log, and the input-driven campaign segments under /tmp/lh-final-input-campaign.log and /tmp/lh-final-input-diary-authored.log.
