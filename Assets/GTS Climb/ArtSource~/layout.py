"""Single source of truth for the Full Climb level.
All positions are in background pixels of the 480x3600 strip (x right, y DOWN).
World units: 16 px = 1 unit, x = (px - 240) / 16, y = (3600 - py) / 16.

Running this file:
  * checks every platform can be reached by a plain charge jump from somewhere below
  * renders a preview (background + platforms + NPCs + walls)
  * writes Assets/Editor/ClimbLayoutData.cs for the Unity builder
"""
import math
import sys

# ------------------------------------------------------------------ tuning (mirrors ChargeJump defaults)
GRAVITY = 9.81 * 1.6
JUMP_VY = 10.5
JUMP_VX = 3.6
PLAYER_W, PLAYER_H = 9, 15  # px

# ------------------------------------------------------------------ regions
REGIONS = [
    # name, subtitle, y_top, y_bottom, extra
    ('The Core', 'The very bottom. Light as ash down here.', 3140, 3600, {}),
    ('The Magma Caves', 'Old rock. Older secrets.', 2846, 3140, {}),
    ('The Caverns', 'Follow the water up.', 2432, 2846, {}),
    ('The Ruins', 'Someone lived down here once.', 2030, 2432, {}),
    ('The Ice', 'Slippery. Cold. Keep moving.', 1590, 2030, {}),
    ('The Sunken City', 'Hold your breath. You are a rock.', 1104, 1590, {'water': True}),
    ('The Surface', 'Sky. Actual sky.', 700, 1104, {}),
    ('The Atmosphere', 'Higher than anyone meant to go.', 0, 700, {}),
]
# region banners show the first time the player rises above these lines (y px). No colliders.
BANNERS = [(3140, 1), (2846, 2), (2430, 3), (2030, 4), (1590, 5), (1004, 6), (700, 7)]

# ------------------------------------------------------------------ platforms
# kind -> (sprite, height px, one_way, slippery)
KINDS = {
    'basalt':   ('Basalt', 10, True, False),
    'crust':    ('LavaCrust', 9, True, False),
    'mantle':   ('MantleRock', 18, True, False),   # stalactite ledge: the spikes underneath are deadly
    'stone':    ('CaveStone', 10, True, False),
    'stonecr':  ('CaveStoneCracked', 10, True, False),
    'brick':    ('Brick', 12, True, False),
    'plank':    ('Plank', 7, True, False),
    'ice':      ('Ice', 10, True, True),
    'snow':     ('SnowLedge', 11, True, False),
    'sunken':   ('SunkenStone', 10, True, False),
    'grass':    ('Grass', 12, True, False),
    'branch':   ('Branch', 8, True, False),
    'log':      ('Log', 10, True, False),
    'cloud':    ('CloudLedge', 14, True, False),
    'storm':    ('StormCloud', 14, True, False),
    'pad':      ('LaunchPad', 10, True, False),
}

P = []


def plat(kind, cx, y, w, **beh):
    P.append(dict(kind=kind, cx=cx, y=y, w=max(24, w), **beh))


# the spawn platform: the boulder pile at the very bottom, traced from the art (x, y px, clockwise)
SOLID_POLYS = [
    ('Core Boulders (spawn)', [(148, 3600), (149, 3571), (160, 3569), (182, 3567), (205, 3566), (226, 3566),
                               (238, 3562), (272, 3562), (285, 3563), (310, 3564), (321, 3567), (323, 3600)]),
]


# --- The Core (v6): minimal ledges - gravity is so light down here that a pull carries you a long way.
#     You start on the boulder pile at the very bottom (the rocks with the lava trickle running through
#     them); it has its own traced collider (SOLID_POLYS). Everything else down here is lava and kills.
plat('basalt', 176, 3498, 66, name='First Ledge', keep=True)
plat('basalt', 296, 3440, 62, keep=True)
plat('basalt', 190, 3380, 60, keep=True)
plat('basalt', 306, 3320, 58, keep=True)
plat('basalt', 196, 3260, 58, keep=True)
plat('basalt', 300, 3204, 52, keep=True)
# --- The lava lake: basalt rafts floating ON the surface (two of them sink into it - and lava kills)
plat('basalt', 128, 3144, 64, name='Raft', keep=True)
plat('crust', 262, 3146, 52, sink=True, keep=True)
plat('crust', 404, 3144, 50, sink=True, keep=True)
# --- The Magma Caves: wide ledges up the stalagmites
plat('basalt', 196, 3100, 72, name='Step 1')
plat('basalt', 110, 3068, 72, name='Step 2')
plat('basalt', 64, 3036, 58, name='Step 3')
plat('basalt', 138, 3004, 64, name='Step 4')
plat('basalt', 252, 3006, 56, name='Spire Top')
plat('basalt', 360, 3080, 44)
plat('basalt', 440, 3042, 44)
plat('mantle', 332, 2972, 64, name='Mantle Ledge')
plat('mantle', 236, 2940, 60)
plat('mantle', 142, 2912, 56)
plat('mantle', 60, 2950, 52)
plat('mantle', 420, 2936, 56)
plat('mantle', 241, 2878, 52, name='Under the Crack')
# --- The Caverns (stone cave, floor pool at 2832, waterfall hole at x 215-248) ---
# (v5: the wide pool floors are gone - no plateaus between layers)
plat('stone', 96, 2826, 44, name='Minecart Ledge')
plat('stone', 372, 2830, 44, name='Mushroom Ledge')
plat('stone', 210, 2836, 36)
plat('stone', 120, 2794, 48)
plat('stone', 352, 2796, 44)
plat('stone', 88, 2756, 40)
plat('stonecr', 160, 2718, 44, crumble=True)
plat('stone', 380, 2752, 40)
plat('stone', 320, 2712, 36)
plat('stone', 92, 2676, 44)
plat('stone', 372, 2672, 40)
plat('stone', 150, 2636, 40)
plat('stone', 310, 2630, 40, move=(0, -40), speed=0.7)
plat('stone', 128, 2592, 40)
plat('stonecr', 200, 2556, 36, crumble=True)
plat('stone', 330, 2580, 32)
plat('stone', 166, 2516, 36)
plat('stone', 286, 2536, 36)
plat('stone', 232, 2470, 36, name='Below the Falls')
# --- The Ruins (pool floor 2420, bridge deck 2160, hole x 190-215) -------------
plat('brick', 150, 2424, 40, name='Pool Steps West')
plat('brick', 330, 2424, 40, name='Pool Steps East')
plat('brick', 98, 2386, 40)
plat('plank', 168, 2350, 48)
plat('brick', 98, 2312, 30)
plat('brick', 310, 2386, 44)
plat('plank', 390, 2346, 48)
plat('brick', 310, 2310, 40)
plat('plank', 150, 2272, 44)
plat('brick', 400, 2272, 36)
plat('brick', 255, 2246, 40, move=(0, -36), speed=0.6)
plat('plank', 350, 2232, 48)
plat('plank', 120, 2234, 44, name='Lever Ledge', keep=True)
plat('brick', 243, 2100, 44, name='Tablet Ledge', keep=True)
plat('plank', 200, 2202, 30, name='Under the Hole')
plat('brick', 120, 2162, 40, name='Bridge Stub West')
plat('brick', 268, 2162, 36)
plat('brick', 400, 2162, 40, name='Bridge Stub East')
plat('brick', 314, 2100, 72, name='Broken Tower')
plat('plank', 220, 2118, 40)
plat('brick', 150, 2080, 36)
plat('plank', 390, 2070, 40)
plat('plank', 230, 2044, 48)
# --- The Ice (crevasse walls x~110 | x~380, sheet at 1600 with hole 130-370) -----
plat('snow', 140, 2000, 50)
plat('ice', 230, 1974, 40)
plat('snow', 355, 1960, 48)
plat('ice', 280, 1926, 36)
plat('snow', 132, 1930, 44)
plat('ice', 200, 1890, 40, name='Floe')
plat('snow', 330, 1880, 56, name='Seal Rock')
plat('ice', 150, 1846, 36)
plat('ice', 260, 1840, 34)
plat('snow', 348, 1814, 44)
plat('ice', 210, 1800, 40, move=(60, 0), speed=0.5)
plat('snow', 124, 1770, 44)
plat('ice', 300, 1764, 36)
plat('ice', 190, 1730, 36)
plat('snow', 352, 1724, 44)
plat('ice', 260, 1690, 36)
plat('snow', 140, 1680, 48)
plat('ice', 340, 1650, 40)
plat('ice', 210, 1644, 40)
plat('snow', 270, 1610, 40, name='Crevasse Lip')
# --- The Sunken City (sea floor 1586, ceiling 1112 with shaft x 130-166) --------
plat('sunken', 120, 1572, 40, name='Sea Floor Rock')
plat('sunken', 236, 1588, 40, name='Sea Gate', keep=True)
plat('sunken', 210, 1560, 40)
plat('sunken', 320, 1548, 36)
plat('sunken', 60, 1440, 56, name='West Roof')
plat('sunken', 127, 1470, 44)
plat('sunken', 355, 1450, 50)
plat('sunken', 425, 1416, 60, name='East Roof')
plat('sunken', 200, 1530, 40)
plat('sunken', 250, 1490, 36)
plat('sunken', 300, 1400, 30)
plat('sunken', 220, 1420, 36)
plat('sunken', 380, 1360, 36)
plat('sunken', 70, 1298, 40, name='Bridge Pier West')
plat('sunken', 240, 1298, 36, name='Bridge Pier East')
plat('sunken', 320, 1250, 30)
plat('sunken', 420, 1290, 44)
plat('sunken', 380, 1210, 40)
plat('sunken', 250, 1206, 36)
plat('sunken', 150, 1220, 40)
plat('sunken', 90, 1176, 36)
plat('sunken', 180, 1150, 40, name='Under the Shaft')
# --- The Surface (ground 1000, sinkhole x 126-172, cliff x 330-480) ------------
# the Surface ground is the one real plateau - the decoy 'ending'. Solid dirt blocks (SOLIDS below).
plat('branch', 90, 958, 50)
plat('branch', 230, 950, 56)
plat('log', 160, 920, 48, crumble=True)
plat('branch', 296, 916, 40)
plat('grass', 318, 978, 40)                       # cliff ledge to the crack
plat('branch', 60, 904, 48)
plat('branch', 220, 880, 48)
plat('branch', 120, 860, 44)
plat('branch', 300, 860, 36)
plat('grass', 90, 818, 56, name='Canopy West')
plat('grass', 232, 820, 60, name='Canopy East')
plat('grass', 376, 830, 30, name='Cliff Shelf')
plat('grass', 160, 782, 40)
plat('grass', 300, 790, 32)
plat('pad', 408, 960, 136, art=False, name='Lab Floor')
# --- The Atmosphere (v7): a readable zig-zag of wide clouds that the arms can manage, with side
#     clouds as alternatives (some drift, some are storm clouds that blink), and a couple of ledges on the
#     grey peak. Gravity gets LIGHTER again up here (you're leaving the planet), see RockBody.
_ATM = [(742, 200), (702, 285), (662, 195), (622, 105), (582, 190), (542, 280), (502, 360), (462, 280),
        (422, 190), (382, 100), (342, 185), (302, 275), (262, 355), (222, 270), (182, 185), (142, 270), (106, 220)]
for _k, (_y, _x) in enumerate(_ATM):
    plat('cloud', _x, _y, 56 if _k % 3 else 62, keep=(_k % 4 == 0))
# alternatives off to the side
plat('cloud', 80, 700, 52, move=(60, 0), speed=0.3)
plat('storm', 400, 640, 50, blink=(3.4, 0.9, 0.0))
plat('cloud', 60, 560, 50)
plat('snow', 400, 545, 44, name='Peak Ledge')
plat('storm', 110, 470, 48, blink=(3.2, 0.9, 0.8))
plat('snow', 420, 470, 44, name='Peak')
plat('cloud', 120, 400, 52, move=(0, -30), speed=0.3)
plat('storm', 410, 340, 48, blink=(3.0, 0.9, 1.0))
plat('cloud', 70, 250, 50, move=(50, 0), speed=0.3)
plat('cloud', 380, 220, 52)
plat('storm', 90, 160, 44, blink=(3.0, 0.9, 0.3))
plat('cloud', 380, 140, 50)
plat('pad', 240, 84, 140, name='Launch Pad')

# ------------------------------------------------------------------ difficulty curve
# Platforms get narrower as you climb: about 70 px wide at the start, about 34 px at the top.
START_Y, TOP_Y = 3564, 84


def target_width(y):
    h = min(1.0, max(0.0, (START_Y - y) / (START_Y - TOP_Y)))
    return 70 - 36 * h


import random as _random
_wr = _random.Random(606)
for _i, p in enumerate(P):
    if p.get('solid') or p.get('keep') or p['kind'] in ('pad',) or not p.get('art', True):
        continue
    # v6: sizes vary a lot inside a layer (some long shelves, some tiny footholds), around a target that
    # still shrinks with height
    f = _wr.choice([0.62, 0.72, 0.85, 1.0, 1.15, 1.35, 1.55])
    floor = 36 if p['y'] < 760 else 28
    p['w'] = int(max(floor, min(104, target_width(p['y']) * f)))

# v8: some ledges are slanted (pixel-sheared art + a sloped collider) for variety
SLANTABLE = ('basalt', 'stone', 'stonecr', 'brick', 'ice', 'snow', 'sunken', 'grass')
_sr = _random.Random(808)
for p in P:
    p['slope'] = 0
    if p['kind'] not in SLANTABLE or p.get('solid') or p.get('sink') or p.get('crumble') or p.get('move') or p.get('blink'):
        continue
    if p['w'] < 40 or _sr.random() > 0.3:
        continue
    p['slope'] = int(_sr.choice([-1, 1]) * min(_sr.choice([5, 7, 9]), int(p['w'] * 0.17)))

# ------------------------------------------------------------------ solid walls (x0, y0, x1, y1) px
# Side barriers traced from the drawn sides of each band (rock columns, stone curtains, brick walls,
# the ice crevasse, the cliff). Bottom-to-top polylines; no floors or ceilings between levels.
import side_trace   # v5: traced from the wall colours of the art, slope-limited (no shelves between layers)
LEFT_SIDE, RIGHT_SIDE = side_trace.build()


def _wall_x(side, y):
    for (xa, ya), (xb, yb) in zip(side, side[1:]):
        if min(ya, yb) <= y <= max(ya, yb) and ya != yb:
            return xa + (xb - xa) * (y - ya) / (yb - ya)
    return None


# keep every ledge inside the traced walls (shrink / nudge it if the size change pushed it into rock)
for p in P:
    if p.get('solid') or not p.get('art', True):
        continue
    for yy in (p['y'] + 2, p['y'] + 10):
        l, r = _wall_x(LEFT_SIDE, yy), _wall_x(RIGHT_SIDE, yy)
        x0, x1 = p['cx'] - p['w'] / 2, p['cx'] + p['w'] / 2
        if l is not None and x0 < l + 2:
            x0 = l + 2
        if r is not None and x1 > r - 2:
            x1 = r - 2
        want = min(p['w'], 44)          # v13: slide away from the wall instead of shrinking to a sliver
        if x1 - x0 < want:
            if l is not None and x0 <= l + 2:
                x1 = x0 + want if r is None else min(x0 + want, r - 2)
            elif r is not None and x1 >= r - 2:
                x0 = x1 - want if l is None else max(x1 - want, l + 2)
        if x1 - x0 < 26:
            x1 = x0 + 26
        p['cx'], p['w'] = round((x0 + x1) / 2), int(x1 - x0)
# the crack's fake rock: no collider, but the lab overlay is hidden until you're inside
LAB = dict(overlay_px=(330, 872), size_px=(150, 100), room=(338, 884, 478, 962))

# ------------------------------------------------------------------ hazards / zones
LAVA = None   # lava is scenery now: no hazards, no checkpoints (falls are the challenge)
WATER = [(0, 1112, 480, 1590), (128, 1000, 168, 1112)]
WATERFALL_PUSH = [  # x0, y0, x1, y1, force (down)
    (232, 2460, 268, 2800, 6.0),
    (186, 2168, 214, 2400, 5.0),
]
WIND = [  # x0, y0, x1, y1, angle deg, force  (v7: gentler - ride it, don't fight it)
    (0, 600, 480, 650, 0, 3.5),
    (0, 400, 480, 460, 180, 4.0),
    (0, 250, 480, 300, 0, 4.0),
    (0, 140, 480, 180, 180, 4.5),
]
BUBBLE_VENTS = [(160, 1586, 170), (300, 1586, 200), (430, 1416, 150)]  # x, y_floor, height px
MUSHROOMS = [(30, 1000), (300, 1000)]     # x, y_top px
# solid ground blocks (x0, y0, x1, y1 px): the Surface ground either side of the sinkhole
SOLIDS = [(0, 1000, 126, 1104), (170, 1000, 480, 1104)]
SURFACE_SIGN = (214, 1000)     # x, ground y px - the "you made it!" sign
FAINT_ABOVE_Y = 770            # platforms above this (the route to the rocket) are faint until you're close
# ---- lava (v6): everything molten you can touch kills - and the death is a melt
LAVA_KILL = [(58, 3552, 147, 3600, 0), (324, 3554, 452, 3600, 0),   # the pools either side of the boulder pile
             (24, 3147, 462, 3182, 1)]   # the lava lake: deadly when you FALL into it (you rise up through it from the Core)
LAVA_WALL_BELOW = 3140      # the side walls below this line are lava columns: touching them kills
LAVA_DRIPS = [(88, 3328, 3.2, 0.0), (196, 3366, 2.8, 1.1), (326, 3314, 3.6, 2.0), (410, 3322, 3.0, 0.6)]  # x, y, period, phase
LAVA_SPURTS = [(64, 3146, 3.4, 0.3), (196, 3146, 4.0, 1.6), (336, 3146, 3.6, 2.4), (452, 3146, 4.4, 0.9)]
HOT_BELOW = 2846            # the rock heats up (and visibly melts a little) below this line
# ---- interactables (v6): kind, x, y px (standing level), extra
INTERACT = [
    ('lever', 112, 2234, dict(bridge=(255, 2196, 76, 120))),     # ruins: pulls a stone bridge out of the east wall (cx, y, w, slide px)
    ('tablet', 243, 2088, dict(text='rune')),                    # ruins: the carved panel on the back wall
    ('terminal', 362, 960, dict(text='lab')),                    # lab: Dr. Marrow's computer (rocket blueprint)
    ('gravity', 456, 960, dict(seconds=10)),                     # lab: experimental low-gravity button
]
ICICLE_ZONES = [(140, 2000), (355, 1960), (132, 1930), (360, 1814), (124, 1770), (352, 1724), (140, 1680)]
CHECKPOINTS_UNUSED = [  # x, y_top px (campfires removed at the team's request)
    (70, 3126), (60, 3036), (332, 2972), (330, 2834), (330, 2160), (330, 1880), (270, 1610),
    (60, 1586), (251, 1000), (420, 762), (395, 395),
]
SPAWN = (255, 3562)
ROCKET = (240, 84)
# ------------------------------------------------------------------ NPCs (id, x, y_top px, facing)
NPCS = [
    ('cinder', 200, 3566),
    ('pip', 60, 2950),
    ('flint1', 92, 2676),
    ('archivist', 314, 2100),
    ('flopsworth', 330, 1880),
    ('flint2', 140, 1680),
    ('shell', 120, 1572),
    ('pebble', 280, 1000),
    ('marrow', 410, 960),
    ('gale', 300, 390),
    ('flint3', 298, 84),
    ('ash', 296, 3440),
    ('tuff', 128, 3144),
    ('quartz', 200, 742),
]

# ------------------------------------------------------------------ ambient FX: kind, x0, y0, x1, y1, rate
AMBIENT = [
    ('Ember', 0, 2900, 480, 3140, 9),
    ('Ember', 60, 3150, 450, 3560, 6),
    ('Dust', 0, 2440, 480, 2840, 3),
    ('Drip', 222, 2868, 262, 2990, 1.5),
    ('Drip', 60, 2460, 420, 2560, 1.2),
    ('Spray', 200, 2780, 300, 2840, 14),
    ('Spray', 170, 2390, 240, 2430, 12),
    ('Dust', 50, 2040, 440, 2420, 2.5),
    ('Snow', 100, 1600, 390, 2030, 10),
    ('Bubble', 0, 1120, 480, 1586, 5),
    ('BubbleSmall', 0, 1120, 480, 1586, 7),
    ('Firefly', 0, 840, 330, 1000, 3),
    ('Twinkle', 0, 0, 480, 230, 4),
    ('Spark', 280, 95, 480, 640, 6),
]
LAVA_SPLASH = (24, 3138, 462, 3146)  # region on the lake surface
DECOR = [  # sprite folder, x, y_bottom px, fps, sort
    ('KelpTall', 120, 1588, 6, 5), ('KelpGreen', 260, 1588, 6, 5), ('KelpBrown', 395, 1588, 6, 5),
    ('KelpGreen', 470, 1588, 5, 5), ('KelpTall', 10, 1588, 5, 5),
]
FISH = [  # sprite, y px, x0, x1, speed units/s
    ('FishA', 1250, 30, 450, 1.2), ('FishB', 1360, 40, 440, 0.9), ('FishA', 1180, 60, 420, 1.5),
    ('FishB', 1480, 20, 460, 1.1),
]
BIRDS = [(760, 1.6), (560, 2.0), (330, 1.4)]  # y px, speed
CLOUDS = [  # sprite, y px, speed (parallax drifting clouds)
    ('Cloud0', 120, 0.25), ('Cloud1', 260, 0.18), ('Cloud2', 360, 0.3), ('Cloud3', 470, 0.22), ('Cloud1', 560, 0.15),
]


# ================================================================== checks
def top_rect(p):
    return (p['cx'] - p['w'] / 2, p['cx'] + p['w'] / 2, p['y'])


def in_water(p):
    for (x0, y0, x1, y1) in WATER:
        if x0 <= p['cx'] <= x1 and y0 - 2 <= p['y'] <= y1 + 2:
            return True
    return False


def grav_mult(py):
    """Depth gravity (mirrors RockBody): 0.45 at the core -> 1.0 at the surface (py 1000) -> 0.7 at the top."""
    if py < 1000:
        return 1.0 - 0.3 * min(1.0, (1000 - py) / (1000 - 84))
    y = (3600 - py) / 16.0
    k = min(1.0, max(0.0, y / 162.5))
    return 0.45 + 0.55 * k


V_MAX = 12.0   # v8: one strong arm pull plus part of the quick second throw; all four (13) at a perfect charge


SPIKY = None


def hits_spikes(x0, y0, vx, vy, g, t_end, a, b):
    """Does this flight pass up through the spikes under a stalactite (mantle) ledge?"""
    global SPIKY
    if SPIKY is None:
        SPIKY = [p for p in P if p['kind'] == 'mantle']
    n = max(4, int(t_end / 0.02))
    for k in range(1, n + 1):
        t = t_end * k / n
        x = x0 + vx * t * 16
        y = y0 - (vy * t - 0.5 * g * t * t) * 16       # px, y down
        for p in SPIKY:
            if p is a or p is b:
                continue
            if abs(x - p['cx']) < p['w'] / 2 + 4 and p['y'] + 6 < y + 15 and y < p['y'] + 18:   # body (15 px tall) overlaps the spike band
                return True
    return False


def reach_ok(a, b):
    """Can one magnetic launch (any aim, any charge) from platform a land on top of platform b?"""
    al, ar, ay = top_rect(a)
    bl, br, by = top_rect(b)
    if in_water(a) and (in_water(b) or b['y'] >= 990):
        return (ay - by) <= 170 and max(0.0, bl - ar, al - br) <= 140   # swimming: launches are unlimited
    g = 9.81 * 1.6 * grav_mult(ay)
    dy = (ay - by) / 16.0
    if dy > V_MAX ** 2 / (2 * g) * 0.8:
        return False
    for x0 in (al + 4, (al + ar) / 2, ar - 4):
        for ang in range(15, 170, 5):
            for v in (4, 6, 8, 10, V_MAX):
                vx = v * math.cos(math.radians(ang))
                vy = v * math.sin(math.radians(ang))
                disc = vy * vy - 2 * g * dy
                if disc < 0:
                    continue
                t = (vy + math.sqrt(disc)) / g            # time when coming down through b's height
                x = x0 + vx * t * 16
                if bl + 3 <= x <= br - 3 and not hits_spikes(x0, ay, vx, vy, g, t, a, b):
                    return True
    return False


def pseudo_platforms():
    out = [dict(kind='grass', cx=(x0 + x1) / 2, y=y0, w=x1 - x0, solid=True, name='Surface ground') for (x0, y0, x1, y1) in SOLIDS]
    out.append(dict(kind='basalt', cx=236, y=3562, w=160, solid=True, name='Core Boulders'))
    return out


def check():
    global P
    real = P
    P = P + pseudo_platforms()
    try:
        return _check()
    finally:
        P = real


def _check():
    order = sorted(range(len(P)), key=lambda i: -P[i]['y'])
    start = next(i for i in range(len(P)) if P[i].get('name') == 'Core Boulders')
    seen = {start}
    frontier = [start]
    while frontier:
        i = frontier.pop()
        for j in range(len(P)):
            if j in seen:
                continue
            if P[j].get('blink'):
                pass
            if reach_ok(P[i], P[j]) or P[j]['y'] >= P[i]['y']:   # falling down is always possible-ish
                seen.add(j)
                frontier.append(j)
    unreached = [P[i] for i in range(len(P)) if i not in seen]
    top = min((P[i]['y'] for i in seen))
    print(f'{len(P)} platforms, reachable {len(seen)}, highest reachable y={top}')
    for p in unreached[:4]:
        print('  UNREACHABLE', p)
    # overlapping platforms
    for i in range(len(P)):
        for j in range(i + 1, len(P)):
            a, b = P[i], P[j]
            if abs(a['y'] - b['y']) < 14 and abs(a['cx'] - b['cx']) < (a['w'] + b['w']) / 2 + 2 and not (a.get('solid') and b.get('solid')):
                print('  OVERLAP', a.get('name') or a['kind'], a['cx'], a['y'], '<->', b.get('name') or b['kind'], b['cx'], b['y'])
    # difficulty metrics per region: mean platform width
    for (name, sub, top, bot, ex) in REGIONS:
        ws = [p['w'] for p in P if top <= p['y'] < bot and not p.get('solid')]
        if ws:
            print(f'  {name:16s} platforms {len(ws):3d}  mean width {sum(ws)/len(ws):5.1f}px')
    # gaps with only one way up: list biggest vertical step needed per region
    return unreached




# ================================================================== v6: thinning + the route
# v7: gentler - the v6 thinning made the learning curve too steep. The Atmosphere isn't thinned at all.
# v8: the second arm throw (same power as the first) reaches much further, so the layers are spaced out again
THIN = {'The Magma Caves': 0.75, 'The Caverns': 0.66, 'The Ruins': 0.66, 'The Ice': 0.66,
        'The Sunken City': 0.62, 'The Surface': 0.8, 'The Atmosphere': 0.72}


def _region(y):
    for (name, sub, top, bot, ex) in REGIONS:
        if top <= y < bot:
            return name
    return None


def _npc_platform(p):
    for (nid, x, y) in NPCS:
        if abs(p['y'] - y) < 3 and abs(p['cx'] - x) <= p['w'] / 2 + 2:
            return True
    for (k, x, y, ex) in INTERACT:
        if abs(p['y'] - y) < 14 and abs(p['cx'] - x) <= p['w'] / 2 + 30:
            return True
    return False


def _graph(nodes):
    n = len(nodes)
    up = [[] for _ in range(n)]
    for i in range(n):
        for j in range(n):
            if i == j:
                continue
            a, b = nodes[i], nodes[j]
            if b['y'] >= a['y']:
                continue
            if a['y'] - b['y'] > 260 or abs(a['cx'] - b['cx']) > 330:
                continue
            if reach_ok(a, b):
                up[i].append(j)
    return up


def _reach_all(nodes, up, alive, start):
    """everything alive reachable from start (up via launches, down by falling onto anything below)"""
    seen = {start}
    stack = [start]
    alive_list = sorted(alive, key=lambda k: nodes[k]['y'])
    while stack:
        i = stack.pop()
        for j in up[i]:
            if j in alive and j not in seen:
                seen.add(j)
                stack.append(j)
        for j in alive_list:          # falling down onto lower ledges (nearby ones - you can steer a bit)
            if j not in seen and nodes[j]['y'] > nodes[i]['y'] + 2 and abs(nodes[j]['cx'] - nodes[i]['cx']) < 200:
                seen.add(j)
                stack.append(j)
    return seen >= alive


def _route(nodes, up, alive, start, goal):
    from collections import deque
    prev = {start: None}
    q = deque([start])
    while q:
        i = q.popleft()
        if i == goal:
            break
        nxt = [j for j in up[i] if j in alive]
        # dropping down onto a nearby lower ledge is also a move
        nxt += [j for j in alive if nodes[j]['y'] > nodes[i]['y'] and nodes[j]['y'] - nodes[i]['y'] < 140
                and abs(nodes[j]['cx'] - nodes[i]['cx']) < 160]
        for j in nxt:
            if j not in prev:
                prev[j] = i
                q.append(j)
    path = []
    k = goal
    while k is not None and k in prev:
        path.append(k)
        k = prev[k]
    return path[::-1]


def thin_and_route():
    global P, SPIKY
    SPIKY = None
    pseudo = pseudo_platforms()
    nodes = P + pseudo
    up = _graph(nodes)
    start = next(i for i, p in enumerate(nodes) if p.get('name') == 'Core Boulders')
    goal = next(i for i, p in enumerate(P) if p.get('name') == 'Launch Pad')
    alive = set(range(len(nodes)))
    rng = _random.Random(66)
    for region, frac in THIN.items():
        idx = [i for i, p in enumerate(P) if _region(p['y']) == region]
        target = int(round(len(idx) * frac))
        cands = [i for i in idx if not (P[i].get('keep') or P[i].get('solid') or P[i]['kind'] in ('pad', 'mantle')
                                         or P[i].get('sink') or P[i].get('blink') or _npc_platform(P[i]))]
        rng.shuffle(cands)
        count = len(idx)
        for i in cands:
            if count <= target:
                break
            alive.discard(i)
            if _reach_all(nodes, up, alive, start):
                count -= 1
            else:
                alive.add(i)
    path = _route(nodes, up, alive, start, goal)
    keep_idx = sorted(i for i in alive if i < len(P))
    remap = {old: new for new, old in enumerate(keep_idx)}
    route = [nodes[i] for i in path]
    P = [P[i] for i in keep_idx]
    SPIKY = None
    return route


ROUTE = thin_and_route()

# annoying elementals sprinkled along the fastest way up (every few launches), plus the ones above
ROUTE_NPC_IDS = ['chip', 'gravelle', 'mica', 'rubble', 'slate', 'chip2', 'gravelle2', 'mica2']


def _place_route_npcs():
    """Spread the annoying ones evenly along the fastest route, on ledges big enough to stand on."""
    def ok(p):
        return not (p.get('solid') or p['w'] < 32 or p.get('sink') or p.get('move') or p.get('blink')
                    or p.get('crumble') or _npc_platform(p) or p['y'] > 3300 or p['y'] < 120)
    placed = []
    taken = [y for (_, x, y) in NPCS]
    n = len(ROUTE_NPC_IDS)
    for k in range(n):
        want = int(3 + (len(ROUTE) - 6) * k / max(1, n - 1))
        for d in (0, 1, -1, 2, -2, 3, -3):
            j = want + d
            if 0 <= j < len(ROUTE) and ok(ROUTE[j]) and all(abs(ROUTE[j]['y'] - y) > 60 for y in taken):
                p = ROUTE[j]
                x = p['cx'] + (p['w'] / 2 - 9) * (1 if k % 2 else -1)   # near an edge, right in the way
                placed.append((ROUTE_NPC_IDS[k], round(x), p['y']))
                taken.append(p['y'])
                break
    return placed


NPCS = NPCS + _place_route_npcs()

# ---- v7 story: the family, found at the launch pad (sprite, x, y px, title, pages)
FAMILY = [
    ('Mother', 192, 84, 'Mom', ["Her hand is still reaching for the rocket's door.",
                                "Scratched into the pad beside her: 'SHE LOCKED IT. OPEN. OPEN. OPEN.'"]),
    ('Shale', 212, 84, 'Shale', ["Your older sister. She carried you up here. Frost in her eyelashes now.",
                                 "She's holding a small rock in one fist. It's your old throwing stone."]),
    ('Father', 272, 84, 'Dad', ["He's sitting against the rocket, facing down the way you came.",
                                "Like he was waiting to see if you'd come up after all."]),
]
# ---- v7 memories: one shard per layer, mostly a little off the fastest route (optional - all 7 change the ending)
MEMORY_TEXT = [
    "Mom's voice, the night before: 'It's only one seat, sweetheart. It should go to someone who matters.'",
    "Years ago, at dinner. Dad laughing: 'Our little thrower. Throws his arms off and still wants more.'",
    "Dr. Marrow at the door: 'The ship is keyed to him. Only him.' Mom's face going very, very still.",
    "Shale whispering in the dark: 'If he's gone, the seat's free. Right?' Nobody answering her.",
    "The edge of the sinkhole. A hand on your back. Warm. Familiar. Then nothing under you at all.",
    "Falling past the sea, looking up: three faces at the top of the hole. A fourth, smaller one, crying. Flint.",
    "The last thing you heard before the dark. Dad, quietly: 'He'll land soft. He's a rock.'",
]


def _memories():
    route_ids = {id(p) for p in ROUTE}
    out = []
    for k, (name, sub, top, bot, ex) in enumerate(REGIONS[:7]):
        cands = [p for p in P if top <= p['y'] < bot and not p.get('solid') and p['kind'] != 'pad'
                 and not p.get('sink') and not p.get('blink') and not _npc_platform(p) and p['y'] < 3520]
        off = [p for p in cands if id(p) not in route_ids] or cands
        q = max(off, key=lambda p: (abs(p['cx'] - 240), -p['y']))
        out.append((round(q['cx']), q['y'] - 16, MEMORY_TEXT[k]))
    return out


MEMORIES = _memories()

# ================================================================== C# export
def cs_str(s):
    return '"' + str(s).replace('\\', '\\\\').replace('"', '\\"') + '"'


def export_cs(path):
    L = []
    w = L.append
    w('// AUTO-GENERATED by art/layout.py - edit the Python layout and re-export, or edit here directly.')
    w('// All coordinates are background pixels (480 x 3600 strip, y DOWN). ClimbLevelBuilder converts them:')
    w('//   world x = (px - 240) / 16,   world y = (3600 - py) / 16')
    w('public static class ClimbLayoutData')
    w('{')
    w('    public struct Plat')
    w('    {')
    w('        public string kind, sprite, name, baked;')
    w('        public float slope;   // v8: px the right end sits higher (+) or lower (-) than the left')
    w('        public float cx, y, w, h;')
    w('        public bool oneWay, slippery, solid, art, sink, crumble;')
    w('        public float moveX, moveY, speed;')
    w('        public float blinkOn, blinkOff, blinkOffset;')
    w('    }')
    w('')
    w('    public static readonly Plat[] Platforms =')
    w('    {')
    for pi, p in enumerate(P):
        spr, h, ow, sl = KINDS[p['kind']]
        solid = p.get('solid', False)
        mv = p.get('move', (0, 0))
        bl = p.get('blink', (0, 0, 0))
        w('        new Plat { slope = %gf, baked = %s, kind = %s, sprite = %s, name = %s, cx = %gf, y = %gf, w = %gf, h = %gf, oneWay = %s, slippery = %s, solid = %s, art = %s, sink = %s, crumble = %s, moveX = %gf, moveY = %gf, speed = %gf, blinkOn = %gf, blinkOff = %gf, blinkOffset = %gf },' % (
            p.get('slope', 0), cs_str('Baked/P_%03d' % pi if p.get('art', True) else ''), cs_str(p['kind']), cs_str(spr), cs_str(p.get('name', '')), p['cx'], p['y'], p['w'], h,
            str(ow and not solid).lower(), str(sl).lower(), str(solid).lower(), str(p.get('art', True)).lower(),
            str(p.get('sink', False)).lower(), str(p.get('crumble', False)).lower(),
            mv[0], mv[1], p.get('speed', 0), bl[0], bl[1], bl[2]))
    w('    };')
    w('')

    def rects(name, rs, n=4):
        w('    public static readonly float[][] %s =' % name)
        w('    {')
        for r in rs:
            w('        new float[] { %s },' % ', '.join('%gf' % v for v in r[:n]))
        w('    };')
        w('')
    for nm, pts in (('LeftSide', LEFT_SIDE), ('RightSide', RIGHT_SIDE)):
        w('    // traced side barrier: x0, y0, x1, y1, ... (bottom to top)')
        w('    public static readonly float[] %s = { %s };' % (nm, ', '.join('%gf' % v for pt in pts for v in pt)))
        w('')
    rects('Solids', SOLIDS)
    rects('LavaKill', LAVA_KILL, 5)
    rects('LavaDrips', LAVA_DRIPS)
    rects('LavaSpurts', LAVA_SPURTS)
    w('    public const float LavaWallBelow = %gf;' % LAVA_WALL_BELOW)
    w('    public const float HotBelow = %gf;' % HOT_BELOW)
    w('    public static readonly float[][] SolidPolys =')
    w('    {')
    for (nm, pts) in SOLID_POLYS:
        w('        new float[] { %s },' % ', '.join('%gf' % v for pt in pts for v in pt))
    w('    };')
    w('    public struct Interact { public string kind, text; public float x, y, bx, by, bw, slide, seconds; }')
    w('    public static readonly Interact[] Interactables =')
    w('    {')
    for (k, x, y, ex) in INTERACT:
        b = ex.get('bridge', (0, 0, 0, 0))
        w('        new Interact { kind = %s, text = %s, x = %gf, y = %gf, bx = %gf, by = %gf, bw = %gf, slide = %gf, seconds = %gf },' % (
            cs_str(k), cs_str(ex.get('text', '')), x, y, b[0], b[1], b[2], b[3], ex.get('seconds', 0)))
    w('    };')
    w('    public struct Body { public string sprite, title; public float x, y; public string[] pages; }')
    w('    public static readonly Body[] Family =')
    w('    {')
    for (spr, x, y, title, pages) in FAMILY:
        w('        new Body { sprite = %s, title = %s, x = %gf, y = %gf, pages = new[] { %s } },' % (
            cs_str(spr), cs_str(title), x, y, ', '.join(cs_str(t) for t in pages)))
    w('    };')
    w('    public struct Memory { public float x, y; public string text; }')
    w('    public static readonly Memory[] Memories =')
    w('    {')
    for (x, y, t) in MEMORIES:
        w('        new Memory { x = %gf, y = %gf, text = %s },' % (x, y, cs_str(t)))
    w('    };')
    w('    // the fastest way up (x, y px), for reference')
    w('    public static readonly float[] Route = { %s };' % ', '.join('%gf, %gf' % (p['cx'], p['y']) for p in ROUTE))
    w('    public static readonly float[] SurfaceSign = { %gf, %gf };' % SURFACE_SIGN)
    w('    public const float FaintAboveY = %gf;' % FAINT_ABOVE_Y)
    w('    // layer starts: x, y_top of the ledge, y px of the layer bottom')
    w('    public static readonly float[][] LayerStarts =')
    w('    {')
    for (name, sub, top, bot, ex) in REGIONS:
        cands = [p for p in P if top <= p['y'] < bot and not p.get('sink') and not p.get('crumble') and not p.get('move') and not p.get('blink')]
        if not cands:
            continue
        q = max(cands, key=lambda p: (p['y'], -abs(p['cx'] - 240)))
        qx, qy = (SPAWN if name == 'The Core' else (q['cx'], q['y']))
        w('        new float[] { %gf, %gf, %gf },' % (qx, qy, bot))
    w('    };')
    w('')
    rects('Water', WATER)
    rects('WaterfallPush', WATERFALL_PUSH, 5)
    rects('Wind', WIND, 6)
    rects('BubbleVents', BUBBLE_VENTS, 3)
    rects('Mushrooms', MUSHROOMS, 2)
    rects('Icicles', ICICLE_ZONES, 2)
    w('    public static readonly float[] LavaSplash = { %s };' % ', '.join('%gf' % v for v in LAVA_SPLASH))
    w('    public static readonly float[] Spawn = { %gf, %gf };' % SPAWN)
    w('    public static readonly float[] Rocket = { %gf, %gf };' % ROCKET)
    ox, oy = LAB['overlay_px']
    sx, sy = LAB['size_px']
    w('    public static readonly float[] LabOverlay = { %gf, %gf, %gf, %gf };' % (ox, oy, sx, sy))
    w('    public static readonly float[] LabRoom = { %s };' % ', '.join('%gf' % v for v in LAB['room']))
    w('')
    w('    public struct Region { public string title, subtitle; public float lineY; }')
    w('    public static readonly Region[] Banners =')
    w('    {')
    for (y, i) in BANNERS:
        w('        new Region { title = %s, subtitle = %s, lineY = %gf },' % (cs_str(REGIONS[i][0]), cs_str(REGIONS[i][1]), y))
    w('    };')
    w('')
    w('    public struct Npc { public string id; public float x, y; }')
    w('    public static readonly Npc[] Npcs =')
    w('    {')
    for (nid, x, y) in NPCS:
        w('        new Npc { id = %s, x = %gf, y = %gf },' % (cs_str(nid), x, y))
    w('    };')
    w('')
    w('    public struct Ambient { public string sprite; public float x0, y0, x1, y1, rate; }')
    w('    public static readonly Ambient[] Ambients =')
    w('    {')
    for (k, x0, y0, x1, y1, r) in AMBIENT:
        w('        new Ambient { sprite = %s, x0 = %gf, y0 = %gf, x1 = %gf, y1 = %gf, rate = %gf },' % (cs_str(k), x0, y0, x1, y1, r))
    w('    };')
    w('')
    w('    public struct Decor { public string sprite; public float x, y, fps; public int sort; }')
    w('    public static readonly Decor[] Kelp =')
    w('    {')
    for (sp, x, y, fps, so) in DECOR:
        w('        new Decor { sprite = %s, x = %gf, y = %gf, fps = %gf, sort = %d },' % (cs_str(sp), x, y, fps, so))
    w('    };')
    w('')
    w('    public struct Swimmer { public string sprite; public float y, x0, x1, speed; }')
    w('    public static readonly Swimmer[] Fish =')
    w('    {')
    for (sp, y, x0, x1, s) in FISH:
        w('        new Swimmer { sprite = %s, y = %gf, x0 = %gf, x1 = %gf, speed = %gf },' % (cs_str(sp), y, x0, x1, s))
    w('    };')
    w('    public static readonly float[][] Birds =')
    w('    {')
    for (y, s) in BIRDS:
        w('        new float[] { %gf, %gf },' % (y, s))
    w('    };')
    w('    public static readonly Swimmer[] Clouds =')
    w('    {')
    for (sp, y, s) in CLOUDS:
        w('        new Swimmer { sprite = %s, y = %gf, x0 = -40f, x1 = 520f, speed = %gf },' % (cs_str(sp), y, s))
    w('    };')
    import json
    ov = json.load(open('/home/claude/work/out/Anim/overlays.json'))
    w('    public struct Overlay { public string name; public float x, y, w, h, fps; public int sort; }')
    w('    public static readonly Overlay[] Overlays =')
    w('    {')
    for o in ov:
        w('        new Overlay { name = %s, x = %gf, y = %gf, w = %gf, h = %gf, fps = %gf, sort = %d },' % (cs_str(o['name']), o['x'], o['y'], o['w'], o['h'], o['fps'], o['sort']))
    w('    };')
    w('}')
    with open(path, 'w') as fh:
        fh.write('\n'.join(L) + '\n')
    print('wrote', path)


if __name__ == '__main__':
    bad = check()

if __name__ == '__main__' and '--export' in sys.argv:
    export_cs('/home/claude/work/unity/Assets/Editor/GTS/ClimbLayoutData.cs')
