"""Larger, more detailed base buildings (replace the small camp models of buildings.py / economy.py for the five buildable types).
Footprints (metres): Barracks 16x13, War Factory 20x16, Supply Depot 14x12, House 9x8, Processing Plant 15x13. Entrance / front = +z.
Run: blender -b --python Tools/Blender/models/buildings2.py -- SovietBarracks GermanDepot ...   (no names = all ten)"""
import math
import os
import sys

sys.path.append(os.path.join(os.path.dirname(__file__), '..'))
sys.path.append(os.path.dirname(__file__))
import lib  # noqa: E402
from lib import export  # noqa: E402
from parts import (walls, windows, door, roll_door, gable_roof, hip_roof, fence, sandbags, crate, drum, lamp_post)  # noqa: E402
from buildings import camp_setup, earth, ammo_stack, jerrycans, tarp_pile, woodpile, flag_pole, sandbag_nest, wire_posts  # noqa: E402

Y = 0.1  # top of the ground patch


def setup(soviet):
    p = camp_setup(soviet)
    lib.PAINT.update({
        'plaster': (0xc9bfa2 if soviet else 0xb9b09a, 'noise', None),
        'tile': (0x7a3f2c, 'panel', (0.4, 0.28)),
        'slate': (0x3a3d40, 'panel', (0.5, 0.34)),
        'steel': (0x4a4f52, 'noise', None),
        'silo': (0x8d8a7c if soviet else 0x9a9788, 'slats', (0.22, 0.22)),
        'gravel': (0x7a7466, 'noise', None),
        'pale': (0xcfc9b6, 'noise', None),
    })
    return p


def apron(p, w, d, x=0.0, z=0.0):
    p.box('gravel', (w, 0.06, d), (x, Y - 0.02, z), bevel=0.0)


def steps(p, x, z, w, n=3, mat='concrete'):
    for i in range(n):
        p.box(mat, (w, 0.17 * (i + 1), 0.4), (x, Y, z + (n - 1 - i) * 0.4), bevel=0.0)


def chimney(p, x, y, z, h=1.8, w=0.8, mat='brick'):
    p.box(mat, (w, h, w), (x, y, z), bevel=0.0)
    p.box('concrete', (w + 0.2, 0.14, w + 0.2), (x, y + h, z), bevel=0.0)
    p.box('dark', (w * 0.6, 0.04, w * 0.6), (x, y + h + 0.13, z), bevel=0.0)


def banner(p, x, y, z, w=3.0, h=1.4):
    """Team-colour banner hung on a facade (faces +z)."""
    p.box('accent', (w, h, 0.07), (x, y, z), bevel=0.0)
    p.box('metal', (w + 0.2, 0.07, 0.1), (x, y + h, z), bevel=0.0)


def shuttered_windows(p, face, x, y, z, n, gap, w, h):
    windows(p, face, x, y, z, n, gap, w, h)
    for i in range(n):
        o = (i - (n - 1) / 2) * gap
        for s in (-1, 1):
            p.box('paint', (0.3, h + 0.05, 0.05), (x + o + s * (w / 2 + 0.3), y - 0.06, z + 0.07), bevel=0.0)


def pallet_stack(p, x, z, nx, nz, rows, mat='crate', yaw=0):
    ammo_stack(p, x, z, nx, nz, rows, yaw=yaw, mat=mat)


def lamp_with_wire(p, x, z, h=4.2):
    lamp_post(p, x, z, h, y=Y)
    p.box('metal', (0.5, 0.05, 0.05), (x + 0.22, Y + h - 0.2, z), bevel=0.0)


def parade_yard(p, soviet):
    """Painted ground marking at the front of a barracks."""
    p.box('white', (4.2, 0.02, 0.1), (0, Y + 0.04, 4.4), bevel=0.0)


# ====================================================================== BARRACKS 16 x 13

def barracks(soviet):
    p = setup(soviet)
    earth(p, 16.0, 13.0, 3 if soviet else 5)
    apron(p, 11.0, 6.0, 0.0, 3.0)
    # two-storey main block
    cz = -2.6
    mat = 'brick' if soviet else 'plaster'
    walls(p, -0.8, cz, 12.6, 5.4, 5.3, mat, y=Y)
    p.box('stone', (12.7, 1.0, 5.5), (-0.8, Y, cz), bevel=0.0)
    if soviet:
        for x in (-7.0, 5.4):  # pilasters
            for dz in (-2.7, 2.7):
                p.box('stone', (0.45, 5.3, 0.25), (x + 0.0, Y, cz + dz), bevel=0.0)
        hip_roof(p, -0.8, Y + 5.3, cz, 12.6, 5.4, 1.7, top=0.62, mat='tin', over=0.55)
    else:
        for sx in (-1, 1):  # quoins
            for k in range(6):
                p.box('stone', (0.55 if k % 2 else 0.4, 0.5, 0.4), (-0.8 + sx * 6.25, Y + 0.9 + k * 0.78, cz + 2.65), bevel=0.0)
        gable_roof(p, -0.8, Y + 5.3, cz, 12.6, 5.4, 2.6, mat='slate', along='x', over=0.55)
        for x in (-4.4, -0.8, 2.8):  # dormers
            p.box('plaster', (1.5, 1.4, 1.0), (x, Y + 5.6, cz + 1.65), bevel=0.0)
            gable_roof(p, x, Y + 7.0, cz + 1.65, 1.5, 1.0, 0.7, mat='slate', along='x', over=0.2)
            windows(p, '+z', x, Y + 5.9, cz + 2.16, 1, 1.0, 0.7, 0.8)
    if soviet:
        shuttered = windows
    else:
        shuttered = shuttered_windows
    shuttered(p, '+z', -3.6, Y + 1.6, cz + 2.7, 3, 2.0, 0.95, 1.4)
    shuttered(p, '+z', -3.6, Y + 3.7, cz + 2.7, 3, 2.0, 0.95, 1.4)
    shuttered(p, '+z', 3.1, Y + 1.6, cz + 2.7, 2, 2.0, 0.95, 1.4)
    shuttered(p, '+z', 3.1, Y + 3.7, cz + 2.7, 2, 2.0, 0.95, 1.4)
    windows(p, '-z', -0.8, Y + 1.6, cz - 2.7, 5, 2.2, 0.95, 1.4)
    windows(p, '-z', -0.8, Y + 3.7, cz - 2.7, 5, 2.2, 0.95, 1.4)
    windows(p, '-x', -7.1, Y + 1.6, cz, 2, 2.2, 0.95, 1.4)
    windows(p, '-x', -7.1, Y + 3.7, cz, 2, 2.2, 0.95, 1.4)
    # entrance porch with columns and balcony slab
    door(p, 0.0, cz + 2.7, 1.8, 2.5, y=Y + 0.55, canopy=False)
    p.box('dark', (1.6, 2.4, 0.08), (0.0, Y + 0.55, cz + 2.76), bevel=0.0)
    steps(p, 0.0, cz + 3.1, 3.6, 3)
    for x in (-1.5, 1.5):
        p.cyl('pale', 0.17, 3.2, (x, Y + 2.1, cz + 3.6), seg=10)
    p.box('trim', (4.2, 0.28, 1.5), (0.0, Y + 3.7, cz + 3.4), bevel=0.0)
    for i in range(10):
        p.box('metal', (0.05, 0.85, 0.05), (-1.8 + i * 0.4, Y + 3.98, cz + 4.12), bevel=0.0)
    p.box('metal', (4.0, 0.06, 0.06), (0.0, Y + 4.83, cz + 4.12), bevel=0.0)
    banner(p, 0.0, Y + 4.2, cz + 2.78, 3.4 if soviet else 2.6, 1.1)
    chimney(p, -4.6, Y + 6.4 if not soviet else Y + 6.0, cz - 1.4, 1.8)
    chimney(p, 3.4, Y + 6.4 if not soviet else Y + 6.0, cz - 1.4, 1.8)
    # single-storey kitchen / stores annex
    walls(p, 6.4, -2.4, 3.2, 4.6, 3.2, mat, y=Y)
    gable_roof(p, 6.4, Y + 3.2, -2.4, 3.2, 4.6, 1.0, mat='tin' if soviet else 'slate', along='z', over=0.35)
    windows(p, '+z', 6.4, Y + 1.5, -0.1, 1, 1.0, 0.9, 1.1)
    door(p, 6.4, -4.7, 1.0, 2.0, y=Y, canopy=True)
    chimney(p, 7.2, Y + 3.8, -3.6, 1.6, 0.6)
    # yard: flagpole, rifle racks, sandbag nests, lamp, bench, crates, wire
    flag_pole(p, -5.4, 4.6, 7.4)
    parade_yard(p, soviet)
    sandbag_nest(p, -6.2, 3.0, yaw=-14)
    sandbag_nest(p, 6.0, 4.6, yaw=12)
    sandbags(p, [(3.0, 5.4), (4.8, 5.4)], rows=3, y=Y)
    pallet_stack(p, 6.6, 0.9, 2, 1, 2, yaw=0)
    crate(p, 5.5, 1.1, 0.7, y=Y)
    jerrycans(p, 3.9, 1.0, 4, yaw=10)
    woodpile(p, -6.9, 0.7, 5, 1.6, yaw=90)
    for x in (-3.3, 3.3):
        p.box('wood', (1.6, 0.08, 0.45), (x, Y + 0.45, 3.6), bevel=0.0)
        for s in (-1, 1):
            p.box('wood', (0.08, 0.45, 0.4), (x + s * 0.7, Y, 3.6), bevel=0.0)
    lamp_with_wire(p, -2.2, 5.0)
    lamp_with_wire(p, 2.2, 5.0)
    wire_posts(p, [((-7.7, -6.2), (7.7, -6.2)), ((-7.7, -6.2), (-7.7, 2.6)), ((7.7, -6.2), (7.7, 0.0))])
    export([p], f"{'Soviet' if soviet else 'German'}Barracks", 'Buildings', texture=2048)


# ====================================================================== WAR FACTORY 20 x 16

def sawtooth(p, x, y, z0, z1, w, teeth, mat='tin'):
    dz = (z1 - z0) / teeth
    h = 1.7
    pts = [(z0, y)]
    for i in range(teeth):
        pts += [(z0 + dz * (i + 1), y + h), (z0 + dz * (i + 1), y)]
    pts += [(z1, y - 0.1), (z0, y - 0.1)]
    p.prism(mat, pts, w, x, bevel=0.0)
    for i in range(teeth):  # glazing in the vertical face of each tooth
        zz = z0 + dz * (i + 1)
        for k in range(int(w // 1.6)):
            p.box('glass', (1.3, h * 0.8, 0.06), (x - w / 2 + 0.9 + k * 1.6, y + 0.1, zz + 0.04), bevel=0.0)


def gantry(p, x, z, span=4.6, h=4.2, depth=2.4):
    for sx in (-1, 1):
        for sz in (-1, 1):
            p.tube('metal', [(x + sx * span / 2, Y, z + sz * depth / 2), (x + sx * span / 2, Y + h, z + sz * depth / 2)], 0.1, seg=6)
    for sz in (-1, 1):
        p.box('steel', (span + 0.5, 0.3, 0.22), (x, Y + h, z + sz * depth / 2), bevel=0.0)
    for k in range(4):
        p.box('steel', (0.16, 0.16, depth), (x - span / 2 + k * span / 3, Y + h, z), bevel=0.0)
    p.box('amber', (0.7, 0.4, 0.5), (x - 0.4, Y + h - 0.45, z), bevel=0.02)
    p.tube('dark', [(x - 0.4, Y + h - 0.45, z), (x - 0.4, Y + 2.4, z)], 0.03, seg=4)
    p.box('rust', (1.3, 0.9, 0.9), (x - 0.4, Y + 1.5, z), bevel=0.1)
    for i in range(5):
        p.cyl('metal', 0.1, 0.3, (x - 0.9 + i * 0.35, Y + 2.05, z), seg=7)


def smokestack(p, x, z, h=12.0):
    p.cyl('brick', 0.85, h, (x, Y + h / 2, z), seg=14)
    for y in (h * 0.3, h * 0.62, h * 0.93):
        p.cyl('stone', 0.95, 0.22, (x, Y + y, z), seg=14)
    p.cyl('dark', 0.65, 0.1, (x, Y + h + 0.02, z), seg=14)
    p.box('stone', (2.0, 0.9, 2.0), (x, Y, z), bevel=0.0)
    for k, yy in enumerate((2.2, 5.0, 8.0)):  # access rungs
        p.box('metal', (0.5, 0.05, 0.12), (x, Y + yy, z + 0.9), bevel=0.0)


def war_factory(soviet):
    p = setup(soviet)
    earth(p, 20.0, 16.0, 7 if soviet else 9)
    apron(p, 20.0, 9.0, 0.0, 3.5)
    hall = 'brick' if soviet else 'plaster'
    hx, hz, hw, hd, hh = -2.4, -3.4, 14.4, 9.6, 5.6
    walls(p, hx, hz, hw, hd, hh, hall, y=Y)
    p.box('stone', (hw + 0.1, 1.1, hd + 0.1), (hx, Y, hz), bevel=0.0)
    for k in range(7):  # buttresses along the sides
        p.box('stone', (0.5, hh, 0.4), (hx - hw / 2 + 0.1 + k * hw / 6, Y, hz + hd / 2 + 0.15), bevel=0.0)
    for k in range(5):
        for s in (-1, 1):
            p.box('stone', (0.4, hh, 0.5), (hx + s * (hw / 2 + 0.1), Y, hz - hd / 2 + 0.6 + k * hd / 4.3), bevel=0.0)
    # three roller doors in the front wall with a header band and banner
    for dx in (-5.0, -1.5, 2.0):
        roll_door(p, hx + dx + 1.8, hz + hd / 2 + 0.05, 3.2, 4.0, y=Y + 0.05)
    p.box('trim', (hw, 0.45, 0.14), (hx, Y + 4.6, hz + hd / 2 + 0.05), bevel=0.0)
    banner(p, hx, Y + 4.95, hz + hd / 2 + 0.06, 4.4, 0.55)
    windows(p, '-z', hx, Y + 3.8, hz - hd / 2, 6, 2.2, 1.2, 1.2)
    windows(p, '-x', hx - hw / 2, Y + 3.2, hz, 4, 2.0, 1.1, 1.4)
    windows(p, '+x', hx + hw / 2, Y + 3.2, hz, 4, 2.0, 1.1, 1.4)
    sawtooth(p, hx, Y + hh, hz - hd / 2 - 0.1, hz + hd / 2 + 0.1, hw + 0.3, 4)
    # tall brick stack, vents and pipes on the roof
    smokestack(p, hx - 5.6, hz - 5.8, 12.5 if soviet else 11.0)
    for k in range(3):
        p.cyl('metal', 0.32, 1.2, (hx + 1.0 + k * 2.4, Y + hh + 1.6, hz - 1.5), seg=8)
        p.cyl('dark', 0.34, 0.08, (hx + 1.0 + k * 2.4, Y + hh + 2.24, hz - 1.5), seg=8)
    # side workshop lean-to with generator and fuel
    walls(p, 7.0, -4.2, 5.2, 5.6, 3.4, hall, y=Y)
    p.box('steel', (5.6, 0.12, 6.0), (7.0, Y + 3.45, -4.2), bevel=0.0)
    gable_roof(p, 7.0, Y + 3.5, -4.2, 5.4, 5.8, 0.8, mat='tin', along='x', over=0.3)
    roll_door(p, 7.0, -1.35, 2.8, 2.7, y=Y + 0.05)
    windows(p, '+x', 9.6, Y + 1.9, -4.2, 2, 2.0, 1.0, 1.0)
    chimney(p, 9.0, Y + 3.6, -6.2, 2.6, 0.7)
    # yard
    gantry(p, 5.6, 3.8)
    for i in range(3):
        for j in range(2):
            drum(p, -8.4 + j * 0.7, 3.6 + i * 0.7, y=Y, mat='paint' if (i + j) % 3 else 'rust', r=0.31, h=0.9)
    for k in range(5):
        p.cyl('tyre', 0.5, 0.28, (-7.0, Y + 0.28 + k * 0.28, 6.4), seg=14)
        p.cyl('metal', 0.22, 0.3, (-7.0, Y + 0.28 + k * 0.28, 6.4), seg=10)
    for i in range(16):  # a length of spare track
        p.box('metal', (0.8, 0.1, 0.22), (-3.2 + 0.014 * i * i, Y, 5.4 + i * 0.16), bevel=0.02)
    pallet_stack(p, 8.2, 6.5, 3, 2, 3)
    jerrycans(p, 3.3, 7.0, 8, rows=2)
    for x in (-9.4, 9.4):
        lamp_with_wire(p, x, 7.2, 5.0)
    flag_pole(p, -9.5, 1.8, 8.6)
    sandbags(p, [(0.4, 7.2), (2.6, 7.2)], rows=3, y=Y)
    wire_posts(p, [((-9.8, -7.6), (9.8, -7.6)), ((-9.8, -7.6), (-9.8, 7.4)), ((9.8, -7.6), (9.8, 7.4))])
    export([p], f"{'Soviet' if soviet else 'German'}MotorPool", 'Buildings', texture=2048)


# ====================================================================== SUPPLY DEPOT 14 x 12

def tank_on_saddles(p, x, z, r=0.95, length=4.0, mat='paint'):
    for dz in (-length * 0.32, length * 0.32):
        p.box('concrete', (r * 1.8, r * 0.7, 0.4), (x, Y, z + dz), bevel=0.0)
    p.cyl(mat, r, length, (x, Y + r + 0.55, z), axis='z', seg=16)
    for dz in (-length * 0.5, length * 0.5):
        p.cyl('metal', r * 1.0, 0.1, (x, Y + r + 0.55, z + dz), axis='z', seg=16)
    for dz in (-length * 0.25, 0.0, length * 0.25):
        p.cyl('metal', r * 1.04, 0.1, (x, Y + r + 0.55, z + dz), axis='z', seg=16)
    p.cyl('metal', 0.22, 0.2, (x, Y + 2 * r + 0.6, z), seg=10)
    p.tube('metal', [(x + r * 1.0, Y + r * 1.4, z - length * 0.5 - 0.02), (x + r * 1.2, Y + 0.8, z - length * 0.5 - 0.4)], 0.04, seg=4)
    p.box('amber', (0.5, 0.5, 0.05), (x, Y + r + 0.45, z - length * 0.5 - 0.05), bevel=0.0)


def supply_depot(soviet):
    p = setup(soviet)
    earth(p, 14.0, 12.0, 13 if soviet else 15)
    apron(p, 13.0, 7.0, 0.0, 2.0)
    wall = 'brick' if soviet else 'plaster'
    # warehouse with loading dock
    walls(p, -2.0, -3.1, 9.6, 5.4, 4.0, wall, y=Y)
    p.box('concrete', (9.8, 0.7, 5.5), (-2.0, Y, -3.1), bevel=0.0)
    gable_roof(p, -2.0, Y + 4.0, -3.1, 9.6, 5.4, 1.5, mat='tin' if soviet else 'slate', along='x', over=0.5)
    for dx in (-3.0, 0.0, 3.0):
        roll_door(p, -2.0 + dx, -0.35, 2.2, 2.7, y=Y + 0.95)
    p.box('concrete', (9.6, 0.9, 1.6), (-2.0, Y, 0.45), bevel=0.0)  # loading dock
    steps(p, 3.6, 1.7, 1.2, 4)
    p.box('wood', (9.6, 0.12, 0.2), (-2.0, Y + 1.0, 1.25), bevel=0.0)
    # dock canopy on posts
    p.box('steel', (9.8, 0.14, 2.3), (-2.0, Y + 3.6, 0.6), bevel=0.0)
    for x in (-6.6, -3.2, 0.2, 2.6):
        p.tube('metal', [(x, Y + 0.9, 1.5), (x, Y + 3.6, 1.5)], 0.07, seg=6)
    for x in (-6.4, -2.0, 2.4):
        p.box('accent', (1.6, 0.5, 0.06), (x, Y + 3.02, 1.62), bevel=0.0)
    windows(p, '-z', -2.0, Y + 2.7, -5.8, 4, 2.0, 1.1, 0.9)
    windows(p, '-x', -6.8, Y + 2.3, -3.1, 2, 2.0, 0.9, 0.9)
    chimney(p, -5.4, Y + 4.8, -4.6, 1.5, 0.6)
    # dock goods
    ammo_stack(p, -5.4, 0.6, 3, 1, 3, mat='crate')
    ammo_stack(p, -1.7, 0.5, 2, 1, 2, yaw=6)
    tarp_pile(p, 1.2, 0.6, 1.0, 0.6, 0.7, 4)
    # fuel farm and drum rows
    tank_on_saddles(p, 4.8, -2.8, 1.0, 5.0)
    tank_on_saddles(p, 5.0, 3.6, 0.9, 3.4, mat='paint')
    for i in range(4):
        for j in range(3):
            drum(p, -6.2 + j * 0.64, 3.4 + i * 0.64, y=Y, mat='paint' if (i + j) % 3 else 'rust', r=0.28, h=0.85)
    ammo_stack(p, -2.6, 4.2, 4, 2, 3, mat='ammo')
    ammo_stack(p, 0.4, 4.0, 3, 2, 2, yaw=-8, mat='crate')
    tarp_pile(p, -1.0, 3.2, 0.9, 0.8, 0.8, 9, mat='sand')
    jerrycans(p, 2.4, 4.6, 6, rows=2, yaw=8)
    lamp_with_wire(p, -6.6, 5.2, 4.6)
    lamp_with_wire(p, 6.6, 5.2, 4.6)
    flag_pole(p, 6.2, 0.4, 6.4)
    sandbag_nest(p, -5.2, 5.4, yaw=8)
    wire_posts(p, [((-6.8, -5.8), (6.8, -5.8)), ((-6.8, -5.8), (-6.8, 5.8)), ((6.8, -5.8), (6.8, 5.8))])
    export([p], f"{'Soviet' if soviet else 'German'}Depot", 'Buildings', texture=2048)


# ====================================================================== HOUSE 9 x 8

def house(soviet):
    p = setup(soviet)
    earth(p, 9.0, 8.0, 23 if soviet else 25)
    if soviet:  # two-storey log house, carved frames, plank roof, porch
        p.box('stone', (6.4, 0.7, 5.0), (-0.5, Y, -0.8), bevel=0.0)
        for k in range(9):
            p.box('log', (6.5, 0.46, 5.1), (-0.5, Y + 0.7 + k * 0.5, -0.8), bevel=0.12)
        for sx in (-1, 1):
            for sz in (-1, 1):
                p.cyl('log', 0.22, 5.4, (-0.5 + sx * 3.25, Y + 3.4, -0.8 + sz * 2.55), seg=8)
        gable_roof(p, -0.5, Y + 5.2, -0.8, 6.5, 5.1, 2.2, mat='planks', along='x', over=0.6)
        for x in (-2.7, 1.7):
            p.box('trim', (1.2, 1.5, 0.06), (x, Y + 1.8, 1.8), bevel=0.0)
            windows(p, '+z', x, Y + 1.9, 1.78, 1, 1.0, 0.8, 1.2)
            windows(p, '+z', x, Y + 3.9, 1.78, 1, 1.0, 0.8, 1.2)
        windows(p, '-x', -3.8, Y + 1.9, -0.8, 2, 2.2, 0.8, 1.2)
        windows(p, '+x', 2.8, Y + 1.9, -0.8, 2, 2.2, 0.8, 1.2)
        windows(p, '+x', 2.8, Y + 3.9, -0.8, 2, 2.2, 0.8, 1.2)
        door(p, -0.5, 1.8, 1.0, 2.1, y=Y + 0.1, canopy=False)
        # porch
        p.box('wood', (3.0, 0.2, 1.8), (-0.5, Y + 0.3, 2.6), bevel=0.0)
        for x in (-1.8, 0.8):
            p.cyl('log', 0.12, 2.6, (x, Y + 1.6, 3.3), seg=7)
        p.box('planks', (3.4, 0.12, 2.2), (-0.5, Y + 2.95, 2.6), bevel=0.0)
        gable_roof(p, -0.5, Y + 2.95, 2.7, 3.2, 2.2, 0.8, mat='planks', along='x', over=0.2)
        chimney(p, 1.6, Y + 6.2, -1.6, 2.0, 0.8)
        banner(p, -2.7, Y + 3.2, 1.84, 1.1, 0.8)
    else:  # plastered house, half-hip slate roof, shutters
        p.box('stone', (6.6, 0.9, 5.2), (-0.5, Y, -0.8), bevel=0.0)
        walls(p, -0.5, -0.8, 6.5, 5.1, 5.0, 'plaster', y=Y + 0.1)
        for sx in (-1, 1):
            for k in range(6):
                p.box('stone', (0.5 if k % 2 else 0.38, 0.5, 0.4), (-0.5 + sx * 3.2, Y + 0.7 + k * 0.78, 1.75), bevel=0.0)
        gable_roof(p, -0.5, Y + 5.1, -0.8, 6.5, 5.1, 2.4, mat='slate', along='x', over=0.55)
        p.box('plaster', (1.6, 1.4, 1.0), (-0.5, Y + 5.4, 1.2), bevel=0.0)
        gable_roof(p, -0.5, Y + 6.8, 1.2, 1.6, 1.0, 0.7, mat='slate', along='x', over=0.2)
        windows(p, '+z', -0.5, Y + 5.7, 1.71, 1, 1.0, 0.7, 0.8)
        shuttered_windows(p, '+z', -2.2, Y + 1.8, 1.76, 1, 1.0, 0.9, 1.3)
        shuttered_windows(p, '+z', -2.2, Y + 3.6, 1.76, 1, 1.0, 0.9, 1.3)
        shuttered_windows(p, '+z', 1.4, Y + 1.8, 1.76, 1, 1.0, 0.9, 1.3)
        shuttered_windows(p, '+z', 1.4, Y + 3.6, 1.76, 1, 1.0, 0.9, 1.3)
        shuttered_windows(p, '+x', 2.8, Y + 1.8, -0.8, 2, 2.2, 0.9, 1.3)
        shuttered_windows(p, '+x', 2.8, Y + 3.6, -0.8, 2, 2.2, 0.9, 1.3)
        windows(p, '-x', -3.8, Y + 1.8, -0.8, 2, 2.2, 0.9, 1.3)
        door(p, -0.5, 1.76, 1.0, 2.2, y=Y + 0.25, canopy=True)
        steps(p, -0.5, 2.1, 2.0, 2)
        chimney(p, 1.8, Y + 6.2, -1.8, 2.2, 0.8, mat='plaster')
        banner(p, 2.2, Y + 2.6, 1.78, 0.9, 0.7)
    # garden: fence, woodpile, well, shed, barrel
    for i in range(14):
        p.box('wood', (0.08, 0.75, 0.08), (-4.0 + i * 0.6, Y, 3.7), bevel=0.0)
    p.box('wood', (8.0, 0.07, 0.05), (0.1, Y + 0.55, 3.7), bevel=0.0)
    p.box('wood', (8.0, 0.07, 0.05), (0.1, Y + 0.2, 3.7), bevel=0.0)
    woodpile(p, 3.5, 1.4, 4, 1.1, yaw=90)
    p.cyl('stone', 0.5, 0.7, (3.4, Y + 0.35, -2.8), seg=10)
    for s in (-1, 1):
        p.box('wood', (0.08, 1.4, 0.08), (3.4 + s * 0.5, Y + 0.7, -2.8), bevel=0.0)
    p.box('wood', (1.2, 0.08, 0.7), (3.4, Y + 2.1, -2.8), bevel=0.0)
    drum(p, -3.6, 2.4, y=Y, mat='rust', r=0.26, h=0.75)
    export([p], f"{'Soviet' if soviet else 'German'}House", 'Buildings', texture=2048)


# ====================================================================== PROCESSING PLANT 15 x 13

def silo(p, x, z, r=1.4, h=7.0, cap=True):
    p.cyl('silo', r, h, (x, Y + h / 2, z), seg=18)
    for y in (h * 0.2, h * 0.5, h * 0.8):
        p.cyl('metal', r * 1.03, 0.1, (x, Y + y, z), seg=18)
    p.lathe('metal', [(Y + h + k * 0.12, rr) for k, rr in enumerate((r, r * 0.8, r * 0.5, r * 0.2))], (x, 0, z), seg=18, axis='y')
    p.cyl('metal', 0.2, 0.5, (x, Y + h + 0.75, z), seg=8)
    for k in range(8):  # access ladder
        p.box('metal', (0.5, 0.05, 0.08), (x + r + 0.04, Y + 0.6 + k * (h - 1) / 8, z), bevel=0.0)
    p.box('stone', (r * 2.3, 0.4, r * 2.3), (x, Y, z), bevel=0.0)


def plant(soviet):
    p = setup(soviet)
    earth(p, 15.0, 13.0, 33 if soviet else 35)
    apron(p, 15.0, 7.0, 0.0, 3.0)
    wall = 'brick' if soviet else 'plaster'
    # process hall
    walls(p, -2.4, -3.2, 8.0, 6.0, 4.8, wall, y=Y)
    p.box('stone', (8.1, 0.9, 6.1), (-2.4, Y, -3.2), bevel=0.0)
    gable_roof(p, -2.4, Y + 4.8, -3.2, 8.0, 6.0, 1.9, mat='tin' if soviet else 'slate', along='x', over=0.45)
    for k in range(5):
        p.box('stone', (0.4, 4.8, 0.3), (-6.2 + k * 1.9, Y, -0.05), bevel=0.0)
    windows(p, '+z', -2.4, Y + 2.6, -0.2, 4, 1.8, 0.8, 1.7)
    roll_door(p, -2.4, -0.18, 3.0, 3.0, y=Y + 0.05)
    p.box('trim', (8.0, 0.35, 0.12), (-2.4, Y + 4.0, -0.15), bevel=0.0)
    banner(p, -2.4, Y + 3.2, -0.08, 2.4, 0.5)
    windows(p, '-x', -6.4, Y + 2.7, -3.2, 3, 1.8, 0.8, 1.4)
    windows(p, '-z', -2.4, Y + 2.7, -6.2, 4, 1.8, 0.8, 1.4)
    # stack and tall silos
    smokestack(p, -5.6, -6.0, 13.5)
    silo(p, 3.6, -4.6, 1.5, 7.5)
    silo(p, 6.0, -4.2, 1.2, 6.2)
    silo(p, 4.0, -1.6, 1.1, 5.4)
    # pipe bridge from hall to silos
    p.tube('metal', [(1.6, Y + 4.4, -3.6), (2.4, Y + 5.6, -4.2), (3.6, Y + 5.6, -4.6)], 0.22, seg=8)
    p.tube('metal', [(1.4, Y + 4.0, -2.4), (3.8, Y + 4.0, -2.0), (4.0, Y + 3.6, -1.6)], 0.16, seg=8)
    # vertical storage tanks with catwalk
    for x, z, r in ((-6.0, 1.8, 1.0), (-4.0, 2.4, 1.0)):
        p.cyl('paint', r, 3.2, (x, Y + 1.6, z), seg=16, bevel=0.1)
        for yy in (0.9, 2.3):
            p.cyl('metal', r * 1.04, 0.1, (x, Y + yy, z), seg=16)
        p.cyl('accent', r * 0.66, 0.16, (x, Y + 3.3, z), seg=14)
    p.box('steel', (3.2, 0.1, 0.8), (-5.0, Y + 3.3, 2.1), bevel=0.0)
    # conveyor into the hall
    p.tube('dark', [(0.6, Y + 0.5, 5.2), (0.6, Y + 3.0, 1.7)], 0.3, seg=6)
    for t in (0.1, 0.3, 0.5, 0.7, 0.9):
        y, z = 0.5 + 2.5 * t, 5.2 - 3.5 * t
        p.box('metal', (0.95, 0.07, 0.1), (0.6, Y + y + 0.28, z), bevel=0.0)
        p.box('metal', (0.1, y, 0.1), (0.6, Y, z), bevel=0.0)
    # yard: ore / grain heap, crates, jerrycans, gate house, lamps, fence
    tarp_pile(p, 2.6, 3.8, 1.8, 1.2, 1.5, 5, mat='sand')
    ammo_stack(p, 5.8, 2.4, 3, 2, 2, mat='crate')
    jerrycans(p, 4.4, 5.0, 6, rows=2)
    walls(p, 6.0, 5.2, 2.4, 2.2, 2.6, wall, y=Y, plinth=False)
    gable_roof(p, 6.0, Y + 2.6, 5.2, 2.6, 2.4, 0.7, mat='tin', along='x', over=0.2)
    windows(p, '-x', 4.8, Y + 1.5, 5.2, 1, 1.0, 0.7, 0.7)
    door(p, 6.0, 6.3, 0.9, 1.9, y=Y, canopy=True)
    lamp_with_wire(p, -1.5, 5.4, 5.0)
    lamp_with_wire(p, 3.5, 5.8, 5.0)
    flag_pole(p, -6.4, 4.8, 7.4)
    sandbags(p, [(-3.6, 5.8), (-1.8, 5.8)], rows=3, y=Y)
    wire_posts(p, [((-7.2, -6.2), (7.2, -6.2)), ((-7.2, -6.2), (-7.2, 6.0)), ((7.2, -6.2), (7.2, 6.0))])
    export([p], f"{'Soviet' if soviet else 'German'}Plant", 'Buildings', texture=2048)


BUILD = {
    'SovietBarracks': lambda: barracks(True), 'GermanBarracks': lambda: barracks(False),
    'SovietMotorPool': lambda: war_factory(True), 'GermanMotorPool': lambda: war_factory(False),
    'SovietDepot': lambda: supply_depot(True), 'GermanDepot': lambda: supply_depot(False),
    'SovietHouse': lambda: house(True), 'GermanHouse': lambda: house(False),
    'SovietPlant': lambda: plant(True), 'GermanPlant': lambda: plant(False),
}

if __name__ == '__main__':
    names = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else list(BUILD)
    for n in names:
        BUILD[n]()
