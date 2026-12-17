# Graphics Style & Visual Architecture Guide

*The LightHouse* targets desaturated, atmospheric realism on the Apple Silicon M3 MacBook Air (8 GB unified memory), achieving a solid 30–60 FPS. The visual core balances warm amber practical lights (#FFA64D) against cold blue moonlight, coastal storm haze, and damp subterranean shadow.

## Material & Texture Architecture (1K Budget)

All texture folders in `Assets/_Project/Art/Textures` are built into URP Lit materials with packed Metallic-Smoothness maps (Red = Metallic, Alpha = Smoothness, inverted from Roughness if necessary), 1K resolution, correct sRGB flags, and BC7/ASTC compression:
- **StoneWall**: Tower exterior masonry, central core, interior stone reveals, cellar corridor walls and vaulting.
- **Flagstone**: Courtyard pavers, tower vestibule floor, lantern room deck.
- **Plaster**: Interior living quarters (Crane's room, service watchroom).
- **Wood**: Floorboards, timber ceilings, doors, stair treads, furniture, dock planks.
- **RustMetal**: Window astragals, railings, handrails, generator, conduits, lanterns, hardware.
- **WetRock & Sand**: Shoreline, coastal cliffs, dock approach.
- **Paper**: Nautical charts, harbor board ledger, logbook pages, photographs.

Total runtime texture memory remains strictly budgeted under 105 MB.

## Surface Detailing & Triplanar Shading

- **World-Space Triplanar Shading**: Applied to cliffs, shoreline boulders, and coastal rock faces to prevent texture stretching on sheer vertical drops.
- **Dynamic Wetness Input**: Modulated by `WetLookController` to darken albedo and elevate smoothness near the sea line and throughout the subterranean cellar.
- **Macro Breakup & Damp Gradients**: Dual-layer normal tiling and vertex-color dampness masks ground the tower base and cellar walls.

## Architectural Modeling & Prop Standards

- **Edge Quality & Bevels**: Interior kit prefabs feature modeled cornices, plinths, stone reveals, and door hardware (strap hinges, latches, iron bands).
- **Subterranean Vaulting**: 2.8 m wide by 2.6 m high vaulted corridor reinforced with modeled timber rib beams.
- **Prop Fidelity**: Greybox placeholders replaced with shaped multi-primitive props (recorder with rotating tape reels, vacuum tube radios with emissive filaments, secret workbench, drafting desk, wardrobe) kept under 2,000 triangles per asset.

## Lighting Architecture & Budget

- **Realtime Lights Budget**: Strictly at most 4 realtime lights active in any view.
- **Warm Practical Lanterns**: Caged wall lanterns emitting warm amber (#FFA64D) with small radii (4.5–6.0 m) marked baked or mixed.
- **Moonlight & Window Shafts**: Cold blue directional moonlight filtering through deep stone window reveals, complemented by cone mesh light-shaft cards with dust motes.
- **Reflection Probes**: Low-resolution, box-projected reflection probes in every room, the cellar vault, and the lantern room.
- **Lightmap Baking**: Progressive GPU/CPU baking with 1024 atlas limits, ContributeGI static flags, and light probe coverage.

## Post-Processing & Atmosphere

- **URP Volume Profiles**: Filmic ACES tonemapping, restrained bloom on the lighthouse beacon and vacuum tubes, subtle vignette, and fine-grain film grain.
- **Atmospheric Depth**: Dust motes in window beams, drifting fog cards along the shoreline and cellar stair, and subtle dripping water particle emitters underground.
- **Water & Shoreline**: Soft depth-faded foam along water edges, elevated threshold heights above wave crests, and wet sand specular highlights.

## Audio Environment

- **Reverb Zones**: 3D AudioReverbZones with stone presets in the lighthouse tower and subterranean cellar vault.
- **Bandpass Filtering**: Low-pass and high-pass filtering applied to the reel-to-reel transmitter voice.

## Asset Budget Conformance

Dynamic TextMesh Pro font assets must retain a serialized atlas texture and material as subassets, including when their glyph tables are empty. Keep font asset GUIDs stable when repairing them, and verify the player build completes without font preprocessing exceptions. Cinzel uses a 1024×1024 dynamic atlas.

The automated `AssetBudgetChecker` (`TheLightHouse/Check Asset Budget`) scans all models, textures, audio clips, and scenes against the M3 8 GB budget. Result: **PASS — no imported assets exceed the configured budget.**

## Production island surfaces

Acts 1–5 use the shared library in `Assets/_Project/Art/Environment`. Bind by original material and renderer role after the final environment pass. Apply the same rules to existing acts during Unity scene processing. Preserve authored scenes, mesh UVs, gameplay objects, unrelated uses of the source materials and the menu. No runtime texture creation or renderer-specific material instances.

- Use URP physically based lighting, the existing wetness globals and the existing exposed renderer smoothness override. Keep sheltered finishes independent of rain. Do not use emission for ambient readability.
- Use sRGB colour, positive-Y tangent normals and linear packed masks with metal in red, occlusion in green and smoothness in alpha. Keep paint, corrosion, masonry and organics dielectric. Cap sources at 1024 in Unity and use 512 for small details and masks. Keep mipmaps, desktop block compression and existing quality settings.
- Project ground detail in metres across the island and both raised trails. Derive route and woodland coverage from authored paths and trees. Blend grit, litter, grass, sand and exposed stone with height and slope. The island lacks mesh tangents. Reconstruct detail normals from the projection.
- Keep the shaft's cylindrical coordinates. Use metric projections where cube, bevel or per-triangle UVs distort scale. Preserve alpha coverage on foliage through the mip chain.

## Coastal geometry in Acts 1–5

- Keep the 12 shore boulders, 22 embankment rocks and four dock rocks at their authored transforms. Bake a shared set of low-detail rock meshes from the three fractured tidal shelves and use their existing wet stone finish. Fit each mesh to the ground beneath its anchor on regeneration. Keep the 23 headland outcrops and six cairn stones intact.
- Keep all 34 tree placements and trunk colliders per act. Use three deterministic wind-bent profiles with irregular branch spacing, open gaps, tapered tips and crossed, alpha-clipped needle sprays. Keep the menu's original meshes separate.
- Change only the relevant mesh references in the acts. Keep navigation, terrain, lighting, shadows, gameplay and quality settings intact. Reuse existing renderers, textures and materials. Keep total triangles for the pines and coastal rocks within their previous combined budget.

## Waterline and pier in Acts 1–5

- Keep the original mean tide, sea extent, cellar exclusion, campaign sea state and farewell submersion mask. Spend the existing ocean grid on the near shore. Fade the swell inside the sheltered berth and use a baked depth field, scene depth and moving ripples for shallow water and broken foam. Leave the menu and courtyard flood independent.
- Blend damp sand, exposed gravel and stone at the high-water line. Fit low shingle clusters into the existing cove batch. Keep the island collider, player routes, ferry sweep and all 38 coastal rocks intact.
- Seat the pier piles below the seabed, finish the deck ends and join the landing to the bank with fitted planks and supports. Close the exposed road edge visually. Preserve transforms, collision, navigation, lights, interactions and the camera. Use shared baked data without new lights, renderers, runtime generators or additional render passes. Retain the 105 MB texture cap.
