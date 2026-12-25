"""Field airstrips, footprint 24 x 20 m: rolled earth hardstand, hangar, control hut with windsock, fuel and bomb dumps, team flag.
German: timber-and-corrugated hangar. Soviet: earth-banked shelter under a log roof. Run: blender -b --python Tools/Blender/models/airfield.py"""
import math
import os
import random
import sys

sys.path.append(os.path.join(os.path.dirname(__file__), '..'))
sys.path.append(os.path.dirname(__file__))
import lib  # noqa: E402
from lib import Part, export  # noqa: E402
from vkit import start  # noqa: E402

GROUND = 0.12


def build(c):
    start(c, mud=0.0, ao=1.2)
    german = c == 'german'
    lib.PAINT.update({
        'earth': (0x6e5a3e, 'noise', None), 'strip': (0x8a7a58, 'noise', None), 'grass': (0x5c6132, 'noise', None),
        'iron': (0x6f766f if german else 0x5b5d44, 'slats', (0.3, 0.3)), 'canvas': (0x7a7456 if german else 0x6c6b4a, 'noise', None),
        'log': (0x5f4329, 'slats', (0.2, 0.2)), 'white': (0xd6d2c4, 'noise', None), 'sandbag': (0x93835c, 'noise', None),
        'fuel': (0x454c33 if not german else 0x55595a, 'noise', None),
    })
    b = Part('body')
    rr = random.Random(7 if german else 11)
    # ground: earth pad, a pale rolled strip across the front, hardstand marks
    b.box('earth', (24, GROUND + 1.2, 20), (0, -1.2, 0), bevel=0.0)
    b.box('strip', (23, 0.02, 6.4), (0, GROUND, 6.2), bevel=0.0)
    b.box('strip', (7.5, 0.025, 9.0), (4.6, GROUND, -0.2), bevel=0.0)
    for i in range(9):
        b.box('white', (1.1, 0.02, 0.16), (-10 + i * 2.5, GROUND + 0.02, 6.2), bevel=0.0)
    for _ in range(70):
        x, z = rr.uniform(-11.5, 11.5), rr.uniform(-9.5, 9.5)
        if abs(z - 6.2) < 3.5 or (abs(x - 4.6) < 4 and -4.5 < z < 4):
            continue
        b.box('grass', (rr.uniform(0.2, 0.9), rr.uniform(0.03, 0.14), rr.uniform(0.2, 0.9)), (x, GROUND, z), bevel=0.0)
    # hangar: an arched shelter open to the front
    HX, HZ, W, H, D = -5.6, -4.2, 5.2, 4.6, 8.4
    n = 12
    arch = [(HX + W * math.cos(math.pi * i / n), GROUND + H * math.sin(math.pi * i / n)) for i in range(n + 1)]
    for i in range(n):
        (x0, y0), (x1, y1) = arch[i], arch[i + 1]
        mat = 'iron' if german else ('grass' if 2 <= i <= 9 else 'earth')
        b.hexa(mat, [(x0, y0, HZ - D / 2), (x1, y1, HZ - D / 2), (x1, y1, HZ + D / 2), (x0, y0, HZ + D / 2)],
               [(x0 * 0.0 + x0, y0 + 0.18, HZ - D / 2), (x1, y1 + 0.18, HZ - D / 2), (x1, y1 + 0.18, HZ + D / 2), (x0, y0 + 0.18, HZ + D / 2)])
    for z in (HZ - D / 2, HZ, HZ + D / 2 - 0.05):   # ribs
        b.tube('metal' if german else 'log', [(x, y + 0.1, z) for x, y in arch], 0.14, seg=6)
    for i in range(n):   # back wall
        (x0, y0), (x1, y1) = arch[i], arch[i + 1]
        b.hexa('canvas' if german else 'log', [(x0, GROUND, HZ - D / 2), (x1, GROUND, HZ - D / 2), (x1, GROUND, HZ - D / 2 + 0.12), (x0, GROUND, HZ - D / 2 + 0.12)],
               [(x0, max(y0, GROUND + 0.05), HZ - D / 2), (x1, max(y1, GROUND + 0.05), HZ - D / 2), (x1, max(y1, GROUND + 0.05), HZ - D / 2 + 0.12), (x0, max(y0, GROUND + 0.05), HZ - D / 2 + 0.12)])
    b.box('accent', (3.2, 0.9, 0.08), (HX, GROUND + H + 0.05, HZ + D / 2), bevel=0.02)   # team panel over the mouth
    with b.rot((HX, GROUND + H + 0.25, HZ - 1.2), yaw=0):
        b.box('accent', (3.6, 0.06, 2.2), (HX, GROUND + H + 0.2, HZ - 1.2), bevel=0.0)
    for x in (-1.4, 1.4):   # work benches and crates inside
        b.box('timber', (1.4, 0.8, 0.7), (HX + x * 2.2, GROUND, HZ - 2.8), bevel=0.04)
    # control hut with observation deck
    CX, CZ = 8.6, -6.6
    b.box('log' if not german else 'timber', (4.2, 3.0, 3.6), (CX, GROUND, CZ), bevel=0.06)
    for x in (-1.1, 1.1):
        b.box('glass', (0.9, 0.9, 0.06), (CX + x, 1.5, CZ + 1.82), bevel=0.0)
    b.box('dark', (0.9, 1.9, 0.08), (CX, GROUND, CZ + 1.82), bevel=0.0)
    b.box('timber', (4.8, 0.2, 4.2), (CX, 3.12, CZ), bevel=0.03)
    for x in (-2.3, 2.3):
        for z in (-2.0, 2.0):
            b.box('timber', (0.14, 1.0, 0.14), (CX + x, 3.3, CZ + z), bevel=0.0)
    for z in (-2.0, 2.0):
        b.box('timber', (4.7, 0.1, 0.1), (CX, 4.25, CZ + z), bevel=0.0)
    for x in (-2.3, 2.3):
        b.box('timber', (0.1, 0.1, 4.1), (CX + x, 4.25, CZ), bevel=0.0)
    b.tube('metal', [(CX - 1.6, 3.3, CZ - 1.2), (CX - 1.6, 7.0, CZ - 1.2)], 0.05, seg=6)   # radio mast
    # flag
    b.tube('metal', [(10.9, GROUND, 1.6), (10.9, 7.4, 1.6)], 0.09, seg=8)
    b.box('accent', (2.6, 1.6, 0.08), (9.55, 5.7, 1.6), bevel=0.0)
    # windsock
    b.tube('metal', [(-11.0, GROUND, 2.2), (-11.0, 4.6, 2.2)], 0.06, seg=6)
    for k in range(4):
        b.cyl('accent' if k % 2 == 0 else 'white', 0.36 - k * 0.07, 0.5, (-10.7 + k * 0.5, 4.45 - k * 0.07, 2.2), axis='x', seg=10)
    # fuel drums, bomb rack, sandbags
    for i in range(14):
        x, z = 9.4 + (i % 4) * 0.62, -2.4 - (i // 4) * 0.66
        b.cyl('fuel', 0.29, 0.86, (x, GROUND + 0.43, z), seg=10, bevel=0.03)
        b.cyl('metal', 0.3, 0.05, (x, GROUND + 0.62, z), seg=10)
    for i in range(5):
        b.cyl('warhead', 0.2, 1.1, (0.6 + i * 0.5, GROUND + 0.3, -8.2), axis='z', seg=10, bevel=0.07)
        b.box('fuel', (0.34, 0.34, 0.2), (0.6 + i * 0.5, GROUND + 0.1, -8.85), bevel=0.0)
    b.box('timber', (3.0, 0.1, 1.2), (1.6, GROUND, -8.2), bevel=0.0)
    for row in range(3):
        for i in range(8 - row % 2):
            b.box('sandbag', (0.66, 0.24, 0.42), (-0.6 + i * 0.7 + row % 2 * 0.35, GROUND + row * 0.23, -9.5), bevel=0.09)
    if not german:
        for s in (-1, 1):   # earth banked against the shelter
            b.hexa('earth', [(HX + s * (W + 1.2), GROUND, HZ - D / 2), (HX + s * (W - 0.1), GROUND, HZ - D / 2), (HX + s * (W - 0.1), GROUND, HZ + D / 2), (HX + s * (W + 1.2), GROUND, HZ + D / 2)],
                   [(HX + s * (W + 0.05), 1.6, HZ - D / 2), (HX + s * (W - 0.3), 1.8, HZ - D / 2), (HX + s * (W - 0.3), 1.8, HZ + D / 2), (HX + s * (W + 0.05), 1.6, HZ + D / 2)])
    uid = 'GermanAirfield' if german else 'SovietAirfield'
    export([b], uid, 'Buildings', texture=2048)


for side in ('german', 'soviet'):
    build(side)
