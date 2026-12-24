"""Convert the square cross sections of Sculta's wardrobe sweeps to Unity view-space joints."""
import json
from pathlib import Path
import sys

# node sculta/bin/sculta.mjs eval --scene --strict --out pose.obj < Wardrobe.sculta
parts = {}
for line in Path(sys.argv[1]).read_text().splitlines():
    if line.startswith("o "):
        points = parts[line[2:].strip()] = []
    elif line.startswith("v "):
        x, depth, height = map(float, line.split()[1:])
        points.append((x, height, -depth))

guide = {}
for name, count in dict(spine=4, leftArm=4, rightArm=4, gaze=2).items():
    points = parts[name]
    if len(points) != 4 * count:
        raise ValueError(f"Unexpected sweep topology for {name}")
    guide[name] = [
        dict(zip("xyz", (round(sum(axis)/4, 5) for axis in zip(*points[i:i+4]))))
        for i in range(0, len(points), 4)
    ]
root = Path(__file__).resolve().parents[2]
(root / "Assets/_Project/Resources/KeeperStance.json").write_text(json.dumps(guide, indent=2)+"\n")
