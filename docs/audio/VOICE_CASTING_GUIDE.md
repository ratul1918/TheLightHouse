# Voice casting and production

## Selected continuity cast

| Character | British English voice and speed | Direction |
| --- | --- | --- |
| Daniel Hale | bm_fable, 0.92 | Close, tired and practical. Let brief silences carry fear. Reserve strain for physical work and the revelation. |
| Boatman | bm_george, 0.86 | Weight the warning evenly. Treat the last departure line as routine after an exhausting night. |
| Marta | bf_emma, 0.94 | Precise and unhurried in both radio and tape. Keep consonants intelligible under band-limiting. |
| Thomas Crane | bm_lewis, 0.80 | Low and deliberate. The existing humming and shoreline vocal carry his identity through the farewell. |
| The Shallows | Original spectral synthesis | Several waterlogged tones and breaths with distance and restraint. |

The audition set has three options per spoken character. The selected presets retain the earlier cast, which avoids a voice change between new and retained lines. The automated comparison checked the common lines for recognizability. All three Daniel and Crane auditions returned the expected words. The Marta auditions preserved the words with punctuation differences. The selected Boatman audition was misrecognized at the short final phrase. The retained production take of that line produced the expected words in a separate recognition test. The audition result remains a human listening check. Widely subjective qualities such as age, regional authenticity and emotional delivery remain open for listening review. [Audition WAVs and transcript](../../tools/audio/reference/)

## Delivered dialogue

The [dialogue master](DIALOGUE_MASTER.csv) contains the stable IDs, actual source cues, exact dialogue/subtitles, take locations and slot status. Two previously unmatched live spoken variants now have local takes. The canonically shared Marta greeting has one clean master and separate radio and tape treatments. Existing scene authorities and exact story text continue to select playback. The cellar hum caption points to the already playing hum rather than starting another voice.

The clean masters are 24 kHz, 24-bit mono. The runtime takes are 24 kHz mono PCM with leading and trailing breathing space. Dry processing uses a 75 Hz high-pass, a 9.8 kHz low-pass and RMS/peak bounds. The radio pass uses a 260–4050 Hz band, and the tape uses a 175–5300 Hz band with a light time-varying flutter. Both use gentle saturation. Tuning static, tape hiss and reel movement are independently controlled cues. Source resolution stays native.

Crane's alternate-form breath derives from his existing normal inhalation with two down-pitched layers, wet noise, short seam blending and a constrained upper band. The effect is selected only after the existing actor has applied the alternate visual. The reveal configuration remains the existing campaign decision.

## Local reproduction

Run tools/audio/voice_production.py with the local Kokoro v1.0 ONNX model, preset bundle and a destination outside Assets. Add --install to update the actual production takes. The score and effects can be recreated with tools/audio/sound_design.py. The settings and profile curves are declared in the scripts. Python requirements are kokoro-onnx, NumPy, SciPy and soundfile. The inventory exporter also uses PyYAML.

The render used kokoro-onnx 0.5.0.

| Input | SHA-256 |
| --- | --- |
| Kokoro ONNX | `6e742170d309016e5891a994e1ce1559c702a2ccd0075e67ef7157974f6406cb` |
| Voice preset bundle | `bca610b8308e8d99f32e6fe4197e7ec01679264efed0cac9140fe9c29f1fbf7d` |

Audition recognition used an available offline English Whisper model. The two new exact lines and the tape greeting decoded with the expected words, allowing punctuation differences.
