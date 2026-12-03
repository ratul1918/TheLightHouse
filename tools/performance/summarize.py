"""Summarize a PhaseEightProbe capture without dropping long frames."""
import argparse
import csv
import math
import statistics
from pathlib import Path


def percentile(values, fraction):
    return values[max(0, math.ceil(len(values) * fraction) - 1)]


def average(rows, field, *, positive=False):
    data = (float(row[field]) for row in rows)
    valid = [value for value in data if value > 0 or (not positive and value == 0)]
    return f"{statistics.mean(valid):.3f}" if valid else ""


def collect(directory):
    with (directory / "stages.csv").open() as stream:
        for stage in csv.DictReader(stream):
            filename = f"{stage['preset']}-{stage['scene']}.csv"
            path = directory / filename
            if not path.is_file():
                continue
            with path.open() as stream:
                rows = list(csv.DictReader(stream))
            frames = sorted(float(row["wall_ms"]) for row in rows)
            if not frames:
                continue
            yield dict(
                **stage, frames=len(frames), fps=f"{1000 / statistics.mean(frames):.2f}",
                median_ms=f"{statistics.median(frames):.3f}",
                p95_ms=f"{percentile(frames, .95):.3f}", p99_ms=f"{percentile(frames, .99):.3f}",
                one_percent_low_fps=f"{1000 / statistics.mean(frames[-math.ceil(len(frames) * .01):]):.2f}",
                worst_ms=f"{frames[-1]:.3f}", stalls_over_50ms=sum(value > 50 for value in frames),
                cpu_ms=average(rows, "cpu_ms", positive=True), main_ms=average(rows, "main_ms", positive=True),
                render_ms=average(rows, "render_ms", positive=True), gpu_ms=average(rows, "gpu_ms", positive=True),
                draw_calls=average(rows, "draw_calls", positive=True), batches=average(rows, "batches", positive=True),
                setpass=average(rows, "setpass", positive=True), triangles=average(rows, "triangles", positive=True),
                gc_bytes=average(rows, "gc_bytes"), gc_events=sum(int(row["gc_events"]) for row in rows),
                physics_bodies=average(rows, "physics_bodies"),
            )


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("capture", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    rows = list(collect(args.capture))
    if not rows:
        parser.error("no measured workloads were found")
    with args.output.open("w", newline="") as stream:
        writer = csv.DictWriter(stream, fieldnames=list(rows[0]), lineterminator="\n")
        writer.writeheader()
        writer.writerows(rows)


if __name__ == "__main__":
    main()
