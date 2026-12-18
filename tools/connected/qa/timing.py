"""Summarize instrumented Editor sessions without removing loading or capture stalls."""
import csv
import math
from pathlib import Path
import re
import sys
from collections import defaultdict

writer = csv.writer(sys.stdout, lineterminator='\n')
writer.writerow(['session', 'scene', 'screen', 'frames', 'fps', 'median_ms', 'p95_ms', 'p99_ms',
                 'low_1pct_fps', 'peak_ms', 'above_16_67_percent'])
for path in map(Path, sys.argv[1:]):
    series = defaultdict(list)
    for line in path.read_text(errors='replace').splitlines():
        row = re.fullmatch(r'WATCH (?:FRAME|SAMPLE) (Act[1-5]) ([0-9.]+) (\d+x\d+)', line)
        if row:
            series[row[1], row[3]].append(float(row[2]))
    for (scene, size), times in sorted(series.items()):
        times.sort()
        count = len(times)
        worst = times[-math.ceil(.01*count):]
        writer.writerow([path.stem, scene, size, count, round(1000*count/sum(times), 2),
                         *(times[math.ceil(p*count)-1] for p in (.50, .95, .99)),
                         round(1000*len(worst)/sum(worst), 2), times[-1],
                         round(sum(t>16.67 for t in times)*100/count, 2)])
