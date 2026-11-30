"""In-game style mock screenshots at the real camera framing (ortho 5.4, 16:9), with the
half-size Rock Elemental, platforms, NPCs and a magnet ring - to check scale and readability."""
import sys
sys.path.insert(0, '/home/claude/work/art')
from PIL import Image
import layout as L

S = 4  # output pixels per character pixel... bg pixel = 2 character pixels
bg = Image.open('/home/claude/work/layout_clean.png').convert('RGBA')
rock = '/home/claude/src/Get-to-the-Surface-main/Assets/rock man/'
parts = ['left leg front', 'right leg front', 'head and body front', 'left arm front', 'right arm front']
R = '/home/claude/work/out/Rock/'
char = Image.open(R + 'Idle/Idle_00.png')
charging = Image.open(R + 'Charge/Charge_14.png')
handless = Image.open(R + 'Handless/Handless_00.png')
hl = Image.open(R + 'Parts/HandL_Thrown.png'); hr = Image.open(R + 'Parts/HandR_Thrown.png')
halo = Image.open('/home/claude/work/out/CharFX/LimbHalo/LimbHalo_00.png')
dot = Image.open('/home/claude/work/out/CharFX/TetherDot/TetherDot_00.png')
ring = Image.open('/home/claude/work/out/CharFX/MagnetRing/MagnetRing_02.png')
W, H = 307, 173   # bg px visible
shots = [('core', 130, 3564), ('magma', 196, 3100), ('caves', 232, 2690), ('ruins', 300, 2160), ('ice', 330, 1880),
         ('sea', 240, 1586), ('surface', 280, 1000), ('lab', 410, 960), ('sky', 300, 380)]
out = []
for name, px, py in shots:
    cx = min(max(px, W / 2), 480 - W / 2)
    cy = min(max(py - 20, H / 2), 3600 - H / 2)
    crop = bg.crop((int(cx - W / 2), int(cy - H / 2), int(cx - W / 2) + W, int(cy - H / 2) + H))
    big = crop.resize((W * 2, H * 2), Image.NEAREST)
    lx = int((px - (cx - W / 2)) * 2) - 16 + (-22 if name in ('sea', 'surface', 'ice', 'lab') else 0)
    ly = int((py - (cy - H / 2)) * 2) - 32
    if name == 'caves':
        big.alpha_composite(handless, (lx, ly))
        for k in range(1, 8):
            big.alpha_composite(dot, (lx + 16 + k * 6, ly + 12 - k * 7))
        for (hx, hy, hp) in ((lx + 58, ly - 40, hl), (lx + 80, ly - 30, hr)):
            big.alpha_composite(halo, (hx - 9, hy - 9)); big.alpha_composite(hp, (hx, hy))
    elif name == 'sky':
        big.alpha_composite(charging, (lx, ly))
        for k in range(1, 8):
            big.alpha_composite(dot, (lx + 16 - k * 7, ly + 6 - k * 7))
    else:
        big.alpha_composite(char, (lx, ly))
    out.append(big.resize((W * 2 * 2, H * 2 * 2), Image.NEAREST))
    big.resize((W * 4, H * 4), Image.NEAREST).save(f'/home/claude/work/shot_{name}.png')
grid = Image.new('RGBA', (W * 4 * 3 // 2, H * 4 * 3 // 2), (0, 0, 0, 255))
for i, im in enumerate(out):
    t = im.resize((W * 4 // 2, H * 4 // 2), Image.NEAREST)
    grid.alpha_composite(t, ((i % 3) * W * 2, (i // 3) * H * 2))
grid.convert('RGB').save('/home/claude/work/out/InGame_mock_shots.png')
print(grid.size)
