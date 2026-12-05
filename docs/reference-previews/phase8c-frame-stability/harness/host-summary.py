"""Tabulate the macOS checks taken during a native reference run."""
import argparse
import csv
import statistics
from pathlib import Path


def report(directory):
    with (directory / "host-process.csv").open() as source:
        host = list(csv.DictReader(source))
    duration = max(float(row["elapsed_s"]) for row in host)
    groups = {"all": host}
    for i, part in enumerate(("early", "middle", "late")):
        groups[part] = [r for r in host if min(2, int(float(r["elapsed_s"]) * 3 / duration)) == i]
    with (directory / "host-summary.csv").open("w", newline="") as output:
        writer = csv.writer(output, lineterminator="\n")
        writer.writerow(("window", "samples", "first_s", "last_s", "median_rss_mib", "peak_rss_mib",
                         "not_frontmost", "locked_or_unknown", "asleep_or_unknown"))
        for part, rows in groups.items():
            if not rows:
                continue
            rss = [int(r["rss_kib"]) / 1024 for r in rows]
            writer.writerow((part, len(rows), rows[0]["elapsed_s"], rows[-1]["elapsed_s"],
                             round(statistics.median(rss), 1), round(max(rss), 1),
                             sum(r["foreground"] != "1" for r in rows),
                             sum(r["locked"] != "0" for r in rows),
                             sum(r["display_asleep"] != "0" for r in rows)))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("directory", type=Path)
    report(parser.parse_args().directory)
