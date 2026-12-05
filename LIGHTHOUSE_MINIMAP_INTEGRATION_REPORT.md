# Harrow Rock mini-map integration

Daniel's gameplay HUD now includes a north-up chart in all five acts. M opens it, arrow keys browse visited floors, and M or Escape restores control. The expanded chart leaves the simulation running. The Gameplay settings tab controls the compact chart's visibility, three sizes, and opacity. Controls supports rebinding M.

## Artwork and coordinates

The editor baker samples the **Harrow Rock Island** mesh collider at the island's −0.55 m sea level. It rasterizes the production Act 1 navigation triangles in X/Z, slices them at the real floor heights, and traces solid dock, foundation, boardwalk, flagstone, stair, wall, and door geometry. Room names and extents come from production RoomTrigger components. A deterministic grain, contour shading and grid finish the artwork. The visual direction came from the written brief. The supplied attachment directory contained no concept image.

The exterior chart starts at world (−47.87, −44.57) in X/Z and spans 96.86 m. The eight sheets cover the exterior, cellar, ground floor, keeper study, upper landing, lower and upper spiral, and lantern room. The spiral sheets use actual guard-post positions at 13.20 and 19.85 m. The lantern deck is at 26.50 m. A separate discovered-cellar variant includes the concealed room.

World Z runs upward on the chart. Both map coordinates and marker coordinates use the same bounds. Room volumes select interiors, with elevation and radial checks between tower rooms. Switching sheets requires 0.25 seconds of stable sampling and the stair selector has a 0.45 m distance margin. Daniel's arrow uses the actual player's yaw.

## Ownership and save behavior

HudRoot attaches the chart when it initializes. Regenerated HUDs acquire it the same way as existing serialized scenes. The component reads the current objective and subscribes to ObjectiveChanged, with a destination only for recognized location-specific tasks. Broad survival instructions remain text. The map never queries Crane, Drowned or enemy navigation. Game state, control ownership, reading, physical interaction, death, loading and presentation flags govern visibility.

Visited room and floor flags use the existing mission flags collection. The current checkpoint, ordinary save, and cloud payload carry these flags through the existing save path. An older checkpoint starts charting from the restored position. The optional HUD and full chart do not advance objectives. The device settings use the existing options persistence and the map binding uses the existing Input System override store. The restore fixture round-tripped visibility, size, opacity and the rebound key, resolved the real lamp and cellar entrance, and confirmed that a contextual objective cleared the marker.

## Runtime and implementation files

The eight 512-square chart textures, explored-cellar alternative, frame, typeface references and atlas live under Assets/_Project/Resources/Charts. IslandChartBaker handles editor generation. IslandChartData projects positions. IslandChart owns the chart layout and interaction. ChartSymbol draws the markers without relying on missing font glyphs. ChartTypefaces references the existing Cinzel asset and the chart uses the existing Inter resource. HudRoot, FirstPersonController, PlayerControlLocks, PauseMenu, LoadingScreenUI, SettingsMenuUI, SaveSystem, InputSystem_Actions and InputRebindManager provide the integration points.

Floor sampling runs at 10 Hz. The scene HUD caches the player, textures, UI nodes and gameplay owners. Marker updates run on a nested canvas. The feature has no chart camera, RenderTexture, runtime texture generation or enemy tracking.

## Reproduction and evidence

Bake with **TheLightHouse → Environment → Bake navigation charts**. Enter Act 1, disembark, and approach the tower. Open M, close it with Escape and climb the tower. Use Gameplay to change size and opacity, and Controls to rebind Map. For native QA, stage the existing campaign harness into an isolated project using tools/qa/minimap/stage.py. Use a unique product name ending in **Chart Native Campaign QA**, enable Unity Frame Timing Stats in the QA project, and supply the Phase 8B campaign CSV and evidence directory environment variables. ChartSceneChecks runs the cross-act checks in an isolated editor project.

[720p HUD](docs/reference-previews/minimap-production/hud-1280x720.jpg) · [1080p HUD](docs/reference-previews/minimap-production/hud-1920x1080.jpg) · [1440p HUD](docs/reference-previews/minimap-production/hud-2560x1440.jpg) · [Ultrawide](docs/reference-previews/minimap-production/hud-2560x1080.jpg) · [Expanded chart](docs/reference-previews/minimap-production/expanded.jpg) · [Gameplay settings](docs/reference-previews/minimap-production/settings.jpg)

[Design guide](docs/ui/MINIMAP_DESIGN_GUIDE.md) · [Acceptance matrix](docs/qa/MINIMAP_TEST_MATRIX.md)

## Measurements

On the 8 GB M3 MacBook Air, the disposable native Metal player ran the same stationary Act 1 dock view at 1280×720 on Low with a 60 FPS cap. The fixture toggled chart visibility in alternating order, collected 360 frames per window, and enabled Frame Timing Stats in the QA build. Each interval below is a mean in milliseconds. Allocated memory is Unity's process-wide allocated memory at the start of the window.

| Window | Wall | CPU frame | GPU | Allocated bytes |
|---|---:|---:|---:|---:|
| Off, first | 16.759 | 16.759 | 7.172 | 372,091,261 |
| On, first | 16.713 | 16.713 | 7.037 | 372,222,333 |
| Off, second | 16.802 | 16.802 | 6.120 | 372,222,333 |
| On, second | 16.804 | 16.804 | 5.235 | 372,222,333 |

The chart-on wall means differed from their preceding off windows by −0.046 ms and +0.002 ms. A separate managed-allocation probe measured 0 bytes over 500 warmed stationary ticks in the same Editor frame. This probe excludes floor changes, new discoveries and UI construction. The cap limits what the dock comparison can resolve. GPU time fell over successive windows, including while the map was hidden. The textures were resident in both conditions, so these samples measure visibility cost. They do not isolate total asset residency or establish a sustained frame-rate guarantee. [Raw timings](docs/reference-previews/minimap-production/native-dock-timings.csv)

## Regression results

The editor verified all five HUDs, published room coordinates, concealed and discovered cellar sheets, spiral elevations, HUD regeneration and the existing checkpoint hardening suite. Continue and Retry independently restored dock discovery and Daniel's marker. The first-light repair regression passed. The UI and cinematic suite logged 50 passing assertions. The movement audit passed all 47 routes. The separate room audit recorded 4, 4, 6, 6 and 6 findings in Acts 1–5, including ceiling probe misses and hiding poses outside room volumes. These findings remain open. [Editor checks](docs/reference-previews/minimap-production/editor-checks.txt) · [Restore checks](docs/reference-previews/minimap-production/restore-checks.txt) · [UI assertions](docs/reference-previews/minimap-production/ui-regression.txt) · [Repair](docs/reference-previews/minimap-production/repair-regression.txt) · [Movement](docs/reference-previews/minimap-production/movement.md) · [Room findings](docs/reference-previews/minimap-production/room-routes.md)

[Ground floor](docs/reference-previews/minimap-production/ground-floor.jpg) · [Upper landing](docs/reference-previews/minimap-production/upper-landing.jpg) · [Lantern room](docs/reference-previews/minimap-production/lantern-room.jpg) · [Tower ascent, 24 seconds](docs/reference-previews/minimap-production/tower-ascent.mp4)

## Native route

The first attempt timed out at the knocking encounter with twelve committed beats. Its wall-clock deadline expired while gameplay time was still advancing. The subsequent fresh profile used simulation-time waits and the Phase 8C input-recovery patch in the QA driver. Daniel completed the dock, auxiliary circuit, hiding encounter, storm, recording and harbor ledger through A4-B04 with zero deaths. The driver then missed the raycast to Crane’s room door from the edge of the stairs. This stopped the uninterrupted run. [First attempt](docs/reference-previews/minimap-production/native-first-route.txt) · [Fresh route](docs/reference-previews/minimap-production/native-new-game.txt)

The later marker checks selected the actual LanternInteract and the public cellar door, and removed the marker for a contextual objective. The map settings and binding round trip passed. The compact and expanded maps use the written brass and maritime art direction. A direct comparison to a developer reference image remains unavailable.

### Standalone build comparison

A separate pre-feature player used the previous production scripts and the same Unity version, M3, Metal, 1280×720 Low preset and cap. Four 360-frame windows before the change averaged 18.076 ms wall time, 18.078 ms CPU frame time and 7.416 ms GPU time. Two visible windows in the updated player averaged 16.733 ms wall, 16.734 ms CPU frame and 9.949 ms GPU. Unity reported 338.64 MB and 372.48 MB of total allocated memory respectively (decimal MB). The build reports were 229.0 and 230.0 MiB.

The fourth baseline window slowed to 22.083 ms. The updated player's QA sequence had also exercised settings, resolutions and presets before sampling. Those differences prevent attributing the GPU or total-memory difference solely to the mini-map. The within-player toggle results above provide a second comparison. [Per-window data](docs/reference-previews/minimap-production/native-before-after.csv)

A focused Play Mode fixture placed Daniel in the production courtyard in Acts 3 and 5 and captured his actual gameplay camera after the scene simulation began. These images document HUD visibility in those scenes separately from the normal-input campaign route. [Act 3 courtyard](docs/reference-previews/minimap-production/chart-act3-courtyard.jpg) · [Act 5 courtyard](docs/reference-previews/minimap-production/chart-act5-courtyard.jpg) · [Native storm gameplay](docs/reference-previews/minimap-production/storm-lantern.jpg)

**Campaign completion verified in two native sessions.** The corrected QA driver used the ordinary Continue button and the earned A4-B03 checkpoint. Daniel retrieved the key, approached from the clear stair landing, opened Crane's door, inspected the photograph and read the final entry. In Act 5 the run logged fourteen active Drowned at the protection beat. Daniel reached first light, played the farewell, boarded the ferry, closed the final ledger to commit A5-B06, and used the credits button to return to Main Menu. The fresh session lasted 544.2 s and the resumed session 322.7 s. Both logged zero deaths and zero in-game retries. Two optional Act 3 beats, A3-B05 and A3-B08, were outside the exercised route. [Continue through credits](docs/reference-previews/minimap-production/native-continued.txt) · [Native Act 5 courtyard](docs/reference-previews/minimap-production/native-finale-courtyard.jpg)

The local Apple Silicon playtest is under Builds/QA/Navigation/TheLightHouse.app and uses a separate save profile. The distributed game and online repository were outside this delivery.
