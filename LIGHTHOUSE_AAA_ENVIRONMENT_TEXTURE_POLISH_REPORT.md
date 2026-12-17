# The LightHouse | Environment texture polish

16 December 2026 · Unity 6000.6.6f1 · URP 17.6.0 · Harrow Rock, Acts 1–5

[Compare the 16 camera positions](docs/reference-previews/environment-pbr-final/index.html) · [Opening dock before](docs/reference-previews/environment-pbr-final/before/01-dock-1280x720.jpg) · [Opening dock after](docs/reference-previews/environment-pbr-final/after/01-dock-1280x720.jpg)

## Production result

The first playable view now shows independent grain on the 36 planks, worn pilings, a woven line and a stained tower with pale metal bands. A continuous material covers the cart road, island and headland trail. The courtyard, buildings and tower have separate finishes. The existing lamps, fog, exposure, grade, weather, water and quality presets drive both sets of captures.

The library contains **25 shared materials** and **53 new texture files**, including a site mask. It uses 21 Poly Haven sets, of which five were already present and one already supplied the rock albedo. The project budget keeps even the nearest textures at 1K. On the M3 the measured storm texture allocation rose from 78.83 to **104.00 MB**, close to the 105 MB target. Standalone performance acceptance remains open. No player builds were made.

## What the audit found

The starting point was the user's working tree, including the untracked `docs/demo/25-percent-demo.md`. Inspections covered all five serialized acts, the level and interior prefab kits, the assembled renderer hierarchies, the island and headland mesh builders, the reference surface factory, PBR setup, final environment and living-space passes, weather overrides, URP assets, and earlier geometry and Phase 8 performance reports.

| Finding | Effect on the image | Treatment |
|---|---|---|
| The per-quality assets select URP. The Mac renderer uses the clustered light loop. The old island shader used an older forward keyword and a manual per-object light loop. | Local light contribution differed from Lit surfaces. The manual lighting also included a fixed ambient minimum and a specular colour offset. | Both custom forward shaders use URP lighting, scene ambient, fog, real shadows and the current cluster keyword. |
| The island mesh has no tangents. The previous shader blended three tangent-space samples and applied them through mesh tangents. | Missing or incorrectly oriented fine relief, even with textures present. | Ground detail is oriented in world axes. Steep stone gets three projections. |
| The road and trail are separate raised mesh strips. The trail material had a strong dark multiplier. The mud colour source averaged roughly 33/30/25 in 8-bit RGB. | Near-black trail cut into an almost uniformly dark island. | Paint one continuous surface field over all three meshes using their actual route data. |
| The `CoastalIsland` material also appeared on steps, thresholds and door reveals. The material called `CoastalRock` is a rocky mud scan. Dock mooring lines used iron. | Incorrect material identity and gloss. | Split out mineral, aggregate, woven fibre and geological surfaces. |
| The reference factory created patterned boards and bark. Pine crowns are opaque triangle fans, and each triangle repeats three UV coordinates. | Black, angular crowns and repeated triangular textures. | Bake a real pine twig fan into those UVs. Use a cutout Lit material with coverage-preserving mips. |
| Tower UVs already span about 12.57 by 13.25. A second 4× scale made the stone small. The same three repeats were applied across each narrow bevelled plank. | Under-resolved mortar, distorted grain and repeated knots. | Use the shaft unwrap at about 18 repeats around the circumference and 12.3 vertically. Project metres across the pier and offset each board. |
| Previous setup used constant smoothness even where roughness files existed. A model-specific rock albedo had an unrelated detail normal. | Flat response and inconsistent material separation. | Use matched positive-Y normals and inverse roughness. Limit AO strength. Treat worn paint and rust as dielectrics. |
| WetLookController already sets globals and overrides smoothness on exposed renderers. Cellar stair lining copies the tread material at startup. | Duplicate rain response or post-load replacement would undermine a material pass. | Read both weather inputs without adding the same boost twice. The lining inherits the new slab. No runtime script changes. |

## Authoring and persistence

[Graphics contract](docs/graphics-style.md) · [Shared materials](Assets/_Project/Art/Environment/Materials) · [Surface textures](Assets/_Project/Art/Environment/Textures) · [Source-to-renderer rules](Assets/_Project/Scripts/Editor/IslandSurfaceBindings.cs)

The existing act files are byte-for-byte untouched. Unity calls `IProcessSceneWithReport` for these five scene paths. The processor changes shared material slots on the processed scene. The Play Mode logs confirm this path ran for all five acts. Opening an unregenerated scene in Edit Mode shows its original slots. The production `FinalEnvironmentPass` also calls the same binding code before saving regenerated scenes. That path was exercised in a disposable copy. No live runtime searches, per-renderer material clones, new cameras or additional weather controllers are required in the player. The menu, character assets, prop atlases, evidence and individual interaction owners retain their source references.

| Act | Material slots assigned | Enabled on active objects | Distinct finishes |
|---|---:|---:|---:|
| 1 | 1,421 | 1,098 | 23 |
| 2 | 1,421 | 1,098 | 23 |
| 3 | 1,434 | 1,111 | 25 |
| 4 | 1,422 | 1,099 | 23 |
| 5 | 1,422 | 1,099 | 23 |

The counts include the original LOD levels and empty legacy mesh slots. Draw calls are measured separately. The validator checks the main bindings and all mesh-renderer materials, including inactive children. [Inspection log](docs/reference-previews/environment-pbr-final/validation.txt) · [Regeneration log](docs/reference-previews/environment-pbr-final/regeneration.txt)

### Surface decisions

- **Terrain and coast.** `Island` uses one 512² linear site mask over 100 metres. The red channel follows both paths, green follows the 34 trees and blue covers disturbed ground around foundations. Mud with small embedded stone, pine litter, dead grass and moss, sparse grass, worn gravel, wet sand and lichen rock share this field. Real scan detail breaks up mask edges. Tide height, slope and rain adjust sand, wetness and rock exposure. The shader calculates gradients before skipping unused layers. `Boulders` uses the matching model maps. `Tidal` keeps the rotated UVs of the near and far shelves. The original LOD groups, batching, geology and colliders are intact.
- **Pines.** `Trunk` uses bark, local-height dampness and mottling. `Needles` uses four overlapping samples of the source twig with its own colour, cutout, normal and roughness. No blended transparency. The existing marram grass cutouts, grass mesh, wind components and population remain in place.
- **Dock and shed.** `Pier`, `Posts` and `Walkway` use the rough wood scan on different axes. Per-object offsets and brightness variation break up repetition. The lower piles get a damp line, and the top boards show worn edges. `Hawser` uses coarse hessian fibres for the squared lines and rope coils. `Cladding` and `Joinery` use faded paint, including the shed and entrance leaves. `Roof` uses weathered grey tiles on the shed and cottage.
- **Tower and buildings.** `Tower` keeps the cylindrical unwrap. Mineral variation, vertical runoff and a low moisture line break up the face. `Walls`, `Court`, `Slab`, `Vault` and `Limewash` separate the cottage stone, weathered aggregate, thresholds, damp cellar surfaces and existing plaster. The architectural palette remains masonry and painted wood. No wallpaper was introduced on exposed stone.
- **Interiors and industry.** `Interior` and `Beams` serve floors, ceilings, stairs where wooden, supports and storage. `Steps`, `SaltIron`, `Bands`, `Canopy` and `Diesel` separate oxidized stair iron, maritime fittings, the pale tower hoops, corrugated roof and green painted machinery. Original brass, rubber, gauges and switch indicators remain. The exposed-metal masks estimate bare metal from neutral, bright areas of the iron scans. Review these estimates against the visible corrosion under direct light.

## Inventory and licensing

All entries were checked on 16 December 2026 against the [Poly Haven asset licence](https://polyhaven.com/license) and the [CC0 1.0 dedication](https://creativecommons.org/publicdomain/zero/1.0/). Commercial use and redistribution are allowed. The [channel manifest](docs/reference-previews/environment-pbr-final/sources.csv) gives the artist, exact original URL, source MD5, licence and cache or existing project path for all 70 source files. Every source digest matched the provider's published value. Texture names below are local roles. Geological and timber names describe the intended appearance. The source pages identify the scans.

| Texture role | Source | Use | Licence |
|---|---|---|---|
| `Terrain/Litter` | [Forest Ground 03](https://polyhaven.com/a/forrest_ground_03) | New | CC0 |
| `Terrain/Moss` | [Forest Ground 01](https://polyhaven.com/a/forrest_ground_01) | New | CC0 |
| `Terrain/Verge` | [Sparse Grass](https://polyhaven.com/a/sparse_grass) | New | CC0 |
| `Terrain/Trail` | [Gravel Road](https://polyhaven.com/a/gravel_road) | New | CC0 |
| `Terrain/Soil` | [Brown Mud Rocks 01](https://polyhaven.com/a/brown_mud_rocks_01) | Repacked project set | CC0 |
| `Coastal/Strand` | [Damp Beach Sand 02](https://polyhaven.com/a/damp_beach_sand_02) | New | CC0 |
| `Coastal/Outcrop` | [Coast Rocks 01](https://polyhaven.com/a/coast_rocks_01) | Added normal and mask to existing colour | CC0 |
| `Stone/Gneiss` | [Lichen Rock](https://polyhaven.com/a/lichen_rock) | New | CC0 |
| `Stone/Masonry` | [Castle Wall Slates](https://polyhaven.com/a/castle_wall_slates) | Repacked project set | CC0 |
| `Wood/Larch` | [Rough Wood](https://polyhaven.com/a/rough_wood) | New | CC0 |
| `Wood/Boards` | [Wood Planks Grey](https://polyhaven.com/a/wood_planks_grey) | Repacked project set | CC0 |
| `Wood/Distemper` | [Distressed Painted Planks](https://polyhaven.com/a/distressed_painted_planks) | New | CC0 |
| `Coastal/Hemp` | [Hessian 230](https://polyhaven.com/a/hessian_230) | New | CC0 |
| `Vegetation/Bark` | [Pine Bark](https://polyhaven.com/a/pine_bark) | New | CC0 |
| `Vegetation/Spray` | [Pine Tree 01](https://polyhaven.com/a/pine_tree_01) | Twig maps only | CC0 |
| `Architecture/Slate` | [Grey Roof Tiles 02](https://polyhaven.com/a/grey_roof_tiles_02) | New | CC0 |
| `Architecture/Lime` | [Blue Plaster Weathered](https://polyhaven.com/a/blue_plaster_weathered) | Repacked project set | CC0 |
| `Architecture/Aggregate` | [Concrete Floor Worn 02](https://polyhaven.com/a/concrete_floor_worn_02) | New | CC0 |
| `Metal/Iron` | [Rusty Metal 02](https://polyhaven.com/a/rusty_metal_02) | New | CC0 |
| `Metal/Enamel` | [Green Metal Rust](https://polyhaven.com/a/green_metal_rust) | New | CC0 |
| `Metal/Sheet` | [Corrugated Iron](https://polyhaven.com/a/corrugated_iron) | Repacked project set | CC0 |

The [offline compiler](tools/environment-pbr/pack.py) uses original 1K sources. It repacks occlusion into green and smoothness as 255 minus roughness into alpha. The Gravel Road ARM green channel was empty, so the separate published roughness file supplies that layer. The original albedos are sRGB. Normal imports use Unity Normal Map with no conversion from greyscale or green inversion. The masks are linear and mipmapped. The validator observed desktop DXT1 and DXT5 compression and 10 or 11 mip levels. The existing quality presets have mip streaming disabled. They remain unchanged.

To reproduce the data, run `python3 tools/environment-pbr/pack.py /absolute/path/to/cache --fetch` from the root with NumPy, Pillow and curl installed. An existing cache works offline without the flag. After import, **TheLightHouse → Environment → Rebuild Surface Library** rebakes the path mask from Act 1 and updates the shared assets in place. The normal scene pipeline consumes the checked-in library without downloading or rebuilding it. **TheLightHouse → QA → Check Island Surface Assignments** inspects all five acts.

## Camera review

The [local comparison viewer](docs/reference-previews/environment-pbr-final/index.html) uses the unmodified Unity JPEGs. Drag the divider, select a view or switch resolution. The camera belongs to the scene's FirstPersonController. The opening eye was (−3.20, 1.85, −33.50) with pitch −2.5°, yaw 6° and 65° vertical FOV. It matches the supplied dock composition. The camera render excludes screen-space overlay HUD and minimap. The original screenshot remains a framing reference.

For a repeat run, use a disposable project copy with a unique product name ending in ` Environment QA`. The existing fixture writes New Game saves. Set `HARROW_SURVEY` to an output directory and run `TheLightHouse.Editor.EnvironmentCampaignValidation.Run` in Unity batch mode with graphics enabled. For the opening retake only, the test copy set `Time.captureFramerate` to 60 before New Game and exited after capturing the two dock views. The [dock baseline](docs/reference-previews/environment-pbr-final/before/dock-retake.txt) and [dock result](docs/reference-previews/environment-pbr-final/after/dock-retake.txt) supersede the first two entries of the full-run logs.

The [capture ledger](docs/reference-previews/environment-pbr-final/cameras.csv) records the matched positions, rotations, FOV, hour, wetness and quality. The first two pairs were retaken at a 60 Hz simulation step to eliminate a sub-second discrepancy at the ferry handoff. The original wall-clock profiles were kept separate. Views 01–14 use Mac and 15–16 use Low, following the weather test. The same preset was used on both sides of each comparison. Weather particles, clouds, animated props and point-light flicker can vary between runs. These are live camera renders with staged views.

| View | 1280 × 720 | 1920 × 1080 |
|---|---|---|
| 01 Starting dock at dawn | [Before](docs/reference-previews/environment-pbr-final/before/01-dock-1280x720.jpg) · [After](docs/reference-previews/environment-pbr-final/after/01-dock-1280x720.jpg) | [Before](docs/reference-previews/environment-pbr-final/before/01-dock-1920x1080.jpg) · [After](docs/reference-previews/environment-pbr-final/after/01-dock-1920x1080.jpg) |
| 02 Dock planks | [Before](docs/reference-previews/environment-pbr-final/before/02-planks-1280x720.jpg) · [After](docs/reference-previews/environment-pbr-final/after/02-planks-1280x720.jpg) | [Before](docs/reference-previews/environment-pbr-final/before/02-planks-1920x1080.jpg) · [After](docs/reference-previews/environment-pbr-final/after/02-planks-1920x1080.jpg) |
| 03 Lighthouse exterior | [Before](docs/reference-previews/environment-pbr-final/before/03-tower-1280x720.jpg) · [After](docs/reference-previews/environment-pbr-final/after/03-tower-1280x720.jpg) | [Before](docs/reference-previews/environment-pbr-final/before/03-tower-1920x1080.jpg) · [After](docs/reference-previews/environment-pbr-final/after/03-tower-1920x1080.jpg) |
| 04 Tower entrance | [Before](docs/reference-previews/environment-pbr-final/before/04-entry-1280x720.jpg) · [After](docs/reference-previews/environment-pbr-final/after/04-entry-1280x720.jpg) | [Before](docs/reference-previews/environment-pbr-final/before/04-entry-1920x1080.jpg) · [After](docs/reference-previews/environment-pbr-final/after/04-entry-1920x1080.jpg) |
| 05 Keeper’s house | [Before](docs/reference-previews/environment-pbr-final/before/05-house-1280x720.jpg) · [After](docs/reference-previews/environment-pbr-final/after/05-house-1280x720.jpg) | [Before](docs/reference-previews/environment-pbr-final/before/05-house-1920x1080.jpg) · [After](docs/reference-previews/environment-pbr-final/after/05-house-1920x1080.jpg) |
| 06 Kitchen interior | [Before](docs/reference-previews/environment-pbr-final/before/06-interior-1280x720.jpg) · [After](docs/reference-previews/environment-pbr-final/after/06-interior-1280x720.jpg) | [Before](docs/reference-previews/environment-pbr-final/before/06-interior-1920x1080.jpg) · [After](docs/reference-previews/environment-pbr-final/after/06-interior-1920x1080.jpg) |
| 07 Boat shed | [Before](docs/reference-previews/environment-pbr-final/before/07-shed-1280x720.jpg) · [After](docs/reference-previews/environment-pbr-final/after/07-shed-1280x720.jpg) | [Before](docs/reference-previews/environment-pbr-final/before/07-shed-1920x1080.jpg) · [After](docs/reference-previews/environment-pbr-final/after/07-shed-1920x1080.jpg) |
| 08 Forest trail | [Before](docs/reference-previews/environment-pbr-final/before/08-trail-1280x720.jpg) · [After](docs/reference-previews/environment-pbr-final/after/08-trail-1280x720.jpg) | [Before](docs/reference-previews/environment-pbr-final/before/08-trail-1920x1080.jpg) · [After](docs/reference-previews/environment-pbr-final/after/08-trail-1920x1080.jpg) |
| 09 Bark and crown | [Before](docs/reference-previews/environment-pbr-final/before/09-pine-1280x720.jpg) · [After](docs/reference-previews/environment-pbr-final/after/09-pine-1280x720.jpg) | [Before](docs/reference-previews/environment-pbr-final/before/09-pine-1920x1080.jpg) · [After](docs/reference-previews/environment-pbr-final/after/09-pine-1920x1080.jpg) |
| 10 Rocky shore | [Before](docs/reference-previews/environment-pbr-final/before/10-shore-1280x720.jpg) · [After](docs/reference-previews/environment-pbr-final/after/10-shore-1280x720.jpg) | [Before](docs/reference-previews/environment-pbr-final/before/10-shore-1920x1080.jpg) · [After](docs/reference-previews/environment-pbr-final/after/10-shore-1920x1080.jpg) |
| 11 Cart road and earth | [Before](docs/reference-previews/environment-pbr-final/before/11-ground-1280x720.jpg) · [After](docs/reference-previews/environment-pbr-final/after/11-ground-1280x720.jpg) | [Before](docs/reference-previews/environment-pbr-final/before/11-ground-1920x1080.jpg) · [After](docs/reference-previews/environment-pbr-final/after/11-ground-1920x1080.jpg) |
| 12 Generator shelter | [Before](docs/reference-previews/environment-pbr-final/before/12-generator-1280x720.jpg) · [After](docs/reference-previews/environment-pbr-final/after/12-generator-1280x720.jpg) | [Before](docs/reference-previews/environment-pbr-final/before/12-generator-1920x1080.jpg) · [After](docs/reference-previews/environment-pbr-final/after/12-generator-1920x1080.jpg) |
| 13 Courtyard | [Before](docs/reference-previews/environment-pbr-final/before/13-court-1280x720.jpg) · [After](docs/reference-previews/environment-pbr-final/after/13-court-1280x720.jpg) | [Before](docs/reference-previews/environment-pbr-final/before/13-court-1920x1080.jpg) · [After](docs/reference-previews/environment-pbr-final/after/13-court-1920x1080.jpg) |
| 14 Midnight storm | [Before](docs/reference-previews/environment-pbr-final/before/14-storm-1280x720.jpg) · [After](docs/reference-previews/environment-pbr-final/after/14-storm-1280x720.jpg) | [Before](docs/reference-previews/environment-pbr-final/before/14-storm-1920x1080.jpg) · [After](docs/reference-previews/environment-pbr-final/after/14-storm-1920x1080.jpg) |
| 15 Night with torch | [Before](docs/reference-previews/environment-pbr-final/before/15-torch-1280x720.jpg) · [After](docs/reference-previews/environment-pbr-final/after/15-torch-1280x720.jpg) | [Before](docs/reference-previews/environment-pbr-final/before/15-torch-1920x1080.jpg) · [After](docs/reference-previews/environment-pbr-final/after/15-torch-1920x1080.jpg) |
| 16 Final dawn | [Before](docs/reference-previews/environment-pbr-final/before/16-dawn-1280x720.jpg) · [After](docs/reference-previews/environment-pbr-final/after/16-dawn-1280x720.jpg) | [Before](docs/reference-previews/environment-pbr-final/before/16-dawn-1920x1080.jpg) · [After](docs/reference-previews/environment-pbr-final/after/16-dawn-1920x1080.jpg) |

### Visual findings

At dawn the worn edges of the boards and the frame of the shed remain visible in the shadow side of the image. The tower bands regained their light contrast after a first pass made them too similar to the stone. In daylight, the ground blends through the raised trail, and the previously black tree stands have visible bark, branches and needles. The wall and door textures stay legible in the flashlight cone. The generator controls are still picked out by the original work lamp. The night storm remains very dark beyond the practical lights.

## Measured comparison

Unity Editor Play Mode on Apple M3, 8 GB, macOS 27.0.1, Metal. The weather fixture loaded Main Menu and entered the campaign in a disposable project with a separate save identity. Both timing runs used the Mac preset, its existing 0.9 scale and a 1280 × 720 camera target. Each view had 60 warm-up frames and 180 measured intervals, with simulation speed restored to 1 for measurement. The test took no screenshots during those intervals. [Summary CSV](docs/reference-previews/environment-pbr-final/performance.csv) · [Baseline capture log](docs/reference-previews/environment-pbr-final/before/survey.txt) · [Upgraded capture log](docs/reference-previews/environment-pbr-final/after/survey.txt)

| Raw frames | FPS | 1% low FPS | Mean ms | Median ms | P95 ms | P99 ms | CPU ms |
|---|---:|---:|---:|---:|---:|---:|---:|
| [Dock before](docs/reference-previews/environment-pbr-final/before/dock.csv) | 60.000 | 59.37 | 16.667 | 16.693 | 16.788 | 16.825 | 16.667 |
| [Dock after](docs/reference-previews/environment-pbr-final/after/dock.csv) | 60.000 | 59.23 | 16.667 | 16.663 | 16.802 | 16.851 | 16.667 |
| [Storm before](docs/reference-previews/environment-pbr-final/before/storm.csv) | 60.000 | 48.04 | 16.667 | 16.670 | 16.827 | 20.631 | 16.667 |
| [Storm after](docs/reference-previews/environment-pbr-final/after/storm.csv) | 59.998 | 53.54 | 16.667 | 16.677 | 16.754 | 17.049 | 16.667 |

FPS is frames divided by elapsed wall time. P95 and P99 use nearest rank. The 1% low uses the mean duration of the slowest two intervals. FrameTimingManager CPU time includes pacing. GPU timing and the total batch recorder returned zero throughout and are unavailable. The raw zeros should not be interpreted as free GPU work or zero batches. The table uses the separately available UnityStats batch counters.

| Sample | Texture MB | Unity allocated MB | Materials | Draws | Static / dynamic / instanced batches | SetPass |
|---|---:|---:|---:|---:|---:|---:|
| Dock before | 69.74 | 393.89 | 248 | 4,081.1 | 0 / 4.23 / 0 | 146.77 |
| Dock after | 95.43 | 415.96 | 260 | 3,904.9 | 0 / 4.35 / 33.00 | 147.27 |
| Storm before | 78.83 | 414.19 | 246 | 4,045.4 | 0 / 4.05 / 0 | 154.06 |
| Storm after | 104.00 | 428.15 | 259 | 3,874.8 | 0 / 4.05 / 34.23 | 159.93 |

Memory and loaded material counts are endpoint snapshots for the Editor, including its own resources. MB uses 1,000,000 bytes. Total Unity allocation excludes untracked OS allocations. Draw, pass and available batch counters are frame means. The storm gained 25.17 MB of textures and 5.88 SetPass calls, with about 171 fewer draws. The extra surface classes and cutout foliage need more state changes. Shared materials, instancing, half-resolution packed maps and conditional terrain samples keep the change bounded. The offline compiler was rerun with identical file hashes. The budget leaves little margin for additional maps.

The three-second samples show no large P95 change. The cap and sample length prevent conclusions about spare GPU capacity, sustained 60 FPS or the apparent improvement in the storm tail. Standalone Low and Medium, 1080p performance, DX11, DX12, resident peak memory, GC, long-session thermal behaviour, live pursuit, scene loads and finale frame pacing are unqualified.

## Regression evidence

| Test | Result |
|---|---|
| Unity import and bindings | No new C# or shader compilation errors in the completed runs. All 25 shared finishes passed required texture, mip, compression, normal and colour-space checks. No missing material or error shader was found on the inspected mesh renderers. No pink surfaces were seen in the comparison set. |
| Five acts and environment | [46 weather assertions](docs/reference-previews/environment-pbr-final/after/survey.txt) passed, including rain, wet masonry, generator failure, storm restoration, 14 Drowned, sunrise and ferry. |
| Regeneration | The full scene builder ran on a second isolated copy. Reopening each generated scene required zero further material changes. [Counts and geometry logs](docs/reference-previews/environment-pbr-final/regeneration.txt) show the same binding totals. A comparison by renderer name traced all 13 omitted renderers per regenerated act to the legacy flashlight casing. [TorchViewmodel](Assets/_Project/Scripts/Player/TorchViewmodel.cs) already hides that casing at runtime. No generated scene or mesh was copied back. |
| Campaign and movement | [Scripted checks](docs/reference-previews/environment-pbr-final/validation.txt) passed 34/34 beats, 29 objectives, six transitions, death/Retry and ending. Movement and enemy behaviour passed 51/51. The prop suite passed. |
| Traversal | [Interior checks](docs/reference-previews/environment-pbr-final/interior-routes.md) passed 25/25. [Exterior traversal](docs/reference-previews/environment-pbr-final/environment.md) reported zero issues including the dock, shed and headland trail. |
| Interaction | [13/13 live input cases](docs/reference-previews/environment-pbr-final/live-input.txt) passed including fuse repair, interrupted and completed fuel transfer, ignition, reserve lock, both crank modes, generator, radio, pursuit, catch and Retry, weak-light pressure, photograph and investigation through credits. Stances are staged. |
| Save and Continue | The slot, recovery, checkpoint, restart, offline and race tests passed. [Crane encounter](docs/reference-previews/environment-pbr-final/continue.txt) passed 77 assertions including five Main Menu Continue loads through Acts 3–5, pursuit, protection, dawn and retirement. |

The live interaction and Continue fixtures ran with graphics disabled. Visual evidence comes from the separate Metal weather fixture. The scripted campaign injects events. A full manual New Game through credits is still outstanding. The isolated Play Mode projects logged a Unity Editor SearchDatabase indexing exception at startup on both baseline and upgraded runs. The fixtures completed successfully. This exception is separate from shader compilation and was left outside the material changes.

## Remaining limits and human acceptance

**Later geometry update.** The [coastal rock and pine pass](docs/reference-previews/coastal-geometry/README.md) addresses the first two findings below. Its [matched screenshots](docs/reference-previews/coastal-geometry/index.html) use this material pass as the baseline. The original inventory and rollback steps describe the material pass alone.

- The 34 pines in each act use solid faceted sprays. Alpha clipping improves edges but retains conspicuous triangular tiers up close. Root and branch mapping changes direction at some facets. Existing blade cards and grass clumps were kept. Assess distant flicker during a moving camera sweep.
- Each act already has 38 enabled coastal rock renderers with no mesh, alongside 29 populated model renderers. Material assignment cannot make empty slots visible. Shelf profiles, the abrupt tidal edge, existing dock intersections and rectangular rope cross sections remain. No rocks were inserted, moved or repaired.
- Some repetition remains on the tall shaft and along extended walls. The lichen scan supplies coastal mineral variation. Separate, geologically verified basalt and granite scans were not installed. Judge shoreline variety and whether the house and shed feel sufficiently distinct on a calibrated display.
- Review the flashlight on wet stone, storm silhouettes, the generator readout, rain on the dock, stair visibility and overall dawn contrast on both target platforms. Keep standalone acceptance open until the release tests in the project contract are measured.

## Files and rollback

[Complete changed-file list](docs/reference-previews/environment-pbr-final/changed-files.txt) covers source, new texture and material files, Unity metadata, evidence and this report. The prior untracked demo document is excluded.

1. Close Unity and back up current work. If anyone regenerated the production scenes after this pass, restore their matching pre-regeneration backups before removing the library. This pass did not rewrite the project's scene files.
2. Review the diff from the starting revision `909b1dcd2`. Reverse only the added calls in `FinalEnvironmentPass.cs` and `EnvironmentCampaignValidation.cs` and the production island section of `docs/graphics-style.md`. Retain other edits.
3. Move the manifest's added files and matching Unity metadata to a backup outside the project. Preserve the original environment folders, old materials, original maps and any newer user files. Avoid a blanket clean or reset.
4. Open Unity, allow import and check New Game at the dock. The serialized source references still point to the previous library.
