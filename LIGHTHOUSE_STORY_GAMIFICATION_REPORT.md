# Harrow Rock • Story expansion

[Gameplay recordings](docs/reference-previews/paired/index.html) · [Route and objective matrix](LIGHTHOUSE_GAMEPLAY_AND_OBJECTIVE_MATRIX.md) · [Rules](LIGHTHOUSE_ACHIEVEMENT_AND_RANKING_RULES.md) · [Regression evidence](LIGHTHOUSE_CONNECTED_SURVIVAL_REGRESSION_REPORT.md)

## Player experience

Daniel can now use the watch log to plan around a dangerous descent, check his condition, track two optional goals in each chapter and review past watches. The evidence board adds a second use for material already found. In the cellar, an optional flashlight survey follows the direction of the prints. The same final interaction still activates the encounter. The lamp, food, axe, hiding, breath control, health recovery and enemy investigation keep their existing costs and timing. No scene, prefab, performance preset, voice, hand asset, cinematic or soundtrack was replaced.

The new prompts prioritize retreat after an actual stagger, warn when stamina is too low to sustain cranking, and direct the player to use cover between strokes. Goals are informational. There is no new inventory grant, alternate ending or competition bonus. The player can let the generator remain flooded and finish the storm from the cabinet. The first three failed descents in the [original recording](docs/reference-previews/paired/before.mp4) are why the field notes warn about the stairs.

## Investigation

![Journal deduction during play](docs/reference-previews/paired/board.jpg)

The board uses the radio greeting, Marguerite record, lighthouse warning, recording, harbor ledger, existing photograph and last diary. It reads committed story knowledge. Original pages, the recording transcript and the photograph remain in the evidence list. Charted places are available without revealing unvisited rooms.

Choose one source, then another. Selecting the first twice releases it. A wrong association consumes nothing. The two logbook pages suggest the cellar. The greeting and tape suggest the written records. The tape and ledger explain why Daniel was expected. The photograph and final diary can be linked only after both revelations. Established links can be reviewed. No deduction sends a story signal or changes a lock.

## Architecture and persistence

~~~mermaid
flowchart LR
  Director[StoryDirector] --> Saves[SaveSystem]
  Devices[Campaign device events] --> Log[WatchLog]
  Encounters[Hiding, sound and sightings] --> Log
  Log <--> Saves
  Log <--> Journal[Journal and chart]
  Saves --> Local[Keeper checkpoint]
  Saves --> Cloud[Authenticated save]
  Cloud --> DB[(PostgreSQL)]
  Log -->|counts| Coast[CoastClient]
  Coast -->|approved WATCH_V2| Browser[Operator]
  Director --> Runs[RunTracker]
  Runs --> Boards[Server splits]
  Boards --> DB
  DB -->|after commit| Socket[Board notifications]
~~~

SaveSystem attaches the log once. Chart discoveries, board associations, per-act counters, summary text and personal distinction keys travel in existing mission flags. Older saves default to untracked work. Retry increments the run counter before the scene reload and leaves the original ranked start intact. Guest and account slots remain separate. Timers are session measurements, not competitive input. The journal reads the active checkpoint. A new campaign replaces its local reports. Personal bests remain device-local and authenticated chapter splits remain on the server.

V11 adds a unique player/badge pair and records the milestone count at the first resolved operator answer on a ranked run. SaveService only accepts the eight personal badge IDs from save flags. The profile derives the two online distinctions separately. The browser receives two bounded counts over the existing telemetry stream. It receives no clue text from the board. The same authenticated room membership and hint checks apply.

![Approved browser station during Circuit Runner](docs/reference-previews/paired/watch.png)

## Human review

- Check both flashlight targets with the torch at actual eye height. Confirm leaving the trail unexamined still permits normal progress.
- Try a wrong pair, clear it, and establish a correct pair. Check the photographed subjects and the timing of the reveal.
- Read the chapter header, Notes, profile and operator display at both target resolutions and all guidance levels.
- Check that breathing, noise, interruption feedback and the radio never obscure dialogue. Review the cabinet exit and narrow stair cases.
- Watch all fourteen retreats, the farewell, departure ledger and credits at normal speed. Inspect controller and keyboard navigation.
- Review the grading incentives with players who skip the flooded generator. No automated run constitutes human acceptance.

The [file manifest](docs/reference-previews/paired/changes.txt) covers this branch update relative to 1eb1bf41d. Test-only scripts are staged into disposable copies.
