"""v7: the family at the launch pad - frozen solid, lifeless. And the memory shards."""
import os
import numpy as np
from PIL import Image
NPC = '/home/claude/work/out/NPC'
OUT = '/home/claude/work/out/Story'
os.makedirs(OUT, exist_ok=True)


def freeze(img):
    a = np.array(img).astype(float)
    rgb = a[..., :3]
    lum = rgb @ np.array([0.3, 0.59, 0.11])
    ice = np.stack([lum * 0.72 + 30, lum * 0.82 + 38, lum * 0.95 + 52], -1)
    a[..., :3] = np.clip(ice, 0, 255)
    # frost on top edges
    h, w = lum.shape
    for x in range(w):
        col = np.where(a[:, x, 3] > 0)[0]
        if len(col):
            y = col[0]
            a[y, x, :3] = (235, 245, 255)
            if y + 1 < h and x % 2 == 0:
                a[y + 1, x, :3] = (210, 230, 250)
    return Image.fromarray(a.astype(np.uint8), 'RGBA')


def dead_eyes(img):
    # the glowing eyes/cracks go dark: any very bright saturated pixel -> dark grey-blue
    a = np.array(img)
    rgb = a[..., :3].astype(int)
    sat = rgb.max(-1) - rgb.min(-1)
    m = (sat > 90) & (rgb.max(-1) > 180) & (a[..., 3] > 0)
    a[m, :3] = (52, 60, 78)
    return Image.fromarray(a, 'RGBA')


for name, pose in (('Mother', 'lying'), ('Father', 'slumped'), ('Shale', 'slumped')):
    base = Image.open(f'{NPC}/{name}/{name}_00.png').convert('RGBA')
    img = freeze(dead_eyes(base))
    if pose == 'lying':
        img = img.rotate(90, expand=True)
        bbox = img.getbbox()
        img = img.crop(bbox)
        can = Image.new('RGBA', (44, 24), (0, 0, 0, 0))
        can.alpha_composite(img, ((44 - img.width) // 2, 24 - img.height))
        img = can
    else:
        # slumped: squash a little and tilt
        img = img.resize((img.width, int(img.height * 0.9)), Image.NEAREST).rotate(-12, expand=True)
        img = img.crop(img.getbbox())
        can = Image.new('RGBA', (36, 40), (0, 0, 0, 0))
        can.alpha_composite(img, ((36 - img.width) // 2, 40 - img.height))
        img = can
    img.save(f'{OUT}/{name}_Dead.png')

# memory shard: 10 x 14 pale violet crystal, 4 pulse frames
for f in range(4):
    im = Image.new('RGBA', (12, 16), (0, 0, 0, 0))
    glow = (0, 40, 80, 40)[f]
    px = im.load()
    for y in range(16):
        for x in range(12):
            dx = abs(x - 5.5)
            if y < 3:
                inside = dx <= y * 0.8
            elif y < 11:
                inside = dx <= 3
            else:
                inside = dx <= (15 - y) * 0.9
            if inside:
                c = (200 + glow // 2, 170 + glow // 2, 255, 255)
                if x < 5:
                    c = (150 + glow, 120 + glow, 230, 255)
                if x == 6 and 3 < y < 11:
                    c = (255, 245, 255, 255)
                px[x, y] = c
    # outline
    a = np.array(im)
    m = a[..., 3] > 0
    edge = np.zeros_like(m)
    edge[1:] |= m[:-1]; edge[:-1] |= m[1:]; edge[:, 1:] |= m[:, :-1]; edge[:, :-1] |= m[:, 1:]
    edge &= ~m
    a[edge] = (60, 30, 90, 255)
    Image.fromarray(a, 'RGBA').save(f'{OUT}/Memory_{f}.png')

prev = Image.new('RGBA', (140, 44), (60, 70, 90, 255))
for k, n in enumerate(('Mother', 'Father', 'Shale')):
    im = Image.open(f'{OUT}/{n}_Dead.png')
    prev.alpha_composite(im, (k * 46, 44 - im.height))
prev.alpha_composite(Image.open(f'{OUT}/Memory_0.png'), (128, 10))
prev.resize((560, 176), Image.NEAREST).save('/home/claude/work/v5/family_preview.png')
print('ok')
