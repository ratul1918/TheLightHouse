"""Check portrait traces and exported clip timing from an ACTOR_DETAIL review."""
from collections import defaultdict
from pathlib import Path
import csv
import sys

folder = Path(sys.argv[1]) if len(sys.argv) > 1 else Path('docs/reference-previews/facial-detail')


def rows(filename):
    with (folder / filename).open(encoding='utf-8') as source:
        return list(csv.DictReader(source))


def require(condition, check):
    if not condition:
        raise ValueError(check)
    print("PASS", check)


def trace(shot, start, stop, count):
    skins = defaultdict(dict)
    for row in rows(shot + '-controls.csv'):
        skin = row.pop('skin')
        frame = int(row.pop('frame'))
        if frame in skins[skin]:
            raise ValueError(f'Duplicate frame {skin} {frame}')
        skins[skin][frame] = {key: float(value) for key, value in row.items()}
    require(len(skins) == count, f'{shot} exported {count} skin(s)')
    reference = next(iter(skins.values()))
    for name, frames in skins.items():
        require(list(frames) == list(range(start, stop)), f'{name} complete portrait trace')
        require(frames == reference, f'{name} matches primary skin')
        poses = frames.values()
        require(all(0 <= value <= 100 for pose in poses for value in pose.values()), f'{name} bounded controls')
        require(all(max(pose['Blink' + side] for pose in poses) > 95 for side in 'LR'), f'{name} closes both lids')
        for side in 'LR':
            x = [p['GazeRight' + side] - p['GazeLeft' + side] for p in poses]
            y = [p['GazeUp' + side] - p['GazeDown' + side] for p in poses]
            require(max(x)-min(x) > 5 and max(y)-min(y) > 5, f'{name} moves eye {side} on both axes')
        require(any(abs(p['GazeRightL']-p['GazeLeftL']-p['GazeRightR']+p['GazeLeftR']) > 1
                    for p in poses), f'{name} independent gaze')
        require(all(p['Interior'] == 0 for p in poses if p['SpeechOpen'] == 0), f'{name} closed mouth conceals interior')
    return reference


boat = trace('01-Boatman', 174, 480, 1)
memory = trace('02-Crane-memory', 168, 307, 1)
shore = trace('03-Crane-farewell', 0, 258, 2)
# The current cast has new forced alignments and later dialogue cues.
if (folder / 'voice-cues.csv').exists():
    require(boat[224]['TongueForward'] > 80 and boat[219]['TeethShow'] > 40, 'Boatman TH and sibilant')
    require(boat[367]['LipPress'] > 95 and boat[367]['Interior'] == 0, 'Boatman closes on lamp')
    require(all(p['Interior'] == 0 for p in memory.values()), 'Daniel voice does not drive Thomas')
    require(all(shore[i]['Interior'] == 0 for i in range(195)), 'Crane waits through speech and hum')
    require(shore[197]['TongueLift'] > 20 and shore[199]['SpeechOpen'] > 65 and
            shore[203]['LipPress'] > 95 and shore[203]['Interior'] == 0, 'Crane T, vowel and M in Time')
    sys.exit(0)

require(boat[224]['TongueForward'] > 80 and boat[215]['TeethShow'] > 40, 'Boatman dental and sibilant articulation')
require(boat[364]['LipPress'] > 95 and boat[364]['Interior'] == 0, 'Boatman closes on lamp')
require(all(p['Interior'] == 0 for p in memory.values()), 'Daniel voice does not drive Thomas')
require(all(shore[i]['Interior'] == 0 for i in range(174)), 'Crane waits through speech and hum')
require(shore[175]['TongueLift'] > 20 and shore[181]['SpeechOpen'] > 65 and
        shore[191]['LipPress'] > 95 and shore[191]['Interior'] == 0, 'Crane T, vowel and M in Time')
streams = rows('streams.csv')
require(len(streams) == 9 and all(s['channels'] == '2' and s['fps'] == '24/1' and
        abs(float(s['video_seconds']) - float(s['audio_seconds'])) < 1/24 for s in streams), 'nine stereo clips within one frame')
matches = rows('synchronization.csv')
require(len(matches) == 18 and all(abs(float(r['delta_ms'])) < 1000/24 and float(r['correlation']) > .6 for r in matches),
        'six cues in all three edits match within one frame')
