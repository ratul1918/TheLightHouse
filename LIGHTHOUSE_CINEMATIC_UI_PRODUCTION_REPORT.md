# The LightHouse cinematic UI production

December 2, 2026. Unity 6000.6.6f1.

## Initial interface and delivered changes

The project already had a cinematic menu scene, an authored lighthouse backdrop, a uGUI and TextMesh Pro HUD, an Act 4 journal listing, checkpoint slots, gameplay options, subtitles, fade-based death and credits, and an existing Spring Boot account client. The scene builder used decorative raycast settings for the Pause buttons, which made the visible controls inert. The account methods had no usable panel in the generated Main Menu, and the loading presentation had no active campaign owner.

| Surface | Delivered |
| --- | --- |
| Main Menu | Existing ocean, sky and lighthouse composition with Cinzel headings, Inter controls, maritime colors, credits, account access and a keyboard selection. Saved reduced flashing and camera motion affect the cinematic camera. |
| Account | Username and password, masked entry and reveal toggle, validation, sign-in and registration over the existing REST contract, progress and errors, sign-out, and offline campaign access. Cloud operations remain scoped to the current session. |
| Saves | Continue validates local data through the primary, backup or emergency fallback. Load Game describes actual slots and timestamps. Failed continuation keeps the menu available. New Game retains explicit overwrite confirmation. |
| HUD | Existing objective, stamina, lamp state and world prompts. Interaction shows the authored keyboard and mouse binding. The item toast shows the recently collected item. A short act heading uses the current scene and leaves control available. |
| Inventory and evidence | Scrollable selection and read-only inspection from Inventory and LogbookJournal with a paused or existing reading-grace path. Selecting collected pages uses authored text. |
| Settings | Shared title and Pause panel, display, audio, gameplay, accessibility and controls tabs. Frame caps and quality presets map to existing values. Apply retains previews and Cancel restores saved preferences. Dedicated key rebind rows use the existing rebinding system. |
| Auxiliary circuit | Close aim near a physical control resolves to that control only when visible. Invalid feedback clears after a successful operation. The repaired circuit and current objective persist together across a real scene reload. |
| Pause | Controls receive mouse hits in existing and regenerated scenes. Resume returns gameplay control. Settings and inventory open while paused. Retry and Main Menu require confirmation. |
| Loading, death and ending | Existing transition architecture now owns a loading overlay and genuine scene progress. Death keeps its checkpoint authority and adopts Inter. Credits keep the original ending and expose Main Menu after the fade. |

## Validation

- The scripted verification passed all 34 beats, 29 objectives and six act transitions. Movement and AI passed 51 checks, interior traversal passed all 25 routes and save hardening passed.
- All 13 input-driven interaction cases passed, including the investigation through credits. The focused fuse run also passed with the completed circuit and objective reloaded before the fuel sequence.
- All five acts and Main Menu regenerated in an isolated Unity project. The regenerated project passed the scripted and route suites and all 44 atmosphere checks. The campaign UI worktree also passed the 72 focused Crane and 34 staged defensive checks.
- The pointer fixture used the Unity Input System and EventSystem. It verified that a conflicting rebind was rejected and an unused key could be rebound and reset. It opened the account panel, exercised offline access and settings, entered Act 1, clicked Pause and its submenus, selected Resume and turned Daniel with a mouse delta. It checked the retry confirmation, returned to Main Menu, checked the overwrite warning, and continued from an actual checkpoint. A staged health failure exercised the real Death and Retry button. The staged credits verified return to Main Menu.
- Spring Boot passed all six existing Maven tests. The Unity pointer fixture also checked unavailable registration, sign-out with no active session, and offline access.

## Visual evidence

Unity screenshots are stored under [UI production evidence](docs/reference-previews/ui-production/README.md). The game UI captures record live Canvas rendering in Play Mode at 1280 × 720. Any gameplay overlays captured without the 3D layers are identified in the evidence listing.

## Licensing

Cinzel and Inter use the SIL Open Font License 1.1. See the bundled notices and the existing Kenney, Luftrum and Work With Sounds credits. [Cinzel license](Assets/_Project/Fonts/Cinzel-OFL.txt) · [Inter license](Assets/_Project/Fonts/Inter-OFL.txt) · [Project credits](CREDITS.md)

## Remaining checks

A successful account session and cloud round trip from Unity, the other requested desktop resolutions, and the remaining loading, in-world HUD and physical mini-game screenshots require additional verification. Equipment in the inventory is inspectable through the UI. The existing in-game controls remain the equip and holster entry points. Item mesh icons, support for display modes with timed rollback and a full visual redesign of each physical mini-game remain open.

## Changed paths

Production changes are in the Main Menu scene and builder, the shared settings prefab, UI and settings scripts, ActFlowController, SaveSystem, Interactor and FusePanel. Account behavior uses the existing AuthClient, NetworkClient and CloudSaveClient. Related contracts, credits and this design guide were updated. [Event contracts](docs/events.md) · [UI design system](docs/UI_DESIGN_SYSTEM.md)

## Manual verification

Start a clean game, enter the lantern room and open the fuse-box latch. Take the spare, remove the burned C cartridge, fit the replacement, then switch A, B and C on. Return to the lamp to continue. Reload from the checkpoint and verify the objective and circuit remain restored.

Press Escape and use the mouse to open Settings and Inventory & Journal. Cancel or Apply settings and click Resume. Move the mouse to turn the camera. Open Pause again and confirm both Retry and Main Menu from their respective confirmation screens. Back at the title, check Continue and the New Game overwrite confirmation.
