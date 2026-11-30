"""The decoy 'you made it!' sign on the Surface riverbank (v5)."""
from PIL import Image
F = {  # 3x5 pixel font
    'C': ['111', '100', '100', '100', '111'], 'O': ['111', '101', '101', '101', '111'], 'N': ['101', '111', '111', '111', '101'],
    'G': ['111', '100', '101', '101', '111'], 'R': ['110', '101', '110', '101', '101'], 'A': ['010', '101', '111', '101', '101'],
    'T': ['111', '010', '010', '010', '010'], 'S': ['111', '100', '111', '001', '111'], '!': ['1', '1', '1', '0', '1'],
    'Y': ['101', '101', '010', '010', '010'], 'U': ['101', '101', '101', '101', '111'], 'M': ['101', '111', '111', '101', '101'],
    'D': ['110', '101', '101', '101', '110'], 'E': ['111', '100', '110', '100', '111'], 'I': ['111', '010', '010', '010', '111'],
    ' ': ['0', '0', '0', '0', '0'], 'H': ['101', '101', '111', '101', '101'], 'F': ['111', '100', '110', '100', '100'],
}


def text_w(t):
    return sum(len(F[c][0]) + 1 for c in t) - 1


def draw(img, t, x, y, col):
    for c in t:
        g = F[c]
        for j, row in enumerate(g):
            for i, b in enumerate(row):
                if b == '1':
                    img.putpixel((x + i, y + j), col)
        x += len(g[0]) + 1


W, H = 52, 36
img = Image.new('RGBA', (W, H), (0, 0, 0, 0))
wood, dark, light, ink = (150, 98, 52, 255), (92, 58, 30, 255), (186, 130, 74, 255), (60, 30, 16, 255)
# posts
for x in (10, 11, 40, 41):
    for y in (20, 35):
        pass
for y in range(18, H):
    for x in (10, 11, 40, 41):
        img.putpixel((x, y), dark if x in (11, 41) else wood)
# board
for y in range(2, 22):
    for x in range(1, W - 1):
        c = wood
        if y in (2, 21) or x in (1, W - 2):
            c = dark
        elif y == 3:
            c = light
        elif (y - 4) % 6 == 5:
            c = (128, 82, 42, 255)
        img.putpixel((x, y), c)
# nails
for p in ((3, 4), (W - 4, 4), (3, 19), (W - 4, 19)):
    img.putpixel(p, (200, 200, 200, 255))
t1, t2 = 'CONGRATS!', 'YOU MADE IT'
draw(img, t1, (W - text_w(t1)) // 2, 6, ink)
draw(img, t2, (W - text_w(t2)) // 2, 13, ink)
# grass tufts at the post feet
for x, y in ((8, 35), (9, 34), (12, 35), (38, 35), (43, 34), (42, 35)):
    img.putpixel((x, y), (96, 160, 64, 255))
img.save('/home/claude/work/out/Platforms/SurfaceSign.png')
img.resize((W * 6, H * 6), Image.NEAREST).save('/home/claude/work/v5/sign_preview.png')
print('ok')
