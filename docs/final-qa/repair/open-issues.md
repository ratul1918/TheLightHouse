# Open world-repair issues

| Area | Evidence | Next repair |
|---|---|---|
| Stalker navigation to two destinations | The room checker reported no complete dock-to-room NavMesh path for the boat shed and kitchen/pantry in all five acts. The CharacterController routes through those entrances pass. See [the room results](rooms.md). | Inspect the NavMesh islands at the boardwalk-to-shed joint and the cottage partition. Join them where the existing walking capsule can pass. |
| Cottage upper floor | The shipped cottage has a ceiling and roof above the ground floor. Its former upper-floor story rooms are on tower decks at 3.35 m and 6.55 m. The legacy house-climb test still expects a cottage stair and a separate upstairs corridor. | Decide whether to keep the story rooms in the tower or design a separate cottage upper floor. Author its stairwell, landings and room graph in the shared builder. |
| Legacy interior validation | Five subchecks used offsets from the older switchback tower and modular cellar, including a lantern target at 19.3 m. See [the legacy output](regression.md). | Select fixture coordinates from the scene's current builder and retire obsolete paths after validating the replacement routes. |
| Exterior elevation and water | The dock and courtyard checks cover the walking route and dock side guards. The authored island floor and wave settings fall short of the requested 1.8 m elevation allowance. Whole-coast boundary probes and wave exclusion were outside the automated coverage. | Regrade the island approach together with the boat, shoreline triggers and flood geometry, then extend the edge and water tests. |
| Art, prompts and play feel | The current checks validate key-required prompt text, walking clearance and the flashlight overlay's code path. The inventory-key glyph, flashlight appearance at wall edges, camera comfort and every hiding animation need visual review. | Check the cases below in Play Mode and add a dedicated inventory-key prompt sprite. |
| Sustained performance | The legacy static report counted 46 active real-time point or spot lights in its test scene. It supplies no frame-time measurement. | Profile an Act 3 storm and an Act 5 flood on the target Mac, then compare the live light and frame-time budgets. |
| Full playthrough | The campaign validator exercised scripted story events in all five acts and checked simulated transitions, death and retry, and the epilogue. | Walk the campaign from New Game through the ending and exercise each checkpoint through the real Continue menu. |

## Manual checks

- Start a New Game. Confirm Daniel begins on the dock boards, regain control after the Boatman's warning, and walk to the cottage and tower.
- Open and close the cottage, tower, balcony, and boat-shed doors from both sides. Stand in the sweep and try closing a door. Check Act 2 and Act 4 cellar unlocks and use Crane's key.
- Walk each tower flight both ways while sprinting, crouching and turning. Watch the eye line at landings and try corners, railings and door jambs.
- Walk the cellar corridor, slide the rack, stop Marta's recorder and inspect the ledger. Enter and exit the hiding spots using the normal input.
- Use Unstuck from the pause menu near a wall and on an upper landing. Confirm it returns Daniel to usable ground on the same level.
- Lean and turn with the flashlight drawn beside a wall, doorway and railing. Check whether the beam and hands move comfortably.
- Save with a door open and another locked. Continue and confirm both states, then trigger a catch and compare the restored checkpoint.
