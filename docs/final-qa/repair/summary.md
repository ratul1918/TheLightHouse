# The LightHouse world repair

## Results

| Check | Baseline failures | Repaired scenes | Evidence |
|---|---:|---:|---|
| CharacterController routes | 5 | 0 of 42 | [Baseline](movement-baseline.md) · [Repaired](movement.md) |
| Hinged doors | 32 | 0 of 57 | [Baseline](doors-baseline.md) · [Repaired](doors.md) |
| Room and navigation findings | 227 | 0 | [Baseline](rooms-baseline.md) · [Repaired](rooms.md) |
| Dock round trips to the boat shed and kitchen/pantry | 0 of 10 complete | 10 of 10 complete | [NavMesh endpoints and paths](follow-up/navmesh.md) |
| Exterior route and boundary findings | 35 | 0 | [Baseline](environment-baseline.md) · [Repaired](environment.md) |
| Movement in Play Mode | — | 7 of 7 passed | [Runtime inputs and results](movement-runtime.md) |
| Spawn and architecture clearance | — | 5 supported spawns; 0 clearance findings | [Architecture and spawn audit](architecture-final.md) |
| Door checkpoint state | — | 2 of 2 passed | [Checkpoint probe](door-checkpoint.md) |
| Under-table interaction | — | 4 of 4 passed | [Interaction ray checks](follow-up/under-table.md) |
| Unity batch compile and canonical beats | — | Successful exit, 34 of 34 beats | [Batch regression](current-regression.md) |
| Full rebuild and NavMesh bake | — | Successful exit, zero findings in all four checks | [Rebuild outputs](follow-up/rebuild.md) |
| Current-layout interior checks | 5 legacy failures | 25 of 25 passed across five acts | [Interior routes](interior-routes.md) |

The baseline reports use the saved campaign captured by `pre-repair-backup`. The movement gate gained continuous tower, cottage living-room and kitchen, and hidden-room routes as candidate geometry became available. The road probe excludes the bevel at the terminal mesh edge. Door tests isolate the scene's spawn capsule and place a separate 1.8 × 0.8 m capsule in the threshold to verify occupied closing. Counts describe the scripted coverage in the linked reports. The final Play Mode probe recorded zero console errors.

## Boardwalk, keeper's room and stairwell

The rebuilt boardwalk and clear cottage aisle connect both rooms to the dock in both directions in all five acts. The ground-floor keeper's room gained 0.6 m at the kitchen partition. The tower's exterior iron bands now leave the stairwell open. [Stairwell before](follow-up/stairwell-before.png) · [Stairwell after](follow-up/stairwell-after.png) · [Keeper's room](follow-up/keeper-room-after.png).

The [open issues and manual checks](open-issues.md) cover the legacy cottage layout, wave elevation allowance, camera and flashlight feel, and the full live campaign.

## Evidence and rerun

- [Baseline inventory](inventory.md), [initial findings](baseline-findings.md), and [collider overlap candidates](collider-overlaps.tsv).
- [Baseline captures](baseline/), [repaired route captures](after/), and [room plans](plans/).
- Unity menus under **TheLightHouse → QA** include **Check Movement**, **Check Doors**, **Check Rooms**, and **Check Environment**. Run **Check Movement Runtime** while MainMenu is in Play Mode.
- **TheLightHouse → QA → Check Interior Routes** measures stair headroom and runs the courtyard, cottage, cellar and NavMesh routes against all five saved acts.
- **TheLightHouse → Environment → Apply World Repair to All Acts** regenerates the repairs and rebakes the scene NavMeshes. **TheLightHouse → Rebuild Campaign Scenes** also applies the repair.
