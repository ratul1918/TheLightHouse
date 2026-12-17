# The LightHouse Asset Credits

| Asset | Source | License | URL | Date added |
|---|---|---|---|---|
| Lamp beam cone, cookie/glow, fog and silhouette materials | Generated in-project by `ApplyGraphics1` | Original project asset | — | 2026-10-30 |
| Game Icons (selected HUD/menu icons) by Kenney Vleugels | Kenney | CC0 1.0 | https://kenney.nl/assets/game-icons | 2026-11-02 |
| UI pack, input prompts, interface sounds, and Kenney Future fonts by Kenney Vleugels | Kenney | CC0 1.0 | https://kenney.nl/assets | 2026-11-02 |

Credit text: UI assets and fonts by Kenney Vleugels, released under CC0 1.0.

Add every third-party art, texture, model, font, audio file, shader, and tool before it enters a playable build. Preserve the creator's requested attribution wording.

Every credited asset must also pass the import and runtime limits in `docs/performance-budget.md`; licensing approval does not override the 8 GB budget.

## Reference visual pass — 2026-11-03

Original procedural salt plaster, timber, iron, slate and coastal scrub textures; original house, radio desk, barrels, spiral treads and lantern gallery geometry: created for The LightHouse in this repository. Source: `ReferenceSurfaceLibrary.cs` and `ReferenceVisualPass.cs` (local source; no external download URL or third-party license). The three user-provided WhatsApp screenshots are visual references only and are not distributed as game assets.

## Interior v2 and High-Quality Look — 2026-11-08

Original modular interior kit prefabs, continuous ramp staircases, subterranean vaulted cellar corridor, secret room complex with functional rotating reel-to-reel transmitter (`ReelRotator`), packed Metallic-Smoothness PBR Lit materials, reflection probe arrays, and validation test suite: created for The LightHouse in this repository. Source: `InteriorKit.cs`, `InteriorKitBuilder.cs`, `InteriorLayoutBuilder.cs`, `InteriorSettings.cs`, `LightingAndAtmospherePass.cs`, `LevelPreviewCapture.cs`, `InteriorValidation.cs`, and `ReelRotator.cs`.

## Voice System & Sound Architecture — 2026-11-09

Original voice data architecture (`VoiceLine`, `VoiceDatabase`, `VoiceSpeaker`), decoupled `VoiceManager`, audio ducking system, studio recording script, casting documentation, and multi-act voice validation suite: created for *The LightHouse* in this repository.
Source: `Assets/_Project/Scripts/Voice/` and `Assets/_Project/Scripts/Editor/`.

Recommended external audio references and verified production asset specifications:
- Dialogue Architecture & Subtitle Management: *Dialogue System for Unity* (Pixel Crushers) & *Master Audio - AAA Sound Solution* (Dark Tonic Inc).
- Character Reactions & Foley Breathing (Daniel Hale): *Male Voice, Breaths, and Grunts FX* & *Horror Foley & Movement*.
- Creature Vocals & Respirations (Thomas Crane & The Drowned): *Horror Voices, Screams, and Death Rattles* & *Ghostly Whispers & Spectral Ambience*.
- Vintage Radio & Tape Noise (Marta & Hidden Recorder): *Vintage Radio & Walkie-Talkie Static SFX* & *Analog Tape & Recorder Foley*.
- Maritime Lullaby & Acoustic Resonance: *Maritime Sea Shanties & Nautical Music Pack*.
- Development placeholders generated locally using macOS built-in speech synthesis system (`say` / `afconvert`).

## Spatial sound design — 2026-11-26

The procedural SFX and ambience placeholders are original project assets synthesized locally by the audio editor tooling. Delivery filenames and cue descriptions are in [the sound list](docs/audio/sound-list.md). Add source and license information when a placeholder is replaced with third-party audio.

## World repair geometry

The repaired cottage facade, thresholds, timber connectors, and lantern ceiling reuse project materials credited above. Unity generated the navigation meshes and QA views from the project scenes.

## Maritime interface typography

- Cinzel by Natanael Gama and the Cinzel Project Authors, SIL Open Font License 1.1. [Upstream license](https://github.com/google/fonts/blob/main/ofl/cinzel/OFL.txt)
- Inter by the Inter Project Authors, SIL Open Font License 1.1. [Upstream license](https://github.com/google/fonts/blob/main/ofl/inter/OFL.txt)
- Cormorant Garamond by Christian Thalmann and the Cormorant Project Authors, SIL Open Font License 1.1. [Bundled license](Assets/_Project/Fonts/CormorantGaramond-OFL.txt)

## Harrow Rock sound effects and field recordings

The game and comparison recordings use edits of the following works. Edits include excerpting, filtering, pitch and level changes, loop joins, layering and conversion to game formats. The [source register](tools/audio/island/SOURCES.csv) and [cue sheet](tools/audio/island/DELIVERY.csv) identify the retained material and adaptations.

Under [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/)

- [Thunder / Lightning Ambience – Field Recording](https://opengameart.org/content/thunder-lightning-ambience-field-recording) by Gregor Quendel. Three storm excerpts adapted into outdoor and interior thunder.
- [Rain on Window Loop](https://opengameart.org/content/rain-on-window-loop) by alxl. Adapted into indoor rain, glass and window contact layers.

Under [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/)

- [Sea and river wave sounds](https://opengameart.org/content/sea-and-river-wave-sounds) by RandomMind, used for hull wash, swell and shore movement.
- [Park ambiences](https://opengameart.org/content/park-ambiences) by Thimras, used for wind and moving foliage.
- [AMB Rain Loop 2](https://opengameart.org/content/amb-rain-loop-2) by XeonFolf (Kresiek The Furry), used for weather and receiver textures.
- [Solo Seagull Sound Effects](https://opengameart.org/content/solo-seagull-sound-effects) by Rango Mango.
- [100 CC0 metal and wood SFX](https://opengameart.org/content/100-cc0-metal-and-wood-sfx) and [100 CC0 SFX #2](https://opengameart.org/content/100-cc0-sfx-2) by rubberduck.
- [50 RPG sound effects](https://opengameart.org/content/50-rpg-sound-effects) by Kenney.
- [Fantozzi’s footsteps](https://opengameart.org/content/fantozzis-footsteps-grasssand-stone) by Fantozzi, shared by qubodup.
