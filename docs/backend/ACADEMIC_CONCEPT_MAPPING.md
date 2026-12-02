# Academic concept mapping

| Requirement | Source and game demonstration |
| --- | --- |
| Spring Boot MVC and dependency injection | AuthController, SaveController, RunController, TelemetryController. Register through the Unity Account panel and load a cloud checkpoint. |
| Spring Security and data persistence | JwtService, JwtAuthenticationFilter, PlayerRepository, SaveService and Flyway. Show unauthorized retrieval, another account’s empty slot, and persistence after restart. |
| Explicit Java thread management | TelemetryService, TelemetryWriter, WorldClock and SessionRegistry. Show two named workers entering before release, bounded queue rejection and graceful drain. |
| Real networking over TCP | NetworkClient and GameWebSocketHandler. Show an authenticated persistent socket, server weather messages, disconnect and reconnection. |
| Local gameplay authority | SaveSystem, StoryDirector and StormController. Show the same playable campaign offline and the bounded weather layer during Act 3. |

[Evidence and limitations](../../LIGHTHOUSE_BACKEND_NETWORKING_MULTITHREADING_REPORT.md)
