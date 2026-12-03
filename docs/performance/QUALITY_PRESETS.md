# Phase 8 graphics presets

| Selection | Saved value | Internal scale ceiling | Main shadows | Punctual lights and shadows | Ambient occlusion and depth |
| --- | ---: | ---: | --- | --- | --- |
| Low | 0 | 0.75 | 24 m, 1024, one cascade, low soft filtering | Punctual lighting, no punctual shadow maps | No SSAO or opaque color copy. Scene depth retained |
| Medium | 1 | 0.90 | 35 m, 2048, one cascade, medium soft filtering | Existing important shadow lights; 1024 high resolution tier | Existing SSAO, opaque color and scene depth |
| High | 2 | 1.00 | 50 m, 2048, four cascades | Existing PC shadow and light configuration | Existing SSAO, opaque color and scene depth |
| Ultra | 3 | 1.00 | 65 m, 4096, four cascades | High lighting configuration | Existing SSAO, opaque color and scene depth |

The old Low, Mac and PC save values retain their original tier positions. The menu presents Medium and High as user-facing labels. Checkpoint restoration and menu changes apply the same internal scale ceiling. At a 1280 × 720 output, the tier ceilings imply approximately 960 × 540 and 1152 × 648 shading for Low and Medium. Output resolution and overlay controls remain on the display settings path.

The configured 30/60/120/unlimited value is applied for uncapped-VSync-off operation. With desktop VSync enabled, Unity presents at the refresh rate determined by the sync interval. The existing display confirmation and rollback own display mode changes. The production path uses a fixed selected render scale.
