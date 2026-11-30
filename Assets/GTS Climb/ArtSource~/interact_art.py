"""v6 interactables: lever, glowing rune overlay, lab terminal, gravity button, rocket blueprint."""
import os
from PIL import Image, ImageDraw
OUT = '/home/claude/work/out/Interact'
os.makedirs(OUT, exist_ok=True)
OL = (24, 18, 22, 255)


def save(img, name):
    img.save(f'{OUT}/{name}.png')


# lever: stone base + wooden stick (0 = up/left, 1 = pulled/right)
for k, ang in enumerate((-1, 1)):
    im = Image.new('RGBA', (14, 16), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.rectangle([2, 11, 11, 15], fill=(110, 96, 70, 255), outline=OL)
    d.line([(3, 12), (10, 12)], fill=(150, 134, 100, 255))
    top = (7 + 5 * ang, 2)
    d.line([(7, 11), top], fill=OL, width=3)
    d.line([(7, 11), top], fill=(150, 98, 52, 255), width=1)
    d.ellipse([top[0] - 2, top[1] - 2, top[0] + 2, top[1] + 2], fill=(200, 60, 50, 255), outline=OL)
    save(im, f'Lever_{k}')

# rune glow overlay for the carved panel in the ruins (36 x 32), 4 pulse frames
for f in range(4):
    im = Image.new('RGBA', (36, 32), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    a = (70, 120, 170, 120)[f]
    for (x, y) in [(6, 6), (14, 6), (22, 6), (30, 6), (6, 14), (22, 14), (14, 22), (30, 22), (6, 22)]:
        d.rectangle([x - 2, y - 2, x + 1, y + 1], fill=(90, 230, 255, a))
    d.rectangle([0, 0, 35, 31], outline=(90, 230, 255, a // 2))
    save(im, f'Runes_{f}')

# terminal: 18 x 22, screen flicker frames
for f in range(3):
    im = Image.new('RGBA', (18, 22), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.rectangle([1, 1, 16, 13], fill=(70, 74, 82, 255), outline=OL)
    scr = [(40, 170, 90, 255), (60, 200, 110, 255), (40, 150, 80, 255)][f]
    d.rectangle([3, 3, 14, 11], fill=(18, 40, 28, 255))
    for i, y in enumerate((4, 6, 8, 10)):
        ln = [9, 6, 10, 4][(i + f) % 4]
        d.line([(4, y), (4 + ln, y)], fill=scr)
    d.rectangle([7, 14, 10, 18], fill=(60, 62, 70, 255), outline=OL)
    d.rectangle([2, 18, 15, 21], fill=(90, 94, 104, 255), outline=OL)
    d.point((13, 19), fill=(255, 80, 60, 255) if f != 1 else (120, 40, 30, 255))
    save(im, f'Terminal_{f}')

# gravity button: 14 x 14 (0 = up, 1 = pressed / glowing)
for k in range(2):
    im = Image.new('RGBA', (14, 14), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.rectangle([3, 8, 10, 13], fill=(90, 94, 104, 255), outline=OL)
    top = 5 if k == 0 else 7
    col = (230, 60, 60, 255) if k == 0 else (120, 220, 255, 255)
    d.rectangle([4, top, 9, 8], fill=col, outline=OL)
    d.text((0, 0), '', fill=OL)
    if k:
        d.rectangle([0, 3, 13, 13], outline=(120, 220, 255, 90))
    save(im, f'GravityButton_{k}')

# rocket blueprint (shown on the lab terminal), 200 x 130
im = Image.new('RGBA', (200, 130), (24, 70, 150, 255))
d = ImageDraw.Draw(im)
for x in range(0, 200, 10):
    d.line([(x, 0), (x, 129)], fill=(36, 88, 170, 255))
for y in range(0, 130, 10):
    d.line([(0, y), (199, y)], fill=(36, 88, 170, 255))
W = (230, 240, 255, 255)
cx = 70
d.polygon([(cx, 12), (cx + 14, 36), (cx + 14, 92), (cx - 14, 92), (cx - 14, 36)], outline=W)
d.ellipse([cx - 6, 42, cx + 6, 54], outline=W)
d.polygon([(cx - 14, 72), (cx - 28, 100), (cx - 14, 92)], outline=W)
d.polygon([(cx + 14, 72), (cx + 28, 100), (cx + 14, 92)], outline=W)
d.line([(cx - 8, 92), (cx - 10, 104), (cx + 10, 104), (cx + 8, 92)], fill=W)
for y in (60, 66):
    d.line([(cx - 14, y), (cx + 14, y)], fill=W)
# measurement lines and a tiny rock in the cockpit
d.line([(cx + 34, 12), (cx + 34, 104)], fill=W)
d.line([(cx + 30, 12), (cx + 38, 12)], fill=W)
d.line([(cx + 30, 104), (cx + 38, 104)], fill=W)
d.rectangle([cx - 3, 46, cx + 2, 51], fill=(200, 170, 130, 255))
d.line([(cx + 2, 48), (130, 30)], fill=W)
d.rectangle([128, 24, 196, 36], outline=W)
d.line([(cx + 12, 80), (130, 70)], fill=W)
d.rectangle([128, 64, 196, 76], outline=W)
d.line([(cx, 104), (130, 110)], fill=W)
d.rectangle([128, 104, 196, 116], outline=W)
d.text((131, 26), 'PILOT: ROCK', fill=W)
d.text((131, 66), 'FUEL: MAGMA', fill=W)
d.text((131, 106), 'DEST: ???', fill=W)
d.text((6, 116), 'MK-I  "SURFACE"', fill=W)
save(im, 'Blueprint')
print('ok')
