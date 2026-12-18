# Act 2 Night Watch playtest

Open the saved Act2 scene for an isolated test or start a campaign from MainMenu.
Act 2 opens in the lantern room with 65 units. Night gameplay begins immediately while the sky fades from late afternoon through sunset and twilight over about 54 game seconds.
Crane stays disabled until the footprints beat. Act 1 still has the dusk/Boatman opening.

## Expected sequence

1. Start in the lantern room. Check litres against the 30 L reserve. With no refuelling, allow 70 seconds. Scouting is optional.
2. When the reserve unlocks the cellar, descend the spiral and open the side gate into the keeper’s house. Open the cellar door and walk down to the shanty. Leave the reserve can in place on one run.
3. Sweep the trail with the torch. Only the last print should offer inspection. Repeat from a restored shanty checkpoint. Check that guidance starts from the restored floor.
4. Follow the stairs up and walk through the gate. Listen for a response while crossing between the east opening and cover. Standing still may leave this task pending. Verify that accepted player noise advances B04 and sight alone cannot.
5. Face east past the stone wall at the tower base. Watch a figure, then turn away. An earlier sighting also counts. When the light is weak and the encounter active, verify the first unseen advance and retreat to cover.
6. Enter the generator locker beneath the stairs or another available hiding spot. Check the approach percentage and wait for the knocking. No door interaction is required.
7. Check the displayed binding, hold breath briefly and release. After the knocking ends, remain hidden for the displayed interval. Leaving must reset that interval. Verify automatic Act 3 handoff.
8. On separate runs check capture, Retry, Continue, an approved operator and a solo profile. Compare the live chart with operator guidance. Record manual observations separately from automated input evidence.

See [Night Watch verification](../LIGHTHOUSE_ACT2_REFINEMENT_REPORT.md) for current input checks and video.

## Tuning

- StalkerAI: hearingRange and hearingCurve, closePresenceRadius, catchDistance, hearingCooldown,
  searchDuration, searchRadius, searchPointCount and hidingCheckChance.
- NavMeshAgent: speed, acceleration and stopping distance.
- HidingSpot: dangerRadius, calm/scared/heldBreathLoudness, breathCapacity, breathDrainRate,
  breathRegen, breathRecoveryDelay, breathInterval and peek limits.
- LampController: nightDrainRate, reserveFuelThreshold and failingThresholdNormalized.
- DrownedManager: checkRate, advanceInterval, failing/extinguished/missedDusk multipliers.
- DrownedFigure: visibilityAngle and path positions.
- DoorKnocker: intervals, duration and loudness.
- SingingLure: interval, responseWindow, approachDistance and alertLoudness.
- StalkerAwarenessHint: showHint is off by default. Enabling it shows only an approximate sound direction.

## Earlier greybox validation boundaries

The generated NavMesh includes a complete path from ground floor to the lantern room.
Live Play Mode checks exercised the seven Act 2 beat IDs, NavMesh spawn, sound reaction, hiding entry/exit,
window visibility, figure movement, blocked front door and catch-respawn reset. Tests accelerated fuel
and advance rates in memory and invoked interactions/signals directly; this is not a complete unassisted playthrough.
Manual camera comfort, hiding-gap sightlines, subtitle pacing, hearing difficulty and final audio are still unverified.

The repaired staircase was traversed in Play Mode to (7, 3.04, 5.99) without jumping.
A dedicated visibility check confirmed a figure visible through a window refused to advance,
stayed still with healthy fuel after the player looked away, and advanced unobserved after fuel became low.

Regression check for the first night. Stay at the lamp through sunset and twilight. The cellar door unlocks at the low threshold, the chart marks the entrance, and the sky reaches dry night even if Daniel waits for zero. Empty-tank interaction should repeat the active task. Follow the cellar trail to the final wet print. Rain starts on inspection. From the foot of the stairs, face uphill and verify that the stone cheeks and risers obscure the water and sky.
