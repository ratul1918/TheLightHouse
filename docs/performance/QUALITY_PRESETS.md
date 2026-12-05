# Phase 8 graphics presets

| Selection | Saved value | Internal scale ceiling | Main shadows | Punctual lights and shadows | Ambient occlusion and depth |
| --- | ---: | ---: | --- | --- | --- |
| Low | 0 | 0.75 | 24 m, 1024, one cascade, low soft filtering | Punctual lighting, no punctual shadow maps | No SSAO or opaque color copy. Scene depth retained |
| Medium | 1 | 0.90 | 35 m, 2048, one cascade, medium soft filtering | Existing important shadow lights; 1024 high resolution tier | Existing SSAO, opaque color and scene depth |
| High | 2 | 1.00 | 50 m, 2048, four cascades | Existing PC shadow and light configuration | Existing SSAO, opaque color and scene depth |
| Ultra | 3 | 1.00 | 65 m, 4096, four cascades | High lighting configuration | Existing SSAO, opaque color and scene depth |

The old Low, Mac and PC save values retain their original tier positions. The menu presents Medium and High as user-facing labels. Checkpoint restoration and menu changes apply the same internal scale ceiling. At a 1280 × 720 output, the tier ceilings imply approximately 960 × 540 and 1152 × 648 shading for Low and Medium. Output resolution and overlay controls remain on the display settings path.

New desktop profiles start on **Auto**. It uses unified memory on Apple Silicon and reported system and graphics memory on other desktops to choose Low, Medium or High. The 8 GB M3 reference machine starts on Medium. High and Ultra are available on both Windows and macOS. A saved manual tier takes precedence until the player selects Auto.

The first-launch borderless recommendation fits the display and preserves its aspect ratio, up to a 1920 × 1200 envelope for standard displays or 2560 × 1080 for ultrawide displays. A 4K 16:9 display starts at 1920 × 1080. The resolution list includes the monitor’s desktop size and supported higher choices. **Keep settings** remembers a manual mode, and the existing 15-second preview reverts when it expires. The 720p measurement remains a reference benchmark. [Unity display modes](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/fullscreenmode/fullscreenwindow)

The temporary arm64 Metal player selected Medium at 1910 × 1200 on a 3420 × 2148 desktop with an 8 GB M3. It restored a saved High selection at 1920 × 1080 and 100% scale on restart. Unity’s desktop and menu regressions passed, including the PC hardware recommendation cases and display rollback. Windows native launch remains to be verified.

For the frame-pacing qualification on the 8 GB M3 reference hardware, select Low at 1280 × 720 and cap the application at 60 with VSync off to match the measured configuration. Resolution and preset selection in Auto retain their monitor-aware defaults. [Phase 8B acceptance](../../LIGHTHOUSE_PHASE8B_FINAL_PERFORMANCE_ACCEPTANCE_REPORT.md)

The configured 30/60/120/unlimited value is applied for uncapped-VSync-off operation. With desktop VSync enabled, Unity presents at the refresh rate determined by the sync interval. The existing display confirmation and rollback own display mode changes. The production path uses a fixed selected render scale.

Phase 8C measures Low at a 1280 × 720 reference output with a 60 FPS cap and VSync off. The four user-selectable tiers, native-resolution Auto selection and the player's display choices continue to apply. The controlled Medium test compares the shipping SSAO path with half-resolution SSAO at the same camera positions and internal scale. Its timing and release disposition are in the [Phase 8C report](../../LIGHTHOUSE_PHASE8C_FRAME_STABILITY_REPORT.md).
