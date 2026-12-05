"""Summarize native device frame samples and opening/closing transitions."""

import csv
import math
from pathlib import Path
import statistics
import sys


def percentile(values, share):
    ordered = sorted(values)
    return round(ordered[math.ceil(len(ordered) * share) - 1], 3)


def describe(rows):
    wall = [float(row["wall_ms"]) for row in rows]
    result = {
        "frames": len(rows),
        "mean_fps": round(1000 / statistics.mean(wall), 2),
        "p95_ms": percentile(wall, 0.95),
        "p99_ms": percentile(wall, 0.99),
        "mean_cpu_main_ms": round(
            statistics.mean(float(row["main_ms"]) for row in rows), 3
        ),
        "mean_gpu_ms": round(statistics.mean(float(row["gpu_ms"]) for row in rows), 3),
    }
    samples = [
        int(row["managed_bytes"])
        for row in rows
        if row.get("managed_bytes") not in (None, "-1")
    ]
    result["managed_bytes_mean"] = round(statistics.mean(samples), 2) if samples else ""
    return result


def summarize(source, output):
    with source.open() as stream:
        rows = list(csv.DictReader(stream))
    scenes = list(dict.fromkeys(row.get("scene", "Showcase") for row in rows))
    report = []
    for scene in scenes:
        for device in (False, True):
            group = [
                row
                for row in rows
                if row["focused"] == "True"
                and row.get("scene", "Showcase") == scene
                and (row["device"] == "True") == device
            ]
            if group:
                report.append(
                    dict(
                        scene=scene,
                        phase="panel open" if device else "panel closed",
                        **describe(group),
                    )
                )
    for device in (False, True):
        group = []
        for index in range(1, len(rows)):
            now, prior = rows[index], rows[index - 1]
            if now.get("scene") != prior.get("scene") or now["focused"] != "True":
                continue
            if now["device"] == prior["device"] or (now["device"] == "True") != device:
                continue
            group.extend(rows[index : index + 5])
        if group:
            report.append(
                dict(
                    scene="All",
                    phase="five opening frames" if device else "five closing frames",
                    **describe(group),
                )
            )
    with output.open("w", newline="") as stream:
        writer = csv.DictWriter(
            stream, fieldnames=report[0].keys(), lineterminator="\n"
        )
        writer.writeheader()
        writer.writerows(report)


if __name__ == "__main__":
    summarize(*map(Path, sys.argv[1:]))
