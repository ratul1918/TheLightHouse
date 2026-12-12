# The LightHouse interface design system

The interface uses Unity uGUI for controls and the existing TextMesh Pro gameplay HUD. Cinzel is reserved for cinematic headings. Inter is used for menu labels, settings, account fields, inventory, evidence and subtitles. The UI follows the camera and input conventions already used by the campaign.

| Role | Color |
| --- | --- |
| Midnight surface | `#0B1117` |
| Slate control | `#26343D` |
| Bone text | `#D8D4C9` |
| Old Brass highlight | `#B69A65` |

Use text to state a fault, a locked control or an available action. Brass marks selection and emphasis. Reserve red for danger or an error. Place labels inside the associated control and let its background receive pointer input. Decorative text, prompt backgrounds and subtitle backgrounds pass pointer input through. Use a selected control for keyboard navigation when opening a menu.

Main Menu uses a width-height Canvas Scaler balanced around 1920 × 1080. Gameplay adds modal panels on its existing canvas. The settings prefab has the same five tabs on the title screen and in Pause. Inventory and evidence share a two-column panel with separate scrolling lists and detail views. The Main Menu camera uses the existing scene lighting and lighthouse. It respects reduced camera motion and reduced flashing.

The world interaction prompt reads the active keyboard and mouse Interact binding from the Input System. Physical inventory, evidence, checkpoints, and events retain their authoritative owners. The loading bar uses the asynchronous scene operation. A cloud lookup is shown as status text.

Font notices are included with the project. [Cinzel license](../Assets/_Project/Fonts/Cinzel-OFL.txt) · [Inter license](../Assets/_Project/Fonts/Inter-OFL.txt) · [Asset credits](../CREDITS.md)
# Final polish interaction rules

Display changes are staged until Apply. Resolution and display mode share one 15-second preview measured in real time, including while paused. Revert, timeout and closing the settings panel restore the previous display. Keep writes the display choice to local device preferences. Exclusive fullscreen is offered only on Windows when Unity reports supported monitor modes.

Inventory inspection uses icons rendered from production geometry. Equip and Holster go through the same torch and axe authorities as their gameplay shortcuts. Inventory actions cannot take over an active two-handed interaction.

### Physical task progress

The focused interaction can show a bar and a one-line next step directly beneath its prompt. The auxiliary circuit reports the two cartridge steps and three live switch states from the fuse panel. The blocked lamp shows the bound hold key and a continuous repair bar. Releasing the key retains completed panel steps. The fuse box also supports operating each control individually. Fuel pouring reports can preparation and real lamp fuel level. The emergency dynamo reports actual beacon charge. The HUD reads values from the equipment and follows focus, including when the player looks away, is caught, or enters a menu.

The beacon knife switch supplies action text. The interaction HUD supplies the actual input binding, including a rebound keyboard key. Tap actions use the bare key. Held actions such as pouring and turning the private-room key indicate the hold. The dynamo describes both tapping and assisted hold.

Gameplay subtitles wrap inside the center of the HUD. The background follows the measured text block with padding. The right-hand lamp meter has its own space during long lines.

## Keeper HUD

An upper-left compass marks the current objective. The objective appears on change and can be recalled with Tab during gameplay when the key is free. Movement alone does not restart the banner. Room names, pickups, checkpoints and journal notices identify their purpose in plain language. Focused objects use a separate binding keycap and a live progress track. Noise, lamp and exertion indicators use named scales. The torch hint stays clear of the lamp.

Device screens use a dark textured metal case, brass rules, ivory text and a highlighted primary command. Live controls remain clickable and keyboard accessible. Instructions describe the next action and the actual bound input when applicable.

Main menu focus uses the same brass edge as the objective banner. It follows keyboard selection and pointer hover without changing navigation. The studio introduction uses the act card rules.

## Departure

The account gate blocks underlying menu input. Customization presents a live Humanoid preview and independently labelled fabric swatches. Dragging the preview or using rotation controls turns the model. Back preserves campaign data. Story, Survival and Nightmare explain the stamina tradeoff before departure. The intro uses the same model and transitions into the ferry. The preview camera and full body are released before first-person play.

The crossing displays the local or server save status beside Skip intro. Only a received PROFILE_SAVED event during departure may show a live sync confirmation. The camera returns to Daniel's face for this shot.

## Harrow Rock account screen

The studio card opens Sign In over the live lighthouse. The keeper's log uses Cinzel headings, Inter controls, a brass navigation mark and a mist-veiled portrait of Thomas Crane in his boss form on the right of both forms. Keep the beacon visible and the portrait outside the interactive controls. Create account opens its own register with a masked password confirmation. Switching modes retains the username and clears both secrets. Only the original username and password go to Spring. Guest access and back remain available, and signed-in players can sign out. Respect reduced motion for form transitions.
