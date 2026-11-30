"""Every NPC is now an elemental built on the main rock guy's model (same body plan, same idle
animation), made distinct with its own stone/glow colours, crack pattern and apparel.
Frames are 32 x 40 (8 px headroom for hats), pivot bottom-centre, 32 px = 1 unit."""
import math
import os
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage
from painter import hexc

ROCK = '/home/claude/work/out/Rock/Idle'
NPC = '/home/claude/work/out/NPC'
OUTL = hexc('#181823')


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


def head_box(img):
    a = np.array(img)[:, :, 3] > 0
    lab, k = ndimage.label(a, structure=np.ones((3, 3)))
    best = None
    for j in range(1, k + 1):
        ys, xs = np.nonzero(lab == j)
        if ys.max() <= 16 and len(xs) > 120:
            best = (xs.min(), ys.min(), xs.max(), ys.max())
    return best or (6, 1, 27, 12)


def recolor(img, stone, glow, scarf):
    a = np.array(img).copy()
    for y in range(a.shape[0]):
        for x in range(a.shape[1]):
            p = a[y, x]
            if p[3] == 0:
                continue
            k = classify_color(p)
            lum = int(p[:3].mean())
            if k == 'stone':
                a[y, x, :3] = hexc(stone[0 if lum < 62 else 1 if lum < 95 else 2 if lum < 135 else 3])[:3]
            elif k == 'glow':
                a[y, x, :3] = hexc(glow[0 if lum < 170 else 1 if lum < 205 else 2])[:3]
            elif k == 'scarf':
                if scarf is None:
                    a[y, x, :3] = hexc(stone[1])[:3]
                else:
                    a[y, x, :3] = hexc(scarf[0 if p[1] < 100 else 1])[:3]
    return Image.fromarray(a, 'RGBA')


class Px:
    """Tiny drawing helper on a 32x40 frame; (0,0) is top-left of the 40-tall canvas."""

    def __init__(self, img):
        self.img = img
        self.d = ImageDraw.Draw(img)

    def r(self, x0, y0, x1, y1, c):
        self.d.rectangle([x0, y0, x1, y1], fill=hexc(c) if isinstance(c, str) else c)

    def p(self, x, y, c):
        if 0 <= x < self.img.width and 0 <= y < self.img.height:
            self.img.putpixel((int(x), int(y)), hexc(c) if isinstance(c, str) else c)

    def line(self, pts, c):
        self.d.line(pts, fill=hexc(c) if isinstance(c, str) else c)

    def poly(self, pts, c):
        self.d.polygon(pts, fill=hexc(c) if isinstance(c, str) else c)


def outline_new(img, before):
    """Add the dark outline around pixels that were added by apparel (not around the body)."""
    a = img.load()
    b = before.load()
    w, h = img.size
    add = [[a[x, y][3] > 0 and b[x, y][3] == 0 for y in range(h)] for x in range(w)]
    solid = [[a[x, y][3] > 0 for y in range(h)] for x in range(w)]
    for x in range(w):
        for y in range(h):
            if solid[x][y]:
                continue
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if 0 <= nx < w and 0 <= ny < h and add[nx][ny]:
                    a[x, y] = OUTL
                    break
    return img


# ------------------------------------------------------------------ apparel (head box = hx0, hy0, hx1, hy1 in 40-tall canvas)
def cracks(c, hb, col, pattern):
    x0, y0, x1, y1 = hb
    for (ax, ay, bx, by) in pattern:
        c.line([(x0 + ax, y0 + ay), (x0 + bx, y0 + by)], col)


def top_hat(c, hb, f):
    x0, y0, x1, y1 = hb
    cx = (x0 + x1) // 2
    c.r(cx - 7, y0 - 1, cx + 7, y0, '#1e1e2a')
    c.r(cx - 5, y0 - 8, cx + 5, y0 - 1, '#2a2a3a')
    c.r(cx - 5, y0 - 3, cx + 5, y0 - 2, '#a8443a')
    c.p(cx - 4, y0 - 7, '#4a4a5e')


def monocle(c, hb, f, eye_x):
    x0, y0, x1, y1 = hb
    ey = y0 + 5
    c.d.ellipse([eye_x - 2, ey - 2, eye_x + 2, ey + 2], outline=hexc('#e2b23a'))
    c.line([(eye_x + 2, ey + 1), (eye_x + 3, ey + 7)], '#e2b23a')


def bow_tie(c, hb, f):
    x0, y0, x1, y1 = hb
    cx = (x0 + x1) // 2 - 1
    y = y1 + 2
    c.poly([(cx - 4, y - 2), (cx, y), (cx - 4, y + 2)], '#2a2a3a')
    c.poly([(cx + 4, y - 2), (cx, y), (cx + 4, y + 2)], '#2a2a3a')
    c.p(cx, y, '#a8443a')


def flame_hair(c, hb, f):
    x0, y0, x1, y1 = hb
    for k, x in enumerate(range(x0 + 3, x1 - 1, 4)):
        h = 4 + ((k + f) % 3) * 2
        c.poly([(x - 2, y0 + 1), (x + 2, y0 + 1), (x + (1 if (k + f) % 2 else -1), y0 - h)], '#fb5510')
        c.poly([(x - 1, y0 + 1), (x + 1, y0 + 1), (x, y0 - h + 3)], '#feeb4f')


def crystals(c, hb, f):
    x0, y0, x1, y1 = hb
    for (dx, h, col) in [(4, 6, '#b07cff'), (9, 9, '#d6b8ff'), (14, 5, '#8a5ad8')]:
        x = x0 + dx
        c.poly([(x - 2, y0 + 1), (x + 2, y0 + 1), (x, y0 - h)], col)
        c.line([(x, y0), (x, y0 - h + 2)], '#f2e8ff')


def headband_chip(c, hb, f):
    x0, y0, x1, y1 = hb
    c.r(x0 + 1, y0 + 2, x1 - 1, y0 + 3, '#2a2a3a')
    c.poly([(x0, y0 + 2), (x0 - 4, y0 + 1 + (f % 2)), (x0 - 4, y0 + 4 + (f % 2)), (x0, y0 + 4)], '#2a2a3a')
    # chipped corner
    c.poly([(x1 - 3, y0 - 1), (x1 + 1, y0 - 1), (x1 + 1, y0 + 3)], (0, 0, 0, 0))


def bandage(c, hb, f):
    x0, y0, x1, y1 = hb
    c.r(x0 + 4, y0 + 2, x0 + 8, y0 + 4, '#e8d8b0')
    c.p(x0 + 5, y0 + 3, '#c8b890')
    c.p(x0 + 7, y0 + 3, '#c8b890')


def beard_crown(c, hb, f):
    x0, y0, x1, y1 = hb
    cx = (x0 + x1) // 2 + 2
    # crown
    c.r(x0 + 3, y0 - 2, x1 - 3, y0, '#e2b23a')
    for x in range(x0 + 3, x1 - 2, 4):
        c.poly([(x, y0 - 2), (x + 2, y0 - 2), (x + 1, y0 - 5)], '#e2b23a')
    c.p(cx, y0 - 1, '#4ae0ff')
    # long stone beard
    c.poly([(cx - 6, y1 - 1), (cx + 7, y1 - 1), (cx + 4, y1 + 9 + (f % 2)), (cx, y1 + 12), (cx - 3, y1 + 8)], '#d8cfb4')
    c.line([(cx, y1 + 1), (cx, y1 + 9)], '#b8ae94')


def seaweed_shell(c, hb, f):
    x0, y0, x1, y1 = hb
    # shell backpack (behind, left)
    c.d.ellipse([x0 - 6, y1 - 1, x0 + 6, y1 + 11], fill=hexc('#3f6a4a'))
    c.d.ellipse([x0 - 4, y1 + 1, x0 + 4, y1 + 8], fill=hexc('#4f845a'))
    c.line([(x0 - 3, y1 + 4), (x0 + 3, y1 + 4)], '#355a3e')
    # seaweed hair
    for k, x in enumerate(range(x0 + 2, x1 - 1, 3)):
        sway = math.sin(f / 10 * math.tau + k) * 1.5
        c.line([(x, y0 + 1), (x + sway, y0 - 3), (x + sway * 2, y0 - 6 + (k % 2) * 2)], '#2f8a4a')
    # barnacles
    for (dx, dy) in [(3, 6), (6, 9), (15, 3)]:
        c.p(x0 + dx, y0 + dy, '#e8e0c8')


def goggles_coat(c, hb, f, body_top):
    x0, y0, x1, y1 = hb
    # lab coat over the torso
    c.poly([(x0 + 2, body_top), (x1 - 2, body_top), (x1, body_top + 11), (x0, body_top + 11)], '#eef0f2')
    c.line([(x0 + 10, body_top), (x0 + 10, body_top + 11)], '#b8bcc6')
    c.r(x0 + 3, body_top + 5, x0 + 5, body_top + 7, '#4a7ac8')   # pocket pen
    # goggles strapped on the forehead
    c.r(x0 + 1, y0 + 1, x1 - 1, y0 + 2, '#3a3a3a')
    c.d.ellipse([x0 + 6, y0 - 2, x0 + 11, y0 + 3], fill=hexc('#8fd0ff'), outline=hexc('#3a3a3a'))
    c.d.ellipse([x0 + 12, y0 - 2, x0 + 17, y0 + 3], fill=hexc('#8fd0ff'), outline=hexc('#3a3a3a'))
    c.p(x0 + 7, y0 - 1, '#ffffff')
    # wild white hair tuft
    c.poly([(x0 + 1, y0 + 1), (x0 - 2, y0 - 3), (x0 + 3, y0 - 1), (x0 + 3, y0 - 5), (x0 + 6, y0)], '#f2f2f2')


def aviator(c, hb, f, body_top):
    x0, y0, x1, y1 = hb
    # leather cap
    c.poly([(x0 + 1, y0 + 3), (x0 + 2, y0 - 2), (x1 - 4, y0 - 3), (x1, y0 + 1), (x1, y0 + 3)], '#7a5634')
    c.r(x0 - 1, y0 + 3, x0 + 2, y0 + 9, '#7a5634')   # ear flap
    c.d.ellipse([x1 - 9, y0 - 2, x1 - 3, y0 + 3], fill=hexc('#8fd0ff'), outline=hexc('#3a2a1a'))
    # long white scarf streaming behind
    wave = [0, 1, 2, 1, 0, -1, -2, -1, 0, 1][f % 10]
    c.poly([(x0 + 2, body_top), (x0 - 9, body_top + 1 + wave), (x0 - 12, body_top + 4 + wave), (x0 + 2, body_top + 3)], '#f6f6f6')


def flower(c, hb, f):
    x0, y0, x1, y1 = hb
    sway = [0, 0, 1, 1, 0, 0, -1, -1, 0, 0][f % 10]
    x = x0 + 8
    c.line([(x, y0), (x + sway, y0 - 4)], '#3f8636')
    c.r(x - 2 + sway, y0 - 7, x + 2 + sway, y0 - 4, '#f28fb0')
    c.p(x + sway, y0 - 6, '#f4e36a')


# ------------------------------------------------------------------ characters
CAST = {
    # name: (stone ramp dark->light, glow ramp, scarf or None, crack pattern, apparel list, scale note)
    'Cinder':     (['#241c20', '#3a2c30', '#56424a', '#76606a'], ['#e0561a', '#ff9a2a', '#ffd24a'], None,
                   [(3, 7, 7, 10), (12, 8, 15, 11)], ['flame']),
    'Pip':        (['#3a2a4a', '#5a4470', '#7a609a', '#a088c0'], ['#b07cff', '#d6b8ff', '#f2e8ff'], ['#2f8a8a', '#4fb0b0'],
                   [(5, 3, 8, 7), (8, 7, 6, 10)], ['crystals']),
    'Flint':      (['#3d2420', '#6a3e32', '#8a5a48', '#b07c64'], ['#e0561a', '#ff9a2a', '#ffd24a'], ['#3f6e2e', '#6aa24a'],
                   [(2, 4, 6, 8), (6, 8, 4, 11), (14, 9, 17, 11)], ['headband', 'brows']),
    'FlintScarf': (['#3d2420', '#6a3e32', '#8a5a48', '#b07c64'], ['#e0561a', '#ff9a2a', '#ffd24a'], ['#e95138', '#ff7852'],
                   [(2, 4, 6, 8), (6, 8, 4, 11), (14, 9, 17, 11)], ['bandage']),
    'Archivist':  (['#5b4e2c', '#958355', '#b0a070', '#d4c49a'], ['#1fa8c8', '#4ae0ff', '#c8fbff'], None,
                   [(2, 3, 5, 9), (9, 1, 11, 5), (15, 6, 18, 10)], ['crown_beard']),
    'Flopsworth': (['#2e4a5e', '#4a7390', '#6f9cb8', '#a8cde0'], ['#c8f4ff', '#e8fbff', '#ffffff'], None,
                   [(4, 4, 8, 6)], ['top_hat', 'monocle', 'bow_tie']),
    'Shell':      (['#2a3a34', '#435a4c', '#5f7a66', '#86a08a'], ['#1fb8a8', '#4ae0c8', '#c8fff0'], None,
                   [(3, 5, 6, 9)], ['seaweed']),
    'Pebble':     (['#5e5242', '#8e7e62', '#b0a07e', '#d4c4a0'], ['#ff6fae', '#ff9fcb', '#ffd6ea'], ['#e2b23a', '#f4d36a'],
                   [], ['flower']),
    'Marrow':     (['#6e6e72', '#9a9aa0', '#bcbcc2', '#dcdce2'], ['#4fd86a', '#8ff0a0', '#d8ffe0'], None,
                   [(3, 8, 6, 10)], ['coat']),
    # v6: the annoying ones on the fastest route up
    'Chip':       (['#4a3a2a', '#6e563c', '#94764f', '#bc9c70'], ['#ff8c3a', '#ffb066', '#ffe0b0'], ['#3a7ad8', '#5a9cff'],
                   [(4, 6, 7, 9)], ['headband', 'bow_tie']),
    'Gravelle':   (['#4a4448', '#6e666c', '#948a90', '#bab0b6'], ['#ff5fa0', '#ff90c0', '#ffd0e4'], ['#8a3ad8', '#ab6cff'],
                   [(10, 4, 13, 7)], ['flower', 'monocle']),
    'Mica':       (['#3c4a5a', '#58708a', '#7c98b4', '#a8c4dc'], ['#ffe14a', '#fff08a', '#fffbd0'], None,
                   [(3, 3, 6, 6), (12, 9, 15, 11)], ['crystals', 'bow_tie']),
    'Rubble':     (['#40342c', '#5e4c40', '#806858', '#a48a76'], ['#e0561a', '#ff9a2a', '#ffd24a'], ['#5a5a5a', '#7c7c7c'],
                   [(2, 4, 6, 8), (8, 2, 10, 6), (13, 8, 17, 11), (5, 9, 8, 12)], ['bandage', 'brows']),
    'Slate':      (['#2c3238', '#46505a', '#64707c', '#8a96a2'], ['#3ad8b0', '#7af0d0', '#d0fff0'], ['#d8a83a', '#f0cc6a'],
                   [(6, 5, 9, 8)], ['top_hat']),
    # v7: helpers
    'Ash':        (['#3a3434', '#565050', '#767070', '#9a9494'], ['#ff7a3a', '#ffa86a', '#ffe0c0'], ['#c84a2a', '#e86a48'],
                   [(5, 4, 8, 8)], ['goggles_only']),
    'Tuff':       (['#4a3828', '#6a5038', '#8c6c4c', '#b08e6a'], ['#ff5a2a', '#ff8a5a', '#ffc0a0'], None,
                   [(2, 6, 6, 9), (13, 3, 16, 6)], ['brows', 'headband']),
    'Quartz':     (['#6a6a80', '#9090a8', '#b8b8d0', '#e0e0f4'], ['#ff9adf', '#ffc0ec', '#fff0fa'], ['#7ac0ff', '#a6d6ff'],
                   [(8, 2, 10, 6)], ['crystals', 'flower']),
    # v7: the family (built normally, then frozen + posed by family_art.py)
    'Mother':     (['#4e3a40', '#74565e', '#987880', '#c09ca4'], ['#ff6fae', '#ff9fcb', '#ffd6ea'], ['#8a2a4a', '#b04468'],
                   [(4, 5, 7, 8)], ['flower']),
    'Father':     (['#3a3a2e', '#5a5a46', '#7c7c62', '#a2a284'], ['#e0a01a', '#ffc04a', '#ffe08a'], None,
                   [(3, 3, 6, 7), (13, 7, 16, 10)], ['crown_beard']),
    'Shale':      (['#2e3a44', '#465866', '#64788a', '#8aa0b2'], ['#4ad0ff', '#8ae4ff', '#d0f6ff'], ['#4a4a8a', '#6a6ab0'],
                   [(6, 4, 9, 7)], ['bow_tie']),
    'Gale':       (['#6a6480', '#8e88a8', '#b4aecc', '#dcd8ee'], ['#6ab8ff', '#9fd4ff', '#e0f2ff'], None,
                   [(6, 2, 9, 5), (14, 8, 16, 11)], ['aviator']),
}


def build(name, spec, idle):
    stone, glow, scarf, crack, wear = spec
    frames = []
    for f, base in enumerate(idle):
        img = Image.new('RGBA', (32, 40), (0, 0, 0, 0))
        img.alpha_composite(recolor(base, stone, glow, scarf), (0, 8))
        hb0 = head_box(base)
        hb = (hb0[0], hb0[1] + 8, hb0[2], hb0[3] + 8)
        before = img.copy()
        c = Px(img)
        cracks(c, hb, glow[1], crack)
        body_top = hb[3] + 2
        eye_x = hb[2] - 6
        for w in wear:
            if w == 'flame': flame_hair(c, hb, f)
            elif w == 'crystals': crystals(c, hb, f)
            elif w == 'headband': headband_chip(c, hb, f)
            elif w == 'bandage': bandage(c, hb, f)
            elif w == 'crown_beard': beard_crown(c, hb, f)
            elif w == 'top_hat': top_hat(c, hb, f)
            elif w == 'monocle': monocle(c, hb, f, eye_x)
            elif w == 'bow_tie': bow_tie(c, hb, f)
            elif w == 'seaweed': seaweed_shell(c, hb, f)
            elif w == 'coat': goggles_coat(c, hb, f, body_top)
            elif w == 'aviator': aviator(c, hb, f, body_top)
            elif w == 'flower': flower(c, hb, f)
            elif w == 'goggles_only':
                c.line([(hb[0] + 2, hb[1] + 2), (hb[2] - 2, hb[1] + 2)], '#2a2a30')
                c.r(hb[0] + 4, hb[1] + 1, hb[0] + 7, hb[1] + 3, '#8ad8ff')
                c.r(hb[2] - 8, hb[1] + 1, hb[2] - 5, hb[1] + 3, '#8ad8ff')
            elif w == 'brows':
                c.line([(eye_x - 4, hb[1] + 3), (eye_x - 1, hb[1] + 4)], '#181823')
                c.line([(eye_x + 5, hb[1] + 3), (eye_x + 2, hb[1] + 4)], '#181823')
        frames.append(outline_new(img, before))
    d = os.path.join(NPC, name)
    os.makedirs(d, exist_ok=True)
    for old in os.listdir(d):
        os.remove(os.path.join(d, old))
    for i, fr in enumerate(frames):
        fr.save(os.path.join(d, f'{name}_{i:02d}.png'))
    return frames


def main():
    idle = [Image.open(f'{ROCK}/Idle_{i:02d}.png').convert('RGBA') for i in range(10)]
    S = 5
    sheet = Image.new('RGBA', (len(CAST) * 34 * S, 42 * S * 2), (70, 80, 100, 255))
    for k, (name, spec) in enumerate(CAST.items()):
        fr = build(name, spec, idle)
        for r, i in enumerate((0, 5)):
            sheet.alpha_composite(fr[i].resize((32 * S, 40 * S), Image.NEAREST), (k * 34 * S, r * 42 * S))
    sheet.save('/home/claude/work/elementals2.png')
    print('built', list(CAST))


if __name__ == '__main__':
    main()
