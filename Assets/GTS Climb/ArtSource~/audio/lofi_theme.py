"""Lofi version of the GTTS theme (60 BPM, 32 bars = 128 s).

Chain: chord-change ticks filtered -> tape wow & flutter -> warm tone (dark top, round low end) ->
tape saturation + a little sampler grit -> dusty swung boom-bap drums with a gentle sidechain pump ->
vinyl hiss and crackle -> room reverb. Every step is circular over the 32 bars (FFT filters, wrapped
delays, periodic modulation), so the game loop is gapless. A standalone version ends on the home chord.
usage: lofi_theme.py QUANTIZED.wav OUT_LOOP.wav OUT_FULL.wav   (run quantize_theme.py on the original first)
"""
import sys
import numpy as np
import scipy.io.wavfile as wav

SRC, OUT_LOOP, OUT_FULL = sys.argv[1:4]
sr, raw = wav.read(SRC)
raw = raw.astype(np.float64) / 32768.0
BEAT = 1.000139
N = int(round(128 * BEAT * sr))
rng = np.random.default_rng(11)

# the seam: bar 1 begins with what really follows bar 32, crossfaded into bar 1 over 40 ms
F = int(0.04 * sr)
k = np.linspace(0, 1, F)[:, None]
x0 = raw[:N].copy()
x0[:F] = raw[N:N + F] * (1 - k) + raw[:F] * k


# ---------------------------------------------------------------- circular helpers
def fft_filter(x, resp):
    """zero-phase circular filter; resp(f) -> gain"""
    n = len(x)
    f = np.fft.rfftfreq(n, 1 / sr)
    g = resp(f)
    if x.ndim == 1:
        return np.fft.irfft(np.fft.rfft(x) * g, n)
    return np.stack([np.fft.irfft(np.fft.rfft(x[:, c]) * g, n) for c in range(x.shape[1])], 1)


def lp(fc, order=2):
    return lambda f: 1 / np.sqrt(1 + (f / fc) ** (2 * order))


def hp(fc, order=2):
    return lambda f: 1 / np.sqrt(1 + (fc / np.maximum(f, 1e-3)) ** (2 * order))


def bell(fc, gain_db, q):
    a = 10 ** (gain_db / 20) - 1
    return lambda f: 1 + a * np.exp(-0.5 * (np.log2(np.maximum(f, 1) / fc) * q * 2) ** 2)


def cconv(x, ir):
    n = len(x)
    out = np.fft.irfft(np.fft.rfft(x) * np.fft.rfft(ir, n), n)
    return out


def render(music, n_bars, loop):
    n = len(music)
    t = np.arange(n) / sr
    T = n / sr
    # 1. ticks + tone: dark lofi top, scooped boxiness, full low end
    y = fft_filter(music, lambda f: lp(2600, 3)(f) * hp(32, 2)(f) * bell(220, -2.0, 1.0)(f) * bell(90, 2.5, 0.8)(f))
    # 2. tape wow (slow pitch drift) + flutter, periodic over the whole piece
    def per(hz):        # nearest frequency that completes whole cycles in T (keeps the loop seamless)
        return max(1, round(hz * T)) / T
    d = (0.006 + 0.0022 * np.sin(2 * np.pi * per(0.45) * t) + 0.0011 * np.sin(2 * np.pi * per(1 / 9) * t + 1.3)
         + 0.00007 * np.sin(2 * np.pi * per(6.3) * t))
    idx = (np.arange(n) - (d - d.mean()) * sr) % n      # wobble around the grid, not behind it
    y = np.stack([np.interp(idx, np.arange(n), y[:, c], period=n) for c in (0, 1)], 1)
    # 3. tape saturation and a little sampler grit (12 kHz sample-and-hold, 10-bit), blended in
    y = y / (np.abs(y).max() + 1e-9)
    sat = np.tanh(y * 1.8) / np.tanh(1.8)
    hold = int(sr / 12000)
    crushed = np.repeat(sat[::hold], hold, axis=0)[:n]
    crushed = np.round(crushed * 512) / 512
    y = sat * 0.8 + crushed * 0.2
    y = fft_filter(y, lp(4200, 2))
    # 4. drums
    drums = np.zeros(n)
    kicks = []

    def put(sig, at):
        i0 = int(at * sr)
        idxs = (np.arange(len(sig)) + i0)
        if loop:
            np.add.at(drums, idxs % n, sig)
        else:
            m = idxs < n
            drums[idxs[m]] += sig[m]

    def kick(v=1.0):
        L = int(0.45 * sr); tt = np.arange(L) / sr
        f = 48 + 85 * np.exp(-tt / 0.035)
        ph = 2 * np.pi * np.cumsum(f) / sr
        s = np.sin(ph) * np.exp(-tt / 0.16) + 0.25 * np.exp(-tt / 0.004) * rng.standard_normal(L) * 0.3
        return np.tanh(s * 1.6) * 0.9 * v

    def snare(v=1.0):
        L = int(0.35 * sr); tt = np.arange(L) / sr
        nz = fft_filter(rng.standard_normal(L), lambda f: hp(900, 2)(f) * lp(5000, 2)(f))
        nz /= np.abs(nz).max()
        s = nz * np.exp(-tt / 0.09) * 0.8 + np.sin(2 * np.pi * 185 * tt) * np.exp(-tt / 0.05) * 0.5
        return s * 0.75 * v

    def hat(v=1.0, open_=False):
        L = int((0.25 if open_ else 0.06) * sr); tt = np.arange(L) / sr
        nz = fft_filter(rng.standard_normal(L), hp(4000, 2))
        nz /= np.abs(nz).max()
        return nz * np.exp(-tt / (0.07 if open_ else 0.02)) * 0.32 * v

    SW = 2 / 3         # triplet swing - the theme's own off-beat notes are triplets
    for bar in range(n_bars):
        b0 = bar * 4 * BEAT
        full = bar > 0                                    # bar 1: just the hats, the beat drops in bar 2
        hum = lambda: rng.uniform(-0.003, 0.003)          # just a hair of human timing
        vel = lambda lo, hi: rng.uniform(lo, hi)
        if full:
            pattern = [0.0, 2.5] if bar % 2 == 0 else [0.0, 1.75, 2.5]
            if bar % 8 == 7:
                pattern = [0.0, 2.5, 3.5]
            for p in pattern:
                at = b0 + p * BEAT + hum(); put(kick(vel(0.85, 1.0)), at); kicks.append(at)
            for p in (1.0, 3.0):
                put(snare(vel(0.85, 1.0)), b0 + p * BEAT + 0.004 + hum())
            if bar % 4 == 3:
                put(snare(0.25), b0 + 3.75 * BEAT + hum())      # ghost note into the next phrase
        for beat in range(4):
            put(hat(vel(0.75, 1.0)), b0 + beat * BEAT + hum())
            put(hat(vel(0.45, 0.65), open_=(beat == 3 and bar % 2 == 1)), b0 + (beat + SW) * BEAT + hum())
    if not loop:                                             # last downbeat: the home chord
        put(kick(0.9), n_bars * 4 * BEAT); kicks.append(n_bars * 4 * BEAT)
    drums = fft_filter(drums, lambda f: lp(8500, 2)(f) * hp(38, 2)(f))   # dusty, but the hats survive
    drums = np.tanh(drums * 1.3) / 1.3
    # 5. sidechain pump: the music ducks ~3 dB on each kick
    env = np.zeros(n)
    for at in kicks:
        L = int(0.5 * sr); tt = np.arange(L) / sr
        shape = np.minimum(tt / 0.01, 1) * np.exp(-tt / 0.17)
        i = (np.arange(L) + int(at * sr))
        if loop: np.add.at(env, i % n, shape)
        else:
            m = i < n; env[i[m]] += shape[m]
    y = y * (1 - 0.3 * np.minimum(env, 1))[:, None]
    # 6. room (circular, decorrelated stereo)
    L = int(1.8 * sr); tt = np.arange(L) / sr
    ir = rng.standard_normal((L, 2)) * np.exp(-6.91 * tt / 1.5)[:, None]
    ir = fft_filter(ir, lambda f: hp(300, 2)(f) * lp(3500, 2)(f))
    ir = np.vstack([np.zeros((int(0.03 * sr), 2)), ir]); ir /= np.sqrt((ir ** 2).sum(0))
    mono = y.mean(1) + drums * 0.35
    wet = np.stack([cconv(mono, ir[:, c]) for c in (0, 1)], 1)
    mix = y * 0.85 + drums[:, None] * 0.42 + wet * 0.22
    # width: tiny Haas on the side channel
    dd = int(0.011 * sr)
    mid = mix.mean(1); side = (mix[:, 0] - mix[:, 1]) / 2 + 0.1 * np.roll(mid, dd)
    mix = np.stack([mid + side, mid - side], 1)
    # 7. vinyl: hiss + crackle (circular noise, so it loops too)
    hiss = fft_filter(rng.standard_normal((n, 2)), lambda f: hp(1500, 1)(f) * lp(7000, 2)(f))
    hiss *= 0.0035 / hiss.std()
    imp = np.zeros((n, 2))
    cnt = int(T * 7)
    pos = rng.integers(0, n, cnt)
    amp = rng.exponential(1.0, cnt) * 0.05 * rng.choice([-1, 1], cnt)
    big = rng.random(cnt) < 0.04
    amp[big] *= 4
    ch = rng.integers(0, 2, cnt)
    imp[pos, ch] += amp
    imp[pos, 1 - ch] += amp * 0.5
    crackle = fft_filter(imp, lambda f: hp(1200, 2)(f) * lp(6000, 2)(f))
    peak = np.abs(mix).max()
    mix = mix / peak * 0.8 + hiss + crackle * 0.8
    return mix


loop = render(x0, 32, True)
tail = raw[:int(1.0 * sr)].copy() * (np.linspace(1, 0, int(1.0 * sr)) ** 1.5)[:, None]
full = render(np.vstack([x0, tail, np.zeros((int(4.0 * sr), 2))]), 32, False)
full[:int(0.01 * sr)] *= np.linspace(0, 1, int(0.01 * sr))[:, None]
r = int(3.0 * sr)
full[-r:] *= np.linspace(1, 0, r)[:, None] ** 2
for arr, path in ((loop, OUT_LOOP), (full, OUT_FULL)):
    arr = arr / np.abs(arr).max() * 0.7
    wav.write(path, sr, (arr * 32767).astype(np.int16))
    print(path, round(len(arr) / sr, 2), 's')
print('seam jump', np.abs(loop[-1] - loop[0]).max().round(4), 'typical', np.median(np.abs(np.diff(loop[:, 0]))).round(4))
