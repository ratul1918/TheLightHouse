"""Export two Unity AudioRenderer passes without changing their relative levels."""
import argparse
import csv
import json
from pathlib import Path

import numpy as np
import pyloudnorm
import soundfile as sf


def measure(folder, name, rate, meter, output):
    def mix(shot):
        samples = np.fromfile(folder / shot / "mix.f32", dtype="<f4").reshape(-1, 2)
        if not np.isfinite(samples).all() or not 0 < np.max(abs(samples)) < 1:
            raise ValueError(f"Invalid or clipped mix in {folder / shot}")
        return samples

    data = mix(name)
    if name.startswith("08_"):
        lock = mix("lock")
        n = round(rate * .02)
        edge = np.linspace(0, 1, n)[:, None]
        data[-n:] *= edge[::-1]
        lock[:n] *= edge
        data = np.vstack((data, lock))
    wav = name + "-" + folder.name + ".wav"
    sf.write(output / wav, data, rate, subtype="PCM_24")
    peak = round(float(20 * np.log10(np.max(abs(data)))), 2)
    loudness = round(float(meter.integrated_loudness(data)), 2)
    if not np.isfinite(loudness):
        raise ValueError(f"Ungated or silent capture in {wav}")
    duration = round(len(data) / rate, 4)
    bins = np.arange(500, dtype=np.int64) * len(data) // 500
    wave = np.maximum.reduceat(np.max(abs(data), axis=1), bins)
    return dict(file=wav, seconds=duration, LUFS=loudness, peak_dBFS=peak,
                rate=rate, samples=len(data), wave=np.rint(10000 * wave).astype(int).tolist())


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("root", type=Path)
    parser.add_argument("rate", type=int, choices=(44100, 48000))
    args = parser.parse_args()
    output = Path("docs/reference-previews/soundscape")
    output.mkdir(parents=True, exist_ok=True)
    names = sorted(p.name for p in (args.root / "before").glob("[0-9][0-9]_*"))
    if [name[:2] for name in names] != [f"{i:02}" for i in range(1, 14)]:
        raise ValueError("Expected one pair for each cue 01 to 13")
    meter = pyloudnorm.Meter(args.rate)
    pairs = []
    for name in names:
        a, b = [measure(args.root / version, name, args.rate, meter, output)
                for version in ("before", "after")]
        if abs(a["samples"] - b["samples"]) > args.rate / 24:
            raise ValueError(f"Timing mismatch for {name}")
        pairs.append([a, b])
        print(name, a["LUFS"], b["LUFS"], a["peak_dBFS"], b["peak_dBFS"])
    with (output / "measurements.csv").open("w", newline="") as stream:
        writer = csv.DictWriter(stream, fieldnames=["file", "seconds", "rate", "samples", "LUFS", "peak_dBFS"],
                                extrasaction="ignore", lineterminator="\n")
        writer.writeheader()
        writer.writerows(row for pair in pairs for row in pair)
    (output / "waveforms.js").write_text("const pairs = " + json.dumps(pairs, separators=(",", ":")) + ";\n")


if __name__ == "__main__":
    main()
