"""NPC idle animations, character FX, and the pixel font atlas.
NPCs and character FX are drawn at the CHARACTER's pixel density (32 px = 1 unit once the
Rock Elemental is scaled to 0.5), so they sit naturally next to the player."""
import math
import os
from PIL import Image, ImageFont, ImageDraw
from painter import Canvas, hexc

OUT = '/home/claude/work/out'
NPC = f'{OUT}/NPC'
FX = f'{OUT}/CharFX'
os.makedirs(NPC, exist_ok=True)
os.makedirs(FX, exist_ok=True)


def save_frames(folder, name, frames):
    d = os.path.join(folder, name)
    os.makedirs(d, exist_ok=True)
    for i, f in enumerate(frames):
        f.save(os.path.join(d, f'{name}_{i:02d}.png'))


OUTLINE = hexc('#1a1420')
LID = (70, 70, 70, 255)


def outline(img, col=OUTLINE):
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
                    a[x, y] = col
                    break
    return img


# --------------------------------------------------------------- NPCs
def cinder():
    """A small ember spirit: flickering flame body with two dark eyes. 4 frames."""
    frames = []
    for f in range(4):
        c = Canvas(18, 22, seed=f)
        sway = [0, 1, 0, -1][f]
        c.poly([(3, 21), (2, 13), (5, 7), (8 + sway, 1), (10, 6), (13, 4 + f % 2), (15, 12), (15, 21)], hexc('#fb5510'))
        c.poly([(5, 21), (4, 14), (7, 9), (9 + sway, 5), (11, 10), (13, 14), (13, 21)], hexc('#fd8d16'))
        c.poly([(7, 21), (6, 16), (9, 12), (11, 16), (11, 21)], hexc('#feeb4f'))
        c.rect(6, 15, 8, 18, hexc('#2a1010'))
        c.rect(10, 15, 12, 18, hexc('#2a1010'))
        c.px(6, 15, hexc('#ffffff'))
        c.px(10, 15, hexc('#ffffff'))
        if f % 2:
            c.px(8 + sway, 0, hexc('#fed534'))
        frames.append(outline(c.img, hexc('#5a1408')))
    save_frames(NPC, 'Cinder', frames)


def pip():
    """Bat hanging upside down. Frame 2 blinks, frame 3 wiggles a wing."""
    frames = []
    for f in range(4):
        c = Canvas(18, 14)
        body = hexc('#4a3a5a')
        c.rect(8, 0, 10, 2, hexc('#2a2030'))          # feet on the ceiling
        c.ellipse(5, 2, 13, 11, body)
        c.poly([(5, 4), (0, 2 if f != 3 else 5), (1, 8), (5, 9)], hexc('#3a2a4a'))
        c.poly([(13, 4), (18, 2), (17, 8), (13, 9)], hexc('#3a2a4a'))
        c.poly([(6, 10), (7, 13), (8, 11)], body)       # ears (pointing down)
        c.poly([(12, 10), (11, 13), (10, 11)], body)
        if f != 2:
            c.px(7, 7, hexc('#ffe58a'))
            c.px(10, 7, hexc('#ffe58a'))
        else:
            c.px(7, 7, hexc('#2a2030'))
            c.px(10, 7, hexc('#2a2030'))
        c.px(8, 5, hexc('#ffffff'))
        frames.append(outline(c.img))
    save_frames(NPC, 'Pip', frames)


def rock_person(name, base, mid, dark, accent, height=32, scarf=None, frames_n=2):
    """Built in the same way as the Rock Elemental: blocky grey body, white eyes."""
    frames = []
    for f in range(frames_n):
        c = Canvas(24, height)
        y0 = height - 30
        bob = 1 if f == 1 else 0
        # legs
        c.rect(8, y0 + 23, 11, y0 + 30, dark)
        c.rect(13, y0 + 23, 16, y0 + 30, dark)
        # body
        c.rect(7, y0 + 11 + bob, 17, y0 + 24, mid)
        c.rect(7, y0 + 11 + bob, 9, y0 + 24, base)
        # arms
        c.rect(4, y0 + 12 + bob, 7, y0 + 21, dark)
        c.rect(17, y0 + 12 + bob, 20, y0 + 21, dark)
        # head
        c.rect(7, y0 + 1 + bob, 17, y0 + 11 + bob, mid)
        c.rect(7, y0 + 1 + bob, 17, y0 + 3 + bob, base)
        c.rect(9, y0 + 5 + bob, 11, y0 + 7 + bob, hexc('#ffffff'))
        c.rect(13, y0 + 5 + bob, 15, y0 + 7 + bob, hexc('#ffffff'))
        c.px(10, y0 + 6 + bob, hexc('#101010'))
        c.px(14, y0 + 6 + bob, hexc('#101010'))
        if accent:
            accent(c, y0, bob, f)
        if scarf:
            c.rect(7, y0 + 11 + bob, 17, y0 + 13 + bob, scarf)
            c.rect(14, y0 + 13 + bob, 16, y0 + 17 + bob, scarf)
        frames.append(outline(c.img))
    save_frames(NPC, name, frames)


def flint_variants():
    # Flint: the rival. Brown-red rock with a chipped head and a frown; later a scarf (softened).
    def frown(c, y0, bob, f):
        c.line([(9, y0 + 9 + bob), (15, y0 + 9 + bob)], hexc('#2a1a14'))
        c.poly([(15, y0 + 1 + bob), (17, y0 + 1 + bob), (17, y0 + 4 + bob)], (0, 0, 0, 0))
        c.line([(9, y0 + 4 + bob), (11, y0 + 5 + bob)], hexc('#2a1a14'))
        c.line([(15, y0 + 4 + bob), (13, y0 + 5 + bob)], hexc('#2a1a14'))
    rock_person('Flint', hexc('#a8786a'), hexc('#8a5a4c'), hexc('#5e3a30'), frown)

    def smile(c, y0, bob, f):
        c.line([(10, y0 + 9 + bob), (14, y0 + 9 + bob)], hexc('#2a1a14'))
        c.px(9, y0 + 8 + bob, hexc('#2a1a14'))
        c.px(15, y0 + 8 + bob, hexc('#2a1a14'))
    rock_person('FlintScarf', hexc('#a8786a'), hexc('#8a5a4c'), hexc('#5e3a30'), smile, scarf=hexc('#d8443a'))


def pebble():
    """Little sibling: small, round, pale grey with a flower on its head. 3 frames (hop)."""
    frames = []
    for f in range(3):
        c = Canvas(16, 20)
        hop = [0, -2, 0][f]
        c.ellipse(2, 6 + hop, 14, 18 + hop, hexc('#9a9a9a'))
        c.ellipse(3, 7 + hop, 9, 12 + hop, hexc('#bdbdbd'))
        c.rect(4, 17 + hop, 6, 20, hexc('#6a6a6a'))
        c.rect(10, 17 + hop, 12, 20, hexc('#6a6a6a'))
        c.rect(5, 10 + hop, 7, 12 + hop, hexc('#ffffff'))
        c.rect(9, 10 + hop, 11, 12 + hop, hexc('#ffffff'))
        c.px(6, 11 + hop, hexc('#101010'))
        c.px(10, 11 + hop, hexc('#101010'))
        c.line([(8, 6 + hop), (8, 3 + hop)], hexc('#3f8636'))
        c.rect(6, 1 + hop, 11, 4 + hop, hexc('#f28fb0'))
        c.px(8, 2 + hop, hexc('#f4e36a'))
        frames.append(outline(c.img))
    save_frames(NPC, 'Pebble', frames)


def archivist():
    """A crumbling sandstone statue; eyes glow when it speaks. 3 frames (eye pulse)."""
    frames = []
    for f in range(3):
        c = Canvas(22, 38)
        st, st_l, st_d = hexc('#a08f62'), hexc('#c5b27f'), hexc('#5b4e2c')
        c.rect(3, 32, 19, 38, st_d)          # plinth
        c.rect(2, 31, 20, 33, st)
        c.poly([(6, 31), (5, 14), (8, 10), (14, 10), (17, 14), (16, 31)], st)
        c.poly([(6, 31), (5, 14), (8, 10), (9, 31)], st_l)
        c.rect(7, 2, 15, 11, st)
        c.rect(7, 2, 9, 11, st_l)
        c.rect(6, 1, 16, 3, st_d)            # crown band
        glow = [hexc('#4ae0ff'), hexc('#9ff2ff'), hexc('#4ae0ff')][f]
        c.rect(8, 5, 10, 6, glow)
        c.rect(12, 5, 14, 6, glow)
        c.line([(11, 14), (9, 20), (12, 25)], st_d)   # crack
        c.rect(4, 15, 6, 25, st)              # folded arms
        c.rect(16, 15, 18, 25, st)
        c.rect(6, 19, 16, 21, st_d)
        frames.append(outline(c.img))
    save_frames(NPC, 'Archivist', frames)


def flopsworth():
    """Sea lion with a tiny monocle. 2 frames (head bob)."""
    frames = []
    for f in range(2):
        c = Canvas(36, 26)
        body, light, dark = hexc('#6a5a52'), hexc('#8a7a70'), hexc('#4a3e38')
        c.poly([(2, 25), (6, 16), (14, 12), (24, 12), (30, 18), (34, 25)], body)
        c.poly([(6, 16), (14, 12), (24, 12), (20, 15), (10, 18)], light)
        hy = 2 if f else 0
        c.ellipse(20, 1 + hy, 32, 12 + hy, body)
        c.ellipse(28, 6 + hy, 35, 11 + hy, light)
        c.px(26, 5 + hy, hexc('#101010'))
        c.ellipse(24, 3 + hy, 29, 8 + hy, None) if False else None
        c.d.ellipse([24, 3 + hy, 28, 7 + hy], outline=hexc('#e2b23a'))
        c.line([(28, 7 + hy), (28, 12 + hy)], hexc('#e2b23a'))
        for wx in (30, 32):
            c.px(wx, 9 + hy, hexc('#d8d8d8'))
        c.poly([(4, 25), (0, 22), (2, 26)], dark)
        c.poly([(16, 24), (20, 20), (22, 25)], dark)   # flipper
        frames.append(outline(c.img))
    save_frames(NPC, 'Flopsworth', frames)


def shell():
    """Ancient turtle with moss on its shell. 2 frames (head out / blink)."""
    frames = []
    for f in range(2):
        c = Canvas(34, 20)
        c.ellipse(4, 4, 28, 18, hexc('#3f6a4a'))
        c.ellipse(6, 5, 26, 14, hexc('#4f845a'))
        for (x, y) in [(10, 7), (16, 6), (21, 8), (13, 11)]:
            c.rect(x, y, x + 3, y + 2, hexc('#355a3e'))
        c.rect(8, 4, 13, 6, hexc('#6aa24a'))
        c.rect(4, 15, 28, 18, hexc('#c9b27a'))
        hx = 1 if f else 0
        c.ellipse(26 + hx, 8, 34, 15, hexc('#8a9a6a'))
        c.px(31 + hx, 10, hexc('#101010') if f == 0 else hexc('#6a7a4a'))
        c.rect(6, 17, 10, 20, hexc('#8a9a6a'))
        c.rect(22, 17, 26, 20, hexc('#8a9a6a'))
        frames.append(outline(c.img))
    save_frames(NPC, 'Shell', frames)


def marrow():
    """Dr. Marrow: a scientist in a lab coat and goggles. 3 frames (scribbling on a clipboard)."""
    frames = []
    for f in range(3):
        c = Canvas(20, 36)
        skin, coat, coat_d = hexc('#c88a62'), hexc('#eef0f2'), hexc('#b8bcc6')
        c.rect(6, 28, 9, 36, hexc('#3a3f55'))
        c.rect(11, 28, 14, 36, hexc('#3a3f55'))
        c.poly([(4, 30), (5, 13), (15, 13), (16, 30)], coat)
        c.poly([(12, 13), (15, 13), (16, 30), (12, 30)], coat_d)
        c.rect(9, 13, 11, 22, hexc('#4a7ac8'))     # shirt/tie
        c.rect(6, 3, 14, 13, skin)
        c.rect(5, 1, 15, 4, hexc('#e8e8e8'))        # white hair
        c.rect(4, 3, 6, 8, hexc('#e8e8e8'))
        c.rect(14, 3, 16, 8, hexc('#e8e8e8'))
        c.rect(6, 6, 14, 8, hexc('#3a3a3a'))         # goggles strap
        c.rect(7, 5, 9, 8, hexc('#8fd0ff'))
        c.rect(11, 5, 13, 8, hexc('#8fd0ff'))
        c.rect(14, 17, 19, 24, hexc('#a07a44'))      # clipboard
        c.rect(15, 18, 18, 23, hexc('#f6f2e6'))
        c.line([(15, 19 + f), (17, 19 + f)], hexc('#5a5a5a'))
        c.rect(3, 15, 5, 24, coat)
        frames.append(outline(c.img))
    save_frames(NPC, 'Marrow', frames)


def gale():
    """A goose wearing tiny aviator goggles. 4 frames (wing flap)."""
    frames = []
    for f in range(4):
        c = Canvas(26, 22)
        body, dark = hexc('#eef0f2'), hexc('#b8bcc6')
        c.ellipse(4, 9, 20, 19, body)
        c.rect(15, 2, 18, 12, body)
        c.ellipse(14, 0, 21, 6, body)
        c.poly([(21, 3), (26, 4), (21, 5)], hexc('#e8a03a'))
        c.rect(15, 1, 20, 3, hexc('#7a5634'))
        c.rect(17, 1, 19, 3, hexc('#8fd0ff'))
        wing = [[(6, 12), (0, 6), (12, 11)], [(6, 12), (1, 10), (12, 12)], [(6, 13), (0, 16), (12, 13)], [(6, 12), (1, 10), (12, 12)]][f]
        c.poly(wing, dark)
        c.rect(9, 19, 10, 22, hexc('#e8a03a'))
        c.rect(13, 19, 14, 22, hexc('#e8a03a'))
        frames.append(outline(c.img))
    save_frames(NPC, 'Gale', frames)


def talk_icon():
    """Small speech-bubble icon shown over NPCs you haven't talked to."""
    frames = []
    for f in range(2):
        c = Canvas(11, 11)
        y = 0 if f == 0 else 1
        c.rect(0, y, 11, y + 7, hexc('#ffffff'))
        c.poly([(3, y + 7), (6, y + 7), (3, y + 10)], hexc('#ffffff'))
        for x in (2, 5, 8):
            c.px(x, y + 3, hexc('#1a1420'))
        frames.append(c.img)
    save_frames(NPC, 'TalkIcon', frames)


# --------------------------------------------------------------- character FX (32 px = 1 unit)
def magnet_rings():
    """Blue circles that burst out when the hands eject (and collapse in when recalled)."""
    frames = []
    for f in range(7):
        S = 36
        c = Canvas(S, S)
        r = 3 + f * 2.4
        a = int(255 * (1 - f / 7) ** 0.7)
        cx = cy = S / 2
        for k in range(48):
            ang = k / 48 * math.tau
            x = cx + math.cos(ang) * r
            y = cy + math.sin(ang) * r
            c.px(x, y, (74, 224, 255, a))
            if f < 4:
                c.px(x + math.cos(ang) * -1, y + math.sin(ang) * -1, (159, 242, 255, a))
        if f < 3:
            r2 = r * 0.5
            for k in range(24):
                ang = k / 24 * math.tau + 0.2
                c.px(cx + math.cos(ang) * r2, cy + math.sin(ang) * r2, (210, 250, 255, a))
        for k in range(8):           # outward sparks
            ang = k / 8 * math.tau + f * 0.1
            d = r + 2 + f
            c.px(cx + math.cos(ang) * d, cy + math.sin(ang) * d, (255, 255, 255, a))
        frames.append(c.img)
    save_frames(FX, 'MagnetRing', frames)

    dot = Canvas(3, 3)
    dot.px(1, 1, hexc('#ffffff'))
    dot.px(0, 1, (74, 224, 255, 200))
    dot.px(2, 1, (74, 224, 255, 200))
    dot.px(1, 0, (74, 224, 255, 200))
    dot.px(1, 2, (74, 224, 255, 200))
    save_frames(FX, 'TetherDot', [dot.img])


def dust():
    frames = []
    for f in range(5):
        c = Canvas(24, 10)
        for side in (-1, 1):
            x = 12 + side * (3 + f * 2)
            r = max(1, 3 - f * 0.5)
            a = int(230 * (1 - f / 5))
            c.ellipse(x - r, 7 - f * 0.6 - r, x + r, 7 - f * 0.6 + r, (210, 200, 190, a))
        frames.append(c.img)
    save_frames(FX, 'Dust', frames)


def charge_glow():
    """Ring of sparks under the feet while charging a jump (3 intensity frames)."""
    frames = []
    for f in range(3):
        c = Canvas(20, 6)
        w = 4 + f * 3
        col = [hexc('#9ff2ff'), hexc('#ffe58a'), hexc('#ff9a2a')][f]
        c.ellipse(10 - w, 2, 10 + w, 5, (col[0], col[1], col[2], 120))
        for k in range(2 + f * 2):
            c.px(10 - w + k * (2 * w) / max(1, (1 + f * 2)), 1 + (k % 2), col)
        frames.append(c.img)
    save_frames(FX, 'ChargeGlow', frames)


def blink_lid():
    """1x2 dark lid pixels placed over the eyes for blinks (drawn at the body sprite's scale)."""
    c = Canvas(2, 4)
    c.rect(0, 0, 2, 4, LID)
    save_frames(FX, 'EyeLid', [c.img])


# --------------------------------------------------------------- pixel font
def font_atlas():
    F = ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSansMono.ttf', 10)
    cw, ch = 6, 12
    cols, rows = 16, 6
    img = Image.new('RGBA', (cols * cw, rows * ch), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.fontmode = '1'
    for i in range(95):
        code = 32 + i
        x = (i % cols) * cw
        y = (i // cols) * ch
        d.text((x, y), chr(code), font=F, fill=(255, 255, 255, 255))
    os.makedirs(f'{OUT}/UI', exist_ok=True)
    img.save(f'{OUT}/UI/PixelFont.png')
    print('font atlas', img.size, 'cell', cw, ch)


def sheet():
    items = []
    for folder in (NPC, FX):
        for name in sorted(os.listdir(folder)):
            fr = sorted(os.listdir(os.path.join(folder, name)))
            items.append([Image.open(os.path.join(folder, name, x)) for x in fr])
    S = 4
    W = 1400
    sh = Image.new('RGBA', (W, 1000), (60, 70, 90, 255))
    x = y = 0
    rowh = 0
    for frames in items:
        for im in frames:
            big = im.resize((im.width * S, im.height * S), Image.NEAREST)
            if x + big.width > W:
                x = 0
                y += rowh + 8
                rowh = 0
            sh.alpha_composite(big, (x, y))
            x += big.width + 6
            rowh = max(rowh, big.height)
        x += 20
    sh.crop((0, 0, W, y + rowh + 4)).save('/home/claude/work/npc_sheet.png')


if __name__ == '__main__':
    cinder(); pip(); flint_variants(); pebble(); archivist(); flopsworth(); shell(); marrow(); gale(); talk_icon()
    magnet_rings(); dust(); charge_glow(); blink_lid()
    font_atlas()
    sheet()
