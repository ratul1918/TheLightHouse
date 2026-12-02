# The LightHouse | Thomas Crane supernatural form

## 1. Original asset inventory

`Models/ThomasCrane_Boss.fbx` is the authoritative textured Tripo export. It contains one unrigged mesh, one material, one UV set, and two packed entries for the same color image. Its SHA-256 is `5f3c4a72d897e05a3a2db84b0d8afa16e01f378416dcd80ad8b8adfee4d983aa`. The sibling `ThomasCrane_Boss 2.fbx` has matching geometry counts and a missing external JPG reference. Both inputs were preserved.

## 2. Geometry

| Mesh | Blender points | Triangles | Unity render vertices |
| --- | ---: | ---: | ---: |
| Original | 10,922 | 19,675 | — |
| LOD0 | 9,797 | 17,450 | 21,842 |
| LOD1 | 5,194 | 8,799 | 12,987 |

The source includes 11,233 polygons and mixed topology. The LODs are separate, derived meshes and retain the same UV layout and skeleton.

## 3. Rigging and skinning

The source already has a nearly straight T-pose and faces the intended forward direction. The Blender automation normalizes it to 1.90 m and grounds the soles. It fits a 52-bone armature, including Root, 30 finger bones, and toes. Distance weights are restricted by body region and smoothed along connected triangles. At the waist and center of the split coat, weights blend into the pelvis. The outer hem follows the adjacent leg. The rear coat uses more thigh influence to limit pull from bent calves. The face is pinned to the Head bone while the collar blends into the upper body. The high mesh and both derived meshes have skin weights on every vertex.

The [editable Blender source](tools/crane-boss/ThomasCraneBoss.blend) contains the full skinned high mesh, shared rig, packed original texture, and the two LODs. [Local Blender automation](tools/crane-boss/build.py) generates all derived art.

## 4. Humanoid Avatar

Unity 6000.6.6f1 accepted the 51 mapped humanoid bones. The Blender armature includes one additional, unweighted Root. The baked Unity rest mesh measures 1.9000 m and its lowest point is at the actor origin. Both forms use the original in-place controller with Apply Root Motion disabled.

## 5. Texture and material

The extracted 4096 × 4096 base color matches the packed source bytes. Its SHA-256 is `5a4d96d259518161baabf2f9701dede822923d4d99ef1d784e89f6502cc36586`. The export supplied color only. Unity imports the runtime color at 2048 × 2048 with DXT1 and mipmaps. One URP/Lit material covers the boss mesh, with metallic 0 and smoothness 0.36. The separate transformation mist uses an unlit transparent particle material and a locally generated soft opacity texture.

## 6. Eye emission

A Blender UV projection bakes a small feathered mask at the original pupils. The linear 1024 mask had 102 texels above a quarter intensity before mip generation. HDR emission uses ice-blue proportions and supports the scene’s existing bloom if enabled. A property block raises intensity briefly on the reveal and returns it to the base value without a material instance. The effect uses no extra realtime light. In the controlled 660 × 780 image comparison, all 1,318 pixels whose blue channel increased by more than 20 display levels were inside the eye area.

## 7. Animation roles

Both Humanoid Avatars share the existing Crane controller and clip assets.

| Role | Motion or owner |
| --- | --- |
| Patrol and protective idle | `Idle` in Locomotion |
| Protective walk and normal patrol walk | `Horror Walk` in Locomotion |
| Threat idle, walk and run | `Horror Idle`, `Horror Walk`, `Horror Run` in Threat |
| Generic fast locomotion | `Run` in Locomotion |
| Search | `Search` |
| Stagger and catch | Existing `Light Hit`, `Heavy Hit`, and `Catch` cues |
| Turning | NavMeshAgent rotation in play, existing `Turn Preview` in the controller |
| Collapse | Existing `Collapse Preview` in the controller |
| Shoreline farewell | `Farewell Kneel`, with world movement and sinking owned by ShorelineEnding |
| Transformation | Local still beat, mist, model switch, and eye flare |

## 8. Dual-form architecture

The existing gameplay actor holds the normal visual, the inactive boss visual, and the original placeholder. One CraneAnimation component drives whichever Animator is visible. It transfers the current state or the active transition destination’s animation time and speed when switching. The same actor holds the AI, navigation, collider, audio, and protective and shoreline bindings. The boss LODGroup selects one mesh per camera. The inactive form is deactivated.

## 9. Transformation

CraneForms accepts reversible development requests. The default effect emits 15 non-shadowing mist particles, holds stationary presentation when an action cue is absent, and switches after 0.36 s. A 0.65 s HDR eye flare follows. Hit, catch and farewell cues retain priority. Movement and damage stay with their existing owners. An invalid alternate rig leaves the normal form available. A restored checkpoint settles directly on its committed form and clears any pending effect.

## 10. Campaign placement

Act 1 has no hostile Crane encounter. Act 2 uses normal Crane. The proposed live cue is the existing `A3-B04` darkness beat. The shared campaign reveal setting ships disabled. If approved later, the same setting allows the boss to carry forward through the Act 4 family-photo revelation and Act 5 intervention and farewell. Act 3’s existing stable checkpoint precedes `A3-B04`, so a retry there requires the beat again. Later act-entry snapshots can carry the completed reveal.

## 11. Prefabs and scene builders

`ThomasCraneBossVisual.prefab` contains the Humanoid model, the shared controller and two LODs. `ThomasCraneTransformationMist.prefab` contains the effect. The existing `ThomasCrane.prefab` and the existing Act 2–5 Stalker roots receive both references and the shared settings asset. The Act 2 builder’s existing ThomasCraneBinding call supplies the dual-form references to descendant acts.

## 12. Performance

The LODs target 17.5k and 8.8k triangles. The two forms share animation assets, and only the selected form updates. The distant boss LOD disables shadow casting. Frame time, FPS and memory were outside this run’s measured scope.

## 13. Regression results

- Unity compiled the delivered scripts with zero C# errors. Scene inspection found one dual-form actor with one agent and collider in each Act 2–5 scene. Act 1’s source root is dormant. Both Avatars, the default normal slot, the shared material and the Shallows and Boatman references resolved in delivered scenes.
- Play Mode verified the default-off story cue, the opt-in `A3-B04` cue, both directions of switching, the mist burst, and fallback when the alternate Animator controller was unavailable. The tested checkpoint snapshots restored either form directly and discarded the pending effect.
- The same Act 3 NavMeshAgent retained its destination and continued moving through a switch. Idle, walking, running and moving foot poses played on the existing speed blend. The live actor accepted light and heavy staggers and the catch cue. Reversing the form during a heavy stagger retained its animation and timed recovery.
- The Act 4 scene-entry snapshot carried the enabled Act 3 reveal into the next scene. Saving and loading `A4-B05` restored the boss visual with protective, non-lethal behavior and cleared old catch and hit cues.
- Act 5 exercised protective lure navigation with the boss visual, dawn releasing navigation, the scene-triggered farewell, a reverse switch during the kneel, and authored sinking. All fourteen Shallows retired at dawn. The same test boarded the existing production ferry with Boatman, verified travel, and completed the ledger ending.
- The existing Act 2 Play Mode regression passed footprint input, normal Crane spawning, investigation, stagger, and post-knock hiding.
- Full campaign regeneration recreated the normal and boss bindings in Acts 2–5 and preserved the Boatman and Shallows references. Scripted campaign verification passed all 34 beats, 29 objectives, six transition checks, Death and Retry, and the ending and epilogue. Save hardening passed and the Movement and AI suite passed all 51 checks.

## 14. Screenshots

The controlled Unity URP captures show the [normal form](docs/reference-previews/thomas-crane-boss/normal-idle.png), [boss idle](docs/reference-previews/thomas-crane-boss/boss-idle.png), [walk](docs/reference-previews/thomas-crane-boss/boss-walk.png), [run](docs/reference-previews/thomas-crane-boss/boss-run.png), [catch](docs/reference-previews/thomas-crane-boss/boss-catch.png), [heavy stagger](docs/reference-previews/thomas-crane-boss/boss-stagger.png), and [farewell](docs/reference-previews/thomas-crane-boss/boss-farewell.png). The dark close-up was captured with [emission enabled](docs/reference-previews/thomas-crane-boss/boss-eyes.png) and [the same material with emission disabled](docs/reference-previews/thomas-crane-boss/boss-eyes-off.png).

## 15. Remaining visual problems

The longest coat panels still fold against the upper legs and stretch in the hardest run and farewell samples. The high collar and the adjacent hair shift at the most extreme neck angle. The fingers read as a grasp in the sampled poses. The rig uses the existing locomotion foot IK and is grounded at rest. The studio captures have no floor plane, so foot and terrain intersections across the full animation set remain unverified.

## 16. Failed or blocked tasks

The initial scene test counted Act 1’s dormant source root as an encounter and was corrected to inspect active actors. Early prefab reruns exposed unstable nested visual names, and the first Play Mode material test found URP clearing the emission keyword. The final prefab generation names the slots explicitly and sets the URP emissive material flag. The first retargeted render also exposed stretched facial weights. One repeat exposed stale Animator state bookkeeping after an interrupted switch. The adapter now records the carried state while preserving a newly accepted cue. The initial checkpoint fixture staged its Act 4 entry after the scene loaded and therefore missed the actual checkpoint commit. The repeat used the campaign’s entry-before-load order. The final export pins the face to the Head bone and blends the collar separately.

## 17. Manual verification

1. Open Unity 6000.6.6f1 and enter Play Mode in Act 3. On the existing Stalker, use CraneForms’ **Preview Boss Form** and **Preview Normal Form** context commands.
2. Repeat while he walks. In the Inspector, confirm the same NavMeshAgent retains its destination and only the selected visual is active.
3. In a test copy, use the shared **Crane Form Settings** asset to enable the existing `A3-B04` hook. Retry before the reveal and continue through the next act to check the checkpoint policy.
4. In Act 5, test the boss-form preview during protective movement and the shoreline farewell.
5. To rebuild the source and art, run Blender with `--background --factory-startup --python-exit-code 1 --python tools/crane-boss/build.py`, then select **TheLightHouse → Characters → Reimport Thomas Crane Boss** in Unity.

## 18. Change summary

Adds boss art, two LODs, the eye mask, the Blender project and generator, the two visual prefabs, and the shared form settings. Extends the existing animation adapter and binding, adds the visual switch, and reads the existing checkpoint snapshot for restore. Adds a presentation event contract and patches the existing Crane actor references in Acts 2–5.
