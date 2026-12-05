# Mini-game and showcase verification matrix

The showcase fixture runs the actual Main Menu, pointer controls and device owners via Unity Input System events. The campaign fixture enters through New Game and the authored interaction rays. The existing physical regression exercises the direct input and grip paths.

| Feature | Checks |
|---|---|
| Menu and catalog | Main Menu entry, eight production previews, explanation, previous and next, repeat and return. |
| Fuse | Rejected switch before insertion, C extraction, spare grant and consumption, three switches, result and reset. |
| Fuel | Release during partial transfer, retained can, second hold and finite completion. |
| Padlock | Reject the default code, read the clue, rotate four wheels and open the shackle. |
| Generator | Operate the starter and report the flooded result. |
| Dynamo | Charge, stamina spend, release and result. The campaign exercises the existing active storm and finale routes. |
| Radio | Move the actual dial and peak the authorized signal. |
| Tape | Verify opening leaves discovery pending. Start playback and use Stop. |
| Key | Keyboard hold drives insertion and unlock through the original door. |
| Isolation | Compare serialized save state and slot file hashes. Observe campaign checkpoint and story events. |
| Recovery | Escape, input restoration, interrupted holds, catch and Retry. |
| Layout | Render 720p, 1080p, 1440p and ultrawide examples. |

Use a disposable Unity project whose product name ends with **Release QA**. Copy [DeviceShowcaseValidation.cs](../../tools/minigame-showcase/qa/DeviceShowcaseValidation.cs) to its Editor scripts and run TheLightHouse.Editor.DeviceShowcaseValidation.Run. The LIGHTHOUSE_SHOWCASE_EVIDENCE environment variable sets the screenshot folder. Stage the native campaign driver with [stage_campaign.py](../../tools/minigame-showcase/qa/stage_campaign.py).

## Retest evidence

- [Eight live showcase completions and isolation checks](../reference-previews/minigame-showcase/showcase-input.txt)
- [Fresh normal-input native campaign](../reference-previews/minigame-showcase/native-campaign.txt)
- [Staged catch, Retry and Escape recovery over live crank input](../reference-previews/minigame-showcase/popup-recovery.txt)
- [Existing 13 physical scenarios](../reference-previews/minigame-showcase/physical-regression.txt)
