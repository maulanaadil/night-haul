#!/usr/bin/env python3
"""Makes the sounds of the haunted house from real recordings: knocks, falls, whispers, rats, creaks. Needs ffmpeg. Close Unity first.

The recordings are CC0 clips from FSD50K, cut the same way as the footsteps (see make_steps.py).

  make_haunts.py          writes every sound into the project
  make_haunts.py DIR      writes them into DIR instead, to listen to
"""

import concurrent.futures as cf
import pathlib
import sys
import tempfile

from make_steps import Cut, render
from make_voices import OUT, download, level, write_room

CHAIR = "dev/159645"  # an old wooden chair
RAT = "dev/143125"

# Loudness is in LUFS here.
CUTS = {
    "Knock": [
        Cut("dev/412858", 1.36, 0.95, 0.45, -20, 0.9),
        Cut("dev/144946", 0.2, 0.95, 0.45, -20, 0.92),
        Cut("dev/265003", 0.33, 0.45, 0.45, -20, 0.85),
    ],
    # Planks, something heavy, a pot in the kitchen.
    "Fall": [
        Cut("dev/349268", 0.28, 0.95, 0.5, -19, 0.9),
        Cut("dev/349264", 0.38, 1, 0.5, -19, 0.85),
        Cut("dev/346692", 0.44, 0.9, 0.5, -19),
        Cut("dev/33931", 0, 0.78, 0.5, -20, 0.95),
    ],
    "Whisper": [
        Cut("dev/332846", 1.55, 2.6, 0.25, -23, 0.96),
        Cut("eval/223412", 0.05, 2.4, 0.25, -23),
        Cut("dev/271634", 0.75, 2.25, 0.25, -23, 0.96),
    ],
    "Rat": [
        Cut(RAT, 6.35, 0.4, 0.1, -25),
        Cut(RAT, 7.35, 0.35, 0.1, -25),
        Cut("dev/273934", 0.05, 0.95, 0.1, -26, 0.9),
    ],
    # The chair again, slowed down until it sounds like the whole floor.
    "Creak": [
        Cut(CHAIR, 0.66, 1, 0.4, -24, 0.6),
        Cut(CHAIR, 2.14, 0.95, 0.4, -24, 0.55),
        Cut(CHAIR, 5.4, 0.75, 0.4, -24, 0.6),
    ],
    "Rocking": [
        Cut(CHAIR, 1.3, 0.75, 0.2, -26, 0.8),
        Cut(CHAIR, 3.38, 0.75, 0.2, -26, 0.8),
        Cut(CHAIR, 4.38, 0.75, 0.2, -26, 0.8),
    ],
}


def make(name, cut, cache, out):
    raw = cache / f"{name}-raw.wav"
    render(cut, cache, raw)
    level(raw, out / f"{name}.wav", cut.loudness)
    return name


def main():
    out = pathlib.Path(sys.argv[1]) if len(sys.argv) == 2 else OUT
    out.mkdir(parents=True, exist_ok=True)
    jobs = [
        (f"{name}-{i + 1}", cut)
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
        for done in pool.map(lambda job: make(*job, cache, out), jobs):
            print("ok  ", done)


if __name__ == "__main__":
    main()
