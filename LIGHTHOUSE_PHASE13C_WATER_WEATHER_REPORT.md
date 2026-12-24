# Phase 13C • Water and weather

[Silent comparison gallery](LIGHTHOUSE_PHASE13C_GALLERY/index.html) · [Timing and verification](LIGHTHOUSE_PHASE13C_REGRESSION_REPORT.md) · [Asset sources](LIGHTHOUSE_PHASE13C_FREE_ASSET_MANIFEST.md)

## What changed

The existing Open Sea nearshore grid has 7,648 triangles. Its Harrow Surf material uses wave amplitude 0.13 and speed 1.05. The original ocean already had three displaced wave bands, a sampled bed, a depth fade, contact foam and a hull cutout. The displacement derivatives had little effect on the final lighting. The original dawn and midday water stayed similarly blue.

[HarrowSea](Assets/_Project/Shaders/HarrowSea.shader) now carries displaced slopes and compression into the fragment shader. The 24, 14 and 6 metre bands cross at different headings. Gust drift moves surface detail. High-frequency normals fade with distance. The reflection uses ambient sky lighting and fog with a Schlick water reflectance of 0.0204 at normal incidence. Channel-dependent transmission separates dark deep water from the shallows. Compression, ripple breakup and the existing depth and bed tests determine breaking foam and backwash at rocks, timbers and thin pier supports. The shoreline and submersion masks remain in use.

[Boatman](Assets/_Project/Scripts/Story/Boatman.cs) supplies the keel, heading and filtered travel speed. Bow foam and two trailing arms decay when the boat stops. [FerrySwell](Assets/_Project/Scripts/Environment/FerrySwell.cs) reads the same material and approximates the shader bands and shelter at the keel. The camera shares the seat but allows less roll than the boat. The arrival settles to its original mooring, and outgoing travel continues beyond the initial departure. Global wake state clears on retirement. No additional rigidbody drives the player or the boat.

## Campaign and weather

[AtmosphereController](Assets/_Project/Scripts/Environment/AtmosphereController.cs) keeps the existing campaign phase, checkpoint restoration and storm response. The blended weather feeds sea energy, gusts, cloud drift, vegetation, rain, wetness and mist. Wind integrates over elapsed time so a gust does not suddenly move a whole texture. Reloading restores the phase. Individual droplets, wave phases and flash times are transient.

| Act | Review target | Evidence |
|---|---|---|
| 1 | Sheltered crossing, morning sky on ripples, dock contact | Ferry, daylight cove and pier |
| 2 | Darkening water and growing wind | Campaign night watch |
| 3 | Stronger whitecaps, wind-driven rain, wet stone and restricted sightlines | Storm cove, pier, courtyard, shelter and strike |
| 4 | Sustained mist with easing weather | Campaign cellar and exterior route |
| 5 | Severe pre-dawn water, retreat and quieter warm reflections | Dawn, farewell and departure |

[ReferenceRain](Assets/_Project/Scripts/Environment/ReferenceRain.cs) varies size, velocity and lifetime around the camera. Existing quality and reduced-effects multipliers bound emission. Up to 320 rain particles and 24 short impact particles are allowed. Impacts sample nearby surfaces and check cover above the hit. Shelter clears stale particles. The existing rain and thunder audio events retain their owners. Impacts produce no new noise stimulus. [StormController](Assets/_Project/Scripts/Environment/StormController.cs) shapes the discharge into one flash and decay while preserving delayed thunder, flash reduction and the AI masking interval. Ground film and wet-surface streaking reuse existing materials.

## Review findings and limits

The warm reflected horizon is most visible in the dawn pair. The inner storm cove is very dark between beacon sweeps. A follow-up change lowered the breaking threshold in rough water and raised the diffuse contribution from spray. Inspect on a calibrated display, particularly the pier shadows. The sheltered viewpoint sees much less swell than offshore. Severe weather intentionally obscures distant forms.

Reflection approximates the sky and direct lights. It cannot mirror moving silhouettes like a planar pass. The hull model samples the keel without a CPU copy of the seabed. Hull spray is represented by broken foam, without ballistic droplets. The wave mesh has no gameplay authority over flood height, drowning, triggers or navigation. Local splash samples do not simulate water accumulation or per-garment absorption. Roof edges, sloped overhangs, cloth darkening, shallow intersections and distant aliasing remain visual review items.
