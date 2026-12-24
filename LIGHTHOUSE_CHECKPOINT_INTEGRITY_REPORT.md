# Checkpoint integrity

## Why Continue could put Daniel in the wrong place

The old manual slot path reused the last mission snapshot while refreshing vitals. Most beat commits used a scene entrance instead of the physical position. A saved story flag could therefore describe a different moment from the player, door or device. On scene initialization, an already investigated trail and a newly instantiated Crane could also disagree. A different objective string would have left the mismatch intact.

## Capture and restoration

- SaveSystem.CaptureLive captures a grounded, standing-clear position and facing, view pitch, stamina and exhaustion, vitals and meal, door states, inventory, evidence, physical flags, lamp and generator, storm and finale clocks, objective and room. Unsafe manual writes are refused. Automatic commits have authored fallback poses. Chapter handoffs deliberately spawn at the destination entrance.
- Stable beats and physical changes can commit independently. For example the ledger, shed key and unlocked quarters can have the same story cursor and different inventories and doors. The photograph now owns protection while inspecting it. In an earlier route Crane could catch Daniel during that shot.
- Continue uses valid local checkpoint selection and resolves the selected slot with its cloud revision. Load Game selects the specific slot first. The flow rejects stale account or slot callbacks. Retry restores the committed boundary and retains the run reference subject to server authorization. New Game uses the existing fresh campaign path.
- On scene load, restore committed story and atmosphere, restage the relevant actors, restore doors, inventory, devices and journal, then apply the player snapshot. Guidance reads the restored objects. The consumed print and active encounter are reconstructed without another inspection. Timed encounters resume from approved boundaries.
- The additive capture version retains the old save schema. Local and remote checks compare the mission and outer record. SaveService rejects inconsistent modern writes before revision advancement. Existing older data cannot supply fields it never captured.
- Primary and emergency writes stage replacements. Failed manual writes roll back the selected slot and snapshot. Local success, pending cloud upload, matching cloud acknowledgement and failure have separate receipts.

## Play Mode comparisons

[Scene reload log](Logs/FinalPolish/checkpoints.txt) · [Cloud restoration](Logs/FinalPolish/initial-checks.txt) · [Targeted probes](Logs/FinalPolish/targeted.txt) · [Recovery footage](Logs/FinalPolish/recovery720.mp4)

An isolated Editor loaded 28 recorded production snapshots from disk into fresh scenes. The probe sampled three frames after activation. All 25 pose-bearing records reported 0.000 m and 0.0° difference at printed precision. Three chapter-entry records have no saved pose. Their printed 26.707 m and 180° compare the real entrance with unused defaults and were excluded from the pose assertion.

| Chapter | Tested boundaries and results |
|---|---|
| First Light | Dock, tower, meal, radio, panel stages, can and full tank. A separate interrupted pour restored 10.20 L in the tank and 54.80 L remaining. Ignition advanced to the Act 2 entry. |
| Night Watch | Entry, pre-print and post-print. Crane active and print consumed on restoration. Locker and knock sequence played on the input route. No manual save attempt inside the occupied locker was measured. |
| Storm | Generator failure, partial charge, crank and encounter. Healthy seconds checked within 0.4 s. Storm exit covered by Act 4 entry. |
| Keeper’s Trail | Pages, recorder, ledger, key, lock and photograph. Separate forced catch request during inspection left the photo open and Daniel uncaught. |
| Until Dawn | Entry, hold checkpoint, intervention, dawn and departure. The active hold refused a manual overwrite. Continue reached the ledger and returned through credits. |

The comparison checked committed beat membership, inclusion of saved items, meal, HP, recorded door open bits, lamp fuel and charge where present, and relevant circuit or generator state. No recorded door open mismatch. Position tolerance was 0.18 m and orientation 3°. Lamp tolerances were 0.4 L and 0.04 charge. The probe logged the task but did not assert every displayed label or compare every door angle. Slot 2 was explicitly mutated and reloaded for inventory and yaw. Separate route tests used Continue and Retry.

## Service and coverage limits

[Spring results](Logs/FinalPolish/backend.txt) · [Scripted regression](Logs/FinalPolish/scripted.txt) · [Input routes](Logs/FinalPolish/routes.txt)

A disposable Unity account registered against local Spring Boot, observed the cloud receipt, removed the isolated local slot and recovered the cloud checkpoint to disk. The Java suite includes rejection of inconsistent mission data without changing the saved revision. Tests used H2. Production PostgreSQL restart, interactive conflict choices, live network interruption during writes, every historical format and full desktop quit/relaunch remain unqualified. Fresh Editor processes read recorded files across runs. This was not a separate manual save, mutation and input continuation at every row. Actor transforms, an in-progress puzzle drag and exact animation frames are outside the snapshot. Existing personal saves were excluded.

## Final hardening pass

[Reload assertions](Logs/FinalPolish/verified.txt) · [Restored tower entrance](Logs/FinalPolish/restored.jpg)

The final probe also damaged Daniel before saving slot 2. Reload recovered 55 HP, the test item and the saved facing after inventory and facing were deliberately changed. A second partial pour restored 10.42 L and 54.58 L. The isolated hardening suite forced both temporary destinations to reject writes and verified that the previous checkpoint was still readable. An Editor QuickSearch indexing exception occurred during a repeated scene test. It was outside the gameplay code and did not prevent the assertions from finishing.

A screenshot after loading showed the arrival title and a torch pickup despite the torch already being in inventory. The title now checks for a mid-chapter snapshot. Flashlight initialization skips the collection event when inventory already contains the torch. The final still shows the saved meal task and door interaction without either replay.
