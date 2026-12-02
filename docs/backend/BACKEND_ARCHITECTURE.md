# Backend architecture

Unity owns authored campaign, checkpoint contents and every story or gameplay decision. Spring Boot 3.4.5 owns authenticated account lookup, optimistic cloud revisions, run history, telemetry processing and scheduled environmental suggestions. PostgreSQL 16 and Flyway preserve data across processes.

```mermaid
flowchart LR
  A[Unity Account and SaveSystem] -->|HTTP REST| B[Spring MVC and Security]
  N[Unity NetworkClient] <-->|WebSocket over TCP| W[Authenticated sessions]
  B --> D[(PostgreSQL)]
  W --> T[Bounded telemetry queue]
  B --> T
  T --> P[Two transactional workers]
  P --> D
  C[Shared storm scheduler] --> W
  N --> G[Unity authored Act 3 weather]
```

The user record is the authority for save and run ownership. Spring transactions lock the player row before a cloud write and compare the server revision inside that transaction. Flyway V4 migrates existing saves into slot 1 and adds the composite unique key and lookup indexes. V5 persists revoked JWT IDs and their expiry. The application loads current revocations on startup. Single-instance deployment is the verified topology. Multi-instance deployment needs shared revocation invalidation across running processes.

Environment secrets are supplied by deployment. The default server listener and the Compose database bind to loopback. For a deployment, configure the interface and put the service behind a TLS reverse proxy. Restrict management access and redact legacy WebSocket query strings. Production serves only the health actuator endpoint.
