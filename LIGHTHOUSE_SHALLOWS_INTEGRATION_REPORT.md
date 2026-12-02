# The LightHouse | Shallows character integration

## 1. Original asset inventory

The supplied asset was `Assets/_Project/Art/Characters/Drowned_Shallows/Models/Drowned_Shallows.fbx`, one textured A-pose mesh with one material and one UV set. It remains the visual source. The original FBX SHA-256 is `e12cc7b71242a8579ec535641e801bc63bc004d785ee88a0a694347b90c8f16c`.

## 2. Geometry counts

| Mesh | Blender vertices | Triangles | Unity render vertices |
| --- | ---: | ---: | ---: |
| Original Tripo mesh | 4,400 | 7,390 | — |
| Shallows LOD0 | 3,034 | 4,888 | 6,956 |
| Shallows LOD1 | 1,473 | 2,219 | 3,761 |

Blender counts mesh points. Unity counts expanded render vertices after FBX import, including attribute splits.

## 3. Texture preservation

The original FBX contains two packed entries for the same 4096 × 4096 color PNG. One byte-for-byte extraction supplies both runtime LODs. The extracted source SHA-256 is `3997509f785d2513a6f710478ff671d8fd66965d2baf5039c85d4ad3a751c8de`. The source includes the character’s eyes, skin coloration, hair and torn-clothing detail. The FBX supplied color only. Every alpha sample in the extracted RGBA PNG is 255.

## 4. Blender rig and skinning

[Editable Blender source](tools/shallows/Shallows.blend) and [build script](tools/shallows/build.py) sit outside the Unity runtime tree. The script fits a 34-bone skeleton to the original A-pose, assigns automated bone-segment weights with anatomical corrections, and prepares a Humanoid T bind pose. Corrections keep neck and hair with the head, boots with the feet and toes, and reduce cross-limb weighting at the arms, hips and knees. The final sleeve and fingertip weights are smoothed over connected triangles, and center garment strips blend into the pelvis. The Blender export checks for unweighted vertices and excessive edge stretch in the T bind. The final bind’s maximum edge growth was 0.109 m. Unity pose sampling confirmed the visible sleeve and fingertip spikes from the first export were gone. The fused outer fingers follow the hand. Thumb and index chains deform separately. Both LODs share the skeleton, preserve the source UV layout and have zero unweighted vertices. The rest character is grounded at approximately 1.85 m before the small per-figure scale variation.

## 5. Humanoid Avatar

Unity 6000.6.6f1 imported `Models/Shallows_Rigged.fbx` as a valid Humanoid Avatar. The final model import uses 33 mapped deform bones plus the non-deforming Root. Animator root motion is disabled.

## 6. Animation roles

| Role | Source and playback |
| --- | --- |
| Zombie Idle | Crane’s existing `Horror Idle`, 4.000 s loop |
| Zombie Walk | Crane’s existing `Horror Walk`, 4.033 s loop |
| Frozen Pose | The currently evaluated Animator pose held at speed zero |
| Retreat Walk | Reuses `Horror Walk`, facing the authored shoreline destination |
| Submerge | Local 2.000 s non-looping Blender take that folds the shoulders and head; the existing gameplay coroutine sinks the actor |

The Shallows controller has one float parameter, `GaitRate`. It scales playback from accepted path displacement and playback time, or from distance and duration during dawn retreat. The Animator contributes no world-space motion.

## 7. Observation and beacon

The existing camera, angle, frustum and occlusion checks still determine observation. Playback pauses on the same call that marks a figure seen, preserving its entire current pose. Observation is evaluated at the existing 0.15 s cadence. Beacon events close or reopen the visual gate immediately. Weak-beacon movement still follows existing story, storm and finale gates. Each figure holds its own Animator time. Dawn gives control to the existing retreat and sink coroutine, while a restored dawn checkpoint hides the figures at scene load.

## 8. Material

A shared URP/Lit material uses sRGB base color compressed to 1024 × 1024 DXT1 on the test Mac, with 11 mips. Metallic is zero and smoothness is 0.34. The material is opaque and preserves the baked eye appearance. The source supplied no separate normal, metallic, occlusion, opacity or emission maps.

## 9. LOD and variation

The existing Drowned manager assigns full detail to the four nearest active figures and uses LOD1 for the rest. A mesh-and-bone swap keeps one SkinnedMeshRenderer per figure. LOD1 disables shadow casting. The renderer has expanded animated bounds and offscreen skin updates disabled. Animator culling skips transform writes when the rig is offscreen. Figure IDs seed the initial idle phase and up to ±3.5% visual scale variation. The existing collision geometry is independent of visual scale.

## 10. Production prefab

```text
DrownedShallows [DrownedFigure]
├── Pale placeholder [existing capsule collider, fallback renderer]
└── Visual [ShallowsPresentation]
    └── Shallows Rigged Model [Humanoid Animator]
        ├── Shallows Armature
        └── Shallows LOD0 [shared SkinnedMeshRenderer and alternate LOD mesh]
```

The prefab retains the fallback renderer and enables it if the avatar, skin or required Animator states fail validation. Campaign scenes use the same nested Visual on their authored figures, retaining each figure’s ID, path and collider.

## 11. Campaign integration

| Act | Existing hostile figures | Integration |
| --- | ---: | --- |
| 1 | 0 | No hostile figures added |
| 2 | 4 | Shallows encounter and the existing knock/hide sequence |
| 3 | 8 | Storm and courtyard escalation |
| 4 | 8 | Inherits the existing investigation population |
| 5 | 14 | Flooded courtyard, beacon hold, dawn retreat and disappearance |

The Act 2 builder binds the visual on its original actors. Later builders inherit it when they copy or expand the population. Decorative silhouettes, shoreline routes, Crane’s intervention, the ferry and ledger ending retain their existing assets and behavior.

## 12. Fourteen-figure performance

Unity Editor 6000.6.6f1 ran the actual Act 5 scene in Play Mode on a MacBook Air M3 with 8 GB of RAM, Metal and the project’s PC quality profile. A scripted camera rendered 1280 × 720 frames in the flooded courtyard. The fixture kept all fourteen production rigs in the camera frustum and exercised walking with accepted short diversions under a failing beacon. The observer faced away to keep all fourteen animated. The warm-up rendered 45 frames, then the fixture timed 240 frame intervals with VSync and the frame cap disabled.

| Coverage or metric | Measured value |
| --- | ---: |
| Active Shallows actors in the camera frustum | 14 |
| LOD0 / LOD1 | 4 / 10 |
| Shallows triangles before rendering passes | 41,742 |
| Mean frame interval | 51.16 ms |
| Median frame interval | 49.80 ms |
| 95th-percentile frame interval | 73.28 ms |
| Mean effective frame rate | 19.5 FPS |
| Unity total allocated memory | 399.0 MiB |
| Reported Editor process working set | 175.5 MiB |

The timing covers the whole scene and Editor update with explicit camera rendering. The memory figures use different accounting metrics. A standalone player and an actor-off comparison remain unmeasured.

## 13. Regression results

- Unity compiled the delivered C# and imported the Humanoid rig, shared material and three clip assets. Act inspection found 0, 4, 8, 8 and 14 hostile figures. Each production actor had one skinned renderer, one collider, a valid Avatar and a hidden fallback. An intentionally missing controller switched the actor back to the capsule renderer.
- Act 5 Play Mode verified a weak-beacon step, exact Animator time and hand position held while observed, actor independence, resumption from the held pose, healthy-beacon immobilization, and global freeze. It also verified retreat and the local submerge clip, all fourteen actors deactivating, and Retry from `A5-B04` restoring a cleared shoreline.
- The existing Act 2 Play Mode regression passed footprint input, Crane spawn, investigation, stagger, and post-knock hiding.
- Full campaign regeneration in the isolated project rebuilt the authored figures with valid production bindings in Acts 2–5, zero hostile figures in Act 1, Crane in Acts 2–5, and Boatman in Acts 1 and 5. Scripted campaign verification passed 34 of 34 beats, 29 objectives, six transition checks, Death and Retry, and the ending and epilogue. Save hardening passed and Movement and AI Behavior passed all 51 checks.
- Boatman Play Mode passed the Act 1 warning, lantern motion and flicker, dock arrival, and Retry. Act 5 passed morning boarding, ferry movement and the ledger ending. The first smoke run sampled the lantern at two instants and failed its threshold. The repeat observed movement and flicker over a short window and passed with the delivered assets.
- The first visual sample exposed stretched sleeve and fingertip triangles. The first performance fixture also returned zero visible actors because the batch Game View did not render its camera. Final pose samples follow the weight corrections, and the benchmark renders a camera explicitly to a Metal render target.

## 14. Screenshots

Unity URP studio samples show the retargeted [idle](docs/reference-previews/shallows/studio-idle.png), [walk](docs/reference-previews/shallows/studio-walk.png) and [submerge](docs/reference-previews/shallows/studio-submerge.png) poses. The studio camera and lighting are controlled fixtures. The [Act 5 courtyard screenshot](docs/reference-previews/shallows/act5-courtyard.png) uses the existing flooded courtyard with a staged formation to keep all fourteen rigs in frame.

## 15. Remaining problems and blockers

The source’s fused outer fingers share hand motion. Torn coat strips still flex in extreme sampled poses. The existing path controller still repositions the actor discretely. The walking clip is in-place between path steps. The staged Editor workload averaged 19.5 FPS. Standalone frame rate and the Shallows’ isolated rendering cost are unverified.

## 16. Manual retest

1. Open the project with Unity 6000.6.6f1. Use **TheLightHouse → Characters → Reimport Shallows** to reapply local model, material and prefab import settings.
2. In Act 2, observe the waterfront actors, let the beacon weaken, look away, then look back after a figure advances. Watch its hand and head hold during observation. Restore the beacon and check the visual holds independent of camera direction.
3. In Act 5, check the fourteen figures, complete the beacon hold and follow their return toward the shoreline. Retry from `A5-B04` and check the figures remain cleared.
4. In an isolated project copy, run the full campaign builder and compare Act 2–5 binding counts against the table above.
5. To regenerate the editable source, derived FBXs and extracted PNG, run Blender with `--background --factory-startup --python-exit-code 1 --python tools/shallows/build.py` from the project root.

## 17. Change summary

Adds the rig, original color extraction, one submerge take, two LOD meshes, the Animator controller, shared URP material and production prefabs. Adds a visual adapter, binds it to the existing Drowned roots and Act 2 builder, and documents presentation events. The changes require no new package or external service.

## 18. Readiness for the next character

The local workflow covers source preservation, Humanoid retargeting and a shared visual prefab with an existing gameplay fallback. Another character can use the same import and verification process with weights fitted to that character’s topology. Standalone finale performance remains an open validation item.

