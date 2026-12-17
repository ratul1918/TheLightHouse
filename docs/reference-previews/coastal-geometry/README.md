# Coastal rock and pine geometry

[Open the comparison slider](index.html) for ten matched views at 1280 × 720 and 1920 × 1080. These are Act 1 player-camera renders in Unity 6000.6.6f1 on Metal. The baseline includes the completed PBR pass. The capture uses the same [camera poses, field of view, weather and time](camera-poses.txt) for each pair and excludes the HUD.

| View | Before | After |
|---|---|---|
| West headland | [Pine tiers](before/west-1280x720.jpg) | [Wind-bent crowns](after/west-1280x720.jpg) |
| Dock bank | [Bare approach](before/bank-1280x720.jpg) | [Fitted stones](after/bank-1280x720.jpg) |
| Arrival | [Old skyline](before/01-dock-1280x720.jpg) | [New skyline](after/01-dock-1280x720.jpg) |
| Inlet | [Open water](before/inlet-1280x720.jpg) | [Waterline rocks](after/inlet-1280x720.jpg) |

## What changed

Each act has 12 shore boulders, 22 embankment rocks and four dock rocks. The old FBX lookup accepted a matching transform or object name, so its mesh cast could silently return null. The existing scan also measures only about 4 cm on its thinnest axis. The arrival pass now extracts a mesh from each of the three existing stratified shelf models and bakes 38 fitted shapes into one asset shared across acts. Each shape extends into the terrain beneath its pivot. Water can cover the lowest rocks. The existing tidal stone material supplies the finish in Play Mode and on scene generation.

The 34 trees use three separate campaign profiles with staggered branches, windward gaps and crossed sprays. The menu retains its original assets. Rock size, pine bend and spray size are exposed in Island Arrival Settings for regeneration. No new textures, lights, renderers, colliders or per-frame scripts were added. The scene diff contains only the 38 rock and 68 pine mesh references per act. Navigation and every object transform are unchanged. Rocks remain decorative and have no collision. Individual needle cards remain visible at close range.

## Checks

[Unity validation excerpts](validation.txt) cover all five acts before and after regenerating the scenes in an isolated project copy. Both runs preserved the same coastal mesh counts and triangle totals. The scripted campaign checked 34 beats, 29 objectives and six transitions, including Retry and the ending. Movement and AI passed 51/51. [Exterior checks](routes.md) found no issues on the dock, road or headland routes. The weather fixture passed 46 checks through the fourteen-Drowned finale and departure. Unity logged the same Editor SearchDatabase startup exception in the baseline and revised Play Mode sessions. The fixtures completed.

Run **TheLightHouse → QA → Check Island Surface Assignments** to check the fitted rock meshes, finishes, pine variants and triangle budget. The original trees used 67,524 triangles. The new trees use 54,210 and the restored rocks use 3,976, a combined reduction of 13.8% per act. The other 23 outcrops and six cairn stones remain unchanged.

## Short Editor samples

MacBook Air M3, Mac preset, 1280 × 720, 60 warm-up frames followed by 180 measured frames per view. [Frame data summary](performance.csv) and raw CSVs are included. The 1% low uses the two slowest intervals. The dock run used the exact working scenes. Act 3 was measured separately during the full weather fixture.

| View | Mean FPS | P95 ms | Mean draws | Texture MB |
|---|---:|---:|---:|---:|
| [Dock before](before/dock.csv) | 60.00 | 16.76 | 3,913 | 95.43 |
| [Dock after](after/dock.csv) | 60.00 | 16.78 | 4,016 | 95.43 |
| [Storm before](before/storm.csv) | 60.00 | 16.81 | 3,875 | 104.00 |
| [Storm after](after/storm.csv) | 60.00 | 16.77 | 3,966 | 103.48 |

The restored surfaces add about 2.4–2.6% to Editor draw calls. Texture snapshots stayed under the 105 MB cap, with little headroom in the storm. Frame pacing includes the 60 FPS limit. GPU times and aggregate batch counts were unavailable and appear as zeros in the raw files. These short runs cannot establish sustained standalone performance or thermal stability on macOS or Windows.
