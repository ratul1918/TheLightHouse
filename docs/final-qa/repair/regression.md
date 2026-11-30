# Batch compile and legacy regressions

Unity 6000.6.6f1 compiled the copied project in batch mode and exited successfully. The copy skipped the campaign verifier’s write to the local save slot. Interior checks ran against the authored scene in the copy with preview capture omitted. The performance line below is static legacy validator output and supplies no frame-time measurement.

## Level and beat validation

Passed. All five acts fired their 34 canonical beat IDs in order in the scripted validator.

## Architecture traversal geometry


Act 1: 538 clearance/floor samples; 7 issues
Door Keeper House Front Door approach 7: Scarred Oak Tabletop
Door Keeper House Front Door approach 8: Table Leg (1,-1)
Door Keeper House Front Door approach 8: Scarred Oak Tabletop
Door Boat Shed Door Right approach 7: Mooring Pile S_4
Door Boat Shed Door Right approach 8: Mooring Pile S_4
Door Boat Shed Door Left approach 0: Mooring Pile N_4
Door Boat Shed Door Left approach 1: Mooring Pile N_4

Act 2: 538 clearance/floor samples; 7 issues
Door Boat Shed Door Left approach 0: Mooring Pile N_4
Door Boat Shed Door Left approach 1: Mooring Pile N_4
Door Keeper House Front Door approach 7: Scarred Oak Tabletop
Door Keeper House Front Door approach 8: Table Leg (1,-1)
Door Keeper House Front Door approach 8: Scarred Oak Tabletop
Door Boat Shed Door Right approach 7: Mooring Pile S_4
Door Boat Shed Door Right approach 8: Mooring Pile S_4

Act 3: 538 clearance/floor samples; 7 issues
Door Boat Shed Door Right approach 7: Mooring Pile S_4
Door Boat Shed Door Right approach 8: Mooring Pile S_4
Door Keeper House Front Door approach 7: Scarred Oak Tabletop
Door Keeper House Front Door approach 8: Table Leg (1,-1)
Door Keeper House Front Door approach 8: Scarred Oak Tabletop
Door Boat Shed Door Left approach 0: Mooring Pile N_4
Door Boat Shed Door Left approach 1: Mooring Pile N_4

Act 4: 538 clearance/floor samples; 7 issues
Door Boat Shed Door Right approach 7: Mooring Pile S_4
Door Boat Shed Door Right approach 8: Mooring Pile S_4
Door Keeper House Front Door approach 7: Scarred Oak Tabletop
Door Keeper House Front Door approach 8: Scarred Oak Tabletop
Door Keeper House Front Door approach 8: Table Leg (1,-1)
Door Boat Shed Door Left approach 0: Mooring Pile N_4
Door Boat Shed Door Left approach 1: Mooring Pile N_4

Act 5: 547 clearance/floor samples; 7 issues
Door Keeper House Front Door approach 7: Scarred Oak Tabletop
Door Keeper House Front Door approach 8: Scarred Oak Tabletop
Door Keeper House Front Door approach 8: Table Leg (1,-1)
Door Boat Shed Door Right approach 7: Mooring Pile S_4
Door Boat Shed Door Right approach 8: Mooring Pile S_4
Door Boat Shed Door Left approach 0: Mooring Pile N_4
Door Boat Shed Door Left approach 1: Mooring Pile N_4

## Interior validation subchecks

- No Curved Interior Walls (Square Shaft & Flat Rooms): Pass. Verified 0 curved interior walls: 5.0x5.0m square shaft and all rooms have flat rectangular walls.
- Headroom >= 2.4m Above Every Tread: Fail. No stair steps found in scene.
- CharacterController Climb (Courtyard to Lantern): Fail. CharacterController stuck at waypoint 3 ((1.90, 0.25, -1.80)). Final pos: (-0.46, 0.23, -1.53)
- CharacterController House Traversal (Ground to Crane's Room): Fail. CharacterController stuck in house at waypoint 4 ((-8.00, 3.45, -2.46)). Final pos: (-8.00, 0.98, -5.51)
- Every Door Opens 90° and Allows Capsule Passage: Pass. Verified 11 standard doors and 0 locked doors open 90° and provide clear capsule clearance.
- Cellar Loop Traversal: Fail. CharacterController stuck in cellar loop at waypoint 2 ((-9.50, -2.50, 2.75)). Final pos: (-9.50, 0.23, -1.63)
- NavMeshAgent Reaches Same Key Targets: Fail. NavMeshPath from House Entry to Lantern Room ((0.00, 19.30, 0.00) -> (0.00, 19.30, 0.00)) failed. PathStatus: PathInvalid. Found: False.
- Materials & Scripts Integrity (No Magenta/Missing/Grey Squares): Pass. Scanned 2525 renderers and 239 scripts: 0 missing materials, 0 magenta shaders, 0 missing scripts.
- Story Beats (A1-B01 to A5-B06 Preservation): Pass. All 34 canonical story beats A1-B01 through A5-B06 and required triggers are present and registered.
- F4 Performance & Memory Budget (MacBook Air M3, 8 GB): Pass. Active realtime point/spot lights: 46. Texture memory: 51.7 MB. Fully compliant with 8 GB budget and 30-60 FPS.

## Campaign playthrough simulation

- Success: True
- Beats: 34/34
- Transitions: 6/5
- Objectives: 29
- Death and retry: True
- Ending and epilogue: True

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
