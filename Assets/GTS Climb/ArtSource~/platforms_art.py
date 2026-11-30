"""Platform tilesets, one family per layer, drawn at background pixel scale (16 px = 1 unit).
Ledges are 48 px wide: 12 px left cap | 24 px seamless middle | 12 px right cap,
so Unity can draw them at any width in Tiled draw mode (border L=12, R=12).
Also: 16x16 fill tiles for walls, and special objects (rocket, mushroom, vent, icicle...)."""
import math
import os
import random
from PIL import Image
from painter import Canvas, hexc

OUT = '/home/claude/work/out/Platforms'
os.makedirs(OUT, exist_ok=True)
CAP, MID = 12, 24
LW = CAP * 2 + MID


def periodic_rng(seed):
    return random.Random(seed)


def ledge(name, h, top, body, dark, accent=None, under=None, deco=None, seed=1):
    """Generic ledge: top highlight band, body, dark underside, tapered rounded caps.
    deco(c, x, w) adds material details; it must be periodic over the middle 24 px."""
    c = Canvas(LW, h, seed=seed)
    # silhouette: caps taper underneath
    pts = [(1, 0), (LW - 1, 0), (LW, 2), (LW - 2, h * 0.6), (LW - 6, h - 1), (6, h - 1), (2, h * 0.6), (0, 2)]
    c.poly(pts, body)
    c.rect(1, 0, LW - 1, 2, top)
    c.px(0, 1, top)
    c.px(LW - 1, 1, top)
    # underside shade
    c.poly([(2, h * 0.6), (LW - 2, h * 0.6), (LW - 6, h - 1), (6, h - 1)], dark)
    if deco:
        deco(c, h)
    if under:
        under(c, h)
    c.img.save(f'{OUT}/{name}.png')
    return c.img


def tile_mid_copy(img):
    """Make the middle 24 px of a ledge exactly periodic by copying the first 12 px of
    the middle onto the last 12 (so tiling seams line up)."""
    a = img.crop((CAP, 0, CAP + 12, img.height))
    img.paste(a, (CAP + 12, 0))
    return img


def save(img, name):
    img.save(f'{OUT}/{name}.png')


def outline(img, col):
    """1 px outline around the opaque shape, inside the canvas (keeps the size)."""
    a = img.load()
    w, h = img.size
    src = [[a[x, y][3] > 0 for y in range(h)] for x in range(w)]
    for x in range(w):
        for y in range(h):
            if not src[x][y]:
                continue
            edge = (x == 0 or y == 0 or x == w - 1 or y == h - 1 or not src[x - 1][y] or not src[x + 1][y]
                    or not src[x][y - 1] or not src[x][y + 1])
            if edge and not (x == 0 or x == w - 1):
                a[x, y] = col
            elif edge and y in (0, h - 1):
                a[x, y] = col
    return img


# --------------------------------------------------------------- layer families
def basalt():
    def deco(c, h):
        for (x, y, L) in [(8, 4, 6), (20, 5, 5), (30, 3, 7), (40, 6, 4)]:
            c.line([(x, y), (x + L * 0.6, y + 2), (x + L, y + 1)], hexc('#fb5510'))
            c.px(x + L * 0.6, y + 2, hexc('#fed534'))
        for x in range(2, LW - 2, 5):
            c.px(x, 2, hexc('#7a6260'))
    save(tile_mid_copy(ledge('Basalt', 10, hexc('#6e5955'), hexc('#3d2c2e'), hexc('#26191b'), deco=deco)), 'Basalt')

    def deco2(c, h):
        c.rect(1, 0, LW - 1, 2, hexc('#2c1e20'))
        for (x, y) in [(6, 4), (16, 6), (27, 4), (38, 5)]:
            c.rect(x, y, x + 4, y + 1, hexc('#fd8d16'))
            c.px(x + 1, y, hexc('#feeb4f'))
        for x in range(3, LW - 3, 7):
            c.px(x, 1, hexc('#fb5510'))
    save(tile_mid_copy(ledge('LavaCrust', 9, hexc('#2c1e20'), hexc('#3a2426'), hexc('#5a1a10'), deco=deco2)), 'LavaCrust')


def mantle():
    def under(c, h):
        for x in (8, 19, 31, 41):
            c.poly([(x - 3, h - 2), (x + 3, h - 2), (x, h + 4)], hexc('#5b504d'))

    def deco(c, h):
        for x in (5, 14, 23, 33, 42):
            c.line([(x, 3), (x + 2, h - 5)], hexc('#937a74'))
        c.rect(1, 0, LW - 1, 1, hexc('#c08c7e'))
    img = Image.new('RGBA', (LW, 18), (0, 0, 0, 0))
    base = ledge('MantleRock_tmp', 12, hexc('#a48982'), hexc('#6e5955'), hexc('#463633'), deco=deco)
    img.alpha_composite(base, (0, 0))
    c = Canvas(LW, 18)
    c.img = img
    from PIL import ImageDraw
    c.d = ImageDraw.Draw(img)
    for x in (8, 20, 32, 43):
        c.poly([(x - 3, 10), (x + 3, 10), (x, 17)], hexc('#5b504d'))
        c.px(x - 1, 11, hexc('#937a74'))
    os.remove(f'{OUT}/MantleRock_tmp.png')
    save(tile_mid_copy(img), 'MantleRock')


def cave_stone():
    def deco(c, h):
        # vertical slab seams like their stone curtain
        for x in (7, 15, 22, 30, 38, 44):
            c.line([(x, 2), (x, h - 3)], hexc('#5c5c5c'))
            c.px(x + 1, 3, hexc('#a1a1a1'))
        c.rect(1, 0, LW - 1, 1, hexc('#c4c4c4'))
    save(tile_mid_copy(ledge('CaveStone', 10, hexc('#a1a1a1'), hexc('#7e7e7e'), hexc('#484848'), deco=deco)), 'CaveStone')

    def deco2(c, h):
        deco(c, h)
        for (x, y) in [(10, 3), (26, 5), (36, 2)]:
            c.line([(x, y), (x + 3, y + 3), (x + 1, y + 6)], hexc('#2e2e2e'))
    save(tile_mid_copy(ledge('CaveStoneCracked', 10, hexc('#a1a1a1'), hexc('#7e7e7e'), hexc('#484848'), deco=deco2)), 'CaveStoneCracked')


def ruins():
    def deco(c, h):
        mortar = hexc('#5b4e2c')
        for row, y in enumerate(range(3, h - 2, 4)):
            c.line([(2, y), (LW - 3, y)], mortar)
            off = 0 if row % 2 else 6
            for x in range(CAP + off - 12, LW, 12):
                if 1 < x < LW - 2:
                    c.line([(x, y - 3), (x, y)], mortar)
        c.rect(1, 0, LW - 1, 1, hexc('#c5b27f'))
    save(tile_mid_copy(ledge('Brick', 12, hexc('#a08f62'), hexc('#958355'), hexc('#5b4e2c'), deco=deco)), 'Brick')

    # wooden scaffold plank with rope ties (thin, one-way)
    c = Canvas(LW, 7)
    c.rect(0, 0, LW, 5, hexc('#8a5a2a'))
    c.rect(0, 0, LW, 1, hexc('#b07a3e'))
    c.rect(0, 4, LW, 5, hexc('#5a3a1a'))
    for x in (11, 23, 35):
        c.px(x, 2, hexc('#5a3a1a'))
    for x in (4, 42):
        c.rect(x, 0, x + 2, 7, hexc('#d8c08a'))
    save(tile_mid_copy(c.img), 'Plank')


def ice():
    def deco(c, h):
        c.rect(1, 0, LW - 1, 2, hexc('#e6f7ff'))
        for (x, w) in [(5, 6), (17, 5), (28, 7), (39, 5)]:
            c.poly([(x, 2), (x + w, 2), (x + w // 2, h - 2)], hexc('#6ab3d4'))
            c.line([(x + 1, 3), (x + w // 2, h - 3)], hexc('#bfe8fa'))
    save(tile_mid_copy(ledge('Ice', 10, hexc('#d8f0fb'), hexc('#96c8df'), hexc('#5190ad'), deco=deco)), 'Ice')

    def deco2(c, h):
        # snow cap over dark rock: grippy
        c.rect(0, 0, LW, 4, hexc('#f4fbff'))
        for x in range(1, LW - 1, 6):
            c.rect(x, 4, x + 3, 6, hexc('#f4fbff'))
        c.rect(0, 0, LW, 1, hexc('#ffffff'))
    save(tile_mid_copy(ledge('SnowLedge', 11, hexc('#ffffff'), hexc('#4a5a6a'), hexc('#2c3a48'), deco=deco2)), 'SnowLedge')


def ocean():
    def deco(c, h):
        mort = hexc('#463d82')
        for x in range(6, LW, 9):
            c.line([(x, 3), (x, h - 3)], mort)
        # coral & sponge tufts on top
        for (x, col) in [(4, '#e08a3a'), (15, '#f2cc55'), (27, '#9cc2ee'), (38, '#45a85c')]:
            c.rect(x, 0, x + 3, 2, hexc(col))
            c.px(x + 1, -0 if False else 0, hexc(col))
        c.rect(0, 2, LW, 3, hexc('#7d72c4'))
    save(tile_mid_copy(ledge('SunkenStone', 10, hexc('#7d72c4'), hexc('#5a4f9e'), hexc('#3a3478'), deco=deco)), 'SunkenStone')


def surface():
    def deco(c, h):
        c.rect(0, 0, LW, 4, hexc('#3f7f34'))
        c.rect(0, 0, LW, 1, hexc('#7cc05a'))
        for x in range(1, LW - 1, 4):
            c.rect(x, 4, x + 2, 5, hexc('#3f7f34'))
        for (x, y) in [(8, 7), (20, 8), (33, 7), (42, 9)]:
            c.rect(x, y, x + 2, y + 1, hexc('#b8935a'))
    save(tile_mid_copy(ledge('Grass', 12, hexc('#7cc05a'), hexc('#8a6638'), hexc('#5a3e20'), deco=deco)), 'Grass')

    # tree branch with leaves (thin, one-way)
    c = Canvas(LW, 8)
    c.rect(0, 2, LW, 6, hexc('#6e4e2e'))
    c.rect(0, 2, LW, 3, hexc('#9a7046'))
    for (x, y) in [(4, 0), (15, 1), (26, 0), (37, 1)]:
        c.poly([(x, y + 2), (x + 4, y), (x + 7, y + 2), (x + 3, y + 3)], hexc('#3c8236'))
        c.px(x + 3, y + 1, hexc('#5aa04a'))
    save(tile_mid_copy(c.img), 'Branch')

    # mossy log (crumbles)
    c = Canvas(LW, 10)
    c.rect(2, 0, LW - 2, 9, hexc('#7a5634'))
    c.rect(2, 0, LW - 2, 2, hexc('#9a7046'))
    c.rect(2, 7, LW - 2, 9, hexc('#4a3220'))
    for x in range(6, LW - 4, 8):
        c.line([(x, 3), (x + 5, 3)], hexc('#5a3d24'))
    c.ellipse(0, 0, 5, 9, hexc('#c9a26a'))
    c.ellipse(1, 2, 4, 7, hexc('#a07a44'))
    c.rect(LW - 4, 0, LW, 9, hexc('#4a3220'))
    for x in (9, 22, 33):
        c.rect(x, 0, x + 4, 1, hexc('#5aa04a'))
    save(tile_mid_copy(c.img), 'Log')


def sky():
    tones = (hexc('#a9cfe9'), hexc('#dcedf8'), hexc('#f6fcff'))

    def cloud_ledge(name, seed, alpha=255):
        c = Canvas(LW, 14, seed=seed)
        # puffy top that tiles: bumps every 12 px
        c.rect(0, 6, LW, 12, tones[1])
        for x in range(0, LW + 1, 12):
            c.ellipse(x - 7, 0, x + 7, 12, tones[1])
        for x in range(0, LW + 1, 12):
            c.ellipse(x - 5, 1, x + 2, 6, tones[2])
        c.rect(0, 11, LW, 14, tones[0])
        # round caps
        img = c.img
        from PIL import ImageDraw
        m = Image.new('L', img.size, 0)
        md = ImageDraw.Draw(m)
        md.rounded_rectangle([0, 0, LW - 1, 13], radius=6, fill=255)
        img.putalpha(Image.composite(img.split()[3], Image.new('L', img.size, 0), m))
        if alpha < 255:
            a = img.split()[3].point(lambda v: v * alpha // 255)
            img.putalpha(a)
        save(outline(tile_mid_copy(img), hexc('#6f97c4')), name)
    cloud_ledge('CloudLedge', 1)
    # storm cloud (blinks in and out)
    c = Canvas(LW, 14, seed=4)
    for x in range(0, LW + 1, 12):
        c.ellipse(x - 7, 0, x + 7, 12, hexc('#9aa7c0'))
    c.rect(0, 6, LW, 12, hexc('#9aa7c0'))
    c.rect(0, 11, LW, 14, hexc('#6c7894'))
    for x in range(0, LW + 1, 12):
        c.ellipse(x - 5, 1, x + 2, 5, hexc('#c3cde0'))
    c.line([(20, 12), (23, 9), (21, 9), (25, 5)], hexc('#ffe58a'))
    save(outline(tile_mid_copy(c.img), hexc('#4a5470')), 'StormCloud')

    # launch pad
    c = Canvas(LW, 10)
    c.rect(0, 0, LW, 8, hexc('#56626c'))
    c.rect(0, 0, LW, 2, hexc('#8d979f'))
    for x in range(0, LW, 6):
        c.rect(x, 6, x + 3, 8, hexc('#e2b23a') if (x // 6) % 2 else hexc('#2a2a2a'))
    c.rect(4, 8, 8, 10, hexc('#353f47'))
    c.rect(LW - 8, 8, LW - 4, 10, hexc('#353f47'))
    save(tile_mid_copy(c.img), 'LaunchPad')


def fill_tiles():
    """16x16 seamless fills for invisible-wall art and the Tile Palette."""
    specs = {
        'Fill_Basalt': ('#3d2c2e', '#26191b', '#fb5510'),
        'Fill_Mantle': ('#6e5955', '#463633', '#937a74'),
        'Fill_Stone': ('#7e7e7e', '#5c5c5c', '#a1a1a1'),
        'Fill_Brick': ('#958355', '#5b4e2c', '#a08f62'),
        'Fill_Ice': ('#96c8df', '#5190ad', '#d8f0fb'),
        'Fill_Sunken': ('#5a4f9e', '#3a3478', '#7d72c4'),
        'Fill_Dirt': ('#8a6638', '#5a3e20', '#a07a44'),
    }
    for name, (b, d, l) in specs.items():
        c = Canvas(16, 16, seed=hash(name) & 0xffff)
        c.rect(0, 0, 16, 16, hexc(b))
        if 'Brick' in name:
            for y in (3, 7, 11, 15):
                c.line([(0, y), (15, y)], hexc(d))
            for (x, y) in [(5, 0), (13, 0), (1, 4), (9, 4), (5, 8), (13, 8), (1, 12), (9, 12)]:
                c.line([(x, y), (x, y + 2)], hexc(d))
        else:
            for i in range(10):
                x, y = c.rng.randrange(0, 15), c.rng.randrange(0, 15)
                c.rect(x, y, x + 2, y + 1, hexc(d))
            for i in range(5):
                x, y = c.rng.randrange(0, 15), c.rng.randrange(0, 15)
                c.px(x, y, hexc(l))
        save(c.img, name)


def specials():
    # bounce mushroom: 2 frames (idle, squashed)
    for f in range(2):
        c = Canvas(20, 14)
        sq = 2 if f else 0
        c.rect(8, 7 + sq // 2, 12, 14, hexc('#f0e6c8'))
        c.ellipse(1, 1 + sq, 19, 10 + sq // 2, hexc('#d8443a'))
        c.ellipse(3, 2 + sq, 17, 6 + sq, hexc('#f0665a'))
        for (x, y) in [(5, 4), (11, 3), (14, 6)]:
            c.rect(x, y + sq, x + 2, y + 2 + sq, hexc('#ffffff'))
        save(c.img, f'Mushroom_{f}')
    # bubble vent
    c = Canvas(22, 10)
    c.poly([(0, 10), (4, 3), (8, 1), (14, 1), (18, 3), (22, 10)], hexc('#3b4560'))
    c.poly([(5, 10), (8, 4), (14, 4), (17, 10)], hexc('#1f2538'))
    c.rect(9, 1, 13, 3, hexc('#5c6a8c'))
    save(c.img, 'BubbleVent')
    # icicle
    c = Canvas(8, 18)
    c.poly([(0, 0), (8, 0), (5, 12), (4, 18), (3, 12)], hexc('#96c8df'))
    c.poly([(1, 0), (4, 0), (4, 15), (3, 11)], hexc('#d8f0fb'))
    c.rect(0, 0, 8, 2, hexc('#5190ad'))
    save(c.img, 'Icicle')
    # campfire stone ring for checkpoints (their FireAnim sits on top)
    c = Canvas(20, 6)
    for (x, col) in [(0, '#6b6b6b'), (5, '#808080'), (10, '#6b6b6b'), (15, '#808080')]:
        c.ellipse(x, 1, x + 5, 6, hexc(col))
    c.rect(5, 2, 15, 4, hexc('#3a2a1a'))
    save(c.img, 'FireRing')
    # rocket (24x46) + 3 flame frames
    c = Canvas(26, 48)
    body = hexc('#e6e8ec')
    shade = hexc('#b8bcc6')
    red = hexc('#d8443a')
    c.poly([(13, 0), (19, 8), (20, 34), (6, 34), (7, 8)], body)
    c.poly([(13, 0), (19, 8), (20, 34), (15, 34), (15, 8)], shade)
    c.poly([(13, 0), (17, 5), (9, 5)], red)
    c.ellipse(9, 12, 17, 20, hexc('#4a5a7a'))
    c.ellipse(10, 13, 16, 19, hexc('#8fd0ff'))
    c.px(11, 14, hexc('#ffffff'))
    c.poly([(6, 24), (0, 36), (0, 40), (7, 34)], red)
    c.poly([(20, 24), (26, 36), (26, 40), (19, 34)], red)
    c.rect(8, 34, 18, 38, hexc('#56626c'))
    c.rect(9, 26, 17, 28, red)
    save(c.img, 'Rocket')
    for f in range(3):
        c = Canvas(14, 16)
        L = [12, 15, 10][f]
        c.poly([(1, 0), (13, 0), (7, L)], hexc('#fd8d16'))
        c.poly([(4, 0), (10, 0), (7, L * 0.65)], hexc('#feeb4f'))
        c.rect(5, 0, 9, 2, hexc('#ffffff'))
        save(c.img, f'RocketFlame_{f}')


def sheet():
    files = sorted(f for f in os.listdir(OUT) if f.endswith('.png') and not f.startswith('_'))
    ims = [Image.open(f'{OUT}/{f}') for f in files]
    S = 4
    W = 6 * (LW * S + 10)
    rows = (len(ims) + 5) // 6
    sh = Image.new('RGBA', (W, rows * (50 * S // 2 + 30)), (70, 70, 90, 255))
    for i, im in enumerate(ims):
        x = (i % 6) * (LW * S + 10)
        y = (i // 6) * (50 * S // 2 + 30)
        sh.alpha_composite(im.resize((im.width * S, im.height * S), Image.NEAREST), (x, y))
    sh.save('/home/claude/work/platform_sheet.png')
    print(files)


if __name__ == '__main__':
    basalt(); mantle(); cave_stone(); ruins(); ice(); ocean(); surface(); sky(); fill_tiles(); specials()
    sheet()
