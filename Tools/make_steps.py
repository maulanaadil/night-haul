#!/usr/bin/env python3
"""Makes the footsteps and the front door from real recordings. Needs ffmpeg. Close Unity first.

The recordings are CC0 clips from FSD50K, the same collection as the ghosts' voices (see make_voices.py).
Every step in the game is a different cut, so walking never sounds like one step on repeat.

  make_steps.py          writes every sound into the project
  make_steps.py DIR      writes them into DIR instead, to listen to
"""

import concurrent.futures as cf
import pathlib
import re
import sys
import tempfile
from typing import NamedTuple

from make_voices import OUT, RATE, download, ffmpeg, write_room


class Cut(NamedTuple):
    clip: str  # split/number in FSD50K
    start: float  # seconds; just before the sound begins
    length: float
    echo: float = 0.1  # how much of the empty house is heard around it
    loudness: float = -22  # dB, over the first tenth of a second
    pitch: float = 1


WOOD = "dev/119914"  # shoes on an indoor wooden floor
RUN = "dev/273402"  # trekking shoes running on wood
STAIRS = "dev/207224"  # rubber soles on old wooden stairs that creak
GARDEN = "eval/264470"  # leaves and twigs

CUTS = {
    "StepWood": [
        Cut(WOOD, at, 0.34) for at in (0.535, 1.155, 1.725, 2.285, 2.835, 3.935)
    ],
    "StepRun": [
        Cut(RUN, at, 0.27) for at in (2.495, 3.955, 6.255, 8.555, 11.715, 14.095)
    ],
    "StepStairs": [
        Cut(STAIRS, at, 0.42) for at in (0.985, 2.225, 4.095, 6.075, 6.865, 8.235)
    ],
    # A rubber shoe on a tiled kitchen floor, one recording for each step.
    "StepHard": [
        Cut(f"dev/{clip}", 0.012, 0.3, 0.14)
        for clip in (32635, 32638, 32639, 32642, 32643, 32644, 32646)
    ],
    "StepGarden": [
        Cut(GARDEN, at, 0.3, 0) for at in (5.695, 6.385, 7.045, 7.735, 10.385, 11.795)
    ],
    "DoorSlam": [Cut("dev/216872", 0.06, 0.45, 0.6, -11, 0.84)],
    "DoorCreak": [Cut("dev/273466", 2.6, 2.3, 0.3, -26)],
}


def render(cut, cache, target):
    length = cut.length / cut.pitch
    tail = 1.1 if cut.echo > 0.2 else 0.16
    steps = [
        f"atrim={cut.start}:{cut.start + cut.length}",
        "asetpts=N/SR/TB",
        "aformat=channel_layouts=mono",
        f"aresample={RATE}",
        "highpass=f=55",
        f"asetrate={RATE * cut.pitch:.0f}",
        f"aresample={RATE}",
        "afade=t=in:d=0.004",
        f"afade=t=out:st={length * 0.6:.3f}:d={length * 0.4:.3f}",
        f"apad=pad_dur={tail}",
    ]
    graph = (
        f"[0:a]{','.join(steps)},asplit[dry][send];[send][1:a]afir=irnorm=2:dry=1:wet=1[wet];"
        f"[dry][wet]amix=inputs=2:normalize=0:weights=1 {cut.echo},"
        f"afade=t=out:st={length:.3f}:d={tail},atrim=0:{length + tail:.3f}[out]"
    )
    ffmpeg(
        "-i",
        cache / f"{cut.clip.replace('/', '-')}.wav",
        "-i",
        cache / "room.wav",
        "-filter_complex",
        graph,
        "-map",
        "[out]",
        "-ac",
        1,
        "-ar",
        RATE,
        "-c:a",
        "pcm_f32le",
        target,
    )


def level(source, target, loudness):
    """Sets the loudness from the first tenth of a second. Loudness meters need longer sounds than a footstep."""
    heard = float(
        re.findall(
            r"RMS level dB: (-?[\d.]+)",
            ffmpeg("-i", source, "-af", "atrim=0:0.1,astats", "-f", "null", "-"),
        )[-1]
    )
    ffmpeg(
        "-i",
        source,
        "-af",
        f"volume={loudness - heard:.2f}dB,alimiter=limit=0.93:level=0:attack=1:release=40",
        "-ar",
        RATE,
        "-c:a",
        "pcm_s16le",
        "-bitexact",
        target,
    )


def make(name, cut, cache, out):
    raw = cache / f"{name}-raw.wav"
    render(cut, cache, raw)
    level(raw, out / f"{name}.wav", cut.loudness)
    return name


def main():
    out = pathlib.Path(sys.argv[1]) if len(sys.argv) == 2 else OUT
    out.mkdir(parents=True, exist_ok=True)
    jobs = [
        (f"{name}-{i + 1}" if len(cuts) > 1 else name, cut)
        for name, cuts in CUTS.items()
        for i, cut in enumerate(cuts)
    ]
    with tempfile.TemporaryDirectory() as folder, cf.ThreadPoolExecutor(6) as pool:
        cache = pathlib.Path(folder)
        write_room(cache / "room.wav")
        list(
            pool.map(
                lambda clip: download(clip, cache),
                sorted({cut.clip for _, cut in jobs}),
            )
        )
        for done in pool.map(lambda job: make(job[0], job[1], cache, out), jobs):
            print("ok  ", done)


if __name__ == "__main__":
    main()
