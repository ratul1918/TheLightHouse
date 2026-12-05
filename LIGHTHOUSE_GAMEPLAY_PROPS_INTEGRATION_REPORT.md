# The LightHouse gameplay props integration

Working-tree production pass, 2026-12-02. The original mesh and original atlas remain available alongside editable and optimized derivatives.

## Source inspection and exports

The combined FBX is at [the existing Characters/Props path](Assets/_Project/Art/Characters/Props/Combined/Models/Lighthouse_Props_Collection.fbx). SHA-256 is `e9fdc4c49b6ea2060377702e267913d6810a4a8d99f3543c1de0cd75d040ac50`. Blender imported one mesh with 27,527 vertices, 28,516 polygons, 50,893 triangles, 321 connected islands, one UV layer and one material. The downloaded FBX matched the source byte for byte. Its [4096² base color atlas](tools/lighthouse-props/Textures/Lighthouse_Props_Collection_basecolor.jpg) was recovered in the previous pass. No separate normal, roughness, metallic or AO files were present.

[Separation](tools/lighthouse-props/build.py) groups connected islands by prop and explicitly assigns near-neighbor door hardware and crank grips. [Production export](tools/lighthouse-props/production.py) fits the six assemblies to meter scale. It keeps source UVs for retained surfaces, reduces dense regions and caps selected open control backs. The original derivatives and [source-separation blend](tools/lighthouse-props/LighthouseProps.blend) retain all source geometry. The [editable production blend](tools/lighthouse-props/GameplayPropsProduction.blend) contains the scaled assemblies, reconstructed instrument faces/pointers and packed runtime textures. [Local texture script](tools/lighthouse-props/labels.py) produces one resized color atlas and one shared label atlas.

| FBX | Blender vertices | Triangles | Import dimensions, width × depth × height | Preparation |
| --- | ---: | ---: | --- | --- |
| [Fire axe](Assets/_Project/Art/Props/FireAxe/Models/FireAxe.fbx) | 903 | 1,750 | 0.360 × 0.241 × 0.601 m | Original iron head, shortened haft with rope wrap, primary and support grips centred on the wood, blade reference |
| [Maritime radio](Assets/_Project/Art/Props/MaritimeRadio/Models/MaritimeRadio.fbx) | 1,607 | 2,833 | 0.450 × 0.305 × 0.212 m | Independently modeled tuning and volume knobs, power and band controls. Replacement shortwave scale and moving red pointer |
| [Fuel jerrycan](Assets/_Project/Art/Props/FuelJerrycan/Models/FuelJerrycan.fbx) | 732 | 1,377 | 0.412 × 0.201 × 0.470 m | Cap, source neck, separate carry/support/pour anchors and legible stencil plates |
| [Fresnel beacon](Assets/_Project/Art/Props/FresnelBeacon/Models/FresnelBeacon.fbx) | 5,457 | 9,393 | 1.165 × 1.020 × 1.800 m | Fixed base, rotor, shaft, opaque glass, lamp source locator and valve. Lens and original cage details partially share source islands |
| [Emergency dynamo](Assets/_Project/Art/Props/EmergencyDynamo/Models/EmergencyDynamo.fbx) | 3,104 | 5,611 | 0.902 × 0.895 × 0.991 m | Shaft, crank arm and grip assembly with two moving anchors. Replaced painted gauge needle with pivoted geometry |
| [Fuse box](Assets/_Project/Art/Props/FuseBox/Models/FuseBox.fbx) | 2,129 | 3,726 | 0.494 × 0.296 × 0.500 m | Fixed housing, hinged door and grips, three separate fuses, switches, pilot lens and A/B/C circuit labels |

## Materials and prefabs

The production model files live under `Assets/_Project/Art/Props/<Prop>/Models/`. [Shared materials](Assets/_Project/Art/Props/Shared/Materials) use URP Lit. The same 2048² sRGB color atlas supplies all six props. A 1024² alpha-tested map supplies replacement instruments and labels with no transparent sorting layer. Glass uses opaque shading and shader emission. The indicator can emit through a property block with no Light component. Metallic and smoothness are material values drawn from the available color art. No prop has an Animator or realtime light of its own. The existing beacon chamber light is controlled by the visual adapter.

[Prefabs](Assets/_Project/Prefabs/Props) contain the imported FBX hierarchy with separate movable children and the presentation component. Axe and fuel additionally have rectangular pickup prefabs containing the existing Pickup/FuelCan owner and a simple box collider. The axe held visual contains no collider. Existing scene interactable roots retain their authored colliders. Scene instances add the runtime links and preserve their original owner components. The source projection, hand-pose tests and live Unity fixture findings are recorded below.

| Prefab | Moving controls and hand anchors | Runtime ownership and readiness |
| --- | --- | --- |
| FireAxe / FireAxePickup | `MainGrip`, `SupportGrip`, `BladeQueryReference` | Optional Act 2 pickup, saved under the existing inventory flag. Press 2 to equip or stow, mouse for existing attack/block, G for existing shove. Hit queries remain camera-owned. The blade reference is available for visual fit checks. |
| MaritimeRadio | Tuning knob, volume knob, power switch, band selector, dial pointer, tuning/volume grip | Existing Act 1 dialogue and Act 4 tuning. The physical pointer and tuning knob read one tracker frequency. Volume/band and non-tuning interaction motion are prepared for a dedicated puzzle. |
| FuelJerrycan / FuelJerrycanPickup | Cap, neck, carry grip, carry support grip and pour anchor | Existing `FuelCan`, `Inventory` and `LanternInteract` authorize transfer. Pickup cue uses the new anchor. Animated carry and pouring are prepared at mesh/anchor level. |
| FresnelBeacon | Rotor holds shaft, cage/glass and lamp locator. Valve has its own grip | Existing lamp state controls visible power and chamber light. Charge/rotation feedback is presentation. Dawn suppresses the chamber presentation, and the canonical Drowned and objective logic remains with existing owners. |
| EmergencyDynamo | Shaft holds arm, grip and two moving hand anchors. Independent gauge pointer | Reads crank angle and lamp charge. Daniel's viewmodel aims both forearms toward the moving anchors during a hold. Existing CrankStation owns stamina, charge and noise. |
| FuseBox | HingedDoor, FuseA/B/C, SwitchA/B/C, WarningIndicator and individual grip locators | Art and resettable mechanical controls only. Existing story conditions stay intact. No new Inventory items, puzzle gates or fuse consumption. |

## Campaign and mini-game preparation

- Act 1 uses the production radio at the existing radio, jerrycan on the existing fuel pickup, the Fresnel on the existing Lamp and a fuse box on mounting rails beside the existing knife switch. Marta, the dusk deadline and lamp ignition retain their scripted order.
- Act 2 uses the production art on the original fuel roots with its visual base placed on the local floor. The optional axe pickup is near the existing reserve fuel. The Act 2 save system already restores the collected-item flag and inventory. Equip presentation starts holstered. There is no combat beat or new damage behavior.
- Act 3 uses the production emergency dynamo and Fresnel, retaining the independent flooded diesel generator.
- Act 4 reuses the radio and its tracker plus the inherited equipment fixtures. The tuning event and hidden recorder stay in their established sequence.
- Act 5 uses the same dynamo and lamp presentation. Dawn, retreat and farewell continue through their existing owners.

The [scene pass](Assets/_Project/Scripts/Editor/GameplayPropScenePass.cs) runs from the full scene builder. It installs visuals on existing roots, preserves original colliders and removes only corresponding placeholder rendering when a production prefab is available. Original standalone fallback art and batched source meshes remain in the project. Radio volume/band logic, a fuel-pour animation, physical fuse rules, rhythm inputs and a dedicated beacon valve interaction remain future work.

## Remaining asset audit

| Asset | Readiness | Remaining local work |
| --- | --- | --- |
| Pocket flashlight | Production-integrated | Keep existing torch, camera and switch assets. |
| Main diesel generator | Existing functional fixture, visual improvement | Retain failure/restart behavior. Model distinct cabinet/lever locally if close-up warrants it. |
| Combination padlock | Proposed interaction, no approved puzzle asset | Model lock body, wheels and hasp in Blender after requirements are set. |
| Metal keys | Existing primitive/key logic, visual improvement | Create worn key and keyway with hand anchors in Blender. |
| Reel-to-reel machine | Existing authored prop, reels and recording owner | Refine local play/stop hardware only as needed. |
| Keeper's ledger and family photo | Narrative-ready | Preserve legibility and existing dual evidence sequence. |
| Keeper's diary and logbook pages | Narrative-ready text and reader | Audit dedicated close-up diary art before adding any. |
| Boatman's lantern | Production-integrated | Preserve current rig attachment and lamp. |
| Replacement fuses | Three mechanical fuse meshes available | Reuse or clean the current meshes. Inventory and replacement rules are future puzzle work. |

## Retest procedure

1. In a disposable project with its own product name, run **TheLightHouse → Art → Build Gameplay Prop Prefabs**, then **TheLightHouse → Art → Apply Gameplay Props To Campaign**. The normal campaign builder applies the scene pass after its world-repair stage. Keep existing save directories out of QA.
2. Run **TheLightHouse → QA → Validate Gameplay Props** for hierarchy, motion, canonical beats and save hardening. Use **TheLightHouse → QA → Gameplay Props Play Mode** on a fresh isolated save for the staged Act 2 and Act 3 checks.
3. In direct Act 2, obtain and equip the axe, verify holster and torch controls and exercise Retry. In Act 3, hold E at the dynamo while watching the gauge, the grip and the beam through a blackout. In Act 4, tune with Q/T or wheel while observing the dial and listening for static. In Act 5, verify dawn and the ferry sequence.
4. Confirm grip/sleeve comfort at the closest usable pose and check the door, cap, individual fuse motions and switches in an isolated authored fixture before designing their puzzle rules.

## Validation and evidence

This section distinguishes the isolated test runs from player-driven and standalone coverage. No FPS improvement is inferred from reduced triangles. Runtime material payload is estimated separately from Unity process and GPU allocations. Gameplay and academic backend services did not require changes for this production pass.

### Blender and Unity validation

- Blender 5.2.2 LTS reimported all six FBXs. The check confirmed the original source hash, meter dimensions, hierarchy, named moving parts, retained UV layers and both packed production textures. The original 4K atlas is a separate preserved source.
- Unity 6000.6.6f1 compiled the current scripts with zero compilation errors and loaded all six URP prefabs. The component checks measured 0.172 m of dial pointer travel, independent tuning and volume rotation, 0.09 m extraction and reinsertion for each fuse, separate switch/door and cap motions, a complete crank orbit with both grip anchors, gauge motion, Fresnel rotation and zero glass emission in darkness.
- The scene fixture opened Acts 1–5, checked the expected prop bindings, Act 2's single pickup, Daniel/flashlight, both Boatman placements, Crane and Shallows. The serialized pre/post comparison preserved all existing story/interaction owners. The five-act builder regenerated the campaign, and prop, story and save checks passed on the regenerated copy. The original Act 2 Play Mode regression passed footprint input, Crane spawning and investigation, stagger and post-knock hiding. It removed 384 batched radio proxy triangles per act and 92 crank proxy triangles in each applicable act.
- The isolated scripted campaign verifier passed 34/34 canonical beats, 29 objective updates and six transitions, including Death/Retry and ending/epilogue probes. Save hardening passed all slots, expected corrupt-file recovery, checkpoint/restart and offline/cloud race checks. The isolated project used its own save location.

| Unity imported model | Vertices | Triangles | Renderers |
| --- | ---: | ---: | ---: |
| FireAxe | 2,494 | 1,750 | 1 |
| MaritimeRadio | 3,695 | 2,833 | 7 |
| FuelJerrycan | 1,924 | 1,377 | 5 |
| FresnelBeacon | 14,382 | 9,393 | 5 |
| EmergencyDynamo | 8,893 | 5,611 | 6 |
| FuseBox | 5,939 | 3,726 | 13 |

Unity preserves face-corner and shading seams through vertex splits at import. The numbers above are Unity mesh vertices. The source-processing table contains the separate Blender counts. Unity reported 2,797,224 bytes for the 2048² DXT1 color texture (12 mips) and 1,399,136 bytes for the 1024² DXT5 label map (11 mips), approximately 4.0 MiB combined.

### Live interaction validation

- The final Play Mode fixture passed in Acts 2 and 3. Act 2 acquired the one pickup through the existing Pickup and Inventory owners. It verified equip and holster through the Input System action, block through virtual mouse state, and stamina through the existing light swing coroutine.
- The Act 3 fixture staged the generator failure signal, operated the authored CrankStation, and verified shaft and gauge motion and that the Fresnel emission dropped to zero when lamp charge reached zero. The edit-mode geometry fixture covered the complete grip orbit.
- The first headless runs missed queued keyboard or one-frame mouse edges. The final fixture applied Input System virtual state directly and ran the existing light-swing owner in Play Mode. A human input pass for light and heavy attacks and shove, live Act 4 tuning, exact palm/sleeve contact, and uninterrupted New Game to credits remain open.

### Rendered asset evidence

[Blender production views](docs/reference-previews/lighthouse-gameplay-props-blender.jpg) and [Unity URP studio views](docs/reference-previews/lighthouse-gameplay-props-unity.jpg) show all six props. The contact sheets show shared materials and local decal replacements. [Act 1, 3 and 4 placement views](docs/reference-previews/lighthouse-gameplay-props-acts.jpg) show the mounted fuse box, the grounded dynamo and Fresnel assembly, and the radio at the desk. These are authored-scene Editor views. The Act 2 cellar camera was obstructed by scene geometry and is excluded. First-person palm and sleeve alignment remains open. The reimports confirmed the material slots, named controls, scale and hierarchy. Minor original decorative lettering remains on some backing plates and is outside the interaction readouts.

### Performance scope

The six exported assets total 24,690 triangles, down 51.5% from the source's 50,893 triangles. The shared materials avoid duplicating the 2048² color map six times. Individual moving parts use Transform updates, and the existing colliders remain independent of rendered topology. There is no new standalone FPS or thermal benchmark.

## Working-tree scope

The pass adds the six FBXs and their importer metadata, the shared atlas, instrument map and five materials, six visual prefabs and two pickup variants, the Blender production tooling and blend, and prop presentation, scene and validation scripts. It updates the existing interaction/viewmodel hooks, campaign builder, Act 1–5 scene bindings, event contract and master handoff. The scoped scene changes cover prop bindings, fitting, visual toggles and related references. Unrelated scene-generation outputs from the isolated rehearsal were kept out of the working tree. Every pre-existing Git status entry was retained. The combined Tripo FBX and all 34 beat assets were preserved.

## Next task

Validate sustained two-hand contact on the dynamo in Act 3 and iterate the holstered/blocked axe presentation. Use those results as the contact standard for the first approved physical mini-game. Keep the existing storyline gates and player/campaign owners.
