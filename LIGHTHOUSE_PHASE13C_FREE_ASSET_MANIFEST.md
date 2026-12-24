# Phase 13C • Asset provenance

**New external assets acquired — none.** No purchases, downloads, new package dependencies, Tripo generations, model conversions, third-party controllers or license changes. There are no new third-party source URLs or license grants to list. The new FerrySwell C# source and changes to existing shaders and animation drivers are project work. The gallery consists of local Unity captures and their encodes.

| Existing resource | Source in this checkout | Treatment |
|---|---|---|
| Water, sea bed, tide and ripple samples | [HarrowSea](Assets/_Project/Shaders/HarrowSea.shader) and the existing Harrow Surf material | Retained the URP path, displaced grid and sampler bindings. Added wave shading and wake calculations. |
| Shore, ground and wet architecture | [Ground](Assets/_Project/Shaders/HarrowGround.shader), [Maritime surfaces](Assets/_Project/Shaders/MaritimeLit.shader), [prior asset pack and upstream links](LIGHTHOUSE_ASSET_PACK_MANIFEST.md) | Reused materials, texture sets and geometry. |
| Daniel, Boatman, Thomas and Drowned | [Character assets](Assets/_Project/Art/Characters), [prefabs](Assets/_Project/Prefabs/Characters), [rig inventory](LIGHTHOUSE_PHASE13C_GALLERY/evidence/rigs.txt) | Kept original skins, rigs, props, clips, controllers, facial tracks and approved voices. Added runtime offsets. |
| Rain and impact spray | [ReferenceRain](Assets/_Project/Scripts/Environment/ReferenceRain.cs) | Instanced particles using existing rendering resources. |

Existing asset terms continue to apply. See [prior free asset inventory](LIGHTHOUSE_FREE_ASSET_MANIFEST.json). This pass did not independently establish redistribution rights for every legacy character, voice or animation. Confirm provenance before distribution.

The current water shader already owns shallow depth, the ferry cutout, the farewell mask and URP fog. These bindings made an in-place correction feasible. No external ocean package was selected or represented as tested. The current animation library covers the required actions through clips and procedural layers. Dedicated stair mocap, per-digit contact corrections, cloth saturation masks and a spray atlas remain possible improvements if visual review identifies a gap. No outside clip has been assigned an assumed license.
