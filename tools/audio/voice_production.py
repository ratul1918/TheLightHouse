"""Render auditions, dry dialogue masters and separate transmission treatments locally."""
import argparse
import hashlib
import json
from pathlib import Path
import re

import numpy as np
import soundfile as sf
from scipy import signal

VOICE = Path("Assets/_Project/Audio/Voice")
DATABASE = Path("Assets/_Project/Resources/VoiceDatabase.asset")
TAPE = Path("Assets/_Project/Resources/Audio/A1_MARTA_001_Tape.wav")
CAST = {
    "DanielHale": ("bm_fable", .92, ("bm_george", "bm_lewis"), "Only the crank can keep it lit now."),
    "Boatman": ("bm_george", .86, ("bm_daniel", "bm_lewis"), "Morning. If the light's on."),
    "Marta": ("bf_emma", .94, ("bf_alice", "bf_isabella"), "Questions after the lamp, Daniel. You have minutes."),
    "ThomasCrane": ("bm_lewis", .80, ("bm_fable", "bm_daniel"), "Time for us to leave her."),
}
LINES = {
    "A3_DAN_GEN_RESTART_GUIDANCE": (
        "DanielHale", "Flooded. It won't start. Back to the emergency crank.",
        "Catching breath, practical and certain", "Failed generator start after A3-B02", 0, 0),
    "A1_MARTA_REASSURANCE_FULL": (
        "Marta", "Questions after the lamp, Daniel. You have minutes.",
        "Quiet insistence with a measured delivery", "Optional repeat radio interaction after A1-B05", 1, 1),
}
GREETING = "Daniel... Daniel Hale. You made it before dark. Thomas left the lamp cold. You have to climb the tower and light it now."
RATE = 24000


def dry_take(engine, text, voice, speed):
    words = text.replace("...", "…").replace("—", ", ").replace("Marguerite", "Mar-guh-reet")
    samples, rate = engine.create(words, voice=voice, speed=speed, lang="en-gb")
    if rate != RATE or not np.isfinite(samples).all():
        raise ValueError("Unexpected or invalid Kokoro output")
    active = np.flatnonzero(np.abs(samples) > .004)
    samples = samples[max(0, active[0] - 450):min(len(samples), active[-1] + 880)].astype(float)
    samples = signal.sosfilt(signal.butter(2, [75, 9800], btype="bandpass", output="sos", fs=rate), samples)
    return level(np.pad(samples, (400, 1400)), -21, .82)


def level(samples, rms, peak):
    return samples * min(10**(rms / 20) / np.sqrt(np.mean(samples**2)), peak / np.max(abs(samples)))


def transmission(samples, tape=False):
    band = [175, 5300] if tape else [260, 4050]
    shaped = signal.sosfilt(signal.butter(2, band, btype="bandpass", output="sos", fs=RATE), samples)
    if tape:
        time = np.arange(len(shaped)) / RATE
        wobble = np.arange(len(shaped)) + .85 * np.sin(2 * np.pi * 1.15 * time) + .26 * np.sin(2 * np.pi * 7.3 * time)
        shaped = np.interp(wobble, np.arange(len(shaped)), shaped)
    result = level(np.tanh(shaped * 1.4), -21, .82)
    result[:360] *= np.linspace(0, 1, 360)
    result[-640:] *= np.linspace(1, 0, 640)
    return result


def guid(path):
    return hashlib.sha256(path.as_posix().encode()).hexdigest()[:32]


def write_clip(path, samples):
    sf.write(path, samples, RATE, subtype="PCM_16")
    meta = path.with_name(path.name + ".meta")
    if meta.exists():
        return re.search(r"^guid: (\w+)", meta.read_text(), re.M)[1]
    template = (VOICE / "Marta/A1_MARTA_001.wav.meta").read_text()
    identity = guid(path)
    template = re.sub(r"^guid: \w+", f"guid: {identity}", template, flags=re.M)
    meta.write_text(template)
    return identity


def install_line(line_id, data, samples):
    name, text, direction, context, channel, spatial = data
    clip_path = VOICE / name / f"{line_id}.wav"
    clip_guid = write_clip(clip_path, samples)
    line = VOICE / "Lines" / f"{line_id}.asset"
    template = (VOICE / "Lines/A3_DAN_GEN_FLOOD.asset").read_text()
    speaker = 2 if name == "Marta" else 0
    fields = {
        "m_Name": line_id, "lineId": line_id, "speaker": speaker,
        "text": json.dumps(text, ensure_ascii=False), "actingDirection": json.dumps(direction),
        "context": json.dumps(context), "clip": "{fileID: 8300000, guid: " + clip_guid + ", type: 3}",
        "audioType": channel, "spatialMode": spatial, "isPlaceholder": 0,
    }
    for key, value in fields.items():
        template = re.sub(r"^  " + key + r":.*$", lambda _: f"  {key}: {value}", template, flags=re.M)
    line.write_text(template)
    meta = line.with_name(line.name + ".meta")
    identity = guid(line)
    if not meta.exists():
        meta.write_text(f"fileFormatVersion: 2\nguid: {identity}\nNativeFormatImporter:\n  externalObjects: {{}}\n  mainObjectFileID: 11400000\n")
    else:
        identity = re.search(r"^guid: (\w+)", meta.read_text(), re.M)[1]
    db = DATABASE.read_text()
    if identity not in db:
        DATABASE.write_text(db + f"  - {{fileID: 11400000, guid: {identity}, type: 2}}\n")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("model", type=Path)
    parser.add_argument("voicepacks", type=Path)
    parser.add_argument("workspace", type=Path)
    parser.add_argument("--install", action="store_true")
    args = parser.parse_args()
    from kokoro_onnx import Kokoro
    engine = Kokoro(str(args.model), str(args.voicepacks))
    clean_dir = args.workspace / "voice-masters"
    auditions = args.workspace / "auditions"
    clean_dir.mkdir(parents=True, exist_ok=True)
    auditions.mkdir(parents=True, exist_ok=True)
    for name, (voice, speed, others, sample_text) in CAST.items():
        for candidate in (voice, *others):
            sample = dry_take(engine, sample_text, candidate, speed)
            sf.write(auditions / f"{name}-{candidate}.wav", sample, RATE, subtype="PCM_16")
    for line, data in LINES.items():
        name, text, _, _, profile, _ = data
        voice, speed, _, _ = CAST[name]
        samples = dry_take(engine, text, voice, speed)
        sf.write(clean_dir / f"{line}.wav", samples, RATE, subtype="PCM_24")
        if args.install:
            install_line(line, data, transmission(samples) if profile else samples)
    voice, speed, _, _ = CAST["Marta"]
    clean = dry_take(engine, GREETING, voice, speed)
    sf.write(clean_dir / "A1_MARTA_001.wav", clean, RATE, subtype="PCM_24")
    if args.install:
        # The daytime radio and the discovered tape use the same dry rendition.
        main_source = VOICE / "Marta/A1_MARTA_001.wav"
        actual_voice = VOICE / "Lines/A1_MARTA_001.asset"
        actual_guid = re.search(r"clip: .*guid: (\w+)", actual_voice.read_text())[1]
        paths = list(VOICE.glob("Marta/A1_MARTA_001*.wav"))
        for path in paths:
            meta = path.with_name(path.name + ".meta")
            if actual_guid in meta.read_text() or path == main_source:
                write_clip(path, transmission(clean))
        write_clip(TAPE, transmission(clean, tape=True))
    print(f"Rendered 12 auditions, 3 dry masters and 4 processed/runtime takes at {RATE} Hz")


if __name__ == "__main__":
    main()
