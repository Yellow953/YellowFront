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
    """Armoured engineer dozer: sloped plate hood and cab, exposed running gear, camouflage, stowage."""
    lib.reset()
    lib.AO_DISTANCE = 0.5
    lib.MUD = 1.3
    base, c1, c2, c3 = ((0x56603a, 0x464f2e, 0x6a6f45, 0x3f4430) if soviet else (0xa89a62, 0x6c6a3e, 0x8a5a3a, 0xb8aa72))
    lib.PAINT.update({
        'paint': (base, 'camo', ((c1, c2, c3), 0.9, False)), 'hull': (base, 'panel', (1.2, 0.8)),
        'dark': (0x1c1c1b, 'noise', None), 'metal': (0x56534c, 'noise', None), 'tyre': (0x1b1a19, 'noise', None),
        'glass': (0x2a3a40, 'noise', None), 'lamp': (0xb5b5a0, 'noise', None), 'rust': (0x6a3f26, 'noise', None),
        'warn': (0xd2a21c, 'noise', None), 'steel': (0x8a8a84, 'noise', None), 'oil': (0x2a2620, 'noise', None),
        'canvas': (0x6d6c56, 'noise', None), 'rope': (0x8c7a52, 'noise', None), 'tool': (0x6b5030, 'noise', None),
    })
    b = Part('body')
    TX = 1.17
    # ---- running gear, left open so the wheels and track links read from above
    tracks(b, TX, 0.58, (1.35, 0.8, 0.25, -0.3, -0.85, -1.4), 0.27, (1.95, 0.6, 0.5), (-1.95, 0.7, 0.5), road_mat='paint')
    for s in (-1, 1):
        b.box('dark', (0.2, 0.34, 3.9), (s * (TX - 0.38), 0.45, 0.0), bevel=0.03)          # track frame
        for z in (0.95, -0.2, -1.1):
            b.cyl('metal', 0.09, 0.14, (s * TX, 1.03, z), axis='x', seg=10)                # carrier rollers
        b.box('paint', (0.62, 0.05, 0.75), (s * TX, 1.08, 2.0), bevel=0.02)                # short mud guard over the idler
        b.box('paint', (0.62, 0.05, 0.75), (s * TX, 1.1, -2.1), bevel=0.02)
        b.box('rust', (0.04, 0.1, 0.5), (s * (TX + 0.31), 0.55, 1.95), bevel=0.0)          # idler adjuster
    # ---- hull: sloped plates on a dark tub
    b.box('dark', (1.7, 0.45, 4.3), (0, 0.35, 0.0), bevel=0.04)
    b.prism('paint', [(2.3, 0.62), (2.38, 1.0), (1.8, 1.58), (0.05, 1.62), (0.05, 0.62)], 1.78, bevel=0.05,
            taper=lambda y: 1.0 - 0.14 * min(1.0, max(0.0, (y - 0.62) / 1.0)))              # hood with sloped sides and glacis
    b.prism('paint', [(0.05, 0.62), (0.05, 1.45), (-2.3, 1.45), (-2.35, 0.62)], 1.78, bevel=0.05,
            taper=lambda y: 1.0 - 0.08 * min(1.0, max(0.0, (y - 0.62) / 0.85)))             # rear body
    for s in (-1, 1):
        b.box('paint', (0.3, 0.24, 3.6), (s * 0.93, 1.05, -0.1), bevel=0.04)                # side sponson over the track frame
        for i in range(5):                                                                   # hood side louvres
            b.box('dark', (0.05, 0.3, 0.12), (s * 0.78, 1.12, 0.45 + i * 0.28), bevel=0.0)
        b.box('accent', (0.03, 0.14, 1.5), (s * 0.77, 0.9, 1.2), bevel=0.0)                 # team stripe on the hood
        b.box('metal', (0.06, 0.05, 3.0), (s * 1.09, 1.3, -0.2), bevel=0.0)                 # sponson edge rail
        # towing hooks and shackles at the nose
        b.tube('metal', [(s * 0.75, 0.75, 2.36), (s * 0.75, 0.7, 2.5), (s * 0.75, 0.55, 2.46), (s * 0.75, 0.55, 2.3)], 0.045, seg=6)
        # headlamp with a guard
        headlight(b, s * 0.58, 1.38, 2.0, 0.1)
        b.box('dark', (0.3, 0.04, 0.16), (s * 0.58, 1.5, 1.98), bevel=0.0)
    # radiator grille on the nose plate
    b.box('dark', (0.9, 0.5, 0.05), (0, 1.0, 2.2), bevel=0.0)
    for i in range(5):
        b.box('steel', (0.9, 0.03, 0.04), (0, 1.08 + i * 0.1, 2.24), bevel=0.0)
    # engine deck on the hood: hatch, filler, air intake, two exhaust stacks
    b.box('hull', (0.8, 0.05, 0.7), (0, 1.62, 1.0), bevel=0.01)
    b.cyl('metal', 0.1, 0.06, (0.0, 1.66, 1.0), seg=10)
    for s in (-1, 1):
        b.cyl('rust', 0.07, 0.75, (s * 0.52, 1.95, 0.45), seg=10)
        b.cyl('metal', 0.1, 0.06, (s * 0.52, 2.36, 0.45), seg=10)
        b.cyl('dark', 0.07, 0.05, (s * 0.52, 2.4, 0.45), seg=10)
    # spare track links and a towing cable on the glacis
    for i in range(5):
        b.box('metal', (0.34, 0.03, 0.2), (0.0, 1.45 + i * 0.07, 1.65 - i * 0.0 + (i - 2) * 0.0 + 0.0 - i * 0.1), bevel=0.0)
    # ---- armoured cab: sloped sides, vision slots, hatch, roof lamp
    b.loft('paint', [(-0.85, -0.2), (0.85, -0.2), (0.85, -2.05), (-0.85, -2.05)], 1.45,
           [(-0.7, -0.6), (0.7, -0.6), (0.7, -1.95), (-0.7, -1.95)], 2.25, bevel=0.05)
    b.box('glass', (1.0, 0.36, 0.05), (0, 1.66, -0.4), bevel=0.0)                           # front vision
    b.box('dark', (1.1, 0.44, 0.05), (0, 1.62, -0.37), bevel=0.0)
    for s in (-1, 1):
        b.box('glass', (0.05, 0.3, 0.8), (s * 0.77, 1.68, -1.2), bevel=0.0)                  # side vision
        b.box('dark', (0.05, 0.38, 0.9), (s * 0.75, 1.64, -1.2), bevel=0.0)
        b.box('accent', (0.03, 0.14, 0.9), (s * 0.81, 1.5, -1.15), bevel=0.0)               # team band
        b.tube('metal', [(s * 0.78, 2.0, -0.6), (s * 1.02, 2.15, -0.4)], 0.02, seg=5)         # mirrors
        b.box('dark', (0.04, 0.2, 0.14), (s * 1.04, 2.13, -0.37), bevel=0.0)
    b.box('hull', (1.5, 0.08, 1.5), (0, 2.25, -1.28), bevel=0.03)                             # roof
    b.cyl('paint', 0.28, 0.1, (0.0, 2.38, -1.5), seg=12, bevel=0.015)                         # commander hatch
    b.cyl('dark', 0.2, 0.04, (0.0, 2.46, -1.5), seg=10)
    b.box('accent', (1.0, 0.03, 0.1), (0, 2.33, -0.8), bevel=0.0)
    b.cyl('dark', 0.08, 0.12, (-0.45, 2.33, -0.85), seg=8)                                      # roof lamp
    b.cyl('lamp', 0.06, 0.04, (-0.45, 2.4, -0.77), axis='z', seg=8)
    b.tube('metal', [(0.55, 2.33, -1.9), (0.7, 3.5, -2.0)], 0.015, seg=4)                    # whip aerial
    # ---- rear: engine grille, tow bar, ripper, stowage
    b.box('dark', (1.2, 0.5, 0.05), (0, 0.8, -2.36), bevel=0.0)
    for i in range(5):
        b.box('steel', (1.15, 0.03, 0.04), (0, 0.88 + i * 0.1, -2.4), bevel=0.0)
    b.cyl('metal', 0.1, 0.35, (0, 0.62, -2.7), axis='z', seg=8)
    b.cyl('dark', 0.17, 0.14, (0, 0.62, -2.9), axis='z', seg=10)
    b.box('metal', (2.3, 0.18, 0.2), (0, 0.7, -2.6), bevel=0.02)
    for x in (-0.7, 0.0, 0.7):
        b.prism('steel', [(-2.5, 0.7), (-2.7, 0.7), (-2.85, 0.0), (-2.7, 0.0)], 0.1, x=x, bevel=0.0)
    for s in (-1, 1):
        b.tube('metal', [(s * 1.1, 0.78, -2.55), (s * 0.8, 1.3, -2.15)], 0.05, seg=6)
        b.box('lamp', (0.1, 0.08, 0.04), (s * 0.7, 1.1, -2.37), bevel=0.0)
    # stowage on the sponsons: jerrycans, a shovel, an axe, a rolled tarp, a bucket
    for i in range(2):
        b.box('rust' if i else 'paint', (0.3, 0.42, 0.16), (-1.0, 1.29, -1.5 + i * 0.22), bevel=0.02)
    b.tube('tool', [(-1.0, 1.32, 0.3), (-1.0, 1.32, 1.7)], 0.025, seg=5)                     # shovel handle
    b.box('steel', (0.2, 0.03, 0.3), (-1.0, 1.31, 1.85), bevel=0.0)
    b.tube('tool', [(1.0, 1.32, 0.4), (1.0, 1.32, 1.2)], 0.025, seg=5)                       # axe
    b.box('steel', (0.04, 0.2, 0.14), (1.0, 1.32, 1.28), bevel=0.0)
    b.cyl('canvas', 0.17, 0.9, (1.0, 1.48, -1.0), axis='z', seg=10)                           # rolled tarp
    b.cyl('metal', 0.15, 0.26, (1.0, 1.45, -1.85), seg=10)                                    # bucket
    # ---- blade on push arms with hydraulic rams
    for s in (-1, 1):
        b.tube('paint', [(s * 1.58, 0.62, -0.3), (s * 1.6, 0.68, 1.3), (s * 1.62, 0.74, 2.6)], 0.12, seg=6)
        b.cyl('metal', 0.15, 0.14, (s * 1.58, 0.64, -0.3), axis='x', seg=10)
        b.tube('steel', [(s * 0.62, 1.05, 1.9), (s * 1.0, 1.55, 2.45)], 0.09, seg=8)         # lift ram body
        b.tube('steel', [(s * 1.0, 1.55, 2.45), (s * 1.1, 1.65, 2.62)], 0.05, seg=8)
        b.cyl('metal', 0.09, 0.14, (s * 0.62, 1.05, 1.9), axis='x', seg=8)
    b.tube('metal', [(-0.9, 1.5, 2.45), (0.9, 1.5, 2.45)], 0.05, seg=6)                      # tilt brace
    b.tube('steel', [(0.9, 1.5, 2.45), (1.25, 1.2, 2.7)], 0.06, seg=6)
    b.prism('paint', [(2.68, 0.14), (2.98, 0.16), (2.84, 0.55), (2.88, 1.05), (3.08, 1.45), (2.84, 1.5), (2.58, 1.05)], 3.45, bevel=0.03)
    b.prism('steel', [(2.92, 0.06), (3.14, 0.06), (3.02, 0.2), (2.88, 0.2)], 3.55, bevel=0.0)   # cutting edge
    for s in (-1, 1):
        b.prism('paint', [(2.55, 0.1), (3.05, 0.1), (3.14, 0.8), (3.1, 1.5), (2.72, 1.5), (2.58, 0.8)], 0.1, x=s * 1.72, bevel=0.0)
    for i in range(9):
        b.box('metal', (0.07, 0.85, 0.06), (-1.45 + i * 0.36, 0.8, 2.62), bevel=0.0)
        b.box('warn' if i % 2 else 'dark', (0.36, 0.09, 0.04), (-1.45 + i * 0.36, 1.42, 3.05), bevel=0.0)
    b.box('accent', (0.8, 0.12, 0.03), (0, 0.8, 3.0), bevel=0.0)                              # team mark on the blade
    export([b], 'SovietDozer' if soviet else 'GermanDozer', 'Units', texture=2048)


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

def supply_pile(variant=0):
    """Irregular dump: mixed crates / sacks / barrels / drums at different heights, a tarp over one heap, some strays.
    Three variants (A/B/C) so no two piles look alike. Fits inside the 3.5 m pile radius."""
    p = camp_setup(False)
    lib.PAINT.update({'crate': (0xa8854a, 'slats', (0.12, 0.12)), 'ammo': (0x6f7446, 'slats', (0.09, 0.09)),
                      'sand': (0xb6a474, 'noise', None), 'warn': (0xd2a21c, 'noise', None),
                      'sack': (0x9c8d63, 'noise', None), 'fuel': (0x4b5a3a, 'noise', None), 'oak': (0x6b4d2c, 'slats', (0.14, 0.14))})
    r = random.Random(40 + variant)
    # no ground plate: the terrain is painted with dirt round every pile, and a flat plate only casts a square shadow
    spots = []

    def free(x, z, rad):
        return all((x - a) ** 2 + (z - b_) ** 2 > (rad + ra) ** 2 for a, b_, ra in spots) and x * x + z * z < 3.2 ** 2

    def place(rad, fn, tries=40):
        for _ in range(tries):
            x, z = r.uniform(-3.2, 3.2), r.uniform(-3.2, 3.2)
            if free(x, z, rad):
                spots.append((x, z, rad))
                fn(x, z)
                return True
        return False

    def crates(x, z):
        yaw = r.uniform(-40, 40)
        n = r.choice((1, 1, 2))
        with p.rot((x, 0, z), yaw=yaw):
            y = 0.08
            for k in range(n):
                s_ = r.uniform(0.8, 1.05)
                p.box(r.choice(('crate', 'crate', 'ammo')), (s_, 0.6 + r.random() * 0.15, s_ * r.uniform(0.8, 1.0)), (x + r.uniform(-0.06, 0.06), y, z + r.uniform(-0.06, 0.06)), bevel=0.04)
                y += 0.68
    def sacks(x, z):
        n = r.choice((3, 4, 5, 6))
        with p.rot((x, 0, z), yaw=r.uniform(0, 180)):
            for k in range(n):
                row = 0 if k < n - 2 else 1
                i = k if row == 0 else k - (n - 2)
                p.box('sack', (0.62, 0.2, 0.36), (x + (i - 1) * 0.55 + row * 0.3, 0.08 + row * 0.19, z + r.uniform(-0.05, 0.05)), bevel=0.085)
    def barrels(x, z):
        n = r.choice((2, 3, 3))
        for k in range(n):
            ang = k * 2.1 + r.random()
            drum(p, x + math.cos(ang) * 0.38 * (k > 0), z + math.sin(ang) * 0.38 * (k > 0), y=0.08, mat='oak', r=0.3, h=0.88)
    def fuel(x, z):
        for k in range(r.choice((1, 2, 3))):
            drum(p, x + k * 0.62, z + r.uniform(-0.12, 0.12), y=0.08, mat=r.choice(('fuel', 'warn', 'fuel')), r=0.29, h=0.9)
    def lying(x, z):
        with p.rot((x, 0, z), yaw=r.uniform(0, 360)):
            p.cyl('fuel', 0.29, 0.9, (x, 0.37, z), axis='x', seg=10)
    def cans(x, z):
        jerrycans(p, x, z, r.choice((3, 4)), rows=1, yaw=r.uniform(0, 360))
    def tarp(x, z):
        tarp_pile(p, x, z, 0.8, 0.65, r.uniform(0.5, 0.7), variant + 3, mat='sand')
    def stack(x, z):
        ammo_stack(p, x, z, 2, 2, 1, yaw=r.uniform(-20, 20))
    plans = (
        ((tarp, 1.0), (crates, 0.8), (crates, 0.8), (sacks, 0.9), (barrels, 0.8), (fuel, 0.9), (cans, 0.5), (lying, 0.4)),
        ((tarp, 1.0), (tarp, 0.8), (crates, 0.8), (stack, 0.9), (sacks, 0.9), (sacks, 0.9), (barrels, 0.8), (fuel, 0.9), (cans, 0.5)),
        ((crates, 0.8), (crates, 0.8), (crates, 0.8), (stack, 0.9), (barrels, 0.8), (barrels, 0.8), (fuel, 0.9), (lying, 0.4), (sacks, 0.9), (tarp, 1.0)),
    )[variant]
    for fn, rad in plans + ((sacks, 0.9), (crates, 0.8), (cans, 0.5), (barrels, 0.8), (sacks, 0.9), (crates, 0.8), (sacks, 0.9)):
        place(rad, fn)
    for _ in range(4):   # strays
        sx, sz = r.uniform(-3.3, 3.3), r.uniform(-3.3, 3.3)
        if sx * sx + sz * sz < 3.4 ** 2 and free(sx, sz, 0.3):
            spots.append((sx, sz, 0.3))
            with p.rot((sx, 0, sz), yaw=r.uniform(0, 360)):
                p.box(r.choice(('crate', 'sack')), (0.5, 0.35, 0.4), (sx, 0.08, sz), bevel=0.05)
    export([p], 'SupplyPile' + 'ABC'[variant], 'Props', texture=2048)


BUILD = {
    'SovietDozer': lambda: dozer(True), 'GermanDozer': lambda: dozer(False),
    'SovietHouse': lambda: house(True), 'GermanHouse': lambda: house(False),
    'SovietPlant': lambda: plant(True), 'GermanPlant': lambda: plant(False),
    'SupplyPileA': lambda: supply_pile(0), 'SupplyPileB': lambda: supply_pile(1), 'SupplyPileC': lambda: supply_pile(2),
}

if __name__ == '__main__':
    names = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else list(BUILD)
    for n in names:
        BUILD[n]()
