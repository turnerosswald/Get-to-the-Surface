"""Repaints rows 0..1593 of the GTTS background (atmosphere, surface, underwater)
in the flat-shape style of the finished lava->ice bands, then stitches it onto the
untouched lower part of the team's art.

Band map (pixels in the 480x3600 strip):
    0   -  90   space fade
    90  - 600   atmosphere (cloud banks, the light streak)
    600 - 1100  surface (mountains, jungle, riverbank, lab mountain)
    1100- 1593  underwater ruins (sits on the ice sheet)
    1594-3600   original art, unchanged
"""
import math
import sys
from PIL import Image
from painter import Canvas, hexc, mix, W

SRC = sys.argv[1] if len(sys.argv) > 1 else '/home/claude/work/bg.png'
OUT = sys.argv[2] if len(sys.argv) > 2 else '/home/claude/work/out/GTTS_Background_Final.png'
KEEP_FROM = 1594

H_TOP = 1600


# ------------------------------------------------------------------ atmosphere
def atmosphere(c):
    sky = ['#050828', '#0a1145', '#0f1d63', '#16307f', '#1f4797', '#2b5fae',
           '#3a77c0', '#4c8fce', '#61a6da', '#7abbe4', '#94ceec', '#acdcf1']
    c.stepped_sky(0, 640, [hexc(s) for s in sky], amp=2.2, wl=140)

    # stars in the upper, darker part
    for i in range(170):
        x = c.rng.randrange(0, W)
        y = int(c.rng.random() ** 1.8 * 230)
        col = hexc('#ffffff') if c.rng.random() < 0.6 else hexc('#bfe4ff')
        c.px(x, y, col)
        if c.rng.random() < 0.07 and y < 150:
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                c.px(x + dx, y + dy, hexc('#7fa6e8'))

    # high cirrus streaks (their wispy band around y 180-280)
    cir = [hexc('#5e8fd0'), hexc('#7aa9de'), hexc('#9cc4ea')]
    for i in range(16):
        y = c.rng.uniform(175, 300)
        x0 = c.rng.uniform(-60, W - 60)
        L = c.rng.uniform(50, 160)
        tone = cir[min(2, int((y - 170) / 50))]
        c.streak(x0, x0 + L, y, c.rng.uniform(3, 6), tone)
        if c.rng.random() < 0.6:
            c.streak(x0 + L * 0.2, x0 + L * 0.8, y - 2, 2, mix(tone, hexc('#ffffff'), 0.35))

    # distant grey peak on the right (from their sketch) poking through the clouds
    c.poly([(250, 640), (300, 520), (340, 470), (372, 420), (395, 380), (410, 352), (424, 372), (446, 405),
            (480, 430), (490, 640)], hexc('#9fb1c4'), jag=1.2)
    c.poly([(410, 352), (424, 372), (446, 405), (480, 430), (490, 640), (430, 640), (440, 520), (420, 420)],
           hexc('#8597ab'), jag=1.0)
    c.poly([(398, 378), (410, 352), (420, 368), (412, 380), (405, 392)], hexc('#e6eef5'), jag=0.5, step=4)

    # mid cloud banks (pale, cool)
    far = (hexc('#8fb9de'), hexc('#b4d5ee'), hexc('#d3e8f6'))
    for cx, cy, w, h in [(60, 420, 140, 22), (215, 452, 110, 18), (420, 470, 150, 24),
                         (130, 505, 120, 20), (320, 520, 120, 18)]:
        c.cloud(cx, cy, w, h, far)

    # big foreground cloud sea (white) - this is the layer the clouds platforms sit on
    near = (hexc('#a9cfe9'), hexc('#dcedf8'), hexc('#f6fcff'))
    for cx, cy, w, h in [(40, 585, 170, 34), (190, 600, 150, 30), (330, 588, 160, 36),
                         (470, 600, 150, 32), (110, 640, 200, 30), (380, 645, 220, 30)]:
        c.cloud(cx, cy, w, h, near)


def light_streak(c):
    """Their diagonal light streak, redrawn as a clean beam of pale sparks rising to the top right."""
    x0, y0, x1, y1 = 285, 640, 470, 95
    core = hexc('#fff4c4')
    glow = hexc('#f2e6a6')
    blue = hexc('#9ff2ff')
    n = 75
    for i in range(n):
        t = i / n
        x = x0 + (x1 - x0) * t + math.sin(t * 9) * 4
        y = y0 + (y1 - y0) * t
        spread = 26 * (1 - t) + 4
        for k in range(6):
            ox = c.rng.uniform(-spread, spread)
            oy = c.rng.uniform(-4, 4)
            L = c.rng.uniform(5, 13) * (1 - t * 0.6)
            ang = math.atan2(y1 - y0, x1 - x0)
            dx, dy = math.cos(ang) * L, math.sin(ang) * L
            col = core if abs(ox) < spread * 0.35 else (glow if c.rng.random() < 0.7 else blue)
            c.line([(x + ox, y + oy), (x + ox + dx, y + oy + dy)], col, width=3 if (t < 0.45 and abs(ox) < spread * 0.35) else 2 if t < 0.6 else 1)
    # sparks flung off the beam
    for i in range(40):
        t = c.rng.random()
        x = x0 + (x1 - x0) * t + c.rng.uniform(-40, 40)
        y = y0 + (y1 - y0) * t + c.rng.uniform(-20, 20)
        c.rect(x, y, x + 2, y + 1, blue if c.rng.random() < 0.5 else hexc('#ffd9b0'))


# ------------------------------------------------------------------ surface
def canopy_band(c, y_line, y_fill, x0, x1, tones, r_range, spacing, wob=10):
    """A continuous jungle canopy: dark silhouette, mid-tone lit bumps, light tips."""
    dark, midc, light = tones
    lobes = []
    x = x0
    while x < x1:
        r = c.rng.uniform(*r_range)
        y = y_line + c.rng.uniform(-wob, wob)
        lobes.append((x, y, r))
        x += spacing * c.rng.uniform(0.7, 1.2)
    c.poly([(x0 - 5, y_line), (x1 + 5, y_line), (x1 + 5, y_fill), (x0 - 5, y_fill)], dark)
    for (x, y, r) in lobes:
        c.blob(x, y, r, r * 0.8, dark, n=11, irregular=0.15)
    for (x, y, r) in lobes:
        c.blob(x - r * 0.2, y - r * 0.22, r * 0.78, r * 0.55, midc, n=10, irregular=0.18)
    for (x, y, r) in lobes:
        c.blob(x - r * 0.38, y - r * 0.42, r * 0.38, r * 0.24, light, n=8, irregular=0.2)
    return lobes


def surface(c):
    # sky behind the mountains continues the atmosphere into a warmer teal near the horizon
    c.stepped_sky(640, 900, [hexc(s) for s in ['#acdcf1', '#97d9ec', '#80d3e6', '#6cccdf']], amp=2.5, wl=140)

    # far mountains, pale with snow caps (like the ice-band ranges); peaks reach up into the cloud sea
    far = hexc('#a8d6df')
    c.ridge(760, 900, [(0, 715), (40, 672), (70, 655), (95, 690), (140, 650), (175, 610), (205, 660),
                       (240, 690), (290, 640), (320, 605), (352, 655), (395, 690), (430, 650), (462, 628), (480, 640)],
            far, jag=1.0)
    snow = hexc('#eefaff')
    snow_s = hexc('#cdebf3')
    for px_, py_, w_ in [(70, 655, 30), (175, 610, 40), (320, 605, 40), (462, 628, 30)]:
        c.poly([(px_ - w_ / 2, py_ + w_ * 0.55), (px_ - 3, py_), (px_ + 3, py_), (px_ + w_ / 2, py_ + w_ * 0.55),
                (px_ + w_ * 0.2, py_ + w_ * 0.42), (px_, py_ + w_ * 0.6), (px_ - w_ * 0.2, py_ + w_ * 0.4)], snow, jag=0.8, step=4)
        c.poly([(px_ + 2, py_ + 2), (px_ + w_ / 2, py_ + w_ * 0.55), (px_ + w_ * 0.2, py_ + w_ * 0.42)], snow_s)
    # mist clouds wrapping the peaks (bottom of the cloud sea)
    near = (hexc('#a9cfe9'), hexc('#dcedf8'), hexc('#f6fcff'))
    for cx, cy, w, h in [(120, 668, 120, 16), (260, 652, 90, 14), (400, 672, 110, 16)]:
        c.cloud(cx, cy, w, h, near)
    # mid range (cooler, darker)
    mid = hexc('#7fb7c4')
    c.ridge(800, 900, [(0, 760), (30, 732), (75, 748), (120, 715), (150, 700), (180, 730), (225, 752),
                       (260, 722), (300, 740), (340, 718), (365, 708), (400, 735), (480, 750)], mid, jag=1.2)
    c.ridge(820, 900, [(0, 790), (60, 770), (110, 785), (170, 765), (230, 790), (290, 772), (360, 790), (480, 780)],
            hexc('#6aa6b0'), jag=1.2)

    # jungle: three canopy depths
    canopy_band(c, 815, 1000, -10, 490, (hexc('#3a7466'), hexc('#4a8a74'), hexc('#5f9f83')), (12, 20), 18, wob=8)
    canopy_band(c, 860, 1000, -10, 360, (hexc('#2a5f36'), hexc('#367a3e'), hexc('#4c934a')), (16, 26), 24, wob=10)
    # trunks under the front canopy
    for x in [20, 70, 118, 170, 215, 262, 305]:
        x += c.rng.uniform(-6, 6)
        c.rect(x - 3, 925, x + 3, 1006, hexc('#4a3220'))
        c.rect(x - 3, 925, x - 1, 1006, hexc('#6b4a2c'))
        # root flare
        c.poly([(x - 7, 1006), (x - 3, 990), (x + 3, 990), (x + 7, 1006)], hexc('#4a3220'))
    # undergrowth between the trunks
    canopy_band(c, 985, 1004, -10, 360, (hexc('#1f4f26'), hexc('#2c6a30'), hexc('#3f8638')), (6, 11), 12, wob=4)
    canopy_band(c, 905, 940, -10, 350, (hexc('#1d4a22'), hexc('#28652b'), hexc('#3c8236')), (18, 28), 30, wob=10)
    # hanging lianas (their brown diagonal strokes, cleaned)
    for (x0, y0, x1, y1) in [(-5, 905, 95, 950), (70, 950, 175, 925), (185, 945, 290, 912), (240, 960, 335, 930)]:
        mx, my = (x0 + x1) / 2, max(y0, y1) + 14
        pts = []
        for i in range(13):
            t = i / 12
            pts.append(((1 - t) ** 2 * x0 + 2 * (1 - t) * t * mx + t * t * x1,
                        (1 - t) ** 2 * y0 + 2 * (1 - t) * t * my + t * t * y1))
        c.line(pts, hexc('#6e4e2e'), width=2)
        for (lx, ly) in pts[2:-2:2]:
            c.poly([(lx, ly), (lx + 3, ly + 4), (lx - 1, ly + 5)], hexc('#3c8236'))

    # the lab mountain on the right: faceted dark rock cliff in front of the jungle
    rk = [hexc('#3f5f63'), hexc('#4e7477'), hexc('#5f878a'), hexc('#76a0a2')]
    c.ridge(1010, 1010, [(318, 1010), (330, 940), (345, 880), (360, 830), (375, 790), (392, 760), (410, 752),
                         (432, 764), (455, 750), (480, 745)], rk[1], jag=1.3, x0=318, x1=490)
    # facets
    facets = [
        [(392, 760), (410, 752), (405, 800), (380, 830), (375, 790)],
        [(345, 880), (360, 830), (380, 830), (370, 900)],
        [(330, 940), (345, 880), (370, 900), (352, 970)],
        [(410, 752), (432, 764), (425, 820), (405, 800)],
    ]
    for f in facets:
        c.poly(f, rk[2], jag=0.6, step=5)
    c.poly([(432, 764), (455, 750), (480, 745), (480, 1010), (446, 1010), (452, 930), (438, 860), (425, 820)], rk[0], jag=1.0)
    for f in [[(394, 762), (408, 755), (404, 775)], [(347, 882), (360, 836), (366, 850)], [(333, 940), (344, 892), (350, 905)]]:
        c.poly(f, rk[3])
    # strata cracks
    for (x0, y0, x1, y1) in [(350, 930, 400, 925), (365, 860, 420, 868), (390, 800, 430, 795), (340, 975, 395, 980),
                             (400, 900, 440, 905), (410, 960, 445, 950)]:
        c.line([(x0, y0), ((x0 + x1) / 2, y0 + 3), (x1, y1)], rk[0])
    # suspicious crack on the cliff's left face: the hidden way into the lab
    c.poly([(333, 962), (336, 944), (342, 938), (348, 944), (350, 962)], hexc('#2a4245'))
    c.line([(342, 938), (345, 925), (341, 914)], hexc('#2a4245'))
    c.line([(336, 950), (329, 952)], hexc('#2a4245'))
    # small ledge to jump into it from
    c.poly([(300, 978), (338, 976), (340, 984), (304, 986)], rk[1])
    c.line([(300, 977), (338, 975)], rk[3])
    # moss on top ledges
    for (x0, x1, y) in [(392, 410, 760), (455, 480, 750), (360, 375, 832)]:
        c.rect(x0, y - 1, x1, y + 2, hexc('#4c934a'))

    # riverbank ground band
    c.wavy_band(1004, 1100, hexc('#6b4c2a'), amp=2, wl=80, phase=0.3)
    c.wavy_band(1000, 1010, hexc('#3f7f34'), amp=2, wl=80, phase=0.3)   # grass lip
    c.wavy_band(1016, 1100, hexc('#8a6638'), amp=3, wl=70, phase=1.1)
    c.wavy_band(1038, 1100, hexc('#a07a44'), amp=3, wl=55, phase=2.0)
    # river (their light-blue stream) running across the bank
    c.poly([(-5, 1050), (80, 1046), (160, 1056), (250, 1050), (330, 1058), (420, 1052), (485, 1056),
            (485, 1068), (400, 1066), (300, 1072), (200, 1064), (100, 1070), (-5, 1064)], hexc('#3f8fc8'), jag=0.8)
    c.poly([(-5, 1050), (80, 1046), (160, 1056), (250, 1050), (330, 1058), (420, 1052), (485, 1056),
            (485, 1060), (400, 1058), (300, 1064), (200, 1058), (100, 1061), (-5, 1057)], hexc('#55b0e2'), jag=0.5)
    for (x0, x1, y) in [(10, 60, 1051), (190, 240, 1055), (350, 410, 1058), (120, 150, 1062)]:
        c.line([(x0, y), (x1, y - 1)], hexc('#a9e4f7'))
    # pebbles in the bank
    for i in range(70):
        x = c.rng.uniform(0, W)
        y = c.rng.uniform(1074, 1096)
        c.rect(x, y, x + c.rng.choice([2, 3, 4]), y + 2, hexc('#b8935a') if c.rng.random() < 0.6 else hexc('#5e4326'))
    # grass tufts on the lip
    for i in range(90):
        x = c.rng.uniform(0, W)
        y = 1003 + math.sin(x / 80 * math.tau + 0.3) * 2
        c.line([(x, y), (x + c.rng.uniform(-2, 2), y - c.rng.uniform(3, 6))], hexc('#5aa04a') if i % 3 else hexc('#7cc05a'))
    # flowers
    for i in range(18):
        x = c.rng.uniform(0, 330)
        y = 1002 + math.sin(x / 80 * math.tau + 0.3) * 2
        c.px(x, y - 4, c.rng.choice([hexc('#f4e36a'), hexc('#f28fb0'), hexc('#ffffff')]))

    # shoreline lip dropping into the sea
    c.wavy_band(1096, 1106, hexc('#4b3520'), amp=1.5, wl=40)

    # sinkhole: the river drains down a shaft into the sea (the way up from the ocean)
    c.poly([(122, 1000), (176, 1000), (172, 1020), (170, 1112), (126, 1112), (124, 1020)], hexc('#3b2816'), jag=1.0, step=5)
    c.poly([(128, 1004), (170, 1004), (167, 1022), (165, 1112), (131, 1112), (130, 1022)], hexc('#2f74ae'), jag=0.8, step=5)
    for i in range(26):
        x = c.rng.uniform(133, 163)
        y0 = c.rng.uniform(1004, 1090)
        L = c.rng.uniform(8, 24)
        c.line([(x, y0), (x, min(1110, y0 + L))], c.rng.choice([hexc('#55b0e2'), hexc('#3f8fc8'), hexc('#8fd6f2')]))
    # grass overhang at the lip
    c.poly([(118, 998), (130, 999), (132, 1006), (122, 1004)], hexc('#3f7f34'))
    c.poly([(168, 999), (180, 998), (178, 1004), (166, 1006)], hexc('#3f7f34'))


# ------------------------------------------------------------------ underwater
def underwater(c):
    water = ['#2e9ad6', '#2786cc', '#2373c2', '#2560b6', '#2a4fa8', '#30449a',
             '#323b8c', '#30347e', '#2c2f70', '#282a62']
    c.stepped_sky(1104, 1600, [hexc(s) for s in water], amp=3, wl=120)
    # surface sheen
    c.wavy_band(1104, 1112, hexc('#7fd8f2'), amp=1.5, wl=50)
    c.wavy_band(1108, 1116, hexc('#3fb0e2'), amp=1.5, wl=45, phase=1)
    c.rect(0, 1112, W, 1116, hexc('#2e9ad6'))

    # light rays (flat lighter wedges, like their glowing patch)
    ray = [hexc('#3d7fd0'), hexc('#4a74c8'), hexc('#4d66bb')]
    for (x, w, ang) in [(250, 40, 0.35), (320, 26, 0.32), (380, 44, 0.3), (160, 22, 0.38)]:
        for i, col in enumerate(ray):
            pass
        L = 420
        dx = math.sin(ang) * L
        rl = c.layer()
        rl.poly([(x, 1116), (x + w, 1116), (x + w - dx * 0.6, 1116 + L), (x - dx * 0.75, 1116 + L)],
                (150, 200, 255, 34))
        c.img.alpha_composite(rl.img)

    # far ruins (purple city, their silhouettes) - back layer
    city_back = hexc('#3f3c86')
    for (x0, x1, top, crenel) in [(-5, 60, 1380, True), (60, 105, 1420, False), (150, 210, 1400, True),
                                   (300, 345, 1390, True), (345, 400, 1430, False), (410, 480, 1370, True)]:
        c.rect(x0, top, x1, 1560, city_back)
        if crenel:
            for xx in range(int(x0), int(x1), 8):
                c.rect(xx, top - 5, xx + 4, top, city_back)
    # mid ruins with brick texture and windows
    city = hexc('#5a4f9e')
    city_l = hexc('#6d61b0')
    city_d = hexc('#463d82')
    win = hexc('#2b275e')
    for (x0, x1, top) in [(20, 85, 1440), (105, 150, 1470), (330, 380, 1450), (395, 455, 1415)]:
        c.rect(x0, top, x1, 1560, city)
        c.rect(x0, top, x0 + 4, 1560, city_l)
        c.rect(x1 - 5, top, x1, 1560, city_d)
        for xx in range(int(x0), int(x1), 7):
            c.rect(xx, top - 6, xx + 4, top, city)
        for yy in range(int(top) + 6, 1555, 6):
            off = 0 if (yy // 6) % 2 else 4
            for xx in range(int(x0) + off, int(x1), 9):
                c.px(xx, yy, city_d)
                c.px(xx + 1, yy, city_d)
        for wy in range(int(top) + 12, 1540, 22):
            for wx in range(int(x0) + 8, int(x1) - 8, 16):
                c.rect(wx, wy, wx + 5, wy + 9, win)
                c.rect(wx, wy, wx + 5, wy + 2, city_d)

    # the two dark spires from their sketch
    spire = hexc('#203a5c')
    spire_l = hexc('#2c4c72')
    spire_d = hexc('#172c47')

    def tower(cx, top, base, w):
        c.poly([(cx - w * 0.5, base), (cx - w * 0.42, top + 60), (cx - w * 0.2, top + 18), (cx - 3, top),
                (cx + 3, top), (cx + w * 0.2, top + 18), (cx + w * 0.42, top + 60), (cx + w * 0.5, base)], spire, jag=0.8)
        c.poly([(cx - w * 0.5, base), (cx - w * 0.42, top + 60), (cx - w * 0.2, top + 18), (cx - 3, top),
                (cx - w * 0.15, top + 60), (cx - w * 0.25, base)], spire_l, jag=0.6)
        c.poly([(cx + w * 0.3, base), (cx + w * 0.42, top + 60), (cx + w * 0.2, top + 18), (cx + w * 0.5, base)], spire_d)
        # ring bands
        for yy in range(int(top) + 40, int(base), 34):
            t = (yy - top) / (base - top)
            hw = w * (0.2 + 0.3 * min(1, t * 1.4))
            c.rect(cx - hw - 2, yy, cx + hw + 2, yy + 3, spire_d)
        # porthole windows glowing faintly
        for yy in range(int(top) + 70, int(base) - 30, 48):
            c.rect(cx - 3, yy, cx + 3, yy + 7, hexc('#5f8fd8'))
            c.rect(cx - 2, yy + 1, cx + 2, yy + 6, hexc('#8fd0ff'))

    # sunken arch bridge between the spires (echoes the bridge in the ruins band below)
    st = [hexc('#3a4a86'), hexc('#4a5a9a'), hexc('#5b6cae')]
    for (x0, x1, broken) in [(22, 150, False), (172, 284, True)]:
        c.rect(x0, 1296, x1, 1312, st[1])
        c.rect(x0, 1296, x1, 1299, st[2])
        c.rect(x0, 1309, x1, 1312, st[0])
        for xx in range(x0, x1, 10):
            c.px(xx, 1304, st[0]); c.px(xx + 5, 1300, st[0])
        # arch spandrels: deck bottom down to the curved opening
        curve = []
        for i in range(17):
            t = 1 - i / 16
            curve.append((x0 + (x1 - x0) * t, 1345 - 30 * math.sin(t * math.pi) ** 0.6))
        c.poly([(x0, 1312), (x1, 1312)] + curve, st[1])
        c.line(curve, st[0])
        # pillar
        c.rect(x1 - 10 if not broken else x0, 1312, x1 if not broken else x0 + 10, 1560, st[0])
    # broken edge debris
    c.poly([(150, 1296), (158, 1300), (154, 1312), (150, 1312)], st[1])
    c.poly([(172, 1296), (166, 1302), (170, 1312), (172, 1312)], st[1])
    for (x, y) in [(160, 1340), (163, 1380), (158, 1430)]:
        c.rect(x, y, x + 5, y + 4, st[0])
    # chains hanging from the bridge
    for x in [60, 110, 230]:
        for y in range(1346, 1400, 4):
            c.px(x, y, hexc('#7a86b8')); c.px(x + 1, y + 2, hexc('#5b6cae'))
    tower(305, 1125, 1575, 46)
    tower(8, 1150, 1575, 34)

    # coral and kelp (their colours: pale-blue fans, orange coral, green and brown kelp, yellow sponges)
    def kelp(x, base, height, col, col_l, sway=6):
        pts_l, pts_r = [], []
        for i in range(0, int(height), 4):
            t = i / height
            xx = x + math.sin(t * 5 + x) * sway * t
            wdt = 5 * (1 - t * 0.6)
            pts_l.append((xx - wdt, base - i))
            pts_r.append((xx + wdt, base - i))
        c.poly(pts_l + pts_r[::-1], col)
        for i in range(8, int(height) - 4, 9):
            t = i / height
            xx = x + math.sin(t * 5 + x) * sway * t
            side = 1 if (i // 9) % 2 else -1
            c.poly([(xx, base - i), (xx + side * 9, base - i - 6), (xx + side * 4, base - i - 2)], col_l)

    def fan(x, base, h, col):
        def branch(x0, y0, ang, L, depth):
            if depth == 0 or L < 3:
                return
            x1 = x0 + math.cos(ang) * L
            y1 = y0 - math.sin(ang) * L
            c.line([(x0, y0), (x1, y1)], col, width=2 if depth > 2 else 1)
            branch(x1, y1, ang + 0.45 + c.rng.uniform(-0.1, 0.1), L * 0.72, depth - 1)
            branch(x1, y1, ang - 0.45 + c.rng.uniform(-0.1, 0.1), L * 0.72, depth - 1)
        branch(x, base, math.pi / 2, h * 0.35, 5)

    fan(65, 1540, 120, hexc('#8db4e6'))
    fan(215, 1530, 110, hexc('#9cc2ee'))
    fan(440, 1520, 120, hexc('#8db4e6'))
    fan(375, 1545, 80, hexc('#a7cdf2'))

    kelp(35, 1585, 150, hexc('#2f8a4a'), hexc('#45a85c'))
    kelp(95, 1585, 90, hexc('#2f8a4a'), hexc('#45a85c'))
    kelp(160, 1585, 70, hexc('#367d3a'), hexc('#4f9a4a'))
    kelp(455, 1585, 170, hexc('#2f8a4a'), hexc('#45a85c'))
    kelp(420, 1585, 110, hexc('#8a4f26'), hexc('#a8683a'))
    kelp(470, 1585, 90, hexc('#8a4f26'), hexc('#a8683a'))
    kelp(250, 1585, 60, hexc('#367d3a'), hexc('#4f9a4a'))

    # orange coral (staghorn)
    def staghorn(x, base, col, col_d):
        for k in range(5):
            ang = math.pi / 2 + (k - 2) * 0.35
            L = c.rng.uniform(14, 24)
            x1 = x + math.cos(ang) * L
            y1 = base - math.sin(ang) * L
            c.line([(x, base), (x1, y1)], col, width=3)
            c.line([(x1, y1), (x1 + c.rng.uniform(-6, 6), y1 - c.rng.uniform(4, 9))], col, width=2)
            c.px(x1, y1, col_d)
    staghorn(150, 1560, hexc('#e08a3a'), hexc('#b0602a'))
    staghorn(410, 1565, hexc('#e08a3a'), hexc('#b0602a'))
    staghorn(268, 1570, hexc('#d77a3a'), hexc('#b0602a'))
    # yellow sponges
    for (x, y) in [(48, 1460), (75, 1468), (318, 1550), (335, 1545), (230, 1565)]:
        c.blob(x, y, 7, 5, hexc('#d8a83a'), n=9)
        c.blob(x - 1, y - 1, 5, 3.5, hexc('#f2cc55'), n=9)

    # sea floor boulders resting on the ice sheet
    rock = [hexc('#3b4560'), hexc('#4a5675'), hexc('#5c6a8c')]
    for i in range(48):
        x = c.rng.uniform(-10, W + 10)
        r = c.rng.uniform(8, 18)
        y = 1592 - r * 0.4
        c.blob(x, y, r * 1.3, r * 0.8, rock[0], n=12, irregular=0.15)
        c.blob(x - 2, y - 2, r * 1.0, r * 0.6, rock[1], n=12, irregular=0.15)
        c.blob(x - r * 0.4, y - r * 0.35, r * 0.45, r * 0.25, rock[2], n=8)
    c.rect(0, 1588, W, 1600, rock[0])


def main():
    src = Image.open(SRC).convert('RGBA')
    c = Canvas(W, H_TOP, seed=7)
    atmosphere(c)
    light_streak(c)
    surface(c)
    underwater(c)

    out = src.copy()
    top = c.img
    # paste repainted band; keep the original ice sheet pixels in the overlap rows
    px_src = src.load()
    px_top = top.load()
    px_out = out.load()
    for y in range(0, KEEP_FROM):
        for x in range(W):
            t = px_top[x, y]
            if y >= 1580:
                s = px_src[x, y]
                is_ice = s[2] > 190 and s[1] > 170
                if is_ice:
                    continue
            if t[3] > 0:
                px_out[x, y] = (t[0], t[1], t[2], 255)
    import os
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    out.save(OUT)
    out.crop((0, 0, W, 1700)).save(OUT.replace('.png', '_top_preview.png'))
    print('saved', OUT)


if __name__ == '__main__':
    main()
