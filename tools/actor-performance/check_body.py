"""Validate the full-body review manifests and rerun the existing facial checks."""
import csv
from pathlib import Path
import shutil
import subprocess
import sys
from tempfile import TemporaryDirectory

folder = Path(sys.argv[1]) if len(sys.argv) > 1 else Path('docs/reference-previews/full-body')
with (folder / 'streams.csv').open(encoding='utf-8') as stream:
    reader = csv.DictReader(stream)
    fields = reader.fieldnames
    rows = list(reader)

clips = {r['clip'] for r in rows}
if len(rows) != 45 or len(clips) != 45 or clips != {p.name for p in folder.glob('*.mp4')}:
    raise ValueError('Expected all 45 unique videos and matching manifest entries')
for index in range(1, 16):
    group = [r for r in rows if r['clip'].startswith(f'{index:02}_')]
    if {r['clip'].rsplit('-', 1)[-1] for r in group} != {'before.mp4', 'after.mp4', 'compare.mp4'}:
        raise ValueError(f'Incomplete comparison {index}')
    if len({r['video_frames'] for r in group}) != 1:
        raise ValueError(f'Frame count mismatch in comparison {index}')
    for r in group:
        width = '2560' if r['clip'].endswith('-compare.mp4') else '1280'
        if (r['width'], r['height'], r['fps'], r['channels'], r['audio_hz']) != (width, '720', '24/1', '2', '44100'):
            raise ValueError(r['clip'])
        if not (0 < float(r['rms']) and abs(float(r['video_seconds']) - float(r['audio_seconds'])) < 1/24):
            raise ValueError(r['clip'])
print('PASS 15 matched triplets with stereo audio within one frame', flush=True)

# Reuse the original portrait suite with the gameplay take names mapped to its inputs.
with TemporaryDirectory() as temporary:
    target = Path(temporary)
    for source, alias in [('opening', '01-Boatman'), ('memory', '02-Crane-memory'), ('shore', '03-Crane-farewell')]:
        shutil.copyfile(folder / f'{source}-controls.csv', target / f'{alias}-controls.csv')
    shutil.copyfile(folder / 'synchronization.csv', target / 'synchronization.csv')
    with (target / 'streams.csv').open('w', encoding='utf-8', newline='') as stream:
        writer = csv.DictWriter(stream, fieldnames=fields)
        writer.writeheader()
        writer.writerows(r for r in rows if r['clip'].startswith(('09_', '13_', '14_')))
    subprocess.run([sys.executable, Path(__file__).with_name('check_faces.py'), target], check=True)
