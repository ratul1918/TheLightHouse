# Global rankings and campaign timing · phase 2

The Unity menu exposes Full Story, Chapters, Mini-games and Survival. The top three and the caller's personal rank use the current difficulty, assistance, edition and period. Profile summarizes persisted campaigns, survival outcomes, chapters, device successes and best times. Individual positions are shown on the selected leaderboard. The browser offers paginated rankings. The default edition is 2.1. See [ranking and timing rules](LIGHTHOUSE_RANKING_AND_TIMING_RULES.md).

```mermaid
flowchart LR
    RunTracker -->|ordered beats| Boards
    DeviceShowcase -->|registered attempt| Rooms
    Rooms --> Boards
    Boards -->|same transaction| DB[(Runs, act times, attempts and results)]
    Boards -->|committed change| SessionRegistry
    SessionRegistry -->|matching subscription| Clients[Unity and browser]
    Clients -->|filtered GET| Boards
```

## Evidence

| Check | Result |
|---|---|
| Two independent Unity clients | [Dual trace](docs/reference-previews/phase12/dual.txt) includes two private assisted Power Rush races. The first pair completed at 5.061 and 5.847 seconds. The recorded pair completed at 9.420 and 10.318 seconds. Both clients agreed on order and received both board notifications. |
| Visual evidence | [Unity podium](docs/reference-previews/phase12/podium.jpg), [browser race board](docs/reference-previews/phase12/board.jpg), [scripted story board](docs/reference-previews/phase12/story.jpg) and [two-Editor footage](docs/reference-previews/phase12/race.mp4). Race images are paired by sample index at 3 fps without audio. Use server times for measurement. |
| Browser subscriptions | [Browser trace](docs/reference-previews/phase12/board-trace.txt) shows the two new entries arriving. [Restart trace](docs/reference-previews/phase12/recovery.txt) shows the same board after restart. |
| PostgreSQL 16 | [Records](docs/reference-previews/phase12/records.txt) include five timed splits, an authenticated story finish, survival and four Unity race finishes. The test database is disposable. Keeper rows are Unity players. QA-prefixed accounts are scripted submissions, including the first-place QA row visible on the podium. |
| Contract verification | [222 requests](docs/reference-previews/phase12/contracts.txt) using [the standard-library runner](tools/connected/check.py) exercised all 15 categories, three accounts, eight concurrent request workers, all 34 IDs, assistance filters, difficulty isolation, duplicate and invalid operations. Local median 6.23 ms and p95 23.65 ms include registration and rejected requests. |
| Regressions | [Java 21 tests](docs/reference-previews/phase12/concurrency.txt) passed 15 cases using H2, including cloud, authorization, invalid ending, owner-only recovery and duplicate protection. [Unity checks](docs/reference-previews/phase12/unity.txt) include campaign, saves, AI, controls and scene validation. |

A separate [same-account Gear Factory API check](docs/reference-previews/phase12/personal-best.txt) improved the scripted result from 2097 ms at rank 2 to 1365 ms at rank 1. The profile retained two completions and the faster best time. Weekly filtering, page two and legacy separation passed.

## Remaining limits

The test campaign used ordered API submissions with enforced timing delays. It was not an end-to-end ranked Unity campaign. All seven devices had server contract coverage. Only Power Rush had two independent ranked Unity players. Two pairs of accounts demonstrated live insertions. A returning Unity player improving the same personal best, week rollover, historical pagination at scale, local checkpoint recovery after a full Unity relaunch and simultaneous client reconnection still need end-to-end confirmation. Existing local saves load without a run reference. Cloud-only restores default to unranked. The full earlier Play Mode campaign suite was not repeated for this revision.

A podium label initially collided with its background image in Unity. Attaching the text to a separate child fixed the exception and both Editors completed the rerun. Screen capture adds overhead. There is no standalone performance claim or human acceptance sign-off. No production scores were inserted.
