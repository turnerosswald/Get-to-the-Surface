"""v5: bakes every platform of the layout into its own sprite so it sits IN the art instead of on top of it:
  * 9-slice from the layer's ledge tile (caps at the ends, the middle starts at a random offset),
  * an irregular underside that hangs off the slab (rock chunks, roots, icicle drips, barnacles...),
    tapering at the ends, so no two ledges have the same silhouette,
  * colours graded toward the background right behind it,
  * a dithered contact shadow on the backdrop just below it.
The image is padded symmetrically, so its centre is still the centre of the walkable slab (Unity
places it exactly like the old tiled sprite)."""
import json
import math
import os
import random
import sys
import numpy as np
from PIL import Image

sys.path.insert(0, os.path.dirname(__file__))
import layout as L

SRC = '/home/claude/work/out/Platforms'
OUT = '/home/claude/work/out/Platforms/Baked'
BG = np.array(Image.open('/home/claude/work/out/GTTS_Background_Final.png').convert('RGB')).astype(float)
CAP = 12

# kind -> (underside style, max depth px, speckle colours on the top edge, grade amount)
STYLE = {
    'basalt': ('rock', 6, [(255, 150, 60)], 0.12),
    'crust': ('rock', 4, [(255, 190, 80)], 0.10),
    'mantle': (None, 0, [(150, 120, 110)], 0.12),
    'stone': ('rock', 6, [(110, 210, 220)], 0.16),
    'stonecr': ('rock', 5, [], 0.16),
    'brick': ('rubble', 6, [(98, 128, 60), (120, 150, 70)], 0.16),
    'plank': (None, 0, [], 0.10),
    'ice': ('drip', 7, [(235, 250, 255)], 0.10),
    'snow': ('drip', 5, [(255, 255, 255)], 0.10),
    'sunken': ('barnacle', 6, [(90, 160, 90), (200, 120, 60)], 0.18),
    'grass': ('roots', 7, [(150, 200, 90)], 0.12),
    'branch': ('leaves', 4, [(80, 150, 60)], 0.10),
    'log': (None, 0, [(90, 160, 70)], 0.10),
    'cloud': (None, 0, [], 0.08),
    'storm': (None, 0, [], 0.08),
    'pad': (None, 0, [], 0.05),
}


def tile(name):
    return np.array(Image.open(f'{SRC}/{name}.png').convert('RGBA')).astype(float)


def nine_slice(t, w, rng):
    h, tw, _ = t.shape
    mid = t[:, CAP:tw - CAP]
    m = mid.shape[1]
    out = np.zeros((h, w, 4))
    out[:, :CAP] = t[:, :CAP]
    out[:, w - CAP:] = t[:, tw - CAP:]
    off = rng.randrange(m)
    for x in range(CAP, w - CAP):
        out[:, x] = mid[:, (x - CAP + off) % m]
    return out


def smooth_noise(n, rng, scale=6):
    k = max(2, n // scale + 2)
    pts = [rng.random() for _ in range(k)]
    out = []
    for x in range(n):
        f = x / scale
        i = int(f)
        a = f - i
        a = a * a * (3 - 2 * a)
        out.append(pts[i] * (1 - a) + pts[min(i + 1, k - 1)] * a)
    return out


def underside(img, style, depth, rng):
    """Adds hanging material under the slab (rows below the original sprite)."""
    h, w, _ = img.shape
    if not style or depth <= 0:
        return img
    ext = np.zeros((h + depth, w, 4))
    ext[:h] = img
    # colours from the slab itself: its darkest opaque colour and a mid tone
    opaque = img[img[..., 3] > 200][:, :3]
    lum = opaque @ np.array([0.3, 0.59, 0.11])
    dark = opaque[lum.argsort()[len(lum) // 10]]
    midc = opaque[lum.argsort()[len(lum) // 3]]
    # the slab's own bottom edge per column
    bottom = [max([y for y in range(h) if img[y, x, 3] > 128] or [-1]) for x in range(w)]
    nz = smooth_noise(w, rng, 5)
    for x in range(w):
        if bottom[x] < 0:
            continue
        taper = min(x, w - 1 - x) / 10.0
        d = int(round(depth * min(1.0, taper) * (0.35 + 0.65 * nz[x])))
        if style == 'drip':
            d = depth if rng.random() < 0.18 and 2 < x < w - 3 else int(d * 0.4)
        if style in ('roots', 'leaves'):
            d = int(d * 0.5)
        for k in range(1, d + 1):
            y = bottom[x] + k
            if y >= h + depth:
                break
            if style == 'drip':
                c = (200, 235, 250) if k < d else (235, 250, 255)
                a = 220 - 20 * k
            elif style == 'barnacle':
                c = dark if (x + k) % 3 else (180, 170, 140)
                a = 255
            else:
                c = dark if k > 1 else midc
                a = 255
            ext[y, x] = (*c, a)
    if style == 'roots':        # thin dangling roots
        for _ in range(max(1, w // 14)):
            x = rng.randrange(3, w - 3)
            yb = max([y for y in range(h + depth) if ext[y, x, 3] > 128] or [h - 1])
            for k in range(1, rng.randrange(3, 7)):
                if yb + k < h + depth:
                    ext[yb + k, x + (1 if k > 3 and rng.random() < 0.5 else 0)] = (92, 64, 40, 255)
    if style == 'leaves':
        for _ in range(max(1, w // 10)):
            x = rng.randrange(2, w - 2)
            yb = max([y for y in range(h + depth) if ext[y, x, 3] > 128] or [h - 1])
            if yb + 1 < h + depth:
                ext[yb + 1, x] = (70, 130, 50, 255)
    if style == 'rubble':       # a few loose bricks hanging off
        for _ in range(max(1, w // 20)):
            x = rng.randrange(4, w - 7)
            yb = max([y for y in range(h) if img[y, x, 3] > 128] or [h - 1])
            for dx in range(3):
                for dy in range(1, 3):
                    if yb + dy < h + depth:
                        ext[yb + dy, x + dx] = (*midc, 255)
    return ext


def speckle(img, cols, rng, n_per=10):
    if not cols:
        return img
    h, w, _ = img.shape
    for _ in range(max(1, w // n_per)):
        x = rng.randrange(1, w - 1)
        top = next((y for y in range(h) if img[y, x, 3] > 128), None)
        if top is None:
            continue
        img[top, x, :3] = cols[rng.randrange(len(cols))]
        if rng.random() < 0.4 and top + 1 < h:
            img[top + 1, x, :3] = img[top, x, :3] * 0.8
    return img


def _top(img, x):
    col = np.where(img[:, x, 3] > 128)[0]
    return int(col[0]) if len(col) else None


def decor(img, kind, rng):
    """v8: per-ledge variety - crystals, moss, kelp, flowers, embers, snow lumps (about half of them)."""
    if rng.random() < 0.45 or kind not in ('stone', 'stonecr', 'brick', 'sunken', 'grass', 'branch', 'log', 'basalt', 'crust', 'ice', 'snow'):
        return img, 0
    h, w, _ = img.shape
    n = max(1, w // 26)
    # room above the slab for things that stick up
    pad = 6
    out = np.zeros((h + pad, w, 4))
    out[pad:] = img
    img = out
    for _ in range(n):
        x = rng.randrange(3, w - 3)
        t = _top(img, x)
        if t is None:
            continue
        if kind in ('stone', 'stonecr'):
            for k in range(rng.randrange(2, 5)):
                img[t - 1 - k, x] = (120, 230, 235, 255) if k % 2 == 0 else (80, 190, 210, 255)
            img[t - 1, x + 1] = (80, 190, 210, 255)
        elif kind in ('brick',):
            for dx in range(-2, 3):
                tt = _top(img, x + dx)
                if tt is not None and rng.random() < 0.8:
                    img[tt - 1, x + dx] = (96, 136, 64, 255)
        elif kind in ('sunken',):
            ln = rng.randrange(3, 6)
            for k in range(ln):
                img[t - 1 - k, x + (1 if k % 3 == 2 else 0)] = (70, 150, 90, 255)
        elif kind in ('grass', 'branch', 'log'):
            img[t - 1, x] = (70, 130, 50, 255)
            img[t - 2, x] = rng.choice([(240, 220, 90, 255), (230, 120, 160, 255), (240, 240, 240, 255)])
        elif kind in ('basalt', 'crust'):
            yy = t + rng.randrange(2, 5)
            for dx in range(rng.randrange(2, 5)):
                if 0 <= x + dx < w and yy < img.shape[0] and img[yy, x + dx, 3] > 128:
                    img[yy, x + dx] = (255, 150, 50, 255)
                yy += rng.choice([0, 1])
        elif kind in ('ice', 'snow'):
            for dx in range(-2, 3):
                tt = _top(img, x + dx)
                if tt is not None and abs(dx) < 2 + rng.randrange(2):
                    img[tt - 1, x + dx] = (245, 250, 255, 255)
    # trim the unused top padding back off so the slab stays where the collider is
    used = np.where(img[:pad, :, 3].max(1) > 0)[0]
    cut = int(used[0]) if len(used) else pad
    return img[cut:], pad - cut


def shear(img, slope):
    """Pixel-shear for slanted ledges: the right end moves up by `slope` px (left end down), stair-step
    style so it stays crisp pixel art. Keeps the vertical centre where it was."""
    if not slope:
        return img
    h, w, _ = img.shape
    a = abs(int(slope))
    out = np.zeros((h + a + 1, w, 4))
    for x in range(w):
        off = int(round(slope * (0.5 - x / max(1, w - 1))))   # +: lower (image y down)
        out[a // 2 + off + (a % 2): a // 2 + off + (a % 2) + h, x] = img[:, x]
    return out


def grade(img, bgc, amount):
    """Pull the colours toward the local background (keeps brightness)."""
    rgb = img[..., :3]
    lum = rgb @ np.array([0.3, 0.59, 0.11])
    bl = max(1.0, bgc @ np.array([0.3, 0.59, 0.11]))
    tinted = lum[..., None] * (bgc / bl)[None, None, :]
    img[..., :3] = np.clip(rgb * (1 - amount) + tinted * amount, 0, 255)
    return img


def shadow(img, bgc):
    """Dithered contact shadow 2 px below the silhouette, drawn behind it."""
    h, w, _ = img.shape
    out = np.zeros((h + 3, w, 4))
    mask = img[..., 3] > 128
    sc = bgc * 0.45
    for y in range(h):
        for x in range(w):
            if not mask[y, x]:
                continue
            for dy in (2, 3):
                yy = y + dy
                if yy < h + 3 and (x + yy) % 2 == 0 and not (yy < h and mask[yy, x]):
                    out[yy, x] = (*sc, 120)
    out[:h][mask] = img[mask]
    return out


def bake(p, idx, name=None):
    kind = p['kind']
    spr, h, _, _ = L.KINDS[kind]
    rng = random.Random(1000 + idx * 7919)
    w = int(round(p['w']))
    t = tile(spr)
    img = nine_slice(t, w, rng)
    style, depth, cols, amt = STYLE.get(kind, (None, 0, [], 0.1))
    img = underside(img, style, depth, rng)
    img = speckle(img, cols, rng)
    img, raised = decor(img, kind, rng)          # rows added on top (things sticking up)
    # local background colour around (not under the bright lava highlights)
    x0, x1 = max(0, int(p['cx'] - w / 2 - 10)), min(480, int(p['cx'] + w / 2 + 10))
    y0, y1 = max(0, int(p['y'] - 24)), min(3600, int(p['y'] + 30))
    patch = BG[y0:y1, x0:x1].reshape(-1, 3)
    bgc = np.median(patch, axis=0)
    img = grade(img, bgc, amt)
    img = shadow(img, bgc)
    slope = int(p.get('slope', 0) or 0)
    img = shear(img, slope)
    # pad so the image centre == centre of the original h-tall slab (which starts at row top0)
    top0 = raised + (abs(slope) // 2 + abs(slope) % 2 if slope else 0)
    centre = top0 + h / 2.0
    hh = img.shape[0]
    total = int(np.ceil(max(centre, hh - centre) * 2))
    full = np.zeros((total, w, 4))
    start = int(round(total / 2.0 - centre))
    full[start:start + hh] = img
    Image.fromarray(full.clip(0, 255).astype(np.uint8), 'RGBA').save(f'{OUT}/{name or "P_%03d" % idx}.png')


def main():
    os.makedirs(OUT, exist_ok=True)
    for f in os.listdir(OUT):
        os.remove(os.path.join(OUT, f))
    n = 0
    for i, p in enumerate(L.P):
        if not p.get('art', True):
            continue
        bake(p, i)
        n += 1
    # the ruins drawbridge (slides out when you pull the lever)
    for (k, x, y, ex) in L.INTERACT:
        if 'bridge' in ex:
            bx, by, bw, _ = ex['bridge']
            bake(dict(kind='brick', cx=bx, y=by, w=bw), 999, name='Bridge')
    print('baked', n)


if __name__ == '__main__':
    main()
