# Voice casting and production

The [dialogue master](DIALOGUE_MASTER.csv) assigns each line, its performance direction, subtitle, trigger and destination. Use the [comparison sheet](VOICE_COMPARISON.csv) for duration, peak, loudness and automatic transcription. Audition the [listening room](../reference-previews/voice-realism/index.html) with a human listener before signing off.

| Role | Voice reference | Direction |
| --- | --- | --- |
| Daniel Hale | A4_DAN_FATHER_REVEAL | Give the opening question to the man beside him. Spend less breath as danger builds. Leave a real break before acknowledging his father. Check the separately directed generator strain against his usual voice. |
| Boatman | A1_BOAT_002 | An older ferry worker. Keep the warning private. Wait before “don’t answer it.” On the return trip let exhaustion settle into routine. |
| Marta | A1_MARTA_001 | A clear, practical operator. Give Daniel the instructions as if every second matters. Use the identical arrival take for the hidden tape. |
| Thomas Crane | A5_CRANE_LULLABY | Keep the familiar hum. His last words should fall away as breath fails. The current reading is closer to speech than sustained singing. |
| Drowned | Waterline breath bank | Use breaths with a low moving resonance and uneven tails. Keep the original lure distinct. |

## Reproduction

The current clean mono sources are in [masters](../../tools/audio/performances/masters). They are 24 kHz PCM24. Preserve the original pitch and speech resolution. The project uses 24 kHz PCM16 imports, including separate treatments of the tape. The former Kokoro tool and earlier references are historical. Running the old installer would replace current performances.

From the project root, rebuild the installed WAVs from the selected masters in this order. These commands write to the production asset paths.

```sh
python3 tools/audio/performances/master.py
python3 tools/audio/performances/foley.py
python3 tools/actor-performance/align.py
python3 tools/audio/audit_audio.py docs/audio/AUDIO_ASSET_INVENTORY.csv docs/audio/DIALOGUE_MASTER.csv
python3 tools/audio/performances/verify.py
python3 tools/actor-performance/check_faces.py docs/reference-previews/voice-realism
```

Use Python 3.12 with NumPy, SciPy, soundfile, pyloudnorm, PyYAML, PocketSphinx 5.1.1 and FFmpeg including ffprobe. The last two checks use the delivered captures. Recapture the relevant scenes and replace the cue sheet and traces after changing the cast. Update the production cue hashes when changing effects.

## New auditions on Apple Silicon

The generation tool uses mlx-audio 0.6.12 with MLX. Set LIGHTHOUSE_AUDIO_WORK to a local folder containing the following model directories. Use a fresh folder for auditions or move previous raw WAVs aside. The tool skips existing raw takes and leaves selected masters intact.

| Folder | Local model | Revision |
| --- | --- | --- |
| 1.7B-VoiceDesign | [MLX VoiceDesign](https://huggingface.co/mlx-community/Qwen3-TTS-12Hz-1.7B-VoiceDesign-4bit) | 5c390979e4b93af5f2932f90742ca99c7dd04687 |
| 0.6B-Base | [MLX Base](https://huggingface.co/mlx-community/Qwen3-TTS-12Hz-0.6B-Base-4bit) | 0d6bb6fe33f92d47a507e23b9148940e8366ab5b |

```sh
python3 tools/audio/performances/generate.py cast
python3 tools/audio/performances/generate.py lines
```

Playback is entirely offline. A new performance can differ across model and library revisions. The hand-picked masters remain authoritative. The silence edits for Daniel, the isolated breath sample boundaries, and the farewell tempo in the mastering tools are specific to these takes. Review them again for pickups.
