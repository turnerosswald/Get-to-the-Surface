"""Masters GTTS_Theme_Song for the game.

The source is a 60 BPM, 32-bar (128 s) piece whose export runs 2.7 s into a 33rd bar and is then
chopped with a fast fade, so it can't loop. This script:
  * cuts it to exactly 32 bars (the chord cycle comes back round to bar 1),
  * removes the ticks at chord changes (the notes start/stop with no envelope),
  * adds gentle harmonics above 2 kHz (the mix is almost pure sine - nothing above ~1.8 kHz),
  * adds a decorrelated stereo room reverb (the source is mono), wrapped around the loop point so
    the bar-32 tail rings into bar 1 like it would when the music actually repeats,
  * outputs a gapless loop for the game and a standalone version with a proper ending.
Loudness is set afterwards with ffmpeg loudnorm (see make_audio.sh).
"""
import sys
import numpy as np
import scipy.io.wavfile as wav
from scipy import signal

SRC, OUT_LOOP, OUT_FULL = sys.argv[1:4]
sr, x = wav.read(SRC)
x = x.astype(np.float64) / 32768.0
BEAT = 1.000139                      # fitted from the note onsets
N = int(round(128 * BEAT * sr))      # 32 bars of 4/4
x = x[:N + int(3 * sr)]
rng = np.random.default_rng(7)


def sos(kind, f, order=4):
    return signal.butter(order, f, kind, fs=sr, output='sos')


def process(seg):
    # 1. ticks: everything musical lives below ~1.8 kHz, the clicks are broadband
    y = signal.sosfiltfilt(sos('low', 3200, 6), seg, axis=0)
    y = signal.sosfiltfilt(sos('high', 28, 2), y, axis=0)
    # 2. exciter: saturate the upper mids, keep only the new harmonics
    band = signal.sosfiltfilt(sos('band', [450, 1900], 2), y, axis=0)
    g = 4.0 / (np.abs(band).max() + 1e-9)
    harm = np.tanh(band * g) / g - band
    harm = signal.sosfiltfilt(sos('high', 1900, 4), harm, axis=0)
    harm = signal.sosfiltfilt(sos('low', 9000, 2), harm, axis=0)
    y = y + harm * 2.2
    # 3. a touch of low-mid clean-up (the bass pulses stack up around 150-250 Hz)
    b, a = signal.iirpeak(190, 1.2, fs=sr)
    low = signal.lfilter(b, a, y, axis=0)
    y = y - 0.18 * low
    # 4. stereo room: decorrelated noise IR, 2.0 s RT60, 22 ms pre-delay, dark and bass-free
    L = int(2.4 * sr)
    t = np.arange(L) / sr
    env = np.exp(-6.91 * t / 2.0)
    ir = rng.standard_normal((L, 2)) * env[:, None]
    ir = signal.sosfiltfilt(sos('band', [260, 5200], 2), ir, axis=0)
    ir[:int(0.004 * sr)] *= np.linspace(0, 1, int(0.004 * sr))[:, None]
    ir = np.vstack([np.zeros((int(0.022 * sr), 2)), ir])
    ir /= np.sqrt((ir ** 2).sum(0))
    mono = y.mean(1)
    wet = np.stack([signal.fftconvolve(mono, ir[:, c])[:len(mono)] for c in (0, 1)], 1)
    y = y * 0.86 + wet * 0.30
    # 5. slight width on the dry signal: 9 ms Haas on the side channel only (mono-safe)
    d = int(0.009 * sr)
    mid = y.mean(1)
    side = (y[:, 0] - y[:, 1]) / 2 + 0.12 * np.concatenate([np.zeros(d), mid[:-d]])
    y = np.stack([mid + side, mid - side], 1)
    return y


# the seam: bar 1 starts with what really follows bar 32 (the start of bar 33), crossfaded into bar 1
# over 40 ms, so wrapping round is as smooth as the original 32 -> 33 transition
F = int(0.04 * sr)
k = np.linspace(0, 1, F)[:, None]
x0 = x[:N].copy()
x0[:F] = x[N:N + F] * (1 - k) + x[:F] * k
# loop: process three copies back to back and keep the middle one
loop_src = np.vstack([x0, x0, x0])   # middle copy: no filter edge effects, tails wrap in
loop = process(loop_src)[N:2 * N]
# full version: 32 bars, then bar 1's downbeat (the home chord) rings out
tail = x[:int(1.0 * sr)].copy()
fade = np.linspace(1, 0, len(tail)) ** 1.5
tail *= fade[:, None]
full_src = np.vstack([x[:N], tail, np.zeros((int(3.0 * sr), 2))])
full = process(full_src)
full[:int(0.01 * sr)] *= np.linspace(0, 1, int(0.01 * sr))[:, None]
r = int(2.5 * sr)
full[-r:] *= np.linspace(1, 0, r)[:, None] ** 2

for arr, path in ((loop, OUT_LOOP), (full, OUT_FULL)):
    pk = np.abs(arr).max()
    arr = arr / pk * 0.7          # headroom; loudness is set later
    wav.write(path, sr, (arr * 32767).astype(np.int16))
    print(path, len(arr) / sr, 's')
# seam check (in the float domain)
print('seam jump', np.abs(loop[-1] - loop[0]).max().round(5), 'typical step', np.median(np.abs(np.diff(loop[:, 0]))).round(5))
