# The Lighthouse — visual acceptance

**Human sign-off pending.** [Open the 34 comparisons](Logs/ArtQA/index.html). The gallery contains ending spoilers. The [audit](LIGHTHOUSE_COMPLETE_GRAPHICS_AUDIT.md) covers the original 90 images. The [rendering report](LIGHTHOUSE_GRAPHICS_OVERHAUL_REPORT.md) lists production changes and short 1080p performance probes. The [checkpoint report](LIGHTHOUSE_CHECKPOINT_CORRECTNESS_REPORT.md) describes the save tests and remaining risks.

## Play Mode evidence

[Crossing and sea](Logs/ArtQA/clips/ferry.mp4) · [Rain at the lantern](Logs/ArtQA/clips/rain.mp4) · [Catch and recoil](Logs/ArtQA/clips/impact.mp4) · [Torch draw](Logs/ArtQA/clips/grip.mp4) · [Five-act route](Logs/ArtQA/clips/route.mp4)

These are silent Unity camera captures. The route samples about 1.33 frames per simulated second, held for playback at 8 fps. Use it for sequence and framing only. The short clips run at 12 or 24 fps. The route predates final sky, window, light, wind, axe and readability adjustments. Later targeted captures supplement it. Frames 22–24 use the final serialized axe pose. Comparisons include matched checkpoints and approximate narrative matches from different runs. There is no one-to-one recreation of all 90 originals or matched wide generator interior. The locker and Gear Factory show the service area and task. Some night and Drowned shots remain very dark.

## Automated checks

| Scope | Evidence and limits |
|---|---|
| Story and routes | [Scripted checks](Logs/ArtQA/regressions.txt) covered 34/34 beats, 52/52 movement and AI checks and 25/25 routes. Surface validation passed in five acts. |
| Offline input | [Continuous run](Logs/ArtQA/campaign.txt) reached credits and returned to the menu in 431.5 seconds wall time, 971.38 simulated. One death and one successful Retry. 32/34 beats occurred. The earlier route repeatedly died on the generator stairs. The completed run used the dynamo after Retry. The stair detour remains a difficulty concern. |
| Seven devices | Six appeared in the route. Power Rush commits charge during operation and logs cancellation on exit. A separate mouse-input test exercised Gear Factory failure and success including A3-B05. A3-B08 had scripted coverage only. This does not establish every device interruption path in a single playthrough. |
| Checkpoints | [28 scene loads](Logs/ArtQA/reloads.txt) including four chapter starts and 24 explicit poses passed. The latter matched at recorded precision. |
| Network | [23 Spring tests](Logs/ArtQA/backend.txt) passed with H2, including authenticated competition and isolated socket telemetry. Live PostgreSQL, reconnect, cloud conflicts, operator and two Unity challenge clients still need a fresh end-to-end run. |
| Rendering | [Serial measurements](Logs/ArtQA/performance.txt) show improved dock P95 but storm P99 rose 0.91 ms. Neither view meets the frame budget on all frames. No standalone validation. |

Unity Search raised an indexing exception in disposable Editor copies. Capture continued. Additional-light shadow atlas reductions remain. The final axe orientation received targeted ready, block and swing captures after the broader tests. No production scene was edited. Regeneration logic changed, but a full destructive scene rebuild was not performed.

## Human review checklist

- [ ] Check horizon transitions, rain speed, foam and beacon brightness in motion at native refresh.
- [ ] Walk from the dock to the shed, then traverse the cellar and generator stairs under pursuit. Check silhouettes, lighting and collision clearance.
- [ ] Check Crane’s hair and face at oblique catches, Drowned contrast, family recognition and farewell continuity.
- [ ] Inspect thumb contact, sleeve and wrist during draw, holster, attack and block. Review every device at all four HUD sizes.
- [ ] Repeat manual Load, Continue and Retry across restarts with an isolated online profile. Check delayed cloud replies.
- [ ] Profile sustained storm and finale frame pacing on target hardware before approving release.

No replacement asset was established as necessary. Review close facial deformation and distant vegetation transitions before commissioning replacements.
