"""Quantizes the GTTS theme to its 60 BPM grid.

The piece has a chord change on every beat, but they were played/exported up to +-110 ms off the grid,
so a drum loop on top sounds 'off'. Strong (chord-change) onsets are detected and snapped to the
nearest beat; the audio between them is time-stretched WITHOUT changing pitch (WSOLA), so the fast
ornament notes ride along with their chords. usage: quantize_theme.py IN.wav OUT.wav
"""
import sys
import numpy as np
import scipy.io.wavfile as wav
from scipy import signal

SRC, OUT = sys.argv[1:3]
sr, a = wav.read(SRC)
a = a.astype(np.float64) / 32768.0
m = a.mean(1)
BEAT = 1.000139


def strong_onsets(x):
    hop = 128
    f, t, Z = signal.stft(x, sr, nperseg=2048, noverlap=2048 - hop)
    S = np.log1p(np.abs(Z)[:200] * 200)
    flux = np.maximum(0, np.diff(S, axis=1)).sum(0)
    flux /= flux.max()
    pk, pr = signal.find_peaks(flux, height=0.12, distance=int(0.09 * sr / hop), prominence=0.08)
    return t[1:][pk], pr['peak_heights']


on, h = strong_onsets(m)
BIAS = on[0] - np.argmax(np.abs(m) > 10 ** (-50 / 20)) / sr     # detector lag vs the true attack
print('detector lag %.3f s' % BIAS)
# the export slips half a beat at 1:49: a fast run on beat 109 is followed by ~0.43 s of dead air before the
# beat-110 chord, so everything after it lands on the "and". Cut that gap (keep the run as played) and
# carry the offset when matching the later beats.
SLIPS = [(110, 0.43)]                    # (from target beat, extra source offset)
KEEP = [(109.98, 109.99)]                # extra anchors (target, source): the run stays untouched


def slip(b):
    return sum(o for start, o in SLIPS if b >= start)


anchors = [(0.0, 0.0)]
nbeats = int(len(m) / sr / BEAT) + 1
for b in range(1, nbeats):
    target = b * BEAT
    for kt, ks in KEEP:
        if anchors[-1][0] < kt < target:
            anchors.append((kt, ks))
    expect = target + slip(b)
    sel = (np.abs(on - BIAS - expect) < 0.2) & (h >= 0.4)
    if not sel.any():
        continue
    i = np.flatnonzero(sel)[np.argmax(h[sel])]
    src = on[i] - BIAS
    if src <= anchors[-1][1] + 0.3:
        continue
    anchors.append((target, src))
# notes BETWEEN the beats: two strong ones in a beat are triplets (1/3, 2/3); a single one snaps to the
# nearest of 1/3, 1/2, 2/3. Positions are judged through the beat map built above.
Ab = np.array(anchors)
inner = []
for o, hh in zip(on - BIAS, h):
    if hh < 0.5:
        continue
    tgt = np.interp(o, Ab[:, 1], Ab[:, 0])
    b = np.floor(tgt / BEAT)
    fr = tgt / BEAT - b
    if 0.12 < fr < 0.88:
        inner.append((int(b), fr, o))
from collections import defaultdict
per = defaultdict(list)
for b, fr, o in inner:
    per[b].append((fr, o))
for b, lst in per.items():
    lst.sort()
    if len(lst) == 2:
        snaps = [1 / 3, 2 / 3]
    elif len(lst) == 1:
        snaps = [min((1 / 3, 0.5, 2 / 3), key=lambda g: abs(g - lst[0][0]))]
    else:
        continue
    for (fr, o), g in zip(lst, snaps):
        anchors.append(((b + g) * BEAT, o))
anchors.sort()
clean = [anchors[0]]
for tq, so in anchors[1:]:
    if tq > clean[-1][0] + 0.08 and so > clean[-1][1] + 0.05:
        clean.append((tq, so))
anchors = clean
A = np.array(anchors)
print('anchors', len(A), 'max shift %.3f s' % np.abs(A[:, 0] - A[:, 1]).max())
# end: keep the tail after the last anchor at the original speed
out_len = int((A[-1, 0] + (len(m) / sr - A[-1, 1])) * sr)


def tau(t_out):                      # output time -> source time
    return np.interp(t_out, A[:, 0], A[:, 1], left=None, right=None) + \
        np.where(t_out > A[-1, 0], t_out - A[-1, 0], 0) * 0


def tau_s(n_out):
    t = n_out / sr
    src = np.interp(t, A[:, 0], A[:, 1])
    src = np.where(t > A[-1, 0], A[-1, 1] + (t - A[-1, 0]), src)
    return src * sr


# ---- WSOLA
W, HS, TOL = 2048, 512, 384
win = np.hanning(W)
pad = W + TOL * 2
mp = np.concatenate([np.zeros(pad), m, np.zeros(pad)])
ap = np.concatenate([np.zeros((pad, 2)), a, np.zeros((pad, 2))])
out = np.zeros((out_len + W, 2))
norm = np.zeros(out_len + W)
prev = None
for k in range(0, out_len // HS + 1):
    o = k * HS
    c = int(round(tau_s(o + W / 2) - W / 2)) + pad
    if prev is None:
        s = c
    else:
        nat = prev + HS
        tmpl = mp[nat:nat + W] * win
        region = mp[c - TOL:c + TOL + W]
        corr = signal.fftconvolve(region, tmpl[::-1], mode='valid')
        s = c - TOL + int(np.argmax(corr))
    out[o:o + W] += ap[s:s + W] * win[:, None]
    norm[o:o + W] += win
    prev = s
out = out[:out_len] / np.maximum(norm[:out_len], 1e-3)[:, None]
out[:W] = a[:W] if len(a) >= W else out[:W]          # untouched start (no ramp-in)
# check
on2, h2 = strong_onsets(out.mean(1))
st = on2[h2 >= 0.4] - BIAS
d = st - np.round(st / BEAT) * BEAT
print('after: strong onsets off-grid  median %.3f  p95 %.3f  max %.3f s' % (np.median(np.abs(d)), np.percentile(np.abs(d), 95), np.abs(d).max()))
stb = on[h >= 0.4] - BIAS
d0 = stb - np.round(stb / BEAT) * BEAT
print('before:                       median %.3f  p95 %.3f  max %.3f s' % (np.median(np.abs(d0)), np.percentile(np.abs(d0), 95), np.abs(d0).max()))
wav.write(OUT, sr, (np.clip(out, -1, 1) * 32767).astype(np.int16))
print(OUT, len(out) / sr)
