# Campaign regression

All five acts fired their 34 canonical beat IDs in order.

All 25 current-layout interior probes passed. See [interior routes](interior-routes.md), [rooms](rooms.md), [movement](movement.md), [doors](doors.md), and [environment](environment.md).

## Architecture traversal geometry

- Act 1 — 520 clearance/floor samples; 0 issues
- Act 2 — 520 clearance/floor samples; 0 issues
- Act 3 — 520 clearance/floor samples; 0 issues
- Act 4 — 520 clearance/floor samples; 0 issues
- Act 5 — 529 clearance/floor samples; 0 issues

## Movement and AI behavior tests

- --- 1. Testing Stairs and Grounding ---
- [PASS] Ground Probe on Flat Surface - Hit collider: TestFloor
- [PASS] Ground Probe Detects Step Down Within Probe Distance - Drop: 0.15m
- [PASS] Walkable Slope Allowed by Ground Probe - Angle: 30.0°
- [PASS] Slope Limit Prevents Walking on Steep Incline - 60-degree surface rejected
- --- 2. Testing Doors and Cellar Access ---
- [PASS] Door Initially Unlocked - Door starts unlocked
- [PASS] Door SetLocked(true) - Door correctly reports locked
- [PASS] Door Remains Locked on Failed Interact - Door did not open while locked
- [PASS] Door Opens on Interact - Prompt: Close door
- [PASS] Door Closes on SlamForce - Prompt: Open door
- [PASS] Hidden Shelf Initial Prompt - Slide the false shelf
- [PASS] Hidden Shelf Revealed on Interact - Hidden room revealed
- --- 3. Testing Hiding Spots and Concealment ---
- [PASS] Hiding Spot Initially Empty - Occupied=false
- [PASS] Player Enters Hiding Spot - Occupied=true
- [PASS] Hiding Spot Peek Constraints - Yaw=18, Pitch=12
- [PASS] Player Exits Hiding Spot - Occupied=false
- --- 4. Testing Enemy Navigation Across Acts ---
- [PASS] Act1: Stalker AI Present - Stalker component found
- [PASS] Act1: Stalker NavMeshAgent Present - Agent component exists
- [PASS] Act1: Stalker Position On NavMesh - Sample distance: 0.16m
- [PASS] Act2: Stalker AI Present - Stalker component found
- [PASS] Act2: Stalker NavMeshAgent Present - Agent component exists
- [PASS] Act2: Stalker Position On NavMesh - Sample distance: 0.16m
- [PASS] Act3: Stalker AI Present - Stalker component found
- [PASS] Act3: Stalker NavMeshAgent Present - Agent component exists
- [PASS] Act3: Stalker Position On NavMesh - Sample distance: 0.16m
- [PASS] Act4: Stalker AI Present - Stalker component found
- [PASS] Act4: Stalker NavMeshAgent Present - Agent component exists
- [PASS] Act4: Stalker Position On NavMesh - Sample distance: 0.14m
- [PASS] Act5: Stalker AI Present - Stalker component found
- [PASS] Act5: Stalker NavMeshAgent Present - Agent component exists
- [PASS] Act5: Stalker Position On NavMesh - Sample distance: 0.14m
- --- 5. Testing Sound Detection and Noise Masking ---
- [PASS] Act 2 Stalker for Hearing Tests - Stalker loaded
- [PASS] Sub-Threshold Noise Ignored - State: Idle
- [PASS] Loud Noise Triggers Investigation - State: Investigate
- [PASS] Hearing System Active - Hearing enabled
- --- 6. Testing Drowned Observation Rules ---
- [PASS] Drowned Seen When Facing Camera - Direct observation detected
- [PASS] Drowned Cannot Advance When Observed - Advance() returned False
- [PASS] Drowned Stays Frozen Under Direct Gaze - Position unchanged
- [PASS] Drowned Unseen When Looking Away - Visibility check cleared
- [PASS] Drowned Advances When Looking Away - Advance() returned true
- [PASS] Drowned Moves Along Path - New pos: (0.00, 100.00, 3.00)
- [PASS] Drowned Steps Back on Light Pulse - Stepped back to: (0.00, 100.00, 5.00)
- --- 7. Testing Combat and Stalker Reaction ---
- [PASS] Stalker Not in Retreat Initially - State: Idle
- [PASS] Stalker Retreats on Light Hit - State: Retreat
- [PASS] Stalker Retreats on Heavy Hit - State: Retreat
- [PASS] Axe Combat Weapon Equipped - Axe is equipped and ready
- --- 8. Testing Thomas Crane's Finale Protection ---
- [PASS] Crane Finale Component in Act 5 - CraneFinale present in scene
- [PASS] Doorway Block Component in Act 5 - DoorwayBlock present in scene
- [PASS] Drowned Manager in Act 5 - DrownedManager present
- [PASS] Finale Defense Events Dispatched Successfully - A5-B02, A5-B04, and DawnReached triggered

## Scripted campaign checks

- Acts 1–5 — Pass
- Story beats checked — 34 of 34
- Act-to-act and ending transitions checked — 5
- Player death and retry — Pass
- Ending and epilogue — Pass
