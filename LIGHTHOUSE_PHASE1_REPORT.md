# The LightHouse — Phase 1 stabilization

30 November 2026. Working branch `production/phase-1-stabilization`, based on `production/phase-0-cleanup` at `6529ca5b69628b2c9b92293b8f54827767d366f1`. Changes are in the working tree. Nothing was committed, pushed, or merged.

## Executive summary

Phase 1 repairs the Act 2 footprint interaction, Crane's stagger and perception, and the Act 2 investigation and post-knock hiding gates. It also makes the act-exit save target point at the destination while dialogue drains, preserves valid backups during primary save replacement, and corrects several stale presentation and validation paths.

Mid-act checkpoint reconstruction is still open. This change protects the act-entry destination. It does not implement a new checkpoint schema, complete mission/encounter hydration, or make Retry reload an equivalent committed world state. The project remains on Unity 6000.6.6f1 with its existing URP, Input System, six campaign scenes and 34 canonical beat IDs.

## Behavior changes

| Area | Previous behavior | Phase 1 behavior |
|---|---|---|
| Act 2 footprints | Scene target lacked a focus collider. Decal colliders were discarded, and the old trail placement was outside the repaired corridor floor. | The builder places and textures the trail in the cellar corridor. A2-B02 creates a trigger on the final print on the Triggers layer. Interactor accepts that explicit trigger, and inspection disables it before raising the one-shot signal. Only the committed beat activates Crane at his baked spawn. |
| Crane stagger and catch | Nearby players interrupted retreat. Before the reveal the timer could leave Crane stopped permanently. A lit torch bypassed the view cone. | Independent serialized light and heavy durations govern stagger. Early recovery arbitration blocks noise, sight and proximity. Catch wait and post-reveal pause are distinct reasons. Usable NavMesh routes resume after recovery. Light extends only frontal detection with a clear line of sight. The finale's protective controller remains separate. |
| A2-B04 through A2-B07 | A noise could commit the encounter without an actual path. Figures could move beyond the useful observation route before first sighting. Early hide success could be buffered. | Player-originated noise must produce an accepted complete path for B04. Each Act 2 figure remains available for first observation before its advance. Act 2 signals are not queued ahead of the ordered required beats. A new continuous hiding interval begins only after the committed knock ends, including when relighting ends it. |
| Mission authority | Primary order assumed valid configured entries, and replay safety depended on the cursor alone. | StoryDirector checks the preceding committed entry, any authored prerequisite, and duplicates. It remains the only completion authority. Objective hydration from saves is pending. |
| Act transition persistence | Outgoing saves could leave the old act as the resume target. Primary replacement removed the old file before moving the new one. | A valid act exit persists the destination's authored start before waiting for dialogue. Late source-scene saves and checkpoint callbacks cannot retarget that transition. Primary replacement preserves a valid backup and retains the existing fallback path. |
| Presentation | Old placeholder captions were still emitted. The decorative family photo also advertised an interaction. Subtitle graphics used impossible type checks. | Updated Act 3 objective data, its builder and verifier expectation. Removed the obsolete Act 5 caption, kept the diary dialogue, and gated the canonical Act 4 photo on the ledger beat. The decorative photo remains art. Subtitle graphics check selectable parents. Removed three unused flashlight fields. |
| Validation and performance | Empty batch scene restoration could abort route checks. The asset budget command was missing. Existing performance tooling manufactured frame times. | The route runner handles an empty setup. The asset-budget menu is registered. The editor quality command reports actual URP configuration only, and the historic synthetic numbers are labeled as such. Heavy-hit assertions now use independent actors. |

The active Act 4/5 recorder remains `RecordedTransmitter`. The alternate `ReelToReelRecording` has other scene and builder consumers, so its existing compatibility paths remain. No author-owned asset or script file was deleted. The earlier archive/removal candidates remain in [the Phase 0 report](LIGHTHOUSE_CLEANUP_REPORT.md).

## Validation

| Verification | Result |
|---|---|
| Unity compilation | **0 C# errors, 111 unique warnings**, down from 118. The remaining warnings are 107 obsolete API diagnostics and four unused locals. Removed three impossible type checks, three unused serialized fields and one unused test variable. Both project assemblies were forced to recompile in the isolated copy. |
| MainMenu and Act 1 startup | **Pass.** The existing Play Game entry and New Game UI handler loaded Act 1 and returned control at the dock. |
| Act 2 Input System Play Mode | **Pass** on the scoped Act 2 output and on the regenerated campaign. A scripted fuel-low prerequisite and fixture positioning set up the real CellarHum trigger. A queued keyboard E press went through Interactor to the final print. It committed B03 once, retired the trigger and spawned Crane on the baked NavMesh. |
| Act 2 investigation, staggering and hiding | **Pass** in the same Play Mode suite. Controlled noise used the real path acceptance and committed B04. Fresh light and heavy actors reached the configured deadlines before and after the reveal, respectively. Near proximity, light, far noise and hidden-state stimuli could not interrupt staggering. Navigation resumed. Actual HidingSpot occupancy before and during the knock could not complete the act. The post-knock interval completed it. The Drowned sighting and knock arrival were scripted fixtures for this test. |
| Act-entry Continue | **Pass** with an isolated local save identity. A scripted Act 1 exit wrote Act 2 before loading. A departing-scene checkpoint and manual save both preserved Act 2. The test quit before load, started a new editor process, selected Continue and loaded Act 2. Mid-act checkpoint and Retry equivalence were outside this result. |
| Save hardening editor probes | **Pass.** Slot persistence, corrupt primary recovery, fallback, basic checkpoint parsing/restoring, audio options, offline loading and cloud merge probes passed in the isolated profile. The first run caught an obsolete audio assertion. The mixer intentionally leaves AudioListener volume at unity, so the updated test verifies saved volume through the active audio route. Real user save slots were excluded via a separate Unity product identity. |
| Scene and story verification | **Pass.** All 34 canonical IDs were present and passed scripted firing in order. The campaign verifier reported 29 objective checks, six scripted transition checks and scripted death/Retry and ending probes. These do not establish full input-driven completion. |
| Movement, AI and interior route checks | **51 of 51 editor probes** and **25 of 25 interior routes** passed. Interior validation also passed directly from the empty batch setup. |
| Generated campaign | **Pass.** The full campaign builder regenerated MainMenu and all five acts in an isolated project. The rebuilt scenes passed canonical beat checks, Act 2 Play Mode and 25 interior routes. Rebuilt Act 4 had one FamilyPhoto component and one active recorder owner. The checked-in Act 2 scene was written separately by the same footprint placement method with a narrow YAML diff. |
| Standalone and full playthrough | No new standalone was built. The earlier runnable app was retained. Sustained M3 performance and a complete normal-input campaign remain unverified. |

[Final compile and regression log](/Users/rafiurrahman/LightHouse-phase1.jzzpzV/evidence/final-compile-and-regression.log) · [Act 2 input log](/Users/rafiurrahman/LightHouse-phase1.jzzpzV/evidence/act2-playmode-verified.log) · [Regenerated input log](/Users/rafiurrahman/LightHouse-phase1.jzzpzV/evidence/regenerated-input.log) · [Campaign regeneration log](/Users/rafiurrahman/LightHouse-phase1.jzzpzV/evidence/regeneration.log) · [Act-exit log](/Users/rafiurrahman/LightHouse-phase1.jzzpzV/evidence/flow-exit.log) · [Continue log](/Users/rafiurrahman/LightHouse-phase1.jzzpzV/evidence/flow-continue.log)

## Remaining work and manual playtest

- Complete the checkpoint contract before adding deeper progression. Define authoritative per-act checkpoints for objective, completed beats, door and encounter state, lamp/generator, safe position and rotation, finale state and campaign completion. Add versioned migration. Have both Continue and Retry reconstruct from the same checkpoint. Verify real quit/retry in Act 4 and each Act 5 phase, including avoiding duplicate dialogue and rewards.
- Play Act 1 normally from MainMenu. Listen to the boatman, reach the tower, inspect the meal, use the radio, bring fuel from the shed, and ignite the lamp. Quit during the exit dialogue and check Continue opens Act 2.
- Play Act 2 through actual movement. Let fuel run low, enter the cellar, and look down at the last print on the corridor floor. Press E, then inspect the area again and confirm there is no replay or physical obstruction. Make audible footsteps after Crane appears. Wait before looking at the shallows, observe a figure, then turn away while the lamp is failing. Hide before and during knocking and verify that only the fresh interval after it ends can advance the act.
- Combat is still not equipped through the campaign. Use the Play Mode regression or a deliberate combat fixture to test near/far stagger, torch and noise. Confirm both hit lengths with fresh actors and verify the post-reveal Crane remains non-lethal. Preserve the existing Act 5 protector sequences.
- Test Act 4 through the ledger/key/quarters route and verify the framed decorative photo cannot progress the beat. Review actual audio at the recorder and confirm Act 5 starts without obsolete captions. Current full campaign player-input completion and device performance remain unverified.
- Keep the character placeholders. Builder and gameplay ownership are suitable for a later visual-prefab pilot once checkpoint/replay behavior is settled. Do Tripo imports, rigs and character LODs in their own slice.

## Git diff and recovery

The pre-existing developer changes were compared by SHA-256 against the verified Phase 0 backup. The Phase 0 cleanup report was also copied into the Phase 1 evidence directory before switching branches. [Phase 0 recovery tree](/Users/rafiurrahman/LightHouse-phase0.6jQsn4/backup/working-tree) · [Phase 1 evidence folder](/Users/rafiurrahman/LightHouse-phase1.jzzpzV)

Restore by copying only explicitly selected files from the backup after comparing them with current work. The Phase 1 evidence folder holds the original Git status and original binary-capable tracked patch. Quarantined Phase 0 files remain available according to the [quarantine manifest](/Users/rafiurrahman/LightHouse-phase0.6jQsn4/evidence/quarantine-manifest.json).

### Phase 1 file inventory

| Status | Path |
|---|---|
| Modified | `Assets/_Project/Scenes/Act2.unity` |
| Modified | `Assets/_Project/Scripts/AI/StalkerAI.cs` |
| Modified | `Assets/_Project/Scripts/AI/StalkerSpawner.cs` |
| Modified | `Assets/_Project/Scripts/Core/ActFlowController.cs` |
| Modified | `Assets/_Project/Scripts/Core/GameEvents.cs` |
| Modified | `Assets/_Project/Scripts/Core/SaveSystem.cs` |
| Modified | `Assets/_Project/Scripts/Drowned/DoorKnocker.cs` |
| Modified | `Assets/_Project/Scripts/Drowned/DrownedManager.cs` |
| Modified | `Assets/_Project/Scripts/Editor/AssetBudgetChecker.cs` |
| Modified | `Assets/_Project/Scripts/Editor/BuildAct2Scene.cs` |
| Modified | `Assets/_Project/Scripts/Editor/BuildAct3Scene.cs` |
| Modified | `Assets/_Project/Scripts/Editor/CampaignPlaythroughVerifier.cs` |
| Modified | `Assets/_Project/Scripts/Editor/HarrowRockEnvironmentMasterPass.cs` |
| Modified | `Assets/_Project/Scripts/Editor/MovementAndAIBehaviourTest.cs` |
| Modified | `Assets/_Project/Scripts/Editor/PerformanceProfilingHarness.cs` |
| Modified | `Assets/_Project/Scripts/Editor/SaveSystemHardeningTest.cs` |
| Modified | `Assets/_Project/Scripts/Editor/WorldRepairAudit.cs` |
| Modified | `Assets/_Project/Scripts/Editor/WorldRoomsBuilder.cs` |
| Modified | `Assets/_Project/Scripts/Interaction/HidingSpot.cs` |
| Modified | `Assets/_Project/Scripts/Interaction/Interactor.cs` |
| Modified | `Assets/_Project/Scripts/Player/FPVFlashlightHandsController.cs` |
| Modified | `Assets/_Project/Scripts/Player/FlashlightController.cs` |
| Modified | `Assets/_Project/Scripts/Player/FlashlightLensAim.cs` |
| Modified | `Assets/_Project/Scripts/Story/ActFourEndCondition.cs` |
| Modified | `Assets/_Project/Scripts/Story/FamilyPhoto.cs` |
| Modified | `Assets/_Project/Scripts/Story/StoryDirector.cs` |
| Modified | `Assets/_Project/Scripts/Story/WetFootprints.cs` |
| Modified | `Assets/_Project/Scripts/UI/SubtitleUI.cs` |
| Modified | `Assets/_Project/StoryBeats/A3-B09.asset` |
| Modified | `README.md` |
| Modified | `docs/architecture-overview.md` |
| Modified | `docs/events.md` |
| Modified | `docs/performance-budget.md` |
| Modified | `docs/performance-profiling-report.md` |
| Modified | `docs/story-beats.md` |
| Added | `Assets/_Project/Scripts/Editor/PhaseOneActTwoRegression.cs` |
| Added | `Assets/_Project/Scripts/Editor/PhaseOneActTwoRegression.cs.meta` |
| Added | `LIGHTHOUSE_PHASE1_REPORT.md` |

Tracked Phase 1 diff alone is 35 files, 406 insertions and 318 deletions. 3 additional files are new. The original 25 changed or untracked paths remain byte-identical to their backups.

[Phase 1 tracked patch](/Users/rafiurrahman/LightHouse-phase1.jzzpzV/phase1-tracked.patch) · [New-file recovery copies](/Users/rafiurrahman/LightHouse-phase1.jzzpzV/new-files)
