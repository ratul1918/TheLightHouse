"""Summarize Phase 8B native campaign frames without censoring stalls."""

import argparse
import csv
import math
import statistics
from collections import defaultdict
from pathlib import Path


def percentile(sorted_values, fraction):
    return sorted_values[math.ceil(len(sorted_values) * fraction) - 1]


def summarize(rows):
    frames = sorted(float(row["wall_ms"]) for row in rows)
    slowest = math.ceil(len(frames) * 0.01)

    def timing(key):
        available = [float(row[key]) for row in rows if float(row[key]) > 0]
        return round(statistics.mean(available), 3) if available else ""

    return {
        "frames": len(frames),
        "sample_seconds": round(sum(frames) / 1000, 3),
        "fps": round(1000 / statistics.mean(frames), 2),
        "median_ms": round(statistics.median(frames), 3),
        "p95_ms": percentile(frames, 0.95),
        "p99_ms": percentile(frames, 0.99),
        "one_percent_low_fps": round(1000 / statistics.mean(frames[-slowest:]), 2),
        "main_mean_ms": timing("main_ms"),
        "gpu_mean_ms": timing("gpu_ms"),
        "worst_ms": frames[-1],
        "over_33_3_ms": sum(frame > 33.3 for frame in frames),
        "over_50_ms": sum(frame > 50 for frame in frames),
        "over_100_ms": sum(frame > 100 for frame in frames),
        "peak_allocated_mib": round(max(int(row["allocated"]) for row in rows) / 1048576, 2),
        "peak_reserved_mib": round(max(int(row["reserved"]) for row in rows) / 1048576, 2),
        "unfocused_frames": sum(row["focused"] != "True" for row in rows),
    }


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("frames", type=argparse.FileType())
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    scenes = defaultdict(list)
    windows = defaultdict(list)
    for row in csv.DictReader(args.frames):
        scenes[(row["scene"], "all")].append(row)
        workload = "loading" if row["loading"] == "True" else "without_loading_overlay"
        scenes[(row["scene"], workload)].append(row)
        windows[(int(float(row["elapsed_s"])) // 300) * 300].append(row)

    results = [
        dict(segment=scene, scope=scope, **summarize(rows))
        for (scene, scope), rows in scenes.items()
    ]
    results.extend(
        dict(segment=f"{start}–{start + 300}s", scope="window", **summarize(rows))
        for start, rows in windows.items()
    )
    if not results:
        parser.error("no frames in the input trace")
    with args.output.open("w", newline="") as output:
        writer = csv.DictWriter(output, results[0].keys(), lineterminator="\n")
        writer.writeheader()
        writer.writerows(results)


if __name__ == "__main__":
    main()
