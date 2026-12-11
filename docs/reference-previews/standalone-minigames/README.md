# Standalone mini-game evidence

These screenshots and silent video samples were captured from actual Unity control input at 1280 × 720. The video samples play back captures taken approximately eight times per second.

[Showcase selection](00-showcase.png) · [Technical explanation](00-technical.png) · [Native input trace](native-showcase.txt)

| Challenge | Play | Reward |
|---|---|---|
| Circuit Runner | [Gameplay clip](circuit-runner.mp4) | [Circuit repaired](circuit-runner-result.png) |
| Fuel Flow | [Gameplay clip](fuel-flow.mp4) · [Leaking test](fuel-flow-leak.png) | [Fuel transferred](fuel-flow-result.png) |
| Gear Factory | [Gameplay clip](gear-factory.mp4) | [Flooded restart](gear-factory-result.png) |
| Power Rush | [Gameplay clip](power-rush.mp4) | [Beacon charge](power-rush-result.png) |
| Signal Escape | [Gameplay clip](signal-escape.mp4) | [Signal recovered](signal-escape-result.png) |
| Mechanical Labyrinth | [Gameplay clip](mechanical-labyrinth.mp4) | [Reserve unlocked](mechanical-labyrinth-result.png) |
| Lost Memories | [Gameplay clip](lost-memories.mp4) | [Recording recovered](lost-memories-result.png) |

- [Native Act 1](native-act1.txt) captured world Interact, the real fuse reward, the fuel transfer and A1-B06.
- [Regenerated device bindings](regenerated-bindings.txt) and [Unity desktop regression](editor-regression.txt) came from the disposable project.
- [Java 21 and H2](backend-h2.txt) and [Java 21 and PostgreSQL](backend-postgresql.txt) identify both workers and the repeat submissions that stored zero new rows.
- [Unity-originated events in PostgreSQL](unity-postgresql-rows.txt) and [Java worker commits](unity-java-workers.txt) came from the authenticated native Showcase. The input trace shows offline Fuel Flow completion followed by WebSocket reconnection. [Unity receipt parsing check](unity-receipt.txt)
- [Showcase timing summary](showcase-filming-profile.csv) and [raw frame intervals](showcase-filming-frames.csv.gz) include recording, the scripted inputs and inter-game navigation.
- [Live Power Rush and catch cleanup](live-power-rush.txt) exercised the real crank noise and Crane navigation before submitting the catch request to the normal catch sequence. [Fourteen Drowned](finale-fourteen.txt) records the live advances and beacon recovery.
- [Native Continue through credits](native-campaign-continue.txt) covers Acts 2–5 from the earned Act 2 checkpoint. [Sunrise](real-act5-first-light.png) · [Farewell](real-act5-shoreline.png) · [Final ledger](real-act5-ledger.png) · [Credits](real-act5-credits.png)
- [Native campaign profiling](native-campaign-profile.csv) groups the actual frame intervals by scene and board state. [Act 1 raw frames](native-act1-frames.csv.gz) · [Continued raw frames](native-continued-frames.csv.gz) · [Memory and thermals](native-memory-and-thermal.txt)
- [Connected Act 3 lantern route](connected-lantern.txt) reached safe cover and then Act 4. [Earlier connected descent and catch](connected-courtyard-attempt.txt) · [Power Rush rows in PostgreSQL](connected-power-rows.txt) · [Cabinet exit](phase7b-connected-lantern-exit.png)
- [Campaign Gear Factory](world-gear-factory.txt) used normal Interact and board input after staging Daniel by the generator in the disposable fixture. [Flooded generator after the attempt](gear-factory-campaign-result.png)
- [Final Unity compile, receipt and binding checks](final-build-check.txt)
