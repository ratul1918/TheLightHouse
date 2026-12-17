# The LightHouse · First-person storytelling

Unity 6000.6.6f1, macOS Editor, Metal, 16–17 December 2026. [Opening video](docs/reference-previews/subjective/arrival.mp4) · [Play Mode evidence](docs/reference-previews/subjective/) · [Selected test output](docs/reference-previews/subjective/validation.txt) · [Voice cue sheet](docs/audio/CINEMATIC_VOICE_RECORDING_SCRIPT.md)

**Status** — Integrated in all five acts. The campaign verifier passed all 34 beats and six transitions. Standalone performance, final art and human animation approval remain open. No standalone build, source scene edit, commit, merge or push was made.

## Story and trigger map

Thomas Crane is Daniel Hale's father. Daniel first understands this while studying the family photograph in Act 4. The ledger establishes the harbor board's selection of Daniel. It does not establish parentage. The existing ferry conversation keeps Thomas's identity a mystery. The return to the dock in memory is a subjective association with the present island, with no claim that an additional childhood event took place there.

| Existing story authority | What the player experiences | What commits |
| --- | --- | --- |
| New campaign after the existing profile and mode flow, A1-B01 `arrival` | Black, dawn ambience and rising hull and engine sound. Eyelids part from 0.9 to 3.1 seconds. Daniel looks from his hands to the seated Boatman. They exchange the existing warning, question and reply while the ferry approaches the real island. | Boatman starts the crossing once. The existing character, access and mode flows are unchanged. |
| A1-B02 `dock` | The camera transfers at 92% of the 48-second crossing, inside full closure from 91.6% to 94.3%. Daniel settles and opens his eyes on the dock. | Restore the original pose and movement, then publish `dock`. The objective is **Reach the tower**. No extra input. |
| A1-B06 `LampLit` after ordered prerequisites | Right-hand follow-through, small clearance-checked lean, gaze toward the lamp and a brief blink over the machinery and Marta's existing line. Default duration 4.6 seconds. | The lamp and StoryDirector own success. ActFlowController saves Act 2 immediately and waits for presentation before loading. No new inventory, fuel, repair, meal, radio or ignition action. |
| A2-B03 `footprints` | Breath and a 5.6-second reaction toward normal Crane if visible. | Existing footprint script activates the only actor. No enemy repositioning or imposed sighting. |
| A3-B02 `generator-dies` | Flinch and glance for 3.6 seconds. Existing failure, storm, machinery and ambience continue. | The generator owns failure and its checkpoint. |
| A3-B04 `storm-darkness` | The accepted production form request adds a 2.6-second reaction with a brief partial blink. The existing 0.36-second concealment, hum, mist, animation and breath switch remain in charge. | Production reveal is enabled in this project. Its scene, beat and configuration gates remain authoritative. Pursuit stays live, so there is no forced 8–12 second hold. |
| A4-B04 `daniel-chosen` through A4-B05 `father-son` | Inspect the physical frame and print. Daniel recognizes himself, the mix quiets, and a blink leads to human Crane by the existing dock lantern. Daniel speaks the realization. Another blink returns to the print. About 15 seconds at default settings. | The room and key still gate access. FamilyPhoto restores both pieces, the previous form, view and input before publishing once. The existing protection milestone and final entry retain their order. |
| A5-B02 `hold-light` and A5-B03 `crane-remembers` | The original protective walk and lure stay live. A brief head turn and Daniel's 4.5-second nonblocking response accompany the intervention. | CraneFinale, the existing agent and Drowned systems retain authority. |
| A5-B04 `first-light` through A5-B05 `last-line` | When the doorway clears and the player enters the shoreline, Daniel reaches toward Thomas, blinks near the kneel and lowers his hand. The hum, lullaby, sinking and a quiet 1.2 seconds precede boarding. | The original dawn and retreat logic authorizes the trigger. ShorelineEnding retires Crane and publishes the last line. |
| Boarding and A5-B06 `next-keeper` | The original Boatman speaks. Daniel looks back at the lighthouse from the ferry. Closing the final ledger leads through eyelid closure to credits. | BoatEnding still owns boarding, the ledger and completion. The credits button returns to Main Menu. |

The other beats remain playable, including the meal, radio, cellar, refuel, two-page investigation, transmitter, ledger, final entry and defense of the light. These already have dialogue, reading, physical interaction or immediate danger. A second interruption there would repeat information or hinder play. The [event contract](docs/events.md) describes the boundaries.

## Camera, input and recovery

- FirstPersonController installs CinematicView on the existing act player. The body stays at the safe dock spawn during arrival. Only the eye and existing hull travel. The normal outbound boat ride retains its existing passenger parenting. The original listener, first-person overlay camera, quality settings, materials, LODs, weather and lights are reused. The package manifest has Timeline Foundation and no Cinemachine package. The existing event, coroutine and Animator systems handle sequencing.
- One foreground owner stores the local camera pose, FOV and HUD state changes. Nonblocking reactions do not claim input. They give way to hiding, other interaction locks and a disabled controller. Glances use a sightline test and a four-degree limit during danger. No hit, navigation or observation event is manufactured by a cinematic.
- Two procedural 48-segment eyelid strips use separate smooth curves and feathered edges on an overlay canvas. Upper travel dominates and the edges overlap when shut. The same controls support short, startled and emotional pulses, slow closing, a persistent closed interval and gradual reopening. No idle blinking. No runtime capture texture, post effect or second listener. The Editor evidence helper uses temporary render targets for screenshots only.
- Hold **Space** or **gamepad South** for 1.2 seconds during a foreground sequence. The progress bar appears only while held. Release or pause resets it. Escape pauses the crossing and farewell. Escape cancels an inspection for another attempt. P toggles cinematic pause. The dialogue queue pauses the active source and its timer. The motion and shake settings reduce voyage movement, suppress glances and change inspection travel. Reduced flashing suppresses the short reaction blinks.
- Not started means the trigger has not fired. During playback the live owner holds transient state. After completion the existing story flags and stable checkpoints govern restoration. No new save fields. Continue at A1-B02 bypasses arrival. The darkness, protection and ending checkpoints remain A3-B04, A4-B05 and A5-B06. A5-B04 remains the safe dawn checkpoint until ending completion. Interruption before a stable checkpoint can repeat the unfinished sequence. No memory pose or temporary camera position is written to a save.
- Death, respawn, disable and scene unload release presentation state. The photograph handles cancellation and the shoreline clears its shader mask and dialogue. An unavailable human rig leaves the recognition on the object. Missing speech uses the existing fallback duration. A disabled visual or an absent line must never be treated as a new story signal.

## Character and audio inventory

| Asset | Reuse and added performance | Remaining limitation |
| --- | --- | --- |
| Boatman | Existing Humanoid, seated idle, seated talking, pointing, wave, lantern grip, coat corrective, additive breath, listening and warning head motion. | Unity reported no mapped jaw and one shape, `FerrySeat`. It corrects clothing. No mouth articulation is available. The seated lantern performance has no synchronized rowing or tiller cycle. |
| Daniel | Existing skinned, bandaged FPV hands. Palm targets, grip curl and sleeve constraints cover rest, answer, flinch, ignition, photograph and reach. | No extra full-body rig is rendered from inside the head. Exact fingertip contact and sustained grip on the frame need close human inspection. |
| Human Thomas | The shared normal visual, Locomotion idle, hesitation and gaze. The memory temporarily uses the inactive human presentation and a child-height viewpoint. Head alignment uses the mesh bind pose and eases toward Daniel. | No child body was invented. The approved childhood likeness is still outstanding. |
| Supernatural Thomas | Existing form, animation controller, locomotion, combat reactions, protection and Farewell. Dock support, knee and ankle clearances, palm-to-coat correction and water mask remain in the shoreline script. | Both Thomas rigs reported no jaw and zero facial shapes. Coat folds, wrist twist, shoulder travel, feet and the full water crossing require motion review. |

The Boatman has a restrained amplitude-driven jaw path for a mapped jaw. The current characters rely on head and body performance. No unrelated face bone or corrective shape drives speech. The voice database, spatial emitters, mixer and subtitle preferences are reused. The queue measures clip duration against pitch. Existing synthetic voices are Daniel bm_fable, Boatman bm_george, Marta bf_emma and Thomas bm_lewis. [All selected lines, source lengths, delivery and triggers](docs/audio/CINEMATIC_VOICE_RECORDING_SCRIPT.md) are listed separately. No additional spoken lines or missing selected recordings were identified. No new model, photograph, animation clip, texture, package, light, audio take or in-game video was introduced.

## Acceptance checklist

### IMPLEMENTED

- [x] First-person crossing, first light, live reactions, photograph memory, protection, shoreline, return ferry, ledger and credit transitions.
- [x] Shared eye, lids, gesture poses, pause-aware subtitle timing, controlled skip, input cleanup and scene initialization. The previous generated layouts can resolve the photograph print on load. The scene builder also writes an explicit print reference for future regeneration.
- [x] Existing login, registration, offline access, customization screens, server, cloud-save implementation, camera stack, lighting, terrain, water, enemy counts and map remain in place.

### AUTOMATICALLY VERIFIED

The following checks used Unity Play Mode in disposable project copies with distinct save paths. The campaign and movement verifiers also ran as Editor checks. Numbers correspond to the requested validation list. The staged checks exercise the live components but do not constitute an uninterrupted five-act walkthrough.

| Checks | Result and scope |
| --- | --- |
| 1, 2 | StartNew reached the ferry. A guest profile with jacket 2, boots 3 and difficulty 2 retained its values. The test set the profile before the flow call. It did not automate registration or every customization button. |
| 3–6 | Production Boatman animator and canonical warning were observed. Camera capture and timing succeeded. Hands, image quality, approach and eyelid coverage were checked visually below. |
| 7–9 | Dock position was within 0.15 m of the initial player spawn. Movement returned. A1-B02 committed and the objective event carried “Reach the tower”. |
| 10–13 | Short press did not end the conversation. Held Space completed the arrival early and preserved its checkpoint. Continue loaded playable Act 1 without a voyage or visible eyelids. Pause froze elapsed voyage time, then playback finished. A deliberately unrecorded line entered and left the live subtitle queue. |
| 14 | The arrival-through-first-light fixture exercised physical interactions including meal, radio, repair, can, pour and distinct ignition. It asserted one A1-B06, camera ownership and the transition to Act 2. The fixture stages positions and aims. Its rapid input leaves earlier dialogue in the queue in the ignition screenshot. |
| 15 | PhaseOneActTwoRegression passed footprint input, spawn, investigation, stagger and hiding after the knock. |
| 16 | CraneEncounterValidation passed the configured and disabled paths, single hum, visual swap, one active animator and retained agent, both breath routes, silent restore and protection checks. |
| 17, 24 | A prior [A3-B02 save](docs/reference-previews/phase8c-frame-stability/checkpoints/A3-B02.json) loaded via Continue. The connected route reached storage, generator, courtyard, tower, crank, cabinet entry, exit and upper landing in 139.9 s, with 0 deaths, 0 retries and 15.20 m separation. The archived NativeCampaignQa harness was adapted in the temporary copy for Editor input, Continue and exit. The original attempt stalled at the device panel. The passing run used the project's physical interaction fixture, bypassing that panel. The separate stair pursuit, contact, catch and Retry test passed. A full run with the production popup remains open. |
| 18, 19 | Photograph cancellation restored the camera and allowed another inspection. Hold skip released input. Full recognition lifted the frame, showed one animator, restored the frame and committed A4-B05 with protection. The encounter regression also checked protection on Continue. |
| 20, 21 | Staged finale signals produced actor motion, a Drowned lure and A5-B03. The existing dawn checkpoint and shoreline trigger led to retirement and a boardable ferry. Held Space released movement through the farewell. Kneeling quality requires review below. |
| 22, 23 | The normal departure led to the ledger. Closing it committed A5-B06, displayed credits and returned to Main Menu. Separate departure skip preserved the physical ledger and its close behavior. |
| 25 | Reduced-motion settings were active on the sampled voyage. Comfort, gamepad behavior and all accessibility combinations remain human checks. |
| 26 | BuildFullGameScenes.Build regenerated MainMenu and all five acts in a copy. Camera, story, ferry, form, photograph and ending references passed. The regenerated voyage, skip, Continue and Act 4 memory also ran. The first pass exercised the existing-scene print lookup. A second complete regeneration verified the serialized print reference and repeated both campaign and movement checks successfully. |

CampaignPlaythroughVerifier reported **34 beats and 6 transitions**. MovementAndAIBehaviourTest returned zero failures. The Unity Editor logged a QuickSearch SearchDatabase indexing exception during startup in multiple runs. The listed fixtures continued to completion. Early capture attempts also exposed incorrect overlay layering in the capture helper, a controller-disabled reaction, a hidden print binding and false camera roll. The revised captures and targeted reruns are the basis for this report.

### VISUALLY VERIFIED

The [48-second opening](docs/reference-previews/subjective/arrival.mp4) is a silent H.264 preview of 577 sampled Play Mode frames at 12 fps, 854 × 480. The video is documentation only. The game still plays its own audio. The preview sampling rate cannot be used for performance measurement. The MP4 decoded without errors. The transfer still measured minimum and maximum luma of zero. Stills are 1280 × 720 from the existing player camera. The Editor helper temporarily maps overlay UI for capture. Some HUD text is missing from these captures. Objective delivery was verified from the event log.

| Moment | Captures and limits |
| --- | --- |
| Opening | [Curved lids](docs/reference-previews/subjective/01-open.jpg) · [Hands and hull](docs/reference-previews/subjective/02-hands.jpg) · [Conversation](docs/reference-previews/subjective/03-conversation.jpg) · [Warning](docs/reference-previews/subjective/04-warning.jpg) |
| Island and handoff | [Island](docs/reference-previews/subjective/05-island.jpg) · [Reply](docs/reference-previews/subjective/06-answer.jpg) · [Approach](docs/reference-previews/subjective/07-approach.jpg) · [Full closure](docs/reference-previews/subjective/08-closed.jpg) · [Dock](docs/reference-previews/subjective/09-dock.jpg) |
| First light and presence | [Ignition hand and lens](docs/reference-previews/subjective/first-light-hands.jpg) · [Human Crane](docs/reference-previews/subjective/10-presence.jpg) |
| Storm | [Blackout](docs/reference-previews/subjective/11-blackout.jpg) · [Before](docs/reference-previews/subjective/12-before-darkness.jpg) · [Mist](docs/reference-previews/subjective/13-mist.jpg) · [After](docs/reference-previews/subjective/14-after-darkness.jpg). The dark silhouette is difficult to read. |
| Recognition | [Held print](docs/reference-previews/subjective/15-family.jpg) · [Memory](docs/reference-previews/subjective/16-memory.jpg) · [Return](docs/reference-previews/subjective/17-return.jpg). Both hands frame the physical print. The old lamp obstruction is clear of the faces. |
| Protection and departure | [Protector](docs/reference-previews/subjective/18-protector.jpg) · [Reach and kneel](docs/reference-previews/subjective/19-farewell.jpg) · [Water entry](docs/reference-previews/subjective/20-sinking.jpg) · [After retirement](docs/reference-previews/subjective/21-silence.jpg) · [Look back](docs/reference-previews/subjective/22-departure.jpg) · [Ledger](docs/reference-previews/subjective/23-ledger.jpg) · [Credits](docs/reference-previews/subjective/24-credits.jpg) |

The actor inspection views 10, 12–14 and 18 temporarily position the real player camera near the actor in the test only. They document the forms under scene lighting. They do not promise an identical natural sightline or show the complete protective route. The review seeds prerequisites and uses story events for later acts. It moves the player to the shoreline trigger and uses the actual sequence thereafter.

### Performance

| Editor sample | Mean FPS | Median / P95 / P99 frame ms | Other measurements |
| --- | ---: | --- | --- |
| Reduced-motion crossing, 105 frames before capture, 640 × 480 | 60.20 | 16.65 / 16.85 / 16.92 | 16.95 ms maximum, 59,954,008 bytes Unity current texture memory |
| Connected Act 3, Low, 640 × 480, 7,739 rows with loading flag false | 58.88 | 16.67 / 16.98 / 18.20 | 19.21 FPS slowest 1% by mean duration, 644.00 ms maximum |

The [raw frame trace](docs/reference-previews/subjective/act3-pursuit.csv) includes loading and menu rows. Filtering used the Act3 scene and the harness's once-per-second loading flag. CPU main thread median / P95 / P99 were 2.00 / 3.88 / 6.50 ms. Peak sampled Unity allocated memory was 387.7 MiB and reserved memory was 1,006.3 MiB. The generation-zero counter advanced six times. No reliable GPU duration, per-collection stall attribution or thermal data was available. The editor was unfocused and other validation work ran concurrently. This is an Editor diagnostic with a large outlier. **The 16.67 ms sustained target remains unqualified.** No standalone results are inferred.

### Reproducing the checks

Use a disposable project copy whose product name ends with **Subjective QA**. The tests create or replace a test campaign. Run Unity Editor in batch mode with the copy as the project path and `-executeMethod TheLightHouse.Editor.SubjectivePlayMode.Run`. Omit the command-line quit flag for Play Mode tests. The fixture exits after it finishes. Set the environment variable `CINEMA_PASS` to one of these values.

| Value | Coverage |
| --- | --- |
| `film` | Normal-speed opening with numbered JPG samples and stills under `evidence/final-ui-cinematic` in the copy |
| `skip` | Profile and difficulty, reduced motion, timing sample, held Space, missing voice and Continue |
| `review` | Staged Acts 2–5 and camera captures through credits and Main Menu |
| `reviewPhoto` | Focused Act 4 photo and memory with a seeded form |
| unset | Accelerated opening, pause, resume, arrival and dock position |

For destructive scene regeneration **in the disposable copy only**, use `TheLightHouse.Editor.SubjectivePlayMode.Rebuild` with the quit flag. It calls the scene builder and campaign and movement verifiers. Separate tests used MiniGameValidation, PhaseOneActTwoRegression, CraneEncounterValidation and FinalUiCinematicValidation. The adapted older pursuit harness was temporary and is excluded from the runtime project.

### PENDING HUMAN REVIEW

- [ ] Review complete normal and reduced-motion crossings, leg and forearm framing, horizon comfort, steering plausibility, gesture timing, voice balance, subtitle preferences, gamepad holds, pause during full closure and ultrawide masks.
- [ ] Review natural sightlines during footprint discovery, the storm and the intervention. Check the dark silhouettes without moving the test camera. Verify alternate equipment, photo cancellation during the memory, mid-sequence quit, relaunch, Retry and a complete campaign using the standard device panels.
- [ ] Watch feet, knees, coat, shoulder, wrist, thumb and water contact in motion. Dock rails partly occlude the farewell from the staged trigger center. Check extreme shoreline entry angles and the final camera handoff.
- [ ] Measure both desktop players under the release requirements in a separate authorized build phase. Check per-frame allocations, temperatures, memory, GC stalls, live pursuit and fourteen-Drowned finale at target resolution. No standalone player was generated here.

### MISSING SOURCE ASSETS

- [ ] The current [photograph provenance](docs/qa/CHARACTER_IMAGE_PROVENANCE.md) does not certify an approved childhood Daniel likeness. The authored image remains in its existing slot. Approval or a replacement based on approved references is needed before likeness sign-off.
- [ ] For visible lip synchronization the characters need authored speech shapes or a mapped jaw. Dedicated synchronized rowing or steering and photograph-specific finger-contact clips are absent. Existing seated clips and procedural hand poses cover the current staging.
- [x] All selected spoken lines have project WAV sources. The sound caption for the generator is intentionally unvoiced.
## Changed files

This list covers the cinematic pass relative to the starting workspace, including generated metadata and evidence. Other pre-existing workspace changes are excluded.

### Project scripts and metadata

Paths below are relative to `Assets/_Project/Scripts/`.

- `AI/CraneAnimation.cs`
- `AI/CraneForms.cs`
- `Audio/AudioMixState.cs`
- `Cinematics/CinematicView.cs`
- `Cinematics/CinematicView.cs.meta`
- `Cinematics/CraneMemory.cs`
- `Cinematics/CraneMemory.cs.meta`
- `Cinematics/EyelidCurtain.cs`
- `Cinematics/EyelidCurtain.cs.meta`
- `Cinematics/FerryVoyage.cs`
- `Cinematics/FerryVoyage.cs.meta`
- `Cinematics.meta`
- `Core/ActFlowController.cs`
- `Editor/ArchitectureCollisionOverhaul.cs`
- `Editor/FinalUiCinematicValidation.cs`
- `Editor/MiniGameValidation.cs`
- `Editor/SubjectivePlayMode.cs`
- `Editor/SubjectivePlayMode.cs.meta`
- `Player/DanielViewmodel.cs`
- `Player/FirstPersonController.cs`
- `Story/Boatman.cs`
- `Story/BoatmanPresentation.cs`
- `Story/FamilyPhoto.cs`
- `Story/ShorelineEnding.cs`
- `UI/EndingUI.cs`
- `UI/PauseMenu.cs`
- `UI/SubtitleUI.cs`

### Documentation

- `LIGHTHOUSE_CINEMATIC_STORYTELLING_REPORT.md`
- `docs/events.md`
- `docs/audio/CINEMATIC_VOICE_RECORDING_SCRIPT.md`

### Review files

Paths below are relative to `docs/reference-previews/subjective/`.

- `01-open.jpg`
- `02-hands.jpg`
- `03-conversation.jpg`
- `04-warning.jpg`
- `05-island.jpg`
- `06-answer.jpg`
- `07-approach.jpg`
- `08-closed.jpg`
- `09-dock.jpg`
- `10-presence.jpg`
- `11-blackout.jpg`
- `12-before-darkness.jpg`
- `13-mist.jpg`
- `14-after-darkness.jpg`
- `15-family.jpg`
- `16-memory.jpg`
- `17-return.jpg`
- `18-protector.jpg`
- `19-farewell.jpg`
- `20-sinking.jpg`
- `21-silence.jpg`
- `22-departure.jpg`
- `23-ledger.jpg`
- `24-credits.jpg`
- `act3-pursuit.csv`
- `arrival.mp4`
- `first-light-hands.jpg`
- `validation.txt`
