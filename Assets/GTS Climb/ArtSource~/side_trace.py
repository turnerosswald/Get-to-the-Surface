"""Traces the side barriers from the drawn walls of the background (v5).

For each layer with drawn side walls, the wall colours are sampled from known wall areas, the wall
pixels connected to the map edge are found, and the inner edge is taken row by row. The traced edge
is then limited to slopes of 45 degrees or steeper (so the barrier never forms a flat shelf / plateau
between layers - it hugs the art and otherwise stays OUTSIDE the drawing), and simplified.
"""
import numpy as np
from PIL import Image
from scipy import ndimage

BG = '/home/claude/work/out/GTTS_Background_Final.png'

# layer: (y_top, y_bottom, wall sample rects, open sample rects)
BANDS = [
    ('magma', 2852, 3138, [(0, 2860, 22, 3130), (466, 2860, 480, 3130)],
     [(100, 2900, 200, 3000), (300, 2950, 420, 3060), (80, 3050, 220, 3130), (380, 3060, 440, 3130)]),
    ('caverns', 2448, 2826, [(0, 2460, 50, 2840), (430, 2460, 480, 2840), (60, 2460, 150, 2500), (340, 2460, 430, 2500)],
     [(150, 2620, 220, 2700), (280, 2600, 380, 2700), (100, 2760, 200, 2830), (300, 2760, 400, 2830)]),
    ('ruins', 2036, 2436, [(0, 2050, 30, 2420), (455, 2050, 480, 2420)],
     [(100, 2060, 300, 2140), (260, 2280, 330, 2400), (100, 2300, 180, 2400), (330, 2300, 420, 2400)]),
    ('ice', 1600, 2030, [(0, 1650, 80, 2000), (420, 1650, 480, 2000)], [(150, 1620, 350, 2000)]),
]

# hand-placed parts (bottom to top): the Core's lava columns below, the sea spire and the surface above
CORE_L = [(60, 3600), (60, 3420), (42, 3392), (38, 3240), (48, 3200), (50, 3168), (45, 3140)]
CORE_R = [(452, 3600), (452, 3490), (426, 3470), (424, 3340), (440, 3300), (452, 3232), (452, 3168), (452, 3140)]
TOP_L = [(26, 1586), (26, 1150), (8, 1130), (0, 1100), (0, -400)]
TOP_R = [(478, 1586), (478, 884), (352, 884), (362, 830), (396, 764), (410, 752), (432, 764), (455, 750), (480, 745), (480, -400)]


# rows (y_top, y_bottom) where two layers' walls meet
SEAMS = [(1570, 1625), (2000, 2050), (2395, 2470), (2730, 2905), (3100, 3165)]
SEAMS_R = [(1570, 1625), (2000, 2050), (2395, 2470), (2834, 2905), (3100, 3165)]   # right: keeps the caverns' bottom bulge


def _pal(bg, rects):
    s = set()
    for x0, y0, x1, y1 in rects:
        for c in bg[y0:y1, x0:x1].reshape(-1, 3):
            s.add(int(c[0]) * 65536 + int(c[1]) * 256 + int(c[2]))
    return s


# v13: explicit wall colours where the sampled palettes overlap (the caverns' open-area sample used to
# swallow the wall's two main greys, so the trace fell back far inside the rock)
WALL_PAL = {
    'caverns': {g * 65793 for g in (75, 102, 126, 133, 139, 161, 255)},
}

OPEN_ONLY = set()
# extra wall colours: the ice cave's dark frozen rim
EXTRA_WALL = {'ice': {r * 65536 + g * 256 + b for r, g, b in ((44, 124, 152), (37, 102, 125), (68, 125, 151), (80, 141, 169), (96, 160, 189), (111, 171, 192), (106, 179, 212), (81, 144, 173))}}


def trace_band(bg, y0, y1, wr, orr, name=None):
    sub = bg[y0:y1]
    key = sub[..., 0] * 65536 + sub[..., 1] * 256 + sub[..., 2]
    if name in OPEN_ONLY:
        # v13: the ice walls have too many shades to sample; everything that isn't the open cave is wall
        m = ~np.isin(key, np.array(sorted(_pal(bg, orr))))
    else:
        W = WALL_PAL.get(name) or ((_pal(bg, wr) | EXTRA_WALL.get(name, set())) - _pal(bg, orr))
        m = np.isin(key, np.array(sorted(W)))
    m = ndimage.binary_closing(m, iterations=2)
    lab, _ = ndimage.label(m)
    left = set(np.unique(lab[:, :10]).tolist()) - {0}
    right = set(np.unique(lab[:, -10:]).tolist()) - {0}
    lm = np.isin(lab, list(left))
    rm = np.isin(lab, list(right))
    L, R = {}, {}
    for i in range(y1 - y0):
        xs = np.where(lm[i])[0]
        if len(xs):
            L[y0 + i] = int(xs.max()) + 1
        xs = np.where(rm[i])[0]
        if len(xs):
            R[y0 + i] = int(xs.min())
    return L, R


def _interp(pts):
    """polyline (x, y) -> dict y -> x for every integer row it covers."""
    out = {}
    for (xa, ya), (xb, yb) in zip(pts, pts[1:]):
        n = max(1, abs(yb - ya))
        for k in range(n + 1):
            y = round(ya + (yb - ya) * k / n)
            out.setdefault(y, xa + (xb - xa) * k / n)
    return out


def _rdp(pts, eps):
    if len(pts) < 3:
        return pts
    a, b = np.array(pts[0], float), np.array(pts[-1], float)
    d = b - a
    nd = np.hypot(*d) or 1.0
    dist = [abs(d[0] * (a[1] - p[1]) - (a[0] - p[0]) * d[1]) / nd for p in pts[1:-1]]
    i = int(np.argmax(dist)) + 1
    if dist[i - 1] > eps:
        return _rdp(pts[:i + 1], eps)[:-1] + _rdp(pts[i:], eps)
    return [pts[0], pts[-1]]


def build(slope=1.0, eps=1.6):
    bg = np.array(Image.open(BG).convert('RGB')).astype(np.int64)
    rowsL = _interp(CORE_L)
    rowsR = _interp(CORE_R)
    for name, y0, y1, wr, orr in BANDS:
        L, R = trace_band(bg, y0, y1, wr, orr, name)
        rowsL.update(L)
        rowsR.update(R)
    # v12: the Magma Caves' east wall - the boulders start further in than the colour trace finds
    for y in range(2852, 3139):
        cap = 466 if y < 2950 else 459
        if y in rowsR:
            rowsR[y] = min(rowsR[y], cap)
    rowsL.update({y: x for y, x in _interp(TOP_L).items() if y <= 1586})
    rowsR.update({y: x for y, x in _interp(TOP_R).items() if y <= 1586})
    ys = list(range(3600, 1599, -1))
    sides = []
    for rows, sign in ((rowsL, 1), (rowsR, -1)):
        # fill missing rows from neighbours
        xs = []
        last = rows.get(3600, 60 if sign > 0 else 452)
        for y in ys:
            last = rows.get(y, last)
            xs.append(float(last))
        xs = np.array(xs)
        # fill short outward notches (mis-read shading inside the wall), then a small smoothing so
        # single-pixel nicks don't snag the rock
        xs = ndimage.grey_closing(xs, size=41) if sign > 0 else ndimage.grey_opening(xs, size=41)
        xs = ndimage.minimum_filter1d(xs, 3) if sign > 0 else ndimage.maximum_filter1d(xs, 3)
        # slope limit: no flat UPWARD-facing shelves (those would be plateaus). v13: overhangs (the
        # underside of a bulge) now follow the art exactly - limiting those too pushed the barrier deep
        # inside the drawn rock, so the rock guy visibly sank into overhanging walls.
        n = len(xs)
        env = xs.copy()
        for i in range(n - 2, -1, -1):
            env[i] = min(env[i], env[i + 1] + slope) if sign > 0 else max(env[i], env[i + 1] - slope)
        # ...except where two layers meet: there the walls change abruptly inside ceiling art the rock
        # climbs through anyway, so a 45-degree ramp beats a sudden invisible ledge.
        full = env.copy()
        for i in range(1, n):
            full[i] = min(full[i], full[i - 1] + slope) if sign > 0 else max(full[i], full[i - 1] - slope)
        for i in range(n - 2, -1, -1):
            full[i] = min(full[i], full[i + 1] + slope) if sign > 0 else max(full[i], full[i + 1] - slope)
        yarr = np.array(ys)
        seam = np.zeros(n, bool)
        for a, b in (SEAMS if sign > 0 else SEAMS_R):
            seam |= (yarr >= a) & (yarr <= b)
        env = np.where(seam, full, env)
        pts = [(round(float(x), 1), y) for x, y in zip(env, ys)]
        pts = _rdp(pts, eps)
        # join the upper hand-placed part (sea spire / cliff)
        top = TOP_L if sign > 0 else TOP_R
        # bridge from the ice top (y 1600) to the sea wall at 1586, slope-limited (no sea-floor shelf)
        x_sea = top[0][0]
        keep = []
        for (x, y) in pts:
            funnel = x_sea + sign * (y - 1586) * slope      # 45-degree funnel down from the sea wall
            if (sign > 0 and x > funnel) or (sign < 0 and x < funnel):
                continue
            if keep and keep[-1] == (x, y):
                continue
            keep.append((x, y))
        pts = keep
        sides.append(pts + [p for p in top])
    return sides[0], sides[1]


if __name__ == '__main__':
    L, R = build()
    print(len(L), len(R))
    print(L[:8], L[-12:])
    print(R[:8], R[-12:])
