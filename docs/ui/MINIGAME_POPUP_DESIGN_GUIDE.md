# Device panel design guide

Use the midnight, slate, bone and brass palette already established in the campaign. Set titles in Cinzel and operating instructions in Inter. State changes use a verb or a readable condition alongside color. Reserve muted red for rejected attempts, muted green for confirmation and brass for focus and mechanical activity.

The right-side panel keeps Daniel's world and the device visible at the left. A dim layer catches unrelated pointer input. The interface scales with viewport height from a 1280 × 720 reference. Product art comes from the authored devices via **TheLightHouse → Art → Bake Academic Showcase Devices**. The panel uses baked artwork.

## Input and lifecycle

- The player's current Interact binding opens the panel. Opening claims the existing player control lease, clears the world prompt and reveals the pointer. Escape closes the campaign panel. Tab and UI navigation select discrete controls.
- A held fuel, crank or key control accepts a pointer hold and the campaign's rebound Interact control. The opening press must be released before a keyboard hold can commit. In a demonstration the selected hold button supports Enter or Space.
- A clean release can submit a crank stroke. Cancellation releases the grip without submitting that stroke. The owner keeps committed inventory, fuel, switches and digits. Closing releases the control lease.
- A device opens, becomes ready, accepts actions, shows success or recoverable failure, and closes. A death event or disabled owner cancels it. The interface uses unscaled time for transitions. The device uses gameplay time.
- New panels should call the production owner and read its resulting state. Keep ordinary pickups, simple doors, hiding, the Hot Meal and evidence readers in their existing contexts.

## Authoring and review

The device cards are rendered in the editor. A showcase station reuses the existing menu camera and one instance of the selected production device. Validate text, pointer targets and visible focus at 720p, 1080p, 1440p and ultrawide. Fade the chart during the modal and preserve chart discoveries and objective destinations. Place campaign captions on the visible left side and restore their authored anchor when the panel closes.
