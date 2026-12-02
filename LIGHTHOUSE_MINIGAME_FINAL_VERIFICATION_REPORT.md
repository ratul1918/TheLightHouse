# The LightHouse mini-game final verification

2026-12-02 · Unity 6000.6.6f1 · working-tree builds tested in an isolated project

## Starting acceptance status

Nine of twelve checks had passed. The remaining criteria required the complete evidence and finale route, representative close-up review of the first-person interactions, and cancellation and recovery under existing enemy AI.

## Evidence and ending

The new input-driven pass uses the authored Act 4 radio, pages, journal, false shelf, recorder, ledger, key, door, photo and diary. It operates them through Unity Input System actions and the normal interaction ray. The harness positions Daniel at interaction points. It monitors the story gates without publishing their completion signals. The later Act 5 check uses the normal courtyard trigger, crank, dawn, shoreline, ferry and ledger owners.

The first run proved the Marguerite page was actually displayed and found that Escape did not close the reader. The revised reader handles the input edge, and the evidence run moved on to the second page. Reading one page twice still produced one journal entry. The authored keeper-selection page was buried at its old shed position. Crane’s desk had also moved to the repaired tower while the diary stayed at its original elevation. The Act 4 placement and the builder now agree on both positions.

The morning ledger formerly displayed tildes around Daniel’s name. The reader now draws a separate strike-through across the first line and preserves the authored next-keeper entry. The existing ending screen now has a team credit when its optional credit text is blank.

The revised Act 4 run displayed all five logbook pages, verified the unique journal entries and the cellar gate, used the physical recorder, confirmed the pre-dated ledger, used the key and unlocked the diary through the family revelation. The diary displayed Crane’s authored sacrifice and bargain text, committed A4-B06 and took the normal Act 5 transition. The photo’s first rendered inspection showed that the camera still aimed at the original location. A separate photo framing probe used the real interaction input with the availability gate staged. The camera now frames the existing Crane and Daniel portrait.

The first end-to-end evidence fixture reached the normal Act 5 courtyard trigger, held the light through the authored timer, observed Crane’s intervention and dawn, entered the shoreline farewell and boarded the existing ferry. The rendered ledger showed Daniel struck through and Elias Ward below. Escape closed the ledger, committed A5-B06 and populated the credits. This run covered the consecutive evidence and ending gates through gameplay inputs and staged movement between stations.

## First-person review

| Interaction | Rendered evidence and remaining coverage |
| --- | --- |
| Flashlight | Reviewed the Act 2 held torch and lens beam at player scale. The staged equipment tests checked draw, pocket and swap. Full walking clearance still needs review. |
| Fire axe | Reviewed the idle grip and a light swing driven by actual mouse input. The right palm follows the handle. The left fingertips hover near the grip in the sampled swing. Heavy swings and block still need close-up review. |
| Fuse box and switches | Rendered panel service shows the hand reaching the contacts. Service-frame coverage does not cover the entire extraction, insertion and switch sequence. |
| Jerrycan carry, cap and pour | Verified an actual animated can, palm attachment and partial transfer. The available camera frame crops the hand and cap, so full contact and clearance remain open. |
| Dynamo | Both hands appear on the dynamo in the staged hold capture. Exact knuckle, shaft and wrist clearance through a full turn still needs review. |
| Radio | Rendered the held tuning reach. Check finger rotation from the marked knob side. |
| Tape recorder | Rendered a button reach. The capture sees the controls from the back, so final finger contact remains open. |
| Combination padlock | The new rendered frame shows the cuff continuous to the bottom of the frame. The earlier version showed a visible disconnected sleeve end. |
| Key, photo and books | Reviewed the key reach and repaired photo view. The key is still hard to see in the sampled light and the photo has a strong highlight. The photo stays on its stand and the authored books open as readable overlays. A held photo and physical book handling remain open. |

The first-person pose now rotates the upper sleeve toward the contact before moving the forearm and limits translation of the sleeve root. Controls without a dedicated hand transform use the actual ray hit. The original rig and prop files remain the visual source.

## Live threat and recovery

The Act 3 fixture waited for the actual generator failure, used the normal held crank input and observed the real sound, navigation and catch. The existing Crane heard the crank, moved along the baked navigation route, and caught Daniel during the held action. The player spent stamina. The first Retry probe exposed an inactive death-screen lookup that could create a second screen. The lookup now reuses the existing screen in the active scene, and the rerun used its Retry button to restore the committed checkpoint and player controls.

In Act 2, the fixture staged the lamp just above the real low-fuel threshold, collected the ordinary can and used the physical footprint to activate the existing Crane. It positioned the existing agent on the baked upper landing to exercise the encounter. The real AI investigated or hunted during a partial pour. Releasing E stopped the transfer and kept the partially used inventory can. A focused rerun re-enabled normal player movement and verified that stepping back with S immediately moved Daniel away.

The earlier staged catch and partial refuel regressions continue to cover cancellation without charge or fuel duplication. Those checks exercise the catch flag and save host. The live Act 3 result came from the existing enemy AI.

A focused Act 5 run entered the authored courtyard with weak light and observed 14 actual Drowned advances before or during recovery with the held crank. The end-to-end finale separately reached full pressure with no figure at the door while the beacon was maintained. The two runs exercised the same live Drowned manager and normal lamp settings.

## Gameplay screenshots

These stills use the Act camera during staged Play Mode. The evidence captures bring the existing UI canvas into the camera temporarily to include the text. They do not reproduce a recorded walkthrough.

- [Fuse panel](docs/reference-previews/mini-game-final/Act1-fuse-service.jpg), [fuel pour](docs/reference-previews/mini-game-final/Act1-fuel-pour.jpg), [torch](docs/reference-previews/mini-game-final/Act2-production-torch.jpg), [padlock](docs/reference-previews/mini-game-final/Act2-reserve-padlock.jpg), [dynamo](docs/reference-previews/mini-game-final/Act3-dynamo.jpg) and [radio](docs/reference-previews/mini-game-final/Act4-radio.jpg).
- [Marguerite logbook](docs/reference-previews/mini-game-final/Act4-marguerite-wreck.jpg), [leash logbook](docs/reference-previews/mini-game-final/Act4-lighthouse-leash.jpg), [wreckers’ tally](docs/reference-previews/mini-game-final/Act4-wrecker-tally.jpg), [keeper selection](docs/reference-previews/mini-game-final/Act4-keeper-selection.jpg), [Crane’s observation](docs/reference-previews/mini-game-final/Act4-crane-observation.jpg) and [Crane’s final entry](docs/reference-previews/mini-game-final/Act4-crane-final-entry.jpg).
- [Tape deck reach](docs/reference-previews/mini-game-final/Act4-tape.jpg) and [key turn reach](docs/reference-previews/mini-game-final/Act4-key-turn.jpg). These angles are limited for fine contact review.
- [Repaired family photo framing](docs/reference-previews/mini-game-final/Act4-family-photo-repaired.jpg) and [Act 5 final ledger](docs/reference-previews/mini-game-final/Act5-final-ledger.jpg).
- [Axe grip](docs/reference-previews/mini-game-final/Act2-axe-grip.jpg) and [light swing](docs/reference-previews/mini-game-final/Act2-axe-swing.jpg).

## Modified files

- [Act 4 scene](Assets/_Project/Scenes/Act4.unity), [layout builder](Assets/_Project/Scripts/Editor/LighthouseLayoutBuilder.cs) and [room repair builder](Assets/_Project/Scripts/Editor/ArchitectureCollisionOverhaul.cs) for the diary, shed page, key placement and photo framing.
- [Evidence journal](Assets/_Project/Scripts/Story/LogbookJournal.cs), [family photo](Assets/_Project/Scripts/Story/FamilyPhoto.cs), [morning ledger](Assets/_Project/Scripts/Story/BoatEnding.cs), [reader](Assets/_Project/Scripts/UI/LogbookReaderUI.cs), [journal UI](Assets/_Project/Scripts/UI/JournalUI.cs), [pause menu](Assets/_Project/Scripts/UI/PauseMenu.cs), [death screen](Assets/_Project/Scripts/UI/DeathScreenUI.cs) and [credits](Assets/_Project/Scripts/UI/EndingUI.cs).
- [Daniel viewmodel](Assets/_Project/Scripts/Player/DanielViewmodel.cs), [physical control](Assets/_Project/Scripts/Puzzles/PhysicalControl.cs), [acceptance fixture](Assets/_Project/Scripts/Editor/MiniGameValidation.cs) and [event contract](docs/events.md).
- [Act flow](Assets/_Project/Scripts/Core/ActFlowController.cs) waits for the diary reader before loading Act 5.

No performance measurement was collected during this QA pass.

## Regression results

The isolated full builder regenerated the five acts and Main Menu. The resulting scenes passed the puzzle and character-binding checks, the existing save hardening checks, all 34 canonical beats, 29 objectives, six scripted transitions and all 51 movement and enemy checks. The route pass separately found 24 of 25 checks passing on both the regenerated and checked-in scenes. Its Act 2 cellar round-trip capsule blocked near `(-8.00, -4.02, 1.27)`, at the foot of the ramp. The baked route checks passed. The generated files stayed in the disposable project.

Local run logs include `/tmp/lh-final-acceptance-regression.log` for regeneration and scripted suites, `/tmp/lh-accept-cellar-authored.log` for the checked-in route probe, `/tmp/lh-accept-6.log` for the main interaction suite, `/tmp/lh-accept-refuel-escape.log` for escape input, `/tmp/lh-accept-photo.log` for framing, `/tmp/lh-accept-axe-queued.log` for the axe swing, `/tmp/lh-accept-final-evidence.log` for the final diary-to-credits verification, and `/tmp/lh-accept-drowned.log` for weak-beacon pressure.

## Remaining defects and coverage

- The subsequent campaign pass traced the Act 2 ramp obstruction to the optional axe pickup collider and passed the regenerated 25-route suite after the fix. [Campaign polish V2](LIGHTHOUSE_CAMPAIGN_POLISH_REPORT_V2.md)
- An uninterrupted human-controlled approach and campaign playthrough remains open. The input fixtures preserve story gates and run real AI, with positions staged to isolate specific encounters or interactions.

## Hand fit and pickup follow-up

Daniel's hands stay hidden during empty idle. Drawing the production torch, equipping the axe, or starting an accepted physical action brings the relevant hands into view. A single Interact press starts a short reach before the world item transfers to inventory. A slight aim miss is accepted when the pickup has a clear line of sight. Looking away before contact cancels the reach and leaves the item available. The original equipment controls, unique item IDs, checkpoint format and evidence gates still apply.

Daniel now uses palm contact for handles, a pinch for small rotating parts and an extended fingertip for buttons and page contact. The left hand moves from the can cap to the can support. On the dynamo, the right hand follows the turning handle and the left braces the casing. Blender closed 26 small surface holes on the derived production mesh, retaining all 41 bones and the original source. The diary and photo receive a reach before their existing reader or inspection view.

The graphics-enabled Unity 6000.6.6f1 fixture uses normal keyboard and mouse inputs from staged positions around the controls. Six focused cases passed, covering the fuse and fuel, reserve lock, torch and axe, both act dynamos, and the Act 4 evidence chain through Continue. The fresh arrival and late campaign fixtures also reached Act 2 and the credits respectively. Local logs are `/tmp/lh-grip-acceptance.log`, `/tmp/lh-grip-arrival.log` and `/tmp/lh-grip-ending.log`.

The final dynamo fit passed a complete turn in both Acts 3 and 5. The fixture checked both contacts at eight positions per turn and verified that the sleeve ends stayed outside the view. The final Act 4 retest verified the visible diary surface, the photograph reach, the actual key turn and diary access after Continue. Both runs reported zero fixture failures. Reproduce with `TheLightHouse.Editor.MiniGameValidation.Run` and set `LIGHTHOUSE_MINIGAME_CHECK` to `close-up alignment`, `dynamo alignment` or `diary alignment`. Local logs are `/tmp/lh-grip-sleeve-orbit.log` and `/tmp/lh-grip-diary-final.log`.

In batch mode, the fixture completes normal Play Mode teardown before returning its test result as the process exit code.

- [Fuse](docs/reference-previews/mini-game-final/hand-fit-Grip-Act1-fuse.jpg) · [Fuel cap](docs/reference-previews/mini-game-final/hand-fit-Act1-fuel-cap.jpg) · [Pour](docs/reference-previews/mini-game-final/hand-fit-Act1-fuel-pour.jpg)
- [Axe pickup](docs/reference-previews/mini-game-final/hand-fit-Grip-Act2-axe-pickup.jpg) · [Axe block](docs/reference-previews/mini-game-final/hand-fit-Grip-Act2-axe-block.jpg) · [Heavy swing](docs/reference-previews/mini-game-final/hand-fit-Grip-Act2-axe-heavy.jpg) · [Padlock dial](docs/reference-previews/mini-game-final/hand-fit-Grip-Act2-dial.jpg)
- [Act 3 dynamo](docs/reference-previews/mini-game-final/hand-fit-Act3-dynamo.jpg) · [Act 5 dynamo](docs/reference-previews/mini-game-final/hand-fit-Act5-dynamo.jpg)
- [Radio](docs/reference-previews/mini-game-final/hand-fit-Act4-radio.jpg) · [Tape recorder](docs/reference-previews/mini-game-final/hand-fit-Grip-Act4-tape.jpg) · [Key turn](docs/reference-previews/mini-game-final/hand-fit-Act4-key-turn.jpg) · [Photograph](docs/reference-previews/mini-game-final/hand-fit-Grip-Act4-photo.jpg) · [Diary](docs/reference-previews/mini-game-final/hand-fit-Grip-Act4-diary.jpg)

## Acceptance checklist

**12 of 12 verified.** The final item passed the close-up hand and sleeve checks in Unity Play Mode.

| Criterion | Status |
| --- | --- |
| Functional fuse replacement puzzle | Verified through gameplay input and reload. |
| Rhythm-based dynamo cranking | Verified in Acts 3 and 5. |
| First-person fuel pouring | Verified through actual partial transfer, cancellation and resume. |
| Combination padlock puzzle | Verified through input and reload. |
| Tape recorder interaction | Verified through actual power, play and stop input. |
| Physical key unlocking | Verified through early release and successful unlock. |
| Evidence inspection | Verified from the Act 4 clues through the final ledger and credits in one input-driven sequence with staged approach positions. |
| First-person animation alignment | Verified. Rendered hand, wrist and sleeve fit on the pickup and mini-game controls, including both dynamo turns, cap and pour, key turn, axe poses and reaching for evidence before its existing inspection opens. |
| Enemy interruption and safe cancellation | Verified in live AI fixtures for Act 2 pour release and escape, Act 3 Crane pursuit, catch and Retry, and Act 5 Drowned advances and beacon recovery. |
| Save and checkpoint restoration | Verified for fuse, padlock, partial fuel and Retry after the live Act 3 catch. |
| 34 canonical story beat regression | Verified under the existing scripted suite. |
| Actual Play Mode validation | Verified on the existing mini-games using the Input System. The evidence harness uses staged positions. |
