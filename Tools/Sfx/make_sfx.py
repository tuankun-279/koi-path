"""
Koi Path sound effects, synthesized from scratch (no downloaded samples, so no licence questions).

Soft and calm "glass + water" sounds for the Glass Koi look: glass bells, soft plucks, bubbles and gentle splashes.
Every sound is mono 44.1 kHz 16-bit, faded in and out, and normalised to the same short-term loudness with a peak
ceiling, so none is louder than another.

Run:  python Tools/Sfx/make_sfx.py [out_dir]
Default out_dir: Assets/KoiPath/Audio (relative to the repo root). Needs numpy and scipy. The output is deterministic
(fixed random seeds), so running it again gives the same files.
"""
import os
import sys

import numpy as np
from scipy.io import wavfile
from scipy.signal import butter, sosfilt

SR = 44100
TARGET_DB = -18.0   # loudest 100 ms window, RMS dBFS (close to -16 LUFS short-term for these short sounds)
PEAK_DB = -1.0      # sample peak ceiling


# ---------- building blocks ----------

def t_of(dur):
    return np.arange(int(dur * SR)) / SR


def env(dur, attack=0.005, decay=0.2):
    """Fast attack, exponential decay (decay = time to fall by 60 dB)."""
    t = t_of(dur)
    a = np.clip(t / max(attack, 1e-4), 0, 1)
    return a * np.exp(-6.9 * t / decay)


def place(buf, sig, at):
    i = int(at * SR)
    n = min(len(sig), len(buf) - i)
    if n > 0:
        buf[i:i + n] += sig[:n]
    return buf


def bell(freq, dur, decay=0.6, bright=1.0):
    """Glass bell: a few inharmonic partials, the high ones dying faster."""
    t = t_of(dur)
    parts = [(1.0, 1.0, 1.0), (2.0, 0.35 * bright, 0.6), (2.76, 0.22 * bright, 0.45), (5.4, 0.08 * bright, 0.25)]
    out = np.zeros_like(t)
    for ratio, amp, dk in parts:
        f = freq * ratio
        if f > SR * 0.45:
            continue
        out += amp * np.sin(2 * np.pi * f * t) * env(dur, 0.003, decay * dk)
    return out


def chirp(f0, f1, dur, decay=None):
    """Sine whose pitch glides exponentially from f0 to f1 (a bubble when it rises fast)."""
    t = t_of(dur)
    k = np.log(f1 / f0) / dur
    phase = 2 * np.pi * f0 * (np.exp(k * t) - 1) / k
    return np.sin(phase) * env(dur, 0.004, decay or dur)


def noise(dur, seed):
    return np.random.default_rng(seed).uniform(-1, 1, int(dur * SR))


def lowpass(x, f):
    return sosfilt(butter(2, f, "low", fs=SR, output="sos"), x)


def highpass(x, f):
    return sosfilt(butter(2, f, "high", fs=SR, output="sos"), x)


def bandpass(x, lo, hi):
    return sosfilt(butter(2, [lo, hi], "band", fs=SR, output="sos"), x)


def sweep_lowpass(x, f0, f1, block=256):
    """Lowpass whose cutoff glides from f0 to f1 (block-wise, filter state carried over)."""
    out = np.zeros_like(x)
    zi = None
    n = len(x)
    for i in range(0, n, block):
        f = f0 * (f1 / f0) ** (i / max(1, n))
        sos = butter(2, f, "low", fs=SR, output="sos")
        if zi is None:
            zi = np.zeros((sos.shape[0], 2))
        out[i:i + block], zi = sosfilt(sos, x[i:i + block], zi=zi)
    return out


def bubble(at_freq, dur=0.06):
    return chirp(at_freq, at_freq * 2.1, dur, dur * 0.9)


def reverb(x, mix=0.18, tail=0.6, seed=7):
    """Small soft room: convolution with a decaying, darkened noise burst."""
    ir = noise(tail, seed) * np.exp(-6.9 * t_of(tail) / tail)
    ir = lowpass(ir, 4000)
    ir /= np.sqrt(np.sum(ir ** 2)) + 1e-9
    wet = np.convolve(x, ir)[: len(x) + int(tail * SR)]
    dry = np.concatenate([x, np.zeros(len(wet) - len(x))])
    return dry * (1 - mix) + wet * mix * 3.0


def finish(x):
    """Remove DC, fade the ends, normalise to TARGET_DB short-term loudness with a PEAK_DB ceiling."""
    x = highpass(x, 40)
    fade_in = min(len(x), int(0.002 * SR))
    fade_out = min(len(x), int(0.03 * SR))
    x[:fade_in] *= np.linspace(0, 1, fade_in)
    x[-fade_out:] *= np.linspace(1, 0, fade_out)
    win = int(0.1 * SR)
    if len(x) <= win:
        loud = np.sqrt(np.mean(x ** 2))
    else:
        sq = np.convolve(x ** 2, np.ones(win) / win, mode="valid")
        loud = np.sqrt(np.max(sq))
    gain = 10 ** (TARGET_DB / 20) / max(loud, 1e-9)
    peak = np.max(np.abs(x)) * gain
    ceiling = 10 ** (PEAK_DB / 20)
    if peak > ceiling:
        gain *= ceiling / peak
    return x * gain


# ---------- the sounds ----------

def ui_tap():
    d = 0.14
    x = 0.8 * bell(1760, d, decay=0.07, bright=0.6)
    x += 0.15 * lowpass(noise(d, 1), 3000) * env(d, 0.001, 0.015)
    return reverb(x, 0.12, 0.25)


def fish_tap():
    d = 0.3
    x = chirp(340, 720, d, 0.16)
    x = place(x, 0.35 * bubble(900), 0.05)
    return reverb(x, 0.15, 0.35)


def fish_exit():
    d = 0.5
    x = sweep_lowpass(noise(d, 2), 2600, 450) * env(d, 0.01, 0.32)
    for i, (f, at) in enumerate([(650, 0.08), (880, 0.15), (760, 0.23)]):
        x = place(x, 0.28 * bubble(f), at)
    return reverb(x, 0.15, 0.4)


def blocked():
    d = 0.3
    x = chirp(160, 85, d, 0.16)
    x += 0.5 * lowpass(noise(d, 3), 350) * env(d, 0.002, 0.08)
    x = place(x, 0.18 * bell(420, 0.15, decay=0.06, bright=0.2), 0.0)
    return x


def combo():
    d = 0.8
    x = bell(1318.5, d, decay=0.55)               # E6, the game raises its pitch per combo step
    x = place(x, 0.45 * bell(1975.5, d, decay=0.45), 0.05)   # B6 shimmer
    return reverb(x, 0.2, 0.5)


def turntable():
    d = 0.32
    x = bandpass(noise(d, 4), 900, 3200) * env(d, 0.06, 0.22) * 0.6
    x = place(x, 0.5 * bell(2093, 0.15, decay=0.08, bright=0.5), 0.17)   # soft glass click at the end
    return reverb(x, 0.15, 0.3)


def current():
    d = 0.55
    t = t_of(d)
    swell = np.sin(np.pi * np.clip(t / d, 0, 1)) ** 1.5
    x = bandpass(noise(d, 5), 450, 1500) * swell * 0.7
    for f, at in [(520, 0.1), (700, 0.22), (610, 0.34)]:
        x = place(x, 0.22 * bubble(f, 0.07), at)
    return reverb(x, 0.15, 0.4)


def level_win():
    d = 1.4
    x = np.zeros(int(d * SR))
    for i, f in enumerate([1046.5, 1318.5, 1568.0, 2093.0]):   # C6 E6 G6 C7
        x = place(x, (0.8 if i < 3 else 1.0) * bell(f, 1.0, decay=0.8), i * 0.09)
    return reverb(x, 0.22, 0.7)


def life_lost():
    d = 0.7
    x = np.zeros(int(d * SR))
    x = place(x, bell(784, 0.5, decay=0.35, bright=0.5), 0.0)     # G5
    x = place(x, bell(587.3, 0.55, decay=0.45, bright=0.4), 0.12)  # D5
    return reverb(lowpass(x, 3500), 0.18, 0.5)


def out_of_lives():
    d = 1.4
    x = np.zeros(int(d * SR))
    for i, f in enumerate([659.3, 523.3, 440.0]):   # E5 C5 A4, slow
        x = place(x, bell(f, 0.9, decay=0.8, bright=0.35), i * 0.2)
    return reverb(lowpass(x, 3000), 0.22, 0.7)


def hint():
    d = 0.8
    x = np.zeros(int(d * SR))
    rng = np.random.default_rng(11)
    for i in range(6):
        f = 2400 + rng.uniform(0, 1600)
        x = place(x, (1.0 - i * 0.12) * bell(f, 0.35, decay=0.25, bright=0.3), i * 0.055)
    return reverb(x, 0.25, 0.5)


def undo():
    d = 0.36
    t = t_of(d)
    rise = (t / d) ** 2.2
    x = bandpass(noise(d, 6), 700, 2600) * rise * 0.7          # a decay played backwards
    x = place(x, 0.45 * bell(1568, 0.12, decay=0.05, bright=0.4), d - 0.05)
    return reverb(x, 0.12, 0.25)


def lotus_gain():
    d = 1.1
    x = np.zeros(int(d * SR))
    x = place(x, bell(784.0, 0.9, decay=0.8), 0.0)      # G5
    x = place(x, 0.8 * bell(1174.7, 0.9, decay=0.7), 0.0)   # D6, a warm fifth
    x = place(x, 0.7 * bell(1975.5, 0.7, decay=0.5), 0.12)  # B6 sparkle on top
    return reverb(x, 0.22, 0.6)


def hint_gain():
    d = 0.9
    x = np.zeros(int(d * SR))
    for i, f in enumerate([1318.5, 1661.2, 1975.5]):   # E6 G#6 B6, quick and bright
        x = place(x, bell(f, 0.6, decay=0.45, bright=0.6), i * 0.06)
    return reverb(x, 0.2, 0.5)


def streak():
    d = 1.2
    x = np.zeros(int(d * SR))
    for i, f in enumerate([420, 520, 640, 780, 950]):   # bubbles rising as the pond fills
        x = place(x, 0.35 * bubble(f, 0.07), i * 0.07)
    for f in (1046.5, 1318.5, 1568.0):                    # C major chord
        x = place(x, 0.5 * bell(f, 0.8, decay=0.7, bright=0.5), 0.36)
    return reverb(x, 0.22, 0.6)


def sheet_open():
    d = 0.3
    t = t_of(d)
    swell = np.sin(np.pi * np.clip(t / d, 0, 1)) ** 2
    x = lowpass(noise(d, 8), 1400) * swell
    x = place(x, 0.12 * bell(1318.5, 0.2, decay=0.1, bright=0.2), 0.11)
    return reverb(x, 0.12, 0.25)


SOUNDS = [ui_tap, fish_tap, fish_exit, blocked, combo, turntable, current, level_win, life_lost, out_of_lives,
          hint, undo, lotus_gain, hint_gain, streak, sheet_open]


# ---------- round 2 (owner 2026-12-09): three different kinds for tap, swim, exit and current ----------

def resonator(freq, decay, dur, seed, q=0.04):
    """A struck body: a short noise burst ringing through a narrow resonance (wood, bamboo, pebble)."""
    burst = noise(dur, seed) * env(dur, 0.0005, 0.004)
    lo, hi = freq * (1 - q), freq * (1 + q)
    return bandpass(burst, lo, hi) * env(dur, 0.0005, decay) * 30


def water_drop(f0, dur=0.06, seed=0):
    """A drop hitting water: a resonant bubble whose pitch jumps up fast, with a tiny splash click."""
    x = chirp(f0, f0 * 2.6, dur, dur * 0.7)
    x += 0.15 * highpass(noise(dur, seed), 2500) * env(dur, 0.0005, 0.01)
    return x


def ui_tap_a():
    """Bamboo click: two hollow wood resonances."""
    d = 0.1
    return resonator(1150, 0.035, d, 21) + 0.6 * resonator(2650, 0.02, d, 22)


def ui_tap_b():
    """Glass pebble tick: a tiny, very short high ring with a dry click."""
    d = 0.09
    x = 0.7 * bell(3300, d, decay=0.03, bright=0.4)
    x += 0.25 * highpass(noise(d, 23), 4000) * env(d, 0.0005, 0.006)
    return x


def ui_tap_c():
    """Muted bubble pop: a soft rounded pop, low-passed."""
    d = 0.1
    x = chirp(480, 1150, 0.035, 0.03)
    x = np.concatenate([x, np.zeros(int(d * SR) - len(x))])
    x += 0.2 * lowpass(noise(d, 24), 1200) * env(d, 0.001, 0.02)
    return lowpass(x, 2500)


def fish_tap_a():
    """Tail flick: a quick water swish with a small low plip."""
    d = 0.26
    x = sweep_lowpass(highpass(noise(d, 31), 600), 1500, 4500) * env(d, 0.015, 0.16) * 0.8
    x = place(x, 0.35 * chirp(190, 320, 0.09, 0.07), 0.01)
    return x


def fish_tap_b():
    """Bubble trail: four small bubbles rising one after another."""
    d = 0.26
    x = np.zeros(int(d * SR))
    rng = np.random.default_rng(32)
    for i in range(4):
        x = place(x, (1 - i * 0.15) * bubble(520 + i * 110 + rng.uniform(-30, 30), 0.045), i * 0.04)
    return x


def fish_tap_c():
    """Soft bloop: a round, low water drop."""
    d = 0.25
    x = np.zeros(int(d * SR))
    x = place(x, chirp(210, 470, 0.05, 0.05), 0)
    x = place(x, 0.5 * np.sin(2 * np.pi * 470 * t_of(0.18)) * env(0.18, 0.001, 0.14), 0.045)
    return lowpass(x, 1300)


def fish_exit_a():
    """Small splash: a plop, a burst of spray and a few droplets falling back."""
    d = 0.48
    x = np.zeros(int(d * SR))
    x = place(x, 0.7 * water_drop(620, 0.07, 41), 0)
    x = place(x, sweep_lowpass(noise(0.4, 42), 3500, 500) * env(0.4, 0.004, 0.25), 0.01)
    rng = np.random.default_rng(43)
    for i in range(5):
        x = place(x, 0.2 * water_drop(rng.uniform(900, 1600), 0.04, 44 + i), 0.12 + i * 0.05 + rng.uniform(0, 0.02))
    return x


def fish_exit_b():
    """Droplet and ripple: one clear drop, then a soft wobbling ripple."""
    d = 0.48
    t = t_of(d)
    x = np.zeros(int(d * SR))
    x = place(x, water_drop(850, 0.08, 51), 0)
    ripple = lowpass(noise(d, 52), 900) * (0.6 + 0.4 * np.sin(2 * np.pi * 16 * t)) * env(d, 0.03, 0.35) * 0.5
    return x + ripple


def fish_exit_c():
    """Swoosh fading out: the school slips away under the surface."""
    d = 0.45
    t = t_of(d)
    shape = np.sin(np.pi * np.clip(t / d, 0, 1) ** 0.6) ** 2
    return sweep_lowpass(highpass(noise(d, 61), 250), 2600, 380) * shape * 0.9


def current_a():
    """Stream gurgle: many small bubbles over a low running-water bed."""
    d = 0.58
    t = t_of(d)
    swell = np.sin(np.pi * np.clip(t / d, 0, 1)) ** 1.2
    x = lowpass(noise(d, 71), 800) * swell * 0.6
    rng = np.random.default_rng(72)
    for i in range(22):
        at = rng.uniform(0.02, d - 0.08)
        amp = 0.18 * np.sin(np.pi * at / d)
        x = place(x, amp * bubble(rng.uniform(280, 820), rng.uniform(0.025, 0.05)), at)
    return x


def current_b():
    """Bubbling whoosh: a rush of water with a rising run of bubbles."""
    d = 0.56
    t = t_of(d)
    swell = np.sin(np.pi * np.clip(t / d, 0, 1)) ** 1.6
    x = bandpass(noise(d, 81), 500, 2200) * swell * 0.7
    for i in range(7):
        x = place(x, 0.2 * bubble(420 + i * 75, 0.045), 0.06 + i * 0.055)
    return x


def current_c():
    """Wind over water: a soft swell whose brightness rises and falls."""
    d = 0.58
    t = t_of(d)
    swell = np.sin(np.pi * np.clip(t / d, 0, 1)) ** 2
    up = sweep_lowpass(noise(d, 91), 300, 1300)
    return (up * swell + 0.3 * lowpass(noise(d, 92), 250) * swell) * 0.9


VARIANTS = {
    "ui_tap": [ui_tap_a, ui_tap_b, ui_tap_c],
    "fish_tap": [fish_tap_a, fish_tap_b, fish_tap_c],
    "fish_exit": [fish_exit_a, fish_exit_b, fish_exit_c],
    "current": [current_a, current_b, current_c],
}


# The owner's pick (2026-12-09, "C, B, C, C"): these make the game's clips of the same name.
PICKED = {"ui_tap": ui_tap_c, "fish_tap": fish_tap_b, "fish_exit": fish_exit_c, "current": current_c}


def write(path, x):
    wavfile.write(path, SR, np.int16(np.clip(x, -1, 1) * 32767))
    print(f"{os.path.basename(path):18s} {len(x) / SR:5.2f} s  peak {20 * np.log10(np.max(np.abs(x))):6.1f} dBFS")


def main():
    root = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
    args = sys.argv[1:]
    if args and args[0] == "--variants":
        # python make_sfx.py --variants <out_dir>: ui_tap_a.wav ... current_c.wav (the game's clips are not touched)
        out = args[1]
        os.makedirs(out, exist_ok=True)
        for name, fns in VARIANTS.items():
            for fn in fns:
                write(os.path.join(out, fn.__name__ + ".wav"), finish(fn().astype(np.float64)))
        return
    out = args[0] if args else os.path.join(root, "Assets", "KoiPath", "Audio")
    os.makedirs(out, exist_ok=True)
    for fn in SOUNDS:
        make = PICKED.get(fn.__name__, fn)
        write(os.path.join(out, fn.__name__ + ".wav"), finish(make().astype(np.float64)))


if __name__ == "__main__":
    main()
