"""
Koi Path background music, synthesized from scratch (no downloaded samples, so no licence questions).

Three calm, seamless loops for the glass koi pond, 64 s each (64 beats at 60 bpm, four chords of 16 beats):
  music_a  "Still pond"    kalimba plucks over a warm pad, a soft water bed      (D major pentatonic)
  music_b  "Glass bells"   slow glass bells, an airy pad and rare bubbles         (C lydian)
  music_c  "Deep current"  low marimba pulse, a round bass and moving water       (F major)

Every layer is rendered circularly: note tails past the end wrap to the start, the water bed is noise filtered in
the frequency domain of the whole loop, and the reverb is a circular convolution. So the last sample runs straight
into the first one, with no crossfade and no click.

Stereo 44.1 kHz 16-bit, normalised to RMS -22 dBFS (about -20 LUFS) with a -3 dBFS peak ceiling, so the sound
effects (short-term -18 dBFS) sit on top. The game plays it at a lower volume again.

Run:  python Tools/Sfx/make_music.py                 the game's loop (GAME_TRACK) -> Assets/KoiPath/Audio/Music/bgm.wav
      python Tools/Sfx/make_music.py --all <dir>     all three tracks, to listen and pick
      python Tools/Sfx/make_music.py --with-mix <music.wav> <gameplay_mix.wav> <out.wav>
Needs numpy and scipy. Deterministic (fixed seeds).
"""
import os
import sys

import numpy as np
from scipy.io import wavfile

SR = 44100
BEAT = 1.0                 # 60 bpm
LOOP = 64 * BEAT           # seconds
N = int(LOOP * SR)
RMS_DB = -22.0
PEAK_DB = -3.0
MUSIC_VOLUME = 0.45        # SfxPlayer plays effects at 0.8 and music at this volume (see Music.cs)
SFX_VOLUME = 0.8


def hz(midi):
    return 440.0 * 2 ** ((midi - 69) / 12)


def t_of(dur):
    return np.arange(int(dur * SR)) / SR


def wrap_add(buf, sig, at, pan=0.0):
    """Adds a mono signal to a stereo loop buffer at time `at`; anything past the end wraps to the start."""
    i = int(at * SR) % N
    gl, gr = np.sqrt(0.5 * (1 - pan)), np.sqrt(0.5 * (1 + pan))
    idx = (i + np.arange(len(sig))) % N
    np.add.at(buf[0], idx, sig * gl)
    np.add.at(buf[1], idx, sig * gr)


def circular_filter(x, lo, hi):
    """Band-pass by zeroing FFT bins of the whole loop, so the result is itself a seamless loop."""
    f = np.fft.rfft(x)
    freqs = np.fft.rfftfreq(len(x), 1 / SR)
    shape = np.clip((freqs - lo * 0.7) / (lo * 0.3 + 1e-9), 0, 1) * np.clip((hi * 1.4 - freqs) / (hi * 0.4), 0, 1)
    return np.fft.irfft(f * shape, len(x))


def reverb(buf, seconds, wet, seed):
    """Circular convolution with a decaying noise tail (different per channel, so it widens the image)."""
    rng = np.random.default_rng(seed)
    n = int(seconds * SR)
    t = np.arange(n) / SR
    out = np.empty_like(buf)
    for ch in range(2):
        ir = rng.standard_normal(n) * np.exp(-6.9 * t / seconds)
        ir = np.convolve(ir, np.ones(24) / 24, mode="same")   # darker tail
        ir[: int(0.012 * SR)] = 0                            # small pre-delay
        ir /= np.sqrt(np.sum(ir ** 2))
        pad = np.zeros(N)
        pad[:n] = ir
        w = np.fft.irfft(np.fft.rfft(buf[ch]) * np.fft.rfft(pad), N)
        out[ch] = buf[ch] + wet * w
    return out


# ---------- voices ----------

def kalimba(f, dur=2.4):
    t = t_of(dur)
    x = np.sin(2 * np.pi * f * t) * np.exp(-t / 0.55)
    x += 0.22 * np.sin(2 * np.pi * f * 5.4 * t) * np.exp(-t / 0.06)
    x += 0.10 * np.sin(2 * np.pi * f * 2.0 * t) * np.exp(-t / 0.25)
    x[: int(0.003 * SR)] *= np.linspace(0, 1, int(0.003 * SR))
    return x


def glass_bell(f, dur=5.0):
    t = t_of(dur)
    x = np.zeros_like(t)
    for ratio, amp, dec in ((1.0, 1.0, 1.6), (2.0, 0.35, 0.9), (2.76, 0.22, 0.6), (5.4, 0.08, 0.2)):
        x += amp * np.sin(2 * np.pi * f * ratio * t + ratio) * np.exp(-t / dec)
    a = int(0.008 * SR)
    x[:a] *= np.linspace(0, 1, a)
    return x


def marimba(f, dur=1.6):
    t = t_of(dur)
    x = np.sin(2 * np.pi * f * t) * np.exp(-t / 0.35) + 0.25 * np.sin(2 * np.pi * f * 4 * t) * np.exp(-t / 0.07)
    a = int(0.004 * SR)
    x[:a] *= np.linspace(0, 1, a)
    return x


def pad_note(f, dur, attack, release, detune=0.0018, bright=0.18):
    """Soft pad: two slightly detuned sines per channel and a quiet octave, slow attack and release."""
    t = t_of(dur + release)
    e = np.clip(t / attack, 0, 1) ** 2 * np.clip((dur + release - t) / release, 0, 1) ** 1.5
    left = np.sin(2 * np.pi * f * (1 - detune) * t) + bright * np.sin(2 * np.pi * 2 * f * t + 0.3)
    right = np.sin(2 * np.pi * f * (1 + detune) * t + 1.1) + bright * np.sin(2 * np.pi * 2 * f * (1 + detune) * t)
    return left * e, right * e


def add_pad(buf, chords, level, attack=3.5, release=4.0, bright=0.18):
    span = LOOP / len(chords)
    for k, chord in enumerate(chords):
        for m in chord:
            l, r = pad_note(hz(m), span, attack, release, bright=bright)
            i = int(k * span * SR)
            idx = (i + np.arange(len(l))) % N
            np.add.at(buf[0], idx, level * l)
            np.add.at(buf[1], idx, level * r)


def water_bed(buf, level, lo, hi, seed, moves):
    """Filtered noise, louder and softer in slow waves whose periods divide the loop."""
    rng = np.random.default_rng(seed)
    t = np.arange(N) / SR
    for ch in range(2):
        x = circular_filter(rng.standard_normal(N), lo, hi)
        x /= np.sqrt(np.mean(x ** 2))
        am = 0.55 + sum(0.45 / len(moves) * np.sin(2 * np.pi * t * m / LOOP + ch + j) for j, m in enumerate(moves))
        buf[ch] += level * x * am


def bubble(dur=0.09, f0=900, f1=1700):
    t = t_of(dur)
    f = f0 + (f1 - f0) * (t / dur) ** 0.6
    return np.sin(2 * np.pi * np.cumsum(f) / SR) * np.sin(np.pi * t / dur) ** 2


def chord_at(chords, beat):
    return chords[int(beat // (64 / len(chords))) % len(chords)]


# ---------- tracks ----------

def music_a():
    """Still pond: kalimba melody on eighth notes over a warm D major pad, a quiet water bed."""
    rng = np.random.default_rng(11)
    buf = np.zeros((2, N))
    chords = [[50, 57, 61, 66], [47, 54, 57, 62], [43, 50, 54, 59], [45, 52, 57, 61]]   # Dmaj7 Bm7 Gmaj7 A6
    add_pad(buf, chords, 0.10)
    scale = [62, 64, 66, 69, 71, 74, 76, 78, 81]                                       # D major pentatonic
    for step in range(128):
        beat = step * 0.5
        if step % 16 in (0, 6) or rng.random() < (0.32 if step % 2 == 0 else 0.14):
            chord = chord_at(chords, beat)
            pool = [n for n in scale if (n % 12) in {c % 12 for c in chord}] or scale
            note = int(rng.choice(pool if rng.random() < 0.7 else scale))
            wrap_add(buf, 0.34 * kalimba(hz(note)) * rng.uniform(0.7, 1.0), beat + rng.uniform(0, 0.012), rng.uniform(-0.45, 0.45))
    water_bed(buf, 0.012, 220, 1100, 12, [4, 7])
    return reverb(buf, 3.2, 0.32, 13)


def music_b():
    """Glass bells: slow bells on half notes, an airy C lydian pad, a few rising bubbles."""
    rng = np.random.default_rng(21)
    buf = np.zeros((2, N))
    chords = [[48, 55, 64, 71], [50, 57, 66, 72], [45, 52, 60, 67], [43, 50, 59, 66]]   # Cmaj7 D/C Am7 G6(#11)
    add_pad(buf, chords, 0.085, attack=5.0, release=5.0, bright=0.08)
    scale = [72, 74, 76, 78, 79, 81, 83, 84]                                           # C lydian, upper
    for step in range(32):
        beat = step * 2.0
        if step % 4 == 0 or rng.random() < 0.55:
            note = int(rng.choice(scale))
            wrap_add(buf, 0.26 * glass_bell(hz(note)) * rng.uniform(0.75, 1.0), beat + rng.uniform(0, 0.3), rng.uniform(-0.5, 0.5))
            if rng.random() < 0.35:
                wrap_add(buf, 0.12 * glass_bell(hz(note + 7)), beat + 1.0, rng.uniform(-0.5, 0.5))
    for _ in range(9):
        wrap_add(buf, 0.05 * bubble(f0=rng.uniform(700, 1000), f1=rng.uniform(1500, 2100)), rng.uniform(0, LOOP), rng.uniform(-0.7, 0.7))
    water_bed(buf, 0.008, 300, 1600, 22, [2, 5])
    return reverb(buf, 4.5, 0.42, 23)


def music_c():
    """Deep current: low marimba pulse in F, a round bass on each chord, water that moves more."""
    rng = np.random.default_rng(31)
    buf = np.zeros((2, N))
    chords = [[41, 53, 57, 60, 64], [38, 50, 53, 57, 62], [46, 53, 58, 62, 65], [36, 52, 55, 58, 64]]  # Fmaj7 Dm9 Bb C7sus
    add_pad(buf, [c[1:] for c in chords], 0.075, attack=3.0, release=3.5, bright=0.25)
    for k, chord in enumerate(chords):
        for b in (0, 6, 8, 14):
            wrap_add(buf, 0.30 * marimba(hz(chord[0]), 2.4) * (1.0 if b % 8 == 0 else 0.6), k * 16 + b, 0.0)
    pattern = [0, 2, 3, 1, 2, 4, 3, 2]
    for step in range(128):
        beat = step * 0.5
        if step % 2 == 1 and rng.random() < 0.5:
            continue
        chord = chord_at(chords, beat)
        note = chord[1 + pattern[step % 8] % (len(chord) - 1)] + 12
        wrap_add(buf, 0.20 * marimba(hz(note)) * rng.uniform(0.6, 1.0), beat, (-0.3, 0.3)[step % 2])
    water_bed(buf, 0.016, 150, 800, 32, [3, 8, 16])
    return reverb(buf, 2.6, 0.30, 33)


TRACKS = {"music_a": music_a, "music_b": music_b, "music_c": music_c}

# The track the game plays: the owner picked C on 2026-12-10 ("chọn nhạc nền C").
GAME_TRACK = "music_c"


def finish(x):
    x = x - x.mean(axis=1, keepdims=True)
    gain = 10 ** (RMS_DB / 20) / max(np.sqrt(np.mean(x ** 2)), 1e-9)
    peak = np.max(np.abs(x)) * gain
    if peak > 10 ** (PEAK_DB / 20):
        gain *= 10 ** (PEAK_DB / 20) / peak
    return x * gain


def write(path, x):
    wavfile.write(path, SR, np.int16(np.clip(x.T, -1, 1) * 32767))
    rms = 20 * np.log10(np.sqrt(np.mean(x ** 2)))
    seam = np.max(np.abs(x[:, 0] - x[:, -1]))
    print(f"{os.path.basename(path):14s} {x.shape[1] / SR:5.1f} s  rms {rms:6.1f} dBFS  peak {20 * np.log10(np.max(np.abs(x))):5.1f} dBFS  seam step {seam:.4f}")


def with_mix(music_path, mix_path, out_path):
    """The gameplay mix (mono effects) over the music at the in-game volumes."""
    _, m = wavfile.read(music_path)
    _, s = wavfile.read(mix_path)
    m = m.astype(np.float64) / 32767
    s = s.astype(np.float64) / 32767
    n = len(s)
    fade = np.minimum(1, np.arange(n) / (1.5 * SR)) * np.minimum(1, (n - np.arange(n)) / (1.0 * SR))
    y = MUSIC_VOLUME * m[:n] * fade[:, None] + SFX_VOLUME * s[:, None]
    y = y / max(1.0, np.max(np.abs(y)) / 0.95)
    wavfile.write(out_path, SR, np.int16(y * 32767))
    print(f"{os.path.basename(out_path):14s} {n / SR:5.1f} s")


def main():
    args = sys.argv[1:]
    if args and args[0] == "--with-mix":
        with_mix(args[1], args[2], args[3])
        return
    if args and args[0] == "--all":
        os.makedirs(args[1], exist_ok=True)
        for name, fn in TRACKS.items():
            write(os.path.join(args[1], name + ".wav"), finish(fn()))
        return
    root = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
    out = os.path.join(root, "Assets", "KoiPath", "Audio", "Music")
    os.makedirs(out, exist_ok=True)
    write(os.path.join(out, "bgm.wav"), finish(TRACKS[GAME_TRACK]()))


if __name__ == "__main__":
    main()
