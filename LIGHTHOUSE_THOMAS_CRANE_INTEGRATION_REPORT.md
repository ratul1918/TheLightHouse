# Thomas Crane production character integration

The production Thomas Crane rig is bound to the existing Stalker actors in Acts 2–5. The Act 2 footprint interaction still controls his first appearance. The original gameplay roots, navigation settings, scene references, story and audio owners remain in place.

## 1. Imported asset inventory

The supplied files were under `Assets/Characters/ThomasCrane_Stalker/`. The integration moved the character to `Assets/_Project/Art/Characters/ThomasCrane_Stalker/`. The project now contains one skinned FBX, eleven animation-only FBXs, one extracted color texture, one shared Lit material and one Animator Controller. The table in section 6 lists every take.

## 2. Geometry and performance

| Measured item | Result |
|---|---:|
| Imported triangles after triangulation | 14,281 |
| Imported mesh vertices | 15,255 |
| Skinned meshes and submeshes | 1 each |
| Material slots and assigned shared materials | 1 each |
| Neutral visual height | 1.90 m |
| Existing gameplay agent height and radius | 2.00 m and 0.50 m |

Unity computed the height from the unscaled baked mesh and grounded the neutral pose by aligning the lowest vertex to the actor origin. The Visual child uses a uniform scale of approximately 2.039 and a vertical offset of approximately 0.013 m. Shots from the actor's forward side show Crane facing Unity +Z. The visual fits the height budget without changing proportions or editing the source mesh.

The mesh meets the 8,000–15,000 triangle target. The Animator uses **Cull Update Transforms**, the skinned mesh has offscreen updates disabled, and all scene instances share the rig, controller, clips and material. No frame-rate or GPU memory benchmark was run. Validation used Unity 6000.6.6f1 on an Apple M3.

## 3. Humanoid Avatar and import settings

The with-skin `Models/Idle.fbx` creates the shared Avatar. Unity verified it as valid and humanoid, including foot/toe bones and all 30 finger joints. All eleven animation-only FBXs use **Copy From Other Avatar** and resolve to that same Avatar. Their imported clips report humanoid motion. Unity reported no Avatar copy or skeletal compatibility errors during import.

Animations stay enabled. Imported colliders, cameras, lights, visibility tracks and blend shapes are disabled. Mesh compression is off and Read/Write is disabled. Bone transforms remain available for retargeting and inspection.

## 4. Texture and material

`Crane Coat and Skin.mat` uses **Universal Render Pipeline/Lit** and one shared sRGB Base Map. The supplied FBX embeds a single 4096×4096 Tripo RGB PNG, which was extracted byte-for-byte and remapped as the material's color texture. Unity imported it at **1024×1024**, DXT1 with 11 mip levels on the Mac editor target. The original FBX still contains the source pixels.

There were no separate Tripo normal, metallic, roughness or ambient occlusion maps in the input. The material uses scalar metallic 0 and smoothness 0.25. Unity render checks showed the textured coat, skin, cap, beard and boots.

## 5. Prefab hierarchy and fallback

```text
ThomasCrane
  StalkerAI, CraneHerding, NavMeshAgent, AudioSource, CapsuleCollider, CraneAnimation
  Placeholder Cube (fallback)
  Visual (nested ThomasCraneVisual prefab)
    Idle (nested Mixamo model)
      Animator
      SkinnedMeshRenderer and humanoid skeleton
```

The placed campaign actors reuse the Visual prefab and retain their scene-specific components and references. The shipped scenes previously had a collider-free placeholder. The actor now has one trigger capsule on the existing Stalker layer for axe queries. Axe hits still respect solid obstructions. Doors, player clearance and world occlusion continue to ignore the actor as a physical obstruction. The adapter activates the placeholder if the production rig, controller, Avatar or skinned mesh fails validation.

## 6. Animator and clip mapping

The Animator has one float parameter, `Speed`, driven by measured planar NavMesh velocity. The neutral and threat blend trees use 0, 1.6 and 3.5 m/s thresholds. Both use the supplied continuous walking loop. Protective movement selects the neutral tree. The agent's authored speed stays intact, so faster patrol sections can blend toward a run. The catwalk take is a start transition and serves as a preview rather than a walking cycle.

| FBX | Imported motion | Duration | Use |
|---|---|---:|---|
| `Models/Idle.fbx` | Idle | 4.000 s | Neutral and protective idle loop |
| `Catwalk Idle To Walk Forward.fbx` | Walk Start | 1.333 s | One-shot preview |
| `Looking Around.fbx` | Search | 6.467 s | Stationary hostile search loop |
| `Running.fbx` | Run | 0.700 s | Neutral and protective fast movement loop |
| `Zombie Idle.fbx` | Horror Idle | 4.000 s | Threat idle loop |
| `Zombie Walk.fbx` | Horror Walk | 4.033 s | Shared walk loop |
| `Zombie Run.fbx` | Horror Run | 0.800 s | Fast hostile pursuit loop |
| `Zombie Reaction Hit-2.fbx` | Light Hit | 2.000 s | Shorter, mostly stationary recoil |
| `Zombie Reaction Hit.fbx` | Heavy Hit | 2.167 s | Stronger stepping recoil, played in place |
| `Zombie Attack.fbx` | Catch | 2.633 s | Accelerated one-shot timed to the existing catch fade |
| `Zombie Turn.fbx` | Turn | 3.000 s | One-shot preview. The AI and agent own live turning. |
| `Zombie Dying.fbx` | Collapse and Farewell Kneel | 3.333 s and 0.833 s | Full collapse preview. Frames 10–35 supply the slowed kneeling motion for the authored sinking. |

Apply Root Motion is disabled. Travelling clips extract their horizontal trajectory so the Animator can discard it, and the NavMeshAgent controls movement. Hit reactions and catch are non-looping and release back to locomotion when the authoritative AI recovers. The shoreline sequence still moves and hides the actor and commits the farewell beat. [Unity root motion manual](https://docs.unity3d.com/Manual/RootMotion.html)

## 7. Campaign integration

| Act | Presentation |
|---|---|
| 1 | The existing Stalker root stays inactive. |
| 2 | Footprint inspection activates the rig at the existing NavMesh spawn. Patrol, investigation, search, pursuit, stagger and catch read from the existing AI. |
| 3 | The same actor uses the storm stair, crank and navigation paths. |
| 4 | The family-photo reveal and restored reveal flag select protective presentation. Close contact uses the existing non-lethal pause. |
| 5 | The existing finale AI runs protective lures. Dawn releases the root to doorway and shoreline staging. The last line, authored sinking and boat handoff retain their gameplay owners. |

Footsteps, breathing, humming and dialogue still come from the existing audio owners. Clips introduce no sound or gameplay Animation Events.

## 8. Scripts and builders

The character design guide, story beat contract and Phase 1B report informed the binding. No Phase 2 report or existing character animation adapter was present.

- `CraneAnimation.cs` binds live state, speed and cues to the Animator and controls fallback visibility.
- `StalkerAI.cs`, `GameEvents.cs` and `ShorelineEnding.cs` publish actor-scoped presentation cues from accepted hits, catch and farewell.
- `AxeCombat.cs` tests the dedicated Stalker hit volume and rejects hits behind solid obstructions.
- `ThomasCraneAssets.cs` configures the production imports and creates the shared material, controller and prefabs through **TheLightHouse → Characters → Reimport Thomas Crane**.
- `ThomasCraneBinding.cs` and `BuildAct2Scene.cs` bind the authored roots. The Act 3–5 builders inherit that step through their existing calls. Act 1 has no production binding.
- `docs/events.md` records the presentation cue and collision contracts.

## 9. Validation results

| Check | Result |
|---|---|
| Unity compilation and import | Zero C# errors in the completed integration compile. The Avatar, all twelve source takes, material and 1024 texture resolved. |
| Campaign regression | 34/34 canonical beats, 29 objectives and six scripted transition checks passed. |
| Movement and AI regression | 51/51 checks passed. |
| Interior route suite | 25/25 editor checks passed, including headroom, standing capsule walkthroughs and baked paths into story rooms. |
| Live Act 3 doorway and stairs | Crane passed the courtyard-to-foyer route and climbed the tower to 26.52 m. The live agent returned a partial route to the 30.96 m lantern room with identical path endpoints in production and placeholder configurations. |
| Local save resilience | Existing save hardening suite passed. |
| Act 2 Play Mode | Footprint input activated exactly one production rig on the NavMesh. Investigation, stagger and post-knock hiding passed. |
| Live locomotion and combat | Idle, walking, running, animated foot movement, the axe sphere cast, both stagger recoveries and accepted catch played in Act 3. A solid obstruction prevented the axe hit. |
| Visual fallback | Clearing the Animator Controller on a fixture actor activated only the placeholder. |
| Act 4 reveal and checkpoint | Protective contact stayed non-lethal. Campaign Retry reloaded the saved reveal with no stale catch or stagger animation. |
| Act 5 Play Mode | The agent walked a protective lure route before B03. The staged dawn released navigation, and the live shoreline trigger played the kneel during the sinking and committed B05. |
| Scene regeneration | The full campaign builder completed in an isolated copy. Act 1 remained gated and Acts 2–5 contained a single valid production rig with the fallback hidden. Campaign, movement and route checks passed again. |

The Play Mode fixtures used staged inputs and story signals. They ran through live components and scene loads. Unity logged an editor Quick Search indexing exception and used the existing offline network fallback during the runtime tests. Detailed logs are in the isolated QA project's [evidence directory](../LightHouse-crane-qa.JdL1jH/evidence).

## 10. Screenshots

Unity rendered the production prefab under controlled lighting.

| Neutral idle | Farewell excerpt |
|---|---|
| ![Crane in the neutral idle](docs/reference-previews/thomas-crane/idle.png) | ![Crane in the start of the farewell pose](docs/reference-previews/thomas-crane/farewell.png) |

## 11. Remaining visual and animation work

The supplied skin weights stretch the lower coat and can bring the hem into the legs on wide strides and the farewell kneel. Some walking poses show boot or toe intersection with a flat floor. Finger articulation is mapped and rendered, with visible stiffness at some extremes. A manual skin-weight and ground-contact pass is needed before treating those close-ups as final. The clips use the supplied retargeted body motion and authored scene movement. The render probes and routed checks provide partial coverage of deformation in tight stair and doorway shots. The existing upper-landing NavMesh gap leaves the final Act 3 approach to the lantern room unverified for continuous stalker pursuit.

The campaign scenes do not equip a player axe by default. The combat fixture attached the existing axe component and tested its own hit query against Crane's capsule.

## 12. Manual verification

1. Start Act 1 via the menu. Walk the arrival route and verify Crane never appears.
2. In Act 2, follow the shanty and inspect the final footprint with the interact input. Watch Crane patrol, follow noise and search as his movement slows.
3. In Act 3, test crank noise and stair pursuit from the lantern room. Observe the coat near door jambs and stair turns. For combat in a Play Mode fixture, temporarily add an AudioSource and the existing AxeCombat component to the player, then tap and hold/release primary attack separately. Verify both stagger motions recover and let hostile Crane catch Daniel once.
4. Complete the family photo in Act 4. Verify close contact stays non-lethal. Retry from the reveal checkpoint and check that Crane resumes protective presentation.
5. In Act 5, hold the light through the lure and dawn. Walk to the shoreline and verify the line and sinking, then board the morning boat.
6. In a disposable copy, run the full campaign scene builder. Compare the Stalker roots in Acts 1–5 and confirm one visible skin in Acts 2–5 when active.

## 13. Git diff scope

The changes add the Crane art/import metadata, controller, two character prefabs, runtime presentation component and editor authoring helpers. They also update the existing event publishers and axe hit query, the common Act 2 builder, and the Stalker bindings in the serialized Act 2–5 scenes. Each scene delta is limited to the actor layer, capsule, presentation binding, nested visual and fallback visibility. The campaign beat assets and baked navigation assets were preserved. No standalone build, push or merge was performed.

## 14. Readiness for the next character

The Humanoid import, shared material, visual prefab and measured-velocity animation approach can be reused. Crane's cues and story binding are specific to his existing AI. The next character can reuse the visual setup while Crane's coat weighting and foot contact receive a dedicated art pass.
