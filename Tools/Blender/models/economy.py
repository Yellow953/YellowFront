"""Base-building models: dozers, houses, processing plants and the supply pile (metres, entrance / front = +z).
Run: blender -b --python Tools/Blender/models/economy.py [-- SovietDozer GermanHouse SupplyPile ...]"""
import math
import os
import random
import sys

sys.path.append(os.path.join(os.path.dirname(__file__), '..'))
sys.path.append(os.path.dirname(__file__))
import lib  # noqa: E402
from lib import Part, export  # noqa: E402
from parts import tracks, headlight, windows, door, gable_roof, sandbags, crate, drum  # noqa: E402
from buildings import camp_setup, earth, ammo_stack, jerrycans, tarp_pile, woodpile, flag_pole  # noqa: E402


# ---------------------------------------------------------------- dozer (about 3 x 5)

def dozer(soviet):
    lib.reset()
    lib.AO_DISTANCE = 0.45
    lib.MUD = 1.0
    lib.PAINT.update({
        'paint': (0x6b6a34 if soviet else 0x8a8556, 'noise', None), 'dark': (0x1c1c1b, 'noise', None),
        'metal': (0x56534c, 'noise', None), 'tyre': (0x1b1a19, 'noise', None), 'glass': (0x2a3a40, 'noise', None),
        'lamp': (0xb5b5a0, 'noise', None), 'rust': (0x6a3f26, 'noise', None), 'warn': (0xd2a21c, 'noise', None),
    })
    b = Part('body')
    tracks(b, 1.0, 0.5, (1.0, 0.15, -0.7), 0.34, (1.65, 0.55, 0.42), (-1.45, 0.6, 0.46))
    b.box('dark', (1.5, 0.4, 3.4), (0, 0.5, 0.0), bevel=0.03)
    # engine nose, exhaust, grille
    b.prism('paint', [(0.3, 0.9), (1.9, 0.9), (1.9, 1.65), (1.7, 1.85), (0.3, 1.9)], 1.2, bevel=0.08)
    for i in range(6):
        b.box('dark', (0.95, 0.05, 0.03), (0, 1.0 + i * 0.11, 1.92), bevel=0.0)
    b.cyl('rust', 0.1, 1.3, (0.35, 2.4, 0.9), seg=8)
    b.cyl('dark', 0.13, 0.08, (0.35, 3.08, 0.9), seg=8)
    for s in (-1, 1):
        b.box('paint', (0.62, 0.07, 3.0), (s * 1.02, 1.18, -0.25), bevel=0.02)
        b.box('dark', (0.5, 0.3, 0.9), (s * 1.0, 1.25, -0.9), bevel=0.04)
        headlight(b, s * 0.5, 1.75, 1.92, 0.1)
    # open-framed cab with a roof
    b.box('paint', (1.6, 0.75, 1.3), (0, 0.9, -0.85), bevel=0.06)
    b.box('glass', (1.45, 0.62, 0.05), (0, 1.68, -0.22), bevel=0.0)
    for sx in (-0.75, 0.75):
        for z in (-1.45, -0.22):
            b.box('paint', (0.09, 1.1, 0.09), (sx, 1.65, z), bevel=0.0)
    b.box('paint', (1.8, 0.14, 1.55), (0, 2.72, -0.85), bevel=0.05)
    b.box('accent', (1.2, 0.03, 1.0), (0, 2.86, -0.85), bevel=0.0)
    for s in (-1, 1):
        b.box('accent', (0.02, 0.4, 0.9), (s * 0.81, 1.05, -0.85), bevel=0.0)
    # blade on push arms
    for s in (-1, 1):
        b.tube('paint', [(s * 1.32, 0.6, 0.2), (s * 1.35, 0.65, 2.45)], 0.11, seg=6)
        b.tube('metal', [(s * 0.55, 1.5, 1.6), (s * 0.95, 0.9, 2.4)], 0.06, seg=6)
    b.prism('paint', [(2.45, 0.12), (2.75, 0.14), (2.62, 0.55), (2.66, 1.0), (2.85, 1.35), (2.62, 1.38), (2.42, 1.0)], 3.3, bevel=0.03)
    b.box('metal', (3.34, 0.1, 0.1), (0, 0.08, 2.73), bevel=0.0)
    for i in range(8):  # hazard stripes along the top of the blade
        b.box('warn' if i % 2 else 'dark', (0.4, 0.09, 0.05), (-1.4 + i * 0.4, 1.36, 2.82), bevel=0.0)
    export([b], 'SovietDozer' if soviet else 'GermanDozer', 'Units', texture=1536)


# ---------------------------------------------------------------- house (6 x 6)

def house(soviet):
    p = camp_setup(soviet)
    earth(p, 6.0, 6.0, 23 if soviet else 25)
    if soviet:  # a log cottage with a steep plank roof
        p.box('log', (4.2, 2.3, 3.4), (0, 0.08, -0.5), bevel=0.04)
        for sx in (-2.1, 2.1):
            for sz in (-2.2, 1.2):
                p.box('wood', (0.3, 2.35, 0.3), (sx, 0.08, sz), bevel=0.04)
        gable_roof(p, 0, 2.38, -0.5, 4.3, 3.5, 1.7, mat='planks', along='x', over=0.45)
    else:  # a plastered brick house with a tiled roof
        p.box('brick', (4.2, 0.6, 3.4), (0, 0.08, -0.5), bevel=0.03)
        p.box('wall', (4.1, 2.0, 3.3), (0, 0.68, -0.5), bevel=0.03)
        gable_roof(p, 0, 2.68, -0.5, 4.2, 3.4, 1.5, mat='roof', along='x', over=0.4)
    windows(p, '+z', -1.1, 1.45, 1.22, 1, 1.0, 0.8, 0.8)
    windows(p, '+z', 1.35, 1.45, 1.22, 1, 1.0, 0.8, 0.8)
    windows(p, '+x', 2.12, 1.45, -0.5, 2, 1.5, 0.7, 0.8)
    windows(p, '-x', -2.12, 1.45, -0.5, 2, 1.5, 0.7, 0.8)
    door(p, 0.1, 1.22, 0.9, 1.75, y=0.08, canopy=True)
    p.box('brick', (0.55, 1.6, 0.55), (1.3, 3.0, -0.9), bevel=0.03)
    p.box('accent', (1.6, 0.06, 0.9), (-0.9, 3.55 if soviet else 3.45, 0.15), bevel=0.0)
    woodpile(p, -2.5, 1.6, 4, 1.0, yaw=90)
    drum(p, 2.4, 1.7, y=0.08, mat='rust', r=0.26, h=0.7)
    for i in range(7):  # picket fence
        p.box('wood', (0.09, 0.7, 0.09), (0.9 + i * 0.3, 0.08, 2.7), bevel=0.0)
    p.box('wood', (2.0, 0.08, 0.06), (1.8, 0.55, 2.7), bevel=0.0)
    export([p], 'SovietHouse' if soviet else 'GermanHouse', 'Buildings', texture=1536)


# ---------------------------------------------------------------- processing plant (10 x 10)

def plant(soviet):
    p = camp_setup(soviet)
    earth(p, 10.0, 10.0, 33 if soviet else 35)
    # the works: a hall with a shed roof, a smoke stack, two tanks and a conveyor feeding a hopper
    p.box('brick', (5.4, 3.2, 4.2), (-1.5, 0.08, -2.2), bevel=0.05)
    gable_roof(p, -1.5, 3.28, -2.2, 5.5, 4.3, 1.3, mat='tin' if not soviet else 'planks', along='x', over=0.3)
    windows(p, '+z', -1.5, 2.0, -0.08, 4, 1.2, 0.7, 1.0)
    windows(p, '-x', -4.22, 2.0, -2.2, 3, 1.2, 0.7, 1.0)
    door(p, -2.8, -0.08, 1.4, 2.0, y=0.08, canopy=False)
    p.cyl('brick', 0.55, 5.8, (-3.6, 2.9, -3.6), seg=14)
    p.cyl('concrete', 0.65, 0.3, (-3.6, 5.95, -3.6), seg=14)
    p.cyl('dark', 0.42, 0.1, (-3.6, 6.12, -3.6), seg=14)
    for x in (2.4, 4.0):
        p.cyl('paint', 0.75, 3.0, (x, 1.9, -3.2), seg=16, bevel=0.1)
        p.cyl('metal', 0.79, 0.14, (x, 1.2, -3.2), seg=16)
        p.cyl('metal', 0.79, 0.14, (x, 2.6, -3.2), seg=16)
        p.cyl('accent', 0.5, 0.16, (x, 3.45, -3.2), seg=14)
    p.tube('metal', [(2.4, 3.4, -3.2), (2.4, 4.0, -3.2), (0.6, 4.0, -2.6)], 0.14, seg=8)
    # hopper on legs
    for sx in (1.6, 3.4):
        for sz in (-0.2, 1.4):
            p.box('metal', (0.16, 1.7, 0.16), (sx, 0.08, sz), bevel=0.0)
    p.loft('tin', [(1.7, -0.1), (3.3, -0.1), (3.3, 1.3), (1.7, 1.3)], 1.6, [(1.3, -0.5), (3.7, -0.5), (3.7, 1.7), (1.3, 1.7)], 2.9, bevel=0.03)
    p.box('yard', (2.0, 0.35, 1.8), (2.5, 2.85, 0.6), bevel=0.15)
    # conveyor climbing from the yard into the hopper
    p.tube('dark', [(2.5, 0.5, 4.3), (2.5, 3.2, 1.3)], 0.32, seg=6)
    for t in (0.15, 0.4, 0.65, 0.9):
        y, z = 0.5 + 2.7 * t, 4.3 - 3.0 * t
        p.box('metal', (0.95, 0.07, 0.1), (2.5, y + 0.28, z), bevel=0.0)
        p.box('metal', (0.1, y, 0.1), (2.5, 0.08, z), bevel=0.0)
    ammo_stack(p, -2.6, 2.4, 3, 2, 2, mat='crate')
    tarp_pile(p, -0.2, 2.9, 1.0, 0.8, 0.9, 5, mat='sand')
    jerrycans(p, -4.0, 0.8, 6, rows=2)
    flag_pole(p, 4.3, 4.2, 5.0)
    export([p], 'SovietPlant' if soviet else 'GermanPlant', 'Buildings', texture=2048)


# ---------------------------------------------------------------- supply pile (6 x 6)

def supply_pile():
    p = camp_setup(False)
    lib.PAINT.update({'crate': (0xa8854a, 'slats', (0.12, 0.12)), 'ammo': (0x6f7446, 'slats', (0.09, 0.09)),
                      'sand': (0xb6a474, 'noise', None), 'warn': (0xd2a21c, 'noise', None)})
    earth(p, 6.6, 6.6, 51)
    r = random.Random(8)
    for ix in range(4):
        for iz in range(4):
            x, z = -2.1 + ix * 1.4, -2.1 + iz * 1.4
            rows = 3 - max(abs(ix - 1.5), abs(iz - 1.5)) + r.choice((0, 0, 1))
            y = 0.08
            for k in range(max(1, int(rows))):
                s = r.uniform(1.0, 1.2)
                jitter = r.uniform(-0.1, 0.1)
                p.box(r.choice(('crate', 'crate', 'ammo')), (s, 0.75, s), (x + jitter, y, z - jitter), bevel=0.04)
                for dz in (-s * 0.3, s * 0.3):
                    p.box('wood', (s * 1.03, 0.08, 0.1), (x + jitter, y + 0.72, z - jitter + dz), bevel=0.0)
                y += 0.8
    for k, (x, z) in enumerate(((3.0, 1.2), (3.0, 2.0), (-3.0, -1.4), (0.8, 3.0))):
        tarp_pile(p, x, z, 0.45, 0.38, 0.55, k, mat='sand')
    for x, z in ((-2.8, 2.6), (-2.1, 3.0), (2.8, -2.8)):
        drum(p, x, z, y=0.08, mat='warn', r=0.33, h=0.95)
    export([p], 'SupplyPile', 'Props', texture=2048)


BUILD = {
    'SovietDozer': lambda: dozer(True), 'GermanDozer': lambda: dozer(False),
    'SovietHouse': lambda: house(True), 'GermanHouse': lambda: house(False),
    'SovietPlant': lambda: plant(True), 'GermanPlant': lambda: plant(False),
    'SupplyPile': supply_pile,
}

if __name__ == '__main__':
    names = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else list(BUILD)
    for n in names:
        BUILD[n]()
