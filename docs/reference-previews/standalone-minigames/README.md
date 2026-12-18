# Standalone mini-game evidence

These screenshots and silent video samples were captured from actual Unity control input at 1280 × 720. The video samples play back captures taken approximately eight times per second.

Showcase selection · Technical explanation · [Native input trace](native-showcase.txt)

| Challenge | Play | Reward |
|---|---|---|
| Circuit Runner | Gameplay clip | Circuit repaired |
| Fuel Flow | Gameplay clip · Leaking test | Fuel transferred |
| Gear Factory | Gameplay clip | Flooded restart |
| Power Rush | Gameplay clip | Beacon charge |
| Signal Escape | Gameplay clip | Signal recovered |
| Mechanical Labyrinth | Gameplay clip | Reserve unlocked |
| Lost Memories | Gameplay clip | Recording recovered |

- [Native Act 1](native-act1.txt) captured world Interact, the real fuse reward, the fuel transfer and A1-B06.
- [Regenerated device bindings](regenerated-bindings.txt) and [Unity desktop regression](editor-regression.txt) came from the disposable project.
- [Java 21 and H2](backend-h2.txt) and [Java 21 and PostgreSQL](backend-postgresql.txt) identify both workers and the repeat submissions that stored zero new rows.
- [Unity-originated events in PostgreSQL](unity-postgresql-rows.txt) and [Java worker commits](unity-java-workers.txt) came from the authenticated native Showcase. The input trace shows offline Fuel Flow completion followed by WebSocket reconnection. [Unity receipt parsing check](unity-receipt.txt)
- [Showcase timing summary](showcase-filming-profile.csv) and [raw frame intervals](showcase-filming-frames.csv.gz) include recording, the scripted inputs and inter-game navigation.
- [Live Power Rush and catch cleanup](live-power-rush.txt) exercised the real crank noise and Crane navigation before submitting the catch request to the normal catch sequence. [Fourteen Drowned](finale-fourteen.txt) records the live advances and beacon recovery.
- [Native Continue through credits](native-campaign-continue.txt) covers Acts 2–5 from the earned Act 2 checkpoint. Sunrise · Farewell · Final ledger · Credits
- [Native campaign profiling](native-campaign-profile.csv) groups the actual frame intervals by scene and board state. [Act 1 raw frames](native-act1-frames.csv.gz) · [Continued raw frames](native-continued-frames.csv.gz) · [Memory and thermals](native-memory-and-thermal.txt)
- [Connected Act 3 lantern route](connected-lantern.txt) reached safe cover and then Act 4. [Earlier connected descent and catch](connected-courtyard-attempt.txt) · [Power Rush rows in PostgreSQL](connected-power-rows.txt) · Cabinet exit
- [Campaign Gear Factory](world-gear-factory.txt) used normal Interact and board input after staging Daniel by the generator in the disposable fixture. Flooded generator after the attempt
- [Final Unity compile, receipt and binding checks](final-build-check.txt)
