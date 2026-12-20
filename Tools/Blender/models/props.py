"""Map props for the Kursk battlefield: trees, rocks, ruins, village, church, windmill, embankment, tank traps.
Origin on the ground, +z forward. Run: blender -b --python Tools/Blender/models/props.py [-- PineA BirchA ...]"""
import math
import os
import random
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector, noise

sys.path.append(os.path.join(os.path.dirname(__file__), '..'))
import lib  # noqa: E402
from lib import Part, export, reset  # noqa: E402
from parts import walls, windows, gable_roof, hip_roof, crate, fence  # noqa: E402


def setup(ao=0.6):
    reset()
    lib.AO_DISTANCE = ao
    lib.PAINT.update({
        'bark': (0x4a3826, 'slats', (0.25, 0.25)), 'birchbark': (0xd9d4c6, 'noise', None),
        'needle': (0x33522c, 'camo', ((0x395a30, 0x2d4928, 0x3d5c33), 7.0, False)),
        'leaf': (0x55732f, 'camo', ((0x5d7c33, 0x4a682a, 0x637f36), 8.0, False)),
        'rock': (0x6f695d, 'camo', ((0x77726a, 0x676155, 0x706858), 3.0, False)),
        'moss': (0x55582f, 'camo', ((0x5e6535, 0x4c4f2c, 0x626038), 5.0, False)),
        'earth': (0x55582f, 'camo', ((0x5b5f33, 0x56492f, 0x4f5a2d), 3.5, False)),
        'grassy': (0x5b7a35, 'camo', ((0x6f8a3a, 0x4d6a2c, 0x7f9444), 1.1, False)),
        'brick': (0x84584a, 'panel', (0.3, 0.1)), 'plaster': (0xaaa28d, 'noise', None),
        'soot': (0x2c2925, 'noise', None), 'rubble': (0x6c6258, 'camo', ((0x8c4b37, 0x7c7468, 0x4a443c), 2.5, False)),
        'log': (0x7a5632, 'slats', (0.2, 0.2)), 'thatch': (0x66583a, 'slats', (0.09, 0.09)),
        'timber': (0x4a3a28, 'noise', None), 'trim': (0xd2ccb8, 'noise', None), 'blue': (0x35607a, 'noise', None),
        'white': (0xe0dccd, 'panel', (1.0, 0.6)), 'copper': (0x4f7a62, 'slats', (0.12, 0.12)), 'gold': (0xc6a23c, 'noise', None),
        'hay': (0xb59b4f, 'slats', (0.06, 0.06)), 'steel': (0x4b4e51, 'noise', None), 'metal': (0x55524b, 'noise', None),
        'wood': (0x6e4e2c, 'noise', None), 'dark': (0x1d1d1c, 'noise', None), 'glass': (0x2c3c46, 'noise', None),
        'concrete': (0x8a877e, 'noise', None), 'olive': (0x4f5434, 'noise', None), 'rust': (0x6e4630, 'noise', None), 'wire': (0x2a2927, 'noise', None), 'sand': (0x7a6c4c, 'noise', None),
    })
    return Part('body')


def blob(p, mat, x, y, z, rx, ry, rz=None, seg=10):
    """Ellipsoid foliage clump."""
    rz = rz or rx
    prof = [(0.0, 0.0)] + [(ry * math.sin(a), rx * math.cos(a)) for a in [-math.pi / 2 + i * math.pi / 6 for i in range(1, 6)]]
    prof = [(ry * math.sin(a), max(0.0, rx * math.cos(a))) for a in [-math.pi / 2 + i * math.pi / 6 for i in range(0, 7)]]
    prof[0] = (prof[0][0], 0.0)
    prof[-1] = (prof[-1][0], 0.0)
    p.lathe(mat, prof, (x, y, z), seg=seg, axis='y')


def pine(name, seed, h):
    p = setup(0.8)
    r = random.Random(seed)
    p.lathe('bark', [(0, 0), (0, 0.34), (h * 0.5, 0.2), (h * 0.9, 0.08), (h * 0.9, 0)], (0, 0, 0), seg=8, axis='y')
    tiers = 7
    for i in range(tiers):
        t = i / (tiers - 1)
        y0 = h * (0.2 + 0.65 * t)
        R = (2.6 - 1.9 * t) * (0.9 + 0.2 * r.random())
        ht = 2.6 - 1.0 * t
        ox, oz = r.uniform(-0.12, 0.12), r.uniform(-0.12, 0.12)
        p.lathe('needle', [(0, 0), (-0.35, R * 0.8), (0.0, R), (ht * 0.4, R * 0.55), (ht, 0.0)], (ox, y0, oz), seg=11, axis='y')
    p.lathe('needle', [(0, 0), (0, 0.4), (1.4, 0)], (0, h * 0.85, 0), seg=8, axis='y')
    export([p], name, 'Props', texture=1024)


def birch(name, seed, h):
    p = setup(0.8)
    r = random.Random(seed)
    p.lathe('birchbark', [(0, 0), (0, 0.18), (h * 0.5, 0.12), (h * 0.85, 0.06), (h * 0.85, 0)], (0, 0, 0), seg=7, axis='y')
    for i in range(3):  # side limbs
        a = i * 2.1 + r.random()
        p.tube('birchbark', [(0, h * 0.5, 0), (math.sin(a) * 1.2, h * 0.7, math.cos(a) * 1.2)], 0.06, seg=4)
    for i in range(7):
        a = i * 0.9 + r.random()
        d = r.uniform(0.6, 1.9) if i else 0.0
        blob(p, 'leaf', math.sin(a) * d, h * (0.62 + 0.28 * r.random()), math.cos(a) * d, r.uniform(1.4, 2.0), r.uniform(1.0, 1.5), seg=9)
    export([p], name, 'Props', texture=1024)


def broken_wall(p, x0, z0, x1, z1, h, seed, windows_n=3, base=1.0, mat='brick', thick=0.4):
    """A continuous plastered wall with window holes, snapped off along a ragged line that shows bare brick."""
    r = random.Random(seed)
    ln = math.hypot(x1 - x0, z1 - z0)
    cx, cz = (x0 + x1) / 2, (z0 + z1) / 2
    yaw = math.degrees(math.atan2(x1 - x0, z1 - z0))
    n = max(6, int(ln / 0.4))
    step = ln / n
    phase = r.uniform(0, 6)
    sill, head = 1.1, 2.35

    corners = [max(0.7, min(h, h * (0.74 + 0.22 * math.sin(c * 2.1 + phase) + r.uniform(-0.2, 0.2))))
               for c in range(int(ln / 1.3) + 2)]

    def edge(u):  # straight snapped segments: small jags read as noise from the camera
        c = u * (len(corners) - 2)
        i = int(c)
        return corners[i] + (corners[i + 1] - corners[i]) * (c - i)

    def plaster_line(u):  # plaster has fallen away below the break
        return max(0.4, edge(u) - 0.55 - 0.3 * math.sin(u * 9.0 + phase))

    with p.rot((cx, 0, cz), yaw=yaw):
        for i in range(n):
            u0, u1 = i / n, (i + 1) / n
            z0, z1 = cz - ln / 2 + i * step, cz - ln / 2 + (i + 1) * step
            t0, t1, l0, l1 = edge(u0), edge(u1), plaster_line(u0), plaster_line(u1)
            is_window = 0.3 < ((i + 0.5) / n * windows_n) % 1.0 < 0.7

            def strip(m, th, lo0, lo1, hi0, hi1):
                if hi0 - lo0 > 0.01 or hi1 - lo1 > 0.01:
                    p.prism(m, [(z0, lo0), (z1, lo1), (z1, max(hi1, lo1 + 0.005)), (z0, max(hi0, lo0 + 0.005))], th, cx, bevel=0.0)

            for a, b in ([(0.0, sill), (head, h)] if is_window else [(0.0, h)]):
                strip('plaster', thick, min(a, l0), min(a, l1), min(b, l0), min(b, l1))
                strip(mat, thick * 0.9, max(min(a, t0), l0), max(min(a, t1), l1), max(min(b, t0), l0), max(min(b, t1), l1))
            if is_window and min(t0, t1) > sill:
                p.box('timber', (thick * 1.25, 0.1, step), (cx, sill - 0.05, (z0 + z1) / 2), bevel=0.0)
        p.box('soot', (thick * 1.1, 0.45, ln), (cx, 0, cz), bevel=0.0)  # plinth


def rubble(p, cx, cz, rad, n, seed, hmax=0.7):
    r = random.Random(seed)
    for i in range(n):
        a, d = r.random() * math.tau, r.random() * rad
        s = r.uniform(0.15, 0.55)
        with p.rot((cx + math.sin(a) * d, 0, cz + math.cos(a) * d), yaw=r.uniform(0, 180), roll=r.uniform(-25, 25), pitch=r.uniform(-20, 20)):
            p.box(r.choice(('rubble', 'brick', 'plaster', 'rubble')), (s, min(hmax, s * 0.7), s * r.uniform(0.6, 1.4)),
                  (cx + math.sin(a) * d, 0, cz + math.cos(a) * d), bevel=0.04)


def ruin_house(name, seed, w, d, h):
    p = setup(0.9)
    r = random.Random(seed)
    p.box('rubble', (w + 0.4, 0.2, d + 0.4), (0, 0, 0), bevel=0.0)
    hw, hd = w / 2, d / 2
    broken_wall(p, -hw, -hd, hw, -hd, h, seed + 1, 3, 1.0)
    broken_wall(p, hw, -hd, hw, hd, h * 0.8, seed + 2, 2, 1.0)
    broken_wall(p, hw, hd, -hw * 0.2, hd, h * 0.7, seed + 3, 2, 1.0)
    broken_wall(p, -hw, hd, -hw, -hd, h * 0.55, seed + 4, 2, 1.0)
    p.box('brick', (1.1, h + 1.6, 1.1), (-hw + 1.2, 0, -hd + 1.3), bevel=0.0)  # surviving chimney stack
    for i in range(4):  # charred rafters and joists
        z = -hd + 0.8 + i * (d - 1.6) / 3
        p.tube('soot', [(-hw + 0.2, h * 0.7 + 0.5, z), (hw * 0.3, 0.6 + r.random(), z + r.uniform(-0.4, 0.4))], 0.09, seg=4)
    rubble(p, 0, 0, min(hw, hd) * 0.95, 60, seed + 7, 0.35)
    for k in range(3):  # slabs of fallen wall
        x, z = r.uniform(-hw * 0.6, hw * 0.6), r.uniform(-hd * 0.6, hd * 0.6)
        with p.rot((x, 0.2, z), yaw=r.uniform(0, 180), pitch=r.uniform(-18, 18), roll=r.uniform(-18, 18)):
            p.box('plaster', (r.uniform(1.2, 2.2), 0.22, r.uniform(0.8, 1.4)), (x, 0.15, z), bevel=0.03)
    export([p], name, 'Props', texture=2048)


def izba(name, seed, w, d, trim='blue', roof='thatch', porch=False, lean_to=False, well=False, two_chimneys=False):
    """A log cottage; seed, trim colour, roof, porch, woodshed lean-to and well make each one different."""
    p = setup(0.7)
    lib.PAINT.update({'green': (0x3f6b50, 'noise', None), 'stone': (0x7d7a70, 'panel', (0.5, 0.25))})
    r = random.Random(seed)
    p.box('timber', (w + 0.3, 0.5, d + 0.3), (0, 0, 0), bevel=0.0)
    p.box('log', (w, 2.5, d), (0, 0.5, 0), bevel=0.03)
    for k in range(8):                                  # course lines so the walls read as stacked logs
        y = 0.62 + k * 0.3
        for s_ in (-1, 1):
            p.box('timber', (w + 0.04, 0.03, 0.04), (0, y, s_ * (d / 2 + 0.02)), bevel=0.0)
            p.box('timber', (0.04, 0.03, d + 0.04), (s_ * (w / 2 + 0.02), y, 0), bevel=0.0)
    for y in (1.0, 1.6, 2.3):                           # log ends at the corners
        for sx in (-1, 1):
            for sz in (-1, 1):
                p.cyl('log', 0.14, 0.7, (sx * w / 2, y + 0.5, sz * d / 2), axis='x', seg=8)
    n = 2 if w < 6.5 else 3
    for i in range(n):                                  # carved window frames, shutters, sills
        x = (i - (n - 1) / 2) * (w / n) * 0.82
        if porch and i == n // 2:
            continue
        p.box(trim, (0.95, 0.95, 0.12), (x, 1.5, d / 2 + 0.04), bevel=0.0)
        p.box('glass', (0.7, 0.68, 0.1), (x, 1.62, d / 2 + 0.07), bevel=0.0)
        p.box('timber', (0.05, 0.7, 0.12), (x, 1.62, d / 2 + 0.09), bevel=0.0)
        p.box(trim, (0.3, 0.95, 0.14), (x - 0.62, 1.5, d / 2 + 0.05), bevel=0.0)
        p.box(trim, (0.3, 0.95, 0.14), (x + 0.62, 1.5, d / 2 + 0.05), bevel=0.0)
        p.box(trim, (1.25, 0.14, 0.18), (x, 1.35, d / 2 + 0.07), bevel=0.0)
        p.box(trim, (1.25, 0.2, 0.14), (x, 2.5, d / 2 + 0.05), bevel=0.0)
    for sx in (-1, 1):                                  # one window in each end wall
        p.box(trim, (0.12, 0.85, 0.85), (sx * (w / 2 + 0.04), 1.5, r.uniform(-0.3, 0.3)), bevel=0.0)
        p.box('glass', (0.1, 0.62, 0.62), (sx * (w / 2 + 0.07), 1.62, 0), bevel=0.0)
    p.box('wood', (0.9, 1.8, 0.14), (0, 0.5, -d / 2 - 0.02), bevel=0.0)
    if porch:                                           # covered porch with carved posts
        p.box('wood', (2.4, 0.2, 1.6), (0, 0.45, d / 2 + 0.8), bevel=0.02)
        for x in (-1.0, 1.0):
            p.box(trim, (0.16, 2.1, 0.16), (x, 0.6, d / 2 + 1.5), bevel=0.02)
        p.box('wood', (2.0, 1.7, 0.14), (0, 0.65, d / 2 + 0.02), bevel=0.0)
        with p.rot((0, 2.7, d / 2 + 0.8), pitch=14):
            p.box('timber', (2.8, 0.14, 2.0), (0, 2.65, d / 2 + 0.8), bevel=0.02)
    gable_roof(p, 0, 3.0, 0, w, d, 1.7, mat=roof, along='x', over=0.35)
    for x in ((-w * 0.2, w * 0.2) if two_chimneys else (w * 0.2,)):
        p.box('brick', (0.6, 2.4, 0.6), (x, 3.0, -d * 0.15), bevel=0.0)
        p.box('soot', (0.7, 0.12, 0.7), (x, 5.4, -d * 0.15), bevel=0.0)
    if lean_to:                                         # woodshed against the end wall, stacked firewood
        sx = 1 if seed % 2 else -1
        p.box('timber', (2.4, 0.1, d * 0.8), (sx * (w / 2 + 1.2), 2.0, 0), bevel=0.02)
        for z in (-d * 0.4, d * 0.4):
            p.box('timber', (0.14, 2.0, 0.14), (sx * (w / 2 + 2.3), 0, z), bevel=0.0)
        for k in range(4):
            p.cyl('log', 0.13, d * 0.7, (sx * (w / 2 + 1.0 + 0.3 * (k % 2)), 0.25 + 0.26 * (k // 2) * 2, 0), axis='z', seg=7)
    if well:                                            # a well with a windlass
        wx, wz = -w / 2 - 2.2, d / 2 + 1.0
        p.cyl('stone', 0.6, 0.8, (wx, 0.4, wz), seg=12)
        for s_ in (-1, 1):
            p.box('timber', (0.1, 1.9, 0.1), (wx + s_ * 0.6, 0.0, wz), bevel=0.0)
        p.cyl('log', 0.07, 1.4, (wx, 1.7, wz), axis='x', seg=6)
        p.box('wood', (1.5, 0.1, 0.9), (wx, 1.9, wz), bevel=0.02)
    fence(p, w + 3.5, d + 3.5, front=False, h=1.1, y=0.0)
    export([p], name, 'Props', texture=2048)


def haystack(name):
    p = setup(0.5)
    p.lathe('hay', [(0, 0), (0, 1.9), (0.6, 2.0), (1.5, 1.6), (2.4, 0.9), (3.0, 0.0)], (0, 0, 0), seg=14, axis='y')
    p.tube('wood', [(0, 2.9, 0), (0, 3.9, 0)], 0.05, seg=4)
    export([p], name, 'Props', texture=512)


def windmill(name):
    p = setup(0.8)
    for sx in (-1, 1):
        for sz in (-1, 1):  # trestle
            p.tube('timber', [(sx * 1.6, 0, sz * 1.6), (sx * 0.5, 2.8, sz * 0.5)], 0.14, seg=5)
    p.tube('timber', [(0, 0, 0), (0, 3.0, 0)], 0.25, seg=6)
    p.box('timber', (3.4, 0.3, 3.4), (0, 2.6, 0), bevel=0.0)
    p.box('log', (2.8, 3.6, 2.8), (0, 2.9, 0), bevel=0.04)
    gable_roof(p, 0, 6.5, 0, 2.8, 2.8, 1.3, mat='timber', along='z', over=0.25)
    p.box('wood', (0.7, 1.4, 0.1), (0, 3.0, 1.45), bevel=0.0)
    p.cyl('metal', 0.2, 0.7, (0, 5.0, 1.8), axis='z', seg=8)
    for k in range(4):  # sails
        with p.rot((0, 5.0, 1.9), roll=k * 90 + 20):
            p.box('timber', (0.2, 8.6, 0.16), (0, 5.0 - 4.3, 2.0), bevel=0.0)
            p.box('hay', (1.6, 6.0, 0.06), (0.85, 5.0 + 1.0, 2.0) if False else (0.9, 5.0 + 0.9, 2.05), bevel=0.0)
            for yy in range(1, 6):
                p.box('timber', (1.8, 0.05, 0.1), (0.9, 5.0 + yy * 1.0, 2.0), bevel=0.0)
    p.tube('timber', [(0, 3.0, -1.4), (0, 0, -4.2)], 0.1, seg=4)
    export([p], name, 'Props', texture=1024)


def onion(p, x, y, z, r):
    p.lathe('copper', [(0, 0), (0.0, r * 0.55), (r * 0.45, r * 0.95), (r * 1.0, r), (r * 1.5, r * 0.6), (r * 2.0, r * 0.2), (r * 2.4, 0.0)], (x, y, z), seg=14, axis='y')
    p.tube('gold', [(x, y + r * 2.3, z), (x, y + r * 3.4, z)], 0.05, seg=4)
    p.tube('gold', [(x - r * 0.4, y + r * 3.0, z), (x + r * 0.4, y + r * 3.0, z)], 0.05, seg=4)


def church(name):
    p = setup(0.9)
    p.box('white', (7.0, 6.2, 11.0), (0, 0, 0), bevel=0.03)  # nave
    p.box('trim', (7.2, 0.4, 11.2), (0, 0, 0), bevel=0.0)
    p.cyl('white', 2.4, 6.2, (0, 3.1, -5.5), seg=14)  # apse
    p.box('white', (4.4, 5.0, 4.4), (0, 0, 6.8), bevel=0.03)  # bell tower
    p.box('trim', (4.6, 0.3, 4.6), (0, 5.0, 6.8), bevel=0.0)
    p.box('white', (3.2, 3.4, 3.2), (0, 5.3, 6.8), bevel=0.03)
    for sx in (-1, 1):
        p.box('dark', (0.12, 2.0, 0.9), (sx * 1.6, 5.9, 6.8), bevel=0.0)
        p.box('dark', (0.9, 2.0, 0.12), (0, 5.9, 6.8 + sx * 1.6), bevel=0.0)
    p.lathe('copper', [(0, 0), (0.0, 2.2), (1.0, 1.9), (4.2, 0.2), (5.0, 0.0)], (0, 8.7, 6.8), seg=8, axis='y')
    p.tube('gold', [(0, 13.6, 6.8), (0, 15.0, 6.8)], 0.06, seg=4)
    p.tube('gold', [(-0.5, 14.5, 6.8), (0.5, 14.5, 6.8)], 0.06, seg=4)
    gable_roof(p, 0, 6.2, 0.4, 7.0, 10.2, 1.6, mat='copper', along='z', over=0.2)
    p.cyl('white', 1.7, 2.6, (0, 7.5, 0), seg=16)  # drum and main onion dome
    for k in range(8):
        a = k * math.tau / 8
        p.box('dark', (0.3, 1.0, 0.1), (math.sin(a) * 1.71, 7.5, math.cos(a) * 1.71), bevel=0.0) if False else None
    onion(p, 0, 8.8, 0, 2.2)
    for sx in (-1, 1):
        onion(p, sx * 2.4, 6.2, -3.8 if False else 2.8, 0.9)
    onion(p, 0, 5.6, -5.5, 1.0)
    p.box('dark', (1.6, 2.6, 0.12), (0, 0, 12.3), bevel=0.0)
    for x in (-2.2, 2.2):
        for z in (-3.0, 0.0, 3.0):
            p.box('dark', (0.12, 1.5, 0.7), (3.52 * (1 if x > 0 else -1), 2.4, z), bevel=0.0)
    export([p], name, 'Props', texture=1024)


def embankment(name, length=28.0, width=7.0, h=3.4):
    p = setup(0.9)
    secs = []
    n = 28
    for i in range(n + 1):
        t = i / n
        z = -length / 2 + length * t
        taper = math.sin(min(t, 1 - t) * math.pi / 2) ** 0.6 if 0 < t < 1 else 0.05
        taper = max(0.12, min(1.0, taper * 1.4))
        ring = []
        for k in range(17):  # half-ellipse cross-section with a flat-ish crest
            a = math.pi * k / 16
            ring.append((math.cos(a) * width / 2 * (0.97 + 0.05 * math.sin(i * 0.7 + k * 0.8)), math.sin(a) ** 0.8 * h * taper * (0.93 + 0.08 * math.sin(i * 0.9 + k * 0.35) + 0.03 * math.sin(i * 2.3 + k * 1.7))))
        secs.append((z, ring))
    p.skin('earth', secs)
    export([p], name, 'Props', texture=1024)


def hedgehog(name):
    p = setup(0.3)
    for roll, pitch, yaw in ((45, 0, 0), (0, 0, 0), (0, 45, 0)):
        with p.rot((0, 0.55, 0), roll=roll, pitch=pitch, yaw=yaw):
            p.box('steel', (1.5, 0.1, 0.1), (0, 0.55, 0), bevel=0.0)
    with p.rot((0, 0.55, 0), pitch=45):
        p.box('steel', (0.1, 0.1, 1.5), (0, 0.5, 0), bevel=0.0)
    with p.rot((0, 0.55, 0), roll=45):
        p.box('steel', (0.1, 1.5, 0.1), (0, 0, 0), bevel=0.0)
    export([p], name, 'Props', texture=256)


def wire(name, length=6.0):
    p = setup(0.3)
    for i in range(4):
        x = -length / 2 + i * length / 3
        p.box('wood', (0.12, 1.3, 0.12), (x, 0, 0), bevel=0.0)
    for y in (0.35, 0.7, 1.05):
        p.tube('wire', [(-length / 2 + k * length / 12, y + 0.06 * math.sin(k * 2.2), 0.05 * math.sin(k * 1.3)) for k in range(13)], 0.012, seg=3)
    for k in range(5):  # coiled wire
        x = -length / 2 + 0.5 + k * length / 5.5
        p.tube('wire', [(x + math.cos(a) * 0.35, 0.45 + math.sin(a) * 0.35, 0.3) for a in [i * math.tau / 10 for i in range(11)]], 0.012, seg=3)
    export([p], name, 'Props', texture=256)


def pole(name):
    p = setup(0.3)
    p.lathe('bark', [(0, 0), (0, 0.16), (7.5, 0.1), (7.5, 0)], (0, 0, 0), seg=7, axis='y')
    p.box('wood', (2.0, 0.12, 0.12), (0, 6.8, 0), bevel=0.0)
    for x in (-0.85, -0.3, 0.3, 0.85):
        p.cyl('glass', 0.05, 0.16, (x, 7.0, 0), seg=5)
    export([p], name, 'Props', texture=256)


def crater(name):
    p = setup(0.5)
    prof = [(0.0, 0.0), (0.0, 3.2), (0.18, 3.0), (0.32, 2.4), (0.34, 1.5), (0.1, 1.2), (-0.1, 0.0)]
    p.lathe('earth', [(u, rr) for u, rr in [(0.0, 3.4), (0.35, 3.0), (0.5, 2.5), (0.15, 1.8), (-0.05, 0.0), (-0.05, 3.4)] ] if False else
            [(0.0, 0.0), (-0.12, 1.6), (0.0, 2.2), (0.32, 2.7), (0.4, 3.1), (0.0, 3.6)], (0, 0, 0), seg=14, axis='y')
    export([p], name, 'Props', texture=512)


import bmesh  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402


def lump(p, mat, x, y, z, rx, ry, rz, seed, rough=0.28, sub=2, floor=None):
    """Faceted organic lump (rock, foliage clump): a displaced icosphere."""
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=1.0)
    s = seed * 1.7
    for v in bm.verts:
        n = v.co.normalized()
        k = 1.0 + rough * (math.sin(n.x * 3.1 + s) * math.cos(n.y * 2.7 - s) + 0.6 * math.sin(n.z * 4.3 + s * 2.0) + 0.35 * math.sin((n.x + n.y) * 7.0 + s))
        v.co = Vector((n.x * rx * k, n.y * rz * k, n.z * ry * k))
        if floor is not None:
            v.co.z = max(v.co.z, -ry * floor)
    bmesh.ops.transform(bm, matrix=Matrix.Translation(lib.pt(x, y, z)), verts=bm.verts)
    p._add(bm, mat, 0.0)


def rock(p, x, z, rx, ry, rz, seed, sub):
    """A weathered, fractured stone: a lumpy sphere sheared flat along a few random planes, moss on its upper faces."""
    r = random.Random(seed)
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=1.0)
    cuts = []
    for _ in range(9):
        n = Vector((r.uniform(-1, 1), r.uniform(-1, 1), r.uniform(-0.25, 1))).normalized()
        cuts.append((n, r.uniform(0.68, 0.9)))
    shift = Vector((seed * 1.3, seed * 0.7, seed * 2.1))
    for v in bm.verts:
        k = 1.0 + 0.32 * noise.noise(v.co * 1.4 + shift)
        co = v.co * k
        for n, d in cuts:
            over = co.dot(n) - d
            if over > 0:
                co -= n * over * 0.94
        co *= 1.0 + 0.06 * noise.noise(co * 5.5 + shift)
        v.co = Vector((co.x * rx, co.y * rz, max(co.z * ry, -ry * 0.45)))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    moss = bm.copy()
    bmesh.ops.delete(moss, geom=[f for f in moss.faces if f.normal.z < 0.72 or noise.noise(f.calc_center_median() * 1.1 + shift) < 0.02], context='FACES')
    for v in moss.verts:
        v.co.z += 0.012 * ry
    bmesh.ops.delete(moss, geom=[v for v in moss.verts if not v.link_faces], context='VERTS')
    move = Matrix.Translation(lib.pt(x, ry * 0.42, z))
    for mesh, mat in ((bm, 'rock'), (moss, 'moss')):
        if not mesh.faces:
            mesh.free()
            continue
        bmesh.ops.transform(mesh, matrix=move, verts=mesh.verts)
        before = len(p.pieces)
        if mat == 'moss':  # an open skin: keep its normals as they are (recalculating could turn it inside out)
            me = bpy.data.meshes.new('piece')
            mesh.to_mesh(me)
            mesh.free()
            me.materials.append(lib.material('moss'))
            ob = bpy.data.objects.new('piece', me)
            bpy.context.scene.collection.objects.link(ob)
            p.pieces.append(ob)
        else:
            p._add(mesh, mat)
        assert len(p.pieces) == before + 1


def boulder(name, seed, size):
    p = setup(0.7)
    r = random.Random(seed)
    rock(p, 0, 0, size * 1.15, size * 0.85, size, seed, 4)
    for i in range(4):
        a = i * 1.7 + r.random()
        d = size * r.uniform(0.85, 1.35)
        s = size * r.uniform(0.25, 0.5)
        rock(p, math.sin(a) * d, math.cos(a) * d, s * 1.15, s * 0.8, s, seed * 11 + i, 2 if size < 2 else 3)
    export([p], name, 'Props', texture=1024)


def birch(name, seed, h):
    p = setup(0.8)
    r = random.Random(seed)
    p.lathe('birchbark', [(0, 0), (0, 0.2), (h * 0.5, 0.13), (h * 0.9, 0.05), (h * 0.9, 0)], (0, 0, 0), seg=7, axis='y')
    for i in range(6):  # limbs carrying leaf clusters
        a = i * 1.05 + r.random() * 0.5
        y0 = h * (0.38 + 0.08 * i)
        reach = r.uniform(1.4, 2.4) * (1.1 - 0.1 * i)
        tip = (math.sin(a) * reach, y0 + reach * 0.7, math.cos(a) * reach)
        p.tube('birchbark', [(0, y0, 0), tip], 0.07, seg=4)
        for j in range(2):
            lump(p, 'leaf', tip[0] * (0.7 + 0.5 * j), tip[1] + 0.3 * j, tip[2] * (0.7 + 0.5 * j), r.uniform(1.0, 1.5), r.uniform(0.7, 1.0), r.uniform(1.0, 1.5), seed * 7 + i * 3 + j, 0.35, 1)
    lump(p, 'leaf', 0, h * 0.88, 0, 1.4, 1.0, 1.4, seed + 40, 0.3, 1)
    export([p], name, 'Props', texture=1024)


def pine(name, seed, h):
    p = setup(0.8)
    r = random.Random(seed)
    p.lathe('bark', [(0, 0), (0, 0.34), (h * 0.5, 0.2), (h * 0.9, 0.08), (h * 0.9, 0)], (0, 0, 0), seg=8, axis='y')
    tiers = 9
    for i in range(tiers):
        t = i / (tiers - 1)
        y0 = h * (0.16 + 0.7 * t)
        R = (2.5 - 1.8 * t) * (0.85 + 0.3 * r.random())
        ht = 2.3 - 0.9 * t
        for k in range(2):
            ox, oz = r.uniform(-0.2, 0.2), r.uniform(-0.2, 0.2)
            with p.rot((0, y0, 0), yaw=r.uniform(0, 90), roll=r.uniform(-4, 4)):
                p.lathe('needle', [(0, 0), (-0.55, R * 0.82), (-0.12, R), (ht * 0.35, R * 0.62), (ht * 0.38, R * 0.5), (ht, 0.0)], (ox, y0 + 0.1 * k, oz), seg=9, axis='y')
    p.lathe('needle', [(0, 0), (0, 0.35), (1.5, 0)], (0, h * 0.86, 0), seg=6, axis='y')
    export([p], name, 'Props', texture=1024)


def sandbags(name):
    """The defence-line prop: a shallow arc of staggered burlap sandbags, 5 courses, built from real bags."""
    p = setup(0.5)
    r = random.Random(4)
    from parts import bag
    lib.PAINT.update({'sack': (0x9c8d63, 'noise', None), 'sand': (0xb6a474, 'noise', None)})
    courses = 5
    for row in range(courses):
        n = 10 - (row % 2)
        for i in range(n):
            u = (i + 0.5 * (row % 2)) / (n - 0.5 * (row % 2) + 0.0001) - 0.5 if False else ((i + 0.5 * (row % 2)) / 9.5 - 0.5)
            if abs(u) > 0.52:
                continue
            h = 0.19 * (0.9 + 0.2 * row / (courses - 1))
            x, z = u * 5.6, -((u * 2) ** 2) * 0.9 + 0.5
            yaw = math.degrees(math.atan(u * 1.3)) + 90 + r.uniform(-6, 6)
            for off in (0.0, 0.34):    # two bags thick
                zz = z + off
                bag(p, x, 0.015 + row * 0.155, zz, yaw, (0.6, 0.34, h * 1.15), r.choice(('sand', 'sack')), r.randrange(4), r.uniform(-3, 3), r.randrange(99))
    export([p], name, os.environ.get('YF_PROP_OUT', 'Props'), texture=1024)


def plank_fence(name, length=6.0):
    p = setup(0.4)
    r = random.Random(8)
    x = -length / 2
    while x < length / 2:
        w = r.uniform(0.18, 0.3)
        if r.random() > 0.08:
            h = r.uniform(1.35, 1.75)
            with p.rot((x, 0, 0), roll=r.uniform(-4, 4)):
                p.box('wood', (w * 0.86, h, 0.07), (x, 0, 0), bevel=0.015)
        x += w
    for y in (0.4, 1.15):
        p.box('timber', (length, 0.12, 0.08), (0, y, -0.08), bevel=0.0)
    for x in (-length / 2, 0, length / 2):
        p.box('timber', (0.18, 1.6, 0.18), (x, 0, -0.1), bevel=0.02)
    export([p], name, 'Props', texture=512)


def crates(name):
    p = setup(0.5)
    r = random.Random(12)
    for x, y, z, s in ((-0.6, 0, 0, 0.9), (0.45, 0, 0.1, 1.05), (-0.1, 0.9, 0.05, 0.75), (1.4, 0, -0.5, 0.7), (-1.5, 0, 0.45, 0.6)):
        yaw = r.uniform(-25, 25)
        with p.rot((x, y, z), yaw=yaw):
            crate(p, x, y, z, s, s * 0.8, s * 0.9) if False else None
            p.box('wood', (s, s * 0.8, s * 0.9), (x, y, z), bevel=0.03)
            for dy in (0.06, s * 0.8 - 0.14):
                p.box('timber', (s * 1.04, 0.09, s * 0.94), (x, y + dy, z), bevel=0.0)
    for i in range(3):  # ammunition boxes
        p.box('olive', (0.8, 0.3, 0.35), (0.2 + i * 0.12, i * 0.3, 1.05), bevel=0.03)
    export([p], name, 'Props', texture=512)


def barrels(name):
    p = setup(0.5)
    for x, z, mat in ((0, 0, 'rust'), (0.78, 0.15, 'olive'), (0.3, 0.7, 'olive'), (-0.72, 0.3, 'rust')):
        p.lathe(mat, [(0, 0), (0, 0.33), (0.18, 0.36), (0.2, 0.39), (0.24, 0.36), (0.74, 0.36), (0.78, 0.39), (0.8, 0.36), (0.98, 0.33), (0.98, 0)],
                (x, 0, z), seg=14, axis='y')
    p.cyl('rust', 0.34, 1.0, (-0.1, 0.34, -0.8), axis='x', seg=14, bevel=0.04)
    export([p], name, 'Props', texture=512)


def logpile(name):
    p = setup(0.6)
    r = random.Random(5)
    for row, n in enumerate((5, 4, 3)):
        for i in range(n):
            z = (i - (n - 1) / 2) * 0.46
            p.cyl('log', r.uniform(0.2, 0.24), r.uniform(3.2, 3.8), (r.uniform(-0.2, 0.2), 0.22 + row * 0.38, z), axis='x', seg=9)
    for x in (-1.4, 1.4):
        for z in (-1.28, 1.28):
            p.box('timber', (0.14, 1.1, 0.14), (x, 0, z), bevel=0.0)
    export([p], name, 'Props', texture=512)


def debris(name):
    p = setup(0.5)
    r = random.Random(31)
    rubble(p, 0, 0, 2.4, 55, 41, 0.3)
    for i in range(7):  # splintered beams and planks
        x, z = r.uniform(-1.8, 1.8), r.uniform(-1.8, 1.8)
        with p.rot((x, 0.15, z), yaw=r.uniform(0, 180), pitch=r.uniform(-14, 14)):
            p.box(r.choice(('timber', 'wood', 'soot')), (0.16, 0.12, r.uniform(1.0, 2.4)), (x, 0.1, z), bevel=0.01)
    export([p], name, 'Props', texture=512)


BUILD = {
    'Sandbags': lambda: sandbags('Sandbags'), 'PlankFence': lambda: plank_fence('PlankFence'), 'Crates': lambda: crates('Crates'),
    'Barrels': lambda: barrels('Barrels'), 'LogPile': lambda: logpile('LogPile'), 'Debris': lambda: debris('Debris'),
    'PineA': lambda: pine('PineA', 1, 11.0), 'PineB': lambda: pine('PineB', 2, 9.0), 'PineC': lambda: pine('PineC', 3, 13.0),
    'BirchA': lambda: birch('BirchA', 1, 8.5), 'BirchB': lambda: birch('BirchB', 2, 10.0),
    'Boulder': lambda: boulder('Boulder', 4, 1.6), 'BoulderBig': lambda: boulder('BoulderBig', 9, 2.6),
    'RuinHouseA': lambda: ruin_house('RuinHouseA', 11, 9.6, 6.6, 4.4), 'RuinHouseB': lambda: ruin_house('RuinHouseB', 23, 7.0, 5.6, 3.8),
    'Izba': lambda: izba('Izba', 1, 7.0, 5.2), 'IzbaB': lambda: izba('IzbaB', 2, 5.8, 4.8),
    'IzbaC': lambda: izba('IzbaC', 3, 7.4, 5.4, trim='green', porch=True, well=True),
    'IzbaD': lambda: izba('IzbaD', 4, 6.4, 5.0, trim='white', roof='wood', lean_to=True),
    'IzbaE': lambda: izba('IzbaE', 5, 7.6, 5.6, trim='blue', porch=True, lean_to=True, two_chimneys=True),
    'IzbaF': lambda: izba('IzbaF', 6, 5.6, 4.6, trim='green', roof='wood', well=True),
    'RuinHouseC': lambda: ruin_house('RuinHouseC', 31, 8.6, 6.2, 4.0), 'RuinHouseD': lambda: ruin_house('RuinHouseD', 47, 10.4, 6.0, 4.6),
    'RuinHouseE': lambda: ruin_house('RuinHouseE', 59, 6.6, 6.6, 3.6),
    'Haystack': lambda: haystack('Haystack'), 'Windmill': lambda: windmill('Windmill'), 'Church': lambda: church('Church'),
    'Embankment': lambda: embankment('Embankment'), 'Hedgehog': lambda: hedgehog('Hedgehog'), 'WireFence': lambda: wire('WireFence'),
    'Pole': lambda: pole('Pole'),
}

if __name__ == '__main__':
    names = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else list(BUILD)
    for n in names:
        BUILD[n]()
