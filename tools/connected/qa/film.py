"""Assemble actual QA frames. Match two Editors by loopback host wall time."""
import argparse
from pathlib import Path
import re
import subprocess
import tempfile

cli = argparse.ArgumentParser()
cli.add_argument("name")
cli.add_argument("output", type=Path)
cli.add_argument("sources", nargs="+", type=Path, help="Folders with client.log and JPEG files")
args = cli.parse_args()
solo = args.name == 'campaign'
if len(args.sources) != (1 if solo else 2):
    cli.error("Use one campaign or two challenge captures")


def frames(folder):
    records = []
    for line in (folder/'client.log').read_text(errors='replace').splitlines():
        m = re.match(r'CAPTURED ('+re.escape(args.name)+r'-\d+) (\S+) (\d+)', line)
        if m and (folder/(m[1]+'.jpg')).is_file():
            records.append((int(m[3]),folder/(m[1]+'.jpg')))
    if not records:
        raise ValueError(f"No frames in {folder}")
    return records


clips = [frames(folder) for folder in args.sources]
start = max(f[0][0] for f in clips)
stop = min(f[-1][0] for f in clips)
with tempfile.TemporaryDirectory() as target:
    command = ['ffmpeg','-loglevel','error','-y']
    for i, clip in enumerate(clips):
        images = [x[1] for x in clip] if solo else [
            min(clip,key=lambda item:abs(item[0]-t))[1] for t in range(start,stop,250)]
        for n, image in enumerate(images):
            (Path(target)/f'{i}-{n:05d}.jpg').symlink_to(image.resolve())
        command += ['-framerate', '6' if solo else '4','-i',f'{target}/{i}-%05d.jpg']
    if not solo:
        command += ['-filter_complex','hstack=inputs=2']
    subprocess.run(command+['-c:v','libx264','-crf','24','-threads','2','-pix_fmt','yuv420p',
                        '-movflags','+faststart',str(args.output)],check=True)
