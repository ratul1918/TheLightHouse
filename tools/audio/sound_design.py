"""Render the Harrow Rock sound library from original deterministic synthesis."""
import argparse
import hashlib
import json
from pathlib import Path
import re

import numpy as np
import soundfile as sf
from scipy import signal

RATE = 48000
AUDIO = Path("Assets/_Project/Audio")
RESOURCES = Path("Assets/_Project/Resources")
CATALOG = RESOURCES / "AudioCueCatalog.json"
BINDINGS = RESOURCES / "AudioCueBindings.asset"
DELIVERIES = Path("tools/audio/production-cues.json")
NEW_CUES = {
    "ferry.engine": ("Ferry diesel under load", "Ambience", "Ambience", "World", 12, True),
    "ferry.hull": ("Water around ferry planks", "Ambience", "Ambience", "World", 16, True),
    "ferry.rope": ("Mooring line creak and deck movement", "Ambience", "Ambience", "World", 2.2, False),
    "ambience.investigation": ("Quiet stone room tone", "Ambience", "Ambience", "Screen", 24, True),
    "ambience.window.storm": ("Storm rattles the tower windows", "Ambience", "Ambience", "Screen", 18, True),
    "device.fuse.hinge": ("Fuse box hinge and latch", "SFX/Devices", "SFX", "World", .72, False),
    "device.fuse.pull": ("Cartridge pulled from spring clips", "SFX/Devices", "SFX", "World", .32, False),
    "device.fuse.seat": ("Cartridge seated in spring clips", "SFX/Devices", "SFX", "World", .32, False),
    "device.fuse.switch": ("Ceramic breaker toggled", "SFX/Devices", "SFX", "World", .32, False),
    "device.fuse.fault": ("Brief contact arc and open relay", "SFX/Devices", "SFX", "World", .57, False),
    "device.fuse.live": ("Auxiliary relay closes", "SFX/Devices", "SFX", "World", .55, False),
    "device.generator.restart": ("Starter turns and fails to catch", "SFX/Devices", "SFX", "World", 1.1, False),
    "device.pour.stream": ("Fuel stream hitting a metal reservoir", "SFX/Devices", "SFX", "World", 6, True),
    "device.pour.cap": ("Jerrycan cap and retaining chain", "SFX/Devices", "SFX", "World", .55, False),
    "device.pour.stop": ("Fuel stream breaks and can settles", "SFX/Devices", "SFX", "World", .68, False),
    "device.lock.wheel": ("Padlock number wheel detent", "SFX/Devices", "SFX", "World", .32, False),
    "device.lock.denied": ("Tight shackle against tumblers", "SFX/Devices", "SFX", "World", .48, False),
    "device.lock.open": ("Released spring shackle", "SFX/Devices", "SFX", "World", .56, False),
    "device.tape.button": ("Tape transport switch", "SFX/Devices", "SFX", "World", .46, False),
    "crane.boss.breath": ("Crane's formant-darkened breath", "SFX/Creatures", "Voice", "Shanty", 4.5, True),
    "drowned.exhale": ("Waterlogged exhale after movement", "SFX/Creatures", "Voice", "Shanty", 1.8, False),
    "drowned.retreat": ("Shallows figures sliding back into the sea", "SFX/Creatures", "SFX", "World", 3.2, False),
    "music.unease": ("Bowed metal and distant low strings", "Music", "Music", "Screen", 32, True),
    "music.exposed": ("Sparse irregular tension after a visible threat", "Music", "Music", "Screen", 24, True),
    "music.farewell": ("Faint harmonics of the Crane motif", "Music", "Music", "Screen", 32, True),
}
RMS = -23


def clock(seconds):
    return np.arange(round(seconds * RATE)) / RATE


class Take:
    def __init__(self, cue):
        self.id = cue["id"]
        self.loop = cue["loop"]
        self.t = clock(cue["seconds"])
        self.rng = np.random.default_rng(int.from_bytes(hashlib.sha256(self.id.encode()).digest()[:8], "little"))
        self.samples = np.zeros(len(self.t))

    def noise(self, low, high):
        # Filter on the ring so noise-based beds retain their color across the loop seam.
        f = np.fft.rfftfreq(len(self.t), 1 / RATE)
        shape = (1 + (low / np.maximum(f, .01))**6)**-.5 / np.sqrt(1 + (f / high)**8)
        sample = np.fft.irfft(np.fft.rfft(self.rng.standard_normal(len(self.t))) * shape, n=len(self.t))
        return sample / max(1e-8, np.std(sample))

    def sine(self, frequency, phase=0):
        if self.loop:
            frequency = round(frequency * len(self.t) / RATE) * RATE / len(self.t)
        return np.sin(2 * np.pi * frequency * self.t + phase)

    def burst(self, at, amount, decay, low, high, modes=()):
        pulse = self.t - at
        if self.loop:
            pulse %= len(self.t) / RATE
        positive = np.maximum(pulse, 0)
        env = (pulse >= 0) * np.minimum(positive / .003, 1) * np.exp(-positive / decay)
        partials = self.noise(low, high) * .50
        for index, freq in enumerate(modes):
            partials += np.sin(2 * np.pi * freq * pulse) * (.66 / (index + 1))
        self.samples += amount * env * partials

    def finish(self, rms=RMS, peak=.82):
        result = self.samples
        if not self.loop:
            fade = min(len(result) // 4, round(.038 * RATE))
            result[:fade] *= np.linspace(0, 1, fade)**.6
            result[-fade:] *= np.linspace(1, 0, fade)
        result = np.tanh(result * .72)
        return result * min(10**(rms / 20) / max(1e-8, np.std(result)), peak / max(1e-8, np.abs(result).max()))


def footstep(take):
    _, surface, gait, variation = take.id.split(".")
    energy = {"walk": .70, "sprint": 1.12, "crouch": .42, "takeoff": .60, "land": 1.22}[gait]
    low, high, modes = {
        "wood": (75, 1900, (112, 183, 325)),
        "stone": (95, 2900, (95, 220)),
        "metal": (160, 6500, (285, 689, 1197)),
        "sand": (420, 4100, ()),
        "water": (240, 3500, (330, 666)),
        "wetstone": (190, 3500, (146, 350)),
        "gravel": (320, 5900, (225, 365)),
    }[surface]
    variance = 1.06 if variation == "02" else .95
    take.burst(.016, energy, .032, low, high, tuple(x * variance for x in modes))
    take.burst(.069 if gait != "sprint" else .052, energy * .58, .039, low, high * .67, modes[:2])
    if surface in ("sand", "gravel", "water", "wetstone"):
        time = take.t
        take.samples += .28 * energy * take.noise(low, high) * (1 - np.exp(-time / .012)) * np.exp(-time / .10)
        for index in range(3):
            take.burst(.074 + .035 * index, .09 * energy, .020, low, high)
    return take.finish(-27 + 4 * energy, .77)


def water(take, low, high, swell):
    movement = .62 + .25 * take.sine(swell, .6) + .13 * take.sine(swell * 1.52, 1.1)
    take.samples += take.noise(low, high) * movement * .39
    take.samples += take.noise(520, 3900) * np.maximum(0, movement - .36)**2 * .45


def thunder(take):
    time = take.t
    indoor = take.id.endswith(".in")
    take.burst(.06, .62 if indoor else 1.05, .19, 34, 490 if indoor else 1250, (43, 58))
    for at, scale in ((.20,.83), (.46,.63), (.78,.42), (1.25,.24)):
        take.burst(at, scale, .31, 29, 330 if indoor else 690, (34, 63, 106))
    take.samples += .23 * take.noise(28, 188) * (1 - np.exp(-time / .17)) * np.exp(-time / .84)


def ambience(take):
    key = take.id
    t = take.t
    if "thunder" in key:
        thunder(take)
    elif key in ("ambience.sea", "ambience.shore", "ambience.calm", "ferry.hull"):
        water(take, 48 if key == "ambience.sea" else 95, 780 if key == "ferry.hull" else 1400, .21)
        if key == "ferry.hull":
            for at in np.arange(.6, t[-1], 2.8):
                take.burst(at, .18, .19, 160, 2300, (250, 410))
    elif "rain" in key or "window.storm" in key:
        enclosed = key != "ambience.rain.out"
        take.samples += .21 * take.noise(125 if enclosed else 440, 2500 if enclosed else 8500)
        count = round(t[-1] * (23 if enclosed else 53))
        for at, hz in zip(take.rng.uniform(0, t[-1], count), take.rng.uniform(330, 1500, count)):
            pulse = (t - at) % (len(t) / RATE)
            take.samples += .12 * np.sin(2 * np.pi * hz * pulse) * np.exp(-pulse / (.012 if enclosed else .008))
    elif "wind" in key or "investigation" in key:
        strength = .20 if "investigation" in key else .64
        gust = (.56 + .30 * take.sine(.22, .75) + .14 * take.sine(.088, 2.4))**2
        take.samples += strength * gust * take.noise(70, 980)
        take.samples += .085 * gust * take.sine(183 if "tower" in key else 94)
    elif key in ("ambience.birds", "ambience.gulls"):
        seabird = key.endswith("gulls")
        for at in take.rng.uniform(1.25, t[-1] - 1, 4 if seabird else 10):
            duration = take.rng.uniform(.25, .57) if seabird else take.rng.uniform(.10, .20)
            u = np.clip((t - at) / duration, 0, 1)
            hz = take.rng.uniform(660, 1000) if seabird else take.rng.uniform(1900, 3200)
            call = np.sin(2 * np.pi * duration * (hz * u + .33 * hz * np.sin(np.pi * u) / np.pi))
            take.samples += .05 * call * np.sin(np.pi * u)**1.6 * (.68 + .32 * np.sin(25 * u)**2)
    elif key == "ambience.drone":
        take.samples += .26 * (take.sine(56) + .23 * take.sine(112.4)) * (.70 + .3 * take.sine(.14))
        take.samples += .055 * take.noise(50, 250)
    else:
        for at, amp in ((.13, .65), (.69, .36), (1.29, .23)):
            take.burst(at, amp, .20, 100, 2500, (180, 293, 615) if "pipe" in key or "buoy" in key else (116, 298))
    return take.finish(-26 if take.loop else -22, .78)


def motor(take, frequency, rumble, rattles):
    for harmonic, scale in enumerate((.23, .27, .18, .11, .07, .06), 1):
        take.samples += scale * take.sine(harmonic * frequency, harmonic * .73)
    take.samples *= .73 + .20 * take.sine(rumble) + .07 * take.sine(rumble * .53)
    take.samples += .16 * take.noise(85, 930)
    if take.loop:
        for at in np.arange(.06, take.t[-1], rattles):
            take.burst(at, .18, .022, 380, 2600, (385, 780))


def texture(take):
    key = take.id
    t = take.t
    if key in ("ferry.engine", "device.generator.hum", "device.reels", "device.glass", "device.mechanism"):
        settings = {
            "ferry.engine": (58, 2.7, .34), "device.generator.hum": (65, 3.7, .27),
            "device.reels": (63, 1.8, .41), "device.glass": (155, .9, 9),
            "device.mechanism": (39, 1.4, .43),
        }
        motor(take, *settings[key])
    elif "crank.gear" in key or "crank.chain" in key or "lantern.chain" in key:
        for i, at in enumerate(np.arange(.04, t[-1], .15 if "gear" in key else .23)):
            take.burst(at, .24 + .10 * (i % 3), .067, 180, 4800, (256, 643, 1328))
            take.burst(at + .037, .18, .036, 380, 3200, (435, 790))
    elif any(x in key for x in ("static", "hiss", "steam", "stove", "pour.stream")):
        low, high = (390, 4600) if "static" in key or "hiss" in key else (125, 3100)
        take.samples += .27 * take.noise(low, high) * (.73 + .18 * take.sine(1.53) + .09 * take.sine(.73))
        if "pour" in key:
            take.samples += .16 * take.noise(640, 2900) * (.54 + .46 * take.sine(7.2)**2)
    elif key == "crane.boss.breath":
        original, rate = sf.read(AUDIO / "Voice/ThomasCrane/CRANE_BREATH_IDLE.wav", always_2d=True)
        source = np.mean(original, axis=1)
        for pitch, amount in ((.84, .69), (.61, .20)):
            positions = np.mod(t * pitch * rate, len(source))
            take.samples += np.interp(positions, np.arange(len(source)), source, period=len(source)) * amount
        take.samples = signal.sosfilt(
            signal.butter(2, (85, 2450), btype="bandpass", fs=RATE, output="sos"), take.samples)
        take.samples += .032 * take.noise(120, 690) * (.62 + .38 * take.sine(2.7)**2)
        seam = round(.18 * RATE)
        fade = np.sin(np.linspace(0, np.pi / 2, seam))**2
        take.samples[-seam:] = take.samples[-seam:] * (1 - fade) + take.samples[:seam] * fade
        take.samples = take.samples[seam:]
    elif "heart" in key:
        for at in np.arange(.14, t[-1], .9):
            take.burst(at, .7, .034, 35, 125, (51,))
            take.burst(at + .15, .45, .045, 35, 125, (47,))
    else:
        breathing = (.54 + .46 * take.sine(.64, .7))**2
        take.samples += .44 * take.noise(160, 2300) * breathing
        if not key.startswith("movement."):
            for i, frequency in enumerate((68, 115, 233, 316)):
                take.samples += .11 * take.sine(frequency, i * .5) * breathing * (.55 + .45 * take.sine(3)**2)
    return take.finish(-28, .72)


def machinery(take):
    key = take.id
    time = take.t
    if "generator." in key:
        motor(take, 52 if key.endswith("death") else 44, 6.1, .29)
        env = np.exp(-time / (.28 if key.endswith("death") else .50))
        take.samples *= env * (.56 + .44 * np.sin(34 * time)**2)
        take.burst(.08, .76, .065, 350, 2900, (74, 173))
        take.burst(.52 if key.endswith("restart") else .20, .50, .080, 220, 3600, (105, 316))
    elif "pour" in key or "ignite" in key or "retreat" in key or "shuffle" in key or "exhale" in key:
        water(take, 155, 4100, 2.6)
        take.samples *= (1 - np.exp(-time / .047)) * np.exp(-time / (.72 if "retreat" in key else .23))
        if "exhale" not in key:
            take.burst(.09, .54, .07, 490, 4400, (297, 645))
            take.burst(.22, .20, .09, 420, 2700, (381,))
    elif any(x in key for x in ("page", "ledger", "cloth", "rope", "creak", "shelf", "hinge")):
        take.samples += .25 * take.noise(280, 5200) * np.sin(np.pi * time / (time[-1] + .0001))**2
        weight = .54 if "door" in key or "hinge" in key else .23
        take.burst(.045, weight, .08, 115, 2200, (143, 289) if weight > .4 else ())
        take.burst(time[-1] * .65, weight * .63, .11, 145, 4800, (245, 520) if weight > .4 else ())
    else:
        ringing = 1.0 if any(x in key for x in ("key", "switch", "tape", "lock", "fuse", "dial")) else .74
        tone = take.rng.uniform(.76, 1.28)
        modes = tuple(tone * x for x in (267, 550, 1130, 2380))
        take.burst(.014, .81, .045 * ringing, 165, 4200, modes)
        if "fault" in key or "live" in key:
            take.burst(.08, .53, .026, 890, 7600, (402, 1050))
            take.burst(.200, .44, .040, 145, 1200, (94, 127))
        elif not key.endswith(("ui.hover", "ui.click")):
            take.burst(min(.14, time[-1] * .46), .38, .038, 260, 3600, modes[1:])
    return take.finish(-22 if "generator" in key else -24, .8)


def score(take):
    note_sets = {
        "music.unease": (55, 82.41, 130.81),
        "music.tension": (49, 73.42, 103.83, 146.83),
        "music.exposed": (55, 65.41, 92.5, 110),
        "music.farewell": (130.81, 116.54, 110, 98),
    }
    notes = note_sets.get(take.id, (55, 82.41, 123.47))
    t = take.t
    for i, note in enumerate(notes):
        body = np.zeros(len(t))
        for h in range(1, 7):
            body += take.sine(note * h * (1 + i * .0013), i + h) * np.exp(-h / 2.5) / h**.6
        motion = (.52 + .46 * take.sine(.10 + .023 * i, i * 1.4))**2
        take.samples += (.34 / (1 + i * .55)) * body * motion
    if take.id == "music.farewell":
        for i, tone in enumerate((261.63, 233.08, 220, 196, 220, 233.08, 261.63)):
            take.burst(3 + i * 3.1, .15, .85, 240, 470, (tone, 2 * tone))
    if take.id == "music.exposed":
        for at in (1.6, 4.1, 6.8, 11.2, 17.35, 21.7):
            take.burst(at, .21, .32, 50, 630, (53, 82))
    take.samples += .045 * take.noise(75, 870)
    if not take.loop:
        take.samples *= np.sin(np.pi * t / (t[-1] + .0001))**1.35
    left = take.finish(-26 if take.loop else -23, .70)
    phase_offset = int(.006 * RATE)
    right = .73 * left + .27 * np.roll(left, phase_offset)
    if not take.loop:
        right[:phase_offset] *= np.linspace(0, 1, phase_offset)
    return np.stack([left, right], axis=-1)


def render(cue):
    take = Take(cue)
    if take.id.startswith("footstep."):
        return footstep(take)
    if take.id.startswith("music."):
        return score(take)
    if take.id.startswith("ambience.") or take.id == "ferry.hull":
        output = ambience(take)
        if take.loop and cue["profile"] == "Screen":
            secondary = .80 * output + .17 * np.roll(output, int(.009 * RATE))
            return np.stack([output, secondary], axis=-1)
        return output
    return texture(take) if take.loop else machinery(take)


def path_for(cue):
    return AUDIO / cue["directory"] / cue["filename"]


def new_entries():
    for id, (description, directory, bus, profile, seconds, loop) in NEW_CUES.items():
        yield dict(id=id, category="Ambience" if bus == "Ambience" else bus, description=description,
                   where="Campaign", filename=id.replace(".", "_") + ".wav", directory=directory, search="",
                   profile=profile, bus=bus, fallback="", seconds=seconds, loop=loop, protectedClip=False)


def setup_asset(path, cue):
    meta = path.with_name(path.name + ".meta")
    long_bed = cue["loop"] and cue["profile"] == "Screen" and cue["seconds"] >= 15
    short_effect = not cue["loop"] and cue["seconds"] <= 1.0
    if meta.exists():
        content = meta.read_text()
    else:
        template = (AUDIO / "SFX/Devices/device_dial.wav.meta").read_text()
        guid = hashlib.sha256(path.as_posix().encode()).hexdigest()[:32]
        content = re.sub(r"^guid: \w+", "guid: " + guid, template, flags=re.M)
    content = re.sub(r"^(    loadType:) \d+", rf"\g<1> {2 if long_bed else 0 if short_effect else 1}", content, flags=re.M)
    content = re.sub(r"^(    compressionFormat:) \d+", rf"\g<1> {0 if short_effect else 1}", content, flags=re.M)
    content = re.sub(r"^(  forceToMono:) \d+", rf"\g<1> {0 if cue['profile'] == 'Screen' else 1}", content, flags=re.M)
    content = re.sub(r"^(  normalize:) \d+", r"\g<1> 0", content, flags=re.M)
    meta.write_text(content)
    return re.search(r"^guid: (\w+)", content, re.M)[1]


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("masters", type=Path, help="Destination for 48 kHz floating-point masters outside Unity")
    parser.add_argument("--install", action="store_true")
    parser.add_argument("--cue", action="append", help="Render only these cue IDs")
    args = parser.parse_args()
    data = json.loads(CATALOG.read_text())
    originals = {x["path"]: x["checksum"] for x in json.loads((AUDIO / "generated-placeholders.json").read_text())["entries"]}
    planned = {cue["id"]: cue for cue in new_entries()}
    cues = [cue for cue in data["entries"] if cue["id"] not in planned] + list(planned.values())
    bindings = BINDINGS.read_text()
    count = 0
    deliveries = json.loads(DELIVERIES.read_text()) if DELIVERIES.exists() else {}
    for cue in cues:
        cue_id = cue["id"]
        if args.cue and cue_id not in args.cue:
            continue
        path = path_for(cue)
        checksum = hashlib.sha256(path.read_bytes()).hexdigest() if path.exists() else None
        original = checksum is not None and checksum == originals.get(path.as_posix())
        known = cue_id in deliveries
        if not original and not known and cue_id not in planned:
            continue
        if args.install and path.exists() and not original and not (
            known and checksum == deliveries[cue_id]["sha256"]
        ):
            print(f"Preserving edited audio {path}")
            continue
        samples = render(cue)
        master = args.masters / cue["directory"] / cue["filename"]
        master.parent.mkdir(parents=True, exist_ok=True)
        sf.write(master, samples, RATE, subtype="FLOAT")
        if args.install:
            path.parent.mkdir(parents=True, exist_ok=True)
            sf.write(path, samples, RATE, subtype="PCM_16")
            guid = setup_asset(path, cue)
            deliveries[cue_id] = {"path": path.as_posix(), "sha256": hashlib.sha256(path.read_bytes()).hexdigest()}
            if not re.search(r"^  - id: " + re.escape(cue["id"]) + "$", bindings, re.M):
                bindings += f"  - id: {cue['id']}\n    clip: {{fileID: 8300000, guid: {guid}, type: 3}}\n"
        count += 1
    if args.install:
        data["entries"] = cues
        CATALOG.write_text(json.dumps(data, indent=2) + "\n")
        BINDINGS.write_text(bindings)
        DELIVERIES.write_text(json.dumps(deliveries, indent=2) + "\n")
    print(f"Rendered {count} mix-ready cues at {RATE} Hz")


if __name__ == "__main__":
    main()
