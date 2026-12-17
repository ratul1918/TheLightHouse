"""Run from the Unity project root with ffmpeg and pocketsphinx 5.1.1."""
import csv
import re
import subprocess
from pathlib import Path
from pocketsphinx import Decoder

ROOT = Path("Assets/_Project")
tracks = []
with open("docs/audio/DIALOGUE_MASTER.csv") as source:
    for row in csv.DictReader(source):
        key = row["Dialogue ID"]
        if not (row["Character"] == "Boatman" or key in {"A5_CRANE_LULLABY", "CRANE_LULLABY_FINAL"}):
            continue
        file = Path(row["Runtime Audio"])
        if key == "A5_CRANE_LULLABY":
            file = ROOT / "Resources/Audio/Voice_Crane_ShorelineFarewell.wav"
        data = subprocess.check_output(["ffmpeg", "-v", "error", "-i", str(file), "-ar", "16000", "-ac", "1", "-f", "s16le", "-"])
        words = re.findall("[a-z']+", row["Exact Dialogue"].lower())
        decoder = Decoder(samprate=16000, loglevel="ERROR")
        for word in set(words):
            if not decoder.lookup_word(word):
                decoder.add_word(word, {"crane's": "K R EY N Z", "harrow": "HH AE R OW"}[word])
        decoder.set_align_text(" ".join(words))
        for stage in range(2):
            if stage:
                decoder.set_alignment()
            decoder.start_utt()
            decoder.process_raw(data, full_utt=True)
            decoder.end_utt()
        cues = [f"{p.start}:{p.name}" for w in decoder.get_alignment() for p in w if p.duration>0]
        print(key, len(data)/32000, " ".join(cues))
        tracks.append(" ".join([key, *cues, f"{round(len(data)/320)}:SIL"]))
(ROOT / "Resources/ActorPhones.txt").write_text("\n".join(tracks)+"\n")
