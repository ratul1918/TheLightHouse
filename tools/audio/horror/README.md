# Horror sound set

How the sounds were made. The finished clips are in `Assets/_Project/Audio` and `Assets/_Project/Resources/Audio`.

- `act.py` and `dan.py` performed the takes with Qwen3-TTS (Apache 2.0), run locally. The takes that are used are in `takes/`, so the model is only needed for new lines.
- `shape.py` turns each take into one of the five Drowned, `crane.py` into Crane or Daniel, `last.py` makes whispers and wet breaths.
- `sing.py` holds the tune and words of *Leave Her, Johnny* (traditional) and bends a spoken take onto the notes with the WORLD vocoder. `shanty.py` makes the versions.
- `score.py` plays the music from VSCO 2 Community Edition and VCSL (both CC0).
- `scream.py` cuts Daniel's screams and cries of pain from "Man screaming" by Archeos, a CC0 recording (https://freesound.org/s/325548/).
- `house.py` slows down CC0 recordings of wood, hinges and metal.
- `install.py` copies everything over the game's clips and keeps every GUID.

The scripts expect a working folder with `src/`, `VSCO-2-CE/`, `VCSL/`, `groans/` and the takes as WAV in `a/`, `t/` and `d/`. Run them from it.
