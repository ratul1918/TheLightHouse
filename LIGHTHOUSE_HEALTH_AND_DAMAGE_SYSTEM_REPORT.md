# The LightHouse · Health and damage

## What changed

`PlayerHealthState` remains Daniel's single HP authority. The existing maximum is 100. Damage and restoration publish the existing health event. Direct impacts also notify the HUD of direction and severity. The position of an attacking Listener or Grasped is transformed into Daniel's local horizontal plane. The upper edge represents forward, the lower edge represents rear. No world marker is created. Attacker hits within 0.22 seconds share a guard. Bleeding ticks bypass that guard, stop after four seconds at 1.2 HP/s, and reset the safe clock. Crane's authored capture and finale failure still use their existing catch sequence.

`FallDamageSafety` integrates vertical travel inside controller moves only, resets on discontinuities, checks incoming speed at landing and consumes the accumulated drop once. Thresholds below are in metres. Walking off the kill plane keeps the existing safe relocation. The controller still owns landing audio, the landing dip and Daniel's grunt. HP death locks input, lowers the view over 0.4 s where allowed and hands off to DeathScreenUI. Retry prioritizes the saved checkpoint. Camera motion reduction suppresses the new collapse movement.

| Staged drop over the dock | HP remaining in Play Mode | Evidence |
|---|---:|---|
| 1.2 m | 100 | [Low](docs/reference-previews/survival/drop001.jpg) |
| 3 m | 90.35 | [Light](docs/reference-previews/survival/drop003.jpg) |
| 5 m | 78.77 | [Medium](docs/reference-previews/survival/drop005.jpg) |
| 9 m | 49.53 | [Heavy](docs/reference-previews/survival/drop009.jpg) |
| 14 m | 0 | [Fatal](docs/reference-previews/survival/drop014.jpg) |

These samples used the actual CharacterController after positioning it above the dock. The drop test preceded the final collapse animation. Landing probes can resolve slightly above the visible surface. A minimum impact speed of 5 m/s gates the curve. Drops below 2 m are safe. Starting at 2 m the curve interpolates through 5, 15, 35, 75 and 100 HP at 2, 4, 7, 12 and 13 m respectively.

## Recovery and persistence

Each difficulty has an independently serialized profile with the requested 15 s delay, 2 HP/s and 70 HP ceiling. Running and hiding qualify. Hits, active hunts, checks of hiding spots, charges, grapples, advancing Drowned and the active finale hazard reset the clock. The existing threat states define danger. There is no new map-wide hazard volume. Pause, loading, death and cinematics suspend recovery. A checkpoint restore clears the safe clock.

The existing warm meal heals up to 20 HP once per campaign save when injured. Its original story signal and audio remain available. Full health does not spend this benefit. The existing bandage method remains available to its callers. No new inventory items or free repeatable treatment were added. The health system interrupts an open production mini-game on direct damage through its cancellation path.

Mission snapshots include HP, remaining bleed time and the meal flag. Missing HP in an older snapshot defaults to full health. The same snapshot travels in the existing cloud flags JSON. No database schema change is required. The local test carried 90 HP into Act 3, prevented a second meal benefit and restored 90 HP from disk after a hit. Live cloud round-trip of these new fields remains unverified.

## HUD and evidence

The instrument sits beside the noise meter, below stamina. The bar eases toward current HP. Colours change at 70, 35 and 15 percent. A lightweight edge mesh leaves the centre clear. Reduced Flashing suppresses blood. The existing soundscape adjusts breath intensity and its shared heartbeat bed as health changes.

[Before injury UI](docs/reference-previews/survival/hurt005-before.jpg) · [After injury UI](docs/reference-previews/survival/hurt005-after.jpg) · [Injury comparison](docs/reference-previews/survival/hurt.mp4) · [Recovery indicator](docs/reference-previews/survival/regen000.jpg) · [Right impact](docs/reference-previews/survival/right-impact.jpg) · [Meal](docs/reference-previews/survival/meal.jpg)

The silent comparison uses a scripted 88 HP hit and sampled Editor frames. Some camera captures omit overlay text. The staged Act 2 survival test runs through SubjectivePlayMode with CINEMA_PASS=survival in the isolated QA product. It checks pause, timing, safe running, duplicate impacts, hiding, healing ceiling, meal consumption and local checkpoint recovery. A first attempt produced zero movement with queued keyboard input. The rerun used dynamic input updates and measured 4.55 m/s while HP rose from 12 to 13.53 at 15.80 seconds.

[Validation excerpts](docs/reference-previews/survival/checks.txt) · [Stair traversal](docs/reference-previews/survival/stairs.mp4) · [Hand and route evidence](LIGHTHOUSE_HAND_AND_ENVIRONMENT_CLEANUP_REPORT.md)

At 640 × 480 in the Metal batch Editor, 180 critical-health frames measured 16.70 ms median, 16.71 ms P95 and 16.72 ms P99. This short capped run cannot establish sustained 60 FPS at target resolutions. No standalone build or preset change was made. Real enemy attacks from all sides, interrupted healing during a full live chase, injury during every device, normal jump input, all unintended falls, and human comfort and audio acceptance remain open. The injected impact guard test used an attacker transform. The scripted regression covered the canonical capture and Retry flow separately.
