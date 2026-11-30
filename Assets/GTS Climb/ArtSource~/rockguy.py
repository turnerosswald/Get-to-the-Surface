"""Cuts the team's new rock guy (Sprites/rock_guy) into the pieces the game needs.
All frames are 32x32 cells, imported at 32 px per unit (the guy is ~1 unit tall).

Out/Rock/
  Idle/Idle_XX        full idle frames (hands + feet drawn in) - shown while every limb is attached
  Charge/Charge_XX    the charge-up sheet (20 frames: 0-1 idle, 2-9 wind-up, 10-19 fully charged loop)
  Handless/Handless_XX idle frames with the two floating hands removed - shown while hands are thrown
  Parts/HandL, HandR, FootL, FootR (+ *_Glow)   the separate limb sprites Movement.cs throws
  parts.json          home offsets of each limb relative to the frame centre (local units)
"""
import json
import os
import numpy as np
from PIL import Image
from scipy import ndimage

SRC = '/home/claude/src2/Get-to-the-Surface-turner-new-level-lava/Assets/Sprites/rock_guy'
OUT = '/home/claude/work/out/Rock'


def cells(path, cols, n):
    im = Image.open(path).convert('RGBA')
    return [im.crop(((i % cols) * 32, (i // cols) * 32, (i % cols) * 32 + 32, (i // cols) * 32 + 32)) for i in range(n)]


def save(folder, name, frames):
    d = os.path.join(OUT, folder)
    os.makedirs(d, exist_ok=True)
    for i, f in enumerate(frames):
        f.save(os.path.join(d, f'{name}_{i:02d}.png'))


def components(img):
    a = np.array(img)[:, :, 3] > 0
    lab, k = ndimage.label(a, structure=np.ones((3, 3)))
    out = []
    for j in range(1, k + 1):
        ys, xs = np.nonzero(lab == j)
        out.append(dict(mask=(lab == j), n=len(xs), x0=xs.min(), y0=ys.min(), x1=xs.max(), y1=ys.max(),
                        cx=(xs.min() + xs.max() + 1) / 2, cy=(ys.min() + ys.max() + 1) / 2))
    return out


def classify(comps):
    """Name the separated parts of a clean idle frame."""
    parts = {}
    for c in comps:
        if c['n'] < 4:
            continue
        if c['y1'] <= 15 and c['n'] > 150:
            parts['head'] = c
        elif c['y0'] >= 25 and c['cx'] < 16:
            parts['footL'] = c
        elif c['y0'] >= 25:
            parts['footR'] = c
        elif c['n'] < 45 and c['cx'] > 20:
            parts['handR'] = c
        elif c['n'] < 45 and c['cx'] < 10:
            parts['handL'] = c
        else:
            parts['torso'] = c
    return parts


def crop_part(img, c):
    a = np.array(img).copy()
    a[~c['mask']] = 0
    im = Image.fromarray(a, 'RGBA')
    return im.crop((c['x0'], c['y0'], c['x1'] + 1, c['y1'] + 1))


def glow(part):
    """Fill the stone of a hand/foot with the charge cyan, like the fully-charged sheet frames."""
    a = np.array(part).copy()
    rgb = a[:, :, :3].astype(int)
    lum = rgb.mean(axis=2)
    inner = (a[:, :, 3] > 0) & (lum > 55)
    cyan = np.array([64, 230, 245])
    light = np.array([180, 250, 255])
    ys, xs = np.nonzero(inner)
    for y, x in zip(ys, xs):
        a[y, x, :3] = light if (x + y) % 3 == 0 else cyan
    return Image.fromarray(a, 'RGBA')


def rim(part):
    """The limb in its normal stone colours with a 1 px glowing magnet rim around it."""
    w, h = part.size
    out = Image.new('RGBA', (w + 2, h + 2), (0, 0, 0, 0))
    out.alpha_composite(part, (1, 1))
    a = np.array(out)
    mask = a[:, :, 3] > 0
    ring = np.zeros_like(mask)
    for dy in (-1, 0, 1):
        for dx in (-1, 0, 1):
            ring |= np.roll(np.roll(mask, dy, 0), dx, 1)
    ring &= ~mask
    a[ring] = (90, 235, 255, 255)
    # a couple of bright cracks so it still reads as "charged"
    inner = np.argwhere(mask & (a[:, :, :3].mean(axis=2) > 70))
    for k, (y, x) in enumerate(inner):
        if k % 5 == 2:
            a[y, x, :3] = (120, 245, 255)
    return Image.fromarray(a, 'RGBA')


def main():
    idle = cells(f'{SRC}/idle_sprite_sheet.png', 4, 10)
    charge = cells(f'{SRC}/charge_and_idle_sprite_sheet.png', 5, 20)
    save('Idle', 'Idle', idle)
    save('Charge', 'Charge', charge)

    handless = []
    home = {}
    clean = None
    for i, f in enumerate(idle):
        parts = classify(components(f))
        a = np.array(f).copy()
        for k in ('handL', 'handR'):
            if k in parts:
                a[parts[k]['mask']] = 0
        if 'handL' not in parts:
            # left hand touches the scarf on this frame: clear the usual left-hand area
            a[20:28, 0:8] = 0
        handless.append(Image.fromarray(a, 'RGBA'))
        if clean is None and all(k in parts for k in ('handL', 'handR', 'footL', 'footR')):
            clean = (f, parts)
    save('Handless', 'Handless', handless)

    # limbless: no hands and no feet (when all four limbs are thrown)
    limbless = []
    for i, f in enumerate(idle):
        parts = classify(components(f))
        a = np.array(handless[i]).copy()
        for k in ('footL', 'footR'):
            if k in parts:
                a[parts[k]['mask']] = 0
        a[27:32, :] = np.where(a[27:32, :, 3:4] > 0, a[27:32, :], 0)
        limbless.append(Image.fromarray(a, 'RGBA'))
    save('Limbless', 'Limbless', limbless)

    f, parts = clean
    os.makedirs(f'{OUT}/Parts', exist_ok=True)
    names = {'handL': 'HandL', 'handR': 'HandR', 'footL': 'FootL', 'footR': 'FootR'}
    for k, nm in names.items():
        p = crop_part(f, parts[k])
        p.save(f'{OUT}/Parts/{nm}.png')
        glow(p).save(f'{OUT}/Parts/{nm}_Glow.png')
        rim(p).save(f'{OUT}/Parts/{nm}_Thrown.png')
        c = parts[k]
        home[nm] = [round((c['cx'] - 16) / 32, 4), round((16 - c['cy']) / 32, 4)]
    with open(f'{OUT}/parts.json', 'w') as fh:
        json.dump(home, fh, indent=1)

    # contact sheet
    S = 6
    rows = [idle, charge[:10], charge[10:], handless]
    sh = Image.new('RGBA', (10 * 32 * S + 9 * 4, len(rows) * 32 * S + 40 * S), (70, 80, 100, 255))
    for r, fr in enumerate(rows):
        for i, im in enumerate(fr):
            sh.alpha_composite(im.resize((32 * S, 32 * S), Image.NEAREST), (i * (32 * S + 4), r * 32 * S))
    x = 0
    for nm in names.values():
        for suffix in ('', '_Glow'):
            p = Image.open(f'{OUT}/Parts/{nm}{suffix}.png')
            sh.alpha_composite(p.resize((p.width * S, p.height * S), Image.NEAREST), (x, len(rows) * 32 * S + 20))
            x += p.width * S + 20
    sh.save('/home/claude/work/rock_sheet.png')
    print(json.dumps(home))


if __name__ == '__main__':
    main()
