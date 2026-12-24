# Drowned integration • Editor review

The three unarmed T poses from Downloads are under `Assets/_Project/Characters/Drowned`. The supplied names did not establish professions. I assigned them in folder order. Folder 1 contains an armed character and stays outside the campaign. The two long-coated figures are similar.

|Source|Role|Vertices near / far|Triangles near / far|Act V slots by ID suffix|
|---|---|---:|---:|---|
|shallows 2|Deckhand|18,429 / 4,684|32,468 / 7,991|0, 3, 9, 12|
|shallows 3|Fisherman|18,390 / 5,438|32,182 / 9,256|1, 10, 13|
|shallows 4|Merchant|18,419 / 4,849|32,466 / 8,252|2, 8, 11|

Both the courtyard and shallows sets have IDs 0 through 3. The six finale IDs run from 8 through 13. This gives six Deckhands, four Fishermen and four Merchants.

## Reproduction

Use TheLightHouse → Characters → Bake Drowned wardrobe. `Scripts/Editor/DrownedWardrobeBake.cs` fits the vertices to the existing 34-bone rest pose, blends influences around the joints, creates distant meshes and writes URP Lit materials. Albedo and normal maps use the supplied images. Metallic red and smoothness alpha come from the supplied metal and inverted roughness maps. Sculta produced the ladder hardware. Unity handled humanoid skinning and binding.

`Scripts/Drowned/ShallowsPresentation.cs` selects a skin by figure ID. It retains the existing avatar, procedural boot planting, actor colliders, controller and distance switching with far shadows off. The shared animation directory documents the source controller to avoid duplicating clips. No second enemy manager or independent root motion was added.

## Limits

These are generated weights. Coat hems, shoulders and silhouettes at the detail switch need owner review. The controller still shares walk, idle, reach, recoil, retreat and immersion motions. Water depth, observation, sound diversion and beacon state modify these movements. There is no separate bespoke clip for every requested behaviour. Door pressure remains governed by the original siege rules. It is possible to suffer a blackout penalty away from direct melee range. This remains a gap against the physical-only attack request.

## Editor evidence

In a separate Act V Continue, the [renderer log](LIGHTHOUSE_PLAYER_REVIEW/Corrections/checks.txt) counted 6 Deckhands, 4 Fishermen and 4 Merchants with 34 bone references each. The following clips use a tracking camera in the QA copy. The production manager controls their movement. Audio remains at the player listener.

[Emergence](LIGHTHOUSE_PLAYER_REVIEW/Corrections/Emergence.mp4) · [Walking](LIGHTHOUSE_PLAYER_REVIEW/Corrections/Locomotion.mp4) · [Dawn return](LIGHTHOUSE_PLAYER_REVIEW/Corrections/Return.mp4)

The [final campaign tracks](LIGHTHOUSE_PLAYER_REVIEW/Corrections/shoreline.csv) show all 14 roots starting at −2.96 m, reaching at least +0.15 m, then ending at or below −2.955 m. Path lengths ranged from 43.56 to 71.16 m. The largest single recorded step was 0.069 m. Minimum simultaneous spacing above y = −1.6 m was 1.063 m. This measures roots only. It cannot rule out hand intersections, heel slip or cloth clipping. The tracking shots show bright flecks along some silhouettes and a pronounced sideways lean in the surf.
