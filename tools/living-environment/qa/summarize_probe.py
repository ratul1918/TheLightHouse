"""Compare ABBA samples from the native development-player camera probe."""

import csv
import math
import statistics
import sys
from pathlib import Path


def mean(samples, key):
    values = [float(row[key]) for row in samples if float(row[key]) >= 0]
    return round(statistics.mean(values), 2) if values else ""


def summarize(samples):
    wall = sorted(float(row["wall_ms"]) for row in samples)
    return {
        "frames": len(wall),
        "mean_fps": round(1000 / statistics.mean(wall), 2),
        "p95_ms": wall[math.ceil(0.95 * len(wall)) - 1],
        "p99_ms": wall[math.ceil(0.99 * len(wall)) - 1],
        "one_percent_low_fps": round(
            1000 / statistics.mean(wall[-math.ceil(0.01 * len(wall)) :]), 2
        ),
        "draw_calls_mean": mean(samples, "draws"),
        "setpass_mean": mean(samples, "setpass"),
        "triangles_mean": mean(samples, "triangles"),
        "cpu_main_ms": mean(samples, "main_ms"),
        "gpu_ms": mean(samples, "gpu_ms"),
        "managed_bytes_mean": mean(samples, "managed_bytes"),
        "mono_used_peak_mib": round(
            max(int(row["mono_used_bytes"]) for row in samples) / 1048576, 2
        ),
    }


def main(source, destination):
    with source.open() as stream:
        frames = list(csv.DictReader(stream))
    rows = []
    for region in dict.fromkeys(row["region"] for row in frames):
        for variant in ("before", "after"):
            subset = [
                row
                for row in frames
                if row["region"] == region and row["variant"] == variant
            ]
            if len(subset) != 360:
                raise ValueError(
                    f"{region}/{variant} expected 360 frames, found {len(subset)}"
                )
            rows.append(dict(region=region, variant=variant, **summarize(subset)))
    if len(rows) != 8:
        raise ValueError("Expected four paired regions")
    with destination.open("w", newline="") as stream:
        writer = csv.DictWriter(stream, fieldnames=rows[0].keys(), lineterminator="\n")
        writer.writeheader()
        writer.writerows(rows)


if __name__ == "__main__":
    main(*map(Path, sys.argv[1:]))
