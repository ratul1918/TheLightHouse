# Keeper interface previews

These images were captured in Unity Play Mode. The campaign and menu use the project cameras. The lantern-room layout tests use a positioned preview camera and sample objective, room, noise, lamp, stamina and repair events so that the visible elements can be checked together. The mini-game screens show the actual Showcase and Fuel Flow after selection and Start.

| Campaign | Devices |
| --- | --- |
| ![Menu with Continue selected](new-menu.jpg) | ![Seven selectable devices](new-showcase.jpg) |
| ![Arrival title and inventory notification](new-title.jpg) | ![Fuel Flow instructions](new-challenge.jpg) |
| ![Objective at the dock](new-dock.jpg) | ![Fuel Flow in play](new-active.jpg) |
| ![Lantern HUD at 1280 × 720](new-action.jpg) | ![Lantern HUD at 1024 × 768](new-action-small.jpg) |

## Checks

- A 600-frame stride simulation at 60 Hz and 4 m/s produced 31 contacts in each mode. Peak visual offset was 0.0191 m with bob enabled. With reduced motion the offset stayed at zero.
- The Act 1 fuse-box cover moved 100 degrees and returned to within one degree of its closed pose.
- The Showcase displayed all seven boards. Fuel Flow opened and accepted Start.
- The Act 2 Play Mode regression passed all seven beats, including footprint inspection, pursuit and hiding.

These checks cover presentation, timing and limited interactions. They do not establish standalone frame pacing, human camera comfort or a full campaign playthrough.
