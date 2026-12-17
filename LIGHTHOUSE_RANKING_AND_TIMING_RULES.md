# Ranking and timing rules · 2.1

## Eligibility and time

A fresh authenticated New Game registers a run with its selected difficulty and assistance state. The server stamps the start. The local save can carry the registered run ID. Continue checks ownership, open status, edition and difficulty through GET /v2/runs/{id}. An absent reference, a cloud checkpoint without the reference, an unsupported edition or failed recovery can result in an unranked Continue. The campaign remains accessible. Ending closes a validated campaign. A process exit leaves the registered run available for local checkpoint recovery.

Elapsed milliseconds use the Spring host clock, including pause, movies, loading, Retry and disconnection. They include network transit and server queuing. The act clock starts at campaign start or the preceding transition. Deaths use PlayerDeath. Retry count follows PlayerRespawned. Neither resets the clock. Counts cannot decrease. Assistance is sticky once reported or when the keeper approves an operator on an open run. Previously recorded splits retain their classification.

The server checks the ordered progression chain. All 34 canonical IDs are recognized. Four conditional events A3-B05 through A3-B08 do not advance the required index. Split triggers are A1-B06, A2-B07, A3-B09, A4-B06 and A5-B06. Each completed act enters its own leaderboard immediately. The conservative minimum elapsed seconds for the five acts are 5, 5, 85, 5 and 70. These are screening thresholds, not estimates of typical play. A full finish requires all 30 required events, five completed splits and the authenticated ending. The ending callback can safely repeat the final ledger ID.

## Ordering

| Category | Sort keys in order |
|---|---|
| Full Story | Shortest time, fewer deaths |
| Individual acts | Shortest split, fewer retries in that act |
| Survival | Fewer deaths, shortest completed campaign time |
| Power Rush | More rhythm points, shorter elapsed time, fewer missed or incorrect inputs |
| Other ranked devices | Shorter elapsed time, fewer recorded mistakes |
| Daily | Shorter time, fewer recorded mistakes within the UTC rotation |

Only the best qualifying result per account enters the ranking. Stable ties use the player ID. The default filter selects the current server rules edition 2.1. Legacy records predate the new checks and remain in their own filter. This is a server rules version, not proof of which binary a client ran. Weekly means results recorded since Monday 00:00 UTC. Daily selects today's UTC game.

## Ranked challenges

Private, public and daily competitions use standard difficulty, fixed practice configurations, a five-second countdown and a three-minute window. The server registers participants before play. The game must be running and the participant waiting. Terminal messages cannot grant a second result. Failure, timeout and cancellation produce no finish. Campaign interactions and practice-only play never enter these boards.

| Device | Accepted terminal score | Minimum seconds |
|---|---|---|
| Circuit Runner | 3 nodes | 2.5 |
| Fuel Flow | 5–20 connected cells | 1.5 |
| Gear Factory | Output rotation 1 | 1.2 |
| Power Rush | 0–450 within cadence bound, zero only with assistance | 3 |
| Signal Escape | 6 fragments and relays | 2 |
| Mechanical Labyrinth | 3 catches | 1.5 |
| Lost Memories | 4 correctly placed pieces | 2 |

Circuit Runner reports lost lives and Power Rush reports zero-point judgements. Other devices have no comparable mistake counter. Their zero field is a placeholder for sorting, not evidence of flawless play. Power Rush live progress reports percent of the charge target. Completion uses points.

## Interfaces and trust

GET /v2/boards accepts category, difficulty (0–2), assisted, edition, weekly, page (zero based) and size (1–50). The current player's personal best accompanies a page even when outside its bounds. GET /v2/profile summarizes counts and best times from current-edition results. SUBSCRIBE_V2 selects one category and difficulty per connection. BOARD_V2 after commit triggers a filtered reread.

The service validates authenticated ownership, ordering, timing, membership, score bounds and uniqueness. It cannot observe local inputs independently. Assistance, missed actions and actual gameplay are client reports. A client can still misrepresent a performance. Server-timed does not mean cheat-proof.
