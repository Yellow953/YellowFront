"""Panzer IV Ausf. H (1943), metres: hull 5.9 m, width 2.9 m (3.3 m with Schuerzen), height 2.7 m."""
import math
import os
import sys

sys.path.append(os.path.join(os.path.dirname(__file__), '..'))
import lib  # noqa: E402
from lib import Part, export, reset  # noqa: E402
from parts import gun, tracks  # noqa: E402

reset()
lib.AO_DISTANCE = 0.5
lib.MUD = 1.35
lib.PAINT.update({
    'paint': (0xa38f5c, 'camo', ((0x5a6136, 0x75492f, 0xa38f5c), 0.85, False)), 'dark': (0x1b1b1a, 'noise', None), 'metal': (0x4e4c47, 'noise', None),
    'tyre': (0x1b1a18, 'noise', None), 'wood': (0x6a4b2a, 'slats', (0.12, 0.12)), 'glass': (0x2a3a40, 'noise', None),
    'rust': (0x6a3f26, 'noise', None), 'lamp': (0xb0b09a, 'noise', None), 'skirt': (0x978353, 'camo', ((0x565c34, 0x6f452d, 0x978353), 0.7, False)),
    'cable': (0x37342e, 'noise', None),
})
hull = Part('body')
box, cyl, prism, tube, loft, lathe = hull.box, hull.cyl, hull.prism, hull.tube, hull.loft, hull.lathe
TX = 1.24


def mirror(pts):
    return pts + [(-x, z) for x, z in reversed(pts)]


# ---- hull -----------------------------------------------------------------------------------
prism('dark', [(2.7, 0.44), (2.9, 0.62), (-2.8, 0.62), (-2.7, 0.44)], 2.0, bevel=0.02)
prism('paint', [(2.95, 0.92), (2.7, 0.46), (-2.7, 0.46), (-3.0, 0.9), (-3.0, 1.38), (-2.2, 1.4), (-1.5, 1.62), (2.1, 1.64), (2.95, 1.22)],
      2.5, bevel=0.035)
box('paint', (2.5, 0.35, 0.06), (0, 0.95, 3.0), bevel=0.01)  # front nose plate
# superstructure sides (full width over the tracks)
box('paint', (2.5, 0.3, 3.3), (0, 1.62, 0.55), bevel=0.04)
# driver's visor and bow MG
box('dark', (0.42, 0.16, 0.08), (-0.62, 1.42, 2.55), bevel=0.01)
box('glass', (0.34, 0.07, 0.02), (-0.62, 1.47, 2.6), bevel=0.0)
cyl('dark', 0.13, 0.12, (0.62, 1.4, 2.52), axis='z', seg=10)
cyl('metal', 0.028, 0.4, (0.62, 1.4, 2.75), axis='z', seg=6)
# spare track links on the glacis
for i in range(6):
    box('metal', (0.36, 0.035, 0.2), (0.0, 1.32 + i * 0.0, 2.7 - i * 0.0), bevel=0.0) if False else None
for i in range(4):
    box('metal', (0.36, 0.03, 0.26), (0.0, 1.55 + i * 0.01, 2.2 - i * 0.28), bevel=0.0)
# engine deck with hatches and grilles
box('paint', (2.1, 0.05, 1.3), (0, 1.62, -2.1), bevel=0.01)
for x in (-0.55, 0.55):
    box('dark', (0.7, 0.03, 0.95), (x, 1.66, -2.1), bevel=0.0)
    for i in range(7):
        box('paint', (0.68, 0.03, 0.05), (x, 1.69, -2.5 + i * 0.14), bevel=0.0)
box('paint', (0.5, 0.06, 0.4), (0, 1.68, -1.15), bevel=0.01)
# rear plate, muffler, tow hooks
box('paint', (2.3, 0.55, 0.1), (0, 0.95, -3.05), bevel=0.02)
cyl('rust', 0.17, 1.4, (0.0, 1.05, -3.25), axis='x', seg=12)
tube('metal', [(-0.7, 1.05, -3.12), (-0.7, 1.05, -3.25)], 0.05, seg=6)
for x in (-0.55, 0.55):
    tube('metal', [(x, 0.7, -3.05), (x, 0.66, -3.2), (x, 0.52, -3.15), (x, 0.52, -3.0)], 0.045, seg=6)
    tube('metal', [(x, 0.75, 3.0), (x, 0.7, 3.14), (x, 0.55, 3.08), (x, 0.55, 2.95)], 0.045, seg=6)
box('accent', (0.8, 0.012, 0.45), (0, 1.675, -1.15), bevel=0.0)

# ---- fenders and stowage ----------------------------------------------------------------------
for s in (-1, 1):
    prism('paint', [(2.9, 1.22), (2.7, 1.3), (-2.6, 1.3), (-2.9, 1.2)], 0.62, x=s * 1.22, bevel=0.02)
    prism('paint', [(3.2, 1.02), (2.9, 1.22), (2.9, 1.16), (3.2, 0.97)], 0.55, x=s * 1.2, bevel=0.012)  # front mudguard
    box('tyre', (0.55, 0.3, 0.04), (s * 1.2, 0.55, 3.18), bevel=0.0)
    if s > 0:
        box('paint', (0.32, 0.3, 0.9), (s * 1.28, 1.3, -0.9), bevel=0.03)  # tool box
        box('wood', (0.1, 0.12, 1.2), (s * 1.2, 1.3, 1.4), bevel=0.0)
        box('metal', (0.3, 0.08, 0.5), (s * 1.28, 1.3, 2.1), bevel=0.01)  # jack
    else:
        box('paint', (0.32, 0.28, 1.1), (s * 1.28, 1.3, -1.2), bevel=0.03)
        cyl('metal', 0.11, 0.5, (s * 1.25, 1.42, 1.0), axis='z', seg=8)  # fire extinguisher
        cyl('lamp', 0.08, 0.05, (s * 1.0, 1.4, 2.7), axis='z', seg=10)  # Notek-style lamp
        cyl('dark', 0.1, 0.07, (s * 1.0, 1.4, 2.66), axis='z', seg=10)
    tube('cable', [(s * 1.4, 1.34, 2.3), (s * 1.45, 1.34, 0.0), (s * 1.4, 1.34, -2.3)], 0.02, seg=5)

# ---- Schuerzen: hanging side skirts, segmented -------------------------------------------------
for s in (-1, 1):
    tube('metal', [(s * 1.62, 1.5, 2.45), (s * 1.62, 1.5, -2.55)], 0.022, seg=5)  # rail
    for i in range(8):
        z1 = 2.45 - i * 0.64
        box('skirt', (0.03, 0.78 - (0.06 if i % 3 == 1 else 0), 0.61), (s * 1.62, 0.72 + (0.06 if i % 3 == 1 else 0), z1 - 0.31), bevel=0.012)
        box('metal', (0.05, 0.04, 0.06), (s * 1.6, 1.46, z1 - 0.31), bevel=0.0)
        box('metal', (0.045, 0.04, 0.06), (s * 1.6, 0.74, z1 - 0.31), bevel=0.0)
    box('accent', (0.014, 0.22, 0.5), (s * 1.64, 1.0, 0.3), bevel=0.0)  # team marking on the skirt

# ---- running gear: 8 small road wheels in bogies, 4 return rollers ------------------------------
ROAD = [2.05, 1.52, 0.78, 0.25, -0.5, -1.03, -1.77, -2.3]
tracks(hull, x=TX, width=0.4, road=ROAD, road_r=0.24, idler=(-2.85, 0.5, 0.34), sprocket=(2.78, 0.58, 0.36), pitch=0.15, road_mat='paint', top_y=1.0)
for s in (-1, 1):
    for z in ROAD:
        cyl('metal', 0.09, 0.14, (s * (TX + 0.16), 0.31, z), axis='x', seg=8)  # wheel hub caps
    for z in (1.9, 0.5, -0.9, -2.0):
        cyl('metal', 0.12, 0.12, (s * (TX + 0.04), 1.03, z), axis='x', seg=10)  # return rollers
        cyl('tyre', 0.125, 0.04, (s * (TX + 0.08), 1.03, z), axis='x', seg=10)
    for z in (1.78, 0.5, -0.75, -2.03):  # bogie leaf springs
        prism('dark', [(z - 0.55, 0.62), (z + 0.55, 0.62), (z + 0.5, 0.67), (z - 0.5, 0.67)], 0.1, x=s * (TX + 0.18), bevel=0.0)
    for k in range(14):  # sprocket teeth at the front
        a = k * math.tau / 14
        pts = [(2.78 + r * math.sin(a + d), 0.58 + r * math.cos(a + d)) for d, r in ((-0.1, 0.34), (0.1, 0.34), (0.05, 0.43), (-0.05, 0.43))]
        prism('metal', pts, 0.07, x=s * (TX + 0.13), bevel=0.0)
    cyl('metal', 0.14, 0.18, (s * (TX + 0.15), 0.58, 2.78), axis='x', seg=8)
    cyl('metal', 0.13, 0.18, (s * (TX + 0.15), 0.5, -2.85), axis='x', seg=8)

# ---- turret --------------------------------------------------------------------------------
# (flak.py runs this file with HULL_ONLY to put its own turret on the same hull)
if not globals().get('HULL_ONLY'):
    turret = Part('turret', origin=(0, 1.77, 0.25))
    tbox, tcyl, tprism, ttube, tloft = turret.box, turret.cyl, turret.prism, turret.tube, turret.loft
    tcyl('dark', 0.9, 0.1, (0, 1.8, 0.25), seg=28)
    low = mirror([(0.62, 1.2), (1.0, 0.85), (1.02, -0.5), (0.7, -0.88)])
    mid = mirror([(0.62, 1.2), (1.0, 0.85), (1.02, -0.5), (0.7, -0.88)])
    top = mirror([(0.56, 1.05), (0.88, 0.76), (0.92, -0.45), (0.62, -0.78)])
    tloft('paint', low, 1.77, mid, 2.0, bevel=0.025)
    tloft('paint', mid, 2.0, top, 2.25, bevel=0.025)
    tbox('paint', (1.72, 0.07, 1.55), (0, 2.25, 0.12), bevel=0.01)
    tbox('paint', (1.5, 0.5, 0.45), (0, 1.8, -1.0), bevel=0.05)  # stowage bin
    tbox('metal', (1.4, 0.03, 0.1), (0, 2.3, -1.1), bevel=0.0)
    # mantlet (Saukopf-ish) and KwK 40 L/48
    GY = 2.02
    tbox('paint', (0.7, 0.46, 0.3), (0, GY - 0.23, 1.15), bevel=0.09)
    tcyl('paint', 0.19, 0.32, (0, GY, 1.28), axis='z', seg=14, bevel=0.03)
    gun(turret, GY, 1.3, 3.95, 0.062, mat='metal', sleeves=3)
    tbox('metal', (0.2, 0.2, 0.28), (0, GY - 0.1, 3.93), bevel=0.04)  # double-baffle muzzle brake
    tbox('metal', (0.2, 0.2, 0.22), (0, GY - 0.1, 4.15), bevel=0.04)
    for z in (3.93, 4.15):
        tbox('dark', (0.22, 0.1, 0.04), (0, GY - 0.05, z), bevel=0.0)
    tbox('dark', (0.12, 0.12, 0.14), (0.26, GY - 0.04, 1.1), bevel=0.02)  # co-axial MG
    tcyl('metal', 0.02, 0.25, (0.26, GY - 0.02, 1.28), axis='z', seg=6)
    tbox('glass', (0.1, 0.09, 0.02), (-0.28, GY + 0.04, 1.1), bevel=0.0)
    # commander's cupola with five vision slits
    tcyl('paint', 0.36, 0.26, (-0.28, 2.38, -0.42), seg=18, bevel=0.025)
    for k in range(5):
        a = (k - 2) * 0.62 + math.pi
        tbox('dark', (0.1, 0.08, 0.05), (-0.28 + 0.36 * math.sin(a), 2.4, -0.42 + 0.36 * math.cos(a)), bevel=0.0)
    tcyl('paint', 0.3, 0.05, (-0.28, 2.65, -0.42), seg=18, bevel=0.01)
    tbox('metal', (0.08, 0.06, 0.12), (-0.28, 2.7, -0.2), bevel=0.0)
    # side hatches with vision slit, loader hatch, ventilator
    for s in (-1, 1):
        tbox('paint', (0.04, 0.46, 0.55), (s * 1.0, 1.82, 0.05), bevel=0.01)
        tbox('dark', (0.045, 0.05, 0.18), (s * 1.0, 2.1, 0.05), bevel=0.0)
        tbox('metal', (0.05, 0.05, 0.06), (s * 1.0, 1.98, -0.1), bevel=0.0)
    tcyl('paint', 0.27, 0.07, (0.5, 2.3, -0.1), seg=16, bevel=0.015)
    tcyl('metal', 0.1, 0.1, (0.1, 2.31, 0.5), seg=10)
    tcyl('dark', 0.12, 0.04, (0.1, 2.37, 0.5), seg=10)
    tbox('accent', (0.7, 0.012, 0.5), (0.35, 2.325, -0.55), bevel=0.0)  # roof recognition panel
    # Turmschuerzen: thin skirts hanging from the turret sides and rear
    for s in (-1, 1):
        tbox('skirt', (0.03, 0.55, 1.5), (s * 1.12, 1.62, 0.05), bevel=0.01)
        tbox('metal', (0.06, 0.04, 1.4), (s * 1.1, 2.14, 0.05), bevel=0.0)
    tbox('skirt', (1.7, 0.5, 0.03), (0, 1.63, -1.32), bevel=0.01)
    # antenna
    tcyl('dark', 0.05, 0.1, (0.7, 2.3, -0.85), seg=8)
    ttube('tyre', [(0.7, 2.35, -0.85), (0.71, 3.0, -0.9), (0.72, 3.4, -1.0)], 0.012, seg=4)

    export([hull, turret], 'GermanPz4', 'Units', texture=1536, muzzle=(0, GY, 4.3))
