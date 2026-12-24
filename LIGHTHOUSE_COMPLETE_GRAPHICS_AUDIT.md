# The Lighthouse — graphics audit

## Sources and scope

Reviewed the 90-image Desktop screenshot pack as contact sheets, the prior five-act footage, earlier HUD, pacing and checkpoint reports, and new Play Mode samples. The project inventory included 398 C# files, 193 materials, 81 prefabs, 88 FBX files, 11 shaders and six scenes under Assets/_Project before the new wind component. Source inspection focused on rendering, actor presentation, scene assembly, devices and persistence. The automated scene scan covered all acts. This is not a line-by-line certification of every asset or dependency.

## Before editing

The project runs URP in Unity 6000.6.6f1. QualitySettings selects pipeline assets, even though GraphicsSettings has a null default. Act 1 serializes 68° field of view, 0.15 m near clip, post processing enabled and three reflection probes. The Mac URP asset specifies 0.90 scale, 2048 main and 1024 additional shadow maps, a 35 m shadow distance and SRP batching. Low uses 0.75 and 24 m. Ultra uses 1.0 and 65 m. Game settings can override scale at runtime. Texture streaming is disabled in the serialized quality tiers. No migration, new preset, planar reflection or blanket increase in texture budgets was warranted.

The pre-edit camera run recorded the crossing through the first three acts, including three stair catches and two successful Retry returns. CPU and allocation samples were collected in that run. Batch mode rarely renders a camera without explicit capture, so its ordinary waiting frames cannot establish frame rate. See the separate forced-render probes in the overhaul report. Earlier footage supplies additional comparison frames for later acts.

## Findings and responses

| Area | Observation | Intervention |
|---|---|---|
| Tower | A recurring bright mineral patch was recognizable through the spiral. World projection and the shaft atlas use different tangent frames. | Retain the shaft UV layout. Blend horizontally displaced albedo and normal detail with a world-space deposit mask. Preserve original roughness and AO masks. |
| Ground | Damp and dry areas had similar colour and distant normal noise. | Modulate the existing habitat, soil and tide inputs. Reduce distant normal amplitude. No collision edits. |
| Water | The distant sea held excessive fine ripple detail and shore contact broke up weakly. | Reduce distant chop, increase contact foam and add weather-dependent crest breakup. Existing tide, depth and farewell masking remain. |
| Rain | Long parallel lines remained visible inside the lantern room. | Treat rain particles and window rivulets separately. Preserve roof checks, clearing under cover, particle limits and accessibility scaling. |
| Interior | Warm practicals clipped bright masonry while shadowed passages lost colour. | Soft highlight compression in shared island lighting, sky and ground separation, cooler work spaces and warmer reading lights. |
| Characters | The supplied Act 3 images 07 and 08 show the eye nearly inside Crane. Baseline catches exposed a section of hair, cheek and coat. | Guard separation using the animated head. Move the visual hierarchy and permit collision-limited recoil. Leave agent logic unchanged. |
| Equipment | The axe was nearly edge-on. Hands covered lower device text. | Compare alternate grip axes, move the seated assembly and suppress hands when a device covers the screen. |
| Checkpoints | The prior implementation already had versioned snapshots and atomic local writes. A delayed cloud response or retained conflict callback could still act on replaced state. | Guard the session, selected slot, profile, snapshot identity and version, plus single-use conflict resolution. |

## Asset audit

IslandSurfaceValidation inspected 2,964, 2,955, 2,983, 2,999 and 3,036 mesh renderers respectively. It checked shared material and shader references, coastal assignments, waterline and library texture import rules. The checked library uses compressed mipmapped textures of up to 1024 px, linear masks and appropriate normal-map imports. See [surface checks](Logs/ArtQA/regressions.txt) and [map inventory](Logs/ArtQA/maps.txt). These checks do not assess every hero mesh or every UV seam. Repeated additional-light shadow atlas downscaling and Editor indexing warnings were observed. Full shader GPU timing and packaged-player memory residency remain open.

No new character generation, external stock photographs, texture downloads or model conversions. The approved photo remains in place. No new Tripo asset is currently justified by the observed camera failure. Detailed oral geometry, eyelid closure, beard cards, shoulder weights and distant LOD transitions still need a dedicated rig review.
