# Final objective matrix

Times locate first trigger callbacks in the [continuous run](LIGHTHOUSE_PHASE13EF_GALLERY/Journey.mp4). They are recording positions rounded down to whole seconds. A physical action, its checkpoint and the next line of dialogue can occur at different times. See [event receipts](LIGHTHOUSE_PHASE13EF_GALLERY/events.tsv) and the [walkthrough](LIGHTHOUSE_FIVE_ACT_MISSION_FLOW.md).

| Beat | Discovery | Trigger | Result | Film |
|---|---|---|---|---|
| A1-B01 | Ferry at dawn | New game begins and Intro completes. | Player look; boatman sequence. | 00∶27 |
| A1-B02 | Boatman's warning | Daniel reaches the dock marker. | Player movement; island path; objective to reach tower. | 01∶16 |
| A1-B03 | Unlocked tower | Front door is opened. | Tower ground floor; meal and radio interactions. | 01∶23 |
| A1-B04 | Hot meal | Player inspects the warm meal. | Context clue; radio call becomes available. | 01∶27 |
| A1-B05 | Marta knows Daniel | Player operates the radio after A1-B04. | Lamp room access; objective to light the lamp. | 01∶29 |
| A1-B06 | First light | Lamp reaches `FuelLit` before the dusk deadline. | Night state; fuel drain; Act 2 eligibility. | 03∶24 |
| A2-B01 | Fuel runs low | Lamp fuel crosses the low threshold during Night. | Investigate the sound via the keeper’s house cellar door. | 04∶39 |
| A2-B02 | Shanty below | Player enters the cellar audio zone. | Shanty clue; deeper cellar route. | 05∶18 |
| A2-B03 | Footprints with no return | After A2-B02, the player focuses and inspects the final print. | Activate Crane at the baked spawn. Leave via the cellar stairs. | 05∶19 |
| A2-B04 | Hunted by sound | After A2-B03, Crane accepts player-generated noise with a complete navigation path. | Track sightings in the shallows, including earlier ones. | 05∶46 |
| A2-B05 | Figures in the shallows | Player observes a Drowned figure and then looks away long enough for one advance. | Retreat to cover while the approach continues. | 05∶46 |
| A2-B06 | Knocking | A figure reaches the front door after A2-B05. | Escalating door-knock sequence; objective not to open the door. | 05∶55 |
| A2-B07 | Hide success | After the committed knock sequence ends, remain hidden and uncaught through a fresh breathing interval. | Act 3 transition. | 06∶22 |
| A3-B01 | Storm breaks | A2-B05 is complete and the player returns to the lamp room. | Storm state; heavy weather builds toward the generator failure. | 06∶23 |
| A3-B02 | Generator dies | Storm timer expires or the authored lightning strike occurs. | Generator disabled; lamp decay; crank interaction. | 06∶29 |
| A3-B03 | Hand-cranked light | Player completes the first effective crank stroke. | Crank-power loop; loud crank noise events. | 08∶28 |
| A3-B04 | Darkness advances them | Lamp reaches `Failing` or `Extinguished`, causing a Drowned advance. | Sustained lamp-versus-noise pressure; Act 4 clue access; Crane’s supernatural presentation and darkness checkpoint. | 08∶42 |
| A3-B05 | Restart fails | Generator restart is attempted after A3-B02. | Confirms generator is permanently flooded this act. | 08∶13 |
| A3-B06 | Crane on the stairs | Crane pauses during a climb after A3-B03. | Footstep warning; lantern-room hiding pressure. | 08∶43 |
| A3-B07 | First pulse | High charge is held long enough to pulse after A3-B03. | Demonstrates the lighthouse leash. | 08∶52 |
| A3-B08 | Courtyard filling | Configured number of figures reach courtyard path ends after A3-B04. | Courtyard warning. | [Separate Continue](LIGHTHOUSE_PHASE13EF_GALLERY/Darkness.mp4) |
| A3-B09 | Storm eases | Total healthy-lamp time is reached, with A3-B04 complete. | Act 4 investigation; storm pressure stops. | 09∶58 |
| A4-B01 | The *Marguerite* | Player reads the relevant logbook entry after A3-B04. | Wrecker history; lighthouse-leash clue. | 11∶01 |
| A4-B02 | Lighthouse as leash | Player completes the second logbook page or linked inspection. | Hidden-room mechanism. | 11∶04 |
| A4-B03 | Marta is a recording | Hidden cellar room opens, the player reconstructs and plays the original line, then confirms it with Stop. | Ledger interaction and the recorded line in the evidence journal. | 11∶50 |
| A4-B04 | Daniel was chosen | Player reads his pre-written ledger entry. | Crane's locked room can be opened. | 11∶52 |
| A4-B05 | Father and son | After the ledger revelation, player inspects the photograph in Crane’s quarters. | Stalker reinterpretation; final diary interaction. | 12∶54 |
| A4-B06 | Crane's bargain | Player reads Crane's final entry. | Finale state and courtyard route. | 12∶54 |
| A5-B01 | Courtyard floods | Player enters the authored courtyard volume in Act 5. | Finale pursuit; Drowned courtyard formation. | 13∶42 |
| A5-B02 | Hold the light | Beacon is healthy for 75 accumulated seconds after entering the courtyard. | Crane's protective route and door slams. | 15∶28 |
| A5-B03 | Crane remembers | Crane reaches a valid protective lure point and issues the lure. | Dawn countdown. | 15∶36 |
| A5-B04 | First light | Finale objective completes and dawn threshold is reached. | `DawnReached`; Drowned retreat; Crane doorway block. | 16∶21 |
| A5-B05 | Last line | Daniel reaches the dock trigger and Crane completes the lullaby. | Crane's rest; morning boat transition. | 17∶29 |
| A5-B06 | The next keeper | The morning ferry departs and the player closes the ledger epilogue. | Ending and credits. | 17∶43 |

Act III has parallel events. A successful gear diagnosis leaves the drive flooded. The warning about courtyard pressure only fires if the figures reach the required threshold. The player can protect the lamp well enough to avoid it.

Power Rush can be interrupted after generating useful charge. Its charge receipt and a subsequent cancelled session describe the same session. The crank remains a repeatable power source.
