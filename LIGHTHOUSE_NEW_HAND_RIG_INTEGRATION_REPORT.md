# Daniel Hale first-person hand integration

## Scope and recovery

The replacement is on `codex/harrow-rock-survival`. All five Act scenes use the same `Assets/_Project/Prefabs/Characters/DanielHale_FPV.prefab` GUID. No scene files, gameplay controllers for damage or rewards, backend files, save formats, cinematic scripts, sounds, or quality settings were changed for this integration. No standalone build was made.

The original FPV assets, sleeve mesh, prefab, scripts and authoring files are backed up outside the repository in [DanielHale-FPV-backup-20261218-012334.zip](/Users/rafiurrahman/DanielHale-FPV-backup-20261218-012334.zip). The ZIP passed an integrity test. To recover, extract to a separate directory and restore the FPV assets and their matching scripts together. The old rigged FBX, the duplicate folder with a leading space, the combined sleeve mesh and obsolete authoring files were removed from the production tree. Daniel's third-person model is separate and unchanged.

## Asset and authoring workflow

The source was `~/Downloads/DanielHale_FPV-2.zip`. The original FBX and 4096 × 4096 base colour JPEG are under `Assets/_Project/Art/Characters/DanielHale_FPV`. The existing URP Lit material uses that texture at its existing 2048 import limit with mipmaps. The archive supplied no separate normal, metallic or roughness textures.

The source had separate arms in a single mesh. No polygon spanned the two arms. The converter removed disconnected fragments with fewer than ten control points, 30 points in total. It preserved corner UVs, smoothed normals across texture seams, mirrored the bind coordinates and extended the rear jacket edge. The importer checks winding and normalized weights. A repeat conversion produced the same recipe.

| Arm | Retained control points | Unity vertices including UV seams | Triangles | Open boundary edges reported by Sculta |
|---|---:|---:|---:|---:|
| Left | 2,973 | 4,985 | 5,775 | 161 |
| Right | 2,266 | 3,886 | 4,484 | 52 |

[Sculta](https://github.com/wrong-nebula/sculta/tree/bdf85539a2b458ba50e2acd92ec8a15d3bbc048b) performed mesh alignment, scaling and geometry checks via its WASM engine. This checkout did not expose skeletal authoring or skin painting. The Unity-compatible Python converter and Unity Editor builder handled those steps. Blender was not used.

To regenerate the meshes, install the pinned Sculta checkout's dependencies with `npm ci --ignore-scripts` in that checkout. With Node, Python, NumPy and SciPy available, run `python3 tools/daniel-fpv/prepare.py /path/to/sculta` from the project root. Run **TheLightHouse → Characters → Reimport Daniel Hale FPV** in Unity. Normal gameplay uses the baked assets without those dependencies.

## Rig and interaction changes

- `Editor/DanielAssets.cs` builds two separate skinned meshes and a generic avatar under the existing Motion hierarchy. Each arm has a sleeve, forearm, wrist, hand, palm guide and three articulated joints for each of five digits. Landmark distances and mesh adjacency determine up to four normalized influences per vertex. The jacket has its own dyeable submesh on both sides.
- `Player/DanielViewmodel.Presence.cs` defines additive joint angles from the scanned pose, mirrored thumb opposition, and separate barrel, main haft, support, key, door, can, radio, fuse, crank and paper shapes. Existing index and pinch targets guide switches and precision contacts. The photograph gesture uses the paper shape. Diary reading retains the existing reader UI.
- `Player/DanielViewmodel.cs` aligns the palm across the tool, rolls the cuff toward the lower frame and keeps the lens and hand socket together. The right hand carries the ready axe. Block, shove and swing bring the left hand to the support grip. Equipment drops out of view during holster. Empty exploration hides both skins. Existing interaction events still own contact timing, cancellation and reward delivery.
- `Editor/MiniGameValidation.cs` now checks that the support hand is below the viewport at ready and still checks both hands on the haft during block and heavy swing.

## Review conditions

Unity 6000.6.6f1 ran on Metal in an isolated project copy with a separate QA product name. The recordings use live Play Mode rendering and scripted input. The test harness staged camera starts, campaign state and axe ownership. It exercised the production interaction code. The clips are separate takes and include staging cuts. Capture runs use a fixed 24 fps timeline at 1920 × 1080. They do not measure real-time performance.

| Gameplay footage | Review notes |
|---|---|
| [Walk](docs/reference-previews/new-hands/walk.mp4) and [run](docs/reference-previews/new-hands/run.mp4) | Empty hands hidden on the dock. Keyboard movement with the normal controller. |
| [Flashlight](docs/reference-previews/new-hands/torch.mp4) | F draws the torch, turns the beam on and pockets it. The first pass obscured the barrel with the sleeve. Rotating the whole sleeve around the palm exposed the grip. |
| [Axe](docs/reference-previews/new-hands/axe.mp4) | One-handed ready, two-handed block, swing and holster. Combat input uses a virtual mouse. The head travels close to the camera during an attack. |
| [Door](docs/reference-previews/new-hands/door.mp4) and [fuel can pickup](docs/reference-previews/new-hands/item.mp4) | Keeper house door and Act 2 fuel can. |
| [Fuse panel and fuel handling](docs/reference-previews/new-hands/device.mp4) | Physical device test, including staged repositioning. The lamp fills much of the frame during the pour. |
| [Ledger and key turn](docs/reference-previews/new-hands/key.mp4) | The lock is dark and partly obstructed from the scripted camera. |
| [Family photograph](docs/reference-previews/new-hands/photo.mp4) | Act 4 inspection and memory transition. Contains story spoilers. |

The first four rows have synchronized 44.1 kHz stereo gameplay audio. The device, key and photograph captures are silent. See [validation extracts and stream metadata](docs/reference-previews/new-hands/validation.txt).

## Full-resolution frame review

[Flashlight](docs/reference-previews/new-hands/torch-00027.jpg) · [Ready](docs/reference-previews/new-hands/axe-00022.jpg) · [Block](docs/reference-previews/new-hands/axe-00040.jpg) · [Swing](docs/reference-previews/new-hands/axe-00066.jpg) · [Walking](docs/reference-previews/new-hands/walk-00026.jpg) · [Running](docs/reference-previews/new-hands/run-00025.jpg) · [Door](docs/reference-previews/new-hands/door-00019.jpg) · [Fuel can](docs/reference-previews/new-hands/item-00019.jpg)

The first photograph take showed a gap below the frame. Moving each palm target 26 mm inward and 28 mm upward brought both hands to the lower corners. Compare the [first take with the new rig](docs/reference-previews/new-hands/photo-before-seat-adjustment.jpg) and the [corrected take](docs/reference-previews/new-hands/photo-00177.jpg).

## Validation and limits

- All nine DesktopReleaseValidation Editor groups passed, including all 34 canonical campaign beats, scene checks, routes, props, movement and AI, saves, audio and settings.
- The 13-case Play Mode interaction suite completed through the credits with zero fixture failures. It included pickup, equipment, device operation, audio routing, pursuit, catch and retry, the Act 4 investigation, checkpoint Continue, diary access and the ending. This full run preceded the final finger-angle, fuel pickup and photograph seat refinements. Focused captures and grip validation covered the subsequent changes.
- The focused equipment test checked separate meshes, complete bone bindings, hidden idle arms, interrupted pickup, pause, single pickup, torch scale and lens origin, axe ready, block and heavy swing. Measured palm-to-haft gaps rounded to 0.000 m. The largest measured axis error was 9.2 degrees on the supporting hand during block. These are anchor measurements. They cannot establish contact for every finger.
- An early recorded Act 4 run failed while closing the reader with Escape. The regular regression passed. For the capture retry the harness waited longer before Escape and started fixed-rate capture at the ledger. Production input and reader timing were unchanged. Unity's Editor SearchDatabase also logged an index exception during Play Mode startup. It did not stop the fixtures.
- Each scene has one shared FPV prefab and no dangling prefab override IDs. Each skin has 19 weighted transforms and one unweighted guide. The largest recorded weight sum error was approximately 0.0000001.
- The original Tripo boundaries remain open. The hands use authored poses and anchors, without per-finger collision simulation. Small gaps, overlap around the torch tail or axe support, and sleeve stretch at long reaches remain possible. The first-person renders hide some finger surfaces. No all-angle, every-frame sign-off or independent human approval is claimed.
- Two skinned meshes with separate jacket submeshes replace the old combined rig. Empty-hand exploration disables both renderers. No standalone or sustained 60 FPS comparison was run. Frame pacing and the additional rendering cost remain unverified.

## Human visual acceptance

- [ ] Check the thumb and little finger from the side during draw and holster.
- [ ] Check both wrists and sleeves during the fastest axe swings and block release.
- [ ] Inspect the key bow, fuse socket, crank, can handle and photograph corners at full resolution.
- [ ] Check cancellation, damage, reloading and cinematic handoff during a normal playthrough.
