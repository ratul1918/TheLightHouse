# The LightHouse cinematic audio and voice production

## Inventory and delivered assets

The project already had a working mixer, 3D audio pool, room acoustics and occlusion, a subtitle queue, a local voice catalog, and authored sound and noise events. The initial runtime inventory contained 300 audio files, 155 cue slots and 63 voice assets. The pass examined the existing cue bindings and compared generated assets to their recorded placeholder hashes before replacement. The [current waveform inventory](docs/audio/AUDIO_ASSET_INVENTORY.csv) covers 328 files and 239 distinct byte streams.

| Delivery | Result |
| --- | --- |
| Sound effects, ambience and score | 162 locally rendered cues. 137 checksum-confirmed placeholders were replaced in place and 25 cues were added. The runtime catalog now has 180 entries. |
| Dialogue | 65 bound voice assets. The two additional lines cover the exact generator restart guidance and Marta's full radio reminder. |
| Marta's shared arrival take | One dry source and separately processed radio and tape takes. The tape retains the exact Act 1 greeting that drives the revelation. |
| Casting and master files | 12 auditions, three clean masters, and the existing four-character cast retained for continuity. |

The [dialogue master](docs/audio/DIALOGUE_MASTER.csv) has 75 rows covering bound lines, aliases and sound captions. The authored-literal and story-beat comparison found zero unbound spoken literals. Dynamically supplied network dialogue retains the subtitle fallback. The voice assets marked as complete were verified either against the prior local renders or against this pass's outputs.

## Voices, treatment and licensing

Daniel uses bm_fable, Boatman bm_george, Marta bf_emma and Crane bm_lewis in the native British English model. The character direction, speeds, recorded auditions and automated comparison are in the [casting guide](docs/audio/VOICE_CASTING_GUIDE.md). The new sources use the native 24 kHz workflow, with clean 24-bit mono masters outside Unity. The runtime radio takes use a controlled band pass and saturation. The tape applies a different band and light wow/flutter. Reel movement, hiss and tuning noise remain separate. Crane's alternate breath derives from the normal-form source, with pitched layers and a damped wet texture. The selector follows the applied visual form.

The [license manifest](docs/AUDIO_LICENSE_MANIFEST.md) verifies the four inherited external sources, cites the Kokoro model and presets, and corrects the project record for the two CC BY recordings. The existing ending credits now include their titles, creators and license versions.

## Environmental and mechanical production

The new sounds cover hull wash and ferry diesel, wet wood, room tone, rain on windows, indoor and outdoor thunder, wind and shore beds, footstep families, mechanical switching and waterlogged movement. The opening is scored primarily with the dawn environment and ferry, while the later atmosphere can mix in weather-specific beds. Independent thunder one-shots use travel delay. Only the authorized Act 3 thunder drives the existing noise mask.

The fuse panel distinguishes a hinge, pulled cartridge, fitted cartridge, fault, switch and live relay. The reserve lock distinguishes the wheel, an incorrect shackle attempt and release. The generator plays idle, sputter, shutdown and failed-starter cues. The dynamo's two mechanical loops follow movement. Its strain playback uses one foreground path. The fuel cap and pour start lead into a loop that follows measured fuel transfer and stops on release, interruption or depletion. The tape recorder has its own button, motor, hiss and speech treatment. The [event map](docs/audio/AUDIO_EVENT_MAP.md) records the owners, cue IDs and lifecycle rules.

Footsteps retain their movement-based dispatch and authored enemy noise radii. Crane's steps and breath follow his world position. The Shallows publish movement audio from actual steps, with an interval-limited exhale and a single retreat splash at dawn. The existing Drowned observation, generator and beacon rules continue to own gameplay.

## Adaptive score and mixer

The score consists of locally synthesized bowed textures, restrained tension pulses, selective story stingers and the Crane motif in the farewell layer. Morning and the daylight exploration mix leave space for the environment. Reading, hiding, submersion and pause take priority. An explicit player-spotted event permits brief pressure without providing the actor's position through music. The theme enters after the existing revelation and sunrise beats. Scene entry clears the previous score and acoustic state.

The existing Master, Voice, Radio, SFX, Ambience, Music and UI buses remain in use, with the Body, Thomas Crane and The Drowned subgroups. Eleven additional mixer snapshots cover campaign stages and interruption states. The existing room-sensitive fades and low-pass filtering follow the listener's location. The soundstage uses Unity's standard stereo and 3D distance audio. Dialogue ducking trims the beds while keeping the SFX bus available. The Voice slider also trims spoken transmissions independently of the device static slider. Night listening and subtitles use the existing save/preferences route.

Long stereo beds stream, short mono one-shots use PCM, and longer one-shots and mechanism loops use compressed-in-memory settings. Existing voice pooling reserves room for important one-shots. The supported mechanisms use owner-scoped loops, with fade targets on owner disable and scene transition.

## Actual Unity audio evidence

These are listener-output excerpts from offline Play Mode in a distinct Unity product profile. They were captured from the running game at 44.1 kHz stereo. Automated waveform analysis and speech recognition were available. Subjective headphone and ordinary-speaker listening remain pending.

| Excerpt | Scenario |
| --- | --- |
| [Morning ferry](docs/reference-previews/audio-production/01-morning-ferry.wav) | Act 1 New Game, Boatman's warning and local ferry sounds |
| [Storm and generator](docs/reference-previews/audio-production/02-storm-and-generator.wav) | Live Act 3 generator failure and failed restart |
| [Investigation tape](docs/reference-previews/audio-production/03-investigation-tape.wav) | Act 4 device playback and transport cues |

The delivered captures recorded normalized sample peaks of 0.2239, 0.4101 and 0.2924. They sampled up to 7, 16 and 19 playing sources respectively against a configured real-voice limit of 32. An earlier investigation take sampled 23 playing sources. The editor cue validator measured 2.95 MiB of imported clip objects. Streaming-buffer memory and audio DSP CPU remain open measurements.

Offline recognition returned the full generator restart guidance from the mixed capture. It recognized Marta's greeting and most of the tape with substitutions around the name and the word “tower.” It also recognized the Boatman's warning in the opening excerpt with word substitutions. These are useful points for a listening review.

## Regression and completion status

| Check | Result |
| --- | --- |
| Unity compilation and audio validation | Unity 6000.6.6f1 compiled the runtime and editor code. The catalog, waveforms, spatial routing, footsteps, and beat-order checks passed. |
| Voice and mixer loading | All 65 voice assets have a clip binding. The new campaign snapshots import correctly. |
| Focused Play Mode | Morning mix and one listener, fuse action cues, generator sputter and blackout, exact restart voice, processed tape binding, transport actions, pause and saved options passed. |
| Canonical campaign and movement | All 34 scripted canonical beats and the movement/enemy regression passed. The legacy audio system regression reported zero errors. |
| Input-driven mechanics | Generator restart, emergency crank rhythm and hold, and Act 4 investigation through the diary checkpoint passed. |
| Live enemy interruption | The pursuit, catch, Retry and resumed crank check passed. |
| Scene regeneration | Main Menu and all five acts rebuilt in the disposable project. |

The test project has a distinct product and save profile. The isolated runs used offline fallback. The focused fixture passed again after regeneration, including the audibly active voice routes and non-clipping capture checks. Run logs are `/tmp/lh-audio-production-recapture.log`, `/tmp/lh-audio-production-regression.log`, `/tmp/lh-audio-production-minigames.log`, `/tmp/lh-audio-production-retry.log` and `/tmp/lh-audio-production-rebuild.log`. The previous hand-posture polish report was absent from the working tree. The review used the Daniel integration report, existing mini-game evidence, and current hand and interaction code.

## Remaining sound work

Sound texture, emotional delivery, very short phrases and dialogue balance still need subjective review. There are eight inherited file copies at or near digital full scale in the source inventory, all flashlight-switch or foghorn files. The captured runtime excerpts stayed below full scale. Clean masters are available for the new deliveries. Some retained takes have only their earlier processed master. The alternate Crane voice is wired to the applied form and awaits an approved in-campaign presentation check.

## Changed files and reproduction

- Runtime integration changes are in Audio, Voice, UI, the cue-producing props and the existing save/options data.
- The resource mixer, cue catalog, cue bindings and voice database are updated. Existing GUIDs were retained for the in-place sound replacements.
- The production tools live in [tools/audio](tools/audio). The [production cue index](tools/audio/production-cues.json) gives each installed target path and checksum. The clean takes and audition recordings live under tools/audio/reference. The full sound masters can be recreated outside Assets using the deterministic recipes.
- Scene builders keep the existing cue owners and shared mixer. The mixer and voice builders also author the new snapshots and the exact-match live lines.

## Manual verification

1. In a test save, start New Game and listen to the ferry, dock, first foyer and radio. Check the Boatman's before-dark warning and compare the Voice and Radio sliders separately.
2. In Acts 2 and 3, walk on wood, stone and wet surfaces, observe the Shallows, hide, then compare the storm beds and the delayed thunder. Check generator failure and restart, crank taps and hold, and partial pour cancellation.
3. In Act 4, let Marta's line start, press STOP, replay, then switch off the recorder. Check her words and the device location from the room entrance and the operating position. Read the diary and Retry or Continue.
4. Finish the original beacon hold, dawn retreat, shoreline and departure. Compare normal and Night listening with headphones and speakers. Verify subtitles toggle without changing audible dialogue.
5. For the batch audio fixture, use a disposable product name ending in Audio Production QA and run TheLightHouse.Editor.AudioProductionValidation.Run with -batchmode -executeMethod. The fixture writes a New Game save and emits WAV captures to evidence/audio-production.
