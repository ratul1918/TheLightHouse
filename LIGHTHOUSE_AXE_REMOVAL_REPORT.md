# Campaign weapon retirement

The active campaign no longer requires a weapon. The serialized Act II pickup retires itself on awakening. Regeneration removes the old pickup. The original source art, obsolete enum value and inert component type remain available for compatibility.

- `Interaction/Pickup.cs`, `Interaction/AxeCombat.cs`, `Props/CampaignAxeEquipment.cs`, `Editor/GameplayPropScenePass.cs` and `UI/JournalUI.cs` retire acquisition, binding, input and journal instructions.
- `Core/SaveSystem.cs` removes FireAxe after parsing a valid save and when applying remote inventory. It clears only the axe held state. `Interaction/Inventory.cs` rejects retired entries on collection and restore.
- `AI/StalkerAI.cs`, `AI/StalkerAI.Encounter.cs`, `DanielViewmodel.cs` and `UI/StealthMeter.cs` handle the unarmed response. Face Crane during a hunt and tap right mouse within 1.38 m. The shove costs 38 stamina, emits noise and has a 3.5 s cooldown. Obstacles, hiding and protected states prevent it. The player cannot sustain a guard by holding the button.
- Updated the Editor inventory, prop, cinematic, guard, encounter and mini-game expectations. Source prop inspection remains available. The earlier migration test expected both tools and failed on the new retirement rule.

[Previous campaign](LIGHTHOUSE_PLAYER_REVIEW/Survival/final.mp4) · [New input timeline](LIGHTHOUSE_PLAYER_REVIEW/Corrections/final.txt)

## Evidence

The [migration and escape recording](LIGHTHOUSE_PLAYER_REVIEW/Corrections/descent.mp4) loaded an earned Act III checkpoint whose inventory included torch, FireAxe and FuelCan. The saved held state was None. Both item lists and live inventory reported no FireAxe on Continue. A save with the axe actively in hand and a live cloud conflict were not separately exercised.

The [checks](LIGHTHOUSE_PLAYER_REVIEW/Corrections/checks.txt) include a staged courtyard test against both forms of Crane. The original single-frame mouse check missed a held input in the Editor harness. Sampling the initial down edge as well fixed that test. At 1.25 m, stamina fell from 100 to 62 and Crane staggered. A later unblocked strike cost health. This fixture positions the actors before feeding input. The continuous campaign is separate.

The [first pursuit descent](LIGHTHOUSE_PLAYER_REVIEW/Corrections/ladder.mp4) exposed an Act III chapter card over the hands during traversal. `Core/ActFlowController.cs` now waits for dismount before showing the chapter curtain. The [second descent](LIGHTHOUSE_PLAYER_REVIEW/Corrections/GalleryToCourt.mp4) entered during Hunt and reached the courtyard at y=0.22 with Climb Up available. The second run ended on the ground. It did not capture the subsequent chapter card.
