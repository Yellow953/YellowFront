"""Airfields, footprint 56 x 36 m: runway, taxiway, four parking spots, four hangar bays, control tower, windsock,
fuel and bomb dumps, team flag. German: timber-and-corrugated hangars. Soviet: earth-banked shelters on log ribs.

Written in GAME coordinates, to the numbers in Scripts/Buildings/Airfield.cs (change both together): x along the runway
(planes take off towards +x), z towards the front. Unity mirrors imported models in x, so build() mirrors every piece.
Run: blender -b --python Tools/Blender/models/airfield.py [-- GermanAirfield|SovietAirfield]"""
import math
import os
import random
import sys

from mathutils import Matrix

sys.path.append(os.path.join(os.path.dirname(__file__), '..'))
sys.path.append(os.path.dirname(__file__))
import lib  # noqa: E402
from lib import Part, export  # noqa: E402
from vkit import start  # noqa: E402

GROUND = 0.12
RUNWAY_Z, RUNWAY_W, TAXI_Z, TAXI_W, SLOT_Z = 10.0, 9.0, 1.0, 3.0, -6.0
SLOT_X = (-15.0, -4.0, 7.0, 18.0)
HZ, HD, HW, HH = -14.2, 6.4, 4.5, 3.5   # hangar bays: centre z, depth, half width, height


def surfaces(b, rr):
    b.box('earth', (56, GROUND + 2.0, 36), (0, -2.0, 0), bevel=0.0)
    # runway, taxiway and hardstands, each a hair higher than the pad
    b.box('strip', (54, 0.02, RUNWAY_W), (0, GROUND, RUNWAY_Z), bevel=0.0)
    b.box('taxi', (49, 0.016, TAXI_W), (-0.5, GROUND, TAXI_Z), bevel=0.0)
    for x in (-24.0, 22.0):
        b.box('taxi', (3.0, 0.014, RUNWAY_Z - TAXI_Z), (x, GROUND, (RUNWAY_Z + TAXI_Z) / 2), bevel=0.0)
    for x in SLOT_X:
        b.box('taxi', (9.4, 0.018, 9.8), (x, GROUND, SLOT_Z + 0.3), bevel=0.0)
        b.box('white', (0.16, 0.012, 4.0), (x, GROUND + 0.018, SLOT_Z + 2.0), bevel=0.0)   # parking T
        b.box('white', (2.4, 0.012, 0.16), (x, GROUND + 0.018, SLOT_Z), bevel=0.0)
    top = GROUND + 0.02
    for i in range(9):   # centre line
        b.box('white', (2.4, 0.012, 0.3), (-17.6 + i * 4.4, top, RUNWAY_Z), bevel=0.0)
    for s in (-1, 1):
        for k in range(6):   # threshold bars
            z = RUNWAY_Z + (k - 2.5) * 1.25 + (0.2 if k > 2 else -0.2)
            b.box('white', (3.4, 0.012, 0.6), (s * 24.2, top, z), bevel=0.0)
        b.box('white', (0.4, 0.012, RUNWAY_W - 0.6), (s * 21.6, top, RUNWAY_Z), bevel=0.0)
        b.box('white', (53.6, 0.012, 0.16), (0, top, RUNWAY_Z + s * (RUNWAY_W / 2 - 0.2)), bevel=0.0)
    for i in range(14):   # low edge markers
        x = -26.0 + i * 4.0
        for z in (RUNWAY_Z - RUNWAY_W / 2 - 0.3, RUNWAY_Z + RUNWAY_W / 2 + 0.3):
            if z < RUNWAY_Z and min(abs(x + 24), abs(x - 22)) < 2.0:
                continue
            b.box('white', (0.35, 0.12, 0.35), (x, GROUND, z), bevel=0.0)
    for _ in range(90):   # ruts and tyre marks
        x, z = rr.uniform(-22, 22), RUNWAY_Z + rr.choice((-1.4, 1.4)) + rr.uniform(-0.5, 0.5)
        if abs(z - RUNWAY_Z) > 0.4:
            b.box('rut', (rr.uniform(0.8, 3.0), 0.006 + rr.uniform(0, 0.002), rr.uniform(0.1, 0.22)), (x, top, z), bevel=0.0)
    # grass outside the paved ground
    tufts = 0
    while tufts < 520:
        x, z = rr.uniform(-27.4, 27.4), rr.uniform(-17.4, 17.4)
        w, d = rr.uniform(0.15, 0.75), rr.uniform(0.1, 0.5)
        if (RUNWAY_Z - 5.4 < z < RUNWAY_Z + 5.4) or (TAXI_Z - 2.2 < z < TAXI_Z + 2.2) or (-11.6 < z < 0 and -20.6 < x < 23.4) \
                or (z < -10.4 and -20.8 < x < 23.6) \
                or (TAXI_Z < z < RUNWAY_Z and min(abs(x + 24), abs(x - 22)) < 2.4):
            continue
        with b.rot((x, GROUND, z), yaw=rr.uniform(0, 180)):
            b.box('grass' if rr.random() < 0.7 else 'grass2', (w, rr.uniform(0.02, 0.13), d), (x, GROUND, z), bevel=0.0)
        tufts += 1


def hangar(b, hx, german):
    n = 10
    back, front = HZ - HD / 2, HZ + HD / 2
    arch = [(hx + HW * math.cos(math.pi * i / n), GROUND + HH * math.sin(math.pi * i / n)) for i in range(n + 1)]
    for i in range(n):
        (x0, y0), (x1, y1) = arch[i], arch[i + 1]
        mat = 'iron' if german else ('grass' if 2 <= i <= 7 else 'bank')
        b.hexa(mat, [(x0, y0, back), (x1, y1, back), (x1, y1, front), (x0, y0, front)],
               [(x0, y0 + 0.16, back), (x1, y1 + 0.16, back), (x1, y1 + 0.16, front), (x0, y0 + 0.16, front)])
    for z in (back, HZ, front - 0.06):   # ribs
        b.tube('metal' if german else 'log', [(x, y + 0.08, z) for x, y in arch], 0.13 if german else 0.19, seg=6)
    for i in range(n):   # back wall
        (x0, y0), (x1, y1) = arch[i], arch[i + 1]
        lo, z0, z1 = GROUND, back, back + 0.14
        b.hexa('canvas' if german else 'log', [(x0, lo, z0), (x1, lo, z0), (x1, lo, z1), (x0, lo, z1)],
               [(x0, max(y0, lo + 0.05), z0), (x1, max(y1, lo + 0.05), z0), (x1, max(y1, lo + 0.05), z1), (x0, max(y0, lo + 0.05), z1)])
    b.box('dark', (7.4, 0.02, HD - 0.4), (hx, GROUND, HZ), bevel=0.0)
    # team panel on the roof and a board over the mouth
    b.box('accent', (2.6, 0.07, 2.4), (hx, GROUND + HH + 0.14, HZ + 0.4), bevel=0.0)
    b.box('accent', (2.4, 0.55, 0.1), (hx, GROUND + HH - 0.4, front + 0.05), bevel=0.02)
    # bench, crates, spare drums inside
    b.box('timber', (2.2, 0.8, 0.7), (hx - 1.7, GROUND, back + 0.7), bevel=0.04)
    for k, (w, h) in enumerate(((0.9, 0.6), (0.7, 0.45), (0.6, 0.8))):
        b.box('timber', (w, h, 0.7), (hx + 0.7 + k * 0.85, GROUND, back + 0.7), bevel=0.05)
    if not german:
        for s in (-1, 1):   # earth banked against the shelter
            o, i, t = hx + s * (HW + 0.95), hx + s * (HW - 0.15), hx + s * (HW + 0.1)
            b.hexa('bank', [(o, GROUND, back), (i, GROUND, back), (i, GROUND, front), (o, GROUND, front)],
                   [(t, 1.35, back), (hx + s * (HW - 0.3), 1.55, back), (hx + s * (HW - 0.3), 1.55, front), (t, 1.35, front)])
    else:
        for s in (-1, 1):
            for z in (back + 0.2, HZ, front - 0.2):
                b.box('timber', (0.24, 1.1, 0.24), (hx + s * (HW + 0.05), GROUND, z), bevel=0.0)


def bags(b, x0, z0, x1, z1, rows):
    ln = math.hypot(x1 - x0, z1 - z0)
    ux, uz = (x1 - x0) / ln, (z1 - z0) / ln
    yaw = math.degrees(math.atan2(-uz, ux))
    n = int(ln / 0.72)
    for row in range(rows):
        for i in range(n - row % 2):
            d = 0.36 + i * 0.72 + (row % 2) * 0.36
            x, y, z = x0 + ux * d, GROUND + row * 0.22, z0 + uz * d
            with b.rot((x, y, z), yaw=yaw):
                b.box('sandbag', (0.68, 0.25, 0.46), (x, y, z), bevel=0.09)


def tower(b, german):
    cx, cz = -24.3, -14.6
    wood = 'timber' if german else 'log'
    if german:   # timber stilts with cross braces and a glazed cab
        for sx in (-1, 1):
            for sz in (-1, 1):
                b.tube('log', [(cx + sx * 1.8, GROUND, cz + sz * 1.8), (cx + sx * 1.45, 3.9, cz + sz * 1.45)], 0.16, seg=6)
            b.tube('log', [(cx + sx * 1.78, 0.3, cz - 1.75), (cx + sx * 1.5, 3.7, cz + 1.5)], 0.08, seg=5)
            b.tube('log', [(cx + sx * 1.78, 0.3, cz + 1.75), (cx + sx * 1.5, 3.7, cz - 1.5)], 0.08, seg=5)
        base, h = 3.9, 2.1
    else:        # log blockhouse with the lookout on top
        b.box('log', (4.0, 3.0, 4.0), (cx, GROUND, cz), bevel=0.06)
        b.box('dark', (0.9, 1.9, 0.08), (cx, GROUND, cz + 2.01), bevel=0.0)
        for x in (-1.25, 1.25):
            b.box('glass', (0.7, 0.7, 0.06), (cx + x, 1.5, cz + 2.01), bevel=0.0)
        base, h = 3.1, 2.0
    b.box('timber', (4.4, 0.22, 4.4), (cx, base, cz), bevel=0.03)
    b.box(wood, (3.0, 0.9, 3.0), (cx, base + 0.22, cz), bevel=0.04)
    b.box('glass', (2.9, h - 0.9, 2.9), (cx, base + 1.12, cz), bevel=0.0)
    for sx in (-1, 0, 1):
        for sz in (-1, 0, 1):
            if sx or sz:
                b.box(wood, (0.14, h - 0.9, 0.14), (cx + sx * 1.45, base + 1.12, cz + sz * 1.45), bevel=0.0)
    b.box('iron' if german else 'grass', (3.8, 0.24, 3.8), (cx, base + h + 0.2, cz), bevel=0.08)
    b.box('accent', (2.4, 0.08, 2.4), (cx, base + h + 0.44, cz), bevel=0.0)
    for s in (-1, 1):   # railing
        b.box('timber', (4.4, 0.09, 0.09), (cx, base + 1.15, cz + s * 2.14), bevel=0.0)
        b.box('timber', (0.09, 0.09, 4.4), (cx + s * 2.14, base + 1.15, cz), bevel=0.0)
        for t in (-1, 0, 1):
            b.box('timber', (0.1, 0.95, 0.1), (cx + t * 2.14, base + 0.22, cz + s * 2.14), bevel=0.0)
            b.box('timber', (0.1, 0.95, 0.1), (cx + s * 2.14, base + 0.22, cz + t * 2.14), bevel=0.0)
    b.tube('metal', [(cx - 1.2, base + h + 0.4, cz - 1.2), (cx - 1.2, base + h + 3.2, cz - 1.2)], 0.05, seg=6)   # radio mast


def yard(b, german, rr):
    # team flag
    fx, fz, top = -26.7, -9.4, 9.0
    b.tube('metal', [(fx, GROUND, fz), (fx, top, fz)], 0.12, seg=8)
    b.cyl('brass', 0.2, 0.22, (fx, top + 0.08, fz), seg=8)
    for i in range(8):
        x0, x1 = fx + 0.1 + i * 0.55, fx + 0.1 + (i + 1) * 0.55
        z0, z1 = fz + 0.2 * math.sin(i * 1.2), fz + 0.2 * math.sin((i + 1) * 1.2)
        y0, y1 = top - 2.8 - 0.05 * i, top - 2.8 - 0.05 * (i + 1)
        b.hexa('accent', [(x0, y0, z0 - 0.04), (x1, y1, z1 - 0.04), (x1, y1, z1 + 0.04), (x0, y0, z0 + 0.04)],
               [(x0, y0 + 2.7, z0 - 0.04), (x1, y1 + 2.7, z1 - 0.04), (x1, y1 + 2.7, z1 + 0.04), (x0, y0 + 2.7, z0 + 0.04)])
    # windsock in the front strip, beyond the take-off end
    wx, wz = -26.8, 16.4
    b.tube('metal', [(wx, GROUND, wz), (wx, 4.6, wz)], 0.09, seg=6)
    for k in range(5):
        b.cyl('accent' if k % 2 == 0 else 'white', 0.46 - k * 0.07, 0.55, (wx + 0.35 + k * 0.55, 4.45 - k * 0.09, wz), axis='x', seg=10)
    # ground crew tent and crates in the left yard
    tx, tz = -23.9, -5.2
    b.skin('canvas', [(tz - 1.9, [(tx - 1.7, GROUND), (tx + 1.7, GROUND), (tx, 2.2)]), (tz + 1.9, [(tx - 1.7, GROUND), (tx + 1.7, GROUND), (tx, 2.2)])])
    b.hexa('dark', [(tx - 0.6, GROUND, tz + 1.9), (tx + 0.6, GROUND, tz + 1.9), (tx + 0.6, GROUND, tz + 1.93), (tx - 0.6, GROUND, tz + 1.93)],
           [(tx - 0.08, 1.7, tz + 1.9), (tx + 0.08, 1.7, tz + 1.9), (tx + 0.08, 1.7, tz + 1.93), (tx - 0.08, 1.7, tz + 1.93)])
    for i in range(7):
        x, z = -22.7 + rr.uniform(-0.3, 0.3) - (i % 2) * 0.8, -9.3 + i * 0.3
        b.box('timber', (0.75, rr.uniform(0.4, 0.8), 0.6), (-25.6 + i * 0.85, GROUND, -1.9 + rr.uniform(-0.2, 0.2)), bevel=0.05)
    # fuel dump, back right corner
    for i in range(24):
        x, z = 23.9 + (i % 4) * 0.82, -16.8 + (i // 4) * 0.86
        b.cyl('fuel', 0.36, 1.05, (x, GROUND + 0.52, z), seg=10, bevel=0.03)
        for y in (0.3, 0.8):
            b.cyl('metal', 0.375, 0.05, (x, GROUND + y, z), seg=10)
    for i in range(6):
        b.cyl('fuel', 0.36, 1.05, (24.3 + i % 3 * 0.82, GROUND + 1.57, -16.4 + i // 3 * 0.86), seg=10, bevel=0.03)
    bags(b, 23.2, -11.1, 27.6, -11.1, 4)
    bags(b, 23.2, -17.6, 23.2, -11.3, 4)
    # bomb dump, right
    for row in range(2):
        for i in range(6 - row):
            x = 23.9 + i * 0.6 + row * 0.3
            y = GROUND + 0.38 + row * 0.46
            b.cyl('warhead', 0.27, 1.5, (x, y, -6.0), axis='z', seg=10, bevel=0.1)
            b.cyl('brass', 0.275, 0.1, (x, y, -5.6), axis='z', seg=10)
            b.box('fuel', (0.46, 0.04, 0.36), (x, y - 0.02, -6.85), bevel=0.0)
            b.box('fuel', (0.04, 0.46, 0.36), (x, y - 0.23, -6.85), bevel=0.0)
    for z in (-6.5, -5.5):
        b.box('timber', (4.2, 0.12, 0.24), (25.4, GROUND, z), bevel=0.0)
    bags(b, 23.3, -8.3, 27.6, -8.3, 3)
    bags(b, 23.3, -3.4, 27.6, -3.4, 3)
    # blast walls between the parking spots
    for x in (-9.5, 1.5, 12.5):
        if german:
            bags(b, x, -10.6, x, -3.6, 3)
        else:
            b.hexa('bank', [(x - 0.65, GROUND, -10.8), (x + 0.65, GROUND, -10.8), (x + 0.65, GROUND, -3.4), (x - 0.65, GROUND, -3.4)],
                   [(x - 0.2, 0.85, -10.4), (x + 0.2, 0.85, -10.4), (x + 0.2, 0.85, -3.8), (x - 0.2, 0.85, -3.8)])


def build(uid):
    german = uid.startswith('German')
    start('german' if german else 'soviet', mud=0.0, ao=1.2)
    lib.PAINT.update({
        'earth': (0x6e5c3c, 'noise', None), 'bank': (0x6e5a3e, 'noise', None),
        'strip': (0xa39474 if german else 0x9c8760, 'noise', None), 'taxi': (0x8d7d5e if german else 0x86704c, 'noise', None),
        'rut': (0x76674b, 'noise', None), 'grass': (0x5c6132, 'noise', None), 'grass2': (0x6f6b35, 'noise', None),
        'iron': (0x767d76, 'slats', (0.3, 0.3)), 'canvas': (0x7a7456 if german else 0x6c6b4a, 'noise', None),
        'log': (0x5f4329, 'slats', (0.2, 0.2)), 'white': (0xdcd8ca, 'noise', None), 'sandbag': (0x9a8a62, 'noise', None),
        'fuel': (0x55595a if german else 0x454c33, 'noise', None),
    })
    b = Part('body')
    rr = random.Random(7 if german else 11)
    surfaces(b, rr)
    for x in SLOT_X:
        hangar(b, x, german)
    tower(b, german)
    yard(b, german, rr)
    flip = Matrix.Scale(-1, 4, (1, 0, 0))
    for ob in b.pieces:
        ob.data.transform(flip)
        ob.data.flip_normals()
    export([b], uid, 'Buildings', texture=2048)


if __name__ == '__main__':
    for name in (sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else ('GermanAirfield', 'SovietAirfield')):
        build(name)
