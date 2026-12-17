# Harrow Rock online demonstration

Use a disposable PostgreSQL database for demonstrations. The automated check creates accounts and artificial finish reports on the real service. Keep those records separate from player rankings.

1. Use the existing server setup in LIGHTHOUSE_BACKEND_FINAL_ACCEPTANCE_REPORT.md with Java 21, PostgreSQL and a private JWT secret. In server run `mvn test` and `mvn spring-boot:run`. Flyway applies V8. Enable LIGHTHOUSE_NETWORK_TRACE=1 for local evidence. Use the same secret across restarts.
2. Open the Unity MainMenu in Play Mode. Default endpoints are http://localhost:8080 and ws://localhost:8080/ws. For a different loopback port set LIGHTHOUSE_API_URL and LIGHTHOUSE_WS_URL before opening Unity. Use TLS on a remote host.
3. Register a keeper, sign in and customize Daniel. Select **Modes / Leaderboards**. Check Profile and Settings. Story Mode uses the existing New Game and Continue flows. A fresh signed-in New Game starts ranked tracking.
4. Choose **Coastguard → Create watch**. Open the operator page on the server at /coastguard.html. Register a second account. Enter the displayed code within ten minutes. Verify the operator sees no vitals before approval. Approve in the menu or use F6 during exploration. F7 denies a pending request.
5. Return to the title without leaving the room, then start the story. Check mission, movement noise and lamp readings after the opening. Cycle calls with F9 and transmit with F3. Acknowledge in the browser. Reply and press F7 in Unity. Press F8 to raise distress, Respond in the browser and F8 to clear it. While a campaign device is active send a hint. Only the player solves it.
6. Restart Spring Boot during a watch. Observe reconnect status, earlier radio entries and fresh telemetry. After reauthentication use Recover last room. Leave the watch before racing.
7. Use separate Unity projects or computers signed into different accounts. Both open **Online Challenge**. Cycle to Power Rush. Host a private room and enter its code on the second client. Keep both challenge panels open. Start the countdown. Match arrows or hold Interact for the assisted category. The server clock keeps running through pauses. Return to Standings. Repeat with Circuit Runner, collecting all three nodes. Public codes are listed on the challenge page. Daily can start solo.
8. In Leaderboards select the device and assistance filter. Compare the two entries with the browser rankings. Use difficulty 1 for devices. Compare story times only after real act completions. The clock includes load times and network latency.
9. Stop the service and exercise local Continue. Preserve the local save if prompted to resolve a conflict. Restart the service and check account and cloud status. Offline play never requires a race or companion session.

## Repeatable checks

Run `python3 tools/connected/check.py 8080` against an isolated local test instance. Python 3 uses only the standard library. Run once per clean database for a repeatable ranking set. It exercises the HTTP contracts using three accounts and eight concurrent workers. It does not operate Unity controls. The evidence directory contains a separate live two-Editor race and the browser watch recording.

For a read-only database check use `SELECT category, difficulty, assisted, count(*), min(elapsed) FROM coast_results GROUP BY 1,2,3 ORDER BY 1,2,3`. Compare the last run with `SELECT beats, retries, deaths, outcome FROM ranked_runs JOIN runs ON run_id=runs.id ORDER BY split_at DESC LIMIT 1`. Keep bearer tokens, private codes and connection credentials off the projector.
