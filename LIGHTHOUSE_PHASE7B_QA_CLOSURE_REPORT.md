# The LightHouse — Phase 7B gameplay QA closure

Phase 7B used disposable Unity 6000.6.6f1 profiles and the existing campaign, bindings and content. A fresh New Game completed the five acts, final ledger, credits and normal return to Main Menu. Two continuous Unity runs subsequently passed the connected Act 3 pursuit and escape. Remaining acceptance covers complete motion review and the human playtest.

## Act 2 hiding and catch investigation

- **Attempt 1, Continue.** At simulation time 41.38 s, a sprint toward Crane produced a player noise event of 11.59 at a separation of 1.75 m. Daniel was at (3.77, 0.23, −1.51) and Crane was in Hunt at (4.93, 0.20, −0.20). The catch followed at 41.50 s. The earlier library wardrobe was a floor up, over 22 m by the measured interaction route. At the catch point the ground-floor generator locker was 3.84 m away in a straight line and 2.22 m by the shortest tested interaction approach. [Complete trace](docs/reference-previews/phase7b-closure/act2-hide-attempt-1.txt)
- **Attempt 2, Continue.** The west approach reached a valid generator-locker ray at (1.45, 0.23, −2.93), with Crane 4.8 m away along his Hunt path. The driver tried to aim at the shore figures and crouch before entering. Crane caught Daniel at 36.21 s of simulation, 1.15 s after the driver logged the valid ray. [Complete trace](docs/reference-previews/phase7b-closure/act2-hide-attempt-2.txt)
- **Attempt 3, Continue.** Immediate Interact entered the generator locker at 38.05 s under pursuit. Holding breath produced a 0.10-strength acoustic event. Normal input left the locker after Crane moved away. The subsequent search for a view of the shore restarted pursuit. At the catch Daniel was at (−0.20, 0.23, −11.63) and Crane was at (−0.18, 0.17, −10.85). [Complete trace](docs/reference-previews/phase7b-closure/act2-hide-attempt-3.txt)

The first two catches are explained by route choice, direction of sprint and time spent aiming after detection. The cellar coal bin and drain alcove had valid interaction rays immediately after the tracks. The observations establish an escape opportunity near the generator. First-time hiding fairness still needs human review.

Unity frame from the occupied generator locker

## Continuous fresh campaign

**Passed.** One clean offline New Game completed all five acts, closed the final ledger, displayed the credits and clicked back to Main Menu. The run took 789.4 seconds of wall time and 783.70 seconds of Unity simulation, with zero deaths and zero retries. It committed A2-B07 at 290.1 s, the ordinary A3-B04 darkness cue at 314.3 s, A3-B09 at 388.2 s, A4-B05 at 525.4 s, A5-B04 at 732.0 s and A5-B06 at 786.0 s. The uninterrupted run committed 32 beats. It bypassed the optional generator restart and courtyard-filling beats. All 34 passed the canonical story regression. The run used ordinary keyboard and mouse inputs and read navigation for planning. The farewell framing was verified separately through a complete dawn-to-title Continue on the corrected presentation. [Complete input trace](docs/reference-previews/phase7b-closure/complete-fresh-campaign-input.txt) · Fresh sunrise · Fresh ledger · Fresh credits

### Earlier attempts and checkpoint coverage

The clean offline profile opened the real Main Menu and used virtual keyboard and mouse. It completed all six Act 1 beats, all seven Act 2 beats and the first two Act 3 beats. After the low-fuel objective, Daniel reached a clear view of the Drowned before activating Crane, opened the reserve lock and took the can. A2-B06 committed at 265.7 seconds. A2-B07 committed at 293.0 seconds while Daniel stayed inside the generator locker through the end of the knock and the required quiet interval. The normal transition reached Act 3 at 296.0 seconds. The uninterrupted attempt ended with one catch and zero retries at 322.1 seconds of wall time and 309.35 seconds of elapsed simulation at the catch. Daniel had descended toward the flooded generator. He was at (2.44, 3.94, −2.73) when Crane reached him from (3.06, 3.75, −2.36). [Full input trace](docs/reference-previews/phase7b-closure/fresh-campaign-input.txt) · Shore sighting · Breath hold

A second clean New Game repeated the successful Act 2 hide, committed the authorized A3-B04 darkness cue through ordinary play, and completed A3-B09 at 389.0 seconds. It entered Act 4, read and closed both required pages, committed A4-B02 at 427.1 seconds and located the cellar signal by tuning the radio. The runner repeated the cellar-door interaction without advancing and was stopped after simulation time 530.9 seconds, with zero deaths and zero retries. A subsequent normal Continue opened the same cellar door from a clear stance, crossed the stairs and reached the tape and ledger. It then used the less obstructed boat-shed approach to retrieve the physical key. [Cellar retest](docs/reference-previews/phase7b-closure/act4-cellar-door-input.txt) · [Key and stair retest](docs/reference-previews/phase7b-closure/act4-key-stair-input.txt) · [Follow-up input trace](docs/reference-previews/phase7b-closure/fresh-followup-input.txt) · Act 3 dynamo · Act 4 radio

A later Continue from the real Act 4 recording checkpoint used the exterior shed approach, a quieter stair route and a second interaction stance at Crane's door. The key turned, the photograph committed A4-B05, and the diary committed A4-B06. The same checkpoint run completed Act 5's 75-second healthy-beacon hold and committed A5-B04 at 267.9 seconds. The early runner waited for a walking waypoint while the farewell held player control, so the attempt stopped at the trigger with zero deaths and zero retries. [Continue through Act 5 sunrise](docs/reference-previews/phase7b-closure/act4-through-act5-sunrise.txt) · Photograph · Authorized sunrise

The normal dawn Continue then reached A5-B05, boarded the ferry, opened the physical ledger and committed A5-B06 at 58.2 seconds. Its reader closed into the ending UI, so movement remained under cinematic control. A subsequent Continue from the completed save showed the credits and a real mouse click returned to Main Menu. After the framing correction, a separate normal Continue from the same dawn checkpoint completed farewell, ferry, ledger, credits and return to menu in a single 62.6-second run with zero deaths or retries. [Complete dawn rerun](docs/reference-previews/phase7b-closure/dawn-framing-physical-input.txt) [Dawn to ledger input](docs/reference-previews/phase7b-closure/act5-dawn-continue-input.txt) · [Credits return input](docs/reference-previews/phase7b-closure/act5-credits-return-input.txt) · Actual ledger · Actual credits

## Defensive combat and connected pursuit

The equipped axe guard was disconnected from Crane's campaign catch path. It now spends the existing guard stamina on frontal contact and triggers his existing short stagger before any catch event. A later unguarded contact can still catch Daniel. Cover and melee collision use the existing queries. The optional axe and the G shove binding remain supported. In the focused Play Mode fixture, walking input provoked Hunt and right mouse raised the guard. Frontal contact spent 15 stamina without consuming durability in both forms. Release and stagger recovery followed, and a later unguarded contact still caught Daniel. [Live guard trace](docs/reference-previews/phase7b-closure/live-crane-guard.txt)

The Act 3 Continue run isolated a separate P1. Before the fix, reaching a stair waypoint caught Daniel while he held the dynamo on the lantern deck. The actor was about 24 m below him. The climb now has to meet the existing contact distance before it can catch Daniel. The rerun shows Crane reaching the same lower landing and searching, then walking the remaining floors. On the lantern deck he eventually caught Daniel at roughly 0.79 m. The focused fixture first observes the lower stair approach while Daniel cranks, then stages positive contact on the lantern deck and asserts the catch separation. The focused fixture passed. [Targeted regression](docs/reference-previews/phase7b-closure/stair-contact-regression.txt) [Before the fix](docs/reference-previews/phase7b-closure/act3-continue-before-contact-fix.txt) · [After the fix](docs/reference-previews/phase7b-closure/act3-continue-after-contact-fix.txt)

A later normal Continue held the dynamo under live pursuit, entered the lantern-level cabinet at 78.85 seconds of simulation, and committed A3-B09 at 102.4 seconds of wall time. The existing 90-second healthy-beacon requirement completed with zero deaths on that checkpoint attempt. [Act 3 survival trace](docs/reference-previews/phase7b-closure/act3-through-act4-input.txt) · Lantern cabinet

A separate raw mouse diagnostic showed the left button staying pressed across multiple frames while the equipped axe never armed the attack. Tracking held state across gameplay updates now arms that input. Raw light and heavy attacks hit both forms during courtyard Hunt. Each spent one durability point and produced the expected stagger and recovery. Sprinting contributes to the stamina change in several traces, so they do not isolate the attack cost in every case. Normal heavy measured the full 35-stamina cost. The raw G shove also staggered both forms in Hunt, spending one durability point per hit. The follow-up used movement input to separate Daniel by more than 4 m from both forms during recovery. A staged solid panel intercepted a real light swing after Hunt began for each form. The swing spent stamina and preserved weapon durability because the actor was behind cover. Supernatural light pose · Supernatural heavy pose Normal light pose · Normal heavy pose · [Before and after input](docs/reference-previews/phase7b-closure/raw-axe-input.txt)

### Connected Act 3 pursuit retest

**Passed twice.** Both runs went through storage, the lower stairs, the failed generator restart, the courtyard and tower corridor, then climbed to the lantern room. Daniel blocked in the lower route, worked the dynamo, held his breath in the lantern cabinet and walked back down to the upper landing once Crane cleared the stairs. Both runs finished 15.30 m from Crane, with zero deaths and zero checkpoint retries. The Act 3 scene, baked NavMesh and tested pursuit scripts matched the working tree. [Passing Unity trace](docs/reference-previews/phase7b-closure/connected-pursuit-complete.txt) · [Repeat Unity trace](docs/reference-previews/phase7b-closure/connected-pursuit-repeat.txt)

| Checkpoint | First pass | Repeat |
| --- | ---: | ---: |
| Storage and lower stairs reached | 31.63 s | 31.67 s |
| Failed generator restart exercised | 46.89 s | 46.88 s |
| Tower corridor reached | 52.53 s | 50.41 s |
| Lantern room reached | 76.89 s | 75.34 s |
| Cabinet exited with movement restored | 125.57 s | 126.86 s |
| Upper landing reached, 15.30 m separation | 134.44 s | 135.73 s |
| Total wall time | 138.9 s | 139.9 s |

Route times are Unity simulation time. Both passing traces show Crane in Hunt and Search during the climb. In the lantern room, Crane passed the occupied cabinet while Daniel held his breath, then descended on Patrol. Crane came within 1.32 m of the cabinet in the first pass while the noise bus measured a 0.10-strength breath. The earlier lantern exit attempt below records a search on the lantern deck during hiding.

Cabinet in use · Controls restored at cabinet exit · Upper stairs after escape

#### Setup and earlier attempts

The retest used rendered Unity Play Mode, a normal Main Menu Continue and a checkpoint earned through ordinary Act 2 play. Daniel picked up the axe, completed the preceding beats and entered Act 3 before the save was copied into a disposable QA profile. This Act 3 checkpoint starts at the lantern room. Daniel descended on foot to reach the lower route. The driver read the NavMesh to plan its waypoints and drove the existing keyboard and mouse bindings. Crane used the same live actor, navigation and door handling throughout each attempt. [Axe pickup and checkpoint trace](docs/reference-previews/phase7b-closure/connected-pursuit-axe-first-attempt.txt)

Earlier attempts established real contact catches. The slow descent met Crane at a stair bend. Two faster approaches still put Daniel in his path at the base. After the axe pickup, the driver reached the flooded generator and blocked in the courtyard. One attempt ended at 52.52 seconds after Daniel lowered his guard in the courtyard. The shorter return reached the tower corridor and a valid ground-floor locker ray before another catch at 68.59 seconds on the approach to the first bend. The driver had released its guard while Crane was still in Hunt at 0.89 m. These failures led to changes in the driver’s route and guard timing. [First connected attempt](docs/reference-previews/phase7b-closure/connected-pursuit-input.txt) · [Route and defense iterations](docs/reference-previews/phase7b-closure/connected-pursuit-route-iterations.txt) · [Courtyard catch](docs/reference-previews/phase7b-closure/connected-pursuit-courtyard-catch.txt) · [Tower return catch](docs/reference-previews/phase7b-closure/connected-pursuit-tower-return-catch.txt)

The next run linked storage, the lower stairs, the keeper-house exit, the flooded generator, the courtyard, the tower corridor and the full stair climb. The flooded generator emitted a 10.00-strength noise event. A3-B05 committed at 48.7 seconds of wall time. The courtyard block reduced stamina from 99.6 to 85.0 and sent Crane into Retreat at 49.18 seconds of simulation. Crane re-entered Hunt during the climb, and Daniel reached the lantern at 76.59 seconds. Dynamo noise peaked at 20.00. Daniel occupied the lantern cabinet at about 102 seconds and held his breath while Crane searched on the deck. The bus recorded 0.10-strength breath events. Daniel left the cabinet with controls restored. The run had zero deaths and zero retries. The escape assertion still failed because the final position was too close to Crane. [Lantern exit attempt](docs/reference-previews/phase7b-closure/connected-pursuit-lantern-exit-attempt.txt) · Unity cabinet frame

On the quieter retest, Daniel timed his breath holds to the cabinet’s breath pulses while Crane passed the cabinet and descended. Crane was more than 26 m away and back on the ground floor at the end. The runner stayed inside because its exit gate required a return to Patrol. That gate timed out while Crane alternated between Investigation and Search downstairs. No catch occurred. [Quiet exit attempt](docs/reference-previews/phase7b-closure/connected-pursuit-quiet-exit-attempt.txt)

A repeat allowed the first audible breath in the cabinet and held subsequent breaths. Crane investigated and searched the room, then checked the occupied cabinet and caught Daniel at 123.39 seconds of simulation. That confirms a hiding risk during a close search. [Cabinet catch](docs/reference-previews/phase7b-closure/connected-pursuit-cabinet-catch.txt)

## LH7-004 and listener output

Unity identified 43 clipless triggered autoplay flags across Act 1 (5), Act 2 (7), Act 3 (9), Act 4 (11) and Act 5 (11). The authoring paths now serialize Play On Awake off for these sources. Full scene regeneration returned zero flagged sources and kept the Main Menu autoplay. The five production scene diffs contain those property changes. The scene regression checks the affected emitter owners.

Rendered Audio Production QA produced zero matching startup warnings and exercised fuse cues, generator failure and restart, tape transport and investigation voice, and pause and weather mix restoration. Captured float peaks were 0.146 for the morning ferry, 0.412 for storm and generator and 0.282 for the investigation tape. The fixture verified one active gameplay listener and non-clipping output. Additional rendered listener samples came from staged encounters. The reveal measured −30.2 LUFS at −17.6 dBTP, live crank pursuit −29.6 LUFS at −13.2 dBTP, the farewell −30.1 LUFS at −5.8 dBTP and the credits −35.8 LUFS at −19.4 dBTP. Subjective headphone and speaker evaluation is pending. [New recordings and measurements](docs/reference-previews/phase7b-closure/listener-excerpts.txt) · Reveal · Pursuit · Farewell · Credits · [Audit, regeneration and measurements](docs/reference-previews/phase7b-closure/audio-startup-and-routing.txt) · [Existing listener recordings](docs/reference-previews/phase7-qa/)

## Rendered hands and characters

Unity screenshots support checks of framing, grip placement and visible posture. Grip movement, sleeve clearance at motion extremes, locomotion and water contact require moving evidence or a manual pass. The comparison renders show both Crane forms at the same courtyard position, with visible wrists and coat hems. The kneel frame shows the folded knee and coat silhouette at the dock edge. The close tracking camera also goes beneath the water along with Crane, so that sink frame shows animation continuity at depth and leaves visible water intersection from Daniel's perspective unverified. Normal form · Supernatural form · Heavy stagger · Protective lure · Kneel · Sinking

On the normal shoreline approach, Daniel previously looked toward the water while Crane began the farewell off-screen. The sequence now places the same actor on a navigable shoreline point and centers Daniel's limited view on the kneel. The 73-assertion Crane retest passed, including the gameplay camera framing and restored ending checkpoints. The new normal-view image shows Crane in frame at dawn. The original line, authored sinking destination and skip timing still drive the sequence. Before framing · After framing · [Framing regression](docs/reference-previews/phase7b-closure/shoreline-framing-regression.txt)

The fresh ferry frame shows the Boatman seated with his hands near the controls. The railing and distance obscure precise seat and fingertip contact. The kneel frame also shows Drowned at several depths along the dock, with foot cadence and water crossing still open for motion review.

Earlier Phase 7 contact measurements remain the baseline for the 32 dynamo samples and staged fuel work. [First-person posture review](docs/qa/FIRST_PERSON_HAND_POSTURE.md) · [Prior dynamo contact trace](docs/reference-previews/phase7-qa/dynamo-contact.txt)

Fresh dawn ferry · Fresh dock handoff · Fresh first beacon · Staged sunrise · Staged departure · Staged ledger · Staged credits

## Regression and acceptance

[Unity regression results](docs/reference-previews/phase7b-closure/regressions.txt)

The first atmosphere run attached its thunder observer during a flash that had already started. The scripted test now waits for a fresh strike observed while the noise mask is inactive. The same travel-delay and mask assertions then passed in the complete 44-assertion retest.

| Requirement | Acceptance |
| --- | --- |
| Scene regeneration and LH7-004 | Passed. Five acts rebuilt, audited and loaded in rendered Play Mode with zero matching startup warnings. |
| All 34 canonical beats, 29 objectives and six transitions | Scripted regression passed. The fresh ending run committed 32 of the 34 canonical beats, leaving two optional Act 3 beats to the established regression. |
| Movement, AI, navigation and saves | Release harness passed all nine groups, including 51 movement and AI assertions, 25 interior routes and save hardening. |
| Staged atmosphere, Crane and defensive regression | Passed 44 atmosphere, 73 Crane and 34 staged defensive checks. Those defensive checks exercise existing actions in isolation. |
| Physical interactions and UI | Passed 13 physical scenarios, 75 pointer assertions, 35 gameplay/cinematic checks and 13 dedicated menu/display checks. The staged finale reached credits and returned to Main Menu. |
| Natural Act 2 hiding through A2-B07 | Passed. The uninterrupted route stayed in the generator locker through the knock, committed A2-B07 and reached Act 3. |
| One clean-profile run reaching the ledger, credits and Main Menu | Passed in 789.4 wall-clock seconds. Zero deaths and zero retries. |
| Raw light, heavy, block, shove, cover and escape during active pursuit in both forms | Frontal block and recovery passed in both forms. Raw light and heavy attacks passed on both forms during Hunt. Passed in focused Play Mode with staged starting positions. A real panel intercepted a raw light swing during Hunt in both forms. Ordinary movement reached a safe gap after shove in both forms. |
| Complete connected pursuit | Passed twice. Ordinary input linked the lower route, lantern cabinet and escape to the upper landing. Both runs ended 15.30 m from Crane, with zero deaths or retries. |
| First-person and character motion accepted | Open. Existing and new Unity images support the listed still-frame checks. |
| Human playtest and subjective listening | Pending. Use the checklist in Unity Play Mode. |

[Bug tracker](docs/qa/BUG_TRACKER.md) · [Campaign test matrix](docs/qa/FULL_CAMPAIGN_TEST_MATRIX.md) · [Human playtest checklist](docs/qa/MANUAL_PLAYTEST_CHECKLIST.md)

No P0 or P1 defect remains open in the updated tracker. The existing backend Maven suite passed all 10 tests on the H2 profile. The Phase 7 PostgreSQL and real service-outage evidence remains linked from the handoff. Windows and macOS packaging and dedicated 60 FPS work remain later-phase deliverables. The 90-second and 75-second survival requirements, 14 Drowned, story assets and backend services remain at the Phase 7 baseline.
