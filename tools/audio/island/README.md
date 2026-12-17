# Harrow Rock audio bank

[Credits and licences](../../../CREDITS.md#harrow-rock-sound-effects-and-field-recordings) cover the source recordings, game adaptations and recorded previews. Retain the notices with distribution.

The masters folder contains the original four effects archives and unprocessed excerpts decoded at their source rate into FLAC. Encoding a compressed source to FLAC preserves its decoded samples, including the original compression loss. [SOURCES.csv](SOURCES.csv) lists filenames, source offsets and SHA-256 checksums for these retained files. [DELIVERY.csv](DELIVERY.csv) lists the cue, path, layers and output level. A layer can be a FLAC stem, an archive member stem, a shortened rubberduck `sfx100v2_` name marked `rd_`, or a Stone/Sand foot and take from Fantozzi. Timing is in seconds. Full loop parameters and the chain rhythm are in the renderer.

## Rebuild from the project root

Use Python 3.12 with numpy, scipy and soundfile plus a libarchive implementation of tar with 7z support. The audit also uses PyYAML. Run with Unity closed or automatic asset refresh suspended.

```sh
python3 tools/audio/island/render.py
python3 tools/audio/audit_audio.py docs/audio/AUDIO_ASSET_INVENTORY.csv docs/audio/DIALOGUE_MASTER.csv
```

The installer writes the bank WAVs, Unity import settings, catalog, direct bindings, production checksums and cue sheet. Existing file GUIDs and the serialized paths under SFX are retained. Audio outside this bank is left alone. Run this renderer last if rebuilding historical synthetic sounds. The Unity Import Sounds command preserves the bank’s marked import settings. Run Validate and Export Sound List from TheLightHouse/Audio after reimport.

In a disposable project whose product name ends with ` Subjective QA`, use the Unity batch entry point `TheLightHouse.Editor.SubjectivePlayMode.Run` with `CINEMA_PASS=sound` and then `soundEnd`. Both operate on isolated campaign saves. Keep the mixer in stereo. The optional `soundPanel` repeats the circuit box after the dock handoff. Move each run's folders from `evidence/final-ui-cinematic` to a before or after directory. Each take contains raw little-endian interleaved stereo floats. Use the recorded TAKE rate, never the source asset rate. Run `python3 tools/audio/island/compare.py CAPTURE_ROOT 44100` with pyloudnorm installed for the supplied comparison format. Keep the before and after folders under CAPTURE_ROOT. Confirm all rates in the logs before export.
