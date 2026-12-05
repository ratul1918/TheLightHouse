# Harrow Rock navigation charts

North is world +Z and east is +X. The chart projects Daniel and authorized objectives into the same square world bounds used by the baker. The exterior uses the island mesh at the waterline. Interior charts use the production walkable mesh and room volumes. Secret rooms are excluded from the public artwork. Only explored floors can be browsed.

The compact chart belongs to the gameplay HUD. The expanded chart leaves time running. Both yield to reading, physical interactions, hiding, death and cinematics. The Controls tab owns the map binding. Gameplay settings own visibility, size and opacity.

## Controls and appearance

M opens and closes the chart. Escape returns control to Daniel. Left and right arrows browse charted floors while the expanded chart is open. Gameplay settings control the compact chart. The expanded chart remains accessible when the compact chart is hidden. The chart uses Inter for labels, Cinzel for location titles, a sliced brass frame and a north-up orientation. A triangle identifies Daniel, a brass diamond identifies a destination, and a small directional arrow indicates a change in elevation. An objective without a physical destination remains text only.

## Rebaking after a level edit

Use **TheLightHouse → Environment → Bake navigation charts** in an isolated editor session with the normal Act 1 production scene and navigation data available. Review the resulting maps under Assets/_Project/Resources/Charts. Compare the room positions in every act with ChartSceneChecks. The floor labels come from the scene's RoomTrigger data. The long upper spiral has two additional sheets surveyed from its guard posts.

The square sheets store lower-left world X and Z and a common span for both axes. A projection uses (position minus lower-left) divided by span. The chart viewport crops that square using its display aspect ratio. A facing of zero points toward the top of the page. Other-floor destinations point to a stair connection. The cellar sheet switches to the explored version after Daniel enters the hidden room.
