"""Summarize two native campaign runs. Input folders contain frames.csv, player.log and rss-kib.txt."""

import csv
import math
import re
import statistics
import sys
from pathlib import Path


def summarize(rows):
    wall = sorted(float(r["wall_ms"]) for r in rows)

    def values(key):
        return [float(r[key]) for r in rows if float(r[key]) >= 0]

    def avg(key):
        data = values(key)
        return round(statistics.mean(data), 2) if data else ""

    return {
        "frames": len(wall),
        "mean_fps": round(1000 / statistics.mean(wall), 2),
        "p95_ms": wall[math.ceil(0.95 * len(wall)) - 1],
        "p99_ms": wall[math.ceil(0.99 * len(wall)) - 1],
        "one_percent_low_fps": round(
            1000 / statistics.mean(wall[-math.ceil(0.01 * len(wall)) :]), 2
        ),
        "draw_calls_mean": avg("draws"),
        "setpass_mean": avg("setpass"),
        "triangles_mean": avg("triangles"),
        "main_ms": avg("main_ms"),
        "gpu_ms": avg("gpu_ms"),
        "main_thread_gc_bytes_per_frame": avg("gc_bytes"),
        "unity_allocated_peak_mib": round(max(values("allocated")) / 1048576, 2),
        "unfocused_frames": sum(r["focused"] != "True" for r in rows),
    }


def run(folder):
    with (folder / "frames.csv").open() as stream:
        frames = list(csv.DictReader(stream))
    if not any(float(row["gc_bytes"]) > 0 for row in frames):
        for row in frames:
            row["gc_bytes"] = "-1"
    log = (folder / "player.log").read_text()
    beats = {
        beat: float(t)
        for beat, t in re.findall(r"PHASE7 BEAT (A\d-B\d+) t=([\d.]+)s", log)
    }
    phases = [
        ("meal approach and inspection", "Act1", "A1-B03", "A1-B05"),
        ("cellar approach and tracks", "Act2", "A2-B01", "A2-B03"),
        ("storm and Crane pressure", "Act3", "A3-B02", "A3-B09"),
        ("courtyard and lamp hold", "Act5", "A5-B01", "A5-B04"),
    ]
    result = []
    for label, scene, start, end in phases:
        if end not in beats or start not in beats:
            continue
        samples = [
            r
            for r in frames
            if r["scene"] == scene
            and beats[start] <= float(r["elapsed_s"]) <= beats[end]
        ]
        if samples:
            result.append(dict(section=label, **summarize(samples)))
    result.append(dict(section="whole run including loading", **summarize(frames)))
    return result


if __name__ == "__main__":
    before, after, dest = map(Path, sys.argv[1:])
    rows = []
    for phase, folder in [("before", before), ("after", after)]:
        rss = [
            int(line.split()[1])
            for line in (folder / "rss-kib.txt").read_text().splitlines()
            if line.strip()
        ]
        rows.extend(
            dict(
                variant=phase,
                **r,
                process_peak_mib=round(max(rss) / 1024, 2) if rss else "",
            )
            for r in run(folder)
        )
    with dest.open("w", newline="") as stream:
        writer = csv.DictWriter(stream, fieldnames=rows[0].keys(), lineterminator="\n")
        writer.writeheader()
        writer.writerows(rows)
