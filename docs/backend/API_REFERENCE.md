# Backend API reference

Authenticate with a Bearer token. Save requests are scoped to the authenticated account and the selected slot, where omitted slot means slot 1 for existing callers. Revisions are assigned by the server. A stale revision returns 409 with the current copy. Unity keeps local and server revision counters separate. Cloud and local branches that differ require an explicit choice.

WebSocket uses the existing JSON envelope over TCP. Unity, bot clients and protocol tests send credentials in the Authorization header. Deployment access logs must redact query strings and credentials.

| Method and path | Authorization | Behavior |
| --- | --- | --- |
| POST /auth/register | Public | 201 with token. 400 invalid input, 409 duplicate. |
| POST /auth/login | Public | 200 with token. Wrong credentials return 401. |
| GET /auth/me | Bearer | 200 with current username. |
| POST /auth/logout | Bearer | 204, persist revocation and close that session’s sockets. |
| GET /save?slot=1 | Bearer | 200 with checkpoint, server revision and update time. 404 for absent owner/slot. |
| PUT /save?slot=1 | Bearer | 200 with saved checkpoint. 400 invalid data, 409 stale revision, 413 body beyond the limit. |
| GET /runs?page=0 | Bearer | Up to 25 own records in descending start order. |
| POST /runs/start | Bearer | Starts a run with a server UUID. |
| POST /runs/{id}/end | Bearer | Completes owned run. Foreign run returns 404. |
| POST /telemetry | Bearer | 202 accepted, 400 invalid, 503 full. |
| GET /actuator/health | Public | Service and datasource health without detail. |
| GET /admin/stats | Explicit ops credential | Disabled by default. |

Fictional registration body: {"username":"keeper-demo","password":"example-only-keeper-pass"}. Response shape: {"token":"<redacted>"}. A first save sends revision 0 and includes act, checkpoint, itemsJson, pagesJson, flagsJson and optionsJson. Unity's envelope embeds the existing committed mission in flagsJson. The response adds server revision, slotIndex and updatedAt. Example telemetry body: {"type":"DEATH","payload":{}}.

Incoming WebSocket types include SESSION_CONTEXT, CHECKPOINT, BEAT_REACHED, LAMP_STATE, NOISE_EMITTED, NOISE_BATCH, PLAYER_HID, DEATH and PING. Server types include STORM_STATE, PRESSURE_DELTA, RADIO_MESSAGE, STORY_BEAT, CHECKPOINT_SAVED and PONG. The per-socket positive sequence rejects replay in that connection. Legacy clients may use sequence zero. CHECKPOINT_SAVED acknowledges a game event. Only a successful cloud PUT or an identical current server copy acknowledges database save persistence.

### Mini-game telemetry

POST `/telemetry` accepts `MINI_GAME` with an object containing `eventId`, `sessionId`, `gameId`, `mode`, `outcome`, `attempt`, `score` and `durationSeconds`. IDs are UUIDs. Game IDs are `circuit-runner`, `fuel-flow`, `gear-factory`, `power-rush`, `signal-escape`, `mechanical-labyrinth` and `lost-memories`. Mode is `campaign` or `showcase`. Outcomes are `started`, `completed`, `failed`, `cancelled` and `reward_committed`. HTTP 202 records queue admission. WebSocket `MINI_GAME_RECEIPT` carries the submitted event ID and `queued` or `queue_full`. Persistence can be confirmed from the database after worker commit.

## Keeper profile

Authenticated `GET /profile` returns the current principal's preferences. The default is original clothing and Survival. Authenticated `PUT /profile` replaces all five fields and returns the stored values. Missing fields and out-of-range indices return 400. The server identifies the owner from the token.

```json
{"jacket":1,"sweater":4,"trousers":5,"boots":3,"difficulty":0}
```

Palette order is Original, Atlantic, Pine, Oxblood, Ochre, Slate. Difficulty order is Story, Survival, Nightmare. The WebSocket sends `PROFILE_SAVED` with payload `{"status":"saved"}` after commit. The ferry can depart upon a successful REST response even when the socket is disconnected.

Concurrent POST /runs/{id}/end requests serialize on the owned run. One succeeds and all later attempts return 409. A run outside the signed-in account returns 404. DATABASE_PASSWORD must be supplied by the operator.

The /ws upgrade uses the Authorization Bearer header exclusively. Query string credentials are no longer supported. Credentials must not appear in request URLs or evidence files.
