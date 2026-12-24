# The LightHouse · Final encounter QA matrix

**Human approval pending.** The time references use [the continuous campaign](LIGHTHOUSE_PLAYER_REVIEW/Survival/final.mp4), [the combat take](LIGHTHOUSE_PLAYER_REVIEW/Survival/guard.mp4) and [the ladder take](LIGHTHOUSE_PLAYER_REVIEW/Survival/ascent.mp4). Each has a corresponding .txt timeline. These are Unity Editor recordings with input automation. The tester knows destinations, solutions, enemy states and timers. It does not establish first-time usability.

| Case | Evidence and scope |
|---|---|
| 1. Unseen patrol | Observed. Seed 29, Act II at 03:27–03:38, returns to Patrol without Hunt. |
| 2. Sound without sight | Investigation demonstrated. Player noise, Investigate and Search are recorded separately from Hunt. No synchronized visibility ray trace, so the precise obstruction remains unverified. |
| 3. Evade through different routes | Partial. Tower pursuit changes to Search at 05:58.10. Combat take at 00:18.53 shows a backward dodge. Multiple complete route escapes under continuous pursuit remain open. |
| 4. Successful and failed hiding | Both observed. 03:38–04:21 in campaign. In combat at 00:20.37 Crane inspected a witnessed entry, forced exit at 00:22.23, first damage at 00:24.10. The independent [seed 73 trace](LIGHTHOUSE_PLAYER_REVIEW/Survival/profile73.txt) also lost cover despite R. |
| 5. Block and counter | Combat at 00:14.10, 100 HP and 77.3 stamina. HeavyHit at 00:14.50. Enemy root about 1.33 m away compared with about 0.51 m in the [previous take](LIGHTHOUSE_PLAYER_REVIEW/Encounters/parry.mp4). Second attack dodged with 100 HP. The exact perfect-block threshold remains unmeasured. |
| 6. Exhaustion | See guard stress result below. |
| 7. Walls, doors and stairs | Partial. Combat filmed near locker and wall. Tower traversal during pursuit. No exhaustive strike occlusion sweep at every door or stair. |
| 8. Contested ladder | Ladder take from 00:10.10 to courtyard at 00:28.50. Climb up 01:05.83 to 01:27.67, y=26.58 m. Crane investigated but was in Patrol when Daniel mounted. See separate pursuit attempt below. |
| 9. Crank stop and recovery | Manual partial, re-entry and Act III completion at 06:04–06:49. Enemy-triggered release is a separate test. |
| 10. Death, Retry | The [earlier loss](LIGHTHOUSE_PLAYER_REVIEW/Survival/voyage.mp4) reached Retry. The clean run incurred no death. Save-hardening and death/Retry contract tests passed. |
| 11. Active-attack recognition | Partial. A4-B05 changed Patrol to Idle at 09:28.03. RestoreReveal clears pending contact. A simultaneous active impact was not observed. |
| 12. Drowned response | Story and light gates exercised. The camera watches the mechanism. Individual melee contacts and Crane's blocking animation need direct review. |
| 13. Low charge | See beacon stress result below. |
| 14. Finale outcomes | Completion through the ledger at 13:14.73 and normal credits return at 13:19.80. Failure case tracked separately below. |
| 15. Sunrise routes | All 14 roots rose and returned below water. See [per-actor data](LIGHTHOUSE_PLAYER_REVIEW/Survival/Final-Drowned-tracks.csv). Foot locking, Thomas's turn and final water clipping require motion review. |

## Automated checks

[Results](LIGHTHOUSE_PLAYER_REVIEW/Survival/regressions.txt) cover 60/60 movement and AI checks, guidance through 34 cursor states, five completions, 34 beats, six transitions and 29 objectives. Save hardening, death/Retry, ending and audio checks passed. Those fixtures are separate from the player-input evidence.

### Guard and checkpoint stress

[Exhaustion video](LIGHTHOUSE_PLAYER_REVIEW/Survival/tired.mp4) · [stamina and health trace](LIGHTHOUSE_PLAYER_REVIEW/Survival/tired.txt)

With the right mouse button held, the guard fell between 17.43 s (2.5 stamina) and 17.93 s (recovering, 1.33). It did not reactivate on its own. Hits took health to 85 at 19.07, 70 at 21.03, 55 at 23.00, 40 at 24.97, 25 at 26.93 and 10 by 28.93. The stationary tester never released the button. This demonstrates guard exhaustion and recovery intervals, not the subjective fairness of every attack.

The earlier popup fixture verified live input and navigation, staged fatal damage, panel closure, Retry, reopening Power Rush and leaving without pausing. It deliberately invoked the damage authority. It is not footage of a natural fatal blow. A subsequent Editor regression run failed on missing dependencies in the temporary copy. Restoring the missing assets from the project and checking relative file sizes cleared the failure. The final ReleaseChecks run passed. Unity's Editor search index also reported an ArgumentOutOfRangeException on some startups. No runtime cause was established.

### Beacon stress

[Unpowered courtyard](LIGHTHOUSE_PLAYER_REVIEW/Survival/dark.mp4) · [charge and damage log](LIGHTHOUSE_PLAYER_REVIEW/Survival/dark.txt)

Continue restored the earned Act V start. The tester entered the courtyard at 00:36.80 and did not operate the dynamo. Charge remained zero. After 60 seconds of grace the health authority recorded 75, 50, 25 and 0 HP at 01:36.80, 01:41.83, 01:46.87 and 01:51.90. Retry became visible. No reward or dawn beat fired. This verifies the darkness failure and the contrast with the lit success, not direct contact by an individual Drowned. The recorded view faces the pier and is very dark. Retry was not pressed in this take.

### Contested route

[Blocked gate](LIGHTHOUSE_PLAYER_REVIEW/Survival/gate.mp4) · [successful withdrawal](LIGHTHOUSE_PLAYER_REVIEW/Survival/withdraw.mp4) · [state timeline](LIGHTHOUSE_PLAYER_REVIEW/Survival/withdraw.txt)

Seed 101, same Act III Continue. A late departure allowed Crane to block the gate and hit Daniel at 01:16.03 (85 HP). Leaving before Crane reached the deck brought Daniel through the doorway at 01:07.80. Hunt began at 01:08.40 and remained active at the 01:09.20 mount. Crane switched to Search at 01:10.20. Daniel reached the courtyard at 01:27.60, y=0.22 m, with Climb Up available and the axe visible again. This verifies an escape under pursuit. The camera faces the ladder, so the pursuer's position is evidenced by the trace. The night exposure and rung contacts need owner review.

### Enemy-forced interruption and actual Retry

[Continuous take](LIGHTHOUSE_PLAYER_REVIEW/Survival/impact.mp4) · [trace](LIGHTHOUSE_PLAYER_REVIEW/Survival/impact.txt)

Seed 101, Act III Continue, no staged damage or enemy repositioning. At 01:13.87 the device view shows “Behind you” and Escape. At 01:14.30 the device published interrupted. First hit 01:14.87 (85 HP), zero at 01:26.67. The input driver accepted hits deliberately to exercise Retry. The button was available at 01:28.77. Normal Retry returned to the saved checkpoint at 01:29.17. Daniel was at the dynamo with 100 HP at 01:31.67. New crank input completed A3-B09 at 02:23.70 and reached Act IV at 02:33.03. One death and one Retry. Some transient storm signals recur after rollback. No duplicate physical payout was observed. This verifies cases 9 and 10 independently of the staged fixture.

### Owner review

Check legibility in the night clips, look for hand or weapon overlap at the gate, judge the time available after the warning and cabinet exit, and review the photograph and farewell in real time. Separately reproduce a strike during recognition, inspect stairs and door edges for contact through geometry, and watch the full shore from a physical vantage point. No human acceptance has been recorded.
