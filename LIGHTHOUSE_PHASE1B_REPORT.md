# The LightHouse — Phase 1B stabilization

The working branch is `production/phase-1b-finalization`, based on `6529ca5b69628b2c9b92293b8f54827767d366f1`. Phase 1B builds on the existing Phase 0 and Phase 1 working tree. The changes are local and uncommitted. The production scene files match the Phase 1 snapshot byte for byte. Scene regeneration and Play Mode testing used isolated Unity copies.

## Recovery

- Phase 0's original snapshot remains at `/Users/rafiurrahman/LightHouse-phase0.6jQsn4/backup/working-tree`.
- Phase 1's tracked patch and untracked file copies remain at `/Users/rafiurrahman/LightHouse-phase1.jzzpzV/phase1-tracked.patch` and `/Users/rafiurrahman/LightHouse-phase1.jzzpzV/new-files`.
- The verified Phase 1B pre-change snapshot is `/Users/rafiurrahman/LightHouse-phase1b.GbdDRJ/backup/working-tree`. It includes Git metadata and the tracked and untracked working files. Compare or copy individual paths from it to recover work. The companion directory `/Users/rafiurrahman/LightHouse-phase1b.GbdDRJ/evidence` contains the original status, binary-capable diff and validation logs.
- To recover an archived script, copy its `.cs` and `.cs.meta` together from the archive paths below back to the matching project directory. Restore both package files from the snapshot together to revert the package experiment.

## Source cleanup

References were checked by class and method name, meta GUID, editor and builder callers, repository automation and available local script directories. Matches were confined to script definitions, their own metas and historical documentation.

All paths in this table are relative to the workspace or to the archive root `/Users/rafiurrahman/LightHouse-phase1b.GbdDRJ/archive`, respectively.

| Removed from workspace | Archived at the matching path |
| --- | --- |
| `Assets/_Project/Scripts/Editor/TelemetryDevSetup.cs` and `Assets/_Project/Scripts/Editor/TelemetryDevSetup.cs.meta` | `Assets/_Project/Scripts/Editor/TelemetryDevSetup.cs` and `Assets/_Project/Scripts/Editor/TelemetryDevSetup.cs.meta` |
| `Assets/_Project/Scripts/Editor/NetworkDevSetup.cs` and `Assets/_Project/Scripts/Editor/NetworkDevSetup.cs.meta` | `Assets/_Project/Scripts/Editor/NetworkDevSetup.cs` and `Assets/_Project/Scripts/Editor/NetworkDevSetup.cs.meta` |
| `Assets/_Project/Scripts/Environment/DustMotesEmitter.cs` and `Assets/_Project/Scripts/Environment/DustMotesEmitter.cs.meta` | `Assets/_Project/Scripts/Environment/DustMotesEmitter.cs` and `Assets/_Project/Scripts/Environment/DustMotesEmitter.cs.meta` |

### Optional permanent cleanup

The old audit directories contain differing asset imports, project settings, validation logs and a temporary scene backup. The inventory at `evidence/old-audit-inventory.txt` records the differing paths. The following commands target generated import, compiler, shader and registry caches only. Their combined file sizes total about 3.6 GiB. Actual disk space recovered depends on shared filesystem blocks. These commands have not been run.

```zsh
rm -rf -- \
  "/Users/rafiurrahman/LightHouse-phase0.6jQsn4/quarantine/external-audits/lighthouse-audit.0zWLfz/Library/Bee" \
  "/Users/rafiurrahman/LightHouse-phase0.6jQsn4/quarantine/external-audits/lighthouse-audit.0zWLfz/Library/DataStore" \
  "/Users/rafiurrahman/LightHouse-phase0.6jQsn4/quarantine/external-audits/lighthouse-audit.0zWLfz/Library/PackageCache" \
  "/Users/rafiurrahman/LightHouse-phase0.6jQsn4/quarantine/external-audits/lighthouse-audit.0zWLfz/Library/ShaderCache"

rm -rf -- \
  "/Users/rafiurrahman/LightHouse-phase0.6jQsn4/quarantine/external-audits/lighthouse-audit-validation.V9pwU3/Library/Bee" \
  "/Users/rafiurrahman/LightHouse-phase0.6jQsn4/quarantine/external-audits/lighthouse-audit-validation.V9pwU3/Library/DataStore" \
  "/Users/rafiurrahman/LightHouse-phase0.6jQsn4/quarantine/external-audits/lighthouse-audit-validation.V9pwU3/Library/PackageCache" \
  "/Users/rafiurrahman/LightHouse-phase0.6jQsn4/quarantine/external-audits/lighthouse-audit-validation.V9pwU3/Library/ShaderCache"
```

## Packages and serialized references

- Removed Unity AI Assistant (`com.unity.ai.assistant` 2.21.0-pre.1) and Experimental Pipeline (`com.unity.pipeline` 0.9.1-exp.1). Unity also dropped the unused `com.unity.2d.sprite` and `com.unity.mathematics` transitive entries.
- Retained AI Inference (`com.unity.ai.inference` 2.6.1). The configured App UI GUID `1b1c20d82303e4b5781c3ef50ac1449f` resolves to `Packages/com.unity.ai.inference/Editor/Visualizer/App UI Settings.asset`. Removing Inference left that object unresolved even with App UI 2.2.4 pinned directly. The final graph keeps the original config and continues to resolve App UI 2.2.4 transitively.
- Retained Collaborate because team use could not be established. Kept the URP, Input System, AI Navigation, uGUI, test framework and required module dependencies.
- Cleared the unresolved TMP default sprite reference. Asset Database returned null for the previous reference, and the project has no TMP sprite assets. The default font, style sheet and sprite search path are intact.
- Retained the unresolved overrides in `DefaultVolumeProfile.asset` and the probe debug resources in `PC_Renderer.asset`. Their migration and quality-mode impact need visual and render-feature verification.

## Mission checkpoints

SaveSystem holds one versioned committed checkpoint in the existing save envelope. Continue and death-screen Retry both load the committed act and hydrate the new scene before its initial gameplay update. Manual saves and settings writes keep the same checkpoint. The existing cloud flags field carries the snapshot for compatible clients. There is no server schema change.

The snapshot stores checkpoint and act IDs, completed beats and world flags, objective, inventory, journal pages, door and pickup state, lamp fuel and charge, generator condition and authored player pose. The shanty, footprints and Crane's hostile or protective state, finale phase and campaign completion reconstruct from committed beats. StoryDirector seeds its progress silently. Spawning and presentation use fresh AI paths, physics, stamina and timers. Campaign completion restores the ending screen. Legacy in-progress saves use safe act entry with campaign items and pages, while completed legacy saves reopen the ending. Invalid versioned saves can recover through the existing backup and fallback paths.

| Act | Commit boundaries and safe pose |
| --- | --- |
| 1 | Ferry entry, dock after B02, station entry after B03, and before ignition after B05. B03 and B05 share an unobstructed cottage entry hall pose. |
| 2 | Lantern entry, fuel-low before cellar exploration after B01, and after the shanty at B02. The latter restores the inspectable footprint and keeps Crane inactive until its interaction. |
| 3 | Lantern entry before the timed failure, and after B02 before the crank challenge. |
| 4 | Lantern entry, Marta's recording after B03, and the family reveal after B05. Inventory, journal, shelf, door locks and Crane's protective state reconstruct from that boundary. |
| 5 | Lantern entry before the courtyard, the start of the hold at B01, protective intervention at B03, dawn at B04 before the escape, and completion at B06. The lantern landing provides a route back to the crank and avoids restoring into shoreline threats. The post-dawn anchor requires walking back down to the dock. |

The act-exit save still commits the destination before dialogue drains. A final beat during the previous transition's release delay queues the next load and preserves that destination save.

## Finale

- The authored courtyard volume starts the hold. The hold counts only time with a healthy beacon and ignores time spent caught or in darkness.
- Crane must reach a navigable lure point before his intervention advances the story. His door slams and lures continue as the dawn countdown runs.
- Dawn retreats the Drowned and clears the doorway. The shoreline trigger also handles a player already inside it at dawn.
- The morning boat is offered after Crane's farewell. Daniel boards and travels with the boat, then reads the ledger. Closing the ledger commits B06 and opens the ending. Credits are editable on EndingUI and remain blank pending supplied credit text.

## Validation

Unity 6000.6.6f1 ran in independent project copies with QA-specific company and product names. Play Mode fixtures used isolated save slots. They exercised scene loads, runtime components and authored triggers with scripted setup and, for the existing Act 2 test, simulated keyboard input. They do not represent uninterrupted player-driven playthroughs.

| Check | Result | Evidence under the Phase 1B evidence directory |
| --- | --- | --- |
| Unity compilation | Zero C# errors in the completed builds. All 53 distinct Phase 1 compiler warning signatures still present in Phase 1B match the baseline. | `phase1b-play.log`, `phase1b-early.log`, Phase 1 `final-compile-and-regression.log` |
| Build settings, canonical beats and scene regeneration | Six enabled scenes and 34 beat IDs. The campaign builder completed. Scene, beat and route checks passed again, followed by the checkpoint and finale runtime probes on the regenerated scenes. | `phase1b-retained-inference-final.log`, `phase1b-rebuild.log`, `phase1b-static-regenerated.log`, `phase1b-play-regenerated.log` |
| Act 2 regression | Passed footprint interaction input, Crane spawn, path-accepted noise, stagger and hiding after the knock. | `phase1b-act2.log` |
| Movement, AI and indoor routes | Movement and AI editor checks passed. All 25 interior route checks passed on the regenerated scenes. | `phase1b-static-regenerated.log`, `regeneration/docs/final-qa/repair/interior-routes.md` |
| Act 1 and transition persistence | Dock, station and pre-ignition checkpoint confirmed. Retry retained the radio and objective. A late Act 1 checkpoint and manual save preserved Act 2 as the saved destination. | `phase1b-play.log` |
| Acts 2 and 3 checkpoint recovery | Verified restored reserve fuel, consumed-pickup suppression, clue state before Crane, actual generator failure and restored lamp charge. | `phase1b-early.log` |
| Act 4 checkpoint equivalence | Retry and menu Continue restored the same pose, objective, clues, inventory, doors and protective Crane state. No prior Acts 1 or 4 beats replayed during the tested hydration. | `phase1b-play.log` |
| Act 5 checkpoint and finale | No courtyard beat before entry. The actual crank and stamina code sustained the configured 75 healthy seconds in accelerated Play Mode. A NavMesh traversal preceded B03. Retry resumed the dawn countdown, the occupied shoreline fired after dawn, and the Drowned retreated. Menu Continue after dawn restored the escape. The ferry carried Daniel before the epilogue, and completed Continue showed the ending without replaying B06. | `phase1b-play.log` |
| Reachable morning boat | A standing position on the dock within the live interaction ray reached the morning boat after the shoreline farewell. | `phase1b-dock.log` |
| Save recovery and offline play | Existing local save suite passed, including corrupt primary and emergency fallback. The runtime fixture also recovered from an unsupported snapshot version and continued a legacy save from its authored entry. The runtime fixtures progressed during the existing offline fallback. | `phase1b-static-regenerated.log`, `phase1b-early.log`, `phase1b-play.log` |

The package comparison is recorded in `packages-assistant-pipeline.log`, `app-ui-baseline.log`, `phase1b-static-final.log` for the Inference removal trial, and `phase1b-retained-inference-final.log` for the final configuration. The cold editor's Quick Search exception and the audio source warnings were also present in Phase 1 logs. Unity emitted a native `JobTempAlloc` diagnostic during the regenerated Play Mode run. That diagnostic has no project call site in the capture, and all runtime assertions passed. The campaign checks used the existing offline path and did not exercise an authenticated cloud round trip. No standalone build or frame-time measurement was produced.

## Git changes and remaining verification

Relative to the pre-Phase-1B snapshot, the C# diff adds 583 lines and removes 199 across 33 files, including the three archived scripts. Six metadata lines were archived with them. The remaining changes update the dependency list and lockfile, clear the TMP sprite reference, update three technical contracts and add this report. Production build settings and scene YAML were preserved. The current branch has no staged changes and was neither pushed nor merged.

The tested gameplay foundation is ready for character prefab infrastructure with the existing Crane and Drowned behavior and navigation contracts. Character integration itself and an uninterrupted player-driven campaign still need verification. The recorded tests covered the Phase 1 blockers for checkpoint equivalence and finale progression. Quality-mode visual verification for the retained URP references and authenticated cloud checkpoint transfer remain open.
