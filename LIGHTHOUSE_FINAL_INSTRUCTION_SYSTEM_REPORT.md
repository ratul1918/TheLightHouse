# Phase 13B · guidance

The [presentation contract](docs/events.md) keeps the story cursor authoritative. The map and HUD read the same task from [WatchCourse](Assets/_Project/Scripts/UI/WatchCourse.cs) via [IslandChart](Assets/_Project/Scripts/UI/IslandChart.cs). Events invalidate cached data. A throttled 0.35 s poll handles moving conditions and accessibility changes. Timers control visibility and idle assistance only.

| Channel | Source and response |
|---|---|
| Objective | StoryDirector committed flags, physical device state and location select a task, place and target. Act 3 folds conditional storm events into the charge objective. Closing a chapter clears the old task. |
| Interaction | Existing Interactor focus and availability decide which prompt to show. HUD reads the active binding. Hint checks use the current input path. Device instructions also retain some explicit default keys. |
| Environmental clues | The two bowls, lit desk, torch glints, crank, papers, ledger and pier lights are relevant only in their task context. A cover sighting in the initial shift or reserve watch can add a chart entry. |
| Help | The first request shows a location and clue where one exists. A second request gives the procedure. Unambiguous tasks can go straight to their action. Reserve updates preserve the current level. New task and target changes clear it. Minimal guidance suppresses automatic suggestions. |
| Danger | Pursuit, concealment, reserve, stamina, charge and the shore’s observation state take priority. The existing noise meter and detection events retain ownership. No sound-volume proxy or enemy location is introduced. |
| Completion | Story commits advance the cursor. Existing feedback handles confirmed progress, with separate local messages for physical device steps. Presentation has no authority to issue items or call completion. |
| Failure | Each [device definition](Assets/_Project/Scripts/MiniGames/MiniGameDefinition.cs) has an individual recovery suggestion. The retry panel displays it without triggering an attempt. A real pour or crank stroke already delivered remains credited on interruption. |
| Cinematic | The existing free-control gate suppresses course text while the player is occupied. On resumption the HUD reads the current task. Existing subtitles and options remain in place. |

The heading retains its top-left location with a soft contrast fade and no enclosing frame. The map, floor readout, vitals, equipment and subtitles retain their existing layout. The journal explains acquired fuel, spare fuses and each of the investigation pages without exposing uncollected evidence. Connected records now display server milliseconds as minutes, seconds and thousandths.

[Validation transcript](LIGHTHOUSE_VISUAL_ACCEPTANCE_GALLERY/evidence/checks.txt) covers the cursor, chapter ends, settings and a hint binding override. The automated sequence cannot establish whether first-time players interpret every instruction correctly. Test a remapped keyboard and controller, maximum subtitle and HUD scales, minimal guidance, reduced motion, a blocked door and a mid-pursuit focus change before approval.

## Post-run correction

The connected capture exposed a waiting panel that persisted after the operator left. [WatchRadio](Assets/_Project/Scripts/UI/WatchRadio.cs) now gives an unstaffed room a short, 36-unit invite strip. F9 recalls the code without changing the selected radio call. Pending approval and reconnecting states remain visible. A fresh authenticated room [test](LIGHTHOUSE_VISUAL_ACCEPTANCE_GALLERY/evidence/radio.txt) observed the timer expire while connected, pressed F9 through the Input System, confirmed the current invite and waited for it to clear again. [Recalled](LIGHTHOUSE_VISUAL_ACCEPTANCE_GALLERY/evidence/invite.jpg) · [Cleared](LIGHTHOUSE_VISUAL_ACCEPTANCE_GALLERY/evidence/quiet.jpg).
