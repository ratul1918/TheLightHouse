# The LightHouse | Daniel Hale first-person integration

## 1. Original asset inventory

The supplied model is `Assets/_Project/Art/Characters/ DanielHale_FPV/Models/DanielHale_FPV.fbx`. The leading space is part of the supplied folder name. The source FBX remains at that path. Its SHA-256 is `474acd813f4c4a914bf31d58556a77988ea6b96f5f495189d5ea75aaa00047e8`. It references `DanielHale_FPV.fbm/DanielHale_FPV_basecolor.jpg` as an external texture. The local download included the JPEG and a companion FBX with exactly the same hash. The JPEG was copied byte for byte into the canonical `DanielHale_FPV/Textures` directory.

## 2. Geometry

| Asset | Blender vertices | Triangles | Unity render vertices |
| --- | ---: | ---: | ---: |
| Supplied arms | 4,934 | 9,246 | — |
| Derived viewmodel | 4,275 | 8,000 | 7,905 |

The source has 5,118 polygons, two detached arm surfaces in one mesh, and one UV set. The runtime asset keeps both arms in one skinned renderer with one material. The source geometry and UVs are preserved in the editable project. The 8,000-triangle export is a separate derivative.

## 3. Rigging and fingers

The Blender automation places each arm in camera space and fits 41 bones. Each hand has a separate sleeve base, forearm, wrist, hand, palm guide, and three joints for each of its five digits. The source shows five separate digit tips per hand. Sloping finger angles and asymmetric source bandages were retained. Distance-based weights are limited by anatomy, then smoothed over connected vertices and normalized to four influences. All exported vertices are weighted. The sleeves are short, so the camera-space bind keeps their ends below the neutral frame.

[Editable Blender source](tools/daniel-fpv/DanielHale_FPV.blend) and [reusable automation](tools/daniel-fpv/build.py) are outside Unity's runtime tree. Unity imported `DanielHale_FPV_Rigged.fbx` with a valid Generic Avatar.

## 4. Texture and material

The original 4096 × 4096 JPEG has SHA-256 `5a45a6c9d05eb686f2f49c85548688d629ab8b58a0366bf19499c066c3beced8`. Unity imports it at 2048 × 2048 in DXT1 with 12 mip levels. The single URP/Lit material uses sRGB base color, metallic 0, and smoothness 0.32. The sidecar supplies base color. Skin marks, dirt and clothing colors come from that texture. The source supplied no normal, metallic, occlusion or separate roughness maps. Runtime mipmaps support lower sampling resolutions without duplicating the texture.

## 5. Animation inventory

The Generic `DanielHale_FPV.controller` selects movement poses through the authoritative player speed and stance. In-place motion primitives handle the reusable camera-space motion. Runtime finger flex, a bounded forearm aim and socket rotation are layered on the corresponding equipment or interaction pose.

| Group | Driven roles |
| --- | --- |
| Movement | Idle, Walk, Sprint, Crouch, Jump and Land |
| Interaction | Reach, Pickup, DoorOpen, ButtonPress, SwitchToggle and ItemInspect |
| Flashlight | Equip, Idle, Walk and Unequip |
| Axe | Equip, Idle, LightAttack, HeavyAttack, Block, Shove and Unequip |
| Authored campaign props | Generic FuelPour and GeneratorRepair reaches, HandCrank loop, RadioTune, JournalInspect and TapeRecorderInteract |
| Stealth | Visibility follows the existing hiding and interaction locks. Hide and HoldBreath roles are available as presentation primitives. |

There are 26 reusable clip assets. Related actions reuse the same clips. An interaction release, reading state, hide state or respawn can clear the current presentation. The Animator uses no root motion.

## 6. Camera and viewmodel architecture

The current shared player builder constructs the player directly in each scene. It now instantiates the production viewmodel prefab beneath its existing camera. The delivery patches the same camera binding in Acts 1–5. The rig shares the existing torch URP overlay and world FOV. The prefab contains a Generic Animator, motion pivot, left and right hand sockets, a two-hand target and an interaction target. It has no collision. The legacy torch hand remains available when the production binding is unavailable.

Camera-relative sway uses rotation deltas and reads authoritative stamina for breathing. Crouch, sprint, jump and landing read the existing controller. Accessibility settings reduce incidental movement. The existing torch clearance probe now reuses a hit buffer, retracts the arms near walls and conceals them at close contact.

## 7. Equipment attachments

The independent hand sockets have unit scale for prop attachments. The lantern casing follows the right-hand mount. The existing torch owner still handles the beam, switch, audio, draw and inventory notification. An active AxeCombat can mount its existing visual on the same socket and request two-handed presentation. Its original timing, hit logic, stamina and durability still own the action.

The prefab exposes the two-hand and interaction targets for later prop-specific positioning. Prop components can implement the presentation-only `IDanielInteractionPose` interface to provide a cue and contact transform. The included attachment method accepts hand, positional offset and angular offset from the prop owner.

## 8. Completed interaction bindings

The existing Interactor emits a player-scoped visual cue when its focused action begins and signals release for holds. Type-based presentation routes cover doors, pickups, lantern use, generator interaction, the crank, radio and tuning tracker, reel-to-reel recorder, logbook pickup and footprint inspection. These routes select reusable gestures. The existing crank supplies its authored handle as an aim target. Existing components still own all gameplay and story results.

## 9. Pending prop-specific interactions

Fuse insertion and removal, padlock turning, and key insertion and turning expose alias roles in the controller. Their actual props still need authored sockets and contact poses, as does a held jerrycan pour. The current fuel action uses a reusable reach. Existing generator, radio, recorder and journal hooks are presentation gestures, with full prop contact matching still pending. The optional AxeCombat setup is exercised through an existing runtime component. The authored campaign scenes do not currently equip it.

## 10. Performance

The viewmodel uses one 8,000-triangle skin and one 2048 material. It adds no camera to the existing gameplay and torch stack. The regular clearance path uses a reusable buffer. Runtime FPS, frame time and memory have no benchmark in this report.

## 11. Regression results

- Unity 6000.6.6f1 compiled the delivered scripts and imported the Generic rig. Scene inspection found one camera-mounted viewmodel, one skinned renderer, and no viewmodel collider in each of the five delivered acts. Existing Boatman, Crane forms, and all authored Shallows populations were present.
- Act 2 Play Mode confirmed one initialized torch overlay, production fingers curling with equip state, working beam toggles, recovery after pocketing and re-equipping, wall concealment, and hiding. The sampled minimum camera-space depth was 0.2456 m for both the torch and empty-handed pose, compared with the 0.0500 m near plane.
- Input System playback drove walking, sprinting, jump, landing and crouch on the existing controller. A staged pickup used the real focus and Interact input, collected the item through the existing Pickup component, and recovered the hand pose.
- The existing optional AxeCombat was activated in a Play Mode fixture. The test verified its right-hand mount, the light and heavy attack and shove animations, stamina consumption, block input and existing damage reduction, pose recovery, and return to the flashlight.
- The Act 3 fixture exercised the existing crank action and the sustained hand pose, followed by release. Checkpoint Retry reinstantiated the production hands and original torch without carrying the crank cue.
- The existing Act 2 Play Mode regression passed footprint input, Crane spawn, investigation, stagger and post-knock hiding.
- Full campaign regeneration preserved the new viewmodel in Acts 1–5 and retained Boatman, Crane and Shallows bindings. Scripted campaign verification passed all 34 canonical beats, 29 objectives, six transitions, Death and Retry, and the ending. Save hardening passed and the Movement and AI suite passed 51 of 51 checks.

## 12. First-person screenshots

The Play Mode camera captures include [Act 2 flashlight](docs/reference-previews/daniel-fpv/act2-flashlight.png), [Act 2 empty hands](docs/reference-previews/daniel-fpv/act2-empty.png), [Act 3 crank cue](docs/reference-previews/daniel-fpv/act3-hand-crank.png) and the [optional axe staged on a test platform](docs/reference-previews/daniel-fpv/act2-axe-staged.png). The first three show the loaded campaign scenes with their existing lights.

## 13. Remaining issues and blockers

The current flashlight and optional axe use approximate palm contact. The lower fingers can extend past the narrow prototype axe shaft. The crank pose aims toward the existing handle with bounded forearm motion. It needs a contact pose and synchronized hand path for exact handle rotation. The near-plane measurement sampled the equipped and empty poses. Wall testing covered a centered obstruction. Swept clearance during every swing, lean and edge approach remains unverified.

Early fixtures sampled the overlay before torch startup and used the wrong BakeMesh scale convention. The final fixture waits for initialization and measured camera-space vertices. A runtime axe fixture also exposed Unity's missing-component reference during audio setup. The existing axe now checks for a valid AudioSource and durability component before creating either dependency.

## 14. Manual verification

1. Open the project with Unity 6000.6.6f1, then launch Act 2. Toggle the existing flashlight and pocket it using the current bindings. Walk, sprint, crouch and jump while checking hand alignment. Walk up to a wall and step back.
2. In Act 3, focus the hand crank, hold Interact, then release it. Retry the act checkpoint and check that the interaction pose clears.
3. Exercise the axe on a QA copy using the existing optional AxeCombat component. Check both sockets and test light, heavy and shove recovery.
4. Run the full campaign scene builder in an isolated copy to check regeneration.
5. Run Blender with `--background --factory-startup --python-exit-code 1 --python tools/daniel-fpv/build.py` to rebuild the art. Use **TheLightHouse → Characters → Reimport Daniel Hale FPV** in Unity for its prefab, material and controller.

## 15. Change summary

Adds the supplied arm geometry as a derived, rigged FBX, the recovered 4K texture, an editable Blender project and its generator, the material, animation controller, motions and production viewmodel prefab. Extends the existing camera, torch and optional axe presenters. Adds a player-scoped interaction event and patches only the camera children in the five authored acts.

## 16. Readiness for prop development

The camera-scale skeleton, two hand mounts, grip target and interruptible gesture primitives provide a common viewmodel interface for future assets. Prop developers still need to specify physical contact transforms and keyframes for actions that need exact key, fuse, crank or tool alignment.
