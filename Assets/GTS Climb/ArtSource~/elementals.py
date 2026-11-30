"""Elemental NPCs restyled after the team's new rock guy: same body plan (floating head, scarf,
floating hands and feet, glowing cracks), recoloured per character.
  Flint       - rival: red-brown stone, ember cracks, mossy scarf, angry brows
  FlintScarf  - Flint after he forgives you: wears a red scarf like yours, no frown
  Pebble      - little sibling: sandstone, pink glow, yellow scarf, flower on top (shown at 75% size)
  Cinder      - ember spirit: flame body with two floating flame hands
"""
import math
import os
import numpy as np
from PIL import Image
from painter import Canvas, hexc

ROCK = '/home/claude/work/out/Rock/Idle'
NPC = '/home/claude/work/out/NPC'


def classify_color(c):
    r, g, b = c[:3]
    if b > 190 and g > 170 and r < 200:
        return 'glow'
    if r > 200 and g < 150 and b < 120:
        return 'scarf'
    if r > 240 and g > 240 and b > 240:
        return 'white'
    if r < 30 and g < 30 and b < 40:
        return 'outline'
    return 'stone'


def recolor(img, stone, glow, scarf, outline=None):
    a = np.array(img).copy()
    h, w = a.shape[:2]
    for y in range(h):
        for x in range(w):
            p = a[y, x]
            if p[3] == 0:
                continue
            k = classify_color(p)
            lum = int(p[:3].mean())
            if k == 'stone':
                idx = 0 if lum < 62 else 1 if lum < 95 else 2 if lum < 135 else 3
                a[y, x, :3] = hexc(stone[idx])[:3]
            elif k == 'glow':
                idx = 0 if lum < 170 else 1 if lum < 205 else 2
                a[y, x, :3] = hexc(glow[idx])[:3]
            elif k == 'scarf':
                a[y, x, :3] = hexc(scarf[0 if p[1] < 100 else 1])[:3]
            elif k == 'outline' and outline:
                a[y, x, :3] = hexc(outline)[:3]
    return Image.fromarray(a, 'RGBA')


def eyes(img):
    """Pixels of the glowing eyes: glow pixels in the head (top 15 rows), right half."""
    a = np.array(img)
    pts = []
    for y in range(0, 15):
        for x in range(16, 30):
            if a[y, x, 3] > 0 and classify_color(a[y, x]) == 'glow':
                pts.append((x, y))
    return pts


def save(name, frames):
    d = os.path.join(NPC, name)
    os.makedirs(d, exist_ok=True)
    for f in os.listdir(d):
        os.remove(os.path.join(d, f))
    for i, f in enumerate(frames):
        f.save(os.path.join(d, f'{name}_{i:02d}.png'))


def main():
    idle = [Image.open(f'{ROCK}/Idle_{i:02d}.png').convert('RGBA') for i in range(10)]

    # Flint (rival)
    stone = ['#3d2420', '#6a3e32', '#8a5a48', '#b07c64']
    ember = ['#e0561a', '#ff9a2a', '#ffd24a']
    flint, flint_kind = [], []
    for f in idle:
        e = eyes(f)
        im = recolor(f, stone, ember, ['#3f6e2e', '#6aa24a'])
        if e:
            ys = min(p[1] for p in e)
            xs = sorted(set(p[0] for p in e))
            # angry brows slanting down toward the middle
            d = Canvas(32, 32)
            d.img = im
            from PIL import ImageDraw
            d.d = ImageDraw.Draw(im)
            x0, x1 = xs[0], xs[-1]
            d.line([(x0 - 1, ys - 2), (x0 + 1, ys - 1)], hexc('#181823'))
            d.line([(x1 + 1, ys - 2), (x1 - 1, ys - 1)], hexc('#181823'))
        flint.append(im)
        flint_kind.append(recolor(f, stone, ember, ['#e95138', '#ff7852']))
    save('Flint', flint)
    save('FlintScarf', flint_kind)

    # Pebble (sibling) - sandstone + pink, with a flower
    peb = []
    for i, f in enumerate(idle):
        im = recolor(f, ['#5e5242', '#8e7e62', '#b0a07e', '#d4c4a0'], ['#ff6fae', '#ff9fcb', '#ffd6ea'], ['#e2b23a', '#f4d36a'])
        canvas = Image.new('RGBA', (32, 38), (0, 0, 0, 0))
        canvas.alpha_composite(im, (0, 6))
        bb = im.getbbox()
        top = 6 + bb[1]
        c = Canvas(32, 38)
        c.img = canvas
        from PIL import ImageDraw
        c.d = ImageDraw.Draw(canvas)
        sway = [0, 0, 1, 1, 0, 0, -1, -1, 0, 0][i]
        c.line([(14, top), (14 + sway, top - 4)], hexc('#3f8636'))
        c.rect(12 + sway, top - 7, 17 + sway, top - 4, hexc('#f28fb0'))
        c.px(14 + sway, top - 6, hexc('#f4e36a'))
        c.px(12 + sway, top - 7, (0, 0, 0, 0))
        c.px(16 + sway, top - 7, (0, 0, 0, 0))
        peb.append(canvas)
    save('Pebble', peb)

    # Cinder - ember spirit with floating flame hands (body plan borrowed from the rock guy)
    frames = []
    for f in range(8):
        c = Canvas(28, 26, seed=f)
        sway = [0, 1, 1, 0, 0, -1, -1, 0][f]
        bob = [0, 0, -1, -1, 0, 0, 1, 1][f]
        ox = 5
        c.poly([(ox + 3, 21 + bob), (ox + 2, 13 + bob), (ox + 5, 7 + bob), (ox + 8 + sway, 1 + bob), (ox + 10, 6 + bob),
                (ox + 13, 4 + (f % 2) + bob), (ox + 15, 12 + bob), (ox + 15, 21 + bob)], hexc('#fb5510'))
        c.poly([(ox + 5, 21 + bob), (ox + 4, 14 + bob), (ox + 7, 9 + bob), (ox + 9 + sway, 5 + bob), (ox + 11, 10 + bob),
                (ox + 13, 14 + bob), (ox + 13, 21 + bob)], hexc('#fd8d16'))
        c.poly([(ox + 7, 21 + bob), (ox + 6, 16 + bob), (ox + 9, 12 + bob), (ox + 11, 16 + bob), (ox + 11, 21 + bob)], hexc('#feeb4f'))
        c.rect(ox + 6, 15 + bob, ox + 8, 18 + bob, hexc('#2a1010'))
        c.rect(ox + 10, 15 + bob, ox + 12, 18 + bob, hexc('#2a1010'))
        c.px(ox + 6, 15 + bob, hexc('#ffffff'))
        c.px(ox + 10, 15 + bob, hexc('#ffffff'))
        # floating flame hands, bobbing out of phase like the rock guy's
        for side, ph in ((-1, 0.0), (1, 1.6)):
            hx = ox + 9 + side * 11
            hy = 15 + round(math.sin(f / 8 * math.tau + ph) * 1.5)
            c.poly([(hx - 2, hy + 3), (hx - 2, hy), (hx, hy - 3 - (f + (side > 0)) % 2), (hx + 2, hy), (hx + 2, hy + 3)], hexc('#fd8d16'))
            c.rect(hx - 1, hy, hx + 1, hy + 2, hexc('#feeb4f'))
        # little floating feet-embers
        for side in (-1, 1):
            c.rect(ox + 9 + side * 4 - 1, 23 + (f % 2), ox + 9 + side * 4 + 2, 25 + (f % 2), hexc('#e0561a'))
        img = c.img
        a = img.load()
        w, h = img.size
        mask = [[a[x, y][3] > 0 for y in range(h)] for x in range(w)]
        for x in range(w):
            for y in range(h):
                if mask[x][y]:
                    continue
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    nx, ny = x + dx, y + dy
                    if 0 <= nx < w and 0 <= ny < h and mask[nx][ny]:
                        a[x, y] = hexc('#5a1408')
                        break
        frames.append(img)
    save('Cinder', frames)

    # preview
    S = 5
    rows = [('Flint', 10), ('FlintScarf', 10), ('Pebble', 10), ('Cinder', 8)]
    sh = Image.new('RGBA', (10 * 40 * S // 1, len(rows) * 42 * S), (60, 70, 90, 255))
    for r, (n, k) in enumerate(rows):
        for i in range(k):
            im = Image.open(f'{NPC}/{n}/{n}_{i:02d}.png')
            sh.alpha_composite(im.resize((im.width * S, im.height * S), Image.NEAREST), (i * 40 * S // 1, r * 42 * S))
    sh.save('/home/claude/work/elementals.png')


if __name__ == '__main__':
    main()
