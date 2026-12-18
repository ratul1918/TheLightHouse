# Online Challenge implementation and evidence

The implementation adds competitive practice to the existing Unity game and Spring service. No shared 3D simulation or new scene is required.

```mermaid
flowchart LR
    A[Unity host] -->|REST commands| R[Rooms]
    B[Unity rival] -->|REST commands| R
    A <-->|WebSocket| S[SessionRegistry]
    B <-->|WebSocket| S
    S -->|FIFO progress workers| R
    C[WorldClock and RoomClock] --> R
    R --> V[Competitions]
    R --> L[Boards]
    V --> P[(PostgreSQL)]
    R --> P
    L --> P
    R -->|after commit| S
    L -->|after commit| S
```

ConnectedMenu offers quick, private, join, daily, active room discovery, history, recovery and rankings. CoastClient tracks one current room and routes practice events to the server. DeviceShowcase opens the existing station. MiniGameScreen uses the ranked clock and practice controls. MiniGameRewards measures fuel received at the practice lamp. Beacon Survival uses the existing dynamo, stamina and charge. The room does not accept inventory, campaign beat or health commands.

## Recorded match

[Two Unity Editors playing Power Rush](docs/reference-previews/phase34/power.mp4) · [Spring events and client observations](docs/reference-previews/phase34/power-trace.txt) · [PostgreSQL rows](docs/reference-previews/phase34/records.txt)

Both Editors used distinct temporary accounts and automated Unity Input System key holds. Both received start 1797581498755. Their estimated entry offsets were 496 and 154 ms. The 342 ms difference includes polling, rendering and initialization. These are measurements of entry into the client race state, not frame synchronization. Both attempts recorded 20 seconds. Keeper2543de won with 5605 points over Keeperd84134 with 5527. Both used assisted cranking. The first finish reached Spring 35 ms after the scoring interval and the second 90 ms after it.

The silent comparison joins independently sampled Unity frames at two frames per second. Frame indices do not guarantee equal wall times. The footage predates the final menu, socket and timeout refinements. The [protocol](LIGHTHOUSE_CHALLENGE_PROTOCOL_AND_RULES.md) describes scoring and recovery. The [acceptance record](LIGHTHOUSE_CONNECTED_SURVIVAL_FINAL_ACCEPTANCE.md) distinguishes automated device reports from gameplay.
