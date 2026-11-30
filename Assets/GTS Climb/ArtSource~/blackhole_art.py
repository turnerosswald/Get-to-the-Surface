"""v9 ending: the black hole - event horizon with a photon ring, a spinning accretion disk split into a back half
(behind the hole) and a front half (in front of it), a lensed arc over the top, and little debris sparks."""
import math
import numpy as np
from PIL import Image

OUT = '/home/claude/work/out/BlackHole'
PAL = [(40, 10, 30), (110, 24, 30), (190, 60, 30), (240, 120, 40), (255, 190, 90), (255, 235, 180), (255, 255, 240)]


def col(v, a=255):
    v = max(0.0, min(0.999, v))
    return (*PAL[int(v * len(PAL))], a)


# --- core: black disk + thin bright photon ring + soft lensing glow (and the bent light arc above)
S = 96
core = Image.new('RGBA', (S, S), (0, 0, 0, 0))
px = core.load()
c = S / 2 - 0.5
for y in range(S):
    for x in range(S):
        dx, dy = x - c, y - c
        r = math.hypot(dx, dy)
        if r < 20:
            px[x, y] = (0, 0, 0, 255)
        elif r < 22.5:
            px[x, y] = col(0.95 - (r - 20) * 0.08)
        elif r < 40:
            k = (40 - r) / 17.5
            # dithered glow, stronger at the top (lensed light from the disk behind)
            top = max(0.0, -dy / r)
            a = k * (0.35 + 0.5 * top)
            if (x + y) % 2 == 0 and a > 0.12:
                px[x, y] = col(0.45 + 0.4 * a, int(255 * min(1, a * 1.4)))
core.save(f'{OUT}/Core.png')

# --- disk: ellipse ring, spun over 8 frames, back (upper) and front (lower) halves
W, H = 200, 64
for f in range(8):
    back = Image.new('RGBA', (W, H), (0, 0, 0, 0))
    front = Image.new('RGBA', (W, H), (0, 0, 0, 0))
    pb, pf = back.load(), front.load()
    cx, cy = W / 2 - 0.5, H / 2 - 0.5
    for y in range(H):
        for x in range(W):
            dx = (x - cx) / (W / 2)
            dy = (y - cy) / (H / 2)
            r = math.hypot(dx, dy)
            if 0.3 < r < 1.0:
                ang = math.atan2(dy, dx)
                # bright streaks that travel around (spin), hotter near the inside, Doppler-bright on the left
                streak = 0.5 + 0.5 * math.sin(ang * 5 - f * (2 * math.pi / 8) + r * 9)
                heat = (1 - (r - 0.3) / 0.7)
                dopp = 0.15 * (-dx)
                v = 0.25 + 0.55 * heat + 0.2 * streak + dopp
                a = int(255 * min(1, (1 - abs(r - 0.62) / 0.38) * 1.6))
                if a < 40 or ((x + y + f) % 3 == 0 and v < 0.45):
                    continue
                p = col(v, a)
                if dy < 0:
                    pb[x, y] = p
                else:
                    pf[x, y] = p
    back.save(f'{OUT}/DiskBack_{f}.png')
    front.save(f'{OUT}/DiskFront_{f}.png')

# --- debris sparks
for k, (sz, cc) in enumerate([(3, (255, 220, 150)), (4, (255, 160, 70)), (2, (255, 255, 230))]):
    im = Image.new('RGBA', (sz + 2, sz + 2), (0, 0, 0, 0))
    for y in range(sz):
        for x in range(sz):
            im.putpixel((x + 1, y + 1), (*cc, 255))
    im.save(f'{OUT}/Spark_{k}.png')

# preview
prev = Image.new('RGBA', (W, 120), (8, 8, 26, 255))
prev.alpha_composite(Image.open(f'{OUT}/DiskBack_0.png'), (0, 28))
prev.alpha_composite(core, (W // 2 - S // 2, 60 - S // 2))
prev.alpha_composite(Image.open(f'{OUT}/DiskFront_0.png'), (0, 28))
prev.resize((W * 3, 360), Image.NEAREST).save('/home/claude/work/v5/blackhole_preview.png')
print('ok')
