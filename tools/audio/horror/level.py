"""Brings the sounds a player has to react to up to the level they need in play.

Run last, after any other script in this folder has rebuilt a sound:  python3 tools/audio/horror/level.py
Running it again changes nothing, because each file is moved to a fixed level and not by a fixed amount.
"""
import glob, os
import numpy as np
from scipy.io import wavfile
from scipy.signal import butter, sosfiltfilt

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), *[".."] * 3)
CEILING = .93
# name of the file (without take letter) -> loudest tenth of a second, in dB below full scale
TARGETS = {
    **{f"drowned.warn.{i}": -12.5 for i in range(5)},
    "door.slam": -9.0,
    "drowned.window": -20.0,
}


def loudest(x, rate):
    mono = x.mean(1) if x.ndim > 1 else x
    step = int(rate * .025)
    size = int(rate * .1)
    frames = [np.sqrt((mono[i:i + size] ** 2).mean()) for i in range(0, max(1, len(mono) - size), step)]
    return 20 * np.log10(max(frames) + 1e-9)


def limit(x):
    """Rounds off only what would pass the ceiling."""
    knee = .6
    a = np.abs(x)
    over = a > knee
    y = a.copy()
    y[over] = knee + (CEILING - knee) * np.tanh((a[over] - knee) / (CEILING - knee))
    return np.sign(x) * y


def raise_to(path, target):
    rate, data = wavfile.read(path)
    kind = data.dtype
    full = np.iinfo(kind).max if kind.kind == "i" else 1.0
    x = data.astype(float) / full
    before = loudest(x, rate)
    if abs(before - target) < .35:
        return f"{os.path.basename(path):34} {before:6.1f} dB, already there"
    if target > -14:
        # Rumble below hearing would eat the room the voice or the blow needs.
        x = sosfiltfilt(butter(2, 45, "high", fs=rate, output="sos"), x, axis=0)
    gain = 10 ** ((target - before) / 20)
    for _ in range(12):
        y = limit(x * gain)
        miss = target - loudest(y, rate)
        if abs(miss) < .1:
            break
        gain *= 10 ** (min(miss, 3) / 20)
    wavfile.write(path, rate, (y * full).astype(kind) if kind.kind == "i" else y.astype(kind))
    return f"{os.path.basename(path):34} {before:6.1f} -> {loudest(y, rate):6.1f} dB, peak {np.abs(y).max():.2f}"


if __name__ == "__main__":
    files = glob.glob(os.path.join(ROOT, "Assets/_Project/Audio/**/*.wav"), recursive=True) + \
        glob.glob(os.path.join(ROOT, "Assets/_Project/Resources/Audio/**/*.wav"), recursive=True)
    for path in sorted(files):
        name = os.path.basename(path)[:-4]
        for cue, target in TARGETS.items():
            take = name[len(cue) + 1:] if name.startswith(cue + ".") else None
            if name in (cue, cue.replace(".", "_")) or take is not None and len(take) == 1 and take.isalpha():
                print(raise_to(path, target))
