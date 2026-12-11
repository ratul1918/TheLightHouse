# Faculty demonstration

1. Start at the Main Menu and open **Mini-game Showcase**. Play Circuit Runner. Show its three nodes and use **How it works** to explain graph connectivity and collision.
2. Open Power Rush. Play a few notes, then show how Assist spends stamina and changes the demonstration beacon. Play Fuel Flow or Gear Factory to show routing or rotation propagation.
3. Return to the Main Menu and enter the campaign. Inspect the Act 1 meal, then access the lighthouse tower and play Circuit Runner at the fuse box. Show the spare cartridge in inventory, the repaired circuit and the existing lamp objective.
4. For the online demo, sign in before launching Showcase or the campaign. Observe F3 in a development campaign player and compare its queue receipt to the worker log and PostgreSQL row. When demonstrating cloud sync, use a committed campaign checkpoint. Showcase creates no cloud checkpoint.
5. Stop the disposable server while remaining signed in. Complete or retry a challenge, show the local result, then restart the same server and database with the same signing key. Observe reconnection and check the database for the buffered result.

## Start the demo server

Use Java 21 and Maven with the existing PostgreSQL setup. Follow the [backend runbook](../backend/ACADEMIC_DEMO_RUNBOOK.md) for Compose or a private native PostgreSQL cluster. From the same configured shell run:

```sh
cd server
mvn clean test
mvn -DskipTests package
java -jar target/lighthouse-server-0.1.0.jar --logging.level.com.thelighthouse.server.telemetry=DEBUG
```

Connect Unity to the loopback `LIGHTHOUSE_API_URL` and `LIGHTHOUSE_WS_URL` configured in the backend runbook. Start two authenticated clients and finish challenges close together to demonstrate concurrent submissions. Look for committed batches from `lighthouse-telemetry-1` and `lighthouse-telemetry-2`. Query your disposable database through `psql`:

```sql
SELECT event_id, payload_json::json ->> 'gameId' AS game,
       payload_json::json ->> 'mode' AS mode,
       payload_json::json ->> 'outcome' AS outcome, created_at
FROM telemetry_events
WHERE type = 'MINI_GAME'
ORDER BY created_at DESC
LIMIT 20;
```

F3 receipts count queue admission. Worker DEBUG records mark completed transactions. The SQL rows establish persistence. Cloud revision is reported separately by the save UI. The server connection is an authenticated WebSocket over TCP. The existing course mapping has no evidenced requirement for a separate raw socket exercise.
