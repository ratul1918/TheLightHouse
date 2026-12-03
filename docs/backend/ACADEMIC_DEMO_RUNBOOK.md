# Academic demo runbook

Use Java 21, Maven 3.9, PostgreSQL 16 and Unity 6000.6.6f1. The repository has no Maven Wrapper. Keep this demo on loopback and use credentials created for the demo. Keep the same signing key across a restart so a valid Unity session can reconnect.

## Start Spring Boot and PostgreSQL

For Compose, copy .env.example to .env, set DATABASE_PASSWORD and generate a signing key with openssl rand -hex 32. Export the variables in the shell running Maven or the server.

```sh
docker compose up -d postgres
cd server
mvn test
mvn -DskipTests package
java -jar target/lighthouse-server-*.jar
```

For an isolated native PostgreSQL instance when the Docker daemon is unavailable, the following commands create a private temporary cluster and dedicated database. They use local trust authentication restricted to the loopback listener. Use this setup solely for local tests.

```sh
demo=$(mktemp -d /tmp/lighthouse-demo.XXXXXX)
chmod 700 "$demo"
initdb -D "$demo/pg" -A trust --no-locale -E UTF8
pg_ctl -D "$demo/pg" -l "$demo/postgres.log" -o "-h 127.0.0.1 -p 55439 -k $demo" -w start
createdb -h 127.0.0.1 -p 55439 -U "$(id -un)" lighthouse_qa
export DATABASE_URL=jdbc:postgresql://127.0.0.1:55439/lighthouse_qa
export DATABASE_USER="$(id -un)" DATABASE_PASSWORD= PORT=18089
export JWT_SECRET="$(openssl rand -hex 32)"
export LIGHTHOUSE_NETWORK_TRACE=1
cd server
mvn -DskipTests package
cp target/lighthouse-server-*.jar "$demo/server.jar"
java -jar "$demo/server.jar"
```

Verify service health using curl against http://127.0.0.1:18089/actuator/health. The server startup log shows the datasource and migration version.

## Demonstrate Unity

Set LIGHTHOUSE_API_URL to http://127.0.0.1:18089 and LIGHTHOUSE_WS_URL to ws://127.0.0.1:18089/ws before launching a disposable Unity project. Select Account, register a fictional username, sign out and log in again. Choose New Game and let the Boatman reach the dock checkpoint. Use a separate clean save profile to demonstrate cloud-only Continue. In Act 3, press F3 to show connection, telemetry, sequence and weather values. Compare matching storm sequence and intensity in the logs with trace enabled.

The BackendCampaignValidation.Run Editor entry point uses the same menu button actions. Set the disposable Unity product name to end in Backend QA and set LIGHTHOUSE_BACKEND_EVIDENCE to an existing private log directory. The fixture requires port 18089. A fresh username and password are generated for the run. With LIGHTHOUSE_BACKEND_RESTART=1 it writes stop-request and restart-request markers in the evidence directory. When the first appears, terminate only the isolated server with SIGTERM. When the second appears, restart the same copied JAR with the same database and signing key. Review the terminal and log markers before ending the fixture.

Use LIGHTHOUSE_BACKEND_ACT4_OUTAGE=1 to exercise the recorder and ledger instead of the Act 3 dynamo. The two markers are emitted during live playback and after the offline ledger interaction. The fixture checks the local A4-B03 checkpoint, unique pages, reconnected revision and single run. Add LIGHTHOUSE_BACKEND_CONFLICT=1 to exercise both cloud conflict choices before the outage.

## Verify isolation and concurrency

```sh
cd server
mvn test
SPRING_DATASOURCE_URL="$DATABASE_URL" SPRING_DATASOURCE_USERNAME="$DATABASE_USER" \
  SPRING_DATASOURCE_PASSWORD="$DATABASE_PASSWORD" mvn test
```

Use a separate database for the Maven PostgreSQL test pass. Show the two simultaneous telemetry worker entries, the queue rejection and graceful drain in the concurrency test. The live protocol test connects two independent authenticated clients, verifies a committed checkpoint event belongs to each, exercises a concurrent save and checks authorization after logout.

For a local diagnostics demo, configure a separate `ADMIN_DEV_TOKEN` and inspect `/admin/stats` using an Authorization Bearer header. Display the JSON response and keep the credential outside the recording. Use the Java 21 `jcmd <server-pid> Thread.print` command to show the named storm clock and telemetry workers. The queue and commit counters report live activity.

Stop Spring Boot with SIGTERM or Ctrl-C. For the private cluster, run pg_ctl -D "$demo/pg" -m fast -w stop. Compose users may run docker compose stop postgres to keep their database volume.
