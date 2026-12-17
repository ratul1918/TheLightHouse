# Cinematic voice cue sheet

All spoken lines selected for this pass have existing project audio. No new take is required for progression. This sheet identifies the files and direction for a pickup if a source is lost or replaced. Durations are source WAV lengths rounded to hundredths of a second. Use the [dialogue master](DIALOGUE_MASTER.csv) for paths and the [production report](../../LIGHTHOUSE_VOICE_ACTING_AND_AUDIO_REALISM_REPORT.md) for the current synthesized cast. Check routing, distance and subtitle timing by ear in game.

| Scene and intended trigger | Character and dialogue | Emotion and delivery | Seconds | Required file |
| --- | --- | --- | ---: | --- |
| Act 1 ferry, 8.45 s | Boatman — Crane's missed three weeks of calls. Could be the set. Could be worse. | Tired, practical. Let the last clause hang. | 5.41 | A1_BOAT_001.wav |
| Act 1 ferry, 14.40 s | Boatman — Light the lamp before dark. And if you hear singing—don't answer it. | Warn him quietly. Leave space before the last four words. | 5.72 | A1_BOAT_002.wav |
| Act 1 ferry, 31.39 s | Daniel — When do you come back? | Uneasy. Keep it short and close. | 1.51 | A1_DAN_BOAT_001.wav |
| Act 1 ferry, 35.57 s | Boatman — Morning. If the light's on. | Dry answer after the pause. | 2.30 | A1_BOAT_003.wav |
| Act 1, first light | Marta — There. Now keep it fed. | Cool approval, through the radio. | 1.70 | A1_MARTA_003.wav |
| Act 4, inspecting the print after A4-B04 | Daniel — That child is me. | Recognition takes his breath away. | 2.24 | A4_DAN_PHOTO_REACT.wav |
| Act 4, memory before A4-B05 | Daniel — Crane... the thing in the keeper's coat... is my father. | Hesitate. Lower the voice as he understands. | 4.92 | A4_DAN_FATHER_REVEAL.wav |
| Act 4, A4-B05 | Daniel — He kept turning me toward the boat shed—away from the water. | Let the new understanding settle. | 3.91 | A4_DAN_HERDING_REVEAL.wav |
| Act 5, shoreline entry after dawn | Daniel — You kept me from the water. | Gratitude shading into grief. | 2.28 | A5_DAN_SHORE_001.wav |
| Act 5, after Daniel | Thomas — (Crane hums, steady now) | Hold the tune steadily. No spoken words. | 4.60 | CRANE_HUM_04.wav |
| Act 5, after the hum | Thomas — Time for us to leave her... | Sing softly and let the last word fall away. | 2.48 | Voice_Crane_ShorelineFarewell.wav |
| Act 5, boarding after A5-B05 | Boatman — Sit down. We leave Harrow Rock behind. | Matter of fact, with room for silence. | 3.43 | A5_BOAT_DEPARTURE.wav |

The shoreline component prioritizes the Resources farewell take over the catalog entry A5_CRANE_LULLABY.wav. Ferry timings use the default 48-second crossing. The queue respects earlier lines that are still playing. If a clip is unavailable, the same subtitle line runs on its bounded fallback timer. The generator sputter is a sound caption. The human memory has no invented line for Thomas. Keep Daniel's relationship to Crane out of the ferry recording.
