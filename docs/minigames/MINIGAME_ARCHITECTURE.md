# Standalone mini-game architecture

`DeviceSession.From` resolves the authored interaction target. `MiniGameDefinition` supplies the stable ID, device, objective and level factory. `MiniGameScreen` runs the instruction, active play, authorized operation, result and teardown states. `MiniGameInput` reads the existing Move and Interact actions. The conventional key still uses its physical turn and hold panel.

`ArcadeChallenge` defines input, simulation, drawing and outcome. Its seven implementations own their own level and validation. `ArcadeBoard` rasterizes their shared procedural geometry as a Unity UI mesh. It installs no second camera or render texture. The placement boards and previews share the same rendering code.

`MiniGameRewards` is the boundary between simulation and the authored device. It validates the device’s current prerequisites and obtains the outcome from the owner. Power Rush submits judged inputs while the world is live. Lost Memories holds the transport open until the playback and Stop gates both pass. Only the owner mutates durable state.

`DeviceShowcase` creates an isolated station and sandbox inventory under the existing staging scene. It destroys those instances on replay or navigation. While staged, saving and campaign-facing device events remain suppressed. The same factory, boards, validation and result UI run in the campaign and Showcase.

`GameEvents.MiniGameLifecycle` publishes up to one started and terminal event per attempt and an additional committed reward where applicable. `TelemetryReporter` uses the existing opted-in, authenticated, bounded send queue. Spring validates the payload at REST and WebSocket admission. Its fixed workers write to the existing telemetry table and deduplicate the event UUID within the authenticated account.

### Device feedback

The shared board uses shaded brass, recessed panels and soft indicator lights. Circuit Runner remembers traversed links for the current attempt, including after a short. Power Rush shows the judged lane and timing result at the strike line. These cues follow simulation time and never affect scoring, input, saves or device rewards.
