# Encounter QA and recording index

## Method

Unity 6000.6.6f1 Editor on Metal, isolated project copy and guest save directories. The input harness used keyboard and mouse events, Continue with previously earned saves, actual world focus, station controls and Retry. It reads state for routing and timing. No invulnerability, hostile actor warps or forced objective flags in the listed campaign video runs. A separate fixture suite does stage positions and individual systems. None of this is human acceptance.

The 1280 × 720 recordings use a 30 Hz simulation capture clock, UI capture and the game’s AudioRenderer mix at 44.1 kHz. The Editor window itself reported 640 × 480. H.264 and AAC streams were decoded without desktop audio playback. The capture clock, image writes and QA sampling invalidate frame-rate benchmarking. A 30 FPS file does not certify 60 FPS gameplay.

## Evidence

Files are in [Encounters](LIGHTHOUSE_PLAYER_REVIEW/Encounters). See the [time index](LIGHTHOUSE_PLAYER_REVIEW/Encounters/Encounter-log.txt) for event order. Runs span incremental revisions. The refreshed Downloads archive retains the older full Act I and IV recordings and customization still. Its other campaign videos and focused extras are new. Only the Act IV recognition clip represents new Act IV gameplay.

| File | Input and observed outcome |
|---|---|
| [Night](LIGHTHOUSE_PLAYER_REVIEW/Encounters/night.mp4) | Act II start, seed 29. Pickup, quiet cellar departure, patrol at 42.57 s, sound investigation at 72.27 s, Hunt at 72.30 s, generator locker, breath and knocks. Seven beats, zero deaths, Act III start saved with 85 HP, torch, axe and fuel. The camera does not continuously frame the roaming actor. |
| [Storm](LIGHTHOUSE_PLAYER_REVIEW/Encounters/storm.mp4) | From A3-B02. Spiral to generator and back to lantern. Pursuit breaks and restarts. One Gear Factory reward commit. Cabinet check at 119.77 s. Power Rush interruptions at 124.33 and 134.53 s. HUD 100 → 75 → 50 → 10 then fatal at 135.30 s. Retry at 137.40 s and subsequent Act IV transition. This clip predates the added text warning. |
| [Guard and counter](LIGHTHOUSE_PLAYER_REVIEW/Encounters/parry.mp4) | Act II from earned A2-B03, alternate seed 73. Guard at 16.97 s retains 100 HP, stamina falls to 85. HeavyHit cue at 17.40 s on follow-up, Retreat still active at 19.70 s. Unprotected hits at 22.00 and 24.70 s. Earlier counter.mp4 exposed an initial overlap miss and is excluded from the ZIP. |
| [Evasion and locker](LIGHTHOUSE_PLAYER_REVIEW/Encounters/escape.mp4) | Seed 73. Backing away from 20.90 to 22.10 s preserved 100 HP. Entering the locker in sight at 22.77 s triggered inspection. In the first test Crane stood on the exit point. After a stopping-distance fix the horizontal distance was 1.09 m when the locker opened at 24.37 s. The next unguarded hit at 25.10 s cost 15 HP. |
| [Ladder](LIGHTHOUSE_PLAYER_REVIEW/Encounters/guard.mp4) | Seed 73, Act III start from the night run. Equipped axe, Climb Down at 11.20 s, courtyard prompt at 29.60 s. Axe available again. Crane took the stairs. The ZIP includes the first 31 seconds. No simultaneous mount attack observed. |
| [Recognition](LIGHTHOUSE_PLAYER_REVIEW/Encounters/recognition.mp4) | A4-B04 save, walked to photo, A4-B05 then Idle at 19.80 s. Memory released controls. This does not show a strike in progress at revelation. |
| [Dawn](LIGHTHOUSE_PLAYER_REVIEW/Encounters/dawn.mp4) | Act V start through credits to menu, six beats, no deaths. Held beacon with assist, 14 actors at intervention, dawn at 133.27 s, natural shoreline trigger, farewell and departure. |

[Root tracking](LIGHTHOUSE_PLAYER_REVIEW/Encounters/Drowned-tracks.csv) shows all 14 starting at y −2.96 m, reaching y ≥0.15 m, then returning below −2.95 m. Maximum adjacent displacement was 0.069 m. Minimum root separation with both above −1.6 m was 1.043 m. This does not test every boot, garment, camera angle or submerged mesh. The latest visible beacon recoil and cover-entry refinements came after the longer recordings.

## Automated results

- Campaign verifier passed 34 beats, six transitions, 29 objectives, death and Retry, epilogue and ending. Watch guidance passed 34 cursors. Movement and AI passed 60/60, including isolated wall, closed slab, trigger, rear, reach, floor, cone and open path queries.
- Save hardening passed three slots, corruption, fallback, failed writes, checkpoint and restart, offline cloud logic and timing race. Audio validation passed. No live cloud or multiplayer claim.
- Physical mini-game suite passed 13/13 on rerun. The initial run exposed a test checking stale generator prompt text and an obsolete recorder STOP shortcut. The revised fixture checks generator state and drags the archive fragments before confirming playback. A courtyard overlay teardown null reference was fixed. The suite includes staged conditions and is not a full playthrough of each challenge variant.
- Maven ran 24 tests, zero failures, errors or skips. No live PostgreSQL, WebSocket, companion or challenge client acceptance in this pass.
- Unity Editor QuickSearch produced an indexing ArgumentOutOfRangeException during multiple starts. Rendering logs also report punctual-light shadow atlas reductions. Neither was counted as a successful test. Graphics presets were unchanged.

## Remaining acceptance

The videos do not verify sustained 60 FPS, a single uninterrupted five-act run, uninterrupted hostile contact from the generator to the gallery, a contested ladder escape, every grip and foot contact, a timed failed guard on every difficulty, prolonged safe regeneration, every warning under interruption, all device reward races, or post-reveal protection against every pending attack. The ladder clip shows very dark hands. The axe can fill the foreground at close contact. More live observation is needed for doorway clearance, prolonged patrol stalls and visual approval of the softened intervention views. No standalone build or publication.
