# Phase 13F · Campaign integration

**Status — playable Editor route, acceptance open.** The [review gallery](LIGHTHOUSE_PHASE13EF_GALLERY/index.html) contains spoilers. Start with the [continuous offline session](LIGHTHOUSE_PHASE13EF_GALLERY/Journey.mp4). Its keyboard and mouse input was automated in Unity Play Mode. A human first play, certified performance and subjective approval are outstanding.

## Player-facing changes

- **First Light.** After circuit service, a player still upstairs gets the descent to the tower entrance before the cross-yard fuel route. With the can already available the transfer and ignition states take priority.
- **Night Watch.** Discovering the generator locker while fuel drains now exposes a short preparation route through the west gate to the cellar approach. Opening the gate changes the route. The reserve warning takes precedence. No waiting timer, new key or new item was added.
- **Storm.** The cover survey now also works during the dynamo watch. Occupied shelters drop out. The chart discounts known refuges and penalizes large floor changes. During danger it re-evaluates the destination as the player moves. A stagger offers an escape route. The starter remains optional. Both the failed exposed approach and the successful stealth approach are recorded.
- **Keeper and finale.** Retained the physical radio, recording, ledger, key and photograph instead of adding a second unlock. Retained the post-revelation change in Crane’s behavior. [The last tide](LIGHTHOUSE_PHASE13E_DROWNED_REALISM_REPORT.md) changes physical threat arrival, water contact and retreat. The boarding checkpoint and final ledger remain authoritative.

The changes use [WatchCourse](Assets/_Project/Scripts/UI/WatchCourse.cs), [IslandChart](Assets/_Project/Scripts/UI/IslandChart.cs) and the existing chart discovery store. Discovery guidance does not issue rewards. Selection is a weighted distance heuristic. A known locker can still be behind an intervening door. Existing routing handles the intermediate directions. Scouting is optional and normal guidance must be enabled to receive its reminders.

## Preserved systems and gaps

Existing title cards, context prompts, rebinding, quiet guidance, floor maps, health, injury, stamina, noise, threat, journal evidence, automatic recovery, subtitle and mini-game systems remain in place. No new assets, network commands, reward handlers, save fields, overlay scores or forced chapter durations. No scene or prefab edits in this pass. No binary release or source-control publication.

[Mission flow](LIGHTHOUSE_FIVE_ACT_MISSION_FLOW.md) explains the physical actions. [Objective matrix](LIGHTHOUSE_FINAL_OBJECTIVE_MATRIX.md) locates the story triggers. [Playtest](LIGHTHOUSE_FULL_CAMPAIGN_PLAYTEST_REPORT.md) covers pacing and input. [Regression](LIGHTHOUSE_CAMPAIGN_REGRESSION_REPORT.md) separates automated, service and manual gates.

The automated path already knows the solutions. Its first night includes idle time while the reserve falls. It did not independently demonstrate every optional chart prompt, every accessibility combination or a first-time player's understanding. The Act III descent is dangerous. Review its warning and alternate routes with a new player before tuning pursuit. Avoid inflating the route with extra timers or keys.
