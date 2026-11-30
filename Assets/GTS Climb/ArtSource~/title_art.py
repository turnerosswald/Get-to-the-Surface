"""Title screen + rocket-scene art.
Earth (animated) and the logo are lifted from the team's TitleScreen_v6 template video,
so the title keeps their look; the starfield, the waving Rock Elemental, the PLAY GAME bubble,
the meteor and the rocket-scene backdrop are new."""
import math
import os
import random
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
from painter import Canvas, hexc

VID = '/home/claude/work/vid'
OUT = '/home/claude/work/out/Title'
ROCK = '/home/claude/src/Get-to-the-Surface-main/Assets/rock man'
FONT = '/home/claude/work/out/UI/PixelFont.png'
os.makedirs(OUT, exist_ok=True)


def earth_frames():
    cx, cy, r = 351.5, 419.5, 301
    frames = []
    for k, i in enumerate(range(1, 49, 2)):
        im = Image.open(f'{VID}/f_{i:03d}.png').convert('RGBA')
        crop = im.crop((int(cx - r), int(cy - r), int(cx + r), int(cy + r)))
        size = crop.size[0]
        m = Image.new('L', (size * 4, size * 4), 0)
        ImageDraw.Draw(m).ellipse([4, 4, size * 4 - 4, size * 4 - 4], fill=255)
        m = m.resize((size, size), Image.LANCZOS)
        crop.putalpha(m)
        small = crop.resize((size // 2, size // 2), Image.LANCZOS)
        d = f'{OUT}/Earth'
        os.makedirs(d, exist_ok=True)
        small.save(f'{d}/Earth_{k:02d}.png')
        frames.append(small)
    return frames


def logo():
    im = Image.open(f'{VID}/f_001.png').convert('RGB').crop((700, 185, 1272, 390))
    a = np.array(im).astype(int)
    mx = a.max(axis=2)
    mn = a.min(axis=2)
    mask = ((mx > 120) & ((mx - mn) > 45)) | (mx > 200)
    # drop isolated stars: keep only pixels with enough masked neighbours
    from scipy import ndimage
    lab, n = ndimage.label(mask)
    sizes = ndimage.sum(mask, lab, range(1, n + 1))
    keep = np.isin(lab, [i + 1 for i, s in enumerate(sizes) if s > 120])
    keep = ndimage.binary_closing(keep, iterations=2)
    shadow = ndimage.binary_dilation(keep, iterations=5)
    out = np.zeros((a.shape[0] + 8, a.shape[1] + 8, 4), dtype=np.uint8)
    sh = np.zeros_like(shadow)
    out_shadow = np.zeros((a.shape[0] + 8, a.shape[1] + 8), dtype=bool)
    out_shadow[6:6 + a.shape[0], 6:6 + a.shape[1]] |= shadow
    out_shadow[2:2 + a.shape[0], 2:2 + a.shape[1]] |= shadow
    out[out_shadow] = (18, 10, 28, 255)
    rgb = np.zeros((a.shape[0] + 8, a.shape[1] + 8, 3), dtype=np.uint8)
    rgb[2:2 + a.shape[0], 2:2 + a.shape[1]] = a.astype(np.uint8)
    km = np.zeros(out_shadow.shape, dtype=bool)
    km[2:2 + a.shape[0], 2:2 + a.shape[1]] = keep
    out[km, :3] = rgb[km]
    out[km, 3] = 255
    img = Image.fromarray(out, 'RGBA')
    img = img.crop(img.getbbox())
    img = img.resize((img.width // 2, img.height // 2), Image.LANCZOS)
    img.save(f'{OUT}/Logo.png')
    return img


def starfield(w, h, seed, nebula=True, planets=False):
    rng = random.Random(seed)
    c = Canvas(w, h, seed=seed)
    c.rect(0, 0, w, h, hexc('#07081a'))
    if nebula:
        neb = c.layer()
        for i in range(10):
            x, y = rng.uniform(0, w), rng.uniform(0, h)
            for k in range(5):
                neb.blob(x + rng.uniform(-30, 30), y + rng.uniform(-20, 20), rng.uniform(20, 55), rng.uniform(12, 30),
                         (60, 40, 110, 26), n=12, irregular=0.3)
        c.img.alpha_composite(neb.img)
    for i in range(int(w * h / 180)):
        x, y = rng.randrange(w), rng.randrange(h)
        col = rng.choice([hexc('#ffffff'), hexc('#bfd4ff'), hexc('#ffe9c4'), hexc('#8f9cc8')])
        c.px(x, y, col)
        if rng.random() < 0.04:
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                c.px(x + dx, y + dy, hexc('#4a5a9a'))
    if planets:
        for (x, y, r, a, b) in [(80, 300, 14, '#c9844a', '#8a5030'), (390, 900, 22, '#6a9ad8', '#3a5a9a'),
                                (120, 1350, 10, '#d8c07a', '#9a8040')]:
            c.ellipse(x - r, y - r, x + r, y + r, hexc(b))
            c.ellipse(x - r, y - r, x + r * 0.6, y + r * 0.6, hexc(a))
    return c.img


def meteor():
    c = Canvas(28, 5)
    for i in range(24):
        a = int(255 * (i / 24) ** 1.5)
        c.px(i, 2, (190, 230, 255, a))
        if i > 14:
            c.px(i, 1, (150, 200, 255, a // 2))
            c.px(i, 3, (150, 200, 255, a // 2))
    c.rect(24, 1, 27, 4, hexc('#ffffff'))
    c.img.save(f'{OUT}/Meteor.png')


def moon():
    c = Canvas(18, 18)
    c.ellipse(1, 1, 17, 17, hexc('#d8d4c4'))
    c.ellipse(6, -1, 21, 15, (0, 0, 0, 0))
    c.img.save(f'{OUT}/Moon.png')


def rock_frames():
    """The new rock guy waving 'come play': his floating right hand waves above his head."""
    R = '/home/claude/work/out/Rock'
    body = [Image.open(f'{R}/Handless/Handless_{i:02d}.png') for i in range(10)]
    hl = Image.open(f'{R}/Parts/HandL.png')
    hr = Image.open(f'{R}/Parts/HandR_Glow.png')
    path = [(26, 6), (28, 4), (29, 6), (27, 8), (25, 6), (27, 4), (29, 5), (27, 7)]
    frames = []
    for f, (hx, hy) in enumerate(path):
        img = Image.new('RGBA', (40, 40), (0, 0, 0, 0))
        img.alpha_composite(body[f % 10], (4, 6))
        img.alpha_composite(hl, (4 + 2, 6 + 21 + (f // 2) % 2))
        img.alpha_composite(hr, (4 + hx - 2, 6 + hy))
        frames.append(img)
    d = f'{OUT}/RockWave'
    os.makedirs(d, exist_ok=True)
    for old in os.listdir(d):
        os.remove(os.path.join(d, old))
    for i, im in enumerate(frames):
        im.save(f'{d}/RockWave_{i:02d}.png')
    return frames


def text_img(s, color, scale=1, outline=True):
    atlas = Image.open(FONT)
    cw, ch = 6, 12
    img = Image.new('RGBA', (len(s) * cw + 2, ch + 2), (0, 0, 0, 0))
    for i, chx in enumerate(s):
        code = ord(chx) - 32
        if code <= 0 or code >= 95:
            continue
        g = atlas.crop(((code % 16) * cw, (code // 16) * ch, (code % 16) * cw + cw, (code // 16) * ch + ch))
        col = Image.new('RGBA', g.size, color)
        col.putalpha(g.split()[3])
        if outline:
            dark = Image.new('RGBA', g.size, (18, 10, 28, 255))
            dark.putalpha(g.split()[3])
            img.alpha_composite(dark, (i * cw + 2, 2))
        img.alpha_composite(col, (i * cw + 1, 1))
    if scale > 1:
        img = img.resize((img.width * scale, img.height * scale), Image.NEAREST)
    return img


def bubble():
    """'PLAY GAME!' speech bubble, 2 frames (gentle bob is done in code)."""
    t = text_img('PLAY GAME!', (26, 20, 36, 255), outline=False)
    w, h = t.width + 10, t.height + 8
    for f in range(2):
        c = Canvas(w, h + 6)
        c.rect(1, 0, w - 1, h, hexc('#1a1424'))
        c.rect(0, 1, w, h - 1, hexc('#1a1424'))
        c.rect(1, 1, w - 1, h - 1, hexc('#ffffff'))
        c.poly([(w - 14, h - 1), (w - 8, h - 1), (w - 6 - f, h + 5)], hexc('#1a1424'))
        c.poly([(w - 13, h - 2), (w - 9, h - 2), (w - 7 - f, h + 3)], hexc('#ffffff'))
        c.img.alpha_composite(t, (5, 3))
        c.img.save(f'{OUT}/PlayBubble_{f}.png')


def press_space():
    text_img('PRESS SPACE TO START', (230, 236, 255, 255)).save(f'{OUT}/PressSpace.png')
    text_img('LOADING LEVEL...', (230, 236, 255, 255)).save(f'{OUT}/Loading.png')


def rocket_backdrop():
    starfield(480, 1600, 9, nebula=True, planets=True).save(f'{OUT}/SpaceBackdrop.png')
    starfield(640, 360, 3, nebula=True).save(f'{OUT}/TitleStars.png')


def bubble_ui():
    """9-slice dialogue bubble (border 3) and its tail, for the NPC speech bubbles."""
    c = Canvas(9, 9)
    c.rect(1, 0, 8, 9, hexc('#1a1424'))
    c.rect(0, 1, 9, 8, hexc('#1a1424'))
    c.rect(1, 1, 8, 8, hexc('#fffaf0'))
    os.makedirs('/home/claude/work/out/UI', exist_ok=True)
    c.img.save('/home/claude/work/out/UI/Bubble.png')
    t = Canvas(7, 5)
    t.poly([(0, 0), (6, 0), (3, 4)], hexc('#1a1424'))
    t.poly([(1, 0), (5, 0), (3, 2)], hexc('#fffaf0'))
    t.img.save('/home/claude/work/out/UI/BubbleTail.png')


def preview_gif(earth, logo_img, rock):
    """Animated preview of the title screen (also handy for the trailer)."""
    stars = Image.open(f'{OUT}/TitleStars.png')
    pb = [Image.open(f'{OUT}/PlayBubble_{f}.png') for f in range(2)]
    ps = Image.open(f'{OUT}/PressSpace.png')
    mo = Image.open(f'{OUT}/Moon.png')
    met = Image.open(f'{OUT}/Meteor.png')
    W, H = 640, 360
    out = []
    n = 32
    for f in range(n):
        im = stars.copy()
        im.alpha_composite(mo, (40, 24))
        e = earth[f % len(earth)].resize((300, 300), Image.LANCZOS)
        im.alpha_composite(e, (16, 50))
        lg = logo_img.resize((int(logo_img.width * 1.0), int(logo_img.height * 1.0)), Image.LANCZOS)
        im.alpha_composite(lg, (W - lg.width - 30, 70 + int(2 * math.sin(f / n * math.tau))))
        # meteor
        mx = int(-40 + (f / n) * 900) % 900 - 100
        im.alpha_composite(met.rotate(-20, expand=True), (mx, 20 + int(f * 2.5)))
        # rock standing on the crater rim, waving
        r = rock[(f // 2) % len(rock)].resize((120, 120), Image.NEAREST)
        im.alpha_composite(r, (196, 92))
        b = pb[(f // 6) % 2].resize((pb[0].width * 2, pb[0].height * 2), Image.NEAREST)
        im.alpha_composite(b, (108, 64 + (2 if (f // 4) % 2 else 0)))
        if (f // 6) % 2 == 0:
            p2 = ps.resize((ps.width * 2, ps.height * 2), Image.NEAREST)
            im.alpha_composite(p2, (W - lg.width // 2 - 30 - p2.width // 2, 240))
        out.append(im.convert('RGB').resize((W * 2, H * 2), Image.NEAREST))
    out[0].save('/home/claude/work/out/TitleScreen_preview.gif', save_all=True, append_images=out[1:], duration=110, loop=0)
    out[0].save('/home/claude/work/title_still.png')
    out[5].save('/home/claude/work/title_still5.png')

    # stand-alone character GIF: the rock saying PLAY GAME
    ch = []
    for f in range(16):
        im = Image.new('RGBA', (120, 90), (7, 8, 26, 255))
        r = rock[(f // 2) % len(rock)].resize((80, 80), Image.NEAREST)
        im.alpha_composite(r, (0, 12))
        b = pb[(f // 4) % 2]
        im.alpha_composite(b, (52, 4 + (1 if (f // 4) % 2 else 0)))
        ch.append(im.convert('RGB').resize((360, 270), Image.NEAREST))
    ch[0].save('/home/claude/work/out/RockPlayGame.gif', save_all=True, append_images=ch[1:], duration=120, loop=0)


if __name__ == '__main__':
    e = earth_frames()
    lg = logo()
    meteor()
    moon()
    rk = rock_frames()
    bubble()
    press_space()
    rocket_backdrop()
    bubble_ui()
    preview_gif(e, lg, rk)
    print('logo', lg.size, 'earth', e[0].size)
