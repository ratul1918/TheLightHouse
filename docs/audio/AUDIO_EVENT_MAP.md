# Campaign audio event map

| Gameplay owner or event | Runtime audio | Lifecycle |
| --- | --- | --- |
| AtmosphereController, StormAudioChanged | Sea, wind, gulls/birds, indoor/outdoor rain, investigation bed and window vibration | The available weather milestone drives target gains. Existing pooled loops crossfade. |
| StormController, LightningAudioRequested | Local travel-delayed thunder | Listener room chooses the sound at arrival. The authorized Act 3 thunder also drives the existing noise mask. |
| Boatman arrival and departure coroutines | Engine, hull wash, mooring rope and the foreground warnings | World sources follow the boat. Movement end or owner disable releases both loops. |
| FootstepSystem | Wood, stone, metal, sand, shallow water, wet stone and gravel variants. Walk, sprint, crouch, takeoff and landing | The movement and surface systems retain their existing noise events and radii. |
| StalkerAI and CraneForms | Drag steps, stair warning, wet breath and applied-form breathing | Tracks the authoritative actor. Retreat releases the presence loop. |
| DrownedManager, FigureAdvanced, DawnReached | Actual-step shuffle, interval-limited exhale and a group retreat splash | Movement publishes footsteps and voice pulses. The observed figure does not emit new progression cues. The finale uses one group retreat sound. |
| FusePanel | Hinge, pull, seat, switch, fault and live relay | Accepted actions and actual faulty states produce separate cues. |
| FuelStorageLock | Wheel detent, blocked shackle and released lock | The attempted or changed mechanism chooses the cue. |
| Generator | Motor idle, sputter, shutdown and failed starter | The original generator timer owns failure. Gameplay noise remains the original event. |
| CrankStation | Gear and chain loops, rhythm click and single-channel effort | Motion drives pitch and gain. A strain reaction goes through the subtitle queue. |
| LanternInteract | Cap, start stream, sustained transfer and release | Transfer must be positive. Completion, cancel and depletion release the loop. |
| Radio or RadioSignalTracker | Power switch, tuning detents, independent noise and voiced transmissions | The tracker sets static gain according to tuning strength. |
| RecordedTransmitter | Transport switch, reel movement, hiss and tape-specific voice | Device sound follows accessible playback. STOP/POWER ends speech through the existing subtitle queue. |
| Documentary evidence and locked doors | Paper and ledger handling, key pickup, door latch, turn and slam | Existing interaction owners and document reader events retain authority. |
| MusicDirector and AudioMixState | Unease, tension, exposed-threat and farewell stems with selective beat stingers | Scene change resets state. Hiding, reading, submersion and Pause override the music state. |
| GameSettingsManager and SubtitleUI | Volume sliders, saved Night listening, captions and speech timing | Reduced-range mode trims environmental beds and stronger pooled SFX. Dialogue keeps its existing queue, timing and fallback. |

The runtime mixer is Assets/_Project/Resources/GameAudioMixer.mixer. It keeps Master, Voice, Radio, SFX, Ambience, Music and UI, with existing Body, Thomas Crane and The Drowned groups. The normal, hiding, reading, storm, finale and underwater snapshots remain available. Authored campaign snapshots add morning, daylight, sunset, night rain, stalking, severe storm, generator failure, pursuit, investigation, sunrise and pause. The [production cue index](../../tools/audio/production-cues.json) records each delivered clip path and content checksum.

Campaign builders serialize Play On Awake off on clipless sources owned by triggered playback. Assigning a clip, enabling a loop, or using custom procedural audio remains an explicit authoring choice. Cue and mixer ownership follow the table above.
