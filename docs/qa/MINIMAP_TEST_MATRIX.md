# Navigation chart acceptance

Unity 6000.6.6f1. Native rows use an isolated Apple Silicon QA player with input delivered through Unity's Input System. Editor rows identify fixture measurements separately. A native screen capture records the actual rendered player window.

| Check | Result and evidence |
|---|---|
| 1. Exterior projection | The scene audit compared the chart volumes against all five acts. Native dock, path, courtyard and tower screenshots use the actual player transform. |
| 2. Facing | Native tracking logs record yaw and the arrow's opposite UI rotation, including heading changes on the spiral. |
| 3. Walking and sprint input | The native fixture exercised W + Shift while the map was disabled. The campaign route exercised walking and turning with the map enabled. |
| 4–5. Stair traversal and floor switching | The continuous 24-second ascent recording covers multiple elevations. The lantern deck is 26.50 m above datum. |
| 6–7. Current destination and completion | The dock screenshot shows the tower destination. Native Act 1 committed the meal, radio, circuit, fuel and first-light objectives. Some broad objectives intentionally provide text only. |
| 8. Concealed locations | The editor fixture compared public and explored cellar maps. Room discovery uses saved flags. No actor or patrol list enters the map renderer. |
| 9–10. Full chart and rebinding | Native M opened the chart, Escape restored input, and a rebound N opened and closed it. Time stayed at 1. |
| 11. Visibility settings | Native off/on trials and a rendered Gameplay settings screenshot. |
| 12. Physical tasks and reading | Editor fixture observed map fade-out and recovery for the existing interaction and reading events. Act 1 repair passed its Play Mode regression. |
| 13. Pause and Resume | Native Escape closed the chart before Pause could claim input. The next Escape opened Pause. The fixture opened Settings, resumed, then moved Daniel. |
| 14–15. Continue and Retry | Both reloaded the actual saved checkpoint and retained dock discovery with a visible Daniel marker. Dedicated QA profile. |
| 16. Act transitions | All five authored HUD, room and input configurations validated in the editor. The native route exercised Act 1 through Act 5, Main Menu, and a normal Continue in Act 4. |
| 17–20. Readability | Rendered 1280×720, 1920×1080, 2560×1440 and 2560×1080. The fixture checked screen bounds. Subjective readability may vary with map size and display. |
| 21. Graphics presets | Native chart stayed visible at PC, Mac, Low and Ultra. |
| 22. Apple Silicon cost | Four 360-frame paired dock windows. See measurements in the integration report. |
| 23. Regeneration | Rebuilt the Act 1 HUD in an isolated scene and confirmed one HUD owner. The same builder is shared across the campaign. |
| 24. Complete enabled campaign | Passed across New Game and Continue. A driver aiming failure interrupted the fresh run at A4-B04. Continue restored A4-B03 and the resumed route reached A5-B06 and the credits return button. Both sessions logged zero deaths. |
| 25. Disabled gameplay | Native movement with the compact map disabled passed. |
| Regressions | 47 movement routes passed, alongside save hardening and the UI/cinematic Play Mode fixture. The room audit also reported existing-geometry and hiding-volume concerns detailed in its output. |

[Rendered evidence and test outputs](../reference-previews/minimap-production/) · [Integration report](../../LIGHTHOUSE_MINIMAP_INTEGRATION_REPORT.md)
