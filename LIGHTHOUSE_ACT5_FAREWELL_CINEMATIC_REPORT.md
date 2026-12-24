# The LightHouse • Act 5 farewell

**Personal visual approval pending.** The new sequence is implemented in the production scripts. No scene edits, standalone builds, commits, pushes or merges were made.

## Watch the two takes

[Original • 27.33 seconds](LIGHTHOUSE_ACT5_FAREWELL/before.mp4) · [Revised • 47 seconds](LIGHTHOUSE_ACT5_FAREWELL/final.mp4)

Both are uninterrupted 1920 × 1080 Unity 6000.6.6f1 Play Mode camera captures. The isolated QA driver restored a real A5-B04 save, placed Daniel at the shoreline trigger, let the encounter play through, then called the existing BoatEnding.Interact when the prompt became available. The film continues through the crossing to the final ledger. It is a staged gameplay test. It does not establish manual targeting of the boarding prompt. Daniel entered near x = −2.97 m in the original and −3.94 m in the revision. The latter approach gives the clearer sightline. Each H.264 file decoded successfully. The earlier mute request is still in effect. Audio was disabled and the films contain no soundtrack.

The simulation used 24 steps per second and saved every second frame. The 12 fps playback preserves duration but limits judgments about fine motion. It is not a frame-rate benchmark. The final recording precedes a checkpoint fallback correction that affects reload position only.

| Revised film | What to inspect |
|---|---|
| 0–13 s | [Standing conversation](LIGHTHOUSE_ACT5_FAREWELL/0040.jpg), Daniel's line, hum, final line, pause |
| 13–17 s | Pivot, alternating weight transfer and [first steps](LIGHTHOUSE_ACT5_FAREWELL/0186.jpg) |
| 17–24 s | [Wading and look back](LIGHTHOUSE_ACT5_FAREWELL/0237.jpg), increasing resistance and contact ripples |
| 24–35 s | [Kneel and sinking](LIGHTHOUSE_ACT5_FAREWELL/0330.jpg), Daniel reaches after Thomas, then silence |
| 35–47 s | Morning ferry and [the island receding](LIGHTHOUSE_ACT5_FAREWELL/0526.jpg) |

## Defect and correction

The original [shore sequence](Assets/_Project/Scripts/Story/ShorelineEnding.cs) set the farewell cue early, then interpolated the root off the dock while the kneeling pose remained active. The horizontal movement and lowering had no stride phase. The [original image](LIGHTHOUSE_ACT5_FAREWELL/before.jpg) and [original trace](LIGHTHOUSE_ACT5_FAREWELL/before-motion.csv) show the same 60° heading during the slide. There was no Act 5 PlayableDirector binding driving this actor. The dawn event already stops the protective NavMeshAgent, and the Humanoid Animator has root motion off.

- [ShoreStride](Assets/_Project/Scripts/Cinematics/ShoreStride.cs) owns the visible root motion. The existing eyelid closure masks initial placement after DoorwayBlock releases control. The avatar is never sent to the old marker's horizontal position at the end. The existing water-rest marker supplies a submerged depth.
- [CraneShore](Assets/_Project/Resources/CraneShore.overrideController) is a scene-local Humanoid override. It retargets the project's Boatman_Idle and Boatman_Walk clips onto Crane for this performance. The normal controller returns on release. The original idle turned Crane away from Daniel and the horror gait hunched his back. The project also contained a zombie turn, a walk start, locomotion and a farewell kneel. The pivot uses alternating planted foot targets and rotation instead of the zombie turn. No external clip, character regeneration, purchase or new license was needed.
- Speech waits on the subtitle and voice queue. The existing phoneme, gaze and blinking system stays active during the shore performance. The camera follows from Daniel's eye position, with smooth tracking, limited framing changes and the existing reduced-motion preference. No dialogue text, recording, character model or ending changed.
- Each step uses an island collider raycast and [two-bone IK](Assets/_Project/Scripts/AI/CraneFootPlant.cs). The bed descends from −0.283 to −0.944 m. The mean sea plane is −0.55 m. The route runs west of the moored ferry, across roughly 6.8 m. Shared wave bands modulate the surface estimate. Resistance slows the cadence and increases foot lift, with upper-body lean and an over-shoulder glance. Landings use existing wet-stone cues or ShoreWake droplets, rings and water cues. These presentation events do not add enemy stimuli.
- The original Farewell Kneel plays after the last step. The body settles against the swell and drifts seaward during submersion. The head crosses mean water around 30.1 seconds. The local water mask clears before boarding. Existing dawn weather, voice playback, Drowned retreat and protective intervention retain their owners.

## Motion checks

The [revised trace](LIGHTHOUSE_ACT5_FAREWELL/final-motion.csv) logs world positions rounded to millimetres. During the continuous translation from simulation frames 345 to 560, at least one ankle was stationary to that precision on each of 215 successive intervals. Largest root step was 4.13 cm per simulation frame. This detects two-foot sliding, without proving that every sole and toe precisely conforms to each rock. Visual inspection sampled the conversation, pivot, footfalls, emergence of spray, glance, kneel, disappearance and departure. An earlier route obscured Thomas behind the ferry and was discarded.

## Progression and QA

[Selected Unity test output](LIGHTHOUSE_ACT5_FAREWELL/checks.txt) · [Event contract](docs/events.md)

The original game retained A5-B04 until the ledger closed. [SaveSystem](Assets/_Project/Scripts/Core/SaveSystem.cs) now commits A5-B05 after last-line. [BoatEnding](Assets/_Project/Scripts/Story/BoatEnding.cs) restores availability directly. The actor stays retired and the trigger cannot replay his line. The existing A5-B06 completion event remains the only ending commit. The first skip probe used a short fixed frame count and failed. The existing real-time hold helper succeeded. A separate defect then surfaced when the standing capsule was too near the rail and the generic fallback returned Daniel to the lantern room. The revised fallback checks the pier deck for standing clearance.

- Both uninterrupted takes recorded one A5-B05 event, a successful departure and A5-B06 after ledger dismissal. The revised take recorded the intermediate boarding save.
- A held Space input during the walk skipped the performance and returned control. Disk load restored Daniel at (−3.60, 0.24, −27.00) with the boarding prompt. Trigger re-entry did not repeat the farewell. Boarding after reload reached the ledger and committed A5-B06 once.
- The expanded [Crane encounter fixture](Assets/_Project/Scripts/Editor/CraneEncounterValidation.cs) passed all 85 assertions. Its original setup jumped to dawn without committing all preceding flags. That initially failed the new skip test. The corrected fixture sends the ordered Act 5 signals through the story director, then exercises Main Menu Continue at dawn, boarding and completion. It confirms that all fourteen Drowned retire, the protective lure fires, the kneel plays on the island bed and Crane remains retired after boarding. This fixture stages the story signals. The separate films use saved dawn state and the live ending sequence.
- Campaign verifier passed 34 story beats, 29 objectives and six transitions. Watch course, 25 interior routes, 52 movement and AI checks, local save hardening and structural audio tests passed.
- No live cloud round trip, leaderboard service, Spring Boot or separate-client test was performed. No backend code changed. The Editor logged the existing Unity SearchDatabase enumeration exception and shadow atlas warnings.

## Remaining review

- [ ] Check Thomas's stance, eyes, mouth and pause at normal playback speed. Audible sync and approved voice intelligibility need a separate listening pass.
- [ ] Watch the boot contacts, coat, pier rail and ferry sightline from other approach angles. A post can still briefly overlap the view.
- [ ] Inspect water contact and the last visible silhouette. The seabed reaches roughly 0.4 m below mean water here. Kneeling and supernatural descent provide deeper immersion. The wave estimate omits the shader's per-texel bed attenuation. The coat and skin share a material, so wetness is a restrained whole-material change rather than a moving textile waterline.
- [ ] Approve the final camera handoff and departure before any release work.
