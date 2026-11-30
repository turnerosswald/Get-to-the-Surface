"""Animated overlays for the GTTS background + small ambient FX sprites.
Every overlay frame is a transparent PNG exactly covering a rectangle of the background
(in background pixels), so the game can lay it straight on top. A manifest
(overlays.json) records each overlay's rectangle, frame count and fps for the builder."""
import json
import math
import os
import random
from PIL import Image
from painter import Canvas, hexc

BG = '/home/claude/work/out/GTTS_Background_Final.png'
OUT = '/home/claude/work/out/Anim'
N = 12

manifest = []


def save_frames(name, frames, x, y, fps, sort=-90):
    d = os.path.join(OUT, name)
    os.makedirs(d, exist_ok=True)
    for i, f in enumerate(frames):
        f.save(os.path.join(d, f'{name}_{i:02d}.png'))
    manifest.append(dict(name=name, x=x, y=y, w=frames[0].width, h=frames[0].height,
                         frames=len(frames), fps=fps, sort=sort))


def is_lava(p):
    return p[0] >= 200 and p[2] <= 90 and p[3] > 0


def is_water(p):
    r, g, b = p[0], p[1], p[2]
    return b > r + 25 and b > 60 and r < 130


# ---------------------------------------------------------------- lava
def lava(bg):
    x0, y0, x1, y1 = 0, 3136, 480, 3600
    src = bg.crop((x0, y0, x1, y1))
    sp = src.load()
    w, h = src.size
    frames = []
    for f in range(N):
        ph = f / N * math.tau
        out = Image.new('RGBA', (w, h), (0, 0, 0, 0))
        op = out.load()
        for y in range(h):
            Y = y + y0
            for x in range(w):
                p = sp[x, y]
                if not is_lava(p):
                    continue
                if Y < 3225:   # the lake surface: rolling waves travel sideways
                    dx = round(4 * math.sin(ph + Y * 0.31 + x * 0.02))
                    dy = round(1.2 * math.sin(ph * 2 + x * 0.09))
                else:          # the lava body pours downward: a travelling wave in y, wobble in x
                    dx = round(2.5 * math.sin(ph + Y / 9.0))
                    dy = round(3.2 * math.sin(ph - Y / 7.0 + x / 31.0))
                sx, sy = x - dx, y - dy
                if 0 <= sx < w and 0 <= sy < h and is_lava(sp[sx, sy]):
                    q = sp[sx, sy]
                else:
                    q = p
                # bright pulse on the yellow streaks
                if q[1] > 200 and (math.sin(ph * 2 + x * 0.07 + Y * 0.05) > 0.6):
                    q = (255, 250, 170, 255)
                # rolling bright crests across the lake surface
                if Y < 3200 and Y % 7 == 3 and math.sin(x * 0.07 - ph * (1 + (Y % 3)) + Y * 1.7) > 0.72:
                    q = (255, 214, 80, 255) if q[1] < 200 else (255, 255, 210, 255)
                op[x, y] = (q[0], q[1], q[2], 255)
        frames.append(out)
    save_frames('LavaFlow', frames, x0, y0, fps=7, sort=-90)


# ---------------------------------------------------------------- waterfalls + pools
def column_flow(bg, box, speed, name, fps=10):
    x0, y0, x1, y1 = box
    src = bg.crop(box)
    sp = src.load()
    w, h = src.size
    cols = []
    for x in range(w):
        ys = [y for y in range(h) if is_water(sp[x, y])]
        cols.append((ys, [sp[x, y] for y in ys]))
    frames = []
    for f in range(N):
        out = Image.new('RGBA', (w, h), (0, 0, 0, 0))
        op = out.load()
        s = f * speed
        for x, (ys, colors) in enumerate(cols):
            n = len(ys)
            if n < 3:
                continue
            for i, y in enumerate(ys):
                op[x, y] = colors[(i - s) % n]
            # bright streaks sliding down this column (only some columns, so it shimmers)
            rnd = (x * 7919) % 97
            if rnd % 3 == 0 and n > 8:
                L = 4 + rnd % 7
                spd = 4 + rnd % 3
                for k in range(1 + n // 40):
                    head = int((rnd * 5 + k * (n // max(1, 1 + n // 40)) + f * n / N) % n)
                    for j in range(L):
                        idx = head - j
                        if 0 <= idx < n:
                            op[x, ys[idx]] = (225, 250, 255, 255) if j == 0 else (150, 225, 240, 255)
        frames.append(out)
    save_frames(name, frames, x0, y0, fps=fps, sort=-89)


def row_flow(bg, box, name, speeds, fps=8, only_water=True):
    x0, y0, x1, y1 = box
    src = bg.crop(box)
    sp = src.load()
    w, h = src.size
    frames = []
    for f in range(N):
        out = Image.new('RGBA', (w, h), (0, 0, 0, 0))
        op = out.load()
        for y in range(h):
            xs = [x for x in range(w) if (is_water(sp[x, y]) or not only_water)]
            n = len(xs)
            if n < 4:
                continue
            colors = [sp[x, y] for x in xs]
            sp_ = speeds[y % len(speeds)]
            s = f * sp_
            for i, x in enumerate(xs):
                op[x, y] = colors[(i - s) % n]
        frames.append(out)
    save_frames(name, frames, x0, y0, fps=fps, sort=-89)


def ocean_surface(bg):
    # rows of the sea surface sheen (painted band at ~1100-1118)
    x0, y0, x1, y1 = 0, 1098, 480, 1120
    src = bg.crop((x0, y0, x1, y1))
    sp = src.load()
    w, h = src.size
    frames = []
    for f in range(N):
        out = Image.new('RGBA', (w, h), (0, 0, 0, 0))
        op = out.load()
        for y in range(h):
            d = (1 if y % 2 else -1) * (2 if y % 3 else 1)
            for x in range(w):
                if not is_water(sp[x, y]):
                    continue
                sx = (x - d * f * 2 + w * 10) % w
                q = sp[sx, y] if is_water(sp[sx, y]) else sp[x, y]
                if 5 <= y <= 9 and math.sin((x + f * 4) * 0.21) + math.sin((x - f * 3) * 0.07) > 1.45:
                    q = (235, 252, 255, 255)
                op[x, y] = q
        frames.append(out)
    save_frames('OceanSurface', frames, x0, y0, fps=6, sort=-89)


def caustics():
    """Soft wavy light lines just under the sea surface."""
    w, h = 480, 90
    frames = []
    for f in range(N):
        c = Canvas(w, h, seed=3)
        ph = f / N * math.tau
        for k in range(14):
            y = 6 + k * 6
            for x in range(0, w, 2):
                v = math.sin(x * 0.05 + ph + k * 1.3) + math.sin(x * 0.021 - ph * 2 + k)
                if v > 1.15:
                    a = int(70 * (1 - k / 14))
                    c.px(x, y + round(2 * math.sin(x * 0.08 + ph)), (190, 235, 255, a))
                    c.px(x + 1, y + round(2 * math.sin(x * 0.08 + ph)), (190, 235, 255, a))
        frames.append(c.img)
    save_frames('Caustics', frames, 0, 1116, fps=6, sort=-88)


# ---------------------------------------------------------------- small sprites
def sprite_dir(name):
    d = os.path.join(OUT, '..', 'FX', name)
    os.makedirs(d, exist_ok=True)
    return d


def save_sprite(name, frames):
    d = sprite_dir(name)
    for i, f in enumerate(frames):
        f.save(os.path.join(d, f'{name}_{i:02d}.png'))


def lava_splash():
    frames = []
    for f in range(6):
        c = Canvas(20, 20, seed=5)
        t = f / 5
        drops = [(-5, 9), (-2, 12), (2, 13), (5, 9), (0, 15)]
        for (vx, vy) in drops:
            x = 10 + vx * t * 1.4
            y = 19 - (vy * t - 14 * t * t)
            if y < 19:
                col = hexc('#feeb4f') if f < 3 else hexc('#fd8d16')
                c.rect(x, y, x + 2, y + 2, col)
                c.px(x, y + 2, hexc('#fb5510'))
        # base bulge
        rb = [4, 6, 5, 3, 2, 0][f]
        if rb:
            c.ellipse(10 - rb, 18 - rb * 0.5, 10 + rb, 20, hexc('#fd8d16'))
            c.ellipse(10 - rb * 0.6, 18 - rb * 0.4, 10 + rb * 0.4, 19, hexc('#fed534'))
        frames.append(c.img)
    save_sprite('LavaSplash', frames)


def kelp_frames(name, height, col, col_l, seed):
    rng = random.Random(seed)
    frames = []
    w = 26
    for f in range(6):
        c = Canvas(w, height + 2, seed=seed)
        ph = f / 6 * math.tau
        base = height + 1
        pl, pr = [], []
        for i in range(0, height, 3):
            t = i / height
            xx = w / 2 + math.sin(ph + t * 3.2) * 5 * t
            wd = 3.2 * (1 - t * 0.6)
            pl.append((xx - wd, base - i))
            pr.append((xx + wd, base - i))
        c.poly(pl + pr[::-1], col)
        for i in range(6, height - 4, 8):
            t = i / height
            xx = w / 2 + math.sin(ph + t * 3.2) * 5 * t
            side = 1 if (i // 8) % 2 else -1
            c.poly([(xx, base - i), (xx + side * 8, base - i - 5 + math.sin(ph + i) * 1.5), (xx + side * 3, base - i - 1)], col_l)
        frames.append(c.img)
    save_sprite(name, frames)


def cloud_sprites():
    tones = (hexc('#a9cfe9'), hexc('#dcedf8'), hexc('#f6fcff'))
    for i, (w, h) in enumerate([(70, 14), (110, 18), (50, 10), (90, 16)]):
        c = Canvas(w + 50, h * 2 + 6, seed=40 + i)
        c.cloud((w + 50) / 2, h * 2 + 4, w, h, tones)
        bb = c.img.getbbox()
        save_sprite(f'Cloud{i}', [c.img.crop(bb)])


def particles():
    def one(name, draws, w, h):
        frames = []
        for dr in draws:
            c = Canvas(w, h)
            dr(c)
            frames.append(c.img)
        save_sprite(name, frames)

    one('Ember', [lambda c: (c.rect(0, 0, 2, 2, hexc('#feeb4f')), c.px(1, 1, hexc('#fd8d16'))),
                  lambda c: (c.rect(0, 0, 2, 2, hexc('#fd8d16')), c.px(0, 0, hexc('#fed534')))], 2, 2)
    one('Bubble', [lambda c: (c.rect(1, 0, 3, 1, hexc('#bfeaff')), c.rect(0, 1, 1, 3, hexc('#bfeaff')),
                              c.rect(3, 1, 4, 3, hexc('#8fcbe8')), c.rect(1, 3, 3, 4, hexc('#8fcbe8')),
                              c.px(1, 1, hexc('#ffffff')))], 4, 4)
    one('BubbleSmall', [lambda c: (c.rect(0, 0, 2, 2, hexc('#9fdcf5')), c.px(0, 0, hexc('#ffffff')))], 2, 2)
    one('Snow', [lambda c: c.rect(0, 0, 2, 2, hexc('#ffffff')),
                 lambda c: (c.px(0, 0, hexc('#ffffff')), c.px(1, 1, hexc('#dff4ff')))], 2, 2)
    one('Drip', [lambda c: (c.rect(0, 0, 1, 3, hexc('#6fabc0')), c.px(0, 2, hexc('#bfeaff')))], 1, 3)
    one('Dust', [lambda c: c.px(0, 0, (230, 220, 200, 200))], 1, 1)
    one('Firefly', [lambda c: (c.px(1, 1, hexc('#fff6a0')), c.px(0, 1, (255, 230, 90, 140)), c.px(2, 1, (255, 230, 90, 140)),
                               c.px(1, 0, (255, 230, 90, 140)), c.px(1, 2, (255, 230, 90, 140)))], 3, 3)
    one('Twinkle', [lambda c: c.px(2, 2, hexc('#ffffff')),
                    lambda c: (c.px(2, 2, hexc('#ffffff')), c.px(1, 2, hexc('#9fc4ff')), c.px(3, 2, hexc('#9fc4ff')),
                               c.px(2, 1, hexc('#9fc4ff')), c.px(2, 3, hexc('#9fc4ff'))),
                    lambda c: (c.px(2, 2, hexc('#ffffff')), c.rect(0, 2, 5, 3, hexc('#9fc4ff')), c.rect(2, 0, 3, 5, hexc('#9fc4ff')),
                               c.px(2, 2, hexc('#ffffff')))], 5, 5)
    one('Spark', [lambda c: (c.rect(0, 0, 3, 1, hexc('#fff4c4')), c.px(1, 0, hexc('#ffffff'))),
                  lambda c: (c.rect(0, 0, 2, 1, hexc('#9ff2ff')))], 3, 1)
    one('Spray', [lambda c: c.px(0, 0, (220, 245, 255, 220))], 1, 1)


def fish_and_birds():
    for name, body, fin in [('FishA', '#f2cc55', '#e08a3a'), ('FishB', '#8fd0ff', '#4a74c8')]:
        frames = []
        for f in range(2):
            c = Canvas(11, 7)
            c.ellipse(2, 1, 9, 5, hexc(body))
            c.px(8, 2, hexc('#1a1a2a'))
            tail = [(0, 1), (2, 3), (0, 5)] if f == 0 else [(0, 2), (2, 3), (0, 4)]
            c.poly(tail, hexc(fin))
            c.px(5, 1, hexc(fin))
            frames.append(c.img)
        save_sprite(name, frames)
    frames = []
    for f in range(2):
        c = Canvas(11, 7)
        col = hexc('#2b2f44')
        c.rect(4, 3, 8, 5, col)
        c.px(8, 3, hexc('#e0a040'))
        if f == 0:
            c.line([(4, 3), (1, 0)], col)
            c.line([(7, 3), (10, 0)], col)
        else:
            c.line([(4, 4), (0, 5)], col)
            c.line([(7, 4), (10, 5)], col)
        frames.append(c.img)
    save_sprite('Bird', frames)


def motion_sprites():
    # churning foam where a waterfall lands (6 frames)
    fr = []
    for f in range(6):
        c = Canvas(44, 18, seed=f)
        for k in range(9):
            x = 4 + k * 4.5 + math.sin(f * 1.1 + k) * 2
            r = 3 + (k * 7 + f * 3) % 4
            y = 12 - abs(math.sin(f / 6 * math.tau + k)) * 6
            c.ellipse(x - r, y - r, x + r, y + r * 0.8, hexc('#e6fbff') if (k + f) % 3 else hexc('#a9e4f2'))
        for k in range(6):
            c.px((k * 11 + f * 5) % 44, 2 + (k * 3 + f) % 6, hexc('#ffffff'))
        c.rect(0, 15, 44, 18, hexc('#9fdcf0'))
        fr.append(c.img)
    save_sprite('Foam', fr)
    # ripple ring on pools
    fr = []
    for f in range(6):
        c = Canvas(26, 8)
        r = 3 + f * 2
        a = int(230 * (1 - f / 6))
        c.d.ellipse([13 - r, 4 - r * 0.3, 13 + r, 4 + r * 0.3], outline=(200, 245, 255, a))
        fr.append(c.img)
    save_sprite('Ripple', fr)
    # lava bubble swelling and popping
    fr = []
    for f in range(7):
        c = Canvas(14, 12)
        if f < 5:
            r = 1.5 + f * 1.1
            c.ellipse(7 - r, 11 - r * 1.6, 7 + r, 11, hexc('#fd8d16'))
            c.ellipse(7 - r * 0.6, 11 - r * 1.4, 7 + r * 0.2, 11 - r * 0.6, hexc('#feeb4f'))
        else:
            for k in range(5):
                ang = math.pi * (0.15 + 0.7 * k / 4)
                d = 3 + (f - 5) * 3
                c.rect(7 + math.cos(ang) * d, 9 - math.sin(ang) * d, 9 + math.cos(ang) * d, 11 - math.sin(ang) * d, hexc('#feeb4f'))
        fr.append(c.img)
    save_sprite('LavaBubble', fr)
    # droplets for arc bursts
    c = Canvas(3, 3); c.rect(0, 0, 3, 3, hexc('#9fdcf5')); c.px(0, 0, hexc('#ffffff')); save_sprite('WaterDrop', [c.img])
    c = Canvas(3, 3); c.rect(0, 0, 3, 3, hexc('#fd8d16')); c.px(0, 0, hexc('#feeb4f')); save_sprite('LavaDrop', [c.img])
    # campfire / torch flame (replaces FedAssets FireAnim, which isn't on this branch)
    fr = []
    for f in range(6):
        c = Canvas(12, 16, seed=f)
        sw = [0, 1, 0, -1, 0, 1][f]
        h = [14, 15, 13, 15, 14, 13][f]
        c.poly([(1, 15), (2, 9), (4 + sw, 16 - h), (6, 6), (8 + sw, 16 - h + 2), (10, 9), (11, 15)], hexc('#fb5510'))
        c.poly([(3, 15), (4, 10), (6 + sw, 16 - h + 4), (8, 10), (9, 15)], hexc('#fd8d16'))
        c.poly([(4, 15), (5, 12), (6 + sw, 16 - h + 7), (7, 12), (8, 15)], hexc('#feeb4f'))
        if f % 2:
            c.px(6 + sw * 2, 16 - h - 1, hexc('#fed534'))
        fr.append(c.img)
    save_sprite('Flame', fr)


def main():
    bg = Image.open(BG).convert('RGBA')
    lava(bg)
    # water flowing from the ocean down through the ice, ruins, cave and the crack
    column_flow(bg, (124, 1000, 174, 1112), 2, 'FallSinkhole')
    column_flow(bg, (30, 1600, 170, 2030), 2, 'FallIce')
    column_flow(bg, (0, 2030, 270, 2422), 3, 'FallRuins')
    column_flow(bg, (150, 2440, 330, 2828), 3, 'FallCave')
    column_flow(bg, (205, 2846, 290, 3140), 2, 'FallCrack')
    row_flow(bg, (0, 2420, 480, 2446), 'PoolRuins', speeds=[1, -2, 2, -1])
    row_flow(bg, (40, 2828, 440, 2850), 'PoolCave', speeds=[2, -1, 1, -2])
    ocean_surface(bg)
    caustics()
    lava_splash()
    kelp_frames('KelpGreen', 70, hexc('#2f8a4a'), hexc('#45a85c'), 1)
    kelp_frames('KelpTall', 110, hexc('#367d3a'), hexc('#4f9a4a'), 2)
    kelp_frames('KelpBrown', 60, hexc('#8a4f26'), hexc('#a8683a'), 3)
    cloud_sprites()
    particles()
    fish_and_birds()
    motion_sprites()
    with open(os.path.join(OUT, 'overlays.json'), 'w') as fh:
        json.dump(manifest, fh, indent=1)
    print(json.dumps(manifest, indent=0))


if __name__ == '__main__':
    main()
