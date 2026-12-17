# Watch station protocol · 2.1

This document updates the watch and ranking parts of LIGHTHOUSE_CONNECTED_SURVIVAL_PROTOCOL.md. Use HTTPS and WSS outside loopback. The browser stores its JWT in memory. POST /v2/ticket issues a single-use 20-second ticket. Offer coast.v2 and the returned ticket via Sec-WebSocket-Protocol. The authenticated Unity client uses its existing bearer handshake. Neither token belongs in a URL. Socket sequence numbers are per connection. Authenticate again after a full page reload.

## Channels

| Envelope | Route | Payload |
|---|---|---|
| WATCH_V2 | Keeper → server | code and vitals |
| WATCH_V2 | Server → approved operator | Committed snapshot, including revision, updated and now in Unix ms |
| ROOM_V2 | Server → room participants | id and revision. Read the authorized snapshot. |
| SUBSCRIBE_V2 | Client → server | category and difficulty 0–2, replacing the previous selection |
| BOARD_V2 | Server → matching subscribers | Committed category ID. Fetch the current page with the selected filters. |

Each envelope has type, seq and payload. Send positive increasing sequence numbers. A keeper publishes approximately every 330 ms and brings the next sample forward on objective, location, noise or device changes. The Unity sampler limits bursts to one per 160 ms. The server requires at least 150 ms between accepted samples. It checks the current socket principal, room owner and approved membership. The bounded sample worker drops the oldest waiting sample on overload. Socket loss allows authorized HTTP telemetry fallback. Commands still use authenticated HTTP with UUID requestId and durable room receipts. Periodic snapshot reads recover lost invalidations. Reconnecting ranking clients resubscribe.

Vitals include act, current mission, location, acoustic noise radius, health, stamina, fuel, charge, storm intensity, generator state, active device slug and current device score. Percentages are 0–100. No map of future tasks, puzzle answer or enemy position is transmitted. The browser may display the last committed snapshot while a connection recovers. It shows sample age.

## Membership and radio

Create a companion room with POST /v2/rooms. New watch codes contain six uppercase hexadecimal characters. Challenges retain ten. Join and approval are available for ten minutes. The pending view hides vitals. POST /v2/rooms/{code} accepts the following actions.

- join, approve and deny use the existing ownership checks. Approval names the pending operator in target.
- radio sends plain text up to 160 characters. ack names the other participant's message ID in target. The last 16 entries are visible. Delivered means stored by the server. Received means the recipient acknowledged.
- assist requires the active device slug in target and a sample under ten seconds old. It creates a hint message only.
- sos sets target to Navigation, Low health, Generator failure, Low charge, Device or Distress. Contextual requests need fresh telemetry and respectively a mission, health at most 40%, offline generator, charge at most 25% or active mini-game. Distress is available with an approved operator. respond acknowledges the call. The operator can reply by radio and resolve after acknowledgement. The keeper can cancel.
- disconnect removes the operator. depart removes the calling operator. Both clear the shared snapshot and radio log for subsequent operators. close ends the room.

Watch history persists in PostgreSQL with the room. The six-hour sweep removes temporary rooms, membership, history and receipts together. Ranking records have separate retention.
