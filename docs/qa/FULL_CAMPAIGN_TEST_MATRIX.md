# Phase 7 and 7B campaign test matrix

**Continuous input** uses keyboard and mouse to move, look and interact without repositioning Daniel or modifying game state. **Staged Play Mode** uses actual game inputs and authored systems after a fixture positions Daniel, loads an act or sets a prerequisite. **Scripted** validates the contracts directly. These outcomes are recorded separately.

| Segment | Phase 7 evidence | Remaining acceptance |
| --- | --- | --- |
| Studio and Act 1 | Continuous offline New Game through the normal Act 2 transition in 133.1 seconds. Natural dawn, dock traversal, cottage, meal, radio, fuse C and its three switches, physical fuel pickup and first light. Six authored beats, zero deaths and zero retries. Staged accessibility and skip checks ran separately. | First-time human review of directions, controller ergonomics and pacing. |
| Act 2 | Fresh continuous run reached A2-B01 naturally at 201.8 seconds. Separate normal Continue runs exercised the cellar, shanty, footprints, reserve lock and pickup, and reached player-noise acceptance, the Drowned advance and the knock. Two pursuit attempts ended in real catches. | Safe hiding after the knock and the Act 3 transition in the same uninterrupted run. |
| Act 3 | Staged generator failure and failed restart, tap/hold dynamo, sound and stair pursuit, real catch and Retry, A3-B04 authority and reduced eye flare. The isolated light timer passed at 90.00 healthy seconds. | Active defensive attacks and the 90-second hold under natural pursuit in one unstaged run. |
| Act 4 | Staged actual radio, pages, recorder transport, ledger, key, photograph, Continue and diary. Real Spring Boot outage during playback, offline A4-B03 persistence and cloud recovery. | Discoverability and continuous traversal from Act 3 into the investigation. |
| Act 5 | Staged dynamo, 14 Drowned, authorized dawn and protective/farewell restoration. Cinematic and ending fixtures cover the controls separately. | Full 75-second survival with enemies from natural arrival, complete ending and credits in the same uninterrupted run. |
| Save and recovery | Scripted missing, corrupted, backup, legacy and emergency fallback. Staged partial fuel, restored circuit and lock, actual catch Retry, Act 4 Continue and online conflict choices. | Long-run recovery and all major checkpoints exercised by one profile. |
| Environment and authored cues | 44 Play Mode atmosphere assertions, including 06:00, progression gates, storm, thunder, dawn and ferry. | Subjective perception with sustained traversal and device listening. |
| Interface and cine | 75 pointer, 35 staged gameplay UI/cinematic and 13 menu/display checks. Rebinding and the long Act 4 subtitle have targeted regressions. | Native display switching, manual accessibility and caption legibility on real displays. |
| Auth and connectivity | Real account UI, REST, WebSocket, cloud-only Continue, conflict choices, outage and logout. Ten tests passed on both H2 and PostgreSQL. | Continuous campaign played online and a separate complete offline run. |
| Source regeneration | Main Menu and Acts 1–5 regenerated in a disposable Unity project. All nine DesktopReleaseValidation groups passed, including 34/34 canonical beats. | Standalone builds and frame pacing are reserved for a later phase. |

[Phase evidence](../reference-previews/phase7-qa/) · [Manual playtest checklist](MANUAL_PLAYTEST_CHECKLIST.md)


## Phase 7B checkpoints

| Segment | New observation | Closure |
| --- | --- | --- |
| Act 2 catch investigation | Position, height, acoustics, approach distance, active path and hiding-ray traces recorded. A normal locker prompt accepted Interact and holding breath emitted a 0.10-strength noise event. | Passed. One clean-profile run held the locker through the knock, committed A2-B07 and transitioned to Act 3. |
| Crane contact | Frontal axe guard now connects to the hostile contact branch. | Live right-mouse block and recovery passed against both forms. Raw light and heavy contacts passed during Hunt against both forms. Raw shove hit both forms in Hunt. A solid panel intercepted attacks in both forms and ordinary input opened a safe gap after shove. [Live guard](../reference-previews/phase7b-closure/live-crane-guard.txt) |
| Audio | Audited 43 serialized startup flags, all five acts regenerated, existing listener sample regression passed. | LH7-004 closed. Speaker and headphone evaluation remains manual. |

The clean-profile run later ended at the first Act 3 descent toward the generator, with 15 beats, one death and zero retries in 322.1 seconds. [Full fresh input trace](../reference-previews/phase7b-closure/fresh-campaign-input.txt)

A separate normal Continue reached A3-B09 and transitioned into Act 4. The player used the dynamo and the lantern cabinet to survive the full authored healthy-beacon hold. [Act 3 input trace](../reference-previews/phase7b-closure/act3-through-act4-input.txt)

A second clean New Game completed Acts 1–3 and reached A4-B02. It read both Act 4 pages and tuned the radio before the driver stalled at the cellar door. No deaths or retries occurred on this attempt. [Follow-up trace](../reference-previews/phase7b-closure/fresh-followup-input.txt)

A separate normal Continue from the Act 4 recording checkpoint completed the key, photograph, diary, Act 5 healthy-beacon hold and authorized sunrise in one run. [Act 4 through sunrise](../reference-previews/phase7b-closure/act4-through-act5-sunrise.txt)

Normal Continue from dawn reached A5-B05 and A5-B06 through the walk, farewell, ferry and physical ledger. A separate completed-save Continue exposed the credits button and returned to Main Menu. [Dawn input](../reference-previews/phase7b-closure/act5-dawn-continue-input.txt) · [Credits return](../reference-previews/phase7b-closure/act5-credits-return-input.txt)

**Fresh campaign acceptance passed.** One clean offline profile reached the final ledger, credits and Main Menu through ordinary input in 789.4 seconds with zero deaths or retries. It committed 32 beats. The two optional Act 3 beats passed in the separate canonical regression. [Complete trace](../reference-previews/phase7b-closure/complete-fresh-campaign-input.txt)

**Connected Act 3 pursuit passed twice.** Each run linked storage, the lower stairs, the flooded generator, the courtyard, the tower corridor and the lantern cabinet using ordinary controls. Daniel exited the cabinet and reached the upper landing 15.30 m from Crane with zero deaths or retries in each run. The runs took 138.9 and 139.9 seconds of wall time. [Passing trace](../reference-previews/phase7b-closure/connected-pursuit-complete.txt) · [Repeat trace](../reference-previews/phase7b-closure/connected-pursuit-repeat.txt)


## Phase 7C regressions

The normal Act 3 Continue revalidated the connected route after the interaction changes. Daniel reached the upper landing with 15.15 m of separation, zero deaths and zero retries in 153.4 seconds. [Pursuit regression](../reference-previews/phase7c-interaction-polish/connected-pursuit/phase7c-regression.txt)

A normal dawn Continue reached the final ledger, committed A5-B05 and A5-B06 and returned to Main Menu in 61.6 seconds with zero deaths and zero retries. It used the initial dock-entry and water presentation before the final visual acceptance pass. [Dawn trace](../reference-previews/phase7c-interaction-polish/farewell/live-dawn.txt)

A fresh offline New Game took 892.4 seconds of wall time and 783.22 seconds of simulation through the final ledger, credits and Main Menu. It committed 32 beats with zero deaths and zero retries. The canonical release check passed all 34 beats. The final dock-entry framing was verified on the separate normal dawn Continue above. [Fresh input trace](../reference-previews/phase7c-interaction-polish/campaign-regression/fresh-new-game.txt) · [Release results](../reference-previews/phase7c-interaction-polish/campaign-regression/unity-release.txt)

The final visual pass repeated dawn Continue with the corrected deck support and cove entry. The player used normal input from the earned checkpoint and returned to Main Menu in 64.2 seconds with zero deaths and zero retries. Both ending beats committed. Separately, 77 Crane assertions, 46 raw guard and light-hit assertions and 13 physical scenarios passed in the focused retest. The earlier full campaign and connected pursuit remain the baseline for those runs. [Natural dawn input and contact trace](../reference-previews/phase7c-interaction-polish/final-visual-acceptance/farewell/cove-trace.txt) · [Focused results](../../LIGHTHOUSE_PHASE7C_INTERACTION_ANIMATION_POLISH_REPORT.md#automated-measurements-and-focused-regressions)

The final human acceptance capture started a new disposable profile and completed all five acts using ordinary input. It returned from credits to Main Menu in 802.8 seconds with zero deaths or retries. It committed 32 beats. A3-B05 and A3-B08 remain in the canonical regression. [New Game trace](../reference-previews/final-human-acceptance/12-campaign/fresh-normal-input.txt) · [13 physical scenarios](../reference-previews/final-human-acceptance/12-campaign/physical-regression.txt)

## Navigation chart verification

The eight-sheet chart is integrated into the campaign HUD. The integration report records the isolated Mac QA configuration, rendered evidence, tested routes and outstanding acceptance. The existing desktop release gates still apply. [Mini-map integration](../../LIGHTHOUSE_MINIMAP_INTEGRATION_REPORT.md)

The map-enabled New Game and its saved continuation reached A5-B06, the credits and Main Menu. The QA driver needed one relaunch at Crane’s room in Act 4. The original gameplay saves were isolated from these runs.

## Keeper living spaces

| Check | Result |
|---|---|
| Five-act scene rebuild | The complete production builder regenerated the same 19 imported instances, transforms and mesh counts in each act. Only the chair adds a collider. The Act 1 tap target contains the bowl. |
| Scripted campaign and movement | All nine desktop checks passed after regeneration, including 34/34 canonical beats, 29 objectives, six transition checks, the ending, save hardening, movement and AI, and 25/25 interior routes. |

[Unity regression output](../reference-previews/living-environment-props/regeneration-and-release.txt) · [Living environment report](../../LIGHTHOUSE_LIVING_ENVIRONMENT_PROPS_INTEGRATION_REPORT.md)

All 13 authored-layout physical scenarios and six focused grip scenarios passed. The focused fixture exercised block and heavy swing input, picked up the real axe, and checked the diary after the photograph checkpoint. [Physical results](../reference-previews/living-environment-props/physical-scenarios.txt) · [Grip results](../reference-previews/living-environment-props/axe-and-grip.txt)

The integrated native New Game reached A5-B03 in 765.5 seconds, including the Act 1 meal and Act 4 family photograph. A pause exhausted the fixture’s wall-clock deadline. Normal Continue on the same earned checkpoint completed the final three beats, ferry ledger and return to Main Menu in 104.0 seconds. Across both sessions the route committed 32 of the 34 beats and recorded zero deaths and zero Retry actions. The separate connected Act 3 continuation was caught on the initial descent. [New Game trace](../reference-previews/living-environment-props/after-campaign.txt) · [Finale Continue trace](../reference-previews/living-environment-props/finale-continue.txt) · [Connected pursuit attempt](../reference-previews/living-environment-props/continue-pursuit.txt)

## Interactive device panels

The showcase fixture operates the eight production owners with the actual UI pointer input and opens the key with its keyboard alternative. It checks replay, technical disclosure, navigation and return to Main Menu, then compares campaign memory, slot bytes and story and checkpoint events. [Showcase input results](../reference-previews/minigame-showcase/showcase-input.txt) · [Device test matrix](MINIGAME_SHOWCASE_TEST_MATRIX.md)

The fresh native popup run reached the final credits and returned to Main Menu in 812.7 seconds with zero deaths and retries. It exercised the panels through normal movement and Interact, including leaving and reopening the live dynamo under Crane pressure. All fourteen Drowned were active in the finale. The scripted regression verified the 34 canonical beats, 29 objectives and six transitions. [Fresh native run](../reference-previews/minigame-showcase/native-campaign.txt) · [Scene rebuild and regression](../reference-previews/minigame-showcase/regeneration.txt)

## Standalone boards

The current native input adapter drives the shared Unity mini-game solver from each existing world device. The previous device-panel capture remains historical evidence. Use the [standalone test matrix](STANDALONE_MINIGAME_TEST_MATRIX.md) for the new checks and the [integration report](../../LIGHTHOUSE_STANDALONE_MINIGAMES_INTEGRATION_REPORT.md) for results.

The new native input route reached first light in Act 1, then used an earned Act 2 Continue to finish the reserve and live storm, the recording and family revelation, and the fourteen-Drowned finale. Final ledger, credits and return to Main Menu passed with zero deaths and retries. The scripted regression covered the two optional Act 3 beats outside that route. [Native trace](../reference-previews/standalone-minigames/native-campaign-continue.txt)
