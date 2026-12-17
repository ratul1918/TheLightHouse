# Stealth HUD checks

Captured in Unity 6000.6.6f1 Play Mode at 1280 × 720 on Metal. The test controlled Daniel using the Input System on the dock in Act 2. The measured values are routed acoustic radii in metres. They include surface variation. They are independent of the user's audio volume.

| Input | Radius sampled | HUD |
|---|---:|---|
| [Stationary](idle.jpg) | No new pulse | QUIET |
| [Walk](walk.jpg) | 5.65–6.32 | NORMAL |
| [Sprint](run.jpg) | 11.45–12.60 | LOUD |
| [Crouch and move](crouch.jpg) | 2.00–2.41 | QUIET |
| [Controlled pulse with hearing disabled](danger.jpg) | 22 | Too loud — slow down |

The danger check used the production player emitter at a controlled radius. No AI registration was recorded. Once the pulse decayed the display returned to QUIET. The meter uses one procedural graphic for its bars and waveform and reuses two text labels. The 60 FPS target was not benchmarked.

The Editor release validation passed all nine groups including movement and AI, the 34 campaign beats, saves and audio. Unity logged an Editor SearchDatabase indexing exception during Play Mode startup. The fixtures continued.

## Act 3 hearing

The [confirmation capture](detection.jpg) uses the emergency dynamo and an actual Crane hearing callback. The Play Mode test starts with Crane on the lower stairs and moves him to a reachable test location near the crank for the positive hearing check. A separate contact placement exercises the catch and Retry flow. The fixture changes no scene placements or hearing parameters in production.

The first test incorrectly required detection from the initial lower stair placement about 27.5 m away. A regular full crank has a 20 m radius before storm masking. Climbing can also result from a patrol waypoint. The regression now checks routed crank noise and navigation separately from confirmed hearing.
