# Story Beat Contract

`StoryDirector` is the only authority that marks beats complete. IDs never change after implementation begins. A trigger is evaluated only after all earlier required beats in the same act are complete.

## Act 1 — Arrival

Implementation clarification: the low-fuel inspection and boat-shed fuel trip are intermediate interactions before A1-B06, not new beat IDs. Marta's automatic greeting follows the meal inspection per chapter1-script.md and sends Daniel to the lamp. The lamp supplies the boat-shed fuel guidance after the circuit is ready. The cellar shanty and footprints remain Act 2 content and are disabled in the Act 1 scene. Only the first six beats are implemented in StoryDirector's Act 1 asset list.

| ID | Beat | Trigger condition | Unlocks |
|---|---|---|---|
| A1-B01 | Ferry at dawn | New game begins and Intro completes. | Player look; boatman sequence. |
| A1-B02 | Boatman's warning | Daniel reaches the dock marker. | Player movement; island path; objective to reach tower. |
| A1-B03 | Unlocked tower | Front door is opened. | Tower ground floor; meal and radio interactions. |
| A1-B04 | Hot meal | Player inspects the warm meal. | Context clue; radio call becomes available. |
| A1-B05 | Marta knows Daniel | Player operates the radio after A1-B04. | Lamp room access; objective to light the lamp. |
| A1-B06 | First light | Lamp reaches `FuelLit` before the dusk deadline. | Night state; fuel drain; Act 2 eligibility. |

## Act 2 — Cellar and Stalker

| ID | Beat | Trigger condition | Unlocks |
|---|---|---|---|
| A2-B01 | Fuel runs low | Daniel checks the reserve cellar during Night or fuel reaches the low threshold. | Investigate the sound via the keeper’s house cellar door. |
| A2-B02 | Shanty below | Player enters the cellar audio zone. | Shanty clue; deeper cellar route. |
| A2-B03 | Footprints with no return | After A2-B02, the player focuses and inspects the final print. | Activate Crane at the baked spawn. Leave via the cellar stairs. |
| A2-B04 | Hunted by sound | After A2-B03, Crane accepts player-generated noise with a complete navigation path. | Track sightings in the shallows, including earlier ones. |
| A2-B05 | Figures in the shallows | Player observes a Drowned figure and then looks away long enough for one advance. | Retreat to cover while the approach continues. |
| A2-B06 | Knocking | A figure reaches the front door after A2-B05. | Escalating door-knock sequence; objective not to open the door. |
| A2-B07 | Hide success | After the committed knock sequence ends, remain hidden and uncaught through a fresh breathing interval. | Act 3 transition. |

Act 2 test scene starts directly at Night, with the Act 1 chain already bypassed for testing.
A2-B01 unlocks the cellar. The night lamp requests reserve inspection once, either on a deliberate handle check or at its serialized low-fuel threshold (30 units by default). Both paths use the legacy fuel-low signal. The handle does not remove fuel. The reserve can becomes accessible once the storage lock opens.
A2-B02 reveals the final print's non-blocking focus target. It is available only until A2-B03.
Each required beat is gated by the previous entry in the ordered Act 2 chain. Early Act 2 signals are not buffered.
Each Act 2 figure stays within its initial observation route until seen once. Once observed it can advance when out
of view and the lamp fails, after A2-B04. The knock ends when its timer elapses or the lamp is restored. The hiding
interval starts after that event, including for a player already hidden. Time spent hiding earlier does not count.

## Act 3 — Storm and Crank

| ID | Beat | Trigger condition | Unlocks |
|---|---|---|---|
| A3-B01 | Storm breaks | A2-B05 is complete and the player returns to the lamp room. | Storm state; heavy weather builds toward the generator failure. |
| A3-B02 | Generator dies | Storm timer expires or the authored lightning strike occurs. | Generator disabled; lamp decay; crank interaction. |
| A3-B03 | Hand-cranked light | Player completes the first effective crank stroke. | Crank-power loop; loud crank noise events. |
| A3-B04 | Darkness advances them | Lamp reaches `Failing` or `Extinguished`, causing a Drowned advance. | Sustained lamp-versus-noise pressure; Act 4 clue access; Crane’s supernatural presentation and darkness checkpoint. |
| A3-B05 | Restart fails | Generator restart is attempted after A3-B02. | Confirms generator is permanently flooded this act. |
| A3-B06 | Crane on the stairs | Crane pauses during a climb after A3-B03. | Footstep warning; lantern-room hiding pressure. |
| A3-B07 | First pulse | High charge is held long enough to pulse after A3-B03. | Demonstrates the lighthouse leash. |
| A3-B08 | Courtyard filling | Configured number of figures reach courtyard path ends after A3-B04. | Courtyard warning. |
| A3-B09 | Storm eases | Total healthy-lamp time is reached, with A3-B04 complete. | Act 4 investigation; storm pressure stops. |

Act 3 primary order is A3-B01 → B02 → B03 → B04. B05–B09 are optional/conditional assets,
checked once by StoryDirector after their explicit prerequisiteId; they do not block the primary sequence.
The test scene begins directly in Storm; StormBeats requests B01, and the generator fails after a delay.
For an integrated Night sequence, StormBeats makes B01 eligible after A2-B05 and return to lantern height.
The chosen end condition is accumulated healthy-lamp time (52 seconds by default), after the first darkness advance.
Retry or Continue from the generator-failure checkpoint restores normal Crane and re-arms storm completion. The A3-B04 darkness checkpoint uses the authored Act 3 entry stance and restores supernatural Crane silently. Both checkpoints measure the existing 52 seconds of healthy-light time again. Committed A3-B04 carries into later acts, including the protective turn and farewell. Older saves without the darkness beat restore normal Crane.
The transition opens Act 4. The gameplay state starts in Storm and moves to Finale at A4-B06. The peak storm gives way to residual rain and fog. Pursuit and figure pressure ease, and the lamp is stabilized.
Figures still freeze while observed, even when extinguished. Pulse pushes back only unobserved figures,
preserving the existing observation contract.

## Act 4 — Truth

| ID | Beat | Trigger condition | Unlocks |
|---|---|---|---|
| A4-B01 | The *Marguerite* | Player reads the relevant logbook entry after A3-B04. | Wrecker history; lighthouse-leash clue. |
| A4-B02 | Lighthouse as leash | Player completes the second logbook page or linked inspection. | Hidden-room mechanism. |
| A4-B03 | Marta is a recording | Hidden cellar room opens, the player reconstructs and plays the original line, then confirms it with Stop. | Ledger interaction and the recorded line in the evidence journal. |
| A4-B04 | Daniel was chosen | Player reads his pre-written ledger entry. | Crane's locked room can be opened. |
| A4-B05 | Father and son | After the ledger revelation, player inspects the photograph in Crane’s quarters. | Stalker reinterpretation; final diary interaction. |
| A4-B06 | Crane's bargain | Player reads Crane's final entry. | Finale state and courtyard route. |

Act 4 retains these six stable IDs. Cellar unlocking, signal tuning, hidden-room discovery, key pickup,
and Crane-room unlocking are interaction signals and objective changes inside the chain, not additional beats.
This resolves the implementation request for more granular milestones without renumbering the source-of-truth act.

The direct Act 4 scene starts in `Storm` immediately after its Act 3 pressure test, with the lamp already in
charge mode. Reading the *Marguerite* and leash pages commits A4-B01 then A4-B02; two unique pages also satisfy
the serialized cellar gate. The recorder commits A4-B03, the ledger commits A4-B04, the photograph commits
A4-B05 and unlocks Crane's sealed final entry, and that entry commits A4-B06. `GameStateMachine` transitions
to `Finale` for A4-B06, then the campaign loads Act 5.

The two required pages are reachable in the production cottage. The *Marguerite* page sits on the
keeper-room window bench and the leash page sits on the storeroom floor just before the cellar.
Act 4 replaces the two original greybox positions when loading an older scene with that layout. Their
focus volumes allow normal reading and leave the cellar door's swing clear.
The room key and keeper-selection page sit in the boat shed's entrance aisle, clear of the rowboat cradle.
The lull at the end of Act 3 carries through the descent to the first clue. Crane resumes his patrol
when A4-B01 commits, or immediately when loading a checkpoint where that beat is already complete.

At least six journal pages are placed across the keeper's room, stair landing, storeroom, boat shed, cellar,
and Crane's quarters. Their exact facts are: the *Marguerite* was deliberately wrecked by island wreckers; the
lighthouse is a leash holding the Drowned in the water; keepers are chosen for guilt; Crane offered himself
to the sea for his son and was taken but not allowed to rest. The final entry is unavailable before A4-B05.
The final entry is authored on the nightstand beside the photograph in Crane's quarters. Older scenes with the entry at either former lantern landing position place it on the same nightstand when loaded. Restoring the A4-B05 checkpoint restores a standing spot in the quarters, the journal's diary access and Crane's protective behavior.

## Act 5 — Dawn

| ID | Beat | Trigger condition | Unlocks |
|---|---|---|---|
| A5-B01 | Courtyard floods | Player enters the authored courtyard volume in Act 5. | Finale pursuit; Drowned courtyard formation. |
| A5-B02 | Hold the light | Beacon is healthy for 32 accumulated seconds after entering the courtyard. | Crane's protective route and door slams. |
| A5-B03 | Crane remembers | Crane reaches a valid protective lure point and issues the lure. | Dawn countdown. |
| A5-B04 | First light | Finale objective completes and dawn threshold is reached. | `DawnReached`; Drowned retreat; Crane doorway block. |
| A5-B05 | Last line | Daniel reaches the dock trigger and Crane completes the lullaby. | Crane's rest; morning boat transition. |
| A5-B06 | The next keeper | The morning ferry departs and the player closes the ledger epilogue. | Ending and credits. |

These six IDs already cover every requested Finale phase, so no additional IDs were added. `FinaleDirector`
maps Flood to A5-B01, completion of the authored Hold duration to A5-B02, Crane's intervention/lullaby to
A5-B03, DawnController's completed lit interval to A5-B04, the shoreline sequence to A5-B05, and the boat-ledger
epilogue to A5-B06. `StoryDirector` publishes `DawnReached` only after committing A5-B04.

The direct Act 5 scene starts in `Finale` with charge mode active at 0.18. Fourteen Drowned figures press the
courtyard while Hold progress raises their advance cadence; observed figures still freeze. After A5-B01 the
player has a 55-second approach window to climb to the crank. The first effective crank stroke or expiry of
that window arms the ordinary extinguished-beacon failure rule. A courtyard checkpoint restore grants the
same approach window. The Drowned advance throughout the approach and the 32-second hold remains in force.
Crane protects Daniel through his slams and lures, carrying forward `CraneHerding` and `PostRevealMode`.
A5-B04 disables catch pressure and opens the dock route. A5-B05 resolves Crane at the
shoreline, and A5-B06 transitions `Dawn` to `Ending`. Continue from A5-B04 resumes the
shoreline farewell. A completed A5-B06 save restores Crane already retired.

The cellar's authored lock releases at A2-B01 in Act 2 and at the existing Act Four Gate in Act 4. It remains locked during Act 1 and is available in Acts 3 and 5. The tower front door is held by the knocking sequence while it is active in Act 2.

### Keeper's meal and living spaces

The served vegetable stew, bread and mug share the dining table with the existing A1-B04 inspection target. Only the arrival meal steams. The kettle, furniture, provisions and tools occupy the same authored places across the five acts. Daniel inspects the meal with the ordinary tap interaction. Decorative belongings grant no inventory, map discovery, story signals or new objectives.

### Arrival and cellar presentation

At A1-B02 a second set of steps follows Daniel across the dock. After he stops, the last steps catch up. Opening the tower ends the pursuit sound and a creak answers from overhead. The HUD gives Daniel a reason for each early task while preserving objective IDs, map targets and the order of interactions.

At A2-B02 wet prints appear in sequence with footsteps. The final focus is available immediately. Inspection completes the trail and silences it. Restoring a checkpoint shows the completed trail without replaying the sounds.

### First light and fuel recovery

Lighting the repaired lamp early keeps the flame and points Daniel back to his next required task. The first tank waits for the Act 1 story prerequisites before draining. Once Marta has answered, an already lit lamp counts toward first light. In Act 2 the low-fuel objective must run once even when the first update starts at zero. Direct Daniel through the storeroom door to the cellar, then preserve the footprint and pursuit objectives even when the lamp runs dry. The shanty waits for the low-fuel beat. Empty fuel alone never bypasses the investigation.

In Act 1, pouring and igniting are separate actions. With enough fuel and the auxiliary circuit ready, press Interact on the lamp or power switch after dismissing Fuel Flow. An early lit lamp reminds Daniel of the outstanding meal or radio interaction on use and on Continue. Once those ordered beats commit, the existing First Light event advances the campaign once.

Act 4 opens with guidance to the Marguerite page, then the leash page in the storeroom. The two-page cellar lock and the ordered investigation are separate gates. A shelf opened after reading optional pages cannot award A4-B03 before the two canonical clues. Once the room key has turned, guide Daniel to the photograph. These reminders are not additional beats.
