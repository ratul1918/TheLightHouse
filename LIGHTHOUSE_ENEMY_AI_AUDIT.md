# Encounter audit

The Journey Act III Catch and Retry source shows the stairwell at 00:46, Crane inside contact range while the HUD still reads 100 at 00:47, a red collapse at 00:48 and Retry at 00:50. The source is LIGHTHOUSE_PLAYER_REVIEW/FinalWatch/CatchReplay.mp4.

The original StalkerAI.ReachPlayer raised CatchRequested after an optional guard check. CatchSequence.Begin started Catch, set IsCaught and raised PlayerDeath without calling PlayerHealthState.Lose. The short storm contact timer did not validate an attack. The finale also sent CatchRequested on losing light. Both paths bypassed HP.

The proximity branch tracked the live player through occluders. Player noise promoted directly to Hunt. Search spun the navigation root while moving and rolled for nearby lockers, independent of how Daniel entered. Act II completion depended on elapsed time after knocking. The ladder emitted rung noise but did not distinguish a reachable landing from a point suspended between floors.

Crane already has a NavMeshAgent, form switching, a locomotion blend, impact cues, camera clearance, foot planting and balance. The new behavior belongs on this actor. The existing axe was disabled in the previous pass. The scene still has the optional pickup and bindings. The new defense request supersedes that change. TidalPassage already owns distance-based shore travel, per-lane delay, gait phase, submerged starts, turn and return. The original lane data and story gates should remain authoritative.
