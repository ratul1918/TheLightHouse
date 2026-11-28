# Asset Policy

## Allowed licenses

- CC0/public-domain assets.
- CC-BY assets when the exact attribution is recorded in `CREDITS.md` and shipped with the game.
- Purchased assets with a license that explicitly permits commercial game distribution by this project.
- Original assets made for *The LightHouse*.

Do not use non-commercial, no-derivatives, unclear, scraped, or attribution-free copies of assets whose original license cannot be verified. Record the asset name, original source, license, URL, and date added before committing it.

## Budgets

- The strict limits live in `docs/performance-budget.md` and apply to every imported asset.
- Environment and hero textures: maximum 1K; never 4K.
- Small props and repeated set dressing: 512 or lower. Skyboxes/HDRIs may use up to 2K.
- Prefer packed masks, shared trim sheets, material instances, mipmaps, and texture compression.
- The 14+ Drowned share an instanced material, stay under 5k triangles at LOD0, provide two LODs, and keep only about four full-detail figures near the player.
- Transparent fog and beam geometry must remain sparse and layered deliberately to control overdraw on Apple Silicon.

Validate licenses before download and profile representative scenes on the target MacBook Air M3 before increasing any budget.

## Voice & Audio Asset Policy

- All voice clips must be formatted as 16-bit PCM WAV (or Vorbis compressed at 0.40 quality).
- Sample rate: 44,100 Hz. Force to Mono = true.
- Memory Load Type:
  - Clips < 6.0 seconds: `CompressedInMemory` with `PreloadAudioData = true`.
  - Clips >= 6.0 seconds: `Streaming` with `PreloadAudioData = false`.
- Audio peaks must not exceed -0.1 dBFS (no digital clipping). Target dialogue RMS range: -20 dBFS to -16 dBFS.
- Silence lead/trail trimming: < 150 ms silence padding before speech onset or after decay.
- Placeholder voices generated via local macOS `say` utility must be tagged `isPlaceholder = true` and tracked separately until replaced with studio cast recordings.

## Spatial sound deliveries

- Use the exact relative paths in [the sound list](audio/sound-list.md). Run **TheLightHouse → Audio → Import Sounds** after replacing a file. The menu binds imported clips and applies Vorbis quality 0.4. Long beds stream and most one-shots use compressed-in-memory. Music and 2D ambience may remain stereo.
- The placeholder generator uses local synthesis. The manifest records each generated file and its checksum. A replacement with different contents is treated as a delivered recording. Keep protected dialogue and existing character recordings in their current locations.
- Track WAV, OGG and MP3 deliveries under the new SFX, Ambience and Music directories with Git LFS. Install Git LFS and run `git lfs install` before staging deliveries. Replace placeholders and update credits before release.
