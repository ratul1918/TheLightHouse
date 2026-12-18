# Harrow Rock presentation pass

The Act 1 views use the level preview camera during Unity Play Mode, with no HUD. The seven device images are Unity canvas renders at the board's native 960 × 400 resolution. Circuit Runner shows a short and the traveled path. Power Rush shows a timed hit with sample charge.

| Arrival | Lantern room |
| --- | --- |
| Distant coast from the ferry | Dynamo beside the Fresnel lens |
| Dock approach | Circuit Runner |
| Fuel Flow | Gear Factory |
| Power Rush | Signal Escape |
| Mechanical Labyrinth | Lost Memories |

## Play Mode checks

Run each method with Unity in batch mode using `-executeMethod` and allow the test to exit the editor.

- `TheLightHouse.Editor.ArrivalEchoRegression.Run` checks the arrival beat, the idle dynamo and two trailing steps after moving Daniel three meters. Set `LIGHTHOUSE_ARRIVAL_PREVIEW` to a directory to capture the three Act 1 views.
- `TheLightHouse.Editor.PhaseOneActTwoRegression.Run` checks the progressive prints, early interaction and the rest of Act 2 through hiding.

These images and checks cover presentation and story triggers. Standalone performance and the perceived loudness of the footsteps still need a player session.
