"""Read an 8B or 8C native trace. Run at any working directory under this checkout."""
import argparse
import csv
import gzip
import itertools
import runpy
from collections import defaultdict
from pathlib import Path

ROOT = Path(__file__).resolve().parents[4]
summarize = runpy.run_path(str(ROOT / "tools/performance/summarize-campaign.py"))["summarize"]


def write(path, rows):
    with path.open("w", newline="") as output:
        writer = csv.DictWriter(output, rows[0], lineterminator="\n")
        writer.writeheader()
        writer.writerows(rows)


def analyze(source, directory):
    opener = gzip.open if source.suffix == ".gz" else open
    with opener(source, "rt") as file:
        frames = list(csv.DictReader(file))
    groups = defaultdict(list)
    boundaries = []
    duration = float(frames[-1]["elapsed_s"])
    previous_scene = None
    last_loading = 0
    last_visible = False
    for frame in frames:
        elapsed = float(frame["elapsed_s"])
        scene = frame["scene"]
        visible = frame["loading"] == "True"
        crossed = scene != previous_scene
        transition = visible or last_visible or crossed
        if transition:
            last_loading = elapsed
        if crossed:
            boundaries.append(dict(scene=scene, elapsed_s=elapsed, entry_wall_ms=frame["wall_ms"]))
        groups[scene, "inclusive"].append(frame)
        groups["session", "inclusive"].append(frame)
        if transition:
            groups[scene, "loading_or_entry"].append(frame)
        if scene.startswith("Act") and not transition and elapsed - last_loading >= 1:
            groups[scene, "steady"].append(frame)
            groups["session", "steady"].append(frame)
        third = min(2, int(3 * elapsed / duration))
        groups["session", ("early", "middle", "late")[third]].append(frame)
        last_visible = visible
        previous_scene = scene
    rows = [dict(segment=scene, scope=scope, **summarize(values)) for (scene, scope), values in groups.items()]
    directory.mkdir(parents=True, exist_ok=True)
    write(directory / "summary.csv", rows)
    write(directory / "scene-entries.csv", boundaries)
    loads = []
    for visible, segment in itertools.groupby(frames, lambda row: row["loading"] == "True"):
        if not visible:
            continue
        block = list(segment)
        durations = [float(row["wall_ms"]) for row in block]
        loads.append(dict(start_scene=block[0]["scene"], end_scene=block[-1]["scene"],
                          first_visible_s=block[0]["elapsed_s"], last_visible_s=block[-1]["elapsed_s"],
                          frames=len(block), visible_intervals_ms=round(sum(durations), 3),
                          worst_visible_ms=max(durations)))
    if loads:
        write(directory / "loading-overlays.csv", loads)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("source", type=Path)
    parser.add_argument("directory", type=Path)
    args = parser.parse_args()
    analyze(args.source, args.directory)
