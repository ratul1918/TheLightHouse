# The LightHouse · 25% project demo

**Opening line**  
“The LightHouse is a first-person horror game. Daniel Hale has come to Harrow Rock to replace a missing lighthouse keeper. Before he boards the ferry, I’ll give him a blue jacket. Watch what happens to that choice when I sign out and come back.”

This six-minute demonstration follows one feature across the project. The 25% refers to the scope of the review. It does not measure completion of the game. Start the services [before presenting](#before-presenting). Use the current Unity project and a disposable local save slot. Local campaign slots can be shared across accounts on this device.

| Time | Show | Explain |
| --- | --- | --- |
| 0:00–1:00 | Keeper’s Log and the main menu | Who is playing, and what can the player do offline? |
| 1:00–2:00 | New Game and Board the ferry | When does a preview become a saved choice? |
| 2:00–3:30 | Spring controllers and the token filter | How does the server decide whose profile to change? |
| 3:30–4:30 | The PostgreSQL query | What did the server actually store? |
| 4:30–5:15 | Docker Compose and the health checks | Where does the database run, and why do the records survive a restart? |
| 5:15–6:00 | Sign in again and reopen New Game | Does the same account get the same outfit back? |

## 1. Unity menu

Open **TheLightHouse → Play Game (MainMenu)** in Unity 6000.6.6f1. After the studio card, choose **Create account**. Show a mismatched password confirmation, correct it, and register a fresh demo account such as `keeper25`. Use a disposable password of at least eight characters and at most 72 UTF-8 bytes. Choose **Account → Sign Out**, then sign in again.

> “Unity checks the form before it sends the request. A mismatch stays on this screen. When the server accepts the credentials, Unity receives a token and asks for this player’s profile. Offline guest also opens the menu, with preferences stored on this device.”

Show **Profile loaded** and the menu. **New Game** opens character setup. **Continue** needs a readable local checkpoint or an available cloud checkpoint. **Load Game** and **Chapter Select** provide other ways back into the campaign. **Settings** changes local options. **Mini-game Showcase** lets players try challenges separately. Keep the demo on New Game.

In [MainMenu.cs](../../Assets/_Project/Scripts/UI/MainMenu.cs), show `Start`, `Authenticate`, `LoadProfile` and `CheckContinueState`. [AuthClient.SignIn](../../Assets/_Project/Scripts/Network/AuthClient.cs) selects the registration or login URL and starts a coroutine. Unity can keep drawing the menu while the HTTP request runs. The client sends only the username and password. Confirmation stays in the UI.

[Sign-in screen](../reference-previews/keeper-setup/02-account.jpg) · [Confirmation error](../reference-previews/keeper-setup/03-mismatch.jpg) · [Main menu](../reference-previews/keeper-setup/04-menu.jpg)

## 2. The moment the profile changes

If time allows, run the [SQL query](#4-postgresql-proof) once after registration. Expect an account row with empty profile columns. Then choose **New Game**. Cancel if a confirmation would replace progress you need. Rotate Daniel and select these colors from top to bottom.

| Field | Selection | Stored ID |
| --- | --- | ---: |
| Jacket | Atlantic | 1 |
| Sweater | Ochre | 4 |
| Trousers | Slate | 5 |
| Boots | Oxblood | 3 |
| Difficulty | Story | 0 |

Select **Choose difficulty → Story → Board the ferry**. Stop the gameplay demonstration at **The crossing**.

> “The preview edits a copy of Daniel’s profile. Boarding sends the five choices together. The blue jacket is color number one. We’ll look for that same number in the database.”

[DepartureScreen.Show](../../Assets/_Project/Scripts/Keeper/DepartureScreen.cs) copies the current profile. `Depart` disables repeat clicks, then calls [KeeperProfileClient.Exchange](../../Assets/_Project/Scripts/Network/KeeperProfileClient.cs) for a signed-in player. With no draft the client uses GET. With a draft it uses PUT and serializes the complete object as JSON.

```http
PUT /profile HTTP/1.1
Authorization: Bearer <redacted>
Content-Type: application/json

{"jacket":1,"sweater":4,"trousers":5,"boots":3,"difficulty":0}
```

**Profile saved** means the HTTP write succeeded. **Profile synced** means Unity also received the WebSocket message `PROFILE_SAVED`. REST success is enough to depart. A failed signed-in save offers a retry or a return to Account. A guest skips the network write and sees **Saved locally**. [KeeperProfile.Commit](../../Assets/_Project/Scripts/Keeper/KeeperProfile.cs) caches preferences in PlayerPrefs under a guest or account key.

[Selected colors](../reference-previews/keeper-setup/06-turned.jpg) · [Difficulty](../reference-previews/keeper-setup/08-difficulty.jpg) · [The crossing](../reference-previews/keeper-setup/09-intro.jpg)

## 3. Spring Boot code logic

> “Unity never needs a database password. It sends requests to our Java server. Spring verifies the account, validates what the player sent and chooses which row to write.”

The [Maven project](../../server/pom.xml) uses Java 21 and Spring Boot 3.4.5. [LighthouseServerApplication.main](../../server/src/main/java/com/thelighthouse/server/LighthouseServerApplication.java) starts Spring. Spring creates the controllers and supplies their dependencies through their constructors.

### Registration and login

Open [AuthController.java](../../server/src/main/java/com/thelighthouse/server/auth/AuthController.java). The class mapping `/auth` combines with each method mapping. `@RequestBody` converts JSON to the Java credentials record. `@Valid` checks the declared rules. The controller also checks the password’s UTF-8 byte count.

| Request | What the code does | Result |
| --- | --- | --- |
| `POST /auth/register` | Trims the username, checks uniqueness, hashes the password with BCrypt, saves the player and issues a signed JSON Web Token (JWT). | 201 on creation, 409 for a duplicate, 400 for invalid input |
| `POST /auth/login` | Looks up the player and calls `passwords.matches` against the stored hash. | 200 with a token, 401 for incorrect credentials |
| `GET /auth/me` | Returns the username from the authenticated identity so Unity can verify it. | 200 with the username |
| `POST /auth/logout` | Records the token ID and expiration in `revoked_sessions` and closes that session’s sockets. | 204 on success, then 401 if the old token requests a profile |

[SecurityConfig](../../server/src/main/java/com/thelighthouse/server/security/SecurityConfig.java) supplies the BCrypt encoder. [Player](../../server/src/main/java/com/thelighthouse/server/player/Player.java) maps Java fields to the `players` table. [PlayerRepository](../../server/src/main/java/com/thelighthouse/server/player/PlayerRepository.java) uses Spring Data JPA for account queries. The database unique constraint still protects the username if two registrations race.

### Reading and writing a private profile

1. Unity holds the token in memory and sends it in the Authorization header. [JwtAuthenticationFilter](../../server/src/main/java/com/thelighthouse/server/security/JwtAuthenticationFilter.java) calls [JwtService](../../server/src/main/java/com/thelighthouse/server/security/JwtService.java) to check the signature, expiration and revocation status. A protected request without a valid token gets 401.
2. [ProfileController.get](../../server/src/main/java/com/thelighthouse/server/player/ProfileController.java) reads the authenticated username. With no profile row, it returns `0, 0, 0, 0, 1`, meaning original clothes and Survival. Reading defaults creates no row.
3. `ProfileController.put` validates all five fields. Clothes accept 0–5 and difficulty accepts 0–2. A missing field or boots value of 8 returns 400. The token determines the owner, so the JSON needs no player ID.
4. `TransactionTemplate` groups the write in a transaction. `lockByUsername` makes competing writes for the same player wait their turn. `JdbcTemplate` binds the values to SQL parameters. An UPDATE changes the existing row. If zero rows changed, an INSERT creates the first profile.
5. After commit, Spring logs `Keeper profile committed`, asks [SessionRegistry](../../server/src/main/java/com/thelighthouse/server/ws/SessionRegistry.java) to notify connected sessions and returns the saved outfit. HTTP carries the request and response. WebSocket allows an additional live notification over an open connection.

## 4. PostgreSQL proof

In a second terminal at the repository root, run the following for the Docker setup. Replace `keeper25` with the exact demo username. Keep the same query for both readings.

```sh
docker compose exec -T postgres psql -U lighthouse -d lighthouse <<'SQL'
SELECT p.username, k.jacket, k.sweater, k.trousers, k.boots, k.difficulty
FROM players p
LEFT JOIN keeper_profiles k ON k.player_id = p.id
WHERE p.username = 'keeper25';
SQL
```

| When | username | jacket | sweater | trousers | boots | difficulty |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| New registration | keeper25 | NULL | NULL | NULL | NULL | NULL |
| After boarding | keeper25 | 1 | 4 | 5 | 3 | 0 |

> “The LEFT JOIN keeps the account visible even before it has an outfit. Now we can see all five choices. The first value is 1, which is the blue jacket we selected.”

[V1](../../server/src/main/resources/db/migration/V1__create_players.sql) gives each player an ID and unique username. [V7](../../server/src/main/resources/db/migration/V7__keeper_profile.sql) makes `keeper_profiles.player_id` both a primary key and a foreign key to `players.id`. The primary key prevents a second profile for the same player. The foreign key requires a real account. CHECK constraints enforce valid IDs. A later outfit save updates that row and its timestamp.

The other tables serve different purposes. `saves` holds campaign checkpoints for up to three slots per player. `runs` records play sessions. `telemetry_events` records game events. `revoked_sessions` remembers signed-out token IDs until expiration. A profile row alone does not enable Continue.

## 5. Docker and startup

Show [docker-compose.yml](../../docker-compose.yml), [application.yml](../../server/src/main/resources/application.yml) and `docker compose ps`.

> “Docker runs PostgreSQL 16. Unity and the Java server run on the host. Unity calls Spring on port 8080. Spring connects to local port 5433, which Docker forwards to PostgreSQL on port 5432. The named volume keeps the data when we stop the container.”

- The `postgres:16-alpine` image supplies PostgreSQL. Compose creates the running container. The database and its user are both named `lighthouse`.
- The port mapping binds to `127.0.0.1`. The volume `lighthouse-postgres` mounts at `/var/lib/postgresql/data`.
- `pg_isready` checks database readiness. When Spring starts, Flyway applies pending migrations V1–V7 in order, including the Java [V4 migration](../../server/src/main/java/db/migration/V4__scope_saves_to_slots.java). Hibernate validates the mapped schema. Spring’s health endpoint checks the application and datasource.

## 6. Close the demonstration

Restart Unity Play Mode. Sign in with the same account, check for **Profile loaded** and reopen **New Game** using the expendable slot. Show the restored swatches and back out before boarding again. If the menu says **Cached preferences**, the preview by itself cannot establish a successful remote read. Show the SQL result and check the server.

> “Daniel is wearing the same blue jacket. We saw Unity send the value 1, Spring associate it with the signed-in player, and PostgreSQL return it on the next visit.”

## Before presenting

Use two terminals at the repository root. Start Docker Desktop and check that Maven uses Java 21. Use the Unity Editor with the default loopback settings in [NetworkConfig](../../Assets/_Project/Resources/NetworkConfig.asset). Leave automatic demo credentials unset. Keep passwords, tokens and the contents of environment files off the projector.

### Docker route

On the demo Mac, the project’s Java 21 installation is available at the path below. The system Java may be a different version. Run this in the first terminal before starting Maven, or set `JAVA_HOME` to your own JDK 21 directory.

```sh
export JAVA_HOME="$HOME/Library/Application Support/TheLightHouse-Demo/jdk21"
export PATH="$JAVA_HOME/bin:$PATH"
java -version
```

For a **fresh** demo, the following creates a private local environment file only when none exists. If the project already has a database volume, use its original credentials. Changing a password in the file does not reset an initialized database. Use only a trusted, shell-compatible demo environment file.

```sh
if [ ! -e .env ]; then
  (umask 077
   printf 'DATABASE_PASSWORD=%s\nJWT_SECRET=%s\n' \
     "$(openssl rand -hex 24)" "$(openssl rand -hex 32)" > .env)
fi
set -a
. ./.env
set +a
export DATABASE_URL=jdbc:postgresql://127.0.0.1:5433/lighthouse
export DATABASE_USER=lighthouse PORT=8080
docker compose config -q
docker compose up -d --wait postgres
docker compose ps
mvn -version
mvn -f server/pom.xml -DskipTests package
java -jar server/target/lighthouse-server-0.1.0.jar
```

Compose reads `.env` for configuration. Sourcing the file with export enabled also gives the separately launched Java process the password and JWT signing secret. Keep this terminal open. In terminal two run the checks below. Expect a healthy database and a Spring response containing `"status":"UP"`.

```sh
docker compose ps
curl -fsS http://127.0.0.1:8080/actuator/health
```

To demonstrate persistence, stop the demo Spring process with Ctrl+C, run `docker compose stop postgres`, then `docker compose up -d --wait postgres`. Repeat the SQL query and restart the JAR in the same configured shell before signing in again. For cleanup, stop Spring and use `docker compose stop postgres`. Keep the volume.

### Mac fallback if Docker is unavailable

Use [keeper-demo.sh](../../scripts/keeper-demo.sh) with Java 21, Maven and Homebrew PostgreSQL 16. Run `./scripts/keeper-demo.sh` in terminal one and `./scripts/keeper-demo.sh records` in terminal two after boarding. End Spring with Ctrl+C, then run `./scripts/keeper-demo.sh stop`.

This script runs **native PostgreSQL on port 55438** with a separate database. It uses the same Spring port 8080. Run only one setup at a time. With this fallback, explain Compose from the file and identify the running database as native. If Unity is unavailable, use the [recorded walkthrough](../reference-previews/keeper-setup/README.md) and [matching SQL and server logs](../reference-previews/keeper-setup/verification.txt) as recorded evidence.

## Questions to rehearse

**Why check the same input twice?** Unity gives immediate feedback. Spring must still validate requests from other clients. PostgreSQL also enforces the stored ranges.

**Why use a token after login?** The client can identify the session without resending the password on every request. The server verifies the token and rejects expired or revoked sessions.

**Why use both JPA and JDBC?** JPA handles player lookup and locking. JDBC lets the profile controller specify the join and the exact update or insert.

**What happens if the socket disconnects?** A successful HTTP save can still complete. If the HTTP write itself fails, the signed-in player must retry or return to Account.

**How can we demonstrate access control?** [KeeperProfileTest](../../server/src/test/java/com/thelighthouse/server/KeeperProfileTest.java) registers two players and checks separate data, invalid input, unauthenticated access and logout. Run `mvn -f server/pom.xml -Dtest=KeeperProfileTest test` for the default in-memory H2 test. For PostgreSQL tests, use an isolated test database as described in the [backend runbook](../backend/ACADEMIC_DEMO_RUNBOOK.md).
