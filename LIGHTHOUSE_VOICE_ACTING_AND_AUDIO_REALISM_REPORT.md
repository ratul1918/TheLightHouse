# The LightHouse · Voice acting and cinematic audio

**17 December 2026 · Unity 6000.6.6f1, macOS, Apple M3 · Human listening approval pending**

[Open the comparison player](docs/reference-previews/voice-realism/index.html) in a local browser. Start with the warning, the failed generator and the shoreline. Switch A/B at the current time or replay from the beginning when line lengths differ. “Isolated take” removes the environment. The longer comparison shots include story spoilers.

## What changed

All 48 distinct scripted speech performances were replaced across the five acts. The four main voices were synthesized locally. There was no human recording session, actor imitation or paid external synthesis call. Existing IDs, dialogue, subtitle wording, progression, character rigs and animation clips remain intact. The player needs no speech model or network connection.

| Role | New speech takes | Performance direction and limitations |
| --- | ---: | --- |
| Daniel Hale | 35 | Short opening question, guarded self-talk, gasps in the generator failure and a long pause before identifying his father. The distressed generator take has separate voice direction and may shift timbre. |
| Boatman | 5 | Low, rough-edged delivery. The warning separates the lamp instruction from the personal warning. The closing reply is shorter. Check the accent for consistency. |
| Marta | 7 | Direct and composed. Urgency comes from shorter pauses. The live receiver and hidden tape share the same arrival performance. |
| Thomas Crane | 1 | His one distinct intelligible line is the farewell. The prior lullaby melody survives in the hum. The final phrase is a soft falling reading, with limited sustained singing. |
| Drowned | 0 scripted | Four waterline breaths and two revised whispers use uneven air, near-submerged pitch, resonant tones and short reflections. No new words or narrative cues. |

The [dialogue master](docs/audio/DIALOGUE_MASTER.csv) covers 65 bound voice assets, nine sound captions and the tape alias. **No unbound scripted lines or missing catalog clips were found.** Twelve nonverbal entries changed, including four hum treatments. The farewell alias and arrival tape were rebuilt. The existing drag step, lure song, crank grunt and landing remain. The catalog contains alternate takes that the normal story route may never select.

The [line comparison](docs/audio/VOICE_COMPARISON.csv) includes both source and installed transcription results. The [asset inventory](docs/audio/AUDIO_ASSET_INVENTORY.csv) measures all 280 project audio files. The original direction used fixed Kokoro presets. Recurrent issues included evenly stressed warnings, limited changes under exertion, breath loops, and receiver filtering baked into the dialogue. These are listening observations. Automated measurements cannot establish whether a voice feels human.

## Source quality and processing

The selected [clean mono masters](tools/audio/performances/masters) are native 24 kHz PCM24. The raw audition files preserve their original pre-roll and tails. The installed takes use 24 kHz PCM16 WAV, mono import, Unity quality 0.8 and importer normalization off. There is no claim of 48 kHz source detail. Both the original and replacement dialogue were 24 kHz. The resulting changes come from performance, editing and mixing.

| Measurement for 48 distinct lines | Before | After |
| --- | ---: | ---: |
| Aggregate duration | 142.54 s | 144.07 s |
| Per-line integrated loudness | −24.12 to −17.25 LUFS | −21.00 to −19.50 LUFS |
| Standard deviation of line loudness | 1.49 LU | 0.37 LU |
| Highest decoded sample peak | −1.62 dBFS | −2.42 dBFS |

Measurements use pyloudnorm on decoded mono files, one measurement per line, with equal weight per line. Peaks are sample peaks. A source inventory warning remains on six pre-existing flashlight switch copies and one decoded foghorn. They were outside the voice pass. Check them in a full mix before release.

[Qwen3-TTS VoiceDesign](https://huggingface.co/Qwen/Qwen3-TTS-12Hz-1.7B-VoiceDesign) supplied the original character references and the separately directed distress take. [Qwen3-TTS Base](https://huggingface.co/Qwen/Qwen3-TTS-12Hz-0.6B-Base) conditioned the other 43 takes on this synthetic cast. Both upstream cards list Apache-2.0. The [casting guide](docs/audio/VOICE_CASTING_GUIDE.md) records the exact MLX 4-bit revisions, reproduction steps and library versions. Model licensing does not establish rights to all pre-existing project sounds. The new breaths layer fragments of the synthetic performances, sometimes across roles, with the project’s existing hum. They are designed effects.

The [generation script](tools/audio/performances/generate.py) uses the canonical line sheet, per-role reference audio, seeds and selected punctuation edits. [Mastering](tools/audio/performances/master.py) trims silence, removes a sound after “Harrow Rock,” filters rumble, balances loudness and soft-limits peaks. It adjusts Marta’s greeting and the final vocal for pacing. [Breath processing](tools/audio/performances/foley.py) leaves the original hum sources available for reconstruction. The [cinematic cue sheet](docs/audio/CINEMATIC_VOICE_RECORDING_SCRIPT.md) lists installed durations.

Offline transcription matched the normalized script on 42 of 48 raw takes and 42 of 48 installed takes. Review the six flags by ear. They cover “light’s on,” two instances of “Harrow Rock,” “a leash,” “cellar” and the board’s “Assign” versus “assigned.” The tower pronunciation and ledger inflection merit particular attention. No subtitle was rewritten to accommodate recognition errors.

## Playback and staging

- **Receiver** — Live Marta speech goes to a dedicated emitter with a high-pass moving from 1100 to 245 Hz, a low-pass from 1480 to 4200 Hz, light distortion, a low-level 16 ms echo, key clicks and a short gain dip. Wall occlusion can narrow the band further. The dial and transmitter distance control clarity, static and pitch. The preview yields to the foreground queue. Recovery and leaving the device release it. The original tolerance and story signal own completion. The tape has its own flutter, saturation, hiss and transport.
- **Body** — Walking, sprinting, low stamina, injury, hiding and threat select spaced breaths on the Body route. Held breath, cinematics and spoken lines inhibit new reactions. The Boatman uses his own spatial emitter. Crane’s moving source alternates variants with irregular pauses. The form and recognition state select the next bank. The Drowned share an exhale cooldown. No extra AI noise is sent.
- **Rooms** — The existing coastal, house, stair, cellar, storm and dawn snapshots remain. The generator room gets its own reflection decay. Dialogue ducks music and ambience by 4 dB with another 1.6 dB for intimate recognition and Crane lines. Weather and footsteps can still mask quiet consonants. The ending retains the existing weather transition, ocean, melody and silence.
- **Faces** — Seven Sculta speech tracks were realigned with PocketSphinx, including the two IDs for the closing line. The facial clock reads the playing source sample position where available. Lip pressure reduces jaw aperture. The Boatman holds gaze longer, and his warning nod now falls near “don’t.” Subtitle duration follows the recording plus the existing 240 ms tail. The 48-second voyage remains intact inside a 51-second capture.


## Listening comparisons

The [local player](docs/reference-previews/voice-realism/index.html) has 13 selections. The table links directly to each pair. For production dialogue at source level, select the isolated take in the player. The Thomas encounters use nonverbal breath comparisons because the script gives him no conversation in those scenes. The isolated tracks are examples from the relevant banks. They do not imply that a specific random variation can be heard in every shot.

| Selection | Original | Revised |
| --- | --- | --- |
| 01 Daniel Normal Dialogue | [Before](docs/reference-previews/voice-realism/01_Daniel_Normal_Dialogue-before.mp4) | [After](docs/reference-previews/voice-realism/01_Daniel_Normal_Dialogue-after.mp4) |
| 02 Daniel Fear And Exhaustion | [Before](docs/reference-previews/voice-realism/02_Daniel_Fear_And_Exhaustion-before.mp4) | [After](docs/reference-previews/voice-realism/02_Daniel_Fear_And_Exhaustion-after.mp4) |
| 03 Boatman Conversation | [Before](docs/reference-previews/voice-realism/03_Boatman_Conversation-before.mp4) | [After](docs/reference-previews/voice-realism/03_Boatman_Conversation-after.mp4) |
| 04 Boatman Final Warning | [Before](docs/reference-previews/voice-realism/04_Boatman_Final_Warning-before.mp4) | [After](docs/reference-previews/voice-realism/04_Boatman_Final_Warning-after.mp4) |
| 05 Radio Operator Clean | [Before](docs/reference-previews/voice-realism/05_Radio_Operator_Clean-before.wav) | [After](docs/reference-previews/voice-realism/05_Radio_Operator_Clean-after.wav) |
| 06 Radio Transmission And Tuning | [Before](docs/reference-previews/voice-realism/06_Radio_Transmission_And_Tuning-before.mp4) | [After](docs/reference-previews/voice-realism/06_Radio_Transmission_And_Tuning-after.mp4) |
| 07 Thomas Normal Voice | [Before](docs/reference-previews/voice-realism/07_Thomas_Normal_Voice-before.mp4) | [After](docs/reference-previews/voice-realism/07_Thomas_Normal_Voice-after.mp4) |
| 08 Thomas Supernatural Voice | [Before](docs/reference-previews/voice-realism/08_Thomas_Supernatural_Voice-before.mp4) | [After](docs/reference-previews/voice-realism/08_Thomas_Supernatural_Voice-after.mp4) |
| 09 Father Memory | [Before](docs/reference-previews/voice-realism/09_Father_Memory-before.mp4) | [After](docs/reference-previews/voice-realism/09_Father_Memory-after.mp4) |
| 10 Father And Son Recognition | [Before](docs/reference-previews/voice-realism/10_Father_And_Son_Recognition-before.mp4) | [After](docs/reference-previews/voice-realism/10_Father_And_Son_Recognition-after.mp4) |
| 11 Drowned Vocalizations | [Before](docs/reference-previews/voice-realism/11_Drowned_Vocalizations-before.mp4) | [After](docs/reference-previews/voice-realism/11_Drowned_Vocalizations-after.mp4) |
| 12 Final Farewell | [Before](docs/reference-previews/voice-realism/12_Final_Farewell-before.mp4) | [After](docs/reference-previews/voice-realism/12_Final_Farewell-after.mp4) |
| 13 Complete Opening Cinematic | [Before](docs/reference-previews/voice-realism/13_Complete_Opening_Cinematic-before.mp4) | [After](docs/reference-previews/voice-realism/13_Complete_Opening_Cinematic-after.mp4) |

### Evidence provenance

The before material uses the preceding [final-wake captures](docs/reference-previews/final-wake/index.html) from the project before this voice pass, plus fresh captures of the previous tuning and generator behavior. The clean comparison uses the earlier dry reference and the new dry runtime greeting. Some prior videos are excerpted and re-encoded. The new videos use Unity Editor Play Mode, with the game mixer and image sampled together. No voice was dubbed onto video. These are staged gameplay captures. The restart case requests the actual line and publishes a low-stamina event. The radio sweep drives tuning directly. Encounter checks move the player to follow Crane. The waterline shot uses a review camera and the player listener. The complete crossing is a continuous game-camera take.

The Bluetooth call route was providing 16 kHz mono, limiting reproducible frequencies to 8 kHz. Offline capture now validates stereo at 44.1 or 48 kHz, attempts to initialize the mixer and rejects unsupported or drifting output. The test copy requested 48 kHz with a 512-sample buffer. The built-in output negotiated 44.1 kHz stereo. The original Mac output was restored after recording. The recorder does not change the operating system device. The editor test copy used separate product names and isolated saves.

- All 24 MP4s decoded at 1280 × 720, 24 fps, 44.1 kHz stereo. Largest audio/video duration difference was 21 ms. Highest decoded after sample was −8.26 dBFS. See [stream measurements](docs/reference-previews/voice-realism/streams.csv).
- Across the 11 measured onsets, matching waveforms against the [Unity events](docs/reference-previews/voice-realism/voice-cues.csv) gave absolute offsets of 0.07–22.45 ms and correlations of 0.915–0.980, rounded. These cover the crossing, generator guidance, memory and farewell including the hum. The radio and dynamic creature effects are outside the dialogue correlation test. See [synchronization](docs/reference-previews/voice-realism/synchronization.csv).
- The additional live listener WAVs are [ferry](docs/reference-previews/voice-realism/01-morning-ferry.wav), [storm and generator](docs/reference-previews/voice-realism/02-storm-and-generator.wav) and [Act 4 tape](docs/reference-previews/voice-realism/03-investigation-tape.wav). These came from the audio fixture before the last moving-source adjustments. It observed 7, 17 and 21 active sources respectively, with a configured 32 real voices. It reported file peaks of 0.153, 0.384 and 0.220. Source counts alone cannot establish frame time.
- Captured motion traces cover the [Boatman](docs/reference-previews/voice-realism/01-Boatman-controls.csv), [Crane in memory](docs/reference-previews/voice-realism/02-Crane-memory-controls.csv) and [Crane at the shore](docs/reference-previews/voice-realism/03-Crane-farewell-controls.csv). All 40 automated trace checks passed, including both eyelids, independent gaze, matching Crane skins, dental articulation, lip closure on “lamp,” and T, vowel and M in “Time.” Daniel’s speech did not open Crane’s mouth. These tests cannot certify likeness, emotional expression or the alignment of every phoneme.

### Automated validation

[Selected test output](docs/reference-previews/voice-realism/regression.txt) includes the following Editor results.

| Check | Result |
| --- | --- |
| Story and movement | 34 beats, six transitions and movement/AI checks passed. Repeated on the final runtime code. |
| Cinematic controls | Opening pause, dialogue order, camera transfer, skip, customization, difficulty, fallback subtitle timeout and Continue at dock passed. |
| Physical interactions | Fuse, fuel, ignition, live radio keyboard tuning, Crane pursuit/catch/Retry and 14 advances under weak beacon passed. The captured dial sweep sent exactly one signal. |
| Crane and saves | Alternate breath selection, normal recovery, hostile pursuit interrupted by the photo, saved protection, intervention, farewell, dawn retirement and ending Continue passed. The final Crane fixture also passed after the moving-source changes. |
| Audio | All 65 entries bound. Mixer snapshots, one listener, generator guidance, tape identity, STOP/PLAY/power, accessibility and pause/resume passed. |
| Scene regeneration | Rebuilt all five acts only in the disposable project. The 34 beats, transitions and movement/AI validation passed again. Production scenes were left alone. |
| Player | Local Chrome checked the 13 selections, 48 comparison media choices, A/B seeking during playback and paused frame stepping. |

The first audio fixture runs exposed a missing story document in the disposable copy and a test that tried to operate the tape before unlocking it. The fixture now supplies the two existing page signals and checks that STOP is available. No runtime gate was relaxed. The isolated Editor also logged an indexing exception in UnityEditor.Search.SearchDatabase on startup. The affected Play Mode fixtures finished with passing assertions and exit status zero after the setup corrections. Earlier low-rate captures and rejected takes are excluded.

The final moving-source revision was exercised by new Play Mode captures of the ferry, generator, tuning, Crane encounters and Drowned, plus repeat campaign and Crane checks. The remaining checks above were performed during the pass. No standalone build, standalone timing, sustained 60 FPS, full interactive five-act playthrough or human approval is claimed. Quality presets, story and save formats, backend, network code and gameplay input bindings were left unchanged.

## Human listening and visual acceptance

Listening review found the new warning leaves the final words audible after the breath. In the storm recording, exertion follows the line even during a sound caption. The tuned preview reveals the latter part of Marta’s message. Some ambient impacts still compete with her. Crane’s transformed breathing can be difficult to distinguish in the storm, and the Drowned share breath material. Compare the isolated variants before raising the mix. Full human sign-off remains open.

- [ ] Listen to the complete crossing on headphones and speakers. Check the Boatman’s age, accent, warning, eye contact and lip closures against Daniel’s question.
- [ ] Compare Daniel’s calm, distressed and recognition takes for identity, stress, fatigue and restraint. Resolve the six transcription flags.
- [ ] Sweep the dial slowly and quickly, leave it mistuned, return to it and stop the hidden tape. Confirm speech clarity, directional placement and absence of duplicate playback.
- [ ] Check walking, sprinting, injury, hiding and held breath during a continuous pursuit. Listen for repeated breaths or masking.
- [ ] Verify that the normal and transformed breath suggest the same person. Check Drowned emergence and retreat at game distance.
- [ ] Watch the photograph, recognition and farewell at full speed. Judge timing, emotion and whether the final line needs a sung pickup.
- [ ] Repeat at normal and night settings with captions on and off. Check the legacy switch and foghorn peaks. Keep release performance acceptance separate.
