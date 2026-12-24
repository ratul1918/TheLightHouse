# Harrow Rock · visual integration

[Interactive review](LIGHTHOUSE_VISUAL_ACCEPTANCE_GALLERY/index.html) · [Production inventory](LIGHTHOUSE_ASSET_PACK_MANIFEST.md) · [Raw frames and timings](LIGHTHOUSE_VISUAL_ACCEPTANCE_GALLERY/evidence/performance.md)

## How the scene is dressed

[HarrowDressing](Assets/_Project/Scripts/Environment/HarrowDressing.cs) registers for Act1 through Act5 scene loads. It walks a snapshot of active mesh renderers once, leaving physics, navigation, acoustic zones, doors, item and save owners intact. It adds render-only child geometry and reuses cached resources. No component writes back scene files. This works after regeneration provided the builder retains the anchor names. Renaming or merging a source renderer can silently defeat a rule. Inactive objects that activate later are outside this initial scan.

[HarrowArtBake](Assets/_Project/Scripts/Editor/HarrowArtBake.cs) imports into the existing URP setup. Compression, mipmaps, non-readable textures, sRGB base maps, linear masks, normal-map import and alpha coverage are set by script. The mask is metal / AO / zero / inverted roughness. Leaves use two-sided clipped URP Lit at 0.32. Opaque props use Maritime Lit. Architecture keeps the original shader and projection when receiving new maps. Sources without full PBR data retain simpler responses. Missing occlusion on Metal063 is neutral. Shared meshes and materials serve two screen-relative levels before culling. The default transition is 8.5% screen height and culling is 0.5%. The settings do not guarantee draw batching for every shader pass.

| Location | Implementation | Review focus |
|---|---|---|
| Island | Crown cards and species-specific bark on original trunks. Replace selected grass pairs and dock, cairn and headland rocks. Downward ground tests place low debris only on qualifying island surfaces. | Wind against the sky, tree silhouettes, card intersections, edge coverage and visible distance transitions. Some distant forms remain angular. |
| Tower | New stone, roof, painted joinery, timber, grating and stair finishes. Original doors and spiral retained. | Adjacent wall scale, door returns and light leaks. Original geometry still has repeated sections. |
| House | Replace the meal table and legs, selected chairs and wardrobe. Suppress legacy dining batch renderers that conflicted with the table. Add a rounded enamel fridge with a dark seal and metal base. | Check plates and chair contact, age of the fridge, old pendant silhouette and cover visibility. The kitchen remains sparse. |
| Storage and generator | Different crates on storage roots, Metal063 on diesel iron and shaft. Six upright shelters get vented fittings that disappear when occupied. | Grasp clearance, the generator in blackout and cover view. No mechanical control was moved. |
| Cellar | Mossy stone plus an altitude-dependent cool indirect-light minimum. The lighting helper affects surfaces using it below the threshold, regardless of room. | The trail remains very dark with the torch off. Review wet prints and the entrance with and without a beam. |
| Lantern and dock | Reuse working optics, steel and brass. Preserve the lit glass of the shed lantern inside a new brass surround. Weathered boards and broken backwash at the shore. | Lens movement and occlusion, contact at high tide, night silhouettes. |
| Crane’s quarters | Cabinet, nightstand and locker detailing beside original bed, photograph and papers. | Check the cabinet’s specular response and document readability. Special evidence retains its original identity. |

SkyDensity packs the upper hemisphere contrast of three sky-only EXRs. HarrowSky blends it with existing procedural time and weather. HarrowSea varies the foam fringe by wave phase and sea state. There is no HDRI ground, second ocean, duplicate clock or competing lamp controller. The approved actors remain. Gaze offsets taper with attention and are limited in magnitude. Drowned idle breathing varies with phase. The torch draw and holster ease in and out with zero endpoint velocity and acceleration.

## Review boundaries

The gallery uses 1920 × 1080 Unity render captures. A site view temporarily points the player camera at a fixed inspection angle. Its HUD still tracks the real player. Remaining numbered pairs use restored checkpoint cameras. Identical camera definitions do not freeze weather or guarantee pixel alignment, and the original group was captured before the new assets and HUD. Close-up story frames are supplemental. Very dark rooms, hard transitions at long range, contact with existing colliders, facial motion, shadow stability and subtitle overlap still need a person's judgment. No human approval is recorded.

The source inventory contains renderer names, parent, activity, mesh path, triangle count and material labels across the five authored scenes. It does not enumerate assets instantiated exclusively by gameplay or certify every renderer visually. No new voice recordings, character rigs, photogrammetric buildings, facial capture, replacement animations or authored audio mix were produced. Existing movement, combat, lip-sync, weather, post-processing, occlusion and accessibility systems were retained. The assembly changes address specific observed defects. Full cinematic, acoustic and standalone quality acceptance remains open.
