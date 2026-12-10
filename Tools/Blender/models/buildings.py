"""WW2 Eastern Front buildings for YellowFront, in metres, modelled inside their logical footprints
(HQ 14x14, Barracks 10x10, Motor Pool 12x14, Depot 8x8). Ground is y = 0, the entrance faces +z (towards the enemy).
Run: blender -b --python Tools/Blender/models/buildings.py [-- SovietHQ GermanDepot ...]   (no names = all eight)"""
import math
import os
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


# ======================================================================================= BARRACKS

def soviet_barracks():
    p = setup(True)
    pad(p, 9.8, 9.8)
    cz = -0.8
    walls(p, 0, cz, 8.6, 4.8, 3.0, 'log', y=0.3, plinth=False, cornice=False)
    p.box('stone', (8.8, 0.3, 5.0), (0, 0.0, cz), bevel=0.0)  # foundation
    for sx in (-1, 1):  # projecting log ends at the corners
        for sz in (-1, 1):
            for k in range(7):
                p.box('log', (0.55, 0.3, 0.55), (sx * 4.3, 0.45 + k * 0.42, cz + sz * 2.4), bevel=0.02)
    windows(p, '+z', 0, 1.7, cz + 2.4, 4, 2.0, 0.8, 1.0)
    windows(p, '-z', 0, 1.7, cz - 2.4, 4, 2.0, 0.8, 1.0)
    windows(p, '+x', 4.3, 1.7, cz, 2, 2.0, 0.8, 1.0)
    for x in (-3.0, -1.0, 1.0, 3.0):  # carved shutters
        for s in (-1, 1):
            p.box('paint', (0.28, 1.0, 0.05), (x + s * 0.64, 1.65, cz + 2.45), bevel=0.0)
    gable_roof(p, 0, 3.3, cz, 8.6, 4.8, 1.9, mat='tin', along='x', over=0.55)
    p.box('accent', (9.8, 0.16, 0.5), (0, 5.2, cz), bevel=0.0)  # painted ridge cap
    p.box('brick', (0.8, 2.6, 0.8), (-2.6, 4.2, cz - 0.6), bevel=0.0)  # stove chimney
    p.box('trim', (1.0, 0.1, 1.0), (-2.6, 6.45, cz - 0.6), bevel=0.0)
    door(p, 0.0, cz + 2.4, 1.1, 2.1, y=0.45, canopy=False)
    p.box('plank', (2.8, 0.15, 1.6), (0, 0.3, cz + 3.3), bevel=0.0)  # porch deck
    p.box('plank', (2.8, 0.12, 1.8), (0, 3.0, cz + 3.3), bevel=0.0)  # porch roof
    for s in (-1, 1):
        p.cyl('log', 0.09, 2.7, (s * 1.3, 1.5, cz + 4.05), seg=8)
    flag(p, 3.6, 3.6, 6.2, 1.8, 1.0)
    sandbag_nest(p, -3.5, 3.6)
    for k in range(3):  # woodpile
        for j in range(3 - k):
            p.cyl('wood', 0.14, 1.4, (3.1 + j * 0.3 + k * 0.15, 0.4 + k * 0.26, cz - 3.4), axis='x', seg=7)
    p.box('plank', (1.6, 0.6, 0.4), (-3.2, 0.0, cz - 3.5), bevel=0.0)  # bench
    fence(p, 9.4, 9.4, front=False, h=1.1, y=0.1)
    lamp_post(p, 2.6, 4.4, 2.6, y=0.1)
    export([p], 'SovietBarracks', 'Buildings', texture=1536)


def german_barracks():
    p = setup(False)
    pad(p, 9.8, 9.8)
    cz = -0.8
    walls(p, 0, cz, 8.8, 5.0, 3.3, 'brick', y=0.1, plinth=True, cornice=True)
    windows(p, '+z', 0, 1.6, cz + 2.5, 4, 2.0, 0.9, 1.2)
    windows(p, '-z', 0, 1.6, cz - 2.5, 4, 2.0, 0.9, 1.2)
    windows(p, '+x', 4.4, 1.6, cz, 2, 2.0, 0.9, 1.2)
    windows(p, '-x', -4.4, 1.6, cz, 2, 2.0, 0.9, 1.2)
    gable_roof(p, 0, 3.4, cz, 8.8, 5.0, 2.0, mat='roof', along='x', over=0.5)
    p.box('accent', (9.8, 0.16, 0.5), (0, 5.48, cz), bevel=0.0)
    for x in (-2.8, 0.0, 2.8):  # dormers
        p.box('wall', (1.3, 1.2, 0.9), (x, 3.7, cz + 1.4), bevel=0.02)
        p.box('glass', (0.8, 0.7, 0.04), (x, 3.9, cz + 1.88), bevel=0.0)
        gable_roof(p, x, 4.9, cz + 1.4, 1.3, 0.9, 0.55, mat='roof', along='z', over=0.12)
    for x in (-3.0, 3.0):
        p.box('brick', (0.7, 2.2, 0.7), (x, 4.5, cz - 1.0), bevel=0.0)
    door(p, 0, cz + 2.5, 1.2, 2.2, y=0.1, canopy=True)
    p.box('wall', (3.0, 3.0, 1.6), (0, 0.1, cz + 3.3), bevel=0.02)  # covered entrance vestibule
    p.box('dark', (1.2, 2.2, 0.1), (0, 0.1, cz + 4.12), bevel=0.0)
    gable_roof(p, 0, 3.1, cz + 3.3, 3.0, 1.6, 1.0, mat='roof', along='z', over=0.2)
    flag(p, 3.8, 3.8, 6.4, 1.8, 1.0)
    sandbag_nest(p, -3.6, 3.7)
    for x in (3.6, 4.2):
        crate(p, x, -4.0, 0.7, y=0.1)
    fence(p, 9.4, 9.4, front=False, h=1.1, y=0.1)
    lamp_post(p, -2.4, 4.6, 2.8, y=0.1)
    lamp_post(p, 2.4, 4.6, 2.8, y=0.1)
    export([p], 'GermanBarracks', 'Buildings', texture=1536)


# ======================================================================================= MOTOR POOL

def soviet_motorpool():
    p = setup(True)
    pad(p, 11.8, 13.8)
    cz = -1.0
    walls(p, 0, cz, 9.6, 10.4, 4.8, 'brick', y=0.1, plinth=True, cornice=True)
    for x in (-3.1, 0.0, 3.1):  # three vehicle bays
        p.box('dark', (2.7, 3.6, 0.2), (x, 0.1, cz + 5.1), bevel=0.0)
        p.box('trim', (3.0, 0.3, 0.3), (x, 3.7, cz + 5.12), bevel=0.0)
        for s in (-1, 1):
            p.box('trim', (0.25, 3.7, 0.3), (x + s * 1.45, 0.1, cz + 5.12), bevel=0.0)
        for k in range(12):  # sliding timber doors, half open
            p.box('plank', (0.22, 3.4, 0.08), (x + 1.4 - k * 0.0 - (0.2 * (k % 12)) * 0.0 - 0.1, 0.15, cz + 5.3), bevel=0.0) if False else None
        p.box('plank', (1.3, 3.4, 0.1), (x - 0.7 if x < 0 else x + 0.7, 0.15, cz + 5.32), bevel=0.0)
    windows(p, '+x', 4.8, 2.6, cz, 3, 3.0, 1.2, 1.2)
    windows(p, '-x', -4.8, 2.6, cz, 3, 3.0, 1.2, 1.2)
    gable_roof(p, 0, 4.9, cz, 9.6, 10.4, 2.4, mat='tin', along='z', over=0.5)
    p.box('accent', (0.5, 0.16, 10.8), (0, 7.3, cz), bevel=0.0)  # painted ridge
    for z in (-3.0, 0.5):  # roof skylights
        p.box('glass', (1.4, 0.1, 1.6), (-2.6, 5.75, z), bevel=0.0)
        p.box('glass', (1.4, 0.1, 1.6), (2.6, 5.75, z), bevel=0.0)
    # lean-to workshop on the side
    p.box('plank', (2.6, 3.0, 5.0), (-5.0, 0.1, -3.4), bevel=0.02)
    with p.rot((-5.0, 3.1, -3.4), roll=-10):
        p.box('tin', (3.2, 0.12, 5.6), (-5.1, 3.1, -3.4), bevel=0.0)
    # yard: fuel pump, drums, tyres, hoist, parked cart
    p.box('paint', (0.5, 1.6, 0.5), (4.9, 0.1, 5.2), bevel=0.04)
    p.box('glass', (0.35, 0.3, 0.06), (4.9, 1.1, 5.47), bevel=0.0)
    for i in range(3):
        for j in range(2):
            drum(p, 4.6 + j * 0.65, 3.4 - i * 0.7, y=0.1, mat='paint', r=0.3, h=0.9)
    for k in range(4):
        p.cyl('tyre', 0.42, 0.28, (-5.2, 0.24 + k * 0.28, 3.4), seg=14)
    for s in (-1, 1):  # A-frame hoist
        p.tube('metal', [(s * 1.2 - 3.0, 0.1, 5.6), (-3.0, 3.6, 5.6)], 0.09, seg=6)
    p.tube('metal', [(-3.0, 3.6, 5.6), (-3.0, 3.0, 5.6)], 0.03, seg=4)
    p.box('metal', (2.6, 0.12, 0.12), (-3.0, 3.55, 5.6), bevel=0.0)
    flag(p, 5.4, 6.0, 7.0, 1.8, 1.0)
    sandbag_nest(p, -5.0, 6.2)
    crate(p, 3.0, 6.3, 0.9, y=0.1)
    crate(p, 3.9, 6.5, 0.8, y=0.1)
    fence(p, 11.4, 13.4, front=False, h=1.1, y=0.1)
    lamp_post(p, 0, 6.4, 3.0, y=0.1)
    export([p], 'SovietMotorPool', 'Buildings', texture=1536)


def german_motorpool():
    p = setup(False)
    pad(p, 11.8, 13.8)
    cz = -1.0
    walls(p, 0, cz, 9.8, 10.6, 5.0, 'brick', y=0.1, plinth=True, cornice=True)
    p.box('wall', (9.9, 0.7, 10.7), (0, 4.4, cz), bevel=0.0)  # rendered upper band
    p.box('dark', (6.6, 4.0, 0.2), (0, 0.1, cz + 5.35), bevel=0.0)  # one big roll-up door
    p.box('trim', (7.0, 0.3, 0.3), (0, 4.1, cz + 5.36), bevel=0.0)
    for i in range(12):
        p.box('metal', (6.4, 0.22, 0.06), (0, 0.4 + i * 0.28, cz + 5.45), bevel=0.0)
    for s in (-1, 1):
        p.box('trim', (0.3, 4.1, 0.3), (s * 3.4, 0.1, cz + 5.36), bevel=0.0)
    windows(p, '+x', 4.9, 2.7, cz, 3, 3.0, 1.3, 1.4)
    windows(p, '-x', -4.9, 2.7, cz, 3, 3.0, 1.3, 1.4)
    windows(p, '+z', -4.1, 2.7, cz + 5.3, 1, 1.0, 1.0, 1.4)
    windows(p, '+z', 4.1, 2.7, cz + 5.3, 1, 1.0, 1.0, 1.4)
    # sawtooth roof with glazed north lights
    for i in range(3):
        z0 = cz - 3.4 + i * 3.4
        p.prism('roof', [(z0, 5.0), (z0 + 3.4, 5.0), (z0 + 3.4, 6.7)], 10.2, bevel=0.0)
        p.box('glass', (9.6, 1.5, 0.06), (0, 5.05, z0 + 3.38), bevel=0.0)
    p.box('wall', (10.4, 0.5, 0.3), (0, 5.0, cz + 5.3), bevel=0.0)
    # gantry crane in the yard
    for s in (-1, 1):
        p.tube('metal', [(s * 4.8, 0.1, 5.9), (s * 4.8, 4.8, 5.9)], 0.11, seg=6)
        p.tube('metal', [(s * 4.8, 4.8, 5.9), (s * 4.8, 4.8, 3.4)], 0.09, seg=6) if False else None
    p.box('metal', (10.0, 0.3, 0.3), (0, 4.7, 5.9), bevel=0.0)
    p.box('metal', (0.5, 0.3, 0.4), (1.0, 4.3, 5.9), bevel=0.0)
    p.tube('dark', [(1.0, 4.3, 5.9), (1.0, 2.3, 5.9)], 0.02, seg=4)
    p.tube('metal', [(1.0, 2.3, 5.9), (1.25, 2.1, 5.9), (1.25, 1.9, 5.9), (0.75, 1.9, 5.9), (0.75, 2.1, 5.9)], 0.03, seg=5)
    for i in range(4):
        p.box('wall', (0.5, 0.3, 0.3), (-3.6, 4.55 - i * 0.0, 5.9), bevel=0.0) if False else None
    # yard clutter
    for i in range(3):
        for j in range(2):
            drum(p, 4.7 + j * 0.65, 2.0 - i * 0.7, y=0.1, mat='paint', r=0.3, h=0.9)
    for k in range(5):
        p.cyl('tyre', 0.42, 0.28, (-5.2, 0.24 + k * 0.28, 3.0), seg=14)
    p.box('metal', (0.5, 0.5, 2.0), (-4.6, 0.1, 1.0), bevel=0.0)  # engine on a stand
    p.box('paint', (1.4, 0.6, 1.0), (-4.7, 0.9, 1.0), bevel=0.04)
    flag(p, 5.4, 6.2, 7.2, 1.8, 1.0)
    p.box('accent', (3.0, 0.4, 0.06), (0, 4.5, cz + 5.55), bevel=0.0)
    sandbag_nest(p, -5.0, 6.3)
    fence(p, 11.4, 13.4, front=False, h=1.1, y=0.1)
    lamp_post(p, -3.6, 6.4, 3.2, y=0.1)
    lamp_post(p, 3.6, 6.4, 3.2, y=0.1)
    export([p], 'GermanMotorPool', 'Buildings', texture=1536)


# ======================================================================================= DEPOT

def stack(p, x, z, nx, nz, rows, s=0.8, yaw=0.0, mat='crate', mark=True):
    for r in range(rows):
        for i in range(nx):
            for j in range(nz):
                cx, cz = x + (i - (nx - 1) / 2) * (s + 0.04), z + (j - (nz - 1) / 2) * (s + 0.04)
                with p.rot((x, 0, z), yaw=yaw):
                    p.box(mat, (s, s * 0.8, s), (cx, 0.1 + r * s * 0.8, cz), bevel=0.02)
                    p.box('dark', (s * 1.02, 0.05, s * 1.02), (cx, 0.1 + r * s * 0.8 + s * 0.38, cz), bevel=0.0)
    if mark:
        with p.rot((x, 0, z), yaw=yaw):
            p.box('accent', (0.4, 0.014, 0.3), (x, 0.1 + rows * s * 0.8 + 0.001, z), bevel=0.0)


def soviet_depot():
    p = setup(True)
    pad(p, 7.8, 7.8)
    # camouflage net on poles over the stacks
    for x, z in ((-3.2, -3.0), (3.2, -3.0), (-3.2, 1.0), (3.2, 1.0)):
        p.tube('wood', [(x, 0.1, z), (x, 3.0, z)], 0.07, seg=6)
    p.hexa('canvas', [(-3.4, 2.7, -3.2), (3.4, 2.7, -3.2), (3.4, 2.9, 1.2), (-3.4, 2.9, 1.2)], [(-3.4, 2.78, -3.2), (3.4, 2.78, -3.2), (3.4, 2.98, 1.2), (-3.4, 2.98, 1.2)])
    for i in range(6):
        p.tube('canvas', [(-3.4 + i * 1.36, 2.7, -3.2), (-3.4 + i * 1.36, 2.55, -3.2), (-3.2 + i * 1.36, 2.4, -3.2)], 0.04, seg=4)
    stack(p, -2.0, -2.0, 3, 2, 3, 0.8, 0)
    stack(p, 1.6, -2.2, 2, 3, 2, 0.8, 8)
    stack(p, -2.4, 0.2, 2, 1, 2, 0.8, -6)
    for i in range(3):  # fuel drums
        for j in range(3):
            drum(p, 1.0 + j * 0.7, 0.0 - i * 0.0 + 0.0, y=0.1, mat='paint', r=0.3, h=0.9) if i == 0 else None
    for i in range(4):
        for j in range(2):
            drum(p, 2.5 + j * 0.7, 0.4 + i * 0.7, y=0.1, mat='paint', r=0.3, h=0.9)
    # tent and tarp pile
    gable_roof(p, -2.2, 0.1, 3.0, 2.6, 2.0, 1.2, mat='canvas', along='x', over=0.1)
    p.extrude if False else None
    p.hexa('accent', [(0.2, 0.1, 2.2), (1.8, 0.1, 2.2), (1.7, 0.9, 3.0), (0.3, 0.9, 3.0)], [(0.2, 0.18, 2.2), (1.8, 0.18, 2.2), (1.7, 0.98, 3.0), (0.3, 0.98, 3.0)])
    sandbags(p, [(-3.6, 3.5), (3.6, 3.5)], rows=3, y=0.1)
    flag(p, 3.4, 3.2, 5.2, 1.6, 0.9)
    lamp_post(p, -3.4, 3.4, 2.6, y=0.1)
    fence(p, 7.6, 7.6, front=False, h=1.1, y=0.1)
    export([p], 'SovietDepot', 'Buildings', texture=1536)


def german_depot():
    p = setup(False)
    pad(p, 7.8, 7.8)
    # corrugated Nissen-style hut
    n = 12
    arch = lambda w, h: [(w * math.cos(math.pi * i / n), h * math.sin(math.pi * i / n)) for i in range(n + 1)]
    p.skin('tin', [(-3.4, [(x, 0.1 + y) for x, y in arch(2.0, 2.0)]), (-3.35, [(x, 0.1 + y) for x, y in arch(2.0, 2.0)]),
                   (0.6, [(x, 0.1 + y) for x, y in arch(2.0, 2.0)])], bevel=0.0)
    p.skin('tin', [(0.6, [(x, 0.1 + y) for x, y in arch(2.0, 2.0)]), (0.62, [(x, 0.1 + y) for x, y in arch(1.98, 1.98)])], bevel=0.0)
    p.box('dark', (1.4, 1.6, 0.1), (0, 0.1, 0.64), bevel=0.0)  # doorway
    p.box('plank', (1.7, 0.1, 0.8), (0, 0.1, 1.0), bevel=0.0)
    for i in range(7):
        p.box('trim', (4.2, 0.07, 0.07), (0, 0.1 + 0.0, -3.0 + i * 0.6), bevel=0.0) if False else None
    for z in (-2.6, -1.4, -0.2):
        p.tube('metal', [(2.05 * math.cos(math.pi * j / 10), 0.1 + 2.07 * math.sin(math.pi * j / 10), z) for j in range(11)], 0.03, seg=4)
    p.box('accent', (0.6, 0.016, 3.6), (0, 2.18, -1.4), bevel=0.0)  # roof stripe
    # outside stacks: ammunition and jerrycans, pallets
    stack(p, 2.4, 1.6, 2, 2, 3, 0.7, 6, mat='crate')
    stack(p, -2.3, 2.6, 3, 1, 2, 0.7, -4, mat='crate')
    for i in range(3):
        for j in range(4):
            p.box('rust', (0.26, 0.4, 0.14), (2.8 - i * 0.3, 0.1, -1.2 + j * 0.22), bevel=0.03) if False else None
    for i in range(4):
        for j in range(3):
            drum(p, 2.5 + j * 0.62, -1.6 + i * 0.62, y=0.1, mat='paint', r=0.28, h=0.85)
    for i in range(3):  # jerrycans
        for j in range(5):
            p.box('paint', (0.34, 0.5, 0.18), (-2.6 + j * 0.37, 0.1, 3.3 - i * 0.0 - 0.0), bevel=0.03) if i == 0 else None
    p.hexa('canvas', [(2.3, 0.1, -3.4), (3.6, 0.1, -3.4), (3.5, 0.8, -2.6), (2.4, 0.8, -2.6)], [(2.3, 0.18, -3.4), (3.6, 0.18, -3.4), (3.5, 0.88, -2.6), (2.4, 0.88, -2.6)])
    sandbags(p, [(-3.6, 3.6), (3.6, 3.6)], rows=3, y=0.1)
    flag(p, -3.4, 3.2, 5.2, 1.6, 0.9, side=-1)
    lamp_post(p, 3.4, 3.4, 2.8, y=0.1)
    fence(p, 7.6, 7.6, front=False, h=1.1, y=0.1)
    export([p], 'GermanDepot', 'Buildings', texture=1536)


BUILD = {
    'SovietHQ': soviet_hq, 'GermanHQ': german_hq, 'SovietBarracks': soviet_barracks, 'GermanBarracks': german_barracks,
    'SovietMotorPool': soviet_motorpool, 'GermanMotorPool': german_motorpool, 'SovietDepot': soviet_depot, 'GermanDepot': german_depot,
}

if __name__ == '__main__':
    names = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else list(BUILD)
    for n in names:
        BUILD[n]()
