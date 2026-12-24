# The LightHouse • targeted correction review

**Editor playback verified. Visual acceptance and release performance remain open.** No standalone build, scene edits, commit, push or merge. Tests ran on a separate copy using dedicated offline profiles, with game audio routed to capture or silenced. The working project retains its original assets.

[Previous campaign](LIGHTHOUSE_PLAYER_REVIEW/Survival/final.mp4) · [Latest chaptered campaign](LIGHTHOUSE_PLAYER_REVIEW/Corrections/final.mp4) · [Input timeline](LIGHTHOUSE_PLAYER_REVIEW/Corrections/final.txt) · [Beat index](LIGHTHOUSE_PLAYER_REVIEW/Corrections/beats.csv) · [Checks](LIGHTHOUSE_PLAYER_REVIEW/Corrections/checks.txt)

The final New Game used the same revision across all five acts. The Editor driver used scene knowledge, seeded enemy routing and simulated keyboard and mouse input. This is automated play. The video is a 1280 × 720 capture at 30 FPS with 44.1 kHz stereo game audio. It runs 13 min 27 s, including the menu and credits. The recorder repeats the last frame if no camera exists during a load. The simulation clock is independent of elapsed recording time. No owner approval or real-time audio listening test is implied.

|Act|Video start|Result|
|---|---:|---|
|I|00:26|Ferry, door, meal, radio, can, panel, pour and physical ignition|
|II|02:42|Footprints, reserve store, hiding and shallows without axe pickup|
|III|04:24|Optional generator attempt, pursuit, dynamo and storm completion|
|IV|06:57|Signal, recording, ledger, room key, recognition and final entry|
|V|09:47|Flood, hold, diversion, dawn, dock, farewell, ferry, ledger and credits|

All 34 beat IDs fired in the full run with zero deaths and retries. The credits button returned to the main menu. The Editor movement suite passed 60/60. The story checks covered 34 beats, 6 transitions and 29 objectives. Save hardening, audio contract and bad-input checks are in the evidence log.

## Changes and remaining risks

- [Weapon retirement and pursuit](LIGHTHOUSE_AXE_REMOVAL_REPORT.md). The close shove, longer approach warning and locker exit grace preserve the existing health authority. The full run hid successfully. A separate no-breath-hold test exited at 100 HP and took its first hit 2.40 s later, leaving 85 HP. [Exposure timeline](LIGHTHOUSE_PLAYER_REVIEW/Corrections/exposure.txt).
- [Drowned assets and route evidence](LIGHTHOUSE_DROWNED_INTEGRATION_REPORT.md). The same manager, observation gates, shoreline paths and command ownership remain. There is no independently verified Drowned melee hit and recovery clip.
- [Recognition](LIGHTHOUSE_ACT4_PROTECTION_REPORT.md). The dock memory now shows a defensive turn, step, arm motion and retreat. Supernatural interception in live play remains open.
- `Cinematics/CourtyardIntervention.cs` now favours a two-person composition when a nearby figure is visible to Crane. [Act V diversion](LIGHTHOUSE_PLAYER_REVIEW/Corrections/Intervention.mp4) shows the existing lure from the dynamo. The upper view can still lose the Drowned behind structures. It remains a secondary camera. [Shoreline farewell](LIGHTHOUSE_PLAYER_REVIEW/Corrections/Farewell.mp4) preserves the original speech and sea entry. Fine lip sync and every footfall remain for owner review.
- `Player/GalleryEscape.cs`, `Resources/WallShoe.obj` and `tools/shallows/anchor.sculta` add two beveled wall shoes to the base. The rail axis is 7.18 m from centre against a 6.50 m base radius. Each 1.68 m shoe overlaps both rail and stone. No landing, collision floor or save coordinate moved. Two anchors were counted after Continue. [Descent](LIGHTHOUSE_PLAYER_REVIEW/Corrections/GalleryToCourt.mp4). Side elevation, individual finger contact and upward traversal remain unchecked.
- Existing locker geometry, objective sequencing, navigation and photograph finger poses were retained. The tests do not certify that all transitions, prompt changes, body intersections or AI state oscillations are gone.

## Mini-games and equipment

[Actual device lifecycle counts](LIGHTHOUSE_PLAYER_REVIEW/Corrections/devices.csv). Circuit Runner and Fuel Flow at the lantern, Mechanical Labyrinth at the reserve store, Gear Factory at the diesel starter, Signal Escape at the radio and Lost Memories at the hidden recorder each logged one completion and one reward commit. Power Rush on the gallery dynamo logged three starts, one partial and two watch closures. It updates charge during use. It has no separate inventory reward.

The exposed concern is Gear Factory. The machine already has a lean-to, a rear panel and a nearby partition, but the test approached it from the courtyard. The named generator room trigger overlaps stairs and furnishings. No station was relocated. The longer warning and cancellation path reduce risk without creating an immunity zone. The player can still engage the starter outside cover. This is a remaining placement issue. Partial puzzle restoration after every type of interruption remains unverified.

## Performance

Separate Unity 6000.6.6f1 Editor run on Apple M3 Metal. The probe alternated 720p and 1080p render targets about every 185 frames, excluded warm-up frames after each switch and counted confirmed renders. Input ran with a fixed 1/30 s simulation step. FPS is reciprocal mean wall time. The 1% low uses the slowest 1% of frames. Allocated memory is Unity-reported MiB. GC counts collections. Device P95 covers open mini-games. [Raw frames](LIGHTHOUSE_PLAYER_REVIEW/Corrections/editor-frames.tsv) record act, frame, rendered width, elapsed ms, main thread ms, GPU ms, draw calls, allocated MiB, collections and device flag. GPU samples were inconsistent.

| Act | Width | Frames | FPS | 1% low | Median ms | P95 | P99 | Max | Alloc MiB | GC | Device P95 ms |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Act1 | 1280 | 1980 | 59.9 | 45.4 | 16.66 | 17.01 | 17.26 | 41.44 | 621 | 3 | 17.02 |
| Act1 | 1920 | 1924 | 58.9 | 20.2 | 16.68 | 17.02 | 20.73 | 196.31 | 621 | 1 | 17.02 |
| Act2 | 1280 | 1440 | 58.5 | 27.5 | 16.71 | 20.37 | 26.13 | 106.01 | 630 | 2 | 18.32 |
| Act2 | 1920 | 1440 | 55.8 | 26.1 | 16.81 | 24.90 | 31.51 | 59.56 | 630 | 0 | 18.25 |
| Act3 | 1280 | 2229 | 59.6 | 36.8 | 16.68 | 21.42 | 23.17 | 52.87 | 634 | 3 | 19.93 |
| Act3 | 1920 | 2160 | 58.3 | 31.1 | 16.83 | 22.14 | 25.74 | 45.56 | 634 | 0 | 18.71 |
| Act4 | 1280 | 2520 | 60.0 | 44.2 | 16.68 | 17.48 | 21.90 | 27.28 | 633 | 2 | 18.13 |
| Act4 | 1920 | 2423 | 59.8 | 43.6 | 16.69 | 17.61 | 22.19 | 25.04 | 633 | 2 | 17.18 |
| Act5 | 1280 | 3240 | 59.8 | 40.0 | 16.67 | 17.41 | 21.93 | 37.85 | 638 | 3 | 18.03 |
| Act5 | 1920 | 3064 | 59.1 | 31.3 | 16.69 | 18.23 | 24.37 | 153.32 | 638 | 1 | 17.31 |

Sustained 60 FPS was missed. Act II at 1080p averaged 55.8 FPS with 24.90 ms P95. The longest sampled frame was 196.31 ms in Act I. Streaming, rendering and GC need a profiler trace before assigning specific causes. No quality settings were reduced. No Windows, standalone or thermal qualification was performed.

## Backend boundary

The existing Maven suite passed 24 tests, including authenticated socket sessions, concurrent account persistence and reconnection checks, using the test H2 configuration. The gameplay recordings used offline profiles. PostgreSQL restart, live Unity sign-in, a browser operator, two-client competition, leaderboard sync and cloud conflict recovery remain unverified in this pass. The Java and networking code was unchanged.

The Editor also logged a Quick Search index exception in UnityEditor.Search.SearchDatabase during startup. It did not interrupt the captured campaign.

## Adverse-case reruns

- [Act III loss and retry](LIGHTHOUSE_PLAYER_REVIEW/Corrections/impact.txt) recorded a Power Rush interruption, damage from 100 to 75, 50, 10 and 0, and the actual Retry button. The checkpoint returned Daniel beside the dynamo at 100 HP. The test restarted Power Rush and reached Act IV. It did not independently compare every partially placed puzzle piece.
- In the [first zero-charge test](LIGHTHOUSE_PLAYER_REVIEW/Corrections/dark.txt), Daniel survived the observation period at 100 HP and the watch never advanced. In a [second test facing back toward the tower](LIGHTHOUSE_PLAYER_REVIEW/Corrections/blackout.txt), nine figures reached doors. Health fell in 25-point steps roughly five seconds apart until capture. The finale requires door pressure as well as a dark lamp. These results do not prove a particular gaze angle alone caused the difference. The complete campaign demonstrated charging and holding the beacon. Recovery after taking blackout damage was not separately proven.
- The recording driver rendered game and UI frames to 1280 × 720 from the batch Editor. Its default game window reported 640 × 480. The separate performance driver measured confirmed camera render targets at the two requested widths. Neither test certifies standalone performance.
