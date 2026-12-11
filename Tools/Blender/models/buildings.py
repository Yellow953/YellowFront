"""WW2 Eastern Front buildings for YellowFront, in metres, modelled inside their logical footprints
(HQ 14x14, Barracks 10x10, Motor Pool 12x14, Depot 8x8). Ground is y = 0, the entrance faces +z (towards the enemy).
Run: blender -b --python Tools/Blender/models/buildings.py [-- SovietHQ GermanDepot ...]   (no names = all eight)"""
import math
import os
import random
import sys

sys.path.append(os.path.join(os.path.dirname(__file__), '..'))
import lib  # noqa: E402
from lib import Part, export, reset  # noqa: E402
from parts import (walls, windows, door, gable_roof, hip_roof, fence, sandbags, crate, drum, lamp_post, lattice, flat_roof)  # noqa: E402


def setup(soviet):
    reset()
    lib.AO_DISTANCE = 0.9
    lib.PAINT.update({
        'wall': (0xb8ad8e if soviet else 0xa59f8f, 'noise', None),
        'brick': (0x8c4b37, 'panel', (0.52, 0.15)),
        'stone': (0x8b867b, 'panel', (0.8, 0.45)),
        'roof': (0x4d4640 if soviet else 0x3f3d3c, 'panel', (0.55, 0.38)),
        'tin': (0x6b675e, 'slats', (0.16, 0.16)),
        'log': (0x7a5632, 'slats', (0.2, 0.2)),
        'plank': (0x6b5535, 'slats', (0.14, 0.14)),
        'trim': (0xd2ccb8, 'noise', None), 'concrete': (0x8a877e, 'noise', None),
        'dark': (0x1d1d1c, 'noise', None), 'glass': (0x2c3c46, 'noise', None), 'metal': (0x55524b, 'noise', None),
        'wood': (0x6e4e2c, 'noise', None), 'sand': (0x9a8b66, 'noise', None), 'canvas': (0x6f704c, 'noise', None),
        'crate': (0x6c5a38, 'slats', (0.1, 0.1)), 'yard': (0x5f5a4a, 'noise', None), 'amber': (0xb77a1c, 'noise', None),
        'tyre': (0x1b1a19, 'noise', None), 'paint': (0x4a5632 if soviet else 0x59605d, 'noise', None),
        'lamp': (0xb5b5a0, 'noise', None), 'white': (0xd8d3c2, 'noise', None), 'rust': (0x6a3f26, 'noise', None),
    })
    return Part('body')


def pad(p, w, d):
    p.box('yard', (w, 0.12, d), (0, 0.0, 0), bevel=0.0)


def flag(p, x, z, h, w=2.0, hh=1.2, side=1):
    p.tube('metal', [(x, 0, z), (x, h, z)], 0.07, seg=6)
    p.cyl('metal', 0.1, 0.12, (x, h, z), seg=8)
    p.box('accent', (0.05, hh, w), (x, h - hh - 0.15, z + side * w / 2), bevel=0.0)


def sandbag_nest(p, x, z, yaw=0):
    with p.rot((x, 0, z), yaw=yaw):
        sandbags(p, [(x - 1.1, z - 0.6), (x - 1.1, z + 0.6), (x + 1.1, z + 0.6), (x + 1.1, z - 0.6)], rows=3)
        p.cyl('metal', 0.03, 0.9, (x, 1.0, z + 0.3), axis='z', seg=6)
        p.box('dark', (0.18, 0.16, 0.3), (x, 0.82, z + 0.05), bevel=0.0)


def windows_all(p, w, d, cx, cz, h0, rows, gap, ww=0.9, wh=1.3, nx=None, nz=None):
    for y in rows:
        windows(p, '+z', cx, y, cz + d / 2, nx or int(w // gap), gap, ww, wh)
        windows(p, '-z', cx, y, cz - d / 2, nx or int(w // gap), gap, ww, wh)
        windows(p, '+x', cx + w / 2, y, cz, nz or int(d // gap), gap, ww, wh)
        windows(p, '-x', cx - w / 2, y, cz, nz or int(d // gap), gap, ww, wh)


# ======================================================================================= HQ

def soviet_hq():
    p = setup(True)
    pad(p, 13.8, 13.8)
    cz = -1.2
    walls(p, 0, cz, 10.4, 8.0, 7.0, 'wall', y=0.1)
    p.box('stone', (10.5, 1.0, 8.1), (0, 0.1, cz), bevel=0.0)  # rusticated base
    windows_all(p, 10.4, 8.0, 0, cz, 0, (1.7, 3.6, 5.5), 2.0, nx=5, nz=4)
    # portico with columns and pediment
    for i in range(5):
        p.box('stone', (7.6 - i * 0.5, 0.18, 2.4 - i * 0.2), (0, 0.1 + i * 0.18, 4.0 + i * 0.1 - 0.0), bevel=0.0) if False else None
    for i in range(3):
        p.box('stone', (7.4 - i * 0.4, 0.2, 2.6 - i * 0.3), (0, 0.1 + i * 0.2, 4.1 + 0.15 * (2 - i)), bevel=0.0)
    for x in (-2.7, -0.9, 0.9, 2.7):
        p.cyl('trim', 0.4, 5.0, (x, 3.1, 4.6), seg=12)
        p.cyl('stone', 0.5, 0.25, (x, 0.75, 4.6), seg=12)
        p.cyl('stone', 0.5, 0.25, (x, 5.7, 4.6), seg=12)
    p.box('trim', (7.8, 0.6, 2.6), (0, 5.7, 4.0), bevel=0.02)
    gable_roof(p, 0, 6.3, 4.0, 7.8, 2.6, 1.3, mat='wall', along='z', over=0.1)
    p.box('accent', (3.2, 0.5, 0.06), (0, 5.78, 5.32), bevel=0.0)  # banner band on the entablature
    door(p, 0, 2.8, 1.8, 2.8, y=0.5, canopy=False)
    p.box('dark', (1.8, 2.8, 0.1), (0, 0.5, 2.86), bevel=0.0)
    # roof: hip of sheet iron with a small observation tower
    hip_roof(p, 0, 7.0, cz, 10.4, 8.0, 1.5, top=0.5, mat='tin', over=0.5)
    walls(p, 0, cz, 3.2, 3.0, 1.9, 'wall', y=8.3, plinth=False)
    windows(p, '+z', 0, 8.7, cz + 1.5, 2, 1.4, 0.6, 0.9)
    hip_roof(p, 0, 10.2, cz, 3.2, 3.0, 0.9, top=0.2, mat='tin', over=0.3)
    flag(p, 0, cz, 12.6, 2.4, 1.4)
    p.box('accent', (3.0, 0.45, 0.06), (0, 7.6, cz + 4.06), bevel=0.0)  # red banner across the facade
    # chimneys, radio mast, phone line
    for x in (-3.5, 3.5):
        p.box('brick', (0.8, 2.2, 0.8), (x, 7.6, cz - 2.0), bevel=0.0)
        p.box('trim', (1.0, 0.12, 1.0), (x, 9.8, cz - 2.0), bevel=0.0)
    lattice(p, -5.9, -5.2, 0.1, 13.0, 0.5, 0.1, levels=6)
    for dx, dz in ((3, 3), (-3, 3), (0, -3)):
        p.tube('metal', [(-5.9, 11.5, -5.2), (-5.9 + dx * 0.25, 0.1, -5.2 + dz * 0.25)], 0.012, seg=3)
    # sandbag MG nests, crates, barrels, lamp posts, fence
    sandbag_nest(p, -5.4, 5.6)
    sandbag_nest(p, 5.4, 5.6)
    for x, z in ((6.0, -2.0), (6.4, -3.0), (6.0, -3.8)):
        crate(p, x, z, 0.8, y=0.1)
    drum(p, -6.2, -1.0, y=0.1, mat='paint', r=0.3, h=0.9)
    drum(p, -6.2, -0.2, y=0.1, mat='paint', r=0.3, h=0.9)
    lamp_post(p, -2.4, 6.1, 3.0, y=0.1)
    lamp_post(p, 2.4, 6.1, 3.0, y=0.1)
    fence(p, 13.4, 13.4, front=False, h=1.2, y=0.1)
    export([p], 'SovietHQ', 'Buildings', texture=2048)


def german_hq():
    p = setup(False)
    pad(p, 13.8, 13.8)
    cz = -1.0
    walls(p, 0, cz, 10.6, 8.2, 6.2, 'wall', y=0.1)
    p.box('stone', (10.7, 1.1, 8.3), (0, 0.1, cz), bevel=0.0)
    for sx in (-1, 1):  # stone quoins on the corners
        for sz in (-1, 1):
            for k in range(6):
                p.box('stone', (0.7 if k % 2 else 0.5, 0.5, 0.7 if k % 2 == 0 else 0.5), (sx * 5.25, 0.8 + k * 0.95, cz + sz * 4.05), bevel=0.0)
    windows_all(p, 10.6, 8.2, 0, cz, 0, (1.9, 4.2), 2.2, 1.0, 1.5, nx=4, nz=3)
    for y in (1.9, 4.2):  # shutters
        for x in (-3.3, -1.1, 1.1, 3.3):
            for s in (-1, 1):
                p.box('paint', (0.45, 1.5, 0.06), (x + s * 0.72, y - 0.05, cz + 4.18), bevel=0.0)
    # central entrance block with balcony
    walls(p, 0, 3.4, 3.8, 1.8, 4.0, 'wall', y=0.1, plinth=False)
    p.box('dark', (1.5, 2.6, 0.1), (0, 0.5, 4.32), bevel=0.0)
    p.box('trim', (1.8, 0.12, 0.2), (0, 3.2, 4.34), bevel=0.0)
    for x in (-1.1, 1.1):
        p.cyl('stone', 0.2, 2.9, (x, 1.55, 4.45), seg=8)
    p.box('trim', (4.4, 0.25, 2.6), (0, 4.1, 3.6), bevel=0.0)  # balcony slab
    for i in range(9):
        p.box('metal', (0.05, 0.9, 0.05), (-2.0 + i * 0.5, 4.35, 4.85), bevel=0.0)
    p.box('metal', (4.4, 0.06, 0.06), (0, 5.25, 4.85), bevel=0.0)
    windows(p, '+z', 0, 4.6, 4.32, 1, 1.0, 1.0, 1.6)
    # steep slate roof with dormers
    hip_roof(p, 0, 6.3, cz, 10.6, 8.2, 3.4, top=0.3, mat='roof', over=0.6)
    for x in (-3.4, 0.0, 3.4):
        p.box('wall', (1.2, 1.3, 0.8), (x, 6.6, cz + 3.1), bevel=0.02)
        p.box('glass', (0.7, 0.8, 0.04), (x, 6.8, cz + 3.52), bevel=0.0)
        gable_roof(p, x, 7.9, cz + 3.1, 1.2, 0.8, 0.6, mat='roof', along='z', over=0.12)
    for x in (-3.2, 3.2):
        p.box('brick', (0.9, 2.6, 0.9), (x, 7.8, cz - 1.5), bevel=0.0)
        p.box('trim', (1.1, 0.12, 1.1), (x, 10.3, cz - 1.5), bevel=0.0)
    flag(p, 0, 4.6, 8.0, 2.4, 1.4)
    p.box('accent', (3.4, 0.5, 0.06), (0, 5.55, 4.82), bevel=0.0)  # banner over the balcony
    # radio tower, aerial wires, sandbag nests, fence, vehicle clutter
    lattice(p, 5.6, -5.4, 0.1, 12.0, 0.55, 0.1, levels=6)
    p.tube('metal', [(5.6, 11.6, -5.4), (0, 9.6, cz), (-5.6, 7.0, -5.4)], 0.012, seg=3)
    sandbag_nest(p, -5.4, 5.7)
    sandbag_nest(p, 5.4, 5.7)
    for x, z in ((-6.2, -1.5), (-6.2, -0.6)):
        drum(p, x, z, y=0.1, mat='paint', r=0.3, h=0.9)
    for x, z in ((6.3, -2.4), (6.3, -3.3)):
        crate(p, x, z, 0.8, y=0.1)
    lamp_post(p, -3.0, 6.0, 3.2, y=0.1)
    lamp_post(p, 3.0, 6.0, 3.2, y=0.1)
    fence(p, 13.4, 13.4, front=False, h=1.1, y=0.1)
    export([p], 'GermanHQ', 'Buildings', texture=2048)


# ======================================================================================= FIELD CAMPS
# Barracks, motor pools and depots are front-line camps: trodden earth, canvas, timber, sandbags and camouflage nets.

def camp_setup(soviet):
    p = setup(soviet)
    lib.PAINT.update({
        'mud': (0x5a4c38, 'camo', ((0x63543d, 0x4d4231, 0x68603f), 0.9, False)),
        'canvas': (0x7d7249 if soviet else 0x6d6c56, 'camo', ((0x877c52 if soviet else 0x76755f, 0x6f6541 if soviet else 0x62624e, 0x7d7249 if soviet else 0x6d6c56), 1.4, False)),
        'planks': (0x6a5439, 'slats', (0.17, 0.17)), 'tarpaper': (0x3b3a35, 'panel', (1.1, 0.8)),
        'scrim1': (0x4c5730, 'noise', None), 'scrim2': (0x66663a, 'noise', None), 'scrim3': (0x58462e, 'noise', None),
        'sand': (0x8f825f, 'noise', None), 'ammo': (0x4d5236, 'slats', (0.09, 0.09)), 'crate': (0x7a6440, 'slats', (0.1, 0.1)),
    })
    return p


def earth(p, w, d, seed):
    """A ragged patch of churned ground the camp stands on."""
    r = random.Random(seed)
    n = 22
    low, high = [], []
    for i in range(n):
        a = i * math.tau / n
        c, s_ = math.cos(a), math.sin(a)
        k = min(w / 2 / max(abs(c), 1e-3), d / 2 / max(abs(s_), 1e-3)) * r.uniform(0.9, 1.02)
        low.append((c * k, s_ * k))
        high.append((c * k * 0.86, s_ * k * 0.86))
    p.loft('mud', low, 0.0, high, 0.09, bevel=0.0)


def tent(p, x, z, w, d, h, yaw=0, mat='canvas', wall=0.55, mark=False):
    """Ridge tent with low side walls, a sagging ridge, an open door flap at the front and guy ropes."""
    with p.rot((x, 0, z), yaw=yaw):
        hw = w / 2
        sections = []
        for i in range(5):
            t = i / 4
            sag = 0.12 * math.sin(math.pi * t) if 0 < i < 4 else 0.0
            zz = z - d / 2 + d * t
            sections.append((zz, [(x - hw, 0.05), (x - hw * 0.94, wall), (x, h - sag), (x + hw * 0.94, wall), (x + hw, 0.05)]))
        p.skin(mat, sections)
        front = z + d / 2 + 0.01
        p.skin('dark', [(front, [(x - w * 0.17, 0.05), (x, h * 0.78), (x + w * 0.17, 0.05)]),
                        (front + 0.02, [(x - w * 0.17, 0.05), (x, h * 0.78), (x + w * 0.17, 0.05)])])
        p.hexa(mat, [(x + w * 0.17, 0.05, front), (x + w * 0.34, 0.05, front + 0.35), (x + 0.04, h * 0.78, front + 0.04), (x, h * 0.8, front)],
               [(x + w * 0.19, 0.05, front), (x + w * 0.36, 0.05, front + 0.35), (x + 0.06, h * 0.78, front + 0.04), (x + 0.02, h * 0.8, front)])
        p.tube('wood', [(x, h - 0.02, z - d / 2 - 0.12), (x, h - 0.02, z + d / 2 + 0.12)], 0.05, seg=5)
        for zz in (z - d / 2, z, z + d / 2):
            for s_ in (-1, 1):
                p.tube('dark', [(x + s_ * hw * 0.94, wall, zz), (x + s_ * (hw + 0.55), 0.06, zz)], 0.012, seg=3)
                p.box('wood', (0.07, 0.16, 0.07), (x + s_ * (hw + 0.55), 0.0, zz), bevel=0.0)
        if mark:
            slope = math.degrees(math.atan2(h - wall, hw * 0.94))
            at = (x - hw * 0.47, (h + wall) / 2 + 0.03, z)
            with p.rot(at, roll=-slope):
                p.box('accent', (0.65, 0.04, 0.9), (at[0], at[1], at[2]), bevel=0.0)


def hut(p, x, z, w, d, h, yaw=0, wall='planks', roof='tarpaper', rise=1.2):
    with p.rot((x, 0, z), yaw=yaw):
        p.box(wall, (w, h, d), (x, 0.08, z), bevel=0.03)
        for sx in (-1, 1):
            for sz in (-1, 1):
                p.box('wood', (0.2, h + 0.1, 0.2), (x + sx * w / 2, 0.08, z + sz * d / 2), bevel=0.02)
        windows(p, '+z', x - w * 0.18, h * 0.55, z + d / 2, 2, w * 0.2, 0.6, 0.6)
        windows(p, '+z', x + w * 0.33, h * 0.55, z + d / 2, 1, 1.0, 0.6, 0.6)
        windows(p, '+x', x + w / 2, h * 0.55, z, 2, d * 0.4, 0.6, 0.6)
        door(p, x + w * 0.14, z + d / 2, 0.9, 1.8, y=0.08, canopy=False)
        gable_roof(p, x, h + 0.08, z, w, d, rise, mat=roof, along='x', over=0.4)
        for i in range(int(w / 1.1)):  # battens holding the tar paper down
            bx = x - w / 2 + 0.55 + i * 1.1
            for sz in (-1, 1):
                p.tube('wood', [(bx, h + 0.15, z + sz * (d / 2 + 0.35)), (bx, h + rise + 0.2, z)], 0.035, seg=3)


def camo_net(p, x, z, w, d, h, seed, posts=True):
    """A drooping net on poles, hung with scraps of dyed cloth."""
    r = random.Random(seed)

    def droop(u, v):
        return h - 0.45 * math.sin(math.pi * u) * math.sin(math.pi * v) - 0.9 * max(0.0, abs(u - 0.5) * 2 - 0.82) * 2

    for i in range(7):
        for j in range(2):
            t = i / 6
            if j == 0:
                p.tube('dark', [(x - w / 2 + w * t, droop(t, k / 6), z - d / 2 + d * k / 6) for k in range(7)], 0.012, seg=3)
            else:
                p.tube('dark', [(x - w / 2 + w * k / 6, droop(k / 6, t), z - d / 2 + d * t) for k in range(7)], 0.012, seg=3)
    for _ in range(int(w * d * 8)):
        u, v = r.random(), r.random()
        cx, cy, cz = x - w / 2 + w * u, droop(u, v) + r.uniform(-0.02, 0.07), z - d / 2 + d * v
        a, ra, rb = r.uniform(0, math.pi), r.uniform(0.2, 0.38), r.uniform(0.12, 0.26)
        ca, sa = math.cos(a), math.sin(a)
        pts = [(cx + ca * ra, cy, cz + sa * ra), (cx - sa * rb, cy + r.uniform(-0.05, 0.05), cz + ca * rb),
               (cx - ca * ra, cy, cz - sa * ra), (cx + sa * rb, cy + r.uniform(-0.05, 0.05), cz - ca * rb)]
        mat = r.choice(('scrim1', 'scrim1', 'scrim2', 'scrim3'))
        p.hexa(mat, pts, [(px, py + 0.025, pz) for px, py, pz in pts])
    if posts:
        for sx in (-1, 0, 1):
            for sz in (-1, 1):
                p.tube('wood', [(x + sx * w * 0.46, 0.05, z + sz * d * 0.46), (x + sx * w * 0.46, h, z + sz * d * 0.46)], 0.07, seg=6)


def tower(p, x, z, h=4.2):
    """Wooden look-out with a railed platform and a plank roof."""
    for sx in (-1, 1):
        for sz in (-1, 1):
            p.tube('wood', [(x + sx * 1.0, 0.05, z + sz * 1.0), (x + sx * 0.7, h, z + sz * 0.7)], 0.09, seg=6)
            p.tube('wood', [(x + sx * 0.75, h, z + sz * 0.75), (x + sx * 0.75, h + 1.7, z + sz * 0.75)], 0.06, seg=5)
        p.tube('wood', [(x + sx * 0.95, 0.4, z - 0.95), (x + sx * 0.8, h - 0.4, z + 0.8)], 0.05, seg=4)
        p.tube('wood', [(x - 0.95, 0.4, z + sx * 0.95), (x + 0.8, h - 0.4, z + sx * 0.8)], 0.05, seg=4)
    p.box('planks', (1.8, 0.14, 1.8), (x, h, z), bevel=0.0)
    for s_ in (-1, 1):
        p.box('planks', (1.8, 0.55, 0.07), (x, h + 0.14, z + s_ * 0.86), bevel=0.0)
        p.box('planks', (0.07, 0.55, 1.8), (x + s_ * 0.86, h + 0.14, z), bevel=0.0)
    hip_roof(p, x, h + 1.7, z, 1.9, 1.9, 0.6, top=0.15, mat='planks', over=0.15)


def ammo_stack(p, x, z, nx, nz, rows, yaw=0, mat='ammo'):
    with p.rot((x, 0, z), yaw=yaw):
        for r_ in range(rows):
            for i in range(nx - (r_ if nx > 2 else 0)):
                for j in range(nz):
                    cx = x + (i - (nx - 1 - (r_ if nx > 2 else 0)) / 2) * 0.86
                    cz = z + (j - (nz - 1) / 2) * 0.46
                    p.box(mat, (0.8, 0.3, 0.4), (cx, 0.09 + r_ * 0.31, cz), bevel=0.025)
                    p.box('dark', (0.06, 0.32, 0.42), (cx - 0.28, 0.085 + r_ * 0.31, cz), bevel=0.0)
                    p.box('dark', (0.06, 0.32, 0.42), (cx + 0.28, 0.085 + r_ * 0.31, cz), bevel=0.0)


def jerrycans(p, x, z, n, rows=1, yaw=0):
    with p.rot((x, 0, z), yaw=yaw):
        for j in range(rows):
            for i in range(n):
                cx, cz = x + (i - (n - 1) / 2) * 0.24, z + j * 0.4
                p.box('paint', (0.19, 0.46, 0.34), (cx, 0.09, cz), bevel=0.045)
                p.box('dark', (0.06, 0.07, 0.2), (cx, 0.55, cz), bevel=0.0)


def tarp_pile(p, x, z, rx, rz, h, seed, mat='canvas'):
    r = random.Random(seed)
    n = 12
    rings = []
    for k, (y, s_) in enumerate(((0.07, 1.0), (h * 0.55, 0.86), (h * 0.9, 0.55), (h, 0.15))):
        rings.append([(x + math.cos(i * math.tau / n) * rx * s_ * r.uniform(0.85, 1.12), y,
                       z + math.sin(i * math.tau / n) * rz * s_ * r.uniform(0.85, 1.12)) for i in range(n)])
    for a, b in zip(rings, rings[1:]):
        p.loft(mat, [(px, pz) for px, _, pz in a], a[0][1], [(px, pz) for px, _, pz in b], b[0][1], bevel=0.0)
    for s_ in (-0.4, 0.4):  # lashing ropes
        p.tube('dark', [(x + s_ * rx, 0.1, z - rz), (x + s_ * rx, h * 0.96, z), (x + s_ * rx, 0.1, z + rz)], 0.02, seg=4)


def woodpile(p, x, z, n=5, length=1.5, yaw=0):
    with p.rot((x, 0, z), yaw=yaw):
        for k in range(3):
            for j in range(n - k):
                p.cyl('wood', 0.13, length, (x, 0.2 + k * 0.23, z + (j - (n - k - 1) / 2) * 0.28), axis='x', seg=7)


def flag_pole(p, x, z, h):
    flag(p, x, z, h, 1.5, 0.9)
    for k in range(7):  # stones round the foot
        a = k * math.tau / 7
        p.box('sand', (0.22, 0.14, 0.22), (x + math.cos(a) * 0.3, 0.07, z + math.sin(a) * 0.3), bevel=0.05)


def wire_posts(p, runs):
    """Barbed wire on wooden stakes."""
    for (x0, z0), (x1, z1) in runs:
        ln = math.dist((x0, z0), (x1, z1))
        n = max(1, round(ln / 1.7))
        for i in range(n + 1):
            x, z = x0 + (x1 - x0) * i / n, z0 + (z1 - z0) * i / n
            p.tube('wood', [(x, 0.0, z), (x + 0.04, 1.0, z - 0.03)], 0.055, seg=5)
        for i in range(n):
            ax, az = x0 + (x1 - x0) * i / n, z0 + (z1 - z0) * i / n
            bx, bz = x0 + (x1 - x0) * (i + 1) / n, z0 + (z1 - z0) * (i + 1) / n
            for y in (0.45, 0.85):
                p.tube('metal', [(ax, y, az), ((ax + bx) / 2, y - 0.09, (az + bz) / 2), (bx, y, bz)], 0.013, seg=3)
            p.tube('metal', [(ax, 0.85, az), (bx, 0.4, bz)], 0.01, seg=3)


# ---------------------------------------------------------------- barracks (10 x 10)

def soviet_barracks():
    p = camp_setup(True)
    earth(p, 10.0, 10.0, 3)
    # log blockhouse dug in, with an earth-covered roof
    hut(p, -0.4, -2.2, 6.6, 3.6, 2.2, wall='log', roof='planks', rise=1.1)
    for sx in (-1, 1):
        for k in range(5):
            p.cyl('log', 0.17, 0.55, (-0.4 + sx * 3.4, 0.3 + k * 0.42, -0.45), axis='z', seg=7)
    p.box('brick', (0.55, 1.5, 0.55), (-2.4, 2.7, -2.6), bevel=0.02)  # stove pipe
    p.box('accent', (1.1, 0.06, 0.75), (1.4, 3.05, -1.55), bevel=0.0)
    tent(p, 3.0, 2.0, 2.7, 3.6, 2.2, yaw=-6, mark=True)
    sandbag_nest(p, -3.4, 3.2, yaw=-20)
    woodpile(p, -3.9, 0.4, 5, 1.2)
    ammo_stack(p, 0.2, 1.0, 2, 2, 2, yaw=12)
    for dx, dz in ((-0.9, 2.6), (0.1, 3.0)):
        drum(p, dx, dz, y=0.09, mat='rust', r=0.28, h=0.8)
    flag_pole(p, -0.6, 4.2, 5.6)
    wire_posts(p, [((-4.8, -4.8), (4.8, -4.8)), ((-4.8, -4.8), (-4.8, 1.8)), ((4.8, -4.8), (4.8, -0.8))])
    export([p], 'SovietBarracks', 'Buildings', texture=2048)


def german_barracks():
    p = camp_setup(False)
    earth(p, 10.0, 10.0, 5)
    hut(p, -1.2, -2.6, 6.4, 3.4, 2.4, rise=1.15)
    p.box('metal', (0.2, 1.3, 0.2), (-3.4, 3.1, -2.9), bevel=0.0)  # stove pipe
    p.box('metal', (0.32, 0.08, 0.32), (-3.4, 4.4, -2.9), bevel=0.0)
    tower(p, 3.6, -3.4)
    tent(p, -2.9, 1.9, 2.6, 3.4, 2.1, yaw=8, mark=True)
    tent(p, 2.9, 1.4, 2.6, 3.4, 2.1, yaw=-8)
    sandbags(p, [(-1.3, 4.5), (1.3, 4.5)], rows=4, y=0.09)
    sandbags(p, [(2.6, 4.6), (4.6, 4.1), (4.7, 3.0)], rows=3, y=0.09)
    ammo_stack(p, 0.1, 0.5, 3, 1, 2, yaw=-8)
    jerrycans(p, 0.4, 2.3, 5, yaw=14)
    flag_pole(p, 0.2, 3.5, 5.6)
    wire_posts(p, [((-4.8, -4.8), (2.0, -4.8)), ((-4.8, -4.8), (-4.8, 2.6)), ((4.8, -1.6), (4.8, 1.8))])
    export([p], 'GermanBarracks', 'Buildings', texture=2048)


# ---------------------------------------------------------------- motor pool (12 x 14)

def workshop_yard(p, soviet):
    """Shared clutter: gantry hoist with an engine hanging from it, drums, spare wheels, track links, work bench."""
    for s_ in (-1, 1):
        for dz in (-0.7, 0.7):
            p.tube('wood' if soviet else 'metal', [(-2.8 + s_ * 1.4, 0.05, 4.6 + dz), (-2.8 + s_ * 1.4, 3.3, 4.6)], 0.1, seg=6)
    p.box('wood' if soviet else 'metal', (3.1, 0.2, 0.2), (-2.8, 3.3, 4.6), bevel=0.02)
    p.tube('dark', [(-2.8, 3.3, 4.6), (-2.8, 1.7, 4.6)], 0.025, seg=4)
    p.box('rust', (0.9, 0.6, 0.65), (-2.8, 1.05, 4.6), bevel=0.1)
    for i in range(4):
        p.cyl('metal', 0.09, 0.22, (-3.1 + i * 0.2, 1.74, 4.6), seg=7)
    for i in range(3):
        for j in range(2):
            drum(p, 4.3 + j * 0.7, 2.8 + i * 0.7, y=0.09, mat='paint' if i else 'rust', r=0.31, h=0.9)
    for k in range(4):
        p.cyl('tyre', 0.45, 0.26, (-5.0, 0.22 + k * 0.26, 2.2), seg=14)
        p.cyl('metal', 0.2, 0.27, (-5.0, 0.22 + k * 0.26, 2.2), seg=10)
    for i in range(14):  # a length of spare track laid out
        p.box('metal', (0.75, 0.1, 0.2), (3.0 + 0.012 * i * i, 0.09, 4.4 + i * 0.16), bevel=0.02)
    p.box('planks', (1.9, 0.1, 0.8), (0.9, 0.85, 4.9), bevel=0.02)
    for sx in (-0.85, 0.85):
        p.box('wood', (0.1, 0.8, 0.7), (0.9 + sx, 0.09, 4.9), bevel=0.0)
    for dx in (-0.5, 0.1, 0.55):
        p.box('metal', (0.28, 0.16, 0.22), (0.9 + dx, 0.95, 4.9), bevel=0.03)


def soviet_motorpool():
    p = camp_setup(True)
    earth(p, 12.0, 14.0, 7)
    # open timber shed with a plank roof, closed at the back
    for x in (-4.4, -1.5, 1.5, 4.4):
        for z in (-6.0, -1.0):
            p.box('log', (0.35, 3.5, 0.35), (x, 0.09, z), bevel=0.05)
    p.box('log', (9.2, 3.2, 0.3), (0, 0.09, -6.1), bevel=0.02)
    for s_ in (-1, 1):
        p.box('planks', (0.18, 2.4, 3.4), (s_ * 4.5, 0.09, -4.3), bevel=0.02)
    gable_roof(p, 0, 3.55, -3.5, 9.4, 5.8, 1.7, mat='planks', along='x', over=0.55)
    p.box('accent', (1.3, 0.07, 0.8), (-2.4, 4.75, -2.0), bevel=0.0)
    camo_net(p, 2.4, 0.9, 5.6, 4.0, 3.1, 11)
    ammo_stack(p, 3.4, 0.2, 3, 2, 3)
    tarp_pile(p, -2.6, -3.8, 1.3, 1.0, 1.4, 4)
    woodpile(p, -4.9, -0.2, 6, 1.4, yaw=90)
    workshop_yard(p, True)
    flag_pole(p, 5.2, 6.2, 6.4)
    sandbags(p, [(-5.7, 4.4), (-5.7, 6.7), (-3.8, 6.7)], rows=4, y=0.09)
    wire_posts(p, [((-5.8, -6.8), (5.8, -6.8)), ((-5.8, -6.8), (-5.8, 0.8)), ((5.8, -6.8), (5.8, 1.6))])
    export([p], 'SovietMotorPool', 'Buildings', texture=2048)


def german_motorpool():
    p = camp_setup(False)
    earth(p, 12.0, 14.0, 9)
    # corrugated hangar, open at the front
    n = 16
    arch = lambda w, h: [(w * math.cos(math.pi * i / n), 0.09 + h * math.sin(math.pi * i / n)) for i in range(n + 1)]
    for r_in, r_out in ((4.4, 4.55),):
        shell = arch(r_out, 4.0) + list(reversed(arch(r_in, 3.85)))
        p.skin('tin', [(-6.2, shell), (-0.8, shell)], bevel=0.0)
    p.skin('planks', [(-6.2, arch(4.45, 3.9)), (-6.05, arch(4.45, 3.9))])
    for z in (-6.0, -4.3, -2.6, -0.9):
        p.tube('metal', arch_line(4.62, 4.07, z), 0.06, seg=5)
    p.box('dark', (7.4, 0.06, 5.0), (0, 0.1, -3.5), bevel=0.0)  # oiled floor
    p.box('accent', (1.5, 0.07, 1.0), (0, 4.14, -1.6), bevel=0.0)
    tarp_pile(p, -2.7, -4.4, 1.3, 1.1, 1.5, 6)
    ammo_stack(p, 2.8, -4.6, 3, 2, 3, mat='crate')
    camo_net(p, 3.3, 1.2, 4.6, 3.6, 3.0, 21)
    jerrycans(p, 3.2, 1.0, 8, rows=2)
    ammo_stack(p, 3.9, 2.4, 2, 1, 2)
    workshop_yard(p, False)
    flag_pole(p, 5.2, 6.2, 6.4)
    sandbags(p, [(-5.7, 4.4), (-5.7, 6.7), (-3.8, 6.7)], rows=4, y=0.09)
    wire_posts(p, [((-5.8, -6.8), (5.8, -6.8)), ((-5.8, -6.8), (-5.8, 0.8)), ((5.8, -6.8), (5.8, -0.4))])
    export([p], 'GermanMotorPool', 'Buildings', texture=2048)


def arch_line(w, h, z, n=14):
    return [(w * math.cos(math.pi * i / n), 0.09 + h * math.sin(math.pi * i / n), z) for i in range(n + 1)]


# ---------------------------------------------------------------- supply depot (8 x 8)

def soviet_depot():
    p = camp_setup(True)
    earth(p, 8.0, 8.0, 13)
    camo_net(p, -1.2, -1.6, 5.0, 4.0, 2.7, 31)
    ammo_stack(p, -2.2, -2.3, 3, 3, 3)
    ammo_stack(p, 0.0, -1.6, 2, 3, 2, yaw=8, mat='crate')
    tarp_pile(p, -2.0, -0.2, 1.1, 0.8, 1.1, 8)
    for i in range(4):
        for j in range(3):
            drum(p, 1.9 + j * 0.65, -2.9 + i * 0.65, y=0.09, mat='paint' if (i + j) % 4 else 'rust', r=0.29, h=0.85)
    tent(p, -2.1, 2.1, 2.2, 2.6, 1.8, yaw=14, mark=True)
    ammo_stack(p, 1.0, 1.4, 3, 1, 2, yaw=-14)
    for k, (x, z) in enumerate(((2.4, 1.0), (2.9, 1.6), (2.2, 1.8))):  # grain sacks
        tarp_pile(p, x, z, 0.42, 0.34, 0.45 + 0.08 * k, k, mat='sand')
    sandbags(p, [(-1.0, 3.6), (3.6, 3.6), (3.6, 1.6)], rows=3, y=0.09)
    flag_pole(p, 3.0, 2.8, 4.6)
    wire_posts(p, [((-3.8, -3.8), (3.8, -3.8)), ((-3.8, -3.8), (-3.8, 0.4))])
    export([p], 'SovietDepot', 'Buildings', texture=1536)


def german_depot():
    p = camp_setup(False)
    earth(p, 8.0, 8.0, 15)
    n = 12
    arch = lambda w, h: [(-1.7 + w * math.cos(math.pi * i / n), 0.09 + h * math.sin(math.pi * i / n)) for i in range(n + 1)]
    p.skin('tin', [(-3.4, arch(1.7, 1.9)), (0.2, arch(1.7, 1.9))], bevel=0.0)
    p.box('dark', (1.2, 1.4, 0.06), (-1.7, 0.09, 0.23), bevel=0.0)
    for z in (-3.1, -1.9, -0.7):
        p.tube('metal', [(-1.7 + x_, y_, z) for x_, y_ in [(1.76 * math.cos(math.pi * j / 10), 0.09 + 1.96 * math.sin(math.pi * j / 10)) for j in range(11)]], 0.035, seg=4)
    p.box('accent', (0.7, 0.06, 1.2), (-1.7, 1.99, -1.6), bevel=0.0)
    camo_net(p, 1.7, -1.7, 3.8, 3.6, 2.5, 41)
    ammo_stack(p, 1.7, -2.5, 3, 3, 3)
    ammo_stack(p, 1.8, -0.7, 3, 2, 2, yaw=6, mat='crate')
    for i in range(3):
        for j in range(3):
            drum(p, -2.9 + j * 0.65, 1.4 + i * 0.65, y=0.09, mat='paint', r=0.29, h=0.85)
    jerrycans(p, 0.1, 1.6, 7, rows=3, yaw=-8)
    tarp_pile(p, 2.5, 1.6, 0.9, 1.1, 1.1, 18)
    sandbags(p, [(-3.6, 3.6), (1.0, 3.6)], rows=3, y=0.09)
    flag_pole(p, 3.0, 3.1, 4.6)
    wire_posts(p, [((-3.8, -3.8), (3.8, -3.8)), ((3.8, -3.8), (3.8, 0.4))])
    export([p], 'GermanDepot', 'Buildings', texture=1536)


BUILD = {
    'SovietHQ': soviet_hq, 'GermanHQ': german_hq, 'SovietBarracks': soviet_barracks, 'GermanBarracks': german_barracks,
    'SovietMotorPool': soviet_motorpool, 'GermanMotorPool': german_motorpool, 'SovietDepot': soviet_depot, 'GermanDepot': german_depot,
}

if __name__ == '__main__':
    names = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else list(BUILD)
    for n in names:
        BUILD[n]()
