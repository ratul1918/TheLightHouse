# Campaign audio event map

| Gameplay owner or event | Runtime audio | Lifecycle |
| --- | --- | --- |
| AtmosphereController, StormAudioChanged | Swell, shore wash, wind, canopy, daylight gulls, indoor/outdoor rain and nearest window | The available weather milestone drives target gains. Existing pooled loops crossfade. |
| StormController, LightningAudioRequested | Local travel-delayed thunder | Listener room chooses the sound at arrival. The authorized Act 3 thunder also drives the existing noise mask. |
| Boatman arrival and departure coroutines | Engine, hull wash, mooring rope and the foreground warnings | World sources follow the boat. Movement end or owner disable releases both loops. |
| FootstepSystem | Interior timber, dock planks, stone, concrete, metal, sand, shallow water, wet stone, grass, mud and gravel. Walk, sprint, crouch, takeoff, landing and a soft stop | The movement and surface systems retain their existing noise events and radii. |
| CampaignSoundscape | Daniel’s close breaths on Body | Observe stance, stamina, health, composure, Drowned pressure and concealment. Leave room during held breath, cinematics and foreground speech. |
| StalkerAI and CraneForms | Human or saltwater breath on Thomas Crane | The source follows the moving actor. The applied form selects the next sample after the previous breath finishes. Recognition favors the human bank. |
| DrownedManager, FigureAdvanced, ShoreWake, DawnReached | Wet steps, wading, surface breaks, four exhale variants and retreat | The pool rate-limits all exhale requests. These sounds grant no advances. Retreat retains the existing group sound. |
| FusePanel | Hinge, pull, seat, switch, fault and live relay | Accepted actions and actual faulty states produce separate cues. |
| FuelStorageLock | Wheel detent, blocked shackle and released lock | The attempted or changed mechanism chooses the cue. |
| Generator | Motor idle, sputter, shutdown and failed starter | The original generator timer owns failure. Gameplay noise remains the original event. |
| CrankStation | Gear and chain loops, rhythm click and single-channel effort | Motion drives pitch and gain. A strain reaction goes through the subtitle queue. |
| LanternInteract | Cap, start stream, sustained transfer and release | Transfer must be positive. Completion, cancel and depletion release the loop. |
| Radio or RadioSignalTracker | Power switch, tuning detents, independent noise and voiced transmissions | The existing dial and distance drive the carrier, receiver band and preview gain. A single preview yields to the dialogue queue and ends on exit. The story signal still uses the original threshold. |
| RecordedTransmitter | Transport switch, reel movement, hiss and tape-specific voice | Device sound follows accessible playback. STOP/POWER ends speech through the existing subtitle queue. |
| Documentary evidence and locked doors | Paper and ledger handling, key pickup, door latch, turn and slam | Existing interaction owners and document reader events retain authority. |
| MusicDirector and AudioMixState | Pressure, pursuit and short farewell stems with accents at A3-B02 and A5-B03 | Scene change resets state. Hiding, reading, submersion and Pause override the music state. |
| Pickup, KeyItem, FamilyPhoto and MealTable | Material contact on collection or examination | Toast, hover and checkpoint requests stay silent. Journal page selection plays its own paper movement. |
| ArcadeChallenge and MiniGameScreen | Physical device cues from accepted actions | The puzzle and reward owners keep all game-state changes. |
| GameSettingsManager and SubtitleUI | Volume sliders, saved Night listening, captions and speech timing | Reduced-range mode trims environmental beds and stronger pooled SFX. Dialogue keeps its existing queue, timing and fallback. |

The runtime mixer is Assets/_Project/Resources/GameAudioMixer.mixer. It keeps Master, Voice, Radio, SFX, Ambience, Music and UI, with existing Body, Thomas Crane and The Drowned groups. The normal, hiding, reading, storm, finale and underwater snapshots remain available. Authored campaign snapshots add morning, daylight, sunset, night rain, stalking, severe storm, generator failure, pursuit, investigation, sunrise and pause. The [production cue index](../../tools/audio/production-cues.json) records each delivered clip path and content checksum.

Campaign builders serialize Play On Awake off on clipless sources owned by triggered playback. Assigning a clip, enabling a loop, or using custom procedural audio remains an explicit authoring choice. Cue and mixer ownership follow the table above.
