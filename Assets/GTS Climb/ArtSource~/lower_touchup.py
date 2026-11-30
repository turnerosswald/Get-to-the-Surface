"""Light touch-ups for the empty spots in the lower (team-painted) bands. Only adds small
details in the same flat style; the existing art stays as it is.
Run after paint_upper.py (it edits GTTS_Background_Final.png in place)."""
import math
from PIL import Image, ImageDraw
from painter import Canvas, hexc

BG = '/home/claude/work/out/GTTS_Background_Final.png'


def crystal_cluster(c, x, y, cols, size=1.0, n=5):
    dark, mid, light = cols
    for k in range(n):
        ang = -math.pi / 2 + (k - (n - 1) / 2) * 0.42 + c.rng.uniform(-0.1, 0.1)
        L = (8 + c.rng.uniform(0, 9)) * size * (1.0 if k == n // 2 else 0.75)
        w = 2.6 * size
        tx, ty = x + math.cos(ang) * L, y + math.sin(ang) * L
        px, py = -math.sin(ang) * w, math.cos(ang) * w
        c.poly([(x + px, y + py), (tx + px * 0.5, ty + py * 0.5), (tx + math.cos(ang) * 3, ty + math.sin(ang) * 3),
                (tx - px * 0.5, ty - py * 0.5), (x - px, y - py)], mid)
        c.poly([(x + px * 0.2, y + py * 0.2), (tx + math.cos(ang) * 3, ty + math.sin(ang) * 3), (tx - px * 0.5, ty - py * 0.5),
                (x - px, y - py)], dark)
        c.line([(x + px * 0.4, y + py * 0.4), (tx, ty)], light)
    c.ellipse(x - 6 * size, y - 2, x + 6 * size, y + 3, dark)


def mantle(c):
    amber = (hexc('#a0581e'), hexc('#f2a33a'), hexc('#ffe0a0'))
    for (x, y, s) in [(64, 2992, 1.0), (448, 2996, 0.9), (300, 3112, 0.8), (128, 3116, 0.9), (395, 3112, 0.7)]:
        crystal_cluster(c, x, y, amber, s * 1.35)
    # ammonite fossil in the back wall
    cx, cy = 392, 3028
    pts = []
    for i in range(80):
        t = i / 79 * math.tau * 2.6
        r = 1.5 + t * 1.7
        pts.append((cx + math.cos(t) * r, cy + math.sin(t) * r))
    c.line(pts, hexc('#937a74'), width=2)
    for i in range(0, 80, 6):
        x, y = pts[i]
        c.line([(x, y), (cx + (x - cx) * 0.75, cy + (y - cy) * 0.75)], hexc('#6e5955'))
    # glinting mineral veins
    for (x0, y0) in [(120, 3000), (320, 3040), (210, 3090), (440, 3060)]:
        pts = [(x0, y0)]
        for k in range(5):
            pts.append((pts[-1][0] + c.rng.uniform(5, 10), pts[-1][1] + c.rng.uniform(-5, 5)))
        c.line(pts, hexc('#c08c7e'))
        c.px(pts[2][0], pts[2][1], hexc('#ffe0a0'))


def caverns(c):
    blue = (hexc('#1f6f8f'), hexc('#4ae0ff'), hexc('#d8fbff'))
    for (x, y, s) in [(70, 2702, 1.0), (400, 2646, 0.9), (112, 2588, 0.8), (340, 2548, 0.8), (190, 2496, 0.7),
                      (60, 2828, 0.7), (420, 2828, 0.8)]:
        crystal_cluster(c, x, y, blue, s * 1.35)
    # stalagmite silhouettes behind the falls
    for (x, h) in [(150, 40), (176, 26), (322, 46), (346, 30), (300, 22)]:
        c.poly([(x - 9, 2830), (x - 2, 2830 - h), (x + 2, 2830 - h), (x + 9, 2830)], hexc('#4f4f4f'))
        c.poly([(x - 9, 2830), (x - 2, 2830 - h), (x, 2830 - h), (x - 3, 2830)], hexc('#5c5c5c'))
    # glowing mushrooms on the floor
    for (x, k) in [(96, 3), (372, 2), (292, 2)]:
        for j in range(k):
            mx = x + j * 7
            hh = 5 + (j % 2) * 3
            c.rect(mx, 2830 - hh, mx + 2, 2830, hexc('#c8d8e0'))
            c.ellipse(mx - 3, 2830 - hh - 3, mx + 5, 2830 - hh + 2, hexc('#3fd8c8'))
            c.px(mx - 1, 2830 - hh - 1, hexc('#c8fff4'))
    # an old mine cart on rails: someone was digging down here
    c.line([(52, 2829), (150, 2829)], hexc('#7a6a5a'))
    for x in range(54, 150, 6):
        c.rect(x, 2829, x + 3, 2831, hexc('#5a4632'))
    c.poly([(98, 2812), (132, 2812), (128, 2826), (102, 2826)], hexc('#6a4a2c'))
    c.rect(98, 2812, 132, 2814, hexc('#8a6a44'))
    for x in (106, 124):
        c.ellipse(x - 3, 2823, x + 3, 2829, hexc('#2e2e2e'))
        c.px(x, 2826, hexc('#8a8a8a'))
    c.poly([(102, 2812), (108, 2806), (116, 2809), (124, 2805), (130, 2812)], hexc('#7e7e7e'))


def ruins(c):
    # broken columns in the dark upper hall
    col, col_l, col_d = hexc('#524931'), hexc('#5b4e2c'), hexc('#3f392c')
    for (x, top) in [(172, 2082), (402, 2094)]:
        c.rect(x - 7, top, x + 7, 2156, col)
        c.rect(x - 7, top, x - 4, 2156, col_l)
        c.rect(x + 4, top, x + 7, 2156, col_d)
        c.poly([(x - 9, top + 2), (x - 6, top - 3), (x - 1, top + 1), (x + 3, top - 5), (x + 9, top + 2)], col)
        for y in range(top + 10, 2156, 12):
            c.line([(x - 6, y), (x + 6, y)], col_d)
    # carved glyph tablet
    c.rect(226, 2066, 262, 2098, hexc('#423a26'))
    c.rect(228, 2068, 260, 2096, hexc('#5b4e2c'))
    for i, y in enumerate(range(2072, 2094, 6)):
        for x in range(232, 256, 6):
            if (x + i) % 4:
                c.rect(x, y, x + 3, y + 2, hexc('#2d281b'))
    c.px(244, 2074, hexc('#4ae0ff'))
    # torch brackets (flames are animated sprites placed by the builder)
    for (x, y) in [(98, 2330), (312, 2330), (62, 2092), (428, 2104)]:
        c.rect(x - 1, y, x + 2, y + 8, hexc('#3a2a1a'))
        c.rect(x - 3, y - 2, x + 4, y, hexc('#5a4632'))
    # tattered banners hanging off the bridge
    for (x, colr) in [(140, '#a8443a'), (360, '#3a5aa8')]:
        c.poly([(x, 2190), (x + 18, 2190), (x + 18, 2232), (x + 13, 2226), (x + 9, 2236), (x + 5, 2227), (x, 2233)], hexc(colr))
        c.rect(x, 2190, x + 18, 2193, hexc('#c5b27f'))
        c.ellipse(x + 5, 2202, x + 13, 2210, hexc('#e2b23a'))
        c.px(x + 9, 2206, hexc(colr))
    # rubble
    for (x, w) in [(74, 30), (404, 34), (258, 20)]:
        for i in range(7):
            rx = x + c.rng.uniform(-w / 2, w / 2)
            r = c.rng.uniform(3, 6)
            c.ellipse(rx - r, 2420 - r * 1.4, rx + r, 2421, c.rng.choice([hexc('#776a48'), hexc('#958355'), hexc('#5b4e2c')]))
    # cobwebs in the corners
    for (x, y, d) in [(118, 2042, 1), (436, 2046, -1)]:
        for k in range(5):
            ang = k / 4 * math.pi / 2
            c.line([(x, y), (x + d * math.cos(ang) * 20, y + math.sin(ang) * 20)], (200, 200, 190, 120))
        for r in (7, 13, 19):
            pts = [(x + d * math.cos(k / 6 * math.pi / 2) * r, y + math.sin(k / 6 * math.pi / 2) * r) for k in range(7)]
            c.line(pts, (200, 200, 190, 110))


def ice(c):
    # icicle fringe under the sea-floor rim
    for x in range(132, 370, 7):
        L = c.rng.uniform(5, 14)
        c.poly([(x, 1618), (x + 5, 1618), (x + 2.5, 1618 + L)], hexc('#d8f0fb'))
        c.line([(x + 1, 1619), (x + 2, 1616 + L * 0.8)], hexc('#ffffff'))
    # distant frozen pillars in the empty sky of the crevasse
    for (x, w, top, bot) in [(214, 14, 1650, 1740), (268, 10, 1630, 1720), (318, 16, 1660, 1760)]:
        c.poly([(x - w / 2, bot), (x - w / 2 + 2, top + 6), (x, top), (x + w / 2 - 2, top + 6), (x + w / 2, bot)], hexc('#b9d3df'))
        c.line([(x - 1, top + 4), (x - 2, bot)], hexc('#cde3ec'))
    # a mammoth frozen in the left wall and a fish in the right wall
    m = hexc('#3f7f99')
    c.ellipse(20, 1826, 76, 1862, m)
    c.ellipse(64, 1820, 90, 1846, m)
    c.rect(28, 1856, 36, 1876, m)
    c.rect(56, 1856, 64, 1876, m)
    c.line([(86, 1838), (96, 1850), (94, 1862)], m, width=3)
    c.line([(80, 1840), (84, 1858), (94, 1862)], hexc('#e6f7ff'), width=2)
    c.ellipse(24, 1828, 60, 1842, hexc('#4f8fa9'))
    fx, fy = 432, 1700
    c.ellipse(fx - 12, fy - 5, fx + 10, fy + 5, m)
    c.poly([(fx + 8, fy), (fx + 16, fy - 6), (fx + 16, fy + 6)], m)
    c.px(fx - 7, fy - 1, hexc('#e6f7ff'))
    # snow drifts on the ruins roof between the walls
    pts = [(106, 2032)]
    for x in range(106, 386, 6):
        pts.append((x, 2021 + 3 * math.sin(x / 23.0) + 2 * math.sin(x / 9.0)))
    pts.append((386, 2032))
    c.poly(pts, hexc('#dcebf2'))
    c.line(pts[1:-1], hexc('#f4fbff'))


def main():
    bg = Image.open(BG).convert('RGBA')
    c = Canvas(480, 3600, seed=21)
    c.img = bg
    c.d = ImageDraw.Draw(bg, 'RGBA')
    mantle(c)
    caverns(c)
    ruins(c)
    ice(c)
    bg.save(BG)
    print('touched up', BG)


if __name__ == '__main__':
    main()
