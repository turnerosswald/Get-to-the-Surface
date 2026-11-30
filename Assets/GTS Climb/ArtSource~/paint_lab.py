"""Secret lab cut into the surface cliff. Drawn at background pixel scale (16 px = 1 unit).
Outputs a hidden overlay (2 frames: blinking lights) that the game fades in when the
player slips through the crack in the cliff face.
Overlay origin (top-left) in background pixels: LAB_X, LAB_Y."""
import os
from PIL import Image
from painter import Canvas, hexc

LAB_X, LAB_Y = 330, 872
LW, LH = 150, 100
OUT = '/home/claude/work/out/lab'


def draw(frame):
    c = Canvas(LW, LH, seed=11)
    rock = hexc('#3f5f63')
    rock_d = hexc('#2c4245')
    rock_l = hexc('#4e7477')
    # rock frame (the cutaway edge of the cliff)
    c.poly([(8, 98), (14, 30), (24, 14), (60, 6), (110, 8), (150, 4), (150, 100)], rock_d, jag=1.2, step=5)
    # interior cave pocket
    c.poly([(18, 90), (22, 34), (32, 20), (64, 14), (110, 16), (146, 14), (146, 90)], hexc('#22302f'), jag=1.0, step=5)
    # riveted metal back wall panels
    for x in range(30, 146, 22):
        c.rect(x, 22, x + 21, 86, hexc('#46525c'))
        c.rect(x, 22, x + 21, 24, hexc('#5c6a76'))
        c.rect(x + 20, 22, x + 21, 86, hexc('#353f47'))
        for y in (27, 80):
            c.px(x + 2, y, hexc('#7d8b96'))
            c.px(x + 18, y, hexc('#7d8b96'))
    # left-face doorway (the crack seen from inside), lets light in
    c.poly([(3, 90), (6, 72), (12, 66), (18, 72), (20, 90)], hexc('#9bd6e0'))
    c.poly([(5, 90), (8, 75), (12, 70), (16, 75), (18, 90)], hexc('#cdeef2'))

    # metal grate floor with a hazard stripe
    c.rect(18, 88, 150, 92, hexc('#6b747c'))
    c.rect(18, 88, 150, 89, hexc('#8d979f'))
    for x in range(18, 150, 6):
        c.rect(x, 90, x + 3, 92, hexc('#e2b23a') if (x // 6) % 2 else hexc('#2a2a2a'))
    c.rect(18, 92, 150, 100, rock_d)

    # ceiling lamp + light cone
    c.rect(78, 16, 80, 24, hexc('#2b2b2b'))
    c.rect(72, 24, 86, 28, hexc('#3d4750'))
    c.rect(74, 28, 84, 29, hexc('#fff3b0') if frame == 0 else hexc('#ffe58a'))
    cone = c.layer()
    cone.poly([(74, 29), (84, 29), (104, 88), (54, 88)], (255, 240, 170, 38))
    c.img.alpha_composite(cone.img)

    # computer bank on the right
    c.rect(112, 40, 146, 88, hexc('#3a444c'))
    c.rect(112, 40, 146, 42, hexc('#56626c'))
    for i, (sx, sy) in enumerate([(116, 46), (131, 46)]):
        c.rect(sx, sy, sx + 12, sy + 10, hexc('#0d1f14'))
        for ln in range(3):
            w = [9, 6, 8, 5][(ln + frame + i) % 4]
            c.rect(sx + 2, sy + 2 + ln * 3, sx + 2 + w, sy + 3 + ln * 3, hexc('#5fe07a'))
    # blinking buttons
    cols = [hexc('#ff5a4a'), hexc('#ffd24a'), hexc('#4ae0ff'), hexc('#5fe07a')]
    for k in range(8):
        on = (k + frame) % 3 != 0
        c.rect(116 + k * 3.5, 62, 118 + k * 3.5, 64, cols[k % 4] if on else hexc('#2a2f33'))
    # tape reels
    for rx in (120, 136):
        c.ellipse(rx - 4, 68, rx + 4, 76, hexc('#1e2328'))
        c.ellipse(rx - 2, 70, rx + 2, 74, hexc('#8d979f'))

    # glass tank with a glowing core sample (references the core far below)
    c.rect(36, 48, 52, 52, hexc('#56626c'))
    c.rect(37, 52, 51, 82, hexc('#2f4a55'))
    c.rect(38, 53, 50, 81, hexc('#3d6a78'))
    c.rect(36, 82, 52, 88, hexc('#56626c'))
    glow = hexc('#ff9a2a') if frame == 0 else hexc('#ffb84a')
    c.blob(44, 68, 4.5, 5.5, hexc('#e0561a'), n=10)
    c.blob(44, 67, 3, 3.5, glow, n=8)
    c.px(43, 65, hexc('#fff0a0'))
    for by in (58, 61, 75):
        c.px(41 + (by + frame) % 6, by, hexc('#9fe6f2'))
    c.line([(39, 54), (39, 80)], hexc('#9fe6f2'))

    # blueprint on the wall: Earth cross-section with a drill line to the core
    c.rect(58, 34, 92, 58, hexc('#2a5aa8'))
    c.rect(58, 34, 92, 35, hexc('#5a8ad8'))
    c.ellipse(64, 38, 84, 56, hexc('#4a7ac8'))
    c.ellipse(70, 43, 78, 51, hexc('#86b2ee'))
    c.ellipse(72, 45, 76, 49, hexc('#ffd24a'))
    c.line([(74, 38), (74, 47)], hexc('#ffffff'))
    c.rect(86, 38, 90, 39, hexc('#cfe0ff'))
    c.rect(86, 41, 90, 42, hexc('#cfe0ff'))
    c.rect(86, 44, 89, 45, hexc('#cfe0ff'))
    # red "?" scrawled on it
    c.line([(80, 52), (82, 50), (84, 52), (82, 54)], hexc('#ff5a4a'))
    c.px(82, 56, hexc('#ff5a4a'))

    # desk with mug and papers
    c.rect(60, 74, 100, 76, hexc('#7a5634'))
    c.rect(62, 76, 64, 88, hexc('#5a3d24'))
    c.rect(96, 76, 98, 88, hexc('#5a3d24'))
    c.rect(66, 71, 76, 74, hexc('#e8e4d8'))
    c.rect(68, 70, 78, 72, hexc('#f6f2e6'))
    c.rect(88, 69, 92, 74, hexc('#d8d8d8'))
    c.rect(92, 70, 93, 72, hexc('#d8d8d8'))
    if frame == 1:
        c.px(89, 67, hexc('#ffffff'))
        c.px(90, 66, hexc('#ffffff'))
    else:
        c.px(90, 67, hexc('#ffffff'))

    # ladder up to a hatch
    for y in range(18, 88, 5):
        c.rect(102, y, 108, y + 1, hexc('#8d979f'))
    c.rect(101, 16, 102, 88, hexc('#6b747c'))
    c.rect(108, 16, 109, 88, hexc('#6b747c'))
    c.rect(98, 12, 112, 16, hexc('#56626c'))

    # stalactite drips from the rock ceiling
    for x in (30, 50, 95, 140):
        c.poly([(x - 2, 18), (x + 2, 18), (x, 24)], rock_l)
    return c.img


def main():
    os.makedirs(OUT, exist_ok=True)
    for f in range(2):
        draw(f).save(f'{OUT}/Lab_{f}.png')
    big = Image.new('RGBA', (LW * 4 * 2 + 8, LH * 4), (0, 0, 0, 255))
    for f in range(2):
        im = Image.open(f'{OUT}/Lab_{f}.png').resize((LW * 4, LH * 4), Image.NEAREST)
        big.alpha_composite(im, (f * (LW * 4 + 8), 0))
    big.save('/home/claude/work/lab_preview.png')
    print('lab origin px', LAB_X, LAB_Y)


if __name__ == '__main__':
    main()
