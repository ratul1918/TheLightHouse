"""Render the throats and blows of an encounter. Five drowned voices, Crane's cries, and the hits.

The voices are a glottal source through a moving vocal tract, laid over breaths already recorded for the
game. Run from the project root. Adds the cues to the catalogue and the bindings, and touches nothing else.
"""
import argparse
import hashlib
import json
from pathlib import Path
import re

import numpy as np
from scipy import signal
from scipy.io import wavfile

RATE = 44100
AUDIO = Path("Assets/_Project/Audio")
TAKES = Path("Assets/_Project/Resources/Audio")
CATALOG = Path("Assets/_Project/Resources/AudioCueCatalog.json")
BINDINGS = Path("Assets/_Project/Resources/AudioCueBindings.asset")

# pitch, tract length against a grown man's, rasp, water in the lungs, how far the pitch wanders
BODIES = [
    ("Deckhand", 112, 1.02, .75, .45, .10),
    ("Fisherman", 74, .88, .60, .70, .05),
    ("Merchant", 60, .80, .45, .55, .07),
    ("Passenger", 158, 1.12, .55, .80, .13),
    ("Undead", 47, .72, .95, .60, .16),
]
OH, AH, UH, EH, OO = (420, 800, 2400), (720, 1150, 2500), (560, 1000, 2350), (560, 1700, 2450), (320, 700, 2250)


def read(path):
    rate, x = wavfile.read(path)
    x = x / 32768 if x.dtype == np.int16 else x.astype(float)
    return (x if x.ndim == 1 else x.mean(axis=1)), rate


class Throat:
    def __init__(self, name):
        self.rng = np.random.default_rng(int.from_bytes(hashlib.sha256(name.encode()).digest()[:8], "little"))

    def clock(self, seconds):
        return np.arange(round(seconds * RATE)) / RATE

    def wander(self, n, speed):
        points = self.rng.standard_normal(max(4, int(n / RATE * speed) + 4))
        return np.interp(np.linspace(0, len(points) - 1, n), np.arange(len(points)), points)

    def noise(self, n, low, high):
        sos = signal.butter(2, [low, min(high, RATE * .48)], "band", fs=RATE, output="sos")
        out = signal.sosfilt(sos, self.rng.standard_normal(n))
        return out / np.std(out)

    def pulses(self, pitch, rasp):
        """Glottal pulses. Rasp drops every other one and roughens the timing, which is what a ruined voice does."""
        n = len(pitch)
        pitch = pitch * (1 + .035 * rasp * self.wander(n, 38) + .012 * self.wander(n, 9))
        phase = np.cumsum(pitch) / RATE
        cycle = np.floor(phase).astype(int)
        t = phase - cycle
        level = 1 - rasp * .75 * self.rng.random(cycle[-1] + 2)
        level[1::2] *= 1 - .55 * rasp
        open_for = .62
        flow = np.where(t < open_for, np.sin(np.pi * t / open_for) ** 2 * (t / open_for), 0) * level[cycle]
        out = np.diff(flow, prepend=0)
        return out / max(1e-9, np.std(out))

    def tract(self, source, path, scale):
        """Formants that travel through the listed vowels."""
        n, size, hop = len(source), 1024, 256
        window = np.hanning(size + 1)[:-1]
        out, norm = np.zeros(n + size), np.zeros(n + size)
        padded = np.concatenate([source, np.zeros(size)])
        f = np.fft.rfftfreq(size, 1 / RATE)
        path = np.array(path, float)
        for start in range(0, n, hop):
            at = start / n * (len(path) - 1)
            i = min(int(at), len(path) - 2)
            vowel = (path[i] + (path[i + 1] - path[i]) * (at - i)) * scale
            shape = np.zeros_like(f)
            for centre, width, level in zip((*vowel, 3500 * scale, 4500 * scale), (95, 120, 190, 280, 380), (1, .62, .30, .16, .08)):
                shape += level / np.sqrt(1 + ((f - centre) / width) ** 2)
            piece = np.fft.irfft(np.fft.rfft(padded[start:start + size] * window) * shape, size) * window
            out[start:start + size] += piece
            norm[start:start + size] += window ** 2
        out = out[:n] / np.maximum(norm[:n], .1)
        return out / max(1e-9, np.std(out))

    def bubbles(self, n, count, low=180, high=900):
        """Air rising through water: short sines that climb as they die."""
        out = np.zeros(n)
        for _ in range(count):
            at, length = self.rng.integers(0, max(1, n - 2200)), self.rng.uniform(.018, .07)
            t = self.clock(length)
            f = self.rng.uniform(low, high)
            drop = np.sin(2 * np.pi * (f * t + f * 5 * t * t)) * np.exp(-t / length * 4.5) * np.minimum(1, t / .002)
            end = min(n, at + len(t))
            out[at:end] += drop[:end - at] * self.rng.uniform(.3, 1)
        return out

    def breath(self, name, n, speed):
        x, rate = read(TAKES / f"{name}.wav")
        x = signal.resample_poly(x, RATE, int(rate * speed))
        loud = np.flatnonzero(np.abs(x) > .03 * np.max(np.abs(x)))
        x = x[loud[0]:]
        x = np.pad(x, (0, max(0, n - len(x))))[:n]
        return x / max(1e-9, np.std(x))


def shape(n, *points):
    x, y = zip(*points)
    return np.interp(np.linspace(0, 1, n), x, y)


def drive(x, amount):
    return np.tanh(x / max(1e-9, np.std(x)) * amount) / amount


def voice(t, seconds, body, pitch, level, vowels, rasp=0, air=.35, water=0, take=None):
    _, base, scale, rough, wet, stray = body
    n = round(seconds * RATE)
    curve = base * shape(n, *pitch) * (1 + stray * .5 * t.wander(n, 3))
    rough = min(1, rough + rasp)
    source = t.pulses(curve, rough) + (air + .15 * rough) * t.noise(n, 400, 7000)
    x = t.tract(source, vowels, scale)
    # The rattle of a chest that still has the sea in it.
    flutter = 1 - .55 * wet * np.clip(.5 + .7 * t.wander(n, 24), 0, 1)
    x = drive(x * flutter, 1 + 1.6 * rough)
    if take:
        x = x + .6 * t.breath(take, n, .72 + .22 * scale)
    x = x / np.std(x) + (water + wet) * .85 * t.bubbles(n, int(seconds * 26 * (water + wet))) / .1 * .12
    return x * shape(n, *level)


def moan(t, body, kind):
    seconds = (2.5, 2.9, 3.2, 2.3, 3.0)[body] + .3 * kind
    vowels = ([OO, OH, UH, OO], [UH, AH, OH, UH])[kind]
    rise = ((0, .86), (.3, 1.12), (.7, 1.0), (1, .74)) if kind == 0 else ((0, 1.05), (.2, .9), (.55, 1.2), (1, .7))
    return voice(t, seconds, BODIES[body], rise, ((0, 0), (.14, .7), (.45, 1), (.72, .75), (1, 0)), vowels,
                 take=f"Brine{1 + (body + kind) % 3}")


def warn(t, body):
    # Air dragged in through water, then a growl that does not stop until it moves.
    inhale = round(.48 * RATE)
    drag = t.tract(t.noise(inhale, 500, 6500), [EH, AH], BODIES[body][2]) * shape(inhale, (0, 0), (.7, 1), (1, .15)) * .8
    drag += t.bubbles(inhale, 14) * .5
    growl = voice(t, .95, BODIES[body], ((0, .72), (.6, .95), (1, 1.25)), ((0, 0), (.12, .7), (.85, 1), (1, 0)), [UH, OH, AH], rasp=.35, water=.3)
    return np.concatenate([drag, growl])


def grab(t, body):
    x = voice(t, (1.05, 1.25, 1.35, 1.15, 1.45)[body], BODIES[body], ((0, 1.5), (.12, 2.6), (.5, 2.3), (1, 1.1)),
              ((0, 0), (.025, 1), (.45, .9), (.75, .5), (1, 0)), [EH, AH, AH, UH], rasp=.2, air=.2, water=.2, take="BreathDeep")
    return drive(x, 2.0)


def click(t, body):
    _, base, scale, *_ = BODIES[body]
    n = round((.75 + .08 * body) * RATE)
    x = np.zeros(n)
    at, gap = .02, .075 / scale
    while at < n / RATE - .1:
        k = t.clock(.035)
        tock = sum(np.sin(2 * np.pi * f * scale * k) * np.exp(-k / d) for f, d in ((820, .006), (1500, .004), (240, .010)))
        i = int(at * RATE)
        x[i:i + len(k)] += tock * t.rng.uniform(.5, 1)
        gap *= t.rng.uniform(.82, 1.22)
        at += max(.032, gap)
    x += t.bubbles(n, 9) * .35
    x += t.tract(t.noise(n, 500, 5000), [UH, AH], scale) * .05
    return x * shape(n, (0, 1), (.7, .85), (1, 0))


CRANE = ("Crane", 82, .92, .55, .12, .05)
BOSS = ("Crane", 58, .78, .80, .30, .08)


def spotted(t, body):
    # A broken word that never becomes one.
    first = voice(t, .42, body, ((0, 1.0), (.4, 1.5), (1, 1.2)), ((0, 0), (.08, 1), (.8, .8), (1, 0)), [UH, EH], rasp=.15, take="BreathCrane")
    gap = np.zeros(round(.06 * RATE))
    second = voice(t, 1.05, body, ((0, 1.25), (.2, 1.6), (1, .7)), ((0, 0), (.06, 1), (.4, .9), (1, 0)), [OH, AH, UH], rasp=.35)
    return np.concatenate([first * .8, gap, second])


def inhale(t, body):
    n = round(.52 * RATE)
    x = t.tract(t.noise(n, 350, 6000), [UH, EH], body[2]) + .5 * t.pulses(np.full(n, body[1] * 1.7), .9) * shape(n, (0, 0), (.6, .1), (1, .5))
    return x * shape(n, (0, 0), (.75, 1), (.93, .7), (1, 0))


def hurt(t, body):
    return voice(t, .62, body, ((0, 1.9), (.2, 1.6), (1, .8)), ((0, 0), (.03, 1), (.4, .7), (1, 0)), [AH, UH], rasp=.3, take="BreathDeep")


def swing(t):
    n = round(.42 * RATE)
    k = np.arange(n) / RATE
    low, high = t.noise(n, 160, 700), t.noise(n, 900, 4200)
    near = np.exp(-((k - .20) / .062) ** 2)
    cloth = t.noise(n, 1200, 6000) * (np.exp(-((k - .11) / .02) ** 2) + .7 * np.exp(-((k - .27) / .025) ** 2))
    return low * near + .55 * high * near ** 1.5 + .3 * cloth


def blow(t):
    n = round(.55 * RATE)
    k = np.arange(n) / RATE
    body = np.sin(2 * np.pi * (62 * k + 1.9 * (1 - np.exp(-k / .02)))) * np.exp(-k / .085)
    flesh = t.noise(n, 180, 1300) * np.exp(-k / .028)
    slap = t.noise(n, 1500, 6500) * np.exp(-k / .009)
    bone = np.sin(2 * np.pi * 340 * k) * np.exp(-k / .013)
    coat = t.noise(n, 900, 4000) * np.exp(-((k - .13) / .05) ** 2)
    return 1.5 * body + .55 * flesh + .35 * slap + .5 * bone + .08 * coat


def recorded(name):
    x, rate = read(AUDIO / name)
    return signal.resample_poly(x, RATE, rate) if rate != RATE else x


def pound(t):
    knock = recorded("SFX/Creatures/drowned_knock.wav")
    slam = recorded("SFX/Doors/door_slam.wav") if (AUDIO / "SFX/Doors/door_slam.wav").exists() else knock
    rattle = recorded("SFX/Doors/door_rattle.wav") if (AUDIO / "SFX/Doors/door_rattle.wav").exists() else knock
    n = round(1.25 * RATE)
    x = np.zeros(n)
    for at, level in ((0, .85), (.34, .7), (.62, 1)):
        for part, gain, speed in ((knock, 1, .74), (slam, .8, .66), (rattle, .35, .95)):
            y = np.interp(np.arange(0, len(part) - 1, speed), np.arange(len(part)), part) * gain * level
            i = int((at + t.rng.uniform(0, .012)) * RATE)
            y = y[:n - i]
            x[i:i + len(y)] += y
    return x


def scratch(t):
    n = round(1.9 * RATE)
    k = np.arange(n) / RATE
    x = np.zeros(n)
    for start, length in ((.05, .75), (.95, .85)):
        local = np.clip((k - start) / length, 0, 1)
        drag = np.sin(np.pi * local) ** .6 * (local > 0) * (local < 1)
        for nail in range(4):
            # Each nail catches in the grain and lets go again.
            rate = 34 + 9 * nail + 16 * local + 5 * t.wander(n, 5)
            phase = np.cumsum(rate) / RATE
            x += np.exp(-(phase % 1) * 7) * t.noise(n, 900 + 420 * nail, 2600 + 800 * nail) * drag * .3
        x += t.noise(n, 220, 600) * drag * .22
    return x


def finish(x, rms):
    x = np.asarray(x, float) - np.mean(x)
    x = signal.sosfilt(signal.butter(2, 35, "high", fs=RATE, output="sos"), x)
    edge = round(.004 * RATE)
    x[:edge] *= np.linspace(0, 1, edge)
    x[-edge * 4:] *= np.linspace(1, 0, edge * 4)
    # Level by the loud part, so a quiet tail does not push the attack into the ceiling.
    frames = np.array([np.sqrt(np.mean(p ** 2)) for p in np.array_split(x, max(1, len(x) // 2205))])
    x *= 10 ** (rms / 20) / max(1e-9, np.percentile(frames, 80))
    ceiling = .72
    return np.where(np.abs(x) > ceiling * .7, np.sign(x) * (ceiling * .7 + ceiling * .3 * np.tanh((np.abs(x) - ceiling * .7) / (ceiling * .3))), x)


def cues():
    for i, body in enumerate(BODIES):
        yield f"drowned.moan.{i}", f"{body[0]} low moan", "Shanty", "Voice", -19, lambda t, i=i: moan(t, i, 0)
        yield f"drowned.moan2.{i}", f"{body[0]} rising moan", "Shanty", "Voice", -19, lambda t, i=i: moan(t, i, 1)
        yield f"drowned.warn.{i}", f"{body[0]} wet breath before a grab", "Shanty", "Voice", -17, lambda t, i=i: warn(t, i)
        yield f"drowned.grab.{i}", f"{body[0]} scream as it takes hold", "Shanty", "Voice", -13, lambda t, i=i: grab(t, i)
        yield f"drowned.click.{i}", f"{body[0]} throat clicks", "Shanty", "Voice", -20, lambda t, i=i: click(t, i)
    for prefix, body in (("crane.", CRANE), ("crane.boss.", BOSS)):
        yield prefix + "spotted", "Crane sees Daniel", "Shanty", "Voice", -15, lambda t, b=body: spotted(t, b)
        yield prefix + "inhale", "Crane draws breath before a blow", "Shanty", "Voice", -18, lambda t, b=body: inhale(t, b)
        yield prefix + "hurt", "Crane is shoved off", "Shanty", "Voice", -16, lambda t, b=body: hurt(t, b)
    yield "crane.swing", "Arm and coat through the air", "World", "SFX", -18, swing
    yield "crane.blow", "A fist lands", "World", "SFX", -13, blow
    yield "drowned.pound", "Three blows against the wood", "Door", "SFX", -15, pound
    yield "drowned.scratch", "Nails down the door", "Door", "SFX", -21, scratch


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--only", help="Render cues that start with this")
    args = parser.parse_args()
    data = json.loads(CATALOG.read_text())
    bindings = BINDINGS.read_text()
    template = (AUDIO / "Enemies/drowned_step2.wav.meta").read_text()
    for cue_id, description, profile, bus, level, make in cues():
        if args.only and not cue_id.startswith(args.only):
            continue
        samples = finish(make(Throat(cue_id)), level)
        path = AUDIO / "Enemies" / (cue_id.replace(".", "_") + ".wav")
        wavfile.write(path, RATE, np.round(samples * 32767).astype(np.int16))
        meta = path.with_name(path.name + ".meta")
        if not meta.exists():
            guid = hashlib.sha256(path.as_posix().encode()).hexdigest()[:32]
            meta.write_text(re.sub(r"^guid: \w+", "guid: " + guid, template, flags=re.M))
        guid = re.search(r"^guid: (\w+)", meta.read_text(), re.M)[1]
        entry = dict(id=cue_id, category="Enemies", description=description, loop=False, seconds=round(len(samples) / RATE, 4),
                     where="At the body or the door", filename=path.name, directory="Enemies", search=cue_id, profile=profile,
                     bus=bus, fallback="", protectedClip=False)
        data["entries"] = [e for e in data["entries"] if e["id"] != cue_id] + [entry]
        if not re.search(r"^  - id: " + re.escape(cue_id) + "$", bindings, re.M):
            bindings = bindings.rstrip("\n") + f"\n  - id: {cue_id}\n    clip: {{fileID: 8300000, guid: {guid}, type: 3}}\n"
        print(f"{cue_id:22} {len(samples) / RATE:5.2f} s  peak {np.max(np.abs(samples)):.2f}  rms {20 * np.log10(np.std(samples)):.1f}")
    CATALOG.write_text(json.dumps(data, indent=2, ensure_ascii=False) + "\n")
    BINDINGS.write_text(bindings)


if __name__ == "__main__":
    main()
