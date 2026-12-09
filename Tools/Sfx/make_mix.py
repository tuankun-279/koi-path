"""
Koi Path gameplay sound mixes: one short level played "by ear", so sound options can be compared in context.

The timeline follows the game's own timings: a school swims at 17 cells/s plus 0.12 s (SwimPath), canal cells cost
0.42 of a cell, the combo window is 1.5 s (RulesPolicy.ComboWindow) and its pitch rises 8 % per step
(SfxPlayer.ComboPitch), a blocked tap costs a pearl 0.15 s later, the same sound varies by +-3 % in pitch.

Run:  python Tools/Sfx/make_mix.py <variants_dir> <out_dir>
<variants_dir> holds ui_tap_a.wav ... current_c.wav from `make_sfx.py --variants`. The other sounds come from
Assets/KoiPath/Audio. Writes mix_current.wav (the sounds in the game now) and mix_a.wav, mix_b.wav, mix_c.wav (the
four new kinds from option set A, B or C, everything else unchanged).
"""
import os
import sys

import numpy as np
from scipy.io import wavfile

SR = 44100
ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
GAME = os.path.join(ROOT, "Assets", "KoiPath", "Audio")
SWAPPED = ("ui_tap", "fish_tap", "fish_exit", "current")
CELLS_PER_SECOND = 17.0
EXTRA = 0.12


def load(path):
    sr, x = wavfile.read(path)
    assert sr == SR, path
    return x.astype(np.float64) / 32768.0


def repitch(x, pitch):
    """AudioSource.pitch: faster and higher (resampling)."""
    if abs(pitch - 1) < 1e-6:
        return x
    n = int(len(x) / pitch)
    return np.interp(np.arange(n) * pitch, np.arange(len(x)), x)


def swim(cells):
    return cells / CELLS_PER_SECOND + EXTRA


def timeline():
    """(time s, sound, pitch) of one short level: start, a combo run, a turntable, a current, a block, a win."""
    ev = [(0.0, "ui_tap", 1.0)]   # Play on the home screen; the board appears ~0.6 s later
    t = 1.2

    def school(at, cells, combo=0, table_at=None, canal_at=None):
        ev.append((at, "fish_tap", 1.0))
        if combo >= 2:
            ev.append((at, "combo", 1 + min(combo - 2, 7) * 0.08))
        if table_at is not None:
            ev.append((at + table_at, "turntable", 1.0))
        if canal_at is not None:
            ev.append((at + canal_at, "current", 1.0))
        ev.append((at + swim(cells), "fish_exit", 1.0))

    school(t, 6)                                   # first school
    school(t + 0.75, 7, combo=2, table_at=0.2)     # quick second tap: combo x2, turns a turntable
    school(t + 1.5, 6 + 3 * 0.42, combo=3, canal_at=0.18)   # rides a canal: combo x3
    school(t + 2.2, 5, combo=4)                    # combo x4
    t2 = t + 3.6
    ev.append((t2, "blocked", 1.0))                # a blocked tap: thud, then the pearl
    ev.append((t2 + 0.15, "life_lost", 1.0))
    t3 = t2 + 1.3
    school(t3, 8)                                   # the last schools, swims overlapping
    school(t3 + 0.45, 6, combo=2, canal_at=0.15)
    school(t3 + 0.9, 7, combo=3)
    ev.append((t3 + 0.9 + swim(7) + 0.25, "level_win", 1.0))   # board cleared
    return ev


def mix(sounds, seed):
    rng = np.random.default_rng(seed)
    ev = timeline()
    end = max(at for at, _, _ in ev) + 2.5
    out = np.zeros(int(end * SR))
    for at, name, pitch in ev:
        if name != "combo":
            pitch *= 1 + rng.uniform(-0.03, 0.03)
        x = repitch(sounds[name], pitch) * 0.8   # SfxPlayer.Volume
        i = int(at * SR)
        n = min(len(x), len(out) - i)
        out[i:i + n] += x[:n]
    peak = np.max(np.abs(out))
    if peak > 0.89:   # -1 dBFS, like a phone's limiter would keep it
        out *= 0.89 / peak
    return out


def main():
    var_dir, out_dir = sys.argv[1], sys.argv[2]
    os.makedirs(out_dir, exist_ok=True)
    base = {}
    for f in os.listdir(GAME):
        if f.endswith(".wav"):
            base[f[:-4]] = load(os.path.join(GAME, f))
    sets = {"current": {}}
    for k in "abc":
        sets[k] = {name: load(os.path.join(var_dir, f"{name}_{k}.wav")) for name in SWAPPED}
    if "--pick" in sys.argv:
        # --pick CBCC: one option per swapped sound, in SWAPPED order (tap, swim, exit, current) -> mix_pick_cbcc.wav
        pick = sys.argv[sys.argv.index("--pick") + 1].lower()
        sets = {"pick_" + pick: {name: load(os.path.join(var_dir, f"{name}_{k}.wav")) for name, k in zip(SWAPPED, pick)}}
    for key, swap in sets.items():
        sounds = dict(base)
        sounds.update(swap)
        x = mix(sounds, 5)
        path = os.path.join(out_dir, f"mix_{key}.wav")
        wavfile.write(path, SR, np.int16(np.clip(x, -1, 1) * 32767))
        print(f"{os.path.basename(path):16s} {len(x) / SR:5.2f} s")


if __name__ == "__main__":
    main()
