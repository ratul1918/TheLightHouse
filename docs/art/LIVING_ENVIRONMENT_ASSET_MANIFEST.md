# Keeper goods asset manifest

The supplied FBX contains one UV-mapped mesh with 309,046 vertices, 618,232 triangles and 37 connectivity islands. Blender inspection identified 36 props. The storm lantern uses two islands. Each other entry uses one. The UV atlas and object identities were inspected on the textured geometry. [Blender source and separation script](../../tools/living-environment/)

## Provenance

| Input | SHA-256 |
|---|---|
| LivingEnvironment.zip, developer download | `acf55d29a3c618d0225e712c04df17bb649f14ba7ec7665bb8e33f389c8514cc` |
| Combined LivingEnvironment.fbx | `ec6c175a787fb239120384c60f4fc3fe6adbbede73c3b86f53b10edec4dec41f` |
| 4096 × 4096 source base color JPEG | `af877aa1cde6eaedf8d3f631a8932231ab57fa7654ba496fba953c817f52605e` |
| The Lighthouse Game Asset Catalog.png | `34c9a8d559b7b0e84585e249ef7e6646184bbd885217b9031266bea0330cb0b1` |

Both members of the supplied archive and the reference PNG are retained under [Source](../../tools/living-environment/Source/). The archive contains no other images or meshes. Blender 4.5.3 LTS separated the source, recalculated normals, removed degenerate edges, leveled the thin paper and tools, preserved the UVs and exported bottom-centered FBXs in metres. The editable blend retains the detailed objects, packed color image and adjustable decimation modifiers.

## Geometry and disposition

Dimensions are width × depth × height in metres at prefab scale. The bed and crate use instance scales to match the original collision shapes. Library-only assets have reusable static prefabs and no campaign instances.

| Model | Source triangles | Final triangles | Dimensions (m) | Classification | Placement or reason retained in library |
|---|---:|---:|---|---|---|
| Axe | 6,424 | 720 | 0.285 × 0.05 × 0.52 | Static decoration, library only | Generated alternative would resemble the defensive pickup |
| BandageRoll | 15,090 | 478 | 0.101 × 0.084 × 0.06 | Static decoration | Personal supplies on the chest |
| Barrel | 16,898 | 850 | 0.53 × 0.53 × 0.79 | Static decoration, library only | Retain authored dock and cellar barrels |
| Bed | 42,850 | 2,600 | 2.0 × 1.04 × 0.92 | Static decoration | Existing iron bed footprint, preserves collision |
| BreadPlate | 25,636 | 1,450 | 0.255 × 0.24 × 0.102 | Static decoration | Dining table, bread accompaniment |
| BurlapSack | 22,194 | 850 | 0.39 × 0.3 × 0.46 | Static decoration | Cellar bin lid, outside the hiding volume |
| Cabinet | 11,668 | 2,000 | 0.87 × 0.47 × 1.39 | Static decoration, library only | Retain functional hiding and story furniture |
| CandleHolder | 10,724 | 780 | 0.122 × 0.113 × 0.219 | Static decoration, library only | Unlit library asset. Existing practical lighting is sufficient |
| Chair | 20,140 | 1,698 | 0.45 × 0.47 × 0.88 | Static decoration | Single place setting, west side of dining table |
| CoiledRope | 19,868 | 1,250 | 0.52 × 0.42 × 0.144 | Static decoration | Boat-shed crate and dock barrel lid |
| Compass | 11,772 | 694 | 0.069 × 0.065 × 0.078 | Static decoration, library only | Library only. Keep the bedside evidence legible |
| CookingPot | 20,194 | 950 | 0.36 × 0.26 × 0.218 | Static decoration | Kitchen range, rear burner |
| Crate | 19,208 | 800 | 0.63 × 0.49 × 0.48 | Static decoration | Boat shed, existing box collider |
| Diary | 16,308 | 600 | 0.155 × 0.196 × 0.034 | Static decoration, library only | Closed generated cover. Retain the canonical readable diary |
| EnamelMug | 8,910 | 720 | 0.124 × 0.091 × 0.091 | Static decoration | Dining table, enamel cup at the place setting |
| FishPlate | 24,806 | 1,200 | 0.285 × 0.205 × 0.067 | Static decoration, library only | Alternate dish. One meal setting is sufficient |
| FoldedBlanket | 23,662 | 900 | 0.59 × 0.4 × 0.135 | Static decoration | Folded on the sea chest |
| FoldedMap | 9,356 | 550 | 0.284 × 0.18 × 0.018 | Static decoration, library only | Decorative paper could be mistaken for story evidence |
| FryingPan | 12,914 | 850 | 0.395 × 0.241 × 0.074 | Static decoration | Kitchen range, free burner |
| Gear | 14,682 | 640 | 0.142 × 0.14 × 0.024 | Static decoration | Tool board ledge |
| Kettle | 17,052 | 970 | 0.23 × 0.19 × 0.235 | Static decoration | Far end of dining table |
| Key | 2,928 | 320 | 0.068 × 0.026 × 0.009 | Static decoration, library only | Decorative alternative would resemble the actual room key |
| Ledger | 18,148 | 600 | 0.18 × 0.23 × 0.042 | Static decoration, library only | Closed generated cover. Retain the readable investigation and ending ledgers |
| LooseNote | 7,400 | 340 | 0.128 × 0.166 × 0.006 | Static decoration, library only | Unrelated generated lettering would suggest another clue |
| MeatAndPotatoes | 26,816 | 1,250 | 0.26 × 0.25 × 0.084 | Static decoration, library only | Alternate dish. One meal setting is sufficient |
| MedicineBottle | 8,060 | 430 | 0.054 × 0.052 × 0.128 | Static decoration | Personal supplies on the chest |
| OilLantern | 26,060 | 1,898 | 0.16 × 0.15 × 0.3 | Static decoration, library only | Retain functional lanterns. Cage and globe belong to one prop |
| Photograph | 6,430 | 350 | 0.12 × 0.092 × 0.003 | Static decoration, library only | Depicts a lighthouse. Canonical father-and-son photograph retained |
| PocketWatch | 9,772 | 580 | 0.055 × 0.068 × 0.014 | Static decoration, library only | Library only. Keep the bedside evidence legible |
| PreserveJar | 10,594 | 620 | 0.095 × 0.095 × 0.152 | Static decoration | Pantry shelving among existing tins |
| ProvisionShelf | 23,330 | 2,050 | 0.88 × 0.37 × 1.24 | Static decoration, library only | Retain installed shelves and accessible aisles |
| Soup | 19,068 | 1,100 | 0.21 × 0.205 × 0.09 | Static decoration, library only | Alternate dish. One meal setting is sufficient |
| Table | 39,886 | 2,000 | 1.53 × 0.88 × 0.78 | Static decoration, library only | Retain the authored oak table, inspection collider and under-table hide |
| Toolbox | 17,938 | 960 | 0.44 × 0.24 × 0.245 | Static decoration | Tool board ledge |
| VegetableStew | 24,146 | 1,480 | 0.22 × 0.216 × 0.091 | Story-dependent visual prop | Dining table, existing A1-B04 inspection |
| Wrench | 7,300 | 550 | 0.244 × 0.057 × 0.011 | Static decoration | Tool board ledge |

The complete derivative library contains **36,078 triangles**. Each act instantiates 18 unique models, with a second rope coil, for **19,446 imported triangles**. Visibility and occlusion determine the submitted counts in each frame. The simple tool ledge reuses the existing timber material.

## Missing from the supplied geometry

| Reference object | Production decision |
|---|---|
| Storage trunk | Keep the keeper’s existing sea chest. |
| Ration tin | Keep the original provision tins on the pantry shelves. |
| Fuse | Keep the working fuse panel and existing fuse presentation. |
| Fuel can | Keep the mission fuel can, pickup and pour. |
| Lamp oil bottle | Retain the existing fuel supplies. No extra bottle placed. |

The lighthouse photograph, closed books, map and note have no narrative role. No imported asset replaces the canonical evidence, adds an inventory item or owns an interaction. The source’s tinted enamel and small illegible medicine label limit extreme close-ups. The shared opaque URP/Lit material uses one 1024² runtime color atlas imported from the 2048² source for the entire collection, with mipmaps, desktop BC1 and smoothness 0.22. Small pieces cast no realtime shadows. No additional normal or metal maps were supplied.
