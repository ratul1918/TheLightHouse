# The LightHouse · Hands and boat shed approach

## Boat shed

[Walk through the doors](docs/reference-previews/survival/path.mp4) · [Camera survey](docs/reference-previews/survival/road.mp4) · [Before](docs/reference-previews/survival/road008-before.jpg) · [After](docs/reference-previews/survival/road008-after.jpg)

The objects were decorative primitive figures. Each of Act1.unity through Act5.unity contained the group `Drowned Figures in Flooded Water` with `Atmospheric Drowned Figure 1`, `Atmospheric Drowned Figure 2` and `Atmospheric Drowned Figure 3`. They stood at X/Z (3.2, −11.2), (4.8, −16.5) and (1.5, −15.8). Each used Submerged Legs, Torso, Chest Shawl, Head, Hair, Arm Left, Arm Right and Water Foam Ring. All 15 figures and their rings were removed. No replacement props were added.

The generator in `Editor/HarrowRockEnvironmentMasterPass.cs` placed these objects directly. There was no source prefab or functional component to retain. The [scene comparison](docs/reference-previews/survival/scene-audit.txt) against the pre-edit working tree found 28 GameObjects, 28 transforms, 24 mesh filters and 24 mesh renderers removed per act. The only surviving object changed per scene was the parent's child list. No collider, door, trigger, navigation data, guide target, light, vegetation, equipment or live Drowned component was deleted.

In Act 2 a staged start on the lighthouse side led to a keyboard walk along the boardwalk, an E interaction with the paired doors and entry into the shed at 100 HP. The minimap changed to Boat Shed. The first off-centre approach brushed Mooring Pile S_3 and the controller stopped at the closed doors when the test aimed too close. A second pass opened them from farther away. The centred pass reached X 7.92 by the rowboat. The piles, fence posts and hull remain solid. The other four scenes were checked structurally. A separate live AI traversal of every act remains open.

## Hands and contact

Removed the empty-hand presentation driven by speed, stamina, look angle, injury and fear. Ordinary exploration leaves the first-person skin off. Existing cinematic ownership, document readers, equipment poses, axe anchors and pickup return clips remain in charge of their respective interactions. The right arm stays lowered during single-handed contact. Carried props keep their original sockets. Lower swing amplitude, a smaller look response, the existing pocket animation and a raised contact blend reduce abrupt movement.

Daniel's existing rig uses three joints per finger. The revised pose separates thumb, index, pinch, tool and axe closure. The torch uses measured joint directions relative to the barrel, a forearm roll about the grip, and a small lift. The close-up caught an initially obscured barrel. The final recording uses the revised pose. The original skin, sleeves, bandages, materials and voice recordings remain. Animation code does not issue item, reward or story events.

## Paired recordings

Left shows the earlier hand or scene version and right shows the revision. The isolated hand tests hold the new health subsystem constant on both sides. The side-by-side clips use the revised take's game mix where recorded. The test stages starting positions, viewpoints and prerequisites. These are individual Play Mode tests.

| Interaction | Recording |
|---|---|
| Exploration and movement | [Walking](docs/reference-previews/survival/walk.mp4) · [Running](docs/reference-previews/survival/run.mp4) · [Stairs](docs/reference-previews/survival/stairs.mp4) |
| Tools | [Flashlight draw and holster](docs/reference-previews/survival/torch.mp4) · [Axe equip and block](docs/reference-previews/survival/axe.mp4) |
| Physical contact | [Door](docs/reference-previews/survival/door.mp4) · [Fuel can](docs/reference-previews/survival/item.mp4) · [Hiding](docs/reference-previews/survival/hide.mp4) |
| Device and evidence | [Fuse and fuel](docs/reference-previews/survival/device.mp4) · [Key and door](docs/reference-previews/survival/key.mp4) · [Photograph](docs/reference-previews/survival/photo.mp4) |

The route and movement clips use 24 fps, 1280 × 720 per side and a stereo Unity mix. The device, key and photo comparisons use silent 960 × 540 samples at approximately 10 Hz. Timing can differ between runs. The road survey is a silent camera move. Some offscreen captures omit HUD text. The production HUD and guidance were not disabled. The axe clip stages ownership, while the separate grip validation performs the pickup.

## Verification and limits

[Editor checks and input results](docs/reference-previews/survival/checks.txt) · [Health report](LIGHTHOUSE_HEALTH_AND_DAMAGE_SYSTEM_REPORT.md)

The scripted campaign regression passed 34 beats, 29 objectives, six transitions, Retry and the ending. All nine desktop validation groups and 25 route checks passed. Torch grip and light origin passed the 2 mm socket checks. Both axe grips measured 0.000 m offset at reported precision in ready, block and heavy swing. Real input opened the house door, collected fuel and hid Daniel. The normal fuse and fuel test passed repair, partial pour recovery and inventory checks. A separate instrumented baseline close-up pass failed the unsafe-switch feedback assertion. The normal baseline and revised tests passed. Key release, unlocking, photograph protection, checkpoint reload and restored controls passed the investigation test.

These tests do not certify mesh clearance at every finger or camera angle. In particular the torch still partly occludes the fingertips, close-up key framing can be dark, and high-speed interruption may cut a pose short. Check these in real time with varied FOV. No full connected campaign replay, fresh all-seven-device matrix, standalone performance acceptance or human sign-off is claimed for this patch.
