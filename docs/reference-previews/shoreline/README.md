# Waterline and pier review

[Compare 16 views](index.html) with the slider or the side-by-side control. Each pair has a 720p and 1080p capture. The baseline includes the previous rock and pine work.

| Camera | Before | After |
|---|---|---|
| Pier looking across the cove | [Original](before/cove-1280x720.jpg) | [Revised](after/cove-1280x720.jpg) |
| Approach from shore | [Original](before/return-1280x720.jpg) | [Revised](after/return-1280x720.jpg) |
| West beach | [Original](before/beach-1280x720.jpg) | [Revised](after/beach-1280x720.jpg) |
| Water-level view of piles | [Original](before/piles-1280x720.jpg) | [Revised](after/piles-1280x720.jpg) |
| Act 3 storm | [Original](before/storm-bay-1280x720.jpg) | [Revised](after/storm-bay-1280x720.jpg) |
| Act 5 dawn | [Original](before/16-dawn-1280x720.jpg) | [Revised](after/16-dawn-1280x720.jpg) |

The Play Mode captures use the game camera without the HUD. The [camera poses](camera-poses.txt), 65° field of view, time of day, wetness and quality preset match within each pair. Waves, rain and other moving elements can be at different points in their animation. Daylight comparisons use Act 1. Some cameras are offshore or elevated for inspection.

## Visual changes

- **Shore.** The existing cove batch now includes clusters of fitted shingle and small packing stones at the landing. A band of damp sand and gravel follows ground height. The original 38 rock anchors, headland trees and island collision mesh remain intact.
- **Water.** The outer ocean keeps its 500 m span. Concentrating the 64 × 64 grid near the island reduces local spacing from 7.81 m to 2.08 m. A 512² single-channel elevation field and a 256² tile with wave slopes and foam noise add about 0.35 MB. The material combines those with scene depth and existing weather to break up foam, soften contact around rocks and damp swell at the berth. The menu stays on the original sea variant. The courtyard flood and farewell mask retain their own controls.
- **Dock.** Ten piles extend below the seabed. Three stringers finish inside the deck ends. The diagonal landing has ten fitted boards, two support beams, blocking and a buried end sill. Four loose planks crossing the deck now render as ties below it. Two nearby planks follow the beach slope. The road mesh folds down toward the bank. Original walking and collision surfaces remain in place, so individual pebbles and timber edges have no new physics.
- **Scope.** Each act changes 23 visual mesh references and one sea material slot. No object positions, lights, navigation, colliders, interaction triggers or gameplay code changed. The affected mesh instances total 18,704 triangles per act, up from 12,260. The previous tree and rock work saved 9,338 triangles per act, leaving the combined work 2,894 triangles below the earlier total. There are no new renderers or camera passes.

## Performance

Unity 6000.6.6f1 on an 8 GB M3 MacBook Air, Metal, Mac preset, 1280 × 720 camera target. Each Editor sample used 60 warm-up frames and 180 measured frames. [Frame summary](performance.csv) includes CPU time with frame pacing, draws, SetPass counts and memory snapshots. The raw CSVs are linked below.

| Sample | Mean FPS | P95 ms | P99 ms | 1% low FPS | Texture MB |
|---|---:|---:|---:|---:|---:|
| [Dock before](before/dock.csv) | 60.00 | 16.80 | 17.04 | 56.49 | 95.43 |
| [Dock after](after/dock.csv) | 60.00 | 16.73 | 16.78 | 59.59 | 95.78 |
| [Storm before](before/storm.csv) | 60.00 | 16.85 | 16.93 | 53.15 | 104.00 |
| [Storm after](after/storm.csv) | 60.00 | 16.91 | 17.96 | 53.75 | 104.35 |

Storm P99 increased by 1.03 ms. The storm texture snapshot left 0.65 MB below the 105 MB cap. Draw counts increased by about nine at the dock and three in the storm. The 1% low uses the two slowest intervals. GPU times and total batch counters were unavailable and read as zero in the raw captures. These short, capped tests cannot establish sustained 16.67 ms frame pacing or thermal performance on macOS and Windows.

## Verification

[Unity check excerpts](validation.txt) and [exterior route probes](routes.md) cover the five acts. The scripted campaign includes all 34 beats, 29 objectives, six transitions, Retry and the ending. Movement and AI passed 51/51. Play Mode covered the dock arrival, storm, fourteen-Drowned finale, sunrise and morning boat. Unity logged the same Editor SearchDatabase startup exception in both Play Mode comparisons. The fixtures completed.

A separate headless run passed all 77 Crane and Continue assertions, including the kneeling pose on the dock, the sinking position, clearing the local water mask and five Main Menu reloads. A full scene regeneration in an isolated copy reproduced the 15 new shoreline assets byte for byte. The waterline checks passed again in every regenerated act.

The final environment pass bakes the shared waterline assets from Act 1 and reuses them for Acts 2–5. The checks are available under **TheLightHouse → QA → Check Island Surface Assignments**. The Island Arrival Settings asset exposes near-water grid extent, shingle density, landing board count and pile embed depth. Rebuild the shared assets after changing the coast, moving the dock or changing those settings.
