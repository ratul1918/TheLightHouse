# The LightHouse — Phase 7C interaction and animation polish

Phase 7C addresses the reported fire axe pickup, incompatible equipment presentation, stale interaction input and Crane’s farewell. The evidence separates normal campaign input from staged interactions. Phase 7B’s two pursuit passes remain the baseline. [Phase 7B closure](LIGHTHOUSE_PHASE7B_QA_CLOSURE_REPORT.md) · [Unity evidence index](docs/reference-previews/phase7c-interaction-polish/README.md)

## Axe pickup, equipment and combat

Before the change, the axe mesh disappeared when the pickup committed and Daniel finished the reach with an empty hand. The normal Interact path now checks reach to the production MainGrip, waits for the flashlight to pocket when needed, and closes the palm around the handle. At ownership commit, the world mesh changes parent to the left grip and follows the return. The existing Pickup event and checkpoint flags still own inventory. The transient prop is removed in normal recovery and on interruption. Before motion · After motion

Axe pocket and draw motion move the production mesh with the right hand. Contact poses temporarily retract incompatible presentation and suppress a stale combat block. The fuel and dynamo paths suspend and resume the existing axe equipment state. The prior flashlight state is restored after an interrupted axe reach if gameplay allows it. The displayed axe remains tied to the existing 2 and Inventory controls, stamina, hit timing and durability. Axe draw · Axe pocket and torch swap · Torch grip The focused Play Mode retest verified cancellation on look-away and pause, restoration of the prior torch beam, repeated Interact without a duplicate grant, and the original mesh’s transfer to the hand. It sampled 0.000 m between the hand contact and MainGrip. [Focused Unity results](docs/reference-previews/phase7c-interaction-polish/axe/targeted-pickup-regression.txt)

## Physical interactions and reading

The audit covers pickups, door handles, hiding, aux fuse controls, fuel, beacon, generator, dynamo, combination lock, radio, recorder, key, pages, photograph, diary and both ledgers. Physical controls with no available action suppress the hand cue. Radio wheel input respects gameplay locks, and the dial pose follows active focus. Contact presentation uses the owner’s deterministic cue. The existing reader suppresses equipment while the player inspects pages and ledgers. [Owner and state matrix](docs/qa/PHYSICAL_INTERACTION_MATRIX.md) · [Staged motion](docs/reference-previews/phase7c-interaction-polish/physical-interactions/)

The instrumented Play Mode suite recorded several interactions through a live gameplay camera. Recording delays disturbed the fuse/fuel, timed dynamo and dependent Act 2 fuel checks. Its clips are visual evidence. The verification table records the clean run separately.

## Character identity and motion

The current family photograph texture came from the basement environment pass. The inspected source contains no approval for its faces. The supplied Daniel Blender source contains the meshes Daniel Arms and Daniel Original Surface, and its rig has no head or face bones. The approved Daniel facial likeness or historical child reference is required to complete the replacement. Crane’s normal model and supernatural rig are available. The physical photo, inspection path, dialogue and A4-B05 remain wired. [Source provenance](docs/qa/CHARACTER_IMAGE_PROVENANCE.md) · Current photo in Unity

Drowned logical movement remains owned by the authored position steps and visibility rules. The rig now spends an authorized step moving into the committed position, settling there if observed. Dawn still uses the existing retreat and submersion rules. A matched staged step moved the logical root 1.88 m in both versions. The original visual jumped with the root. The corrected visual began from the same visible position and reached the committed root by the end of the clip. Before Drowned step · After Drowned step The Boatman’s seated conversation, pointing and departure wave ran during a normal arrival. The real Crane rigs traversed 4.96 m in the normal form and 5.00 m in the supernatural form on the staged courtyard NavMesh. The clips show locomotion in both forms. Detailed foot plants, coat and skin deformation, and Boatman’s exact seat and prop contact remain open. Boatman arrival · Normal Crane · Supernatural Crane

## First-person farewell

The original staged capture placed Crane above open water at the start of the kneel. Reproducing an immediate approach also exposed overlapping ownership of the same actor by the doorway step-aside coroutine and shoreline sequence. The shoreline now waits for the doorway to release Crane, grounds the kneel on the real deck, moves over the near end of the dock and sinks before continuing to the authored water destination. A local region of the existing sea shader obscures submerged geometry. Daniel’s gameplay camera stays above the surface and follows the farewell using the existing limited look control. The railing crosses the lower-body view during parts of the sequence, which limits foot and knee contact review from the tested approach.

A normal Continue from an earned dawn checkpoint played the final line, boarded the morning ferry, closed the final ledger, completed A5-B05 and A5-B06 and returned to Main Menu. It finished in 61.6 seconds with zero deaths and no retries. Before staged motion · After live motion · [Dawn input trace](docs/reference-previews/phase7c-interaction-polish/farewell/live-dawn.txt)

## Connected pursuit

The post-change Act 3 Continue passed through the lower route, flooded generator, courtyard, tower stairs and lantern room. Daniel blocked in live pursuit, used the dynamo, held his breath in the lantern cabinet and descended to the upper landing. The run finished in 153.4 seconds of wall time with zero deaths, zero retries and 15.15 m of separation. [Unity input and AI trace](docs/reference-previews/phase7c-interaction-polish/connected-pursuit/phase7c-regression.txt)

## Fresh campaign

An offline New Game completed all five acts, read and closed the physical final ledger and clicked back to Main Menu. It took 892.4 seconds of wall time and 783.22 seconds of simulation, with zero deaths or retries. It committed 32 beats. A3-B05 and A3-B08 remained optional on that route and were included in the complete 34-beat regression. The fresh run used the initial grounded dock version. The final dock-entry framing and water motion passed the separate normal dawn Continue. [Fresh campaign trace](docs/reference-previews/phase7c-interaction-polish/campaign-regression/fresh-new-game.txt) · [Dawn retest](docs/reference-previews/phase7c-interaction-polish/farewell/live-dawn.txt)

## Verification and acceptance

| Requirement | Result |
| --- | --- |
| Axe reach, contact, return and ownership | Unity pickup motion passed. Before and after clips show the difference in hand return. |
| Contextual interaction mapping and recovery | Code audit complete. Staged motion captures cover the linked controls. |
| Raw axe combat | Frontal guard, light, heavy and shove passed in both Crane forms. The separate action fixtures observed a live hit and safe separation. [Raw combat trace](docs/reference-previews/phase7c-interaction-polish/campaign-regression/raw-combat.txt) |
| Gameplay and cinematic UI | Passed 47 checks including inventory equipment, first-person recovery, photo cancellation, and farewell skip. [UI results](docs/reference-previews/phase7c-interaction-polish/campaign-regression/ui-cinematic.txt) |
| Family photograph likeness | Blocked on Daniel’s approved facial reference. |
| Full first-person and character motion | Partial evidence. Complete coat, skin, foot and seat contact review remains open. |
| Connected pursuit and escape | Passed in a normal Continue after interaction changes. |
| Farewell water intersection and ending | Staged fixture and natural dawn Continue passed. The dock railing limits visibility of the lower-body contact. |
| Desktop release regression | Passed all nine groups, including 34 canonical beats, navigation, movement and AI, save hardening, controls and settings. [Unity results](docs/reference-previews/phase7c-interaction-polish/campaign-regression/unity-release.txt) |
| Crane encounter regression | Passed 77 assertions, including the authored transformation, contact protection, doorway handoff, dock contact, above-water camera, sea-mask cleanup and ending checkpoints. [Unity results](docs/reference-previews/phase7c-interaction-polish/campaign-regression/crane-encounter.txt) |
| Clean physical regression | Passed all 13 Play Mode scenarios, including fuse and fuel, timed dynamo, pursuit and Retry, Drowned pressure, photograph and the investigation through credits. [Unity results](docs/reference-previews/phase7c-interaction-polish/campaign-regression/physical-minigames.txt) |
| Fresh full campaign | Passed. New Game reached the ledger, credits and Main Menu with zero deaths or retries. The final dock-entry adjustment passed separately through ordinary dawn Continue. |

## Final visual acceptance pass

The supplied ZIP contains a single static mini-game prop mesh and its base-color texture. Blender inspection found no Daniel likeness, armature or animations. This pass retained the prior photograph. The later follow-up below installs the developer-supplied temporary image while final likeness approval remains pending. [Archive inventory and hashes](docs/reference-previews/phase7c-interaction-polish/final-visual-acceptance/archive-inventory.txt) · [Character image provenance](docs/qa/CHARACTER_IMAGE_PROVENANCE.md)

### Automated measurements and focused regressions

| Check | Observed result |
| --- | --- |
| Crane stance on level ground and stairs | From frames 88 to 92 on the supernatural stair pass, the sampled planted ankle moved about 0.005 m horizontally while the rig root moved about 0.305 m. Some blend-in samples retained centimetres of anchor error. The fix only adjusts the nearby visible rig in settled moving locomotion or threat states. [Baseline](docs/reference-previews/phase7c-interaction-polish/final-visual-acceptance/characters/crane-baseline.txt) · [Corrected sample](docs/reference-previews/phase7c-interaction-polish/final-visual-acceptance/characters/crane-foot-contact.txt) |
| Knee and ankle at the deck | At the sampled baseline kneel, the knee reached 0.058 m and the ankle reached 0.127 m on a 0.190 m deck. In the corrected run, the knee reached 0.245 m with a clear line of sight during the deck phase. These are world-space bone positions and occlusion rays. [Baseline](docs/reference-previews/phase7c-interaction-polish/final-visual-acceptance/farewell/deck-trace.txt) · [Corrected](docs/reference-previews/phase7c-interaction-polish/final-visual-acceptance/farewell/cove-trace.txt) |
| Boatman and Drowned contact | The production Boatman’s hands stayed separate from the leather grip of the stowed ash oar. In the settled pose the sampled hands were about 0.38–0.44 m and 0.58–0.59 m away. The staged Drowned check retained 14 actors and sampled the shore figure descending from root Y 0.00 m to −2.50 m before retirement. [Contact trace](docs/reference-previews/phase7c-interaction-polish/final-visual-acceptance/characters/ferry-and-drowned-trace.txt) |
| Crane encounters and raw defense | All 77 encounter assertions and 46 additional raw guard, light-hit and recovery assertions passed after the changes. Coverage includes existing protective behavior, ending retirement and restoration. [Crane regression](docs/reference-previews/phase7c-interaction-polish/final-visual-acceptance/characters/crane-regression.txt) · [Raw guard regression](docs/reference-previews/phase7c-interaction-polish/final-visual-acceptance/characters/raw-guard-regression.txt) |
| Physical suite | Both matched Unity runs passed all 13 Play Mode scenarios. Follow-up matched fixtures exercised the tower gate, beacon switch and lantern cabinet with zero failures in either run. [Before](docs/reference-previews/phase7c-interaction-polish/final-visual-acceptance/interactions/before-results.txt) · [After](docs/reference-previews/phase7c-interaction-polish/final-visual-acceptance/interactions/after-results.txt) |
| Natural dawn Continue | From the earned dawn checkpoint, normal movement reached the dock-side view. A5-B05 and A5-B06 committed and the run reached Main Menu in 64.2 seconds with zero deaths or retries. [Input and contact trace](docs/reference-previews/phase7c-interaction-polish/final-visual-acceptance/farewell/cove-trace.txt) |

A higher-resolution recording run missed the supernatural light strike. The clean run and a lower-overhead recording run both passed. [Capture miss](docs/reference-previews/phase7c-interaction-polish/final-visual-acceptance/characters/raw-combat-capture-timing.txt) · [Successful capture trace](docs/reference-previews/phase7c-interaction-polish/final-visual-acceptance/characters/raw-combat-motion.txt)

The earlier full campaign, connected pursuit, 47 gameplay/UI checks and 34 canonical beat results remain the recorded baseline. The final visual pass reran only the focused checks listed above.

### Rendered Unity evidence

- Both production Crane forms were filmed on the courtyard and stairs, with the staged Player Camera and matched framing. The supported steps show reduced drift. Railing briefly crosses some stair frames. The separate staged Act 5 lure sequence recorded more than 22 m of movement under the existing protective authority. Raw gameplay captures also show guard and a light strike in both forms. [Character clips](docs/reference-previews/phase7c-interaction-polish/final-visual-acceptance/README.md#characters)
- The Boatman is seated over the oak thwart with his feet over the bottom boards. His right hand carries the lantern and his left gestures. The ferry’s oar is stowed. The clips show no active hand contact with a ferry control. Drowned clips show the existing stride and dawn submersion. [Ferry and shoreline clips](docs/reference-previews/phase7c-interaction-polish/final-visual-acceptance/README.md#characters)
- Twenty-six matched clips show the tower gate, lantern cabinet, beacon switch, fuse, fuel, lock, generator, dynamo, radio, recorder, key, pages and reading presentations. They show the available contextual grip and UI where framing permits. Several close or dim shots limit confirmation of precise finger contact and retraction. The photograph recording shows the legacy asset. [Physical interaction recordings](docs/reference-previews/phase7c-interaction-polish/final-visual-acceptance/README.md#physical-interactions)
- Daniel reached the dock by ordinary movement from the earned dawn checkpoint. The actual first-person camera stayed around Y 1.88 m, above the nominal −0.55 m water level. The deck-phase rays to the knee and sampled foot were clear. The dark coat and subtitles limit direct mesh-contact judgement. The view shows Crane moving into the cove and receding below the surface. Shore geometry crosses part of the low-body view during the waterward portion. Before · After

### Outstanding visual acceptance

- [ ] Use the approved Daniel likeness and approved human Crane assets for the historical father-and-child photograph and verify it in the physical prop, cinematic and journal.
- [ ] Sign off full-body coat, shoulder, wrist, finger and skin deformation in both Crane forms. Full visual sign-off across the attack, stagger and protective transitions is still open. No skin-weight edits were made.
- [ ] Confirm Boatman seat and sole contact at mesh level. The actual production pose uses a lantern and gestures, with no authored hand-to-control motion verified.
- [ ] Sign off precise finger placement, wrist rotation and recovery where the existing paired framing or light limits judgement.
- [x] Capture the corrected kneel and waterline crossing from Daniel’s first-person camera. The follow-up documents the visible descent and the remaining mooring-line occlusion.
- [ ] Sign off full hem and fingertip clearance under the established farewell pose.

## Follow-up on the coat, hand and waterline

- **Coat.** Blender adjusted the existing rear coat weights, transferring influence from the calves toward the pelvis through the hem. The FBX round trip measured 760 edited vertices in LOD0 and 361 in LOD1, with identical mesh geometry, UVs, bones and bind positions. A matched crouch sample raised the lowest sampled rear vertex from Y 0.075 m to Y 0.151 m on a Y 0.190 m deck. The coat follows the kneel with less drag, and the dark hem still limits complete deck-clearance sign-off. [Round trip](docs/reference-previews/phase7c-interaction-polish/contact-and-waterline/coat-roundtrip.txt) · Rendered kneel
- **Hand.** During the farewell, the right arm uses a bounded two-bone adjustment to keep the palm on Crane’s coat near the chest. At the settled pose, the palm proxy was about 0–0.05 m from the authored contact target, compared with about 0.21 m earlier. The correction preserves the animated wrist orientation and finger pose. The measurement covers palm alignment to the target. Fine fingertip contact remains a visual check. [Before samples](docs/reference-previews/phase7c-interaction-polish/contact-and-waterline/rig-baseline.txt) · [After samples](docs/reference-previews/phase7c-interaction-polish/contact-and-waterline/rig-final.txt)
- **Farewell.** Crane goes around the west end of the railing before sinking into visible water. The descent overlaps the final entry motion. Daniel’s camera stays above water, and framing holds on the entry after Crane is submerged. The mooring line crosses part of the silhouette during the ordinary dock approach. Two runs from the earned dawn checkpoint reached Main Menu in 66.4 and 64.0 seconds with zero deaths or retries. Both committed A5-B05 and A5-B06. Rendered farewell · [Gameplay trace](docs/reference-previews/phase7c-interaction-polish/contact-and-waterline/live-farewell-trace.txt)
- **Temporary photograph.** The supplied image now appears in the physical frame, inspection and evidence journal. The Act 4 run verified A4-B05, Crane’s protective transition, the restored journal entry and diary access. Both the frame and journal resolve the same Unity texture. Daniel’s approved likeness remains pending. [Photo evidence and provenance](docs/reference-previews/phase7c-interaction-polish/contact-and-waterline/README.md) · [Source details](docs/qa/CHARACTER_IMAGE_PROVENANCE.md)

Unity batch Play Mode passed all 77 Crane encounter assertions, including dock support, the above-water camera, actor retirement, sea-mask cleanup, all fourteen Drowned and checkpoint restoration. The two rendered gameplay passes separately verify the normal player route through the farewell and credits. [Focused assertions](docs/reference-previews/phase7c-interaction-polish/contact-and-waterline/crane-regression.txt) · [Repeat run](docs/reference-previews/phase7c-interaction-polish/contact-and-waterline/repeat-farewell-trace.txt)

## Implementation files

- Axe and input ownership in [Interactor.cs](Assets/_Project/Scripts/Interaction/Interactor.cs), [Pickup.cs](Assets/_Project/Scripts/Interaction/Pickup.cs), [AxeCombat.cs](Assets/_Project/Scripts/Interaction/AxeCombat.cs) and [CampaignAxeEquipment.cs](Assets/_Project/Scripts/Props/CampaignAxeEquipment.cs).
- Hand and torch presentation in [DanielViewmodel.cs](Assets/_Project/Scripts/Player/DanielViewmodel.cs) and [FPVFlashlightHandsController.cs](Assets/_Project/Scripts/Player/FPVFlashlightHandsController.cs).
- Radio input ownership in [RadioSignalTracker.cs](Assets/_Project/Scripts/Story/RadioSignalTracker.cs).
- Drowned stride presentation in [ShallowsPresentation.cs](Assets/_Project/Scripts/Drowned/ShallowsPresentation.cs).
- Nearby Crane leg contact in [CraneAnimation.cs](Assets/_Project/Scripts/AI/CraneAnimation.cs) and [CraneFootPlant.cs](Assets/_Project/Scripts/AI/CraneFootPlant.cs).
- Farewell staging in [DoorwayBlock.cs](Assets/_Project/Scripts/Story/DoorwayBlock.cs), [ShorelineEnding.cs](Assets/_Project/Scripts/Story/ShorelineEnding.cs), [FirstPersonController.cs](Assets/_Project/Scripts/Player/FirstPersonController.cs) and [HarrowSea.shader](Assets/_Project/Shaders/HarrowSea.shader).
- Verification in [MiniGameValidation.cs](Assets/_Project/Scripts/Editor/MiniGameValidation.cs) and [CraneEncounterValidation.cs](Assets/_Project/Scripts/Editor/CraneEncounterValidation.cs).

[Manual Play Mode checklist](docs/qa/MANUAL_PLAYTEST_CHECKLIST.md) · [Campaign matrix](docs/qa/FULL_CAMPAIGN_TEST_MATRIX.md) · [Bug tracker](docs/qa/BUG_TRACKER.md)
