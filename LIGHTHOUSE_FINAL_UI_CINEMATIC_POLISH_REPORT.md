# The LightHouse — Final UI and Cinematic Polish

December 3, 2026. Unity 6000.6.6f1 Play Mode on Apple M3.

## Implementation

| Surface | Change |
| --- | --- |
| Inventory | Six icons baked in Unity from the production torch, axe, jerrycan, fuse cartridge, inserted key and Act 4 ledger meshes. The journal reuses the existing item IDs, including the compatible key alias. Torch and axe buttons call the same authorities as the gameplay shortcuts. Both respect the journal’s control ownership and active two-handed interactions. |
| Display | Shared title and Pause settings list valid resolution choices, Windowed, Borderless and supported Maximized modes, plus Exclusive fullscreen on Windows with reported monitor modes. Apply starts a 15-second real-time preview. Keep saves the choice to device-local preferences. Timeout, Revert or closing settings rolls the display back. |
| Gameplay interface | Live physical prompts identify the auxiliary circuit, reserve cabinet, lamp service, generator, dynamo, radio or tape transport while retaining the current instruction and bound input. The existing async loading overlay fades over the loaded scene and retains intermediate frames under slow rendering. |
| Opening and act cards | The Team_depressed introduction appears once per session and supports skipping. The arrival frames the existing Boatman and returns to the dock view before control is released. The canonical warning and story gates remain in the original sequence. All five HUD title cards use the existing type and theme with separate act and title lines. |
| Beacon, photograph and sunrise | Ignition raises the existing lamp event immediately and eases the lamp’s presentation light into place. Photograph inspection settles on the authored camera pose, waits for the dialogue, and restores first-person view on completion, skip or cancellation. Dawn Watch and Sunrise share a stable horizon direction. A5-B04 remains the sunrise gate. |
| Shoreline and ending | Crane plays the authored farewell kneel before the same actor settles below the water. The ferry eases through departure, then opens the final ledger with the original 3D book in view, ruled paper, ink, a close hint and Daniel’s visible strike-through. The credits retain existing attribution, set keyboard focus on Main Menu and return through the existing title scene. |

The pass works through the existing scenes, props, renderers, story signals, checkpoint format and Canvas owners. Display mode support follows Unity’s platform behavior. [Unity display modes](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/FullScreenMode.html)

## Acceptance checklist

| Requested acceptance | Result and evidence |
| --- | --- |
| Inventory icons from production meshes | Baked six textures in Unity. The live inventory verifies the rendered torch and axe icons. Torch · Axe |
| Equip, holster and input recovery | Unity’s EventSystem hit the item rows and Equip/Holster buttons. The real torch and axe equipped and holstered. Resume released the first-person lock, and the existing pointer suite drove camera look after closing UI. |
| Resolution, modes, confirmation and rollback | The menu fixture selected a different mode and resolution while paused. It verified the 15-second wall-clock delay, restored the prior selection and checked the local preference after Keep. Display settings · Confirmation |
| Responsive layouts | Title, Display settings, Pause and Inventory were rendered and reviewed at all five sizes in the screenshot matrix. |
| Physical interfaces, loading, HUD, subtitles and prompts | Mini-game input covered fuse, fuel, reserve lock, generator, both dynamos, radio and tape. Live arrival captures include the loading overlay dissolving over the rendered dock, HUD and the spoken warning. Loading dissolve · Auxiliary circuit |
| Studio, Boatman, dock handoff and all five cards | The studio card passed skip and natural completion. The Boatman fixture verifies “Light the lamp before dark. And if you hear singing—don’t answer it.” Escape advanced the still-running arrival and released control. The separate natural arrival and first-light path completed through gameplay input. Studio · Warning · Dock handoff |
| First beacon and approved A3-B04 transformation | Actual fuse, fuel and lamp input committed first light and transitioned to Act 2. The Crane suite verified the approved A3-B04 transformation, carried equipment, encounter behavior and checkpoint restoration. First beacon |
| Photograph and camera restoration | The camera centers the existing portrait. Escape restored the pose, field of view and controls. Space completed the reveal and released the lock. The live investigation also verified natural revelation and restored the photo checkpoint through Continue. Family photograph |
| Sunrise, Crane, departure, ledger and credits | Atmosphere and Crane suites verified authorized sunrise, the same actor kneeling and reaching the sinking target, and the retreat of fourteen Drowned. The full mini-game run reached the farewell, morning ferry, crossed-out Daniel Hale, Elias Ward and Main Menu. Separate live tests verified shoreline and ferry skips and the visible 3D book. [Ending frames](#opening-and-ending) |
| 34 canonical beats | The scripted verifier passed 34/34 beats, 29 objectives and six transitions. |

## Unity screenshots

The captures use live Unity Play Mode cameras and active UI in the authored scenes. The fixtures stage some positions, interaction targets and checkpoints for repeatable framing. Ending skip and dawn stages isolate individual timelines. [All captures](docs/reference-previews/final-ui-cinematic/)

| Canvas size | Title | Display settings | Pause | Inventory |
| --- | --- | --- | --- | --- |
| 1280 × 720 | Title | Display | Pause | Inventory |
| 1920 × 1080 | Title | Display | Pause | Inventory |
| 2560 × 1440 | Title | Display | Pause | Inventory |
| 1920 × 1200, 16:10 | Title | Display | Pause | Inventory |
| 3440 × 1440, ultrawide | Title | Display | Pause | Inventory |

- Chapters, Load Game, and initial loading.
- Settings tabs for Audio, Gameplay, Accessibility, and Controls.
- Collected evidence journal, original wreck page, and Crane’s final entry.
- Fuse service, fuel transfer, reserve cabinet, generator, storm dynamo, finale dynamo, radio, tape, and physical key turn.
- Title cards for Act I, Act II, Act III, Act IV, and Act V.

### Opening and ending

The Boatman speaks the canonical warning on the dawn ferry

Daniel’s crossed-out ledger entry and the production book on board

Dawn transition · Crane kneels · Crane sinks · Morning ferry · Ending credits

## Regression results

| Run | Result |
| --- | --- |
| Desktop release validation | Passed all nine Editor checks, including campaign story, all 25 interior routes, movement and AI, save hardening, resource and spatial audio, and controls/settings. |
| Environment campaign validation | Passed all 44 checks, including authorized sunrise, clearing rain and restored sunrise. |
| Crane encounter validation | Passed all 72 checks. |
| Phase One Act 2 regression | Passed live footprint input, valid spawn and navigation, investigation, stagger, and the post-knock hide gate. |
| Physical mini-game validation | Passed all 13 scenarios through Act 5 credits and Main Menu. The separate arrival-through-first-light run also passed. |
| Existing UI pointer fixture | Passed 69 checks for input routing, settings, mouse look after Resume, checkpoint Continue/Retry and credits. Account sign-in and registration calls were omitted from the offline UI run. |
| Final UI and cinematic validation | The gameplay selection passed 35 checks. It verified the loading dissolve, equipment buttons, Pause and restored control, the canonical warning, photograph camera restoration and shoreline skip. The menu selection passed 13 checks for studio skip and display confirmation. The ending selection verified ferry skip, the visible physical book and its dismissal. |

For repeat capture, the Unity Editor entry point is TheLightHouse.Editor.FinalUiCinematicValidation.Run in a disposable Cinematic UI QA profile. Its menu, gameplay, pause-layout and ending selections use LIGHTHOUSE_FINAL_UI_CHECK. The existing mini-game fixture captures its live devices and ending when LIGHTHOUSE_UI_EVIDENCE is set to 1.

## Remaining blockers and deferred verification

- Native desktop monitor switching, including Windows exclusive mode, requires a standalone player and target hardware. This phase verified the runtime transaction and layout in the Unity Editor.
- A full uninterrupted, unstaged player traversal remains open. The scripted and input-driven suites cover the canonical gates and checkpoint recovery.
- Successful online authentication, cloud save synchronization and networking remain in the dedicated backend phase. Standalone builds and dedicated 60 FPS work were outside this phase.
