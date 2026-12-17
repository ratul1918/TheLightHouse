"""Inventory Unity audio and export exact authored voice and caption assignments."""
import argparse
import csv
import hashlib
import json
from pathlib import Path
import re
import unicodedata

import numpy as np
import soundfile as sf
import yaml

ASSETS = Path("Assets/_Project")
NAMES = ("DanielHale", "Boatman", "Marta", "ThomasCrane", "TheDrowned")
VOICES = ("Qwen3 Daniel", "Qwen3 Boatman", "Qwen3 Marta", "Qwen3 Thomas", "Layered breath")
RETAINED = {"CRANE_DRAG_STEP", "REACT_DAN_CRANK_EFFORT", "REACT_DAN_LANDING", "DROWNED_LURE_SUNG"}


def performance(line):
    key = line["lineId"]
    if key in RETAINED:
        return "Existing project effect"
    if key.startswith("CRANE_HUM"):
        return "Original melody with breath"
    if line["text"].startswith("("):
        return "Layered breath"
    if key == "A3_DAN_GEN_RESTART_GUIDANCE":
        return "Qwen3 Daniel (distress direction)"
    return VOICES[line["speaker"]]
PROFILES = ("Dry speech", "Radio", "Tape", "Spatial hum", "Sung vocal", "Spectral whisper", "Reaction")
ALIAS = {"Daniel": 0, "Boatman": 1, "Marta": 2, "Thomas Crane": 3, "The Drowned": 4,
         "Marta (recording)": 2, "Harbor Board Recording": 2}
BEATS = {
    "A1_BOAT_001": "A1-B01", "A1_BOAT_002": "A1-B02", "A1_BOAT_003": "A1-B02",
    "A1_DAN_BOAT_001": "A1-B02", "A1_DAN_001": "A1-B03", "A1_DAN_002": "A1-B04",
    "A1_DAN_MEAL_FIND": "A1-B04", "A1_MARTA_001": "A1-B04", "A1_MARTA_REASSURANCE": "A1-B05",
    "A1_MARTA_REASSURANCE_FULL": "A1-B05", "A1_MARTA_002": "A1-B05", "A1_MARTA_003": "A1-B06",
    "A2_DAN_TRACKS_WET": "A2-B03", "A2_DAN_WINDOW_SEE": "A2-B05", "A2_DAN_DOOR_KNOCK_REACT": "A2-B06",
    "A3_DAN_GEN_FAIL": "A3-B01", "A3_DAN_GEN_FLOOD": "A3-B05", "A3_DAN_GEN_RESTART_GUIDANCE": "A3-B05",
    "A3_DAN_LANTERN_CRANKONLY": "A3-B02", "A3_DAN_STORM_END": "A3-B09",
    "A4_DAN_TAPE_REVEAL": "A4-B03", "A4_DAN_RECORDING_REACT": "A4-B03",
    "A4_HARBOR_BOARD_LEDGER": "A4-B03", "A4_MARTA_RECORDING_SHORT": "A4-B03",
    "A4_DAN_LEDGER_FIND": "A4-B04", "A4_DAN_PHOTO_REACT": "A4-B05", "A4_DAN_FATHER_REVEAL": "A4-B05",
    "A4_DAN_PHOTO_FIND": "A4-B05", "A4_DAN_HERDING_REVEAL": "A4-B05",
    "A4_DAN_SACRIFICE_REVEAL": "A4-B06", "A5_BOAT_FINALE": "A5-B05",
    "A5_BOAT_DEPARTURE": "A5-B05", "A5_CRANE_LULLABY": "A5-B05",
    "A5_DAN_SHORE_001": "A5-B05", "CRANE_HUM_04": "A5-B05", "CRANE_LULLABY_FINAL": "A5-B05",
}
PATTERN = re.compile(r'(?:new\s*(?:DialogueLine\s*)?|Speak\s*)\(\s*"([^"]*)",\s*"((?:[^"\\]|\\.)*)"')
GUID = re.compile(r"^guid:\s*(\w+)", re.M)


def yaml_body(path):
    return yaml.safe_load("\n".join(path.read_text().splitlines()[3:]))["MonoBehaviour"]


def write_rows(path, fields, rows):
    with path.open("w", newline="", encoding="utf-8") as output:
        writer = csv.DictWriter(output, fieldnames=fields)
        writer.writeheader()
        writer.writerows(rows)


def inventory(output):
    paths = sorted(path for path in Path("Assets").rglob("*") if path.suffix.lower() in (".ogg", ".wav", ".mp3", ".aif", ".aiff", ".flac"))
    fixture = json.loads((ASSETS / "Audio/generated-placeholders.json").read_text())
    placeholders = {row["path"]: row["checksum"] for row in fixture["entries"]}
    deliveries = json.loads(Path("tools/audio/production-cues.json").read_text())
    outputs = {row["path"] for row in deliveries.values()}
    with Path("tools/audio/island/DELIVERY.csv").open() as source:
        field_bank = {row["Asset"] for row in csv.DictReader(source)}
    guids = {}
    rows = []
    for path in paths:
        data = path.read_bytes()
        digest = hashlib.sha256(data).hexdigest()
        info = sf.info(path)
        peak = square = 0.0
        count = 0
        for block in sf.blocks(path, blocksize=65536, dtype="float32", always_2d=True):
            peak = max(peak, float(np.max(abs(block))))
            square += float(np.sum(block**2, dtype=np.float64))
            count += block.size
        meta = path.with_name(path.name + ".meta")
        if meta.exists() and (match := GUID.search(meta.read_text())):
            guids[match[1]] = path
        key = path.as_posix()
        group = ("External recording, see manifest" if path.suffix == ".ogg" else
                 "Recorded Foley and atmosphere, see tools/audio/island/DELIVERY.csv" if key in field_bank else
                 "Audio production pass" if key in outputs else
                 "Original placeholder" if digest == placeholders.get(key) else
                 "Retained project audio")
        db = lambda level: round(20 * np.log10(max(1e-8, level)), 2)
        rows.append(dict(path=key, format=info.format, sample_rate=info.samplerate, channels=info.channels,
                         seconds=round(info.duration, 3), peak_dbfs=db(peak), rms_dbfs=db(np.sqrt(square/max(1,count))),
                         bytes=len(data), sha256=digest, provenance=group))
    write_rows(output, list(rows[0]), rows)
    print(f"{len(rows)} audio files, {len(set(row['sha256'] for row in rows))} distinct byte streams")
    print(f"{sum(row['peak_dbfs'] > -.10 for row in rows)} existing or production files above -0.10 dBFS")
    return guids


def dialogue(output, clips):
    source = {}
    for path in (ASSETS / "Scripts").rglob("*.cs"):
        if "Editor" in path.parts:
            continue
        for match in PATTERN.finditer(path.read_text()):
            speaker, text = match.groups()
            if speaker not in ALIAS and not (not speaker and text.startswith("(")):
                continue
            line_number = path.read_text().count("\n", 0, match.start()) + 1
            source.setdefault((ALIAS.get(speaker), text), set()).add(f"{path.name}:{line_number}")
    by_beat = {}
    for path in (ASSETS / "StoryBeats").glob("*.asset"):
        beat = yaml_body(path)
        if not isinstance(beat, dict):
            continue
        for line in beat.get("lines") or []:
            speaker, text = line.get("speaker"), line.get("text")
            if isinstance(text, str) and (speaker in ALIAS or (not speaker and text.startswith("("))):
                source.setdefault((ALIAS.get(speaker), text), set()).add(beat["id"] + ".asset")
                by_beat[(ALIAS.get(speaker), text)] = beat["id"]

    catalog = {}
    for path in sorted((ASSETS / "Audio/Voice/Lines").glob("*.asset")):
        row = yaml_body(path)
        catalog.setdefault((row["speaker"], row["text"]), []).append(row)

    fields = ["Dialogue ID", "Beat ID", "Character", "Act", "Exact Dialogue", "Direction", "Voice Preset",
              "Processing Profile", "Runtime Audio", "Subtitle", "Playback Trigger", "Interruption Policy", "Status"]
    rows = []
    for key, entries in catalog.items():
        for line in entries:
            speaker, text = key
            id = line["lineId"]
            beat = by_beat.get(key, BEATS.get(id, ""))
            act = beat[1] if beat else id[1] if re.match(r"A[1-5]_", id) else ""
            clip = clips.get(line["clip"].get("guid"), "")
            status = "Bound offline" if clip and key in source else "Bound catalog or nonverbal" if clip else "Missing clip"
            rows.append(dict(zip(fields, (id, beat, NAMES[speaker], act, text, line["actingDirection"], performance(line),
                                          PROFILES[line["audioType"]], str(clip), text,
                                          " | ".join(sorted(source.get(key, ()))) or line["context"],
                                          "Queued, active scene only, owner may stop" if line["interruptible"] else "Queued narrative, active scene only",
                                          status))))
    for key, paths in sorted(source.items(), key=lambda item: (str(item[0][0]), item[0][1])):
        if key in catalog:
            continue
        speaker, text = key
        slug = re.sub(r"\W+", "_", unicodedata.normalize("NFKD", text).lower()).strip("_")
        status = "Cue caption, owned by gameplay sound" if text.startswith("(") else "Unbound spoken literal"
        rows.append(dict(zip(fields, ("CAP_" + slug.upper(), by_beat.get(key, ""), NAMES[speaker] if speaker is not None else "Environment",
                                      "", text, "Sound caption", "", "Caption", "", text, " | ".join(sorted(paths)),
                                      "Subtitle duration", status))))
    text = next(row["Exact Dialogue"] for row in rows if row["Dialogue ID"] == "A1_MARTA_001")
    rows.append(dict(zip(fields, ("A4_MARTA_REVEAL_001", "A4-B03", "Marta", "4", text, "Identical dry take",
                                  VOICES[2], "Tape, mild flutter", str(ASSETS / "Resources/Audio/A1_MARTA_001_Tape.wav"),
                                  text, "RecordedTransmitter playback", "STOP or POWER ends current playback", "Bound offline"))))
    write_rows(output, fields, rows)
    missing = [row for row in rows if row["Status"] in ("Missing clip", "Unbound spoken literal")]
    print(f"{len(rows)} dialogue/caption rows, {sum(len(value) for value in catalog.values())} voice assets, {len(missing)} missing")
    for row in missing:
        print(row["Dialogue ID"], row["Exact Dialogue"], row["Playback Trigger"])


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("inventory", type=Path)
    parser.add_argument("dialogue", type=Path)
    args = parser.parse_args()
    dialogue(args.dialogue, inventory(args.inventory))


if __name__ == "__main__":
    main()
