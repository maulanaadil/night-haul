#!/usr/bin/env python3
"""Makes the ghosts' voices from real recordings. Needs ffmpeg. Close Unity first.

The recordings are CC0 clips from FSD50K (https://zenodo.org/records/4060432), downloaded from its Hugging Face copy.
Each voice lists its takes in order. The first is the one the game uses: to change a voice, move another to the front.

  make_voices.py             writes the first take of every voice into the project
  make_voices.py --all DIR   writes every take into DIR as <Voice>-A.wav, -B.wav, ... to listen to
"""
import concurrent.futures as cf
import math
import pathlib
import random
import re
import struct
import subprocess
import sys
import tempfile
import urllib.request
import wave
from typing import NamedTuple

ROOT = pathlib.Path(__file__).resolve().parent.parent
OUT = ROOT / "Assets/NightHaul/Art/ThirdParty/FSD50K"
SOURCE = "https://huggingface.co/datasets/Fhrozen/FSD50k/resolve/main/clips"
AGENT = {"User-Agent": "generic-asset-fetch/1.0"}
RATE = 44100
TAIL = 1.4


class Take(NamedTuple):
    clip: str            # split/number in FSD50K
    start: float         # seconds
    end: float
    semitones: float = 0
    pace: float = 1      # below 1 is slower
    echo: float = 0.3    # how much of the empty house is heard around the voice
    clean: bool = False  # take out steady background noise


# How loud each kind of sound is, in LUFS
LOUDNESS = {"Laugh": -16, "Murmur": -19, "Shriek": -11, "Gasp": -17, "Caught": -11}

VOICES = {
    "LaughPutih": [Take("dev/336402", 1.1, 5.2, 1, 0.95, 0.4), Take("dev/333861", 0.9, 5.9, 1, 0.95, 0.4, True), Take("dev/218188", 1.8, 4.6, 0, 0.9, 0.4)],
    "LaughMerah": [Take("dev/218177", 9.4, 16.2, -1, 1, 0.3), Take("dev/368385", 1.8, 5.3, -1, 0.95, 0.35), Take("dev/315934", 0, 3.4, 0, 1, 0.1)],
    "LaughHitam": [Take("dev/385854", 1.9, 4.8, -4, 0.8, 0.45), Take("dev/223851", 0, 3.7, -4, 0.8, 0.45), Take("dev/336403", 4.8, 9.2, -6, 0.8, 0.45)],
    "MurmurPutih": [Take("eval/172738", 9.8, 18.3, 0, 1, 0.35), Take("dev/99499", 4.5, 12.6, 0, 1, 0.35), Take("eval/359154", 7.3, 14.8, 0, 1, 0.35)],
    "MurmurMerah": [Take("dev/368388", 6.4, 13.2, -2, 0.95, 0.3), Take("dev/99499", 12.1, 20, -3, 1, 0.3), Take("eval/433735", 0, 6.6, 0, 1, 0.1)],
    "MurmurHitam": [Take("dev/223848", 0, 10.6, -2, 1, 0.15), Take("dev/238498", 0.4, 12.6, -2, 1, 0.1), Take("dev/183565", 0.2, 9.4, -3, 0.9, 0.45, True)],
    "ShriekPutih": [Take("dev/169811", 0.27, 1.85, 0, 0.9, 0.3), Take("dev/222545", 0, 2.17, 0, 1, 0.3, True), Take("eval/82418", 0, 3.1, 0, 1, 0.3)],
    "ShriekMerah": [Take("dev/241592", 0.12, 3.35, 0, 1, 0.25), Take("dev/241515", 0.27, 1.9, 0, 0.9, 0.35), Take("dev/384213", 10.7, 12.8, 0, 1, 0.3)],
    "ShriekHitam": [Take("eval/433735", 8.06, 11.3, -2, 1, 0.15), Take("dev/241592", 0.12, 3.35, -6, 1, 0.35), Take("dev/241515", 0.27, 1.9, -6, 0.75, 0.35)],
    "Gasp": [Take("dev/343878", 0, 0.58, 0, 0.8, 0.35), Take("dev/394732", 0.3, 1.7, 0, 1, 0.1), Take("dev/232472", 3.4, 4.1, 0, 0.9, 0.35)],
}

# The moment she has you: two real screams an octave apart over a low thump.
CAUGHT = [Take("dev/384213", 10.75, 12.7, 1, 1, 0.3), Take("dev/241592", 0.12, 2.6, -12, 1, 0.3)]


def ffmpeg(*args):
    run = subprocess.run(["ffmpeg", "-hide_banner", "-nostats", "-y", *map(str, args)], capture_output=True, text=True)
    if run.returncode:
        raise RuntimeError(run.stderr[-600:])
    return run.stderr


def download(clip, cache):
    target = cache / f"{clip.replace('/', '-')}.wav"
    request = urllib.request.Request(f"{SOURCE}/{clip}.wav", headers=AGENT)
    with urllib.request.urlopen(request, timeout=60) as response:
        target.write_bytes(response.read())


def write_room(path):
    """The sound of a bare wooden hall: a few hard early reflections, then noise that fades and gets duller."""
    dice = random.Random(13)
    samples = [0.0] * int(TAIL * RATE)
    dull = 0.0
    for i in range(int(0.018 * RATE), len(samples)):
        t = i / RATE
        softness = min(0.92, 0.35 + 0.5 * t)
        dull = dull * softness + dice.gauss(0, 1) * (1 - softness)
        samples[i] = dull * math.exp(-5.2 * t)
    for at, loud in ((0.011, 2.2), (0.019, -1.7), (0.031, 1.4), (0.047, -1.0)):
        samples[int(at * RATE)] += loud
    size = math.sqrt(sum(s * s for s in samples))
    with wave.open(str(path), "wb") as out:
        out.setnchannels(1)
        out.setsampwidth(2)
        out.setframerate(RATE)
        out.writeframes(b"".join(struct.pack("<h", int(max(-1, min(1, s / size * 2)) * 32000)) for s in samples))


def render(take, cache, target):
    """Trim, clean, change pitch and pace, then stand the voice in the house."""
    length = (take.end - take.start) / take.pace
    steps = [f"atrim={take.start}:{take.end}", "asetpts=N/SR/TB", f"aresample={RATE}", "highpass=f=110"]
    if take.clean:
        steps.append("afftdn=nr=18:nf=-38:tn=1")
    if take.semitones or take.pace != 1:
        ratio = 2 ** (take.semitones / 12)
        steps += [f"asetrate={RATE * ratio:.0f}", f"aresample={RATE}", f"atempo={take.pace / ratio:.5f}"]
    steps += ["afade=t=in:d=0.015", f"afade=t=out:st={max(0, length - 0.12):.3f}:d=0.12", f"apad=pad_dur={TAIL}"]
    graph = (f"[0:a]{','.join(steps)},asplit[dry][send];[send][1:a]afir=irnorm=2:dry=1:wet=1[wet];"
             f"[dry][wet]amix=inputs=2:normalize=0:weights=1 {take.echo},"
             f"afade=t=out:st={length + TAIL - 0.5:.3f}:d=0.5,atrim=0:{length + TAIL:.3f}[out]")
    ffmpeg("-i", cache / f"{take.clip.replace('/', '-')}.wav", "-i", cache / "room.wav", "-filter_complex", graph,
           "-map", "[out]", "-ac", 1, "-ar", RATE, "-c:a", "pcm_f32le", target)


def level(source, target, lufs):
    heard = float(re.findall(r"I:\s+(-?[\d.]+) LUFS", ffmpeg("-i", source, "-af", "ebur128", "-f", "null", "-"))[-1])
    ffmpeg("-i", source, "-af", f"volume={lufs - heard:.2f}dB,alimiter=limit=0.93:level=0:attack=2:release=60",
           "-ar", RATE, "-c:a", "pcm_s16le", "-bitexact", target)


def make(name, take, cache, target):
    raw = cache / f"{target.stem}-raw.wav"
    render(take, cache, raw)
    level(raw, target, LOUDNESS[re.match("[A-Z][a-z]+", name).group()])
    return target.name


def make_caught(cache, target):
    parts = [cache / "caught-high.wav", cache / "caught-low.wav"]
    for take, part in zip(CAUGHT, parts):
        render(take, cache, part)
    raw = cache / "caught-raw.wav"
    thump = "aevalsrc='0.9*exp(-4*t)*sin(2*PI*(95*t-24*t*t))':d=1.2:s=44100"
    ffmpeg("-i", parts[0], "-i", parts[1], "-filter_complex",
           f"{thump}[t];[0:a]volume=6dB[h];[1:a]volume=5dB[l];[h][l][t]amix=inputs=3:normalize=0:duration=longest,asoftclip=type=tanh[out]",
           "-map", "[out]", "-c:a", "pcm_f32le", raw)
    level(raw, target, LOUDNESS["Caught"])
    return target.name


def main():
    every_take = len(sys.argv) == 3 and sys.argv[1] == "--all"
    out = pathlib.Path(sys.argv[2]) if every_take else OUT
    out.mkdir(parents=True, exist_ok=True)
    jobs = []
    for name, takes in VOICES.items():
        if every_take:
            jobs += [(name, take, out / f"{name}-{letter}.wav") for letter, take in zip("ABCDEFG", takes)]
        else:
            jobs.append((name, takes[0], out / f"{name}.wav"))
    with tempfile.TemporaryDirectory() as folder, cf.ThreadPoolExecutor(6) as pool:
        cache = pathlib.Path(folder)
        write_room(cache / "room.wav")
        clips = {take.clip for _, take, _ in jobs} | {take.clip for take in CAUGHT}
        list(pool.map(lambda clip: download(clip, cache), sorted(clips)))
        for done in pool.map(lambda job: make(job[0], job[1], cache, job[2]), jobs):
            print("ok  ", done)
        print("ok  ", make_caught(cache, out / "Caught.wav"))


if __name__ == "__main__":
    main()
