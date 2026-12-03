# Phase 8 Metal shader variant audit

## Measured compiler behavior

Unity 6000.6.6f1 built the desktop Metal backend. The first current baseline build filtered URP Lit's ForwardLit fragment pass to **704 variants**. It still advanced at 157 seconds, with 33 variants ready. The attempt was stopped under approximately 6.0 GiB of occupied swap so it could be repeated with known matching shader cache data and fewer workers. The result establishes slow compilation under cold-cache memory pressure. It does not establish a deadlock.

The warm baseline reused prior artifacts produced by the same Unity editor on Metal. The Lit fragment pass took **112.75 seconds** for 652 local hits plus 52 compiled variants. That run completed a 231.0 MiB arm64 profiling player. The prior project report’s 640 variants and its separate timings are historical. They are not the current before values. [Cold and warm logs](../reference-previews/phase8-performance/shader-compilation/) · [Unity shader cache documentation](https://docs.unity3d.com/Manual/shader-compilation.html)

## Desktop feature boundaries

- Low retains depth, directional shadows, HDR, weather, transparency and camera post effects. It uses a separate renderer without full-resolution SSAO, omits the opaque color copy, and excludes additional-light shadow maps. Its lights still contribute illumination.
- Medium retains the standard renderer, SSAO, depth, opaque color and punctual shadows. High and Ultra retain the higher-quality renderer and lighting.
- Desktop variants use supported URP filtering with the existing unused-variant and post-process stripping settings. The phase disables Terrain holes and both URP lens-flare capabilities on desktop. The scene audit found mesh terrain, no Terrain component and no URP lens-flare component. The lamp’s custom cone and sprite glow are separate.
- Rendering layers, cookies, fog, transparency, emissive materials, lightmaps and the depth-dependent ocean remain supported. First-person equipment uses different render layers, so the audit retained that feature.
- The ocean shader skips the animated foam calculation only where authored falloff or near-plane fade is zero. Shore depth, foam on the coast and the farewell sea mask remain in the same rendering path.

The renderer and tier union is significant. A keyword disabled on Low may remain compiled for another tier or require a surviving unshadowed combination. A warm pass can compile fewer programs without changing the number of surviving variants. Record both.

The first multi-tier trial reports **1,408** surviving Lit ForwardLit Metal fragment variants, up from **704**. Unity's URP build preprocessor retains additional configurations as the renderer set changes. The trial includes a renderer without SSAO and a different punctual-shadow configuration on Low. The scene audit also found real reflection probes and runtime cookies for the flashlight and beacon, which require their existing shader paths.

The desktop asset audit found 41 serialized LOD fade-mode entries, all set to None. The Crane and shoreline LOD builders set distance thresholds and leave the fade mode at that default. The Drowned code selects detail on its existing groups. The final candidate switches off the unused cross-fade capability on all four desktop pipelines and in the associated quality levels. LOD geometry and distance thresholds are unchanged. This uses URP’s standard stripping path.

| Measured build | Lit ForwardLit Metal fragment variants | Local hits | Compiled | Pass wall time | Full Unity build |
| --- | ---: | ---: | ---: | ---: | ---: |
| Baseline, warmed with matching cache | 704 | 652 | 52 | 112.75 s | 142.703 s |
| First multi-tier trial | 1,408 | 726 | 682 | 1,043.00 s | 1,097.770 s |
| Final candidate, after the trial populated the local cache | 704 | 704 | 0 | 0.05 s | 17.342 s |
| Final candidate, immediate warm rebuild after the profiling sequence | 704 | 704 | 0 | 0.05 s | 16.048 s |

The change halves the multi-tier trial's fragment variants and brings the final count to the original baseline. The final build was a fully cached test. The time comparison includes different amounts of shader cache reuse, so the numbers do not establish cold-build duration. [Build extracts](../reference-previews/phase8-performance/shader-compilation/)

Both 720p players report stripped internal Gaussian and Bokeh depth-of-field shaders and Panini projection during post-pass initialization. The default profile sets depth of field to Off and Panini distance to zero. The optimized player also reports the intentionally excluded screen-space and data-driven lens flare passes. The tested scene screenshots show the authored lamp and lighting props. The startup diagnostics and complete material acceptance are distinct checks. [Player diagnostic extracts](../reference-previews/phase8-performance/standalone/) · [Unity scene renders](../reference-previews/phase8-performance/visual-comparison/README.md)
