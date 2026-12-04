#!/usr/bin/env python3
"""
Synthesizes crisp, zero-dependency 22050Hz 16-bit mono WAV SFX clips into
Assets/Resources/Audio/SFX/ for Crown & Compass.
"""
import math
import os
import random
import struct
import wave
from pathlib import Path

OUT_DIR = Path("/Users/pjirawat/Downloads/_Unity Project/bu_colonization_demo/Assets/Resources/Audio/SFX")
SR = 22050


def write_wav(name: str, samples):
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    path = OUT_DIR / name
    with wave.open(str(path), "wb") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(SR)
        clamped = [max(-32767, min(32767, int(s * 32767))) for s in samples]
        wf.writeframes(struct.pack("<" + "h" * len(clamped), *clamped))


def env_exp(t, decay):
    return math.exp(-t * decay)


def gen_musket():
    rng = random.Random(101)
    n = int(SR * 0.42)
    out = []
    for i in range(n):
        t = i / SR
        crack = (rng.uniform(-1, 1) * env_exp(t, 28.0)) * 0.85
        thump = math.sin(2 * math.pi * (140 * env_exp(t, 8.0) + 45) * t) * env_exp(t, 12.0) * 0.6
        out.append(max(-1.0, min(1.0, crack + thump)))
    write_wav("sfx_musket.wav", out)


def gen_cannon():
    rng = random.Random(202)
    n = int(SR * 0.78)
    out = []
    for i in range(n):
        t = i / SR
        boom = math.sin(2 * math.pi * (95 * env_exp(t, 5.0) + 32) * t) * env_exp(t, 4.5) * 0.85
        blast = rng.uniform(-1, 1) * env_exp(t, 9.0) * 0.65
        out.append(max(-1.0, min(1.0, (boom + blast) * 0.9)))
    write_wav("sfx_cannon.wav", out)


def gen_clash():
    rng = random.Random(303)
    n = int(SR * 0.35)
    out = []
    for i in range(n):
        t = i / SR
        ring = (
            math.sin(2 * math.pi * 1820 * t) * 0.4
            + math.sin(2 * math.pi * 2740 * t) * 0.3
            + math.sin(2 * math.pi * 3410 * t) * 0.2
        ) * env_exp(t, 14.0)
        hit = rng.uniform(-1, 1) * env_exp(t, 40.0) * 0.5
        out.append(max(-1.0, min(1.0, ring + hit)))
    write_wav("sfx_clash.wav", out)


def gen_fanfare(notes, dur_each, name):
    out = []
    for freq in notes:
        n = int(SR * dur_each)
        for i in range(n):
            t = i / SR
            attack = min(1.0, t / 0.015)
            decay = env_exp(t, 3.8)
            tone = (
                math.sin(2 * math.pi * freq * t) * 0.6
                + math.sin(2 * math.pi * freq * 2 * t) * 0.25
                + math.sin(2 * math.pi * freq * 3 * t) * 0.1
            )
            out.append(tone * attack * decay * 0.7)
    write_wav(name, out)


def gen_chop():
    rng = random.Random(404)
    n = int(SR * 0.22)
    out = []
    for i in range(n):
        t = i / SR
        wood = math.sin(2 * math.pi * 210 * t) * env_exp(t, 24.0) * 0.7
        noise = rng.uniform(-1, 1) * env_exp(t, 45.0) * 0.45
        out.append(max(-1.0, min(1.0, wood + noise)))
    write_wav("sfx_chop.wav", out)


def gen_bell():
    n = int(SR * 0.95)
    out = []
    for i in range(n):
        t = i / SR
        bell = (
            math.sin(2 * math.pi * 523.25 * t) * 0.55 * env_exp(t, 3.2)
            + math.sin(2 * math.pi * 1046.5 * t) * 0.28 * env_exp(t, 4.8)
            + math.sin(2 * math.pi * 1568.0 * t) * 0.15 * env_exp(t, 6.5)
        )
        out.append(max(-1.0, min(1.0, bell)))
    write_wav("sfx_colony_bell.wav", out)


def gen_coin():
    n = int(SR * 0.28)
    out = []
    for i in range(n):
        t = i / SR
        s1 = math.sin(2 * math.pi * 2093 * t) * env_exp(t, 18.0) * 0.45
        s2 = math.sin(2 * math.pi * 2637 * max(0.0, t - 0.06)) * env_exp(max(0.0, t - 0.06), 16.0) * 0.45 if t > 0.06 else 0.0
        out.append(max(-1.0, min(1.0, s1 + s2)))
    write_wav("sfx_coin.wav", out)


def gen_click():
    n = int(SR * 0.06)
    out = [math.sin(2 * math.pi * 680 * (i / SR)) * env_exp(i / SR, 65.0) * 0.45 for i in range(n)]
    write_wav("sfx_click.wav", out)


def gen_alert():
    gen_fanfare([587.33, 880.0], 0.14, "sfx_alert.wav")


def gen_sail():
    rng = random.Random(505)
    n = int(SR * 0.45)
    lp = 0.0
    out = []
    for i in range(n):
        t = i / SR
        lp = lp * 0.92 + rng.uniform(-1, 1) * 0.08
        env = math.sin(math.pi * (i / n)) * 0.8
        out.append(max(-1.0, min(1.0, lp * env * 2.2)))
    write_wav("sfx_sail.wav", out)


def gen_storm():
    rng = random.Random(606)
    n = int(SR * 1.1)
    lp = 0.0
    out = []
    for i in range(n):
        t = i / SR
        lp = lp * 0.96 + rng.uniform(-1, 1) * 0.04
        env = env_exp(t, 2.2) * (0.7 + 0.3 * math.sin(2 * math.pi * 4 * t))
        out.append(max(-1.0, min(1.0, lp * env * 4.5)))
    write_wav("sfx_storm.wav", out)


def main():
    gen_musket()
    gen_cannon()
    gen_clash()
    gen_fanfare([392.0, 493.88, 587.33, 783.99], 0.14, "sfx_victory.wav")
    gen_fanfare([311.13, 293.66, 233.08], 0.20, "sfx_defeat.wav")
    gen_chop()
    gen_bell()
    gen_coin()
    gen_click()
    gen_alert()
    gen_sail()
    gen_storm()
    print(f"Generated 12 WAV SFX files in {OUT_DIR}")


if __name__ == "__main__":
    main()
