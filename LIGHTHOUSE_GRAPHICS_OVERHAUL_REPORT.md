# Rendering and presentation pass

[Visual gallery](Logs/ArtQA/index.html) · [Graphics audit](LIGHTHOUSE_COMPLETE_GRAPHICS_AUDIT.md) · [Checkpoint evidence](LIGHTHOUSE_CHECKPOINT_CORRECTNESS_REPORT.md) · [Acceptance scope](LIGHTHOUSE_FINAL_VISUAL_ACCEPTANCE_REPORT.md)

## Production changes

- HarrowGround uses the existing soil and habitat textures to break up dry patches, tie dampness to weather and soften distant normal detail. MaritimeLit adds masked variation on the curved tower, runoff and foundation staining. IslandLighting compresses the brightest lamp reflections. No new texture sets, colliders or terrain displacement.
- HarrowSea attenuates high-frequency chop at range, increases contact foam and introduces storm crest foam. HarrowSky blends headlands into the sea mist. BeaconSweep softens the lens hotspot while retaining the existing fuel and power controller.
- AtmosphereController derives sky, horizon and ground bounce from the existing time and weather presets. Warm reading lights and cooler utility lights distinguish the occupied rooms and recording space. ReferenceRain varies size, opacity, fall speed and gust direction under the existing emitter cap. StormWindow adds drifting, variable-width trails. CoastalWind uses cached grass and crown transforms, with range limits. IslandSurfaceBindings excludes moving crowns from static batching on regeneration. Existing static batches are skipped.
- CraneAnimation protects camera clearance using the animated head without moving the agent. CatchSequence adds collision-limited recoil and a less opaque impact wash. CinematicView eases existing transitions. ShallowsPresentation varies shoulder and chest load with each figure’s phase. No new triggers or enemies.
- DanielViewmodel smooths breathing across stamina changes, caps rotational lag and hides the hand layer under opaque devices. TorchViewmodel seats the intact posed assembly farther down and right. The shared Daniel prefab and script use the same new ready axis. Carry roll falls away during bracing. The original skins, grips, animations and combat inputs remain.
- Device results use the station name, a short eased opening and a subdued border. Instructions are larger. The HUD strengthens text edges, calls out the replacement cartridge, directs the fuel return and distinguishes physical ignition. The storm hint explains how to rest and find cover. The prior pass already separated circuit work, fuel, ignition and emergency service. This pass adds guidance within those steps. It does not add a new mission branch or increase the required time.
- SaveSystem rejects stale cloud callbacks. No changes to server protocols, ranked timers, game rewards, equipment ownership, damage, map geometry or AI pathfinding in this pass.

## Editor measurements

Repeated serial Metal Editor tests forced Camera.Render to a 1920 × 1080 render target using the Mac URP profile on both sides. Each checkpoint had 20 warm-up and 120 measured frames. The baseline restores the earlier rendering and equipment sources inside a disposable copy. It retains the current checkpoint harness. These are short render probes with a frame cap, excluding normal screen-space overlay presentation. They are not release benchmarks.

| View | FPS | 1% low | Median ms | P95 ms | P99 ms | Worst ms | Main thread median ms | Median draw counter | Peak allocated MiB |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Dock before | 59.87 | 44.22 | 16.69 | 21.54 | 22.02 | 23.21 | 16.69 | 5972 | 466.87 |
| Dock after | 60.00 | 45.68 | 16.68 | 16.75 | 21.75 | 22.04 | 16.70 | 5972 | 466.07 |
| Storm before | 60.00 | 46.08 | 16.68 | 16.86 | 19.93 | 23.47 | 16.69 | 634 | 468.00 |
| Storm after | 59.99 | 45.71 | 16.67 | 16.78 | 20.84 | 22.91 | 16.70 | 634 | 466.78 |

Storm P99 increased by 0.91 ms and the slowest 1% fell slightly. Both views still miss 16.67 ms on slow frames. The small sample, timer cap and variable Editor load preclude attributing the differences to a particular shader. Only 3–4 GPU samples per view were nonzero, too sparse for a GPU conclusion. Allocations are Unity profiler totals, not process footprint. Draw counts are the raw Editor counter and may include multiple passes. The high dock count deserves a Frame Debugger breakdown. Additional-light shadow atlas resolution warnings remain. Full GPU captures, shader timings, GC stalls, thermal soak, target Windows hardware and packaged macOS play remain open.

[Baseline rows](Logs/ArtQA/baseline1080.txt) · [Revised rows](Logs/ArtQA/updated1080.txt) · [Calculation](Logs/ArtQA/profile.py) · [Results](Logs/ArtQA/performance.txt)

The first concurrent Editor pass was discarded for comparison because shader compilation and other processes overlapped. In that run the updated dock and storm averaged 59.50 and 58.07 FPS respectively. In the serial results above the 1% low uses the mean duration of the two slowest frames. No quality tier was changed to meet a target.
