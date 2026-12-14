# Phase 7 bug tracker

P0 covers a crash, loss of progress or a campaign blocker. P1 covers major gameplay, control, save or progression issues. P2 covers significant presentation or usability defects. P3 covers minor cosmetics.

| ID | Act and system | Severity | Status |
| --- | --- | --- | --- |
| LH-ST01 | Act 1 physical handoff | P0 | Regression passed twice on connected New Game. Separate ignition and A1-B06 survived device interruption. |
| LH-ST02 | Act 3 flooded restart | P1 | Fixed. Run 20 restored both the physical failure and earned A3-B05. Runs 18 and 19 passed the connected pursuit. |
| LH-ST03 | Act 4 clue order and reading charge | P1 | Recorder now requires both ordered clues. Restored pages seed one-time charge. Normal order and recovery passed. Exhaustive out-of-order reads remain open. |
| LH-ST04 | Act 5 entry overwritten by Act 4 | P1 | Reproduced in run 5. Run 8 retained the courtyard prompt after the scene loaded. |
| LH-ST05 | Guidance after device closure | P2 | Added objective redisplay, typed chart targets and contextual hints. Input recovery passed. Visual checks at target resolution remain open. |
| LH-ST06 | Campaign and hardware sign-off | P1 | See [campaign stabilization evidence](../../LIGHTHOUSE_FULL_CAMPAIGN_STABILIZATION_REPORT.md) for coverage and outstanding platform checks. |
| LH7-001 | Act 4, hidden recorder and AI noise | P2 | Verified with a failing before test and passing regression. |
| LH7-002 | Acts 1–5, interaction prompts and rebinding | P2 | Verified with a failing before test and passing regression. |
| LH7-003 | Act 4, subtitle and HUD layout | P2 | Verified on regenerated scenes during the real outage. |
| LH7-004 | Scene load, triggered audio sources | P3 | Closed. Regeneration, launch and routed listener output verified. |
| LH7-005 | Acts 2–3, axe guard and Crane contact | P1 | Verified against normal and supernatural Crane. |
| LH7-006 | Act 3, cross-floor catch during dynamo use | P1 | Verified in the before and after Continue traces. |
| LH7-007 | Axe mouse input between updates | P2 | Verified through raw light, heavy and shove during live Hunt in both forms. |
| LH7-008 | Act 5, shoreline farewell framing | P2 | Verified in the normal gameplay camera. |

## Phase 8 performance

Phase 8B adds native timing and foreground evidence for the remaining performance gates. [Phase 8B report](../../LIGHTHOUSE_PHASE8B_FINAL_PERFORMANCE_ACCEPTANCE_REPORT.md)

| ID | Issue | Priority | Disposition |
| --- | --- | --- | --- |
| LH8B-001 | Unity can report Application focus while another macOS app is frontmost. | P1 | The QA launcher records AppKit frontmost PID, display sleep and console lock. The developer deferred uninterrupted foreground acceptance. |
| LH8B-002 | Native startup and transition hitches persist. | P2 | The first trace captured 2.38 s in Main Menu and 3.06 s near Act 1 loading with imperfect foreground conditions. The foreground campaign captured 852 ms in Main Menu and 399 ms in Act 2. Delayed timing was main-thread dominated. Marker-level attribution remains open. |
| LH8B-003 | The native player reports a NavMesh initialization failure during activation. | P2 | The Stalker was enabled and on the NavMesh by the next observed frame in Acts 3–5. The generic native message leaves the initial failing agent unidentified. |

| ID | Issue | Priority | Disposition |
| --- | --- | --- | --- |
| LH8-001 | Checkpoint restore could apply a render scale above the active tier's ceiling. | P2 | Options and checkpoint restore now share one scale implementation. The release settings regression and native tier captures passed. |
| LH8-002 | Low incurred a full-screen SSAO pass, an opaque color copy and punctual shadow maps. | P2 | Dedicated Low renderer and per-tier shadow settings. Weather, beacon logic and ocean depth remain in their existing paths. |
| LH8-003 | Metal Lit ForwardLit compilation is slow on cold caches under memory pressure. | P1 | Phase 8B reproduced the full cost in a disposable clone. The cold build succeeded in 21 min 36 s with 704 Lit fragment variants and zero cache hits. The warm Phase 8B build took 52 s. |
| LH8-004 | 720p Medium has long-frame tails and larger resolutions stress the M3. | P1 | Native Medium recorded 20.68 and 20.98 ms P95 in the earlier uncapped 720p storm and finale. Phase 8B isolated an SSAO draw-submission cost. The foreground downsample repeats had mixed timing, so Medium keeps its authored settings. Sustained acceptance remains open. |
| LH8-005 | First-use and scene-transition stalls remain in the Editor and higher native presets. | P2 | Preserve the measured outliers, including the 3.07-second High storm frame. Root cause and per-action cold-start cost remain open. |

[Phase 8 results](../../LIGHTHOUSE_PHASE8_PERFORMANCE_OPTIMIZATION_REPORT.md) · [Benchmark traces](../reference-previews/phase8-performance/README.md)

## Phase 7C follow-up

| ID | Issue | Priority | Disposition |
| --- | --- | --- | --- |
| LH7C-001 | The fire axe disappeared at the start of the hand return. | P2 | Fixed. The production mesh now follows the pickup hand through recovery. |
| LH7C-002 | Inoperative controls could trigger a hand cue, and a paused radio could still consume wheel input. | P2 | Fixed in Interactor and the radio owner. |
| LH7C-003 | The doorway coroutine could move Crane after the farewell began. | P2 | Fixed by explicit ownership handoff. |
| LH7C-004 | Act 4 photograph faces have no verified provenance. | P2 | Developer-supplied interim photograph is in the frame, inspection and evidence journal. Final approval awaits the Daniel likeness source. |
| LH7C-005 | Drowned stride presentation followed an instantaneous model displacement. | P3 | The visual now travels into the committed position while authorized. |
| LH7C-006 | Crane’s knee and ankle penetrated the deck during the Act 5 farewell. | P2 | Corrected the visible kneel support and verified both contact rays from an ordinary dock approach. Waterward occlusion and coat sign-off remain open. [Dock evidence](../../docs/reference-previews/phase7c-interaction-polish/final-visual-acceptance/README.md#farewell) |
| LH7C-007 | Crane’s stance foot slid through the contact phase on the courtyard and stairs. | P2 | Nearby visual foot planting reduces the measured drift in sampled strides. Full clip and deformation sign-off is open. [Motion evidence](../../docs/reference-previews/phase7c-interaction-polish/final-visual-acceptance/README.md#characters) |
| LH7C-008 | Crane’s coat bunched behind the knees and his right palm slipped from his chest in the farewell. | P2 | Local rear-coat weight edit and a bounded farewell-only arm correction. Fine finger contact and all-pose hem clearance still need direct visual sign-off. [Follow-up evidence](../reference-previews/phase7c-interaction-polish/contact-and-waterline/) |
| LH7C-009 | The original waterward path placed Crane behind the dock post and island terrain. | P2 | Routed around the west end of the rail into visible water. Daniel’s camera stays above water, and the mooring line can still cross the low silhouette from some approaches. [Live farewell](../reference-previews/phase7c-interaction-polish/contact-and-waterline/live-farewell.mp4) |

## LH7-001 · Concealed recorder emitted gameplay noise

**Reproduce.** Load Act 4 in the disposable mini-game fixture. Leave the false shelf sealed and observe the recorder's noise events for a repeat interval.

**Expected.** The concealed device waits for the shelf to open before producing sound, subtitles or gameplay noise. **Observed.** The authored recorder emitted one gameplay noise event while its controls were inaccessible.

**Cause and fix.** The accessibility gate covered subtitle playback but left the noise event and its cadence outside the gate. RecordedTransmitter now returns before updating playback while concealed. STOP still owns the A4-B03 discovery. [Verification evidence](../reference-previews/phase7-qa/focused-defects.txt)

## LH7-002 · Beacon prompt advertised two keys and a false hold

**Reproduce.** Rebind Interact from E to G and aim at the beacon knife switch in Act 1.

**Expected.** The switch shows the active input once and describes the tap action. **Observed.** The HUD displayed “[Hold G] Press [E] to Throw Power Switch.”

**Cause and fix.** The switch serialized its original key into the action text, and the HUD copied the action asset's hold interaction into tap prompts. The switch resolves the legacy scene string to action-only text. The HUD draws the active key without interaction names and adds a hold label only when the physical action requires it. The dynamo retains its tap and assisted hold directions. [Verification evidence](../reference-previews/phase7-qa/focused-defects.txt)


## LH7-003 · Long subtitles extended behind the lamp meter

**Reproduce.** Watch the long recording caption in Act 4 with the lamp meter visible at 1280 × 720.

**Expected.** The full subtitle stays legible in the central caption area. **Observed.** The one-line recording caption reached into the lamp meter and obscured its final words.

**Cause and fix.** The label expanded to its unconstrained preferred width. The background also used a stretched anchor with a width added to it. The subtitle now wraps within the center of the canvas. The background fits the measured two-line label and uses the same anchor.

**Verification.** In the regenerated Act 4 outage fixture, the actual recording subtitle wrapped before the right-side meter and remained visible while offline. [Before](../reference-previews/phase7-qa/act4-investigation-offline.jpg) · [After](../reference-previews/phase7-qa/act4-subtitles-after.jpg)

## LH7-004 · Legacy audio sources warn when the scene loads

**Reproduce.** Load Act 4 in the regenerated backend fixture and read its Unity console.

**Expected.** Emitters reserved for triggered playback load silently. **Observed.** Unity reported that Cellar Hum, Radio and other sources lacked a clip or custom filter at attempted playback. The authored recording and tested cues remained audible in the captured listener output.

**Fix and verification.** The authoring paths now disable Play On Awake for newly created clipless, non-looping triggered sources. The five checked-in acts received 43 corresponding property changes. Regeneration audited zero remaining candidates and preserved Main Menu autoplay. Rendered loads reported zero matching warnings. Fuse, generator and tape cues, voice, mixer snapshots and listener samples passed. [Before console excerpt](../reference-previews/phase7-qa/audio-startup-warnings.txt) · [Phase 7B startup and routing results](../reference-previews/phase7b-closure/audio-startup-and-routing.txt)


## LH7-005 · Crane contact ignored the equipped axe guard

**Reproduce.** Equip Daniel's axe and hold the right mouse button toward hostile Crane while he closes to contact distance.

**Expected.** A frontal guard with adequate stamina uses the existing block and gives Daniel a short window to move away. **Cause.** The hostile contact branch published the catch immediately. The equipped axe's block method existed but the campaign never called it.

**Fix.** Crane checks the frontal guard before publishing the catch. An accepted block spends the existing stamina cost and uses his existing short stagger. The protective branch and other sources of catch requests keep their own behavior. The live guard fixture used walking input to trigger Hunt and right mouse to block contact in both forms. It recorded stamina 100 → 85, unchanged weapon durability, normal stagger recovery and a later unguarded catch. [Guard trace](../reference-previews/phase7b-closure/live-crane-guard.txt)


## LH7-006 · Stair arrival caught Daniel across floors

**Reproduce.** Continue from the naturally reached Act 3 generator checkpoint. Use the dynamo, observe the first darkness cue and resume cranking.

**Observed.** Crane entered Climb and caught Daniel from (2.56, 2.92, 2.65) while Daniel remained at (−0.79, 26.58, −2.66). **Cause.** The climb branch equated reaching any navigation destination to physical contact whenever the dynamo was in use.

**Fix.** The climb branch now checks the existing contact distance. It uses the existing search if the waypoint is reached out of range. The live catch fixture now records the actual separation and asserts it is within that range. In the rerun, Crane searched at the lower landing, climbed to the lantern deck and caught Daniel only after closing to roughly 0.79 m. [Before trace](../reference-previews/phase7b-closure/act3-continue-before-contact-fix.txt) · [After trace](../reference-previews/phase7b-closure/act3-continue-after-contact-fix.txt)


## LH7-007 · Left attack press could be missed between gameplay updates

The Input System showed the current mouse reporting a pressed left button while the equipped axe never armed the attack. The focused injection delivered that edge after the axe had processed the frame. The axe now also detects a newly held button from its previous gameplay sample. The repeat armed the attack under the equivalent timing. The unassisted movement fixtures retain their original light and heavy wiring. The subsequent timed approaches verified raw light, heavy and shove contact and stagger recovery during Hunt in both forms. [Before and after input](../reference-previews/phase7b-closure/raw-axe-input.txt)


## LH7-008 · Crane began the farewell outside Daniel's view

The normal approach pointed Daniel down the shore while Crane began the kneel behind him at the doorway fallback position. The shoreline sequence now stages the same actor on the navigable shoreline and frames Daniel's limited look around the kneel. The gameplay camera assertion and a normal dawn Continue both show Crane in the frame. [Before](../reference-previews/phase7b-closure/real-act5-shoreline.jpg) · [After](../reference-previews/phase7b-closure/real-act5-shoreline-framed.jpg) · [Camera regression](../reference-previews/phase7b-closure/shoreline-framing-regression.txt)

## Final human acceptance observations

| ID | Location and reproduction | Priority | Evidence and disposition |
| --- | --- | --- | --- |
| LHHA-001 | Act 4, inspect the photo from the authored view. The bedside light and foreground glass lower contrast over part of the father’s face. | P2 | Confirmed in the interim picture’s [inspection frame](../reference-previews/phase7c-interaction-polish/contact-and-waterline/temporary-photo-inspection.jpg). The matching [journal view](../reference-previews/phase7c-interaction-polish/contact-and-waterline/temporary-photo-journal.jpg) remains readable. A Unity camera offset shifted the glass, and a separate material probe reduced the wash. Neither resolved the complete view. [Diagnostic frames](../reference-previews/final-human-acceptance/04-evidence-and-photograph/README.md#inspection-lighting-diagnosis). Human acceptance is open. |
| LHHA-002 | Act 5, approach the shoreline from the normal dock path. The mooring line can cross Crane’s lower silhouette during descent. | P3 | The [live recording](../reference-previews/phase7c-interaction-polish/contact-and-waterline/live-farewell.mp4) shows gradual sinking and retirement. View-dependent obstruction remains open for human review. |

## Navigation chart verification

The eight-sheet chart is integrated into the campaign HUD. The integration report records the isolated Mac QA configuration, rendered evidence, tested routes and outstanding acceptance. The existing desktop release gates still apply. [Mini-map integration](../../LIGHTHOUSE_MINIMAP_INTEGRATION_REPORT.md)

The native navigation driver initially missed the keyway from the stair edge. Approaching from the known clear landing succeeded using ordinary movement and Interact. The room audit recorded four to six ceiling-probe or hiding-volume findings per act. [Room audit](../reference-previews/minimap-production/room-routes.md)

## Living environment

| Location | Finding and disposition |
|---|---|
| A1-B04, cottage | The old bread and breadboard extended past the repaired tabletop. The new setting uses the actual tabletop bounds. The existing tap target contains the served bowl. [Meal comparison](../../LIGHTHOUSE_LIVING_ENVIRONMENT_PROPS_INTEGRATION_REPORT.md#rendered-evidence) |
| Cellar storage | The first sack placement was hidden behind the existing cabinet. The final placement rests on the visible coal-bin lid and leaves the interaction and pose intact. [Unity still](../reference-previews/living-environment-props/after/06-storage.jpg) |
| A1-B04, steam | The runtime emitter created opaque white squares using its fallback material. The authored kitchen emitters now use the existing transparent smoke material. The first-person clip shows the corrected bowl during the actual inspection. [Gameplay capture](../reference-previews/living-environment-props/after-meal.mp4) |
| Native finale QA | A pause counted against the test driver's wall-clock deadline. The real Resume button restored input. Normal Continue from the earned A5-B03 save completed the finale on the same profile. A single-session completion remains open. [Finale Continue](../reference-previews/living-environment-props/finale-continue.txt) |

## Academic device showcase

| Location | Finding and disposition |
|---|---|
| Fuse demo | The new scene initializes the fuse owner in Start. Opening the cover after that initialization keeps the rendered cover and validated state in sync. The fixture rejected an early switch and completed the repair. |
| Showcase Restart | Unity unloads temporary scenes asynchronously. Replay uses a new scene name while the old scene finishes unloading. Restart and Previous created fresh state through the real menu buttons. |
| Pointer controls | The original physical shackle and popup button share a display name. The fixture scopes UI actions to the displayed panel. Wrong-code feedback and the authored combination both passed. |
| Native padlock input fixture | The first run advanced to the next wheel before pointer release was processed. The driver now verifies the displayed digit before advancing. The corrected fresh run completed the entire campaign. [Native result](../reference-previews/minigame-showcase/native-campaign.txt) |
| Popup captions | The side panel covered the right end of longer subtitles. Campaign captions use the visible left area during device use and restore their authored anchor when the panel closes. |
| Crank interruption | A focused staged catch closed the popup through CatchSequence. Retry restored the checkpoint, the device reopened, and Escape released its new control lease. The separate existing AI scenario still verified natural contact. [Focused recovery](../reference-previews/minigame-showcase/popup-recovery.txt) |

## Standalone mini-game follow-up

- Track native 720p Low and Medium sustained frame pacing and Windows DX11 validation under the existing desktop gate.
- Review first-time puzzle readability, device reach, subtitle and tape-segment timing, and sound mix with the human acceptance checklist.
