# Daniel Hale’s pre-posed hand integration

## Delivered asset and limits

The supplied `tripo_convert_6c4e71dc-4c5a-4c17-8fa1-e064849f4749.fbx` contains one mesh. Assimp returned 497,032 triangles. A shared-position connectivity check returned one component. [Two views of the source](docs/reference-previews/PreposedHands/Source.png) show one hand gripping a flashlight, with bare skin and a dark cuff. There are no separate axe, support, pinch or general poses or bandages in this export. The four additional poses below were constructed from this model using Sculta and Unity.

The original FBX and five JPEGs remain in Downloads. The production rig, original materials, animations and independent MaritimeTorch are retained. [Pre-change prefab](docs/reference-previews/PreposedHands/DanielHale_FPV.before.prefab) is a local backup. Clearing the new posedTorch reference selects the prior torch path. Keep the existing prefab meta file when restoring.

## Four Sculta poses

[1080p Play Mode review](docs/reference-previews/ScultaHands/HandReview.mp4) · [Test excerpts](docs/reference-previews/ScultaHands/tests.txt)

| Mesh | Presentation | Camera sample |
| --- | --- | --- |
| Haft | Right hand on the existing axe, including ready and strike | [Ready](docs/reference-previews/ScultaHands/Haft021.jpg) |
| Brace | Left support during block and two-handed swings | [Block](docs/reference-previews/ScultaHands/Brace018.jpg) |
| Pinch | Keys, fuses, small controls and radio cues | [Fuse switch](docs/reference-previews/ScultaHands/Pinch049.jpg) |
| Reach | Door, pickup, paper and inspection gestures | [Tower door](docs/reference-previews/ScultaHands/Reach055.jpg) |

The new assemblies share a wrist and leather cuff cut behind the fused flashlight in DanielTorch. Sculta lofted replacement palms and the sleeve extensions and swept the fingers around each contact. The original flashlight and its fingers are absent from these four assemblies. The shapes were voxel joined, smoothed and reduced to 24,500 triangles per palm and finger mesh. They reuse the original material and a continuous skin patch from the new hand atlas. Finger creases and nails are less detailed than on the original torch scan. A small difference in skin tone remains at the wrist, especially in bright light.

[Sculta sources](tools/daniel-fpv/posed) and [Unity assets](Assets/_Project/Art/Characters/DanielHale_FPV/PosedHands) are included. The shared DanielHale_FPV prefab and DanielAssets rebuild path bind the pose library. All five acts reference the prefab. The production rig still supplies motion and prop sockets. DanielHandPoses follows the existing axe or interaction targets and suppresses the corresponding skinned arm. The articulated presentation remains for crank operation, carried can pouring, cinematic hands and other actions needing independent finger movement. Clearing the handPoses field restores the articulated fallback.

The clip combines 408 active-pose frames, sampled at 30 simulated frames per second from an isolated Unity Editor copy. Frames between gestures are omitted. Input System test events and fixture positioning drive the interactions. The menu-to-campaign setup is omitted. The first review exposed a wrist seam, a test that expected the old renderer during block, and a camera position inside the door swing. The second pass adjusted the wrist blend, checked visible grip centres and duplicate arms, and approached the door from outside its swing. The axe, fuse and fuel, tower opening and Act 4 key tests passed. Scripted campaign verification reported 34/34 beats. A separate torch and axe regression passed after excluding the flashlight switch from the left-hand pinch cue.

The final close-up alignment suite completed with zero failures. It covered fuse and fuel, reserve lock, torch and axe, both dynamo configurations, and the Act 4 reader and photograph checkpoint including Continue. The grip tests now measure the visible pose contact and reject duplicate arms. Selected measured gaps were 2 mm at fuse C and 11 mm at the photograph. These are anchor measurements. Rigid fingertips can intersect differently shaped props. Human approval and sustained frame-rate verification remain open.

The following section records the original flashlight integration. Its earlier videos show the previous articulated fallback.

## Original flashlight changes

- The rigid assembly in `Assets/_Project/Art/Characters/DanielHale_FPV/PosedTorch` retains the baked finger contact. Assimp and meshoptimizer converted the mesh to 78,000 triangles with UV-aware reduction. The forward axis comes from the fitted bright lens plane. Scale is uniform with a handedness reflection. The hand has no animated weights. Unity imported base color and normals and packed metallic and inverted roughness into the red and alpha channels of Surface.png.
- Sculta lofted the sleeve continuation from four cross sections in [Oilskin.sculta](tools/daniel-fpv/posed/Oilskin.sculta). Its closed mesh passed Sculta’s watertight check. Sculta did not separate fingers, skin the mesh or generate missing hand poses. Blender was not used.
- DanielAssets binds DanielTorch when regenerating DanielHale_FPV. All five act scenes reference this shared prefab. DanielViewmodel suppresses the original right skin while the assembly is shown. TorchViewmodel uses the existing draw fraction, wall clearance and Daniel’s stride, breathing and sprint offsets. The existing spotlight tracks the lens after pose evaluation. The separate casing is skipped on this path. The controller still owns switching, sounds and inventory.
- At this stage axe ready, swing and block kept the articulated haft and support grips. Keys, fuse and radio use existing pinch or control gestures. Doors, equipment, fuel, photographs and reading retain the original articulated or cinematic paths. See the four Sculta replacements above for current behavior.

## Evidence

[Combined 1080p review](docs/reference-previews/PreposedHands/Review.mp4) · [Test excerpts](docs/reference-previews/PreposedHands/tests.txt)

| Unity Play Mode capture | Observation |
| --- | --- |
| [Draw, walk, sprint and holster](docs/reference-previews/PreposedHands/Walk.mp4) | Fingers wrap over the barrel, thumb sits beneath it and cuff exits lower right. Empty view after stowing. |
| [Beam](docs/reference-previews/PreposedHands/Beam.mp4) | The surface inside the tower brightens in front of the lens. The source test checks direction dot product above 0.9999 and origin within 2 mm. |
| [Axe](docs/reference-previews/PreposedHands/Axe.mp4) | Ready, attack and support during block. Some rigid finger curvature remains. |
| [Key](docs/reference-previews/PreposedHands/Key.mp4) and [fuses](docs/reference-previews/PreposedHands/Fuse.mp4) | Existing reach and turn controls. The dark lock view obscures exact fingertip contact. |
| [Door reach](docs/reference-previews/PreposedHands/Door.mp4) and [tower opening](docs/reference-previews/PreposedHands/Tower.mp4) | Two camera distances. Door reported open at −95 degrees. |
| [Fuel](docs/reference-previews/PreposedHands/Fuel.mp4) | The can replaces the torch. Close framing crops part of the arm. |

The silent clips are 1920 × 1080 Player Camera renders encoded at 30 fps from fixed simulation steps using an isolated Unity Editor copy. Test code supplied Input System events, positioned Daniel at targets and skipped intervening travel. The interaction harness disables locomotion while aiming. A separate pass re-enabled it and recorded W, then W with Shift, then release. Some HUD labels are absent in the camera renders. These are separate test excerpts, not a continuous human playthrough. Human visual approval is outstanding.

## Regression scope

CampaignPlaythroughVerifier reported 34/34 scripted beats, 29 objectives, six transitions, death and retry, and the epilogue. Targeted Play Mode tests passed the torch and axe swap, attacks, block, stow, fuse consumption, partial fuel checkpoint recovery, door opening and Act 4 key flow. The first ledger test failed on Escape. The capture rerun passed with a four-second delay before closing the reader, now in MiniGameValidation. No production reader timing changed. Unity Editor also logged a SearchDatabase indexing exception during the isolated runs.

No standalone build, main branch edit, backend or save format change. No full manual campaign, online regression, all-device clipping certification or sustained 60 FPS measurement. Capture cadence cannot establish real-time performance. The 60 FPS target remains open.
