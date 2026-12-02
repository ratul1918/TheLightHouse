# Boatman character production and integration

The existing ferry actor in Acts 1 and 5 uses the production Boatman rig and handheld lantern. The original gameplay component still owns the warnings, player control, boarding and ferry movement. The original procedural figure is available as a visual fallback.

## Source and deliverables

| Deliverable | Location |
|---|---|
| Original Tripo FBX | `Assets/_Project/Art/Characters/Boatman/Models/Boatman_Base.fbx` |
| Rigged Unity model | `Assets/_Project/Art/Characters/Boatman/Models/Boatman_Rigged.fbx` |
| Editable Blender source | `tools/boatman/Boatman.blend` |
| Blender automation | `tools/boatman/build.py` and `tools/boatman/preview.py` |
| Captured source texture | `Assets/_Project/Art/Characters/Boatman/Textures/Boatman_Tripo_BaseColor.png` |
| Independent lantern | `Assets/_Project/Art/Characters/Boatman/Props/Boatman_Lantern.fbx` |
| Animations and Animator Controller | `Assets/_Project/Art/Characters/Boatman/Animations/` |
| Production prefab | `Assets/_Project/Prefabs/Characters/Boatman.prefab` |
| Campaign bindings | `Assets/_Project/Scenes/Act1.unity` and `Act5.unity` |

The source FBX is preserved. The Blender working file is outside Unity's asset import tree and contains the packed texture, armature, rigid lantern prop and ten editable actions. The reviewed Thomas Crane assets, animation adapter and integration report informed the production setup. All Boatman motion was authored locally in Blender with keyframes and two-bone limb solves.

## Geometry, rig and deformation

| Measured item | Result |
|---|---:|
| Original model vertices | 5,301 |
| Original triangulated faces | 9,764 |
| Production skin | 4,235 Blender vertices, 9,368 Unity imported vertices and 7,783 triangles |
| Independent lantern | 1,085 Blender vertices and 1,995 triangles |
| Total runtime triangles | 9,778 for the skinned body and rigid lantern |
| Bones | 23 total, including root and lantern socket |
| Skin influences | Up to 3 normalized weights per vertex |
| Unweighted production vertices | 0 |

The rig includes pelvis, spine, chest, neck, head, clavicles, arms, hands, legs, feet and toes. The source is asymmetric with one hand on the lantern and the other partly fused to the coat. Blender split the detachable lantern islands by connectivity and transferred their original UVs. Scripted region weights assigned the legs, coat, shoulders and hands to the fitted skeleton. A cut to the derived mesh released 41 cuff-to-coat bridge polygons identified in the gesture pose. The polish pass rebuilt the split with five UV-mapped caps and 20 inward lining panels, covering all 81 edges exposed by the cut. The hand grip is authored as a rigid hand pose with wrist articulation.

The Blender pipeline targets a 1.75 m standing character from the original source bounds. The T-pose used for Humanoid import and the animated standing pose have different bounds after the stance correction. Unity measured a 1.91 m bind-pose height and the sampled standing pose reached about 1.81 m above the deck. The sampled seated hips were about 0.48 m above the deck.

## Unity animation inventory

All animation FBXs are armature-only and use the Avatar imported from `Boatman_Rigged.fbx`. The separate skeleton exports retain the same hierarchy. The two walking cycles are authored in place. Apply Root Motion is off.

| Animator state and FBX suffix | Unity duration | Loop | Campaign use |
|---|---:|:---:|---|
| Idle | 5.00 s | Yes | Standing idle available in the controller |
| Walk | 2.50 s | Yes | In-place walk available in the controller |
| LookAround | 5.00 s | No | Standing look available in the controller |
| Talking | 3.75 s | Yes | Standing talk available in the controller |
| Pointing | 3.25 s | No | Seated warning gesture in Act 1 |
| SittingIdle | 5.00 s | Yes | Default seated pose and travel |
| SittingTalking | 3.75 s | Yes | Arrival and departure dialogue |
| LanternHold | 5.00 s | Yes | Standing lantern pose available in the controller |
| LanternWalk | 3.00 s | Yes | In-place lantern walk available in the controller |
| Waving | 3.00 s | No | Dusk departure cue in Act 1 |

The Animator uses culling for offscreen bone updates and takes actor-scoped presentation cues from the existing dialogue flow. Gesture states exit to seated idle. The scene's ferry script moves the rig and the original NPC with the boat. The ten actions are procedural animation.

## Materials, lantern and performance

The two embedded source image entries were byte-identical. The pipeline keeps one authored 4096×4096 color texture and imports it as 1024×1024 DXT1 with mipmaps on the Mac editor target. Three shared URP/Lit materials use that texture for the body, lantern cage and emissive amber globe. The source package contains no distinct normal, metallic, roughness or AO textures. Cage metallic and material smoothness use scalar settings.

The prop's handle origin is bound to the right-hand `LanternSocket` bone. The prop has no skin weights. The socket carries the original cage and globe, plus a warm point light with a 2.5 m range and no realtime shadows. The existing `FlickerLight` component drives configurable, low-amplitude Perlin variation. The ferry's original mounted lantern remains a separate scene fixture.

The runtime uses one skinned mesh, one shared texture, culled animator transform updates, unskinned lantern geometry and reuse of the clip assets across scenes. Tests ran on an Apple M3. No frame-time or memory benchmark was taken.

## Scene binding and modified scripts

- `Boatman.cs` emits visual cues during its existing coroutine. Story signals, voice lines, subtitle timing, player locks and ferry motion stay under the same owners.
- `BoatmanPresentation.cs` validates the production visual, restores the fallback if needed and maps the Boatman cues to animation states.
- `GameEvents.cs` and `docs/events.md` define the actor-scoped presentation contract.
- `BoatmanAssets.cs` configures imports, materials, controller and prefab. Running **TheLightHouse → Characters → Reimport Boatman** refreshes the generated Unity bindings.
- `ArrivalFerryBuilder.cs` binds the shared prefab in the full campaign builder. The procedural figure still hosts the original speaker and its references.
- The Act 1 and Act 5 scene edits add the prefab and binding, and disable the procedural figure's visible renderers while the production visual is active.

## Validation

| Check | Result |
|---|---|
| Blender import, rig and exports | Blender 5.2.2 exported the skinned model, rigid lantern and all ten FBXs. Every production vertex retained an armature influence. |
| Unity compile and import | Zero C# compilation errors in the completed asset run. The shared Avatar was valid and humanoid. Unity sampled all ten clips, including standing walk and seated motion. |
| Lantern and seating | The prop stayed attached to the right-hand socket. Unity measured an approximately 0.38 m upright lantern. The Act 1 Play Mode fixture observed hand movement and light intensity variation. |
| Act 1 Play Mode | The warning played the pointing clip. The dock released the player's controls, the wave was requested and the dock checkpoint committed. Campaign Retry restored Boatman and skipped the arrival dialogue. |
| Act 5 Play Mode | After the staged shoreline beat, the existing interaction played the morning dialogue, boarded the player, carried both actors with the boat and opened the ledger. Closing the ledger emitted the ending event. |
| Visual fallback | A Play Mode fixture cleared the production controller. The procedural figure appeared and the production instance was hidden. |
| Scene regeneration | The full campaign builder recreated production Boatman in Acts 1 and 5 and valid Crane rigs in Acts 2–5. |
| Campaign, movement and save regressions | 34/34 canonical beats, 29 objectives and six scripted transitions. Movement and AI passed 51/51 checks. The save hardening suite passed. The regenerated Act 2 Play Mode regression passed for Crane spawning, investigation, stagger and post-knock hiding. |

The isolated QA project contains the Unity import, pose sampling, Play Mode and regeneration logs. [Evidence directory](../Boatman-QA.H5Gn8c/evidence)

## Screenshots

Unity rendered the production prefab under controlled lighting. The seated frame includes a bench reference.

| Lantern hold | Seated idle |
|---|---|
| ![Boatman holding the lit lantern](docs/reference-previews/boatman/lantern-hold.png) | ![Boatman seated with the lantern](docs/reference-previews/boatman/seated.png) |

[In-place walk sample](docs/reference-previews/boatman/walk.png)

## Cuff, bench and boot polish

The Blender source now includes the `FerrySeat` coat shape. It folds the lower cloth away from the authored bench volume for the four seated actions. Both campaign placements inherit the shape at full weight from the shared prefab. The Blender actions drive it automatically. Set the shape weight to zero to preview standing Unity clips on the seated prefab.

The re-keyed clips use a flat plant and a separate swing arc. An automated Blender check samples every frame of all ten actions against the deck plane and the bench volume. It found no coat triangles intersecting the bench across the seated clips. Planted soles measured 0.4–1.4 mm above the modeled deck. Use `tools/boatman/check_fit.py` to repeat the check.

Unity Play Mode evaluated five poses against each scene's authored bench and deck. The corrected coat had zero intersecting triangles in those samples. The same poses produced 65–67 intersections with the shape disabled. Boot soles measured 0.2–0.9 mm above the deck. The fixture covered the warning, pointing and dock Retry in Act 1, plus waiting and departure dialogue in Act 5. The existing ferry, checkpoint and ledger flows passed. The shared prefab supplies the corrections to both scenes and their serialized files retained the same checksums.

## Remaining work

The Tripo source has shallow, partly fused finger geometry. The hand grip keeps wrist articulation. The source still shows an angular upper-sleeve fold in close-up. Individual finger movement and lip articulation remain outside the implemented rig. The fixture covered staged gameplay sequences. A continuous player-driven campaign remains unverified.

## Manual verification

1. Open the existing Main Menu and start a fresh campaign. Let the first Boatman warning finish and watch the seated gesture during the second warning. At the dock, verify player controls return and the ferry carries Boatman and his lantern away.
2. Retry or Continue from the dock checkpoint. Confirm the first warnings do not replay, the actor remains bound and the ferry departs.
3. In Act 5, complete the shoreline farewell and board through the existing morning-boat interaction. Confirm the player and seated Boatman travel with the vessel. Close the ledger and check the ending.
4. In the Boatman prefab, sample the stand, walk and seated actions. Inspect feet, coat hem, finger silhouette and the right-hand prop. Clear the controller temporarily in an isolated test scene to verify fallback visibility.
5. Run the full scene builder in a disposable copy. Validate the Boatman in Acts 1 and 5 and Thomas Crane in Acts 2–5.

Run the Blender automation from the repository root with the installed Blender executable.

```sh
/Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup --python tools/boatman/build.py
/Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup --python tools/boatman/preview.py -- /tmp/boatman-previews
/Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup --python-exit-code 1 --python tools/boatman/check_fit.py
```

The implementation adds the local character assets and bindings. The canonical beat assets, Thomas Crane assets and backend code were preserved. No standalone build, push or merge was performed.
