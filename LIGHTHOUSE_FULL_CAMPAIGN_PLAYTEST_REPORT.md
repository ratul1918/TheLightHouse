# Campaign playtest · recorded route

[Uninterrupted 1080p session](LIGHTHOUSE_PHASE13EF_GALLERY/Journey.mp4) · [Input and outcomes](LIGHTHOUSE_PHASE13EF_GALLERY/input-extract.txt) · [Film cue sheet](LIGHTHOUSE_PHASE13EF_GALLERY/events.tsv) · [Scene timing](LIGHTHOUSE_PHASE13EF_GALLERY/pacing.tsv)

**Outcome.** Main menu → Play Offline → New Game → Story → ferry → five acts → boat → final ledger → credits → Main Menu. The session recorded 33 distinct canonical callbacks. The player maintained charge before the optional Act III courtyard warning. The film includes two deaths and both menu retries. No save installation, objective injection or chapter selection was used for this run.

## Reading the recording

The driver sent keyboard, mouse and UI inputs in an isolated Unity Editor project. It used scene knowledge for path planning, aiming, puzzle solving and choosing when to hide. This is repeatable automated play. It cannot assess player confusion. The camera rendered to a 1920 × 1080 target including the player interface. The batch window itself reported 640 × 480. Every fourth simulation frame at 24 Hz was recorded as a silent frame. There were 6,448 decoded video frames at 6 fps, lasting 1,074.67 seconds. The measured simulation ran 1,074.63 seconds in 634.3 seconds of wall time. Neither the capture rate nor the simulation clock measures rendering throughput.

## Time by scene

| Scene | Seconds sampled | Free input | Device open | Other |
|---|---:|---:|---:|---:|
| [I · Crossing](LIGHTHOUSE_PHASE13EF_GALLERY/Act1-Crossing.mp4) | 182.08 | 103.75 | 24.92 | 53.42 |
| [II · Knocks](LIGHTHOUSE_PHASE13EF_GALLERY/Act2-Knocks.mp4) | 173.12 | 117.54 | 20.00 | 35.58 |
| [III · Generator](LIGHTHOUSE_PHASE13EF_GALLERY/Act3-Generator.mp4) | 219.58 | 123.17 | 76.75 | 19.67 |
| [IV · Recognition](LIGHTHOUSE_PHASE13EF_GALLERY/Act4-Recognition.mp4) | 188.96 | 133.21 | 34.00 | 21.75 |
| [V · Farewell](LIGHTHOUSE_PHASE13EF_GALLERY/Act5-LastLight.mp4) | 277.88 | 90.67 | 133.38 | 53.83 |

Menu sampling added 30.83 seconds. The sampler flushed complete blocks of 60 frames, so the final partial block is absent. Device time takes precedence over movement. Other time includes dialogue, loading, incapacitation and cinematics. It cannot isolate every cutscene. The first ferry-to-dock callbacks were 48.83 seconds apart. Game result times use the device clock and may differ from recorded time.

## What the route exposed

- **Service loop.** Circuit success at 02:09 and transfer start at 03:13 bracket a roughly 64-second supply trip. The new leg to the front door keeps the departure route distinct from the shed. The physical ignition still follows transfer.
- **Night.** About 70 seconds elapsed between Act II entry and the reserve trigger. The automation waited instead of surveying cover. Manual evaluation should use that interval to prepare the west gate and check whether the locker is discoverable.
- **Storm.** The first recorded session lost three exposed approaches to the same spiral. [Failed approaches](LIGHTHOUSE_PHASE13EF_GALLERY/Storm-retries.mp4) are retained separately. In the completed run the first stealth descent ended in a catch at 428.08 s. The next reached the starter and earned its result at 493.67 s. A catch at 502.79 s led to another normal Retry. The first effective crank followed at 508.5 s. Retrying never repeated the starter reward. The repeated spiral travel is the largest avoidable detour. A continuous descent is visible in the input trace. Exact pursuit duration was not instrumented independently of search and investigation.
- **Investigation.** The signal, reel, ledger and physical room key precede the family photograph. A4-B05 was recorded before A4-B06. The automation reads far faster than a player. Check the pause after recognition with a human.
- **Dawn.** At 13:42 the yard activated 14 figures. At 15:28 the light held, at 15:36 Crane intervened, and at 16:21 dawn released the player. The dock approach triggered the farewell. The final ledger committed at 17:43. The return button reached the menu.

The roughly 18-minute solved path does not establish a 105–145 minute first play. Backtracking, confusion and stealth choices require observation of new players. Do not infer a two-hour game from this capture.
