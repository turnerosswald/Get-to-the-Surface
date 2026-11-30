"""Blue magnet circle drawn around each limb while it's thrown, so you can count 2 vs 4 at a glance."""
import math, os
from PIL import Image
from painter import Canvas, hexc
OUT = '/home/claude/work/out/CharFX/LimbHalo'
os.makedirs(OUT, exist_ok=True)
for f in range(6):
    S = 26
    c = Canvas(S, S)
    r = 9.5 + math.sin(f / 6 * math.tau) * 1.2
    for k in range(96):
        a = k / 96 * math.tau
        for dr, col in ((0, (74, 224, 255, 255)), (-1, (180, 248, 255, 200)), (1, (40, 150, 220, 160))):
            c.px(S / 2 + math.cos(a) * (r + dr), S / 2 + math.sin(a) * (r + dr), col)
    # four sparks orbiting
    for k in range(4):
        a = k / 4 * math.tau + f / 6 * (math.tau / 4)
        c.px(S / 2 + math.cos(a) * (r + 2), S / 2 + math.sin(a) * (r + 2), (255, 255, 255, 255))
    c.img.save(f'{OUT}/LimbHalo_{f:02d}.png')
print('ok')
