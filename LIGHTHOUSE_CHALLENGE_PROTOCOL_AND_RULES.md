# Connected Survival challenge protocol

Edition 3.0 uses the existing v2 HTTP routes and authenticated /ws connection. Each Unity instance runs its own practice device. The server controls membership, time, acceptance and persistence. Device completion and input remain client reports. This is suitable for a supervised demonstration. It cannot prove that an untrusted client actually solved a puzzle.

## Authority and ordering

* Authenticate at /auth/register or /auth/login. Send the current bearer credential in the Authorization header. The browser uses the existing short-lived ticket flow. No password or JWT belongs in a URL or recording.
* POST /v2/rooms accepts kind (private, public, daily or companion), game and numeric difficulty 0 through 2. The authenticated creator owns the room. Public selection locks the game definition and looks for matching unfilled rooms among the latest 50. Private invitations use ten random hexadecimal characters. The configured app.competition.capacity is limited to 2–8.
* GET /v2/rooms lists public openings. GET /v2/rooms/mine returns recent memberships. GET /v2/rooms/{code} returns the authorized snapshot. GET /v2/rooms/history returns the last 20 attempts. GET /v2/rooms/daily returns the UTC day, game, difficulty, configuration, server time and reset in epoch milliseconds.
* POST /v2/rooms/{code} accepts action, a fresh UUID requestId and action fields. Repeat the same ID for retries. Join, ready, unready, leave and reconnect act on the authenticated player. The owner can close a lobby or start after everyone is ready. A private room requires at least two entrants. Public and daily hosts may start alone. Explicit lobby departure transfers ownership or cancels an empty lobby. A lost socket preserves membership for recovery. Lobby expiry is ten minutes. A silent host can delay play until expiry.
* The room phases are lobby, ready, countdown, running, finished and cancelled. At start, Spring records each attempt and one start time 3000 ms ahead. Pause, loading and disconnection consume time. REST midpoint samples estimate server time in Unity. Each snapshot includes code, game, edition, config, rule, difficulty, seconds, target, now, start, end, deadline, revision and entries. Fixed boards and the same crank cadence replace per-player random selection.
* POST progress is a fallback. The normal WebSocket envelope has type CHALLENGE_PROGRESS, increasing seq and payload with code, integer score, boolean assisted and integer mistakes. Unity samples at 2 Hz by default. Samples less than 150 ms apart are rejected. The session accepts at most 32 incoming frames per second. A client ignores older revisions and polls every two seconds to repair gaps. Socket sequence restarts on a new connection.
* Server events use the CHALLENGE_ prefix with ROOM_CREATED, PLAYER_JOINED, PLAYER_LEFT, READY, COUNTDOWN, STARTED, PROGRESS, FINISHED, RESULT, CANCELLED or RECONNECTED. FINISHED describes an attempt. RESULT describes the room. Snapshots can share a revision when an operation emits two notifications. Membership limits recipients. BOARD_V2 invalidates subscribed rankings after commit.
* Finish carries score, mistakes, assisted and amount for fuel. Fail and leave end an attempt without a winning result. Missing finishes time out. A row lock, command IDs and database keys protect against concurrent submissions. Completion, result insertion and attempt updates occur inside one transaction. Place is assigned when the room closes. Finished room snapshots expire after six hours. Results and attempts remain in PostgreSQL.

## Scoring

V10__competitions.sql seeds competition_definitions. Easy, standard and hard time trials allow 210, 180 and 150 seconds. The fastest accepted finish wins, followed by fewer mistakes. The server checks minimum elapsed time and the reported bounds below.

| Device | Required report | Minimum ms |
|---|---|---:|
| Circuit Runner | Three nodes and exit | 2500 |
| Fuel Flow | 5–20 connected cells and at least 1, 2 or 3 L | 1500 |
| Gear Factory | Successful drive test, score 1 | 1200 |
| Signal Escape | Six fragments and relays combined | 2000 |
| Mechanical Labyrinth | Three catches and exit | 1500 |
| Lost Memories | Four recording pieces | 2000 |

Power Rush lasts 15, 20 or 25 seconds. Beacon Survival lasts 25, 30 or 35 seconds and requires charge at or above 40%, 50% or 60% for at least 75% of the window. Both use average sampled charge in hundredths of a percentage point. The previous sample applies to the next interval, capped at 1250 ms and clipped at the end. Missing coverage scores zero. At least 65% coverage, a positive score and a sample within 2500 ms of submission are mandatory. A five-second submission grace grants no additional scoring time. Higher charge wins, then shorter elapsed time and fewer mistakes. Exact ties use username in rooms and player ID globally.

GET /v2/boards filters category, edition, difficulty, assisted, weekly and page. The daily category maps to daily:YYYY-MM-DD in UTC. Daily entries share the selected standard configuration, rotate at midnight and must fit before reset. Earlier results remain addressable by date. Story and survival stay on 2.1. Compare challenge records using 3.0. Assisted and unassisted records have separate global rankings. Room results include all entrants.
