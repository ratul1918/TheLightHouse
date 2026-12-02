# The LightHouse — Phase 0 cleanup and stabilization

30 November 2026. Baseline [codebase audit](LIGHTHOUSE_CODEBASE_AUDIT.md). Cleanup branch `production/phase-0-cleanup` is based on local `main` at `6529ca5b69628b2c9b92293b8f54827767d366f1`. The pre-existing tracked modifications and untracked work are preserved. No commits, pushes, or merges were made.

## Outcome

- Quarantined **344 KiB inside the project** (39 ignored Finder metadata files) and **5.22 GiB outside it** (two obsolete isolated audit copies). Reversible moves reduced the contents of those locations. The quarantine remains on the same volume, so this operation reclaimed no meaningful free disk space.
- Kept the single runnable macOS app, local QA screenshots and trace files, source and character proxies, all packages, all six scenes, the 34 beat assets, and backend and bot-client source.
- Phase 0 did not change gameplay. The inherited Act 2 footprint interaction blocker and Crane retreat defects remain the first gameplay repairs. The passing simulated story checks do not exercise the missing footprint target.

## Backup, branch and recovery

The private external directory is [LightHouse-phase0.6jQsn4](/Users/rafiurrahman/LightHouse-phase0.6jQsn4). Its `backup/working-tree/` is a macOS copy-on-write filesystem snapshot of the project folder, taken before switching branches or moving output. It includes `.git` and local LFS data, ignored local project files, 13 tracked modifications, and all 11 non-ignored untracked files, including the audit and follow-up documents. Verified SHA-256 for all 10,728 tracked/non-ignored untracked files against the copy, plus Git HEAD and working-tree status.

- For whole-tree recovery, open the backup as a separate project or copy `backup/working-tree/` to a new location. To recover a particular source file, copy it from the corresponding path in the backup after comparing it with the current version.
- For quarantine recovery, inspect [quarantine-manifest.json](/Users/rafiurrahman/LightHouse-phase0.6jQsn4/evidence/quarantine-manifest.json). Move the specified `target` back to its `source` after checking the original path is vacant. Finder metadata can regenerate independently, so skip it if a new copy exists.
- The original baseline HEAD, status snapshot and tracked binary-capable patch are in the external `evidence/` folder. The patch does not include untracked files. The backed-up working tree does.
- Preserve the backup and quarantine independently until any needed QA evidence has been recovered. The report's byte counts use filesystem allocated blocks and do not estimate APFS copy-on-write physical space.

## Repository size

Before and after measure the workspace including `.git` and ignored outputs, excluding the external backup, validation copy, and quarantine. After is the immediate post-move snapshot before this report was written. Category rows overlap their parents.

| Location | Before | After |
|---|---:|---:|
| **Workspace total** | **1.447 GiB** (1,553,801,216 B) | **1.447 GiB** (1,553,448,960 B) |
| Git repository | 787.29 MiB | 787.29 MiB |
| Git object store | 776.16 MiB | 776.16 MiB |
| Git LFS local storage | 9.49 MiB | 9.49 MiB |
| Assets | 328.05 MiB | 327.78 MiB |
| Authored audio subtree | 26.31 MiB | 26.31 MiB |
| Art textures subtree | 44.09 MiB | 44.09 MiB |
| Materials subtree, including colocated images | 17.39 MiB | 17.39 MiB |
| Imported models subtree, including metadata/materials | 6.76 MiB | 6.76 MiB |
| Scenes and scene bake data | 73.21 MiB | 73.21 MiB |
| Resources | 16.00 MiB | 16.00 MiB |
| Build outputs and captures | 200.16 MiB | 200.14 MiB |
| Unity Library | Absent | Absent |
| Temp | Absent | Absent |
| Logs | 2.21 MiB | 2.21 MiB |
| obj | Absent | Absent |
| Visual Studio cache | Absent | Absent |
| Rider settings | 60 KiB | 60 KiB |
| Backend | 192 KiB | 184 KiB |
| Maven backend target | Absent | Absent |
| Bot client | 12 KiB | 12 KiB |
| Maven bot target | Absent | Absent |
| Docs | 162.77 MiB | 162.76 MiB |
| UserSettings | 720 KiB | 708 KiB |

Across Assets, the audio file extensions total 41,585,352 logical bytes (39.66 MiB) including Resources copies. Source model files total 372,244 logical bytes (364 KiB). Generated mesh assets appear separately in Art and the largest-path inventory.

[Raw before snapshot](/Users/rafiurrahman/LightHouse-phase0.6jQsn4/evidence/inventory-before.json) · [Raw after snapshot](/Users/rafiurrahman/LightHouse-phase0.6jQsn4/evidence/inventory-after.json)

### Ignore and Git LFS review

- **Modified .gitignore entries** — none. Existing rules cover root `Library/`, `Temp/`, `obj/`, `Build/`, `Builds/`, `Logs/`, `UserSettings/`, Visual Studio/Rider metadata, generated Unity IDE projects, standalone bundles, crash/log files, `.DS_Store` and Maven `target/` directories. No tracked matches were found among the reviewed disposable folders and generated IDE file types.
- `.gitattributes` configures LFS for WAV/OGG/MP3 under the SFX, Ambience and Music trees. `git lfs ls-files` reported 137 populated LFS paths in the checkout. Voice and Resources duplicates are only covered if the existing patterns match. No filters, pointers, history or LFS objects were changed.
- `git count-objects -vH` reported five packs with 181,525 packed objects (716.57 MiB) and 388 loose objects (53.86 MiB). Git also reported two temporary object fragments totaling 619 bytes. These remain Git internals. Most Git storage is historical pack data, and working-tree deletion would not reclaim it.
- Authored scene builders emit tracked scene and mesh data, including `Scenes/Act*/NavMesh-Navigation.asset`, `Art/ArchitectureRepair/`, `Art/Island/` and `Art/ReferenceMeshes/`. These are generated inputs to the playable checkout. Scenes reference the existing GUIDs, so no tracked generated artifact was selected for deletion.

## Quarantine and retained outputs

The original path and exact absolute destination for every entry are in the [quarantine manifest](/Users/rafiurrahman/LightHouse-phase0.6jQsn4/evidence/quarantine-manifest.json). Both old copies had their own project folders and import caches. Process and open-file inspection found no active use. Their prior diagnostics and copied source travel with them.

| Original absolute path | Size (allocated) | Reason |
|---|---:|---|
| `/tmp/lighthouse-audit.0zWLfz` | 2.711 GiB (2,843,104 KiB) | Obsolete isolated audit copy. Cache and prior diagnostics preserved together for recovery. |
| `/tmp/lighthouse-audit-validation.V9pwU3` | 2.509 GiB (2,631,392 KiB) | Obsolete isolated audit copy. Cache and prior diagnostics preserved together for recovery. |

The following workspace paths are relative to the repository root. Each is ignored Finder metadata with a verified Finder signature. Each was moved into `quarantine/workspace/` under its original relative path.

| Original relative path | Allocated size |
|---|---:|
| `.DS_Store` | 16 KiB |
| `ProjectSettings/.DS_Store` | 8 KiB |
| `server/.DS_Store` | 8 KiB |
| `docs/.DS_Store` | 12 KiB |
| `Builds/.DS_Store` | 8 KiB |
| `UserSettings/.DS_Store` | 12 KiB |
| `Assets/.DS_Store` | 12 KiB |
| `Assets/_Project/.DS_Store` | 12 KiB |
| `Assets/_Project/Art/.DS_Store` | 8 KiB |
| `Assets/_Project/Art/UI/.DS_Store` | 8 KiB |
| `Assets/_Project/Art/UI/kenny/.DS_Store` | 12 KiB |
| `Assets/_Project/Art/UI/kenny/kenney_input-prompts_1/.DS_Store` | 12 KiB |
| `Assets/_Project/Art/UI/kenny/icons/.DS_Store` | 8 KiB |
| `Assets/_Project/Art/UI/kenny/kenney_ui-pack/.DS_Store` | 8 KiB |
| `Assets/_Project/Art/UI/kenny/kenney_game-icons/.DS_Store` | 8 KiB |
| `Assets/_Project/Art/UI/kenny/kenney_game-icons/PNG/.DS_Store` | 8 KiB |
| `Assets/_Project/Art/UI/kenny/kenney_ui-pack/PNG/.DS_Store` | 8 KiB |
| `Assets/_Project/Art/UI/kenny/kenney_ui-pack/Vector/.DS_Store` | 8 KiB |
| `Assets/_Project/Art/UI/kenny/icons/ffffff/.DS_Store` | 8 KiB |
| `Assets/_Project/Art/UI/kenny/icons/ffffff/000000/.DS_Store` | 8 KiB |
| `Assets/_Project/Art/UI/kenny/icons/ffffff/000000/1x1/.DS_Store` | 8 KiB |
| `Assets/_Project/Art/UI/kenny/kenney_input-prompts_1/Flairs/.DS_Store` | 8 KiB |
| `Assets/_Project/Art/UI/kenny/kenney_input-prompts_1/Nintendo WiiU/.DS_Store` | 8 KiB |
| `Assets/_Project/Art/UI/kenny/kenney_input-prompts_1/Nintendo Wii/.DS_Store` | 8 KiB |
| `Assets/_Project/Art/UI/kenny/kenney_input-prompts_1/Touch/.DS_Store` | 8 KiB |
| `Assets/_Project/Art/UI/kenny/kenney_input-prompts_1/Keyboard & Mouse/.DS_Store` | 8 KiB |
| `Assets/_Project/Art/UI/kenny/kenney_input-prompts_1/Xbox Series/.DS_Store` | 8 KiB |
| `Assets/_Project/Art/UI/kenny/kenney_input-prompts_1/PlayStation Series/.DS_Store` | 8 KiB |
| `Assets/_Project/Art/UI/kenny/kenney_input-prompts_1/Meta Quest/.DS_Store` | 8 KiB |
| `Assets/_Project/Art/UI/kenny/kenney_input-prompts_1/Valve Index/.DS_Store` | 8 KiB |
| `Assets/_Project/Art/UI/kenny/kenney_input-prompts_1/Steam Deck/.DS_Store` | 8 KiB |
| `Assets/_Project/Art/UI/kenny/kenney_input-prompts_1/Nintendo Switch 2/.DS_Store` | 8 KiB |
| `Assets/_Project/Art/UI/kenny/kenney_input-prompts_1/Nintendo Gamecube/.DS_Store` | 8 KiB |
| `Assets/_Project/Art/UI/kenny/kenney_input-prompts_1/Nintendo Switch/.DS_Store` | 8 KiB |
| `Assets/_Project/Art/UI/kenny/kenney_input-prompts_1/Generic/.DS_Store` | 8 KiB |
| `Assets/_Project/Art/UI/kenny/kenney_input-prompts_1/Steam Controller/.DS_Store` | 8 KiB |
| `Assets/_Project/Art/UI/kenny/kenney_input-prompts_1/Steam Frame/.DS_Store` | 8 KiB |
| `Assets/_Project/Art/UI/kenny/kenney_input-prompts_1/Playdate/.DS_Store` | 8 KiB |
| `Builds/macOS/.DS_Store` | 8 KiB |

| Inspected candidate | Decision |
|---|---|
| `Builds/macOS/TheLightHouse.app` | Keep. Only standalone bundle found. It is the documented output and preserves a runnable local baseline. |
| `Builds/Playtest_Act1_Arrival.png` and `Logs/torch-final.png` | Keep. Unique captures in mixed-purpose folders. |
| `Logs/relay.txt`, `trace-config.json`, `traces.jsonl` | Keep. Mixed Unity tool configuration and diagnostics. No standalone build log matching the cleanup scope remained in the workspace. |
| Workspace `Library/`, `Temp/`, `obj/`, `.vs/`, both Maven `target/` directories and generated root solution/project files | Absent before Phase 0. No action. |
| `.idea/`, `UserSettings/`, ignored automation hooks | Keep. User-specific settings, with possible intentional local preferences or workflow dependencies. |
| Prior macOS Trash cleanup | Outside this operation. Left available as recovery material. |
| Temporary validation project and save identity for Phase 0 | Outside the repository. Test evidence kept in the external directory. No validation files or save-state changes in the source project. |

## Duplicate and asset review

The SHA-256 pass considered non-empty regular workspace files outside `.git`, including ignored output. It found **355 exact-content groups across 1,444 paths**. Redundant logical bytes relative to one file per group total **60,259,960 bytes (57.47 MiB)**. This is a comparison figure, since files can carry distinct GUIDs, import settings, platform roles or evidence. The raw inventory includes the full SHA-256 and every path for each group.

| Example | Review and disposition |
|---|---|
| `Ambience_Ocean_Waves.ogg` (2,849,514 bytes) and `Sfx_Lighthouse_Foghorn.ogg` (1,572,219 bytes) in Audio and Resources | Keep. Builders load the Audio path directly in `AssetIntegrationPass.cs:134–136` and MainMenu uses the sea clip. Resources paths are available to runtime audio and fallback lookups. Consolidate only after resolving every serialized cue and dynamic name. |
| Marta greeting (416,896 bytes, four paths) | Keep. Voice catalog, Act 1 dialogue, hidden-room tape and runtime fallbacks have different binding paths. Establish one authoritative clip and migrate consumers while preserving the chosen GUID. |
| Per-act sea mesh and IslandOpening mesh files (five identical paths each) | Keep. Each act's generation pass owns and can rewrite its own assets. Sharing without immutable ownership can mutate another scene and break regeneration. Inspect serialized references, then plan a builder update if desired. |
| Color and normal texture pairs (for example Station Clock Dial and Yellow Oilskin) | Keep pending material review. Bytes match in the selected examples, but importer type and GUID differ. Check the appearance and normal intent before replacing either source. |
| Repeated QA captures and Kenney UI variants | Keep. Their paths identify an act or device pack and can appear in documentation, UI loaders or designer workflows. Validate usage and preserve original source packs before proposing exclusions. |

Scoped review covered material/texture/mesh binding, audio imports and voice resources, prefab links, FPV controller and animation references, ScriptableObjects, and Resources by name as well as GUID. Byte-identical assets from different acts, alternative skin palettes, animation assets, character proxies, raw source art, essential recordings and environmental materials were preserved. A zero serialized ref count is only a triage signal for assets reachable through `Resources.Load`, editor path loads, nested prefabs, test tools or baked source ownership.

## C# candidates and existing tooling

Indexed **259 C# files** under `Assets/_Project/Scripts/` (180 runtime paths, 79 Editor). Cross-checked asset/meta GUIDs and project/package references, C# token references, builder use, initialization/menu attributes, tests, reflection-friendly batch entry points and selected dynamic resources. New or legacy scripts can still be useful without a serialized scene reference. The [259-script classification register](/Users/rafiurrahman/LightHouse-phase0.6jQsn4/evidence/script-classifications.tsv) includes the default keep decisions. The [per-script reference index](/Users/rafiurrahman/LightHouse-phase0.6jQsn4/evidence/script-reference-index.tsv) records the static counts and referring paths, and [candidate scan](/Users/rafiurrahman/LightHouse-phase0.6jQsn4/evidence/reference-candidates.txt) records the low-reference review queue.

Classes below are relative to `Assets/_Project/Scripts/`.

| Classification | Candidate | Dependency and next action |
|---|---|---|
| KEEP | `Core/{GameEvents,GameStateMachine,ActFlowController,SaveSystem}.cs`, `Story/StoryDirector.cs`, beat assets and scene builders | Core runtime and generation ownership. Preserve all current resources, serialized names and events. |
| KEEP | `Editor/{LevelBuildValidation,MovementAndAIBehaviourTest,InteriorValidation,WorldRepairAudit,VoiceValidator,SaveSystemHardeningTest}.cs` and allied validators | Menu/batch/report consumers, even when scene GUID counts are zero. Automation and traversal tools remain available. |
| REPAIR | `Editor/AssetBudgetChecker.cs`, `Editor/PerformanceProfilingHarness.cs` | AssetBudgetChecker.Open lacks a callable menu attribute. Profiling harness generates random frame times (66–78). Restore the budget entry point and replace synthetic timing with real player measurements before using it as a production gate. |
| KEEP | `Editor/{BuildMovementTestScene,BuildThinSliceScene,BakeActsData,FPVAssetSetup,LightingAndAtmospherePass,ReferencePreviewExporter,CheckUILayout}.cs` | Shared builders, callable QA/asset generation, older preview pipeline or direct editor entry. Legacy utilities should get documented ownership before being archived. `BuildThinSliceScene` is in the normal Act1→Act5 generation chain. |
| REFACTOR | `Player/{FirstPersonController,ControllerGrounding,StairInspectionController,FlashlightController,FPVFlashlightHandsController,TorchViewmodel,FPVArmsRigBuilder,FirstPersonArms}.cs` | Current player/FPV and editor probes mix procedural and authored paths. Some have dynamic `AddComponent` or editor bindings. Consolidate after behavior/reticle/overlay/input/animation tests. Settle unused flashlight fields and disabled Animator ownership then. |
| KEEP | `AI/{ListenerAI,GraspedAI}.cs`, `Interaction/{AxeCombat,WeaponDurability}.cs` | Prototype variants have no serialized campaign actor, axe is editor-test constructed, and the production roadmap explicitly considers them. Keep until encounter scope or combat retires them. |
| REPAIR | `Story/WetFootprints.cs`, `AI/StalkerAI.cs`, `Story/FinaleDirector.cs` | Existing gameplay defects from the audit. Repair in project-contract order, with regressions through ordinary input. No Phase 0 change. |
| REFACTOR | `Story/{Radio,RadioSignalTracker,RecordedTransmitter,ReelToReelRecording,FamilyPhoto,ActFourEndCondition}.cs`, `UI/EndingUI.cs` | Live or serialized across acts. One source of dialogue, prop ownership and state once the routed alternatives are tested. See retirement plan below. |
| ARCHIVE | `Editor/NetworkDevSetup.cs` | No current scene/script or in-repo doc caller found. Public batch entry point that can recreate configured NetworkConfig. Check local CI/editor workflows and establish the supported setup first. Keep the actual resource and backend. |
| ARCHIVE | `Environment/DustMotesEmitter.cs` | No current serialized GUID, other C# type reference or dynamic loading entry found. Historical tower report references it. Verify builder-produced rooms and planned lighting/particle styling before retiring the prototype. |
| DELETE candidate | `Editor/TelemetryDevSetup.cs` | Unreferenced private helper without a MenuItem/initializer. Existing runtime `TelemetryReporter` remains required. Check for local or reflection-based callers before approved deletion. |
| KEEP | `Network/{NetworkBootstrap,ServerEventBridge,NetworkClient,ServerDirectorApplier,TelemetryReporter,CloudSaveClient}.cs` | Runtime bootstrap, event ownership, HTTP/WS sync and offline fallback. Cleanup scope excludes reconnect sequencing or API changes. |

**Proposed commands for a future approved change only.** Run from the repository root after owner review of local scripts, entry methods and whether the prototypes remain in the roadmap. Check the source and `.meta` paths together. These commands were not run.

```bash
git rm -- Assets/_Project/Scripts/Editor/TelemetryDevSetup.cs Assets/_Project/Scripts/Editor/TelemetryDevSetup.cs.meta
git rm -- Assets/_Project/Scripts/Editor/NetworkDevSetup.cs Assets/_Project/Scripts/Editor/NetworkDevSetup.cs.meta
git rm -- Assets/_Project/Scripts/Environment/DustMotesEmitter.cs Assets/_Project/Scripts/Environment/DustMotesEmitter.cs.meta
```

For archived candidates, preserve their history in Git and document the replacement workflow before applying the removal in a later change. Run compilation, scene/GUID validation and the relevant fixture from a separate project before integrating. Never remove only a metadata file.

## Package and backend review

| Package | Finding and disposition |
|---|---|
| Unity AI Assistant 2.21.0-pre.1 | No project source or sampled serialized asset binding found. Keep as a candidate for an isolated removal experiment because editor workflows and optional authoring operations may use it. |
| AI Inference 2.6.1 | No direct gameplay type reference found. The package lock supplies App UI transitively, and `ProjectSettings/EditorBuildSettings.asset:27` references an App UI asset. Prior standalone logs show inference compute shaders entering compilation. Keep until the App UI binding and resulting package graph are verified in a separate removal test. |
| Experimental AI Pipeline 0.9.1-exp.1 | No project C# consumer found. It introduces editor tooling and a Test Framework dependency. Check asset processing tooling and resolved test dependencies before a separate removal. |
| Collaborate 2.13.6 | No gameplay usage found. Confirm current Unity Version Control/team workflow before removing. |
| Rider 3.0.40 and Visual Studio 2.0.28 | Editor project generation and debugging tools. The project has both Rider and VS Code-related local settings. Keep until owner confirms preferred tooling. |
| URP 17.6.0, Input System 1.20.0, AI Navigation 2.0.16, uGUI 2.6.0 and resolved Test Framework 1.8.0 | Required by active render/input/nav/UI scenes and validation workflow. Preserve these and the required built-in modules. |

No packages, modules, lockfile entries or assembly dependencies were changed. A package reduction slice should remove one candidate at a time in a disposable copy, allow Unity to resolve the lockfile, verify no lost GUID/script references, compile, re-run startup and route tests, and compare editor tooling before staging a package change.

Keep Spring Boot, Flyway and PostgreSQL integration, cloud saves, and local/offline fallback. Java bot-client is a small executable performance/compatibility harness documented in the README and called by `scripts/load-test.sh`. Its role is optional to ship and still useful for verifying sessions under load. If the team discontinues synthetic load testing, archive the bot and its wrapper together with an explicit owner decision. The experimental editor telemetry sender is separable from production telemetry transport. Keep network behaviors until a dedicated decision. No backend sources were removed.

## Placeholder retirement plan

| Issue | Dependency-aware plan |
|---|---|
| Stale “Act 4 pending” objective and “Act 5 is not built yet” subtitle | Update the story/UI contract first. Change the A3-B09 asset text **and its generator** in `BuildAct3Scene`, then align the verifier's expected text. Replace only the stale line in `ActFourEndCondition.cs:15`, preserving the Daniel line, phase objective and A4→A5 flow. |
| Act 5 credits placeholder | Replace `EndingUI.cs:17` text with approved credits. Keep activation off the canonical ending event. Verify fade timing, finale departure and a readable ledger before deciding new UI behavior. |
| Two family-photo components in Act4 | Reconcile `BuildAct4Scene` and `HarrowRockEnvironmentMasterPass` to one authoritative interactable. Keep photo art and required B05 unlock. Verify early access rules, both actor routes, camera restoration and Continue. Do not delete either scene object manually. |
| Recorder with disabled alternate implementation | Act4 enables `RecordedTransmitter` and disables `ReelToReelRecording` on the same prop. Earlier acts contain ReelToReelRecording bindings. Audit those other built scenes, builder creation, catalog ID and dynamic cue fallbacks before selecting one owner. Keep both scripts and associated recordings for now. |
| Synthetic benchmark | Preserve historical reports as evidence of methodology. Replace the frame-time loop with real runtime sampling in a dedicated profiling slice. Retain the URP quality validation and publish standalone M3 capture conditions. |

## Validation and files requiring review

| Check | New result |
|---|---|
| Unity C# compilation | **Pass** on Unity 6000.6.6f1. Forced fresh Assembly-CSharp and Assembly-CSharp-Editor compilation in the external validation copy. **0 C# errors and 118 unique warnings** (246 lines with repeats). Codes were 107 CS0618 obsolete APIs, five CS0219 unused locals, three CS0414 unused fields and three CS0184 impossible type checks. These counts match the pre-cleanup audit. |
| Build settings, scenes and beat assets | **Pass**. MainMenu and Act1–Act5 enabled and ordered. The 34 beat IDs exactly match the contract and asset files. LevelBuildValidation opened all five acts, checked layout/material anchors and fired all IDs in scripted order. |
| Missing scene scripts | **Pass**. Unity inspected all GameObjects including inactive descendants in each of the six loaded scenes and reported zero missing MonoBehaviours. Package and project metadata also resolved the scene script and prefab source pointers. See broader project-only reference exceptions below. |
| Scene generation entry points | **Present and compiled**. `HarrowRockEditorTools.cs:78–82` delegates to `BuildFullGameScenes.Build`. Lines 41–45 dispatch Act1–Act5 builders and the subsequent passes rebuild menu and navigation. The standalone menu remains available at line 85. Full regeneration was outside this cleanup's validation scope. |
| Movement and AI probes | **49 passed, zero failed**. Includes grounding, doors, hiding, NavMesh samples, hearing, Drowned observation and immediate combat event assertions. The tests still bypass ordinary mission inputs and do not exercise the retreat timeout. |
| Interior route validation | **25 passed**. Started from a valid MainMenu editor layout, avoiding the empty scene-restore setup failure seen in the audit. Recorded report is in the external validation copy. |
| Normal startup and offline fallback | **Pass** in isolated Editor Play Mode. Invoked the project's Play Game menu entry and the MainMenu New Game handler, observed fallback after login failed, loaded Act1, and observed A1-B01 and A1-B02 with movement control restored at the dock in Dusk. The test used a separate save identity and never touched the normal save location. It does not establish later player-driven progression. |
| Backend test suite | **6 passed, zero failures, errors or skips**. Maven ran in a copied server directory with JDK 25 compiling to release 21 and the test database profile. Live PostgreSQL and network load were outside this run. |
| Standalone build | Existing app retained. No new standalone package was generated. |

[Compilation log](/Users/rafiurrahman/LightHouse-phase0.6jQsn4/evidence/phase0-compile.log) · [Startup and route log](/Users/rafiurrahman/LightHouse-phase0.6jQsn4/evidence/startup.log) · [Movement and AI log](/Users/rafiurrahman/LightHouse-phase0.6jQsn4/evidence/movement-ai.log) · [Backend test log](/Users/rafiurrahman/LightHouse-phase0.6jQsn4/evidence/server-tests.log)

The package GUID pass scanned authored serialized text in Assets and ProjectSettings against project and resolved package metadata. Unity scene checks cover MainMenu and Act1–Act5 only. The broader review found 19 unmatched GUID-like values, comprising **12 unresolved external asset references** and seven mixer-local parameter IDs. Those findings predate Phase 0.

| Manual review | Evidence |
|---|---|
| `Assets/Settings/DefaultVolumeProfile.asset` | Four unresolved script GUIDs at lines 78, 119, 264 and 836, plus null script entries such as lines 56 and 251. Confirm migration needs and usage by current quality presets before removing orphaned volume overrides. |
| `Assets/Settings/PC_Renderer.asset` | Seven unresolved probe-volume debug resource references at lines 22–34. Keep the renderer until quality policy and package migration are validated. |
| `Assets/TextMesh Pro/Resources/TMP Settings.asset:39` | One unresolved default sprite asset reference. Confirm inline sprite consumers and font/sprite fallback behavior. |
| `Assets/_Project/Resources/GameAudioMixer.mixer` | Seven matched GUID-like strings are its own parameter IDs, not external asset pointers. Preserve exposed mixer parameter identity. |
| `Assets/Settings/UniversalRenderPipelineGlobalSettings.asset` | Existing developer modification. Kept and tested with the current checkout. |
| Optional packages, mixed output folders and isolated audit evidence | Require tooling, dependency or evidence ownership before a permanent deletion. |

[GUID scan details](/Users/rafiurrahman/LightHouse-phase0.6jQsn4/evidence/guid-reference-summary.json)

## Git diff summary and next step

The Phase 0 report is the only new repository file. No tracked files were changed for cleanup, and the existing modified/untracked paths have the same Git status. Generated-output moves were ignored by Git or outside the workspace. `main` and the cleanup branch still point at `6529ca5b6`. The index is unchanged.

**Next**. Fix the Act 2 footprint focus target through its owning builder and prove A2-B03 through the actual interaction ray. Follow with Crane retreat arbitration and checkpoint/Continue semantics. Revalidate those vertical slices before adding Tripo character assets.

## Appendix — the largest 30 files and 30 directories before cleanup

Allocated sizes. Directory totals are nested and should not be added together. Build and Git files are included in the ranking.

| Rank | File | Size | Directory | Size |
|---:|---|---:|---|---:|
| 1 | `.git/objects/pack/pack-a64a16cde3007e363495370842c204d686e965cd.pack` | 638.86 MiB | `.git` | 787.29 MiB |
| 2 | `Builds/macOS/TheLightHouse.app/Contents/Frameworks/UnityPlayer.dylib` | 29.02 MiB | `.git/objects` | 776.16 MiB |
| 3 | `.git/objects/pack/pack-b7408756b42de6e626ad985c29f16c9838b6c15a.pack` | 26.80 MiB | `.git/objects/pack` | 722.28 MiB |
| 4 | `.git/objects/pack/pack-52fd02b7717d469be1312a1e1c2b9e75f1d5b5b5.pack` | 23.02 MiB | `Assets` | 328.05 MiB |
| 5 | `.git/objects/pack/pack-cc2e9e3d704ce9e1e322ac9aa93d57151dde4507.pack` | 22.93 MiB | `Assets/_Project` | 320.93 MiB |
| 6 | `Builds/macOS/TheLightHouse.app/Contents/Resources/Data/sharedassets1.assets.resS` | 21.18 MiB | `Builds` | 200.16 MiB |
| 7 | `Assets/_Project/Scenes/Act5.unity` | 13.95 MiB | `Builds/macOS` | 199.63 MiB |
| 8 | `Assets/_Project/Scenes/Act4.unity` | 13.73 MiB | `Builds/macOS/TheLightHouse.app/Contents` | 199.62 MiB |
| 9 | `Assets/_Project/Scenes/Act3.unity` | 13.62 MiB | `Builds/macOS/TheLightHouse.app` | 199.62 MiB |
| 10 | `Assets/_Project/Scenes/Act1.unity` | 13.49 MiB | `Assets/_Project/Art` | 182.69 MiB |
| 11 | `Assets/_Project/Scenes/Act2.unity` | 13.44 MiB | `docs` | 162.77 MiB |
| 12 | `Builds/macOS/TheLightHouse.app/Contents/Resources/Data/sharedassets1.assets` | 12.97 MiB | `Builds/macOS/TheLightHouse.app/Contents/Resources` | 162.10 MiB |
| 13 | `Builds/macOS/TheLightHouse.app/Contents/Resources/Data/resources.assets` | 10.30 MiB | `Builds/macOS/TheLightHouse.app/Contents/Resources/Data` | 162.08 MiB |
| 14 | `Builds/macOS/TheLightHouse.app/Contents/Resources/Data/sharedassets0.assets.resS` | 10.04 MiB | `docs/screenshots` | 90.17 MiB |
| 15 | `Assets/_Project/Art/Textures/Environment/CoastalMud_nor.png` | 9.87 MiB | `Assets/_Project/Art/ReferenceMeshes` | 84.62 MiB |
| 16 | `Builds/macOS/TheLightHouse.app/Contents/Resources/Data/sharedassets0.assets` | 8.43 MiB | `Assets/_Project/Art/ReferenceMeshes/Run-639312861716521030` | 84.57 MiB |
| 17 | `Builds/macOS/TheLightHouse.app/Contents/Resources/Data/sharedassets4.assets` | 7.30 MiB | `Assets/_Project/Scenes` | 73.21 MiB |
| 18 | `Builds/macOS/TheLightHouse.app/Contents/Resources/Data/sharedassets5.assets` | 7.30 MiB | `Assets/_Project/Art/Textures` | 44.09 MiB |
| 19 | `Builds/macOS/TheLightHouse.app/Contents/Resources/Data/sharedassets3.assets` | 7.29 MiB | `Assets/_Project/Art/ArchitectureRepair` | 37.54 MiB |
| 20 | `Builds/macOS/TheLightHouse.app/Contents/Resources/Data/sharedassets2.assets` | 7.29 MiB | `Builds/macOS/TheLightHouse.app/Contents/Resources/Data/Managed` | 34.67 MiB |
| 21 | `Builds/macOS/TheLightHouse.app/Contents/Resources/Data/resources.resource` | 7.19 MiB | `Builds/macOS/TheLightHouse.app/Contents/Frameworks` | 33.37 MiB |
| 22 | `Builds/macOS/TheLightHouse.app/Contents/Resources/Data/globalgamemanagers.assets.resS` | 5.89 MiB | `docs/level-previews` | 32.91 MiB |
| 23 | `Assets/_Project/Art/Textures/Environment/CoastalMud_mask.png` | 4.88 MiB | `docs/final-qa/repair` | 32.16 MiB |
| 24 | `.git/objects/pack/multi-pack-index` | 4.85 MiB | `docs/final-qa` | 32.16 MiB |
| 25 | `Builds/macOS/TheLightHouse.app/Contents/Resources/Data/Managed/mscorlib.dll` | 4.41 MiB | `Assets/_Project/Audio` | 26.31 MiB |
| 26 | `Assets/_Project/Art/Models/IndustrialHangingLamp/hanging_industrial_lamp_glass_nor_gl_1k.png` | 4.31 MiB | `Assets/_Project/Art/Textures/Environment` | 22.51 MiB |
| 27 | `Assets/_Project/Art/Textures/Environment/CoastalMud_diff.png` | 4.17 MiB | `docs/final-qa/repair/baseline` | 19.33 MiB |
| 28 | `Assets/_Project/Art/Textures/Props/NauticalChart_HarrowRock.png` | 3.76 MiB | `Assets/_Project/Materials` | 17.39 MiB |
| 29 | `.git/objects/pack/pack-a64a16cde3007e363495370842c204d686e965cd.idx` | 3.59 MiB | `Assets/_Project/Resources` | 16.00 MiB |
| 30 | `Builds/macOS/TheLightHouse.app/Contents/Frameworks/libmonobdwgc-2.0.dylib` | 3.31 MiB | `Assets/_Project/Resources/Audio` | 15.33 MiB |
