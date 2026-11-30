# Baseline findings

The brief contains example symptoms and supplies no additional reproduction details. The audit used the saved campaign in `pre-repair-backup`.

| Example | Baseline evidence and likely cause |
|---|---|
| Front door ignores E | The front-door leaf exists and has an active box collider. The interactor only casts against solid colliders, and refreshes the prompt only when the component changes. After swinging away from the ray, the leaf has no stationary acquisition target. Actual keypress failure at this door still needs play verification. |
| Stair sticking or camera jitter | The shared layout caps step offset at 0.2 m and slope limit at 38°. Its movement asset uses a 0.3 m radius and 0.04 m skin. The existing clearance probe uses a narrower capsule than the requested one. It reported zero clearance issues but does not measure frame-to-frame camera movement. |
| Missing doors or blocked swing | The lantern balcony leaf is 0.88 × 1.98 m, below the requested opening dimensions. The swing applies a fixed angle without checking nearby geometry or occupants. |
| Sealed cellar | The cellar has a physical door and ramp. Act-specific locks and story triggers must be distinguished from collision failures. The legacy cellar trigger starts above the rebuilt lower corridor. |
| Overlap or floating geometry | The overlap export records candidate bounds intersections and exact penetration where supported. Terrain, trim and blended joints require review before removal. Trigger positions for the lantern and upper rooms still use heights from the older tower. |
| Movement lock persists | The shoreline sequence acquires a movement lock and later releases only the peek limits. Intro and UI also write the same global lock booleans, so release by one system can override another. |
