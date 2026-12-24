# The LightHouse · Survival gameplay review

**Editor evidence for review.** Owner play and visual sign-off remain open. See the [pre-change audit](LIGHTHOUSE_ADVANCED_ENCOUNTER_AUDIT.md) and [case matrix](LIGHTHOUSE_FINAL_GAMEPLAY_QA_MATRIX.md).

## What changed

* **Crane.** Patrol now checks complete paths before accepting a route. Failed routing used to publish Patrol and immediately re-enter Climb. Search, confirmed sight, physical inspection and committed strikes take priority over repeated sounds. A sound supplies a location for investigation. Losing sight leaves a last-known point. A failed search releases the route. The existing navigation agent and door interactions retain ownership of travel.
* **Distance and defence.** Crane stops farther from the camera and turns into the strike. Contact still depends on distance, direction and obstruction at impact. Holding guard drains 7 stamina per second. The first 230 ms of a fresh guard cost 7 on impact instead of 15. A spent guard requires release. The existing health, stagger and counter paths still own damage. Crane cannot be killed.
* **Cabinets.** Hinged world-space slats replace the painted screen mask. The existing cabinet owns collision. Holding breath also costs stamina. A witness can check the hiding place even if Daniel stops breathing. A forced exit leaves time to move before the next strike. The interior leaves animate, but the original move to the hiding anchor remains, so entry can still feel abrupt.
* **Live devices.** A close, sight-confirmed approach gives a relative warning. Escape hands control back through the existing device session. The reserve lock starts local attempt timing on first manipulation. Solving the combination still requires operating the shackle. Campaign rewards and ranked time have separate owners.
* **Presentation.** Pursuit advice sits with acoustic feedback and leaves the current destination intact. The gallery grip targets individual rungs, with reach limited through a virtual elbow. This positions pre-posed meshes and does not solve individual fingertips or cloth. The finale removes the detached shore inset. The existing surveyed shoreline routes, beacon rules and Thomas's farewell remain in place.
* **Rendering.** The Mac additional-light shadow atlas increased from 1024 to 4096 to fit the existing shadow tiers. This can increase memory use. No quality preset was lowered.

## Method

Unity 6000.6.6f1 on macOS, isolated project copy and guest profiles. The Editor driver sends keyboard and mouse inputs, uses scene knowledge for destinations and timing, and reads runtime events. It knows puzzle solutions and can time breath to an inspection. This tests the controls and consequences but cannot establish whether a new player will discover them. A Continue probe imports an earned guest checkpoint into the test profile. This differs from pressing Retry in the death menu.

The [earlier recordings](LIGHTHOUSE_PLAYER_REVIEW/Encounters/) are comparison material only. [Current captures and time indexes](LIGHTHOUSE_PLAYER_REVIEW/Survival/) use a fixed 30 Hz simulation and 1280 × 720 video with the Unity mixer. Recording time is distinct from wall time and from story timers. A missing camera frame during loading holds the preceding image. No online services were required for the guest runs. Live networking, server rankings and cloud isolation were outside this validation.

## Recorded evidence

[Full campaign](LIGHTHOUSE_PLAYER_REVIEW/Survival/final.mp4) · [input, state and transaction timeline](LIGHTHOUSE_PLAYER_REVIEW/Survival/final.txt) · [shoreline data](LIGHTHOUSE_PLAYER_REVIEW/Survival/Final-Drowned-tracks.csv)

Seed 29, New Game, optional axe, generator first. All 34 distinct beats, no death or Retry. The 24,147-frame H.264 stream decoded without error. Video 804.900 s, AAC 804.896 s. The difference is under one frame. This checks duration, not perceptual synchronization.

| Chapter | Start in video | Observation |
|---|---|---|
| I | 00:23.60 | Circuit Runner 02:20.10, Fuel Flow 02:30.53. One committed reward each. |
| II | 02:42.03 | Mechanical Labyrinth 03:27.40, 2.801 s measured. Generator locker 03:38.43, hiding complete 04:20.20. |
| III | 04:23.80 | Gear Factory 05:33.97. Power Rush partial 06:04.20, first-person control 06:04.53, restart 06:05.23. Storm cleared 06:48.33. Healthy-light time belongs to the storm, with no duplicate item payout. |
| IV | 06:58.50 | Signal Escape 08:03.27, Lost Memories 08:24.60. Photograph at 09:14, recognition at 09:24, control restored 09:28.07. |
| V | 09:45.03 | Flood 10:14, intervention 11:18.37, dawn 11:51.93, shoreline dialogue around 12:35, farewell complete 12:58.80, final ledger 13:14.73, menu 13:19.80. |

### Failure comparisons, recorded before the final cancel fix

* In [the failed hide](LIGHTHOUSE_PLAYER_REVIEW/Survival/voyage.mp4) at 03:34.23 Crane checked the cabinet. Daniel was caught at 03:49.33. Compare with 03:38–04:21 in the full run. The tester timed R to the breath interval in the successful run. The failed run left the tester on the Retry screen. The knock sequence still fired after death. No additional committed beat appeared in the corresponding save traces.
* In [the interrupted test](LIGHTHOUSE_PLAYER_REVIEW/Survival/watch.mp4) at 03:30.53 a single Escape closed Power Rush and opened Pause. The frozen simulation required terminating that isolated run. Removed the second Escape listener. PauseMenu routes cancellation through DevicePopup and a same-frame close marker prevents a simultaneous release from falling through to Pause. Compare 06:00–06:10 in the full run. The post-Retry validation now checks the next frame's time scale.
* The [old storm](LIGHTHOUSE_PLAYER_REVIEW/Encounters/storm.mp4) repeated Climb four times inside a second near 02:40. The new generator route logged one Act III climb at 05:06.53. This run also shows that Crane can leave the gallery before sustained cranking. The storm is not a guaranteed attack.
* From frame 17,552 onward all 14 tracked actors rose from −2.96 m, reached land and returned below −2.9 m. Largest adjacent position step 0.069 m. Closest pair with both roots above −1.6 m was 1.046 m. These are root samples. Daniel faces the dynamo during much of the siege and takes the stairs during retreat. The recording does not show every foot, protection gesture or waterline. An observer review is still required.

## Editor timing and second campaign

[Seed 29 timing data](LIGHTHOUSE_PLAYER_REVIEW/Survival/profile29-timings.tsv) · [second campaign log](LIGHTHOUSE_PLAYER_REVIEW/Survival/profile29.txt) · [aborted seed 73 timings](LIGHTHOUSE_PLAYER_REVIEW/Survival/profile73-timings.tsv)

Before the final tower acoustics correction, the second complete New Game took the direct dynamo route. The credits returned to the main menu with no deaths and 32 beats. A3-B05 requires trying the flooded generator. A3-B08 requires enough Drowned to reach courtyard path ends. Neither occurred in the direct run. Both occurred in the recorded run. A third New Game without the axe, seed 73, stopped after a witnessed ejection in Act II. Its samples are excluded below.

Mac quality, Metal, 60 FPS cap, batch Editor. Camera render textures alternated every 185 frames between 1280 × 720 and 1920 × 1080, with width confirmed at camera render completion. These are rendered camera workloads, not two full native-window sessions. The host surface reported 640 × 480. The driver advances the simulation by 1/30 second per frame, so elapsed real time differs from gameplay time. Frame intervals use the real-time clock, with the first few frames after a switch excluded. No continuous video encoding in this profile. Occasional checkpoint screenshots, input simulation, logging and the Editor can all add cost. Menus and opaque chapter loading are excluded. A dash means no device samples. FPS is reciprocal mean frame time. The 1% low uses reciprocal mean of the slowest 1%. Memory is peak Unity allocated memory, not process RSS. GC counts generation-zero collections.

| Act | Width | Frames | FPS | 1% low | Median ms | P95 | P99 | Max | Alloc MiB | GC | Device P95 ms |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Act1 | 1280 | 1980 | 59.6 | 32.7 | 16.67 | 17.23 | 21.69 | 78.00 | 621 | 2 | 17.18 |
| Act1 | 1920 | 1924 | 59.0 | 23.6 | 16.69 | 19.82 | 23.15 | 209.00 | 621 | 2 | 17.29 |
| Act2 | 1280 | 1440 | 59.2 | 27.3 | 16.70 | 18.36 | 22.92 | 92.54 | 613 | 2 | 19.33 |
| Act2 | 1920 | 1439 | 56.6 | 29.4 | 16.82 | 25.45 | 30.76 | 55.77 | 613 | 1 | 18.29 |
| Act3 | 1280 | 1029 | 60.0 | 56.9 | 16.67 | 17.14 | 17.25 | 19.11 | 615 | 1 | 17.15 |
| Act3 | 1920 | 900 | 59.7 | 36.5 | 16.68 | 17.18 | 18.21 | 55.50 | 615 | 1 | 17.18 |
| Act4 | 1280 | 2478 | 59.2 | 23.8 | 16.66 | 17.57 | 22.56 | 277.58 | 617 | 1 | 21.88 |
| Act4 | 1920 | 2340 | 59.7 | 39.4 | 16.68 | 17.25 | 22.55 | 32.74 | 618 | 3 | 17.06 |
| Act5 | 1280 | 3240 | 59.5 | 32.9 | 16.68 | 17.30 | 23.74 | 100.70 | 622 | 4 | 17.45 |
| Act5 | 1920 | 3066 | 59.2 | 32.2 | 16.69 | 17.55 | 23.38 | 130.31 | 622 | 1 | 17.22 |

**Sustained 60 FPS remains unverified.** Of 19,836 frames, 33 exceeded 33 ms. None recorded a generation-zero collection on that sample. Main-thread recorder means for Acts I–V were 16.85, 17.27, 16.70, 16.82 and 16.84 ms including waits. Only 618 GPU samples were nonzero. No reliable aggregate GPU budget or thermal measurement is available.

Act I frame 2215 on the dock approach combined 209 ms wall time with 6,578 draw calls. Act IV frame 10981 during stair traversal took 278 ms at only 748 draw calls, 276 ms main thread and 22.6 ms GPU. Act V frame 21650 reached 130 ms at 5,192 calls. Draw count alone cannot explain these stalls. A CPU timeline with asset loading and render-submit markers is needed before attributing the worst pause. The prior storm emitted 64 additional shadow resolution warnings. Both complete campaign logs had zero. The atlas change does not establish an FPS improvement.

## Visual review still required

Sampled frames show two-hand defence, the slatted view, alternating climbing hands, the family photograph and the shoreline farewell. The axe crosses the chapter text near 06:54 in the recording. The capture utility remaps overlay canvases to the camera and the normal loading canvas logged ScreenSpaceOverlay at order 250. The batch screenshot request produced no ordinary Game view image, so whether this occurs outside capture remains unresolved. Verify sleeve clearance at the top rung, weapon and wrist overlap, low-light visibility, foot planting and coat deformation in motion. No replacement models, new audio, standalone build, commit or remote change.

## Final tower revision and evidence provenance

The [earlier complete run](LIGHTHOUSE_PLAYER_REVIEW/Survival/passage.mp4) and five-act timing table above predate the last change to tower acoustics. The linked **final.mp4** at the top of this report was recorded afterward from New Game to the main menu. Act III now distinguishes the actual gallery approach at 25.1 m from intermediate stair landings. The crank transmits sound vertically through the structure. The same masked event, existing hearing curve, spatial target and complete-path check still apply. A loud crank can draw Crane upstairs without continuously tracking a player who left it. See the [audit](LIGHTHOUSE_ADVANCED_ENCOUNTER_AUDIT.md) for the two same-seed approaches.

The [current pursuit escape](LIGHTHOUSE_PLAYER_REVIEW/Survival/withdraw.mp4) and [blocked attempt](LIGHTHOUSE_PLAYER_REVIEW/Survival/gate.mp4) use seed 101. The [guard exhaustion](LIGHTHOUSE_PLAYER_REVIEW/Survival/tired.mp4) and [darkness loss](LIGHTHOUSE_PLAYER_REVIEW/Survival/dark.mp4) were also recorded after the change. The earlier guard-counter and ordinary ladder recordings are comparative probes before the acoustic adjustment. No older footage was inserted into the final campaign.

### Current Act III retest

The first two rows use [periodic tester screenshots](LIGHTHOUSE_PLAYER_REVIEW/Survival/profileStorm-timings.tsv). The last two use the [same Continue route without those calls](LIGHTHOUSE_PLAYER_REVIEW/Survival/profileStormClean-timings.tsv). Neither run recorded continuous video. Both completed the storm. The first run's worst interval included a 290.7 ms main-thread sample with 504 draw calls and no overlapping generation-zero collection. The repeat reduced frames over 33 ms from 13 to four. Editor state and caches also vary, so this does not prove the screenshots caused the worst spike.

| Act | Width | Frames | FPS | 1% low | Median ms | P95 | P99 | Max | Alloc MiB | GC | Device P95 ms |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Act3 | 1280 | 980 | 57.6 | 12.3 | 16.70 | 21.14 | 25.34 | 289.53 | 586 | 0 | 21.42 |
| Act3 | 1920 | 900 | 56.7 | 11.6 | 16.77 | 22.83 | 30.29 | 198.99 | 591 | 2 | 22.79 |
| Act3 | 1280 | 986 | 59.8 | 37.7 | 16.66 | 17.48 | 21.29 | 42.83 | 572 | 1 | 17.48 |
| Act3 | 1920 | 900 | 59.8 | 38.8 | 16.67 | 17.36 | 20.19 | 35.26 | 580 | 1 | 17.33 |

## Recovery result

The [live interruption video](LIGHTHOUSE_PLAYER_REVIEW/Survival/impact.mp4) shows a rear warning, forced release at 01:14.30, first damage at 01:14.87, death, normal Retry, 100 HP after loading and successful progression to Act IV. The tester intentionally stood still after the warning. The warning can overlap the existing release advice. Visibility of a rear strike is limited in first person. See the [test matrix](LIGHTHOUSE_FINAL_GAMEPLAY_QA_MATRIX.md) for remaining cases. Human review and sustained performance acceptance are open.
