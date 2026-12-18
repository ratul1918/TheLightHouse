# Authorized classroom LAN

1. Use a dedicated host, PostgreSQL database and demonstration accounts. Keep the existing player database separate. Back up any data before migration. Use Java 21 and Maven. Load DATABASE_PASSWORD and JWT_SECRET from the host secret store. Retain the same signing key across restarts. Do not put credentials in URLs, recordings or Git.
2. From the repository root, start the existing local database with `docker compose up -d --wait postgres`. Alternatively supply DATABASE_URL and DATABASE_USER for a prepared PostgreSQL instance. The default JDBC endpoint uses localhost port 5433 and database lighthouse. Keep database access restricted to the server.
3. Run `cd server && mvn test && mvn spring-boot:run`. Flyway applies migrations through V10. Spring listens on 127.0.0.1 and PORT defaults to 8080. Use LIGHTHOUSE_NETWORK_TRACE=1 only during controlled evidence capture. A single Spring instance owns live sockets.
4. Put a trusted HTTPS reverse proxy on the host, restricted to authorized classroom clients. Forward the complete origin to Spring, including Authorization and WebSocket Upgrade at /ws. Match the certificate to the host DNS name. Disable request logging of credentials and socket tickets. Leave PostgreSQL and the Spring loopback listener off the LAN. Check host firewall permissions and wireless client isolation with the network administrator.
5. Substitute the real trusted hostname for keeper.example.edu. Set these variables in the process that launches each Editor. A previously running Hub will not inherit new shell variables.

```sh
export LIGHTHOUSE_API_URL=https://keeper.example.edu
export LIGHTHOUSE_WS_URL=wss://keeper.example.edu/ws
```

6. Open MainMenu in separate Unity projects on the two computers. Confirm each displays its own live account. Open https://keeper.example.edu/coastguard.html in the operator browser. Check that the certificate is trusted and the live indicator survives refresh and sign-in. Remote plaintext endpoints are rejected by NetworkConfig. If clients see only local service, inspect the launch environment and proxy before changing game settings.
7. Follow the [demo guide](LIGHTHOUSE_FINAL_ACADEMIC_DEMO_GUIDE.md). Log out and stop the proxy when finished. Keep the database volume. The measured sessions used loopback. A second physical computer, campus DNS, firewall and certificate trust remain to be checked on site.
