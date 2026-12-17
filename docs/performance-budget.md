# Performance and Memory Budget — MacBook Air M3 / 8 GB

The target has 8 GB of shared CPU/GPU memory and passive cooling. Budgets are hard limits for imported and runtime content, not goals to exceed during polish.

## Assets

- Textures: maximum 1K. Small props use 512 or lower. Never import or ship 4K textures.
- Skyboxes and HDRIs: maximum 2K.
- Lightmaps: approximately one 1K atlas per act scene; add another only after target-hardware profiling proves it is necessary.
- Drowned figures: under 5,000 triangles at LOD0, two LODs, one shared GPU-instanced material, and only about four figures at full detail near the player. Remaining figures use LOD1 or silhouettes.
- Audio: compressed. Long dialogue, music and ambience stream from disk; short effects use compressed-in-memory. Ambience is mono unless spatial review proves stereo is essential.

## Runtime

- Load one act scene at a time. Act transitions load the next scene additively, activate it, unload the previous act, then call `Resources.UnloadUnusedAssets`.
- Real-time lights: directional moon/sun, lamp spot, and one or two lanterns only.
- Real-time shadows: directional light and lamp spot only, at short shadow distance with one cascade.
- MSAA is off. Use the 0.7–1.0 render-scale option before adding expensive effects.
- Target sustained 60 FPS (16.67 ms) in the native standalone at 1280 × 720 on optimized Low and Medium.

## Quality Presets & Hardware Contract Agreement

A discrepancy previously existed between this budget contract (specifying MSAA Off and 1 shadow cascade) and older graphics experiment reports that tested 4x MSAA and 4 cascades. The contract has been unified as follows:

1. **Target Hardware Profile: MacBook Air M3 / 8 GB (Passive Cooling)**:
   - **MSAA**: **Disabled (`m_MSAA = 1`)**. Multi-sample anti-aliasing forces 4x buffer memory allocation and induces memory bandwidth thermal throttling under sustained storm and finale particle loads on passively cooled Apple Silicon.
   - **Anti-Aliasing**: Handled via post-processing **SMAA** (`SubpixelMorphologicalAntiAliasing`) on the camera, preserving edge sharpness and high-frequency textures without multi-sample overhead.
   - **Shadow Cascades**: **1 Cascade (`m_ShadowCascadeCount = 1`)** at controlled shadow distance (30m–50m) with soft shadows enabled.
   - **Render Scale**: Native 1.0, scalable from 0.7 to 1.0 in the in-game settings menu.
   - **Pipeline Assets**: `URP_Mac.asset` (Mac preset) and `URP_Low.asset` (Low preset) enforce these limits.

2. **High / Desktop Preset (`PC_RPAsset.asset`)**:
   - For actively cooled desktop systems with dedicated discrete GPUs, multi-cascade shadows may be selected in settings.

3. **Verification on target hardware**. The editor quality check reports the active URP configuration only.
   The earlier storm and finale FPS values were derived from generated durations. Sustained frame time and memory
   require a real standalone capture on the MacBook Air M3 during live storm and finale gameplay.

Run **TheLightHouse → Check Asset Budget** before importing an art/audio batch and before every release candidate. Auto-fix is restricted to safe texture and audio importer changes; model reduction and scene-light decisions remain manual.

The runtime light counter reads `Light.bakingOutput.lightmapBakeType`; `Light.lightmapBakeType` is editor-only and must not be used by player scripts.
The performance overlay only starts its counters and samples lights while visible. Keep it closed during formal benchmarks.

Saved desktop menu choices 0, 1 and 2 select the named Low, Mac and PC pipeline slots respectively. The Low setting uses a 75% render-scale ceiling. The slider can further reduce its cost. The other presets keep the existing slider range.

Weather quality follows those same names. Medium keeps its reduced rain density and the optimized punctual shadow policy. High restores authored punctual shadows and full rain density. Low uses the smallest rain budget and keeps the lower shadow count.

## Campaign storm rendering

Keep the shoreline, sea and dock maps, all mip levels, geometry, shadows and the existing quality presets intact. Use 1024² mipmapped color atlases for shared gameplay props and keeper goods. Keep instrument markings on their separate 1024² atlas. The interior material bake should release any temporary CPU access to its source maps.

During act scene processing, group nearby fixed tower stair ironwork with a common finish into local mesh batches. Keep vertex positions, UVs, normals, shadow settings and the authored collision objects. Exclude moving parts, individual weather overrides and the pier. Measure the main thread separately from capped wall intervals. Check texture snapshots in each act against the 105 MB limit.
