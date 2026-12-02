# Audio license manifest

Reviewed on 2026-12-02. The [asset inventory](audio/AUDIO_ASSET_INVENTORY.csv) records paths, format, channel count, levels and SHA-256 for every audio file under Unity's Assets directory. The rows below cover the identified external recordings and production tools. The production sound library was synthesized locally. No third-party game effects, music, voice recordings or paid voice services were added.

| Legacy recording | Creator and upstream source | License and attribution | Local paths |
| --- | --- | --- | --- |
| Oceanwavescrushing | Luftrum. [Wikimedia source and original recording](https://commons.wikimedia.org/wiki/File:Oceanwavescrushing.ogg) | [CC BY 3.0](https://creativecommons.org/licenses/by/3.0/). Credit Luftrum, link the source and license, and disclose modifications when applicable. Local filename was changed. | Assets/_Project/Audio/Ambience_Ocean_Waves.ogg and Assets/_Project/Resources/Audio/Ambience_Ocean_Waves.ogg |
| Rain and thunder | Caesar. [Wikimedia source](https://commons.wikimedia.org/wiki/File:Rain_and_thunder.ogg) | Author released it into the public domain worldwide, with unrestricted permission where a dedication cannot apply. Keep credit in the project manifest. | Assets/_Project/Audio/Ambience_Rain_Storm.ogg and Assets/_Project/Resources/Audio/Ambience_Rain_Storm.ogg |
| WWS Foghorn | Torsten Nilsson / Work With Sounds. [Wikimedia source and original recording](https://commons.wikimedia.org/wiki/File:WWS_Foghorn.ogg) | [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Credit the creators, link the source and license, and disclose modifications when applicable. Local filename was changed. | Assets/_Project/Audio/Sfx_Lighthouse_Foghorn.ogg and Assets/_Project/Resources/Audio/Sfx_Lighthouse_Foghorn.ogg |
| White noise | Omegatron. [Wikimedia source](https://commons.wikimedia.org/wiki/File:White_noise.ogg) | Public domain on the source page because the waveform has no original authorship. | Assets/_Project/Audio/Sfx_Radio_Static.ogg and Assets/_Project/Resources/Audio/Sfx_Radio_Static.ogg |

Retain this manifest with exported distributions that contain the two CC BY recordings. The Unity ending displays the recording titles, creators and license versions. The existing project history also mentions [Kenney UI Audio](https://kenney.nl/assets/ui-audio), released as CC0. The current named production UI effects were synthesized from the project cues. The history does not identify a shipped file with a traceable Kenney recording, so the inventory does not assign individual WAVs to that pack.

## Voice model and presets

The locally available Kokoro-82M model is released by hexgrad under [Apache 2.0](https://www.apache.org/licenses/LICENSE-2.0). The [official model card](https://huggingface.co/hexgrad/Kokoro-82M) describes production use and records the Koniwa and SIWIS training-data credits. The [official voice list](https://huggingface.co/hexgrad/Kokoro-82M/blob/main/VOICES.md) lists the British English presets used here. The [kokoro-onnx project](https://github.com/thewh1teagle/kokoro-onnx) distributes the version 1.0 model and matching preset bundle, and publishes its wrapper under MIT. Model weights, preset weights and tooling dependencies stay outside the Unity runtime. Only rendered fictional dialogue is shipped.

| Presets | Usage | Output |
| --- | --- | --- |
| bm_fable, bm_george, bf_emma, bm_lewis | Original fictional character casting with existing project identities | Assets/_Project/Audio/Voice/ and the explicit tape treatment in Assets/_Project/Resources/Audio/ |
| bm_daniel, bf_alice, bf_isabella, and alternate combinations of the selected presets | Audition comparison only | tools/audio/reference/auditions/ |

The original cue synthesis recipes and their production paths are listed in [the production index](../tools/audio/production-cues.json). Unidentified retained project WAVs are marked as retained project audio in the inventory. That classification records custody and does not ascribe third-party rights or a creator without evidence.
