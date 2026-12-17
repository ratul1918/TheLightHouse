# Connected Survival v2

All mutations use authenticated HTTP JSON. Live changes travel over the existing /ws socket with {type,seq,payload}. Unity sends a bearer header. Browsers exchange their bearer for a one-use, 20-second ticket with POST /v2/ticket and send it in the Sec-WebSocket-Protocol header as lh.<ticket>. Never put tokens in URLs. Use TLS outside loopback. Server envelopes have increasing per-connection sequence numbers. ROOM_V2 invalidates the caller's snapshot, BOARD_V2 invalidates rankings. Recover on gaps, reconnect and periodic refresh by reading the authorized snapshot. No command is accepted from an untrusted socket identity.

POST /v2/rooms creates a companion, private, public or daily room. GET /v2/rooms lists joinable public challenges. GET /v2/rooms/{code} returns the member snapshot. POST at the same path carries action and a random requestId. Room revisions serialize under a database row lock. Replayed commands return current state. A companion operator requests entry and receives no telemetry until the keeper approves. Radio is duplex with explicit receipt. Only the keeper raises or closes a distress call. Only the approved operator acknowledges it or sends device advice. State expires after six hours. Codes admit new members for ten minutes.

Challenges use the seven fixed practice layouts. Power Rush uses 850 ms cadence and 82 percent charge. A lobby admits eight accounts. The host starts a five-second countdown. Public and private competition require two entrants. Daily solo play is allowed. The daily game rotates by UTC epoch day. Server time controls a three-minute window. One terminal submission per participant is allowed. Failures and timeouts are unranked. The server checks membership, clock, progress and per-game score constraints. Game input, scores, assistance and story beats are client reports. Server timing includes network delay, pauses and outages.

GET /v2/boards?category=story&difficulty=1&assisted=false selects a ranking. Categories include act1 through act5, device slugs and daily. Personal bests and rankings use elapsed milliseconds, then a stable tie break. Ranked story starts opt in through /runs/start. Progress is owner-locked. The server accepts all 34 IDs. It requires the 30 progression beats in order, including A3-B09. A3-B05 through B08 are conditional signals and never gate ranking. Completed story runs require the final ledger beat and ending. Result writes and state changes commit together. Notifications follow commit.

## Wire reference

All paths below use the authenticated principal. HTTPS and WSS are required outside local development. The dashboard is served at `/coastguard.html`. The bearer lives in page memory. Browser subprotocol offers are `coast.v2` and the ticket string returned by the server. Only `coast.v2` is negotiated. Reconnect uses a fresh ticket. WebSocket notifications contain no vitals, text or story state.

| Request | Body or response |
|---|---|
| POST /v2/rooms | `{"kind":"private","game":"power-rush"}`. Game omitted for companion or daily. Returns a snapshot. |
| GET /v2/rooms/mine | Recent authorized rooms with kind, code and owner. |
| POST /v2/rooms/{code} | `{"action":"radio","requestId":"9b7129d5-e639-4001-a19b-cc0006d41559","text":"Standing by"}`. Use a fresh UUID per logical command. |
| GET /v2/rooms/{code} | Code, owner, phase, revision, server now, start, deadline, entries, operator, pending, distress, messages and latest vitals as applicable. |
| POST /runs/start?difficulty=1&assisted=false | Returns a server run ID. Omitting difficulty preserves the existing unranked endpoint. |
| POST /v2/runs/{id} | `{"beat":"A1-B01","deaths":0,"retries":0,"assisted":false}`. An empty beat updates counters. |
| POST /runs/{id}/end | Existing outcome, deaths and durationSeconds payload. Ranked duration is recomputed. |
| GET /v2/boards | Rows contain place, username and elapsed in ms. Top 50 plus the caller's personal best, if outside the first 50. |

`ROOM_V2` carries payload.id (room code) and revision. `BOARD_V2` carries payload.id (category). Socket sequence numbers restart on connection. Unity reconciles active rooms every two seconds and the dashboard every three seconds. Re-read the board on invalidation or manual refresh. All timestamps are UTC Unix milliseconds. Countdown display interpolates from a midpoint estimate. The server authorizes running and checks arrival time.

## Authority and ordering

| Role | Commands and limits |
|---|---|
| Authenticated account | join a lobby or request watch membership. A pending watch request only exposes code, phase, time and revision. |
| Host | approve or deny the pending username in target, close watch or unstarted lobby, start a race. |
| Keeper | telemetry with vitals containing integer health, stamina, charge and fuel percentages, noise radius, generator, current mission, device slug and Act1–Act5. sos opens distress and resolve clears it. |
| Approved operator | respond changes requested to responding. assist requires a matching active device in target and telemetry under ten seconds old. |
| Watch members | radio sends up to 160 plain text characters. ack targets the other member's message ID as a string. Last 16 messages retained. |
| Race entrant | progress, finish or fail with score and assisted. Each entry starts waiting and ends completed, failed or timeout. Assistance is sticky per entry. |

Race slugs in UTC rotation order are circuit-runner, fuel-flow, gear-factory, power-rush, signal-escape, mechanical-labyrinth and lost-memories. Finish score bounds are respectively 3, 5–20, 1, 0–450, 6, 3 and 4. Power Rush also caps points by cadence. Minimum finish time is one second. All races use standard rules (difficulty 1). Daily results also enter the device board. Story splits use the selected profile difficulty 0–2 and cumulative assistance reported through that split.

Member authorization, command receipt, state mutation and result insert share one transaction. Player locks serialize room creation. Room and run locks serialize competing writes. Duplicate command IDs return current state for an accessible room. Creation is limited to ten rooms per owner per minute and never automatically retried by Unity. Room mutations are limited to 48 per one-second window and telemetry to five per second. HTTP 400 denotes invalid fields or sequence, 403 unavailable room or denied operation, 404 unknown or foreign run, 409 already ended, 429 saturation. Closed or expired rooms cannot be reopened. Temporary room data is swept after six hours. Results persist independently.

During Power Rush, a progress message uses score for the current percentage of the 82% charge target. A finish submits actual rhythm points. Assisted players can therefore show live progress even with zero timed strokes. Elapsed time determines the ranking.
