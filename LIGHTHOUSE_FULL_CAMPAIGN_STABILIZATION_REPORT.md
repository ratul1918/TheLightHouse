# The LightHouse campaign stabilization

13–14 December 2026 · Main working tree · Unity 6000.6.6f1

## Acceptance and evidence

The first connected New Game reached the credits and returned to Main Menu across three editor launches. The first launch ended after three captures on the optional generator detour. The second stopped when a recorder UI assertion timed out. The third continued the same campaign, recovered the saved receiver state and finished. PostgreSQL recorded the final Act 5 checkpoint at revision 48. This sequence is evidence for recovery across launches.

| Evidence | What to check |
| --- | --- |
| [Input and events](docs/reference-previews/campaign-stabilization/input.txt) | Each run has its own header. Search for BEAT, OBJECTIVE, EARNED, STATE, HOLD and MINIGAME CAMPAIGN. A saved mission can lag the last live beat by design. |
| [Beat and objective ledger](docs/reference-previews/campaign-stabilization/beats.csv) | One row per authored story asset. Run numbers identify live emissions. A blank objective means no objective is authored. |
| [Backend receipts](docs/reference-previews/campaign-stabilization/server.txt) | Profile columns, database checkpoints, distinct event IDs, beat payloads and real request and virtual threads. Asynchronous insert order can differ from Unity playback order. |
| [Frame samples summarized by run](docs/reference-previews/campaign-stabilization/frames.csv) | Editor timing and Unity memory counters. |
| [Act 1 checkpoint tests](docs/qa/FIRST_LIGHT.md) | Earlier separate verification of partial pours and existing saves. |

### Test boundaries

A disposable project and separate save directory protected the working project and player saves. The Play Mode driver used Unity Input System keyboard and mouse events, event-system raycasts and pointer clicks, UI field entry, movement along planned paths, and interaction rays. It read gameplay state for assertions and timing. The intro was skipped through its button after setup. No inventory grants, direct story signals, scene jumps, teleports, clock acceleration or puzzle completion calls were used to progress. This tests the input path with automation. A person still needs to assess controller comfort, readability, animation, audio and visual polish at target resolution.

## Findings and corrections

| Finding | Cause and correction |
| --- | --- |
| A device or document could consume the objective banner’s entire visible interval. | HudRoot remembers blocked controls and refreshes the existing banner after cursor lock returns. It emits no extra story events. |
| A night watch marker suggested the emergency dynamo while the lamp still needed fuel. Other markers were missing or ambiguous. | IslandChart resolves the lamp, cover, specific logbook pickups, receiver, shelf, recorder, photograph, crank, courtyard and boat. HUD hints clarify locations and actions. |
| Gear Factory could leave a restart prompt and a physical failure without the optional beat in the saved snapshot. | Interactor explains the flooded generator. SaveSystem copies A3-B05 only if the live story already committed it. A stored failed restart still prevents a second award. |
| Two unrelated pages could open the cellar before the ordered clues. Early tuning could obscure the investigation. | The two-page gate remains. RecordedTransmitter checks the ordered investigation before reconstruction. ActFourGate, HiddenCellarRoom and RadioSignalTracker keep the missing clue actionable. The receiver receipt follows that same state. |
| A saved page could recharge the lamp again after Continue. | ReadingGrace now seeds its one-time set from the same page IDs restored to the journal. |
| Several physical interactions repeated an objective already published by the beat asset. | The recorder, ledger, photograph and diary ending defer to StoryDirector. Unlocking Crane’s room explicitly points to the photograph. |
| Run 5 showed the courtyard prompt immediately replaced by the Marguerite prompt. | Act 5 contains copies of Act 4 components. Scope investigation subscriptions and prompts to Act 4, prevent a new receiver challenge during the finale and restore earned evidence on the entry snapshot too. |
| Run 4 reached tape playback but exceeded the test driver's 16-second wait. | A solved splice still waits for the recorded line and queued dialogue. The test allows 45 seconds for the actual Stop prompt. The runtime evidence check remains mandatory. Run 5 reached it and confirmed the tape. |

No scene edits, new save schema, Java changes, asset replacement or survival threshold changes are part of this pass.

## Campaign walkthrough

| Act | Observed progression |
| --- | --- |
| 1 | Ferry, dock, entrance, hot meal, radio, auxiliary circuit, boat-shed fuel, transfer, separate ignition. Run 3 measured 65 L unlit with an empty can removed, a visible E prompt and input restored. A1-B06 occurred once and the next mission retained a lit 65 L tank. |
| 2 | Natural low fuel, shore observation, cellar door, shanty, final print, storage tag, incorrect code rejection, labyrinth and physical reserve pickup. Crane, the advancing figure, knocking and a fresh hiding interval led to A2-B07. |
| 3 | Generator failure, dynamo input, darkness advance, supernatural reveal, stair warning, pulse, lantern cabinet and A3-B09. The storm clock accumulates 90 healthy seconds. Its saved checkpoint restarts this counter. |
| 4 | Marguerite and leash pages, receiver, cellar, shelf, tape playback and Stop, harbor ledger, boat-shed key, locked quarters, photograph and final entry. Run 5 reread both clues after the entry checkpoint and skipped the already-earned radio transaction. |
| 5 | Run 5 counted fourteen active Drowned on flood and again at the protection beat. A5-B01 at 191.0 s, B02 at 301.2, B03 at 308.7, sunrise at 353.7, farewell at 394.5 and ledger closure at 410.4. The credits button returned to Main Menu at about 414 s. These are elapsed run times, including travel. |

## Reward rules

| Game | Authority and observed effect |
| --- | --- |
| Circuit Runner | A physical spare repairs the existing panel. A repaired circuit alone never lights the lamp. |
| Fuel Flow | Measured transfer changes the lamp and can. Closing the result leaves a separate ignition interaction. |
| Mechanical Labyrinth | The lock opens after the combination and maze. The reserve can enters inventory only through pickup. |
| Gear Factory | A restart attempt must leave the dead generator flooded. The crank remains mandatory. |
| Power Rush | Real strokes and assisted holds change charge and stamina. Escape after generating charge logs both the physical receipt and cancellation. They describe one session. |
| Signal Escape | Six scoring targets led to a saved receiver result. A later Continue retained it without completing the recorder. |
| Lost Memories | Four correctly placed pieces authorize playback. Run 4 cancelled with no evidence. Run 5 confirmed Stop and earned one recording before ledger access. |

## Repeat, interruption and recovery

The second New Game used another registered profile and the revised sources. Run 6 closed and reopened the circuit and fuel challenges before either solution. It reached the cellar. Its first padlock check waited for the wrong UI button. Run 7 continued A2-B02, closed the lock screen, rejected a wrong code, completed the labyrinth and collected the reserve. It survived the second connected storm defense. Both Signal Escape and Lost Memories were cancelled during play, reopened and completed once.

Crane caught Daniel during the photograph inspection. Retry restored A4-B03 with “Read the harbor ledger”. The driver retained a lost ledger flag and tried to take the key too soon. The key correctly refused. Run 8 continued the same save, reread the ledger, collected the key and finished Act 4. The courtyard objective remained visible in the event stream until the flood. The finale counter advanced from 0 to 1 with fourteen active figures. A5-B02 fired at 219.8 s, B03 at 227.3, B04 at 272.3, B05 at 313.1 and B06 at 329.0. Finish on Power Rush earned one receipt and restored movement. The credits button returned to Main Menu at 332.3 s.

The six state destinations were Dusk, Night, Storm, Finale, Dawn and Ending. Scene initialization and Continue also emit state changes from Intro. These are separate from advancing the story. The route through Main Menu, Acts 1–5 and Main Menu crossed all six scene boundaries. A doorway reminder can repeat “Get to the dock” without repeating the dawn beat.

### Standalone isolation

The first offline showcase test paused on the technical explanation because a test click used scaled time. It was terminated in the disposable project. Run 12 used real-time UI waits, opened the technical panel, restarted the first game and completed all seven games. It checked unchanged save data and disk contents, seven reward transactions and zero story beats or checkpoint events. An empty gear train stalled before a correct solution. Directional rhythm inputs earned 31.8% of beacon capacity in this run.

### Conditional beats

A3-B06 (stairs) and A3-B07 (pulse) occurred during ordinary storm defense. Run 13 continued the earned A3-B02 offline, cranked, looked away and let darkness bring the figures to their threshold for A3-B08. Run 15 reached the flooded generator through storage and the courtyard. Gear Factory committed A3-B05 and left the physical restart failed in the same A3-B02 snapshot. Daniel was caught on the return stairs. Conditional beats count toward combined coverage only. No successful campaign is required to intentionally allow the courtyard to fill.

## Academic stack and performance

Unity exercised the studio, offline menu, registration, logout, password sign-in, WebSocket connection, New Game, Atlantic jacket, Ochre sweater, Slate trousers, Oxblood boots, rotation, zoom and Story difficulty. Profiles 15 and 16 persisted indices 1, 4, 5, 3 and difficulty 0. Both reached A5-B06 at revision 48. The database also retained actual mini-game receipts. No authentication or socket responses were simulated. Other difficulty levels, a full invalid-password matrix and visual sleeve matching were not requalified here.

The Java 21 Spring Boot test suite passed 12 tests against PostgreSQL 16.15. The trace includes an HTTP worker committing the profile and a Java virtual thread sending PROFILE_SAVED. The Unity storm trace includes changing server sequences and intensities. One director timeout was logged around the transition out of the storm in run 4. The Act 4 socket was connected. A process split can leave an open backend run row, so use the save revision and client credits trace to verify these endings. The demo service can be started with `./scripts/keeper-demo.sh`, inspected with `./scripts/keeper-demo.sh records` and stopped with `./scripts/keeper-demo.sh stop`.

### Timing

Play Mode, Metal, Low, 640 × 480, 60 FPS cap. Excludes frames marked loading. Mean FPS uses total wall time. The low column is the reciprocal of the mean of the slowest 1% of frame durations. Memory is peak Unity allocation, separate from OS process memory.

| Segment | FPS | Median ms | P95 ms | P99 ms | 1% low FPS | Allocated MiB |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Run 6 arrival | 59.99 | 16.68 | 16.79 | 16.97 | 54.32 | 379.22 |
| Run 7 night | 60.00 | 16.69 | 16.82 | 17.03 | 52.78 | 385.79 |
| Run 7 storm | 58.72 | 16.67 | 16.91 | 17.34 | 18.18 | 399.11 |
| Run 8 investigation | 60.00 | 16.66 | 16.87 | 17.03 | 54.47 | 388.03 |
| Run 8 finale | 59.99 | 16.66 | 16.86 | 16.98 | 56.87 | 399.39 |

Run 7 recorded **1,695 ms and 514 ms** storm outliers outside the loading flag. Their reported main-thread times were 5.22 and 2.63 ms. The trace does not establish a cause. The unfocused editor lacked reliable GPU and draw counters. The CSV reports reserved memory and collection counts. It cannot establish GC pause duration, peak resident memory or thermal stability. Native 1280 × 720 Low and Medium performance acceptance remains open.
## Final coverage and remaining work

**34/34 beat IDs across traces, 29/29 authored objective strings, six state destinations.** Both campaigns covered the 30 required beats from New Game through credits with normal Continue checkpoints. Neither was an uninterrupted single process. Objective coverage means matching text was published. It does not prove every marker was visible at every resolution.

After earlier captures on the optional detour (runs 3, 14, 15 and 17), run 16 collected the optional equipment in the cellar and earned A3-B02 again. Runs 18 and 19 both continued that same snapshot with connected accounts. Each completed storage, lower stairs, Gear Factory, courtyard return, generator locker, upper stairs, dynamo, lantern cabinet, safe exit and upper landing. Both triggered A3-B05 through A3-B08 and ended alive with zero retries. Elapsed times were 143.1 and 142.9 seconds, with final separations of 15.19 and 15.30 m. PostgreSQL recorded the four conditional beats for each player. The save checks used byte copies of earned QA snapshots in an isolated save directory, without changing their inventory, position, flags or timers.

Run 20 continued the previously earned flooded restart and verified A3-B05, the dead generator and its attempted state. Run 21 loaded the earlier interrupted A1-B05 fixture with 12.79943 L in the unlit lamp and 52.20057 L remaining in the can, no active pour and no First Light beat. Run 7 recovered the Act 2 cellar. Run 4 recovered the storm. Run 8 recovered the recorded tape and ledger checkpoint. Run 22 continued the flooded courtyard. Extinguished light and the Drowned caused a real death. Retry restored A5-B01 and movement. In run 23 Crane caught Daniel in the cellar after the footprint and sound triggers. Retry restored A2-B02. The dedicated Retry checks log the button, scene reload and restored mission separately. Their summary retry counter only tracks the automatic campaign loop. Runs 3 and 7 exercised the actual Retry button in Acts 3 and 4. Act 1 was checked for interruption and Continue. No artificial Act 1 death was generated.

The database audit counted 37 campaign reward receipts for 37 distinct session IDs across the six campaign and pursuit test accounts. Repeated Power Rush sessions produced separate physical strokes. The two main profiles each had one receipt for Circuit Runner, Fuel Flow, Mechanical Labyrinth, Signal Escape and Lost Memories. The optional generator was exercised on separate pursuits. Standalone rewards stayed isolated.

### Release blockers

- Requalify an uninterrupted single-process New Game and a manual playthrough. The automated passes used Continue and the intro skip button. The editor search index emitted an import-time exception in the disposable copy. It did not prevent scene loads.
- Finish the exhaustive failure, retry, cancellation and legacy save matrix. The sample covers real checkpoints, an older partial pour and representative errors, not every permutation of every device and save version. Direct visual checks of all minimap markers, HUD fades and outfit colors remain open.
- Profile the storm outliers on the target players. Native Apple Silicon Metal, Windows DirectX 11, frame pacing, sustained memory and thermal testing remain release gates. No distribution package was produced.
