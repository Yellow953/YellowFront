"""T-34/76 model 1943 (hexagonal cast turret), modelled in metres: hull 5.9 m, width 3.0 m, height 2.4 m.
Game coordinates: x right, y up, z forward."""
import math
import os
import sys

sys.path.append(os.path.join(os.path.dirname(__file__), '..'))
import lib  # noqa: E402
from lib import Part, export, reset  # noqa: E402
from parts import gun, mg, antenna  # noqa: E402

reset()
lib.AO_DISTANCE = 0.5
lib.MUD = 1.35
lib.PAINT.update({
    'paint': (0x4d5a33, 'noise', None), 'dark': (0x1d1d1a, 'noise', None), 'metal': (0x55524a, 'noise', None),
    'tyre': (0x1c1b19, 'noise', None), 'wood': (0x6a4b2a, 'slats', (0.12, 0.12)), 'glass': (0x2a3a40, 'noise', None),
    'rust': (0x6a3f26, 'noise', None), 'lamp': (0xb0b09a, 'noise', None), 'cable': (0x3a3731, 'noise', None),
})
hull = Part('body')
box, cyl, prism, tube, loft, lathe = hull.box, hull.cyl, hull.prism, hull.tube, hull.loft, hull.lathe
TX = 1.27  # track centre line


def mirror(pts):
    return pts + [(-x, z) for x, z in reversed(pts)]


# ---- hull: sloped 45 mm armour -------------------------------------------------------------
prism('dark', [(2.5, 0.42), (2.9, 0.62), (-2.8, 0.62), (-2.6, 0.42)], 1.9, bevel=0.02)  # belly
# lower hull sides with inward slope
prism('paint', [(2.95, 0.88), (2.55, 0.46), (-2.75, 0.46), (-2.97, 0.9), (-2.97, 1.5), (-1.3, 1.52), (1.65, 1.5), (2.2, 1.46)],
      2.25, bevel=0.03, taper=lambda y: 0.9 + 0.1 * min(1.0, (y - 0.46) / 1.0))
# upper glacis: 60 degree plate rising to the turret ring
prism('paint', [(2.98, 0.9), (2.2, 1.46), (1.8, 1.55), (1.8, 1.45), (2.6, 0.78)], 2.2, bevel=0.02)
prism('paint', [(2.98, 0.9), (2.9, 0.62), (2.58, 0.48), (2.55, 0.9)], 2.0, bevel=0.02)  # lower nose plate
# rear plate and engine deck
box('paint', (2.2, 0.55, 0.1), (0, 0.92, -2.95), bevel=0.02)
prism('paint', [(-1.3, 1.5), (-2.95, 1.5), (-2.97, 1.38), (-1.3, 1.38)], 2.2, bevel=0.02)
for i in range(7):  # engine deck louvres
    box('dark', (0.95, 0.03, 0.09), (-0.55, 1.52, -1.5 - i * 0.18), bevel=0.0)
    box('dark', (0.95, 0.03, 0.09), (0.55, 1.52, -1.5 - i * 0.18), bevel=0.0)
box('metal', (0.34, 0.05, 0.5), (0, 1.52, -2.55), bevel=0.01)  # filler hatch
box('paint', (1.9, 0.06, 0.34), (0, 1.52, -1.2), bevel=0.01)  # transverse rib
# driver's hatch and MG ball mount on the glacis
cyl('paint', 0.3, 0.08, (-0.5, 1.55, 1.62), seg=14, bevel=0.015)
box('dark', (0.2, 0.05, 0.07), (-0.5, 1.6, 1.82), bevel=0.0)
cyl('dark', 0.14, 0.1, (0.62, 1.2, 2.27), axis='z', seg=10)
cyl('metal', 0.03, 0.5, (0.62, 1.2, 2.55), axis='z', seg=6)  # DT machine gun
box('dark', (0.18, 0.1, 0.08), (0.62, 1.32, 2.17), bevel=0.0)  # armoured visor
# towing eyes and tools on the glacis
for s in (-1, 1):
    tube('metal', [(s * 0.78, 0.7, 2.98), (s * 0.78, 0.66, 3.1), (s * 0.78, 0.52, 3.04), (s * 0.78, 0.52, 2.9)], 0.045, seg=6)
    cyl('lamp', 0.07, 0.04, (s * 0.95, 1.5, 2.1), axis='z', seg=10)  # headlight
    cyl('dark', 0.1, 0.07, (s * 0.95, 1.5, 2.05), axis='z', seg=10)
# spare track links on the glacis
for i in range(5):
    box('metal', (0.34, 0.03, 0.24), (-0.1 + i * 0.0, 1.17 + i * 0.075, 2.27 - i * 0.12), bevel=0.0)

# ---- fenders, fuel tanks, stowage -----------------------------------------------------------
for s in (-1, 1):
    prism('paint', [(2.75, 1.14), (2.55, 1.28), (-2.5, 1.28), (-2.75, 1.14)], 0.7, x=s * TX, bevel=0.02)
    prism('paint', [(3.05, 0.98), (2.75, 1.14), (2.75, 1.08), (3.05, 0.93)], 0.62, x=s * TX, bevel=0.012)  # front mudguard
    box('paint', (0.7, 0.04, 0.28), (s * TX, 1.28, -2.45), bevel=0.01)  # rear mudflap guard
    box('tyre', (0.6, 0.35, 0.04), (s * TX, 0.55, 3.0), bevel=0.0)
    box('tyre', (0.6, 0.3, 0.04), (s * TX, 0.58, -2.78), bevel=0.0)
    # external fuel tanks (right side two long boxes), tool boxes (left)
    if s > 0:
        for z in (-0.4, -1.45):
            cyl('paint', 0.19, 0.95, (s * 1.42, 1.5, z), axis='z', seg=12, bevel=0.02)
            for dz in (-0.3, 0.3):
                box('metal', (0.06, 0.4, 0.05), (s * 1.42, 1.3, z + dz), bevel=0.0)
        box('paint', (0.28, 0.3, 0.6), (s * 1.42, 1.28, 1.8), bevel=0.03)  # sand/tool box
    else:
        for z, ln in ((-0.6, 1.1), (1.6, 0.7)):
            box('paint', (0.32, 0.28, ln), (s * 1.42, 1.28, z), bevel=0.03)
            box('metal', (0.34, 0.03, 0.05), (s * 1.42, 1.5, z), bevel=0.0)
        box('wood', (0.1, 0.18, 1.2), (s * 1.4, 1.3, -1.9), bevel=0.0)  # spare log
    # tow cable along the fender edge
    tube('cable', [(s * 1.58, 1.3, 2.5), (s * 1.6, 1.3, 0.2), (s * 1.6, 1.3, -2.0)], 0.022, seg=5)
    # handrails for tank-riding infantry on the turret sides are added with the turret

# rear: two cylindrical fuel drums on brackets, exhaust, tow hooks, smoke canisters
for x in (-0.62, 0.62):
    cyl('paint', 0.24, 0.62, (x, 1.1, -3.16), axis='x', seg=14, bevel=0.015)
    cyl('metal', 0.255, 0.04, (x - 0.2, 1.1, -3.16), axis='x', seg=14)
    cyl('metal', 0.255, 0.04, (x + 0.2, 1.1, -3.16), axis='x', seg=14)
    tube('metal', [(x - 0.2, 0.85, -3.1), (x - 0.2, 0.76, -3.12), (x + 0.2, 0.76, -3.12), (x + 0.2, 0.85, -3.1)], 0.02, seg=4)
for x in (-0.95, 0.95):
    cyl('rust', 0.1, 0.6, (x, 1.35, -3.15), axis='z', seg=8)  # armoured exhaust pipe
    cyl('dark', 0.12, 0.08, (x, 1.35, -3.46), axis='z', seg=8)
cyl('paint', 0.09, 0.24, (-1.05, 1.1, -3.1), axis='x', seg=8)  # smoke canister
cyl('paint', 0.09, 0.24, (1.05, 1.1, -3.1), axis='x', seg=8)
for s in (-1, 1):
    tube('metal', [(s * 0.9, 0.7, -2.98), (s * 0.9, 0.66, -3.12), (s * 0.9, 0.52, -3.08), (s * 0.9, 0.52, -2.94)], 0.045, seg=6)
box('accent', (0.9, 0.012, 0.5), (0, 1.535, -1.95), bevel=0.0)  # engine deck recognition panel


# ---- running gear: Christie suspension, 5 large road wheels ---------------------------------
def road_wheel(s, z, y, r, w=0.2):
    cx = s * (TX - 0.04)
    lathe('tyre', [(-w / 2, r - 0.07), (-w / 2, r - 0.01), (-w / 2 + 0.02, r), (w / 2 - 0.02, r), (w / 2, r - 0.01), (w / 2, r - 0.07)], (cx - 0.09, y, z), seg=18)
    lathe('tyre', [(-w / 2, r - 0.07), (-w / 2, r - 0.01), (-w / 2 + 0.02, r), (w / 2 - 0.02, r), (w / 2, r - 0.01), (w / 2, r - 0.07)], (cx + 0.09, y, z), seg=18)
    cyl('paint', r - 0.06, 0.06, (cx, y, z), axis='x', seg=18)
    cyl('metal', r * 0.3, 0.2, (cx + s * 0.02, y, z), axis='x', seg=10)
    for k in range(6):  # lightening holes
        a = k * math.tau / 6
        cyl('dark', r * 0.11, 0.07, (cx + s * 0.02, y + r * 0.58 * math.cos(a), z + r * 0.58 * math.sin(a)), axis='x', seg=8)


ROAD = [2.1 - i * 1.0 for i in range(5)]
lib_tracks_args = dict(x=TX, width=0.5, road=ROAD, road_r=0.4, idler=(2.85, 0.5, 0.36), sprocket=(-2.82, 0.62, 0.36), pitch=0.17, road_mat='paint', top_y=1.1)
from parts import tracks  # noqa: E402
tracks(hull, **lib_tracks_args)
for s in (-1, 1):
    for z in ROAD:
        road_wheel(s, z, 0.47, 0.4)
        # suspension arm to the hull side
        box('dark', (0.12, 0.1, 0.3), (s * 1.0, 0.75, z), bevel=0.0)
    # sprocket with teeth
    for k in range(14):
        a = k * math.tau / 14
        pts = [(-2.82 + r * math.sin(a + d), 0.62 + r * math.cos(a + d)) for d, r in ((-0.1, 0.33), (0.1, 0.33), (0.05, 0.43), (-0.05, 0.43))]
        prism('metal', pts, 0.07, x=s * (TX + 0.12), bevel=0.0)
    cyl('metal', 0.12, 0.2, (s * (TX + 0.13), 0.62, -2.82), axis='x', seg=8)
    cyl('metal', 0.12, 0.2, (s * (TX + 0.13), 0.5, 2.85), axis='x', seg=8)  # idler hub

# ---- turret (hexagonal cast, model 1943) -------------------------------------------------------
turret = Part('turret', origin=(0, 1.55, 0.35))
tbox, tcyl, tprism, ttube, tloft, tlathe = turret.box, turret.cyl, turret.prism, turret.tube, turret.loft, turret.lathe
tcyl('dark', 0.95, 0.1, (0, 1.58, 0.35), seg=28)  # turret ring
low = mirror([(0.46, 1.32), (0.98, 0.68), (1.04, 0.0), (0.82, -0.62), (0.4, -0.92)])
mid = mirror([(0.44, 1.3), (0.98, 0.7), (1.08, 0.0), (0.84, -0.66), (0.42, -0.96)])
top = mirror([(0.40, 1.08), (0.80, 0.55), (0.86, 0.0), (0.68, -0.52), (0.36, -0.76)])
tloft('paint', low, 1.55, mid, 1.78, bevel=0.02)
tloft('paint', mid, 1.78, top, 2.06, bevel=0.02)
# bustle and roof plate
tprism('paint', [(-0.7, 1.62), (-0.92, 1.7), (-1.1, 1.9), (-1.0, 2.0), (-0.7, 2.0)], 1.15, bevel=0.03)
tbox('paint', (1.55, 0.06, 1.7), (0, 2.06, 0.1), bevel=0.01)
# mantlet and F-34 76.2 mm gun
GY = 1.85
tbox('paint', (0.62, 0.42, 0.34), (0, GY - 0.22, 1.18), bevel=0.07)
tcyl('paint', 0.17, 0.3, (0, GY, 1.4), axis='z', seg=14, bevel=0.02)
gun(turret, GY, 1.4, 4.1, 0.065, mat='metal', sleeves=4)
tcyl('dark', 0.1, 0.06, (0, GY, 4.1), axis='z', seg=10)
tcyl('tyre', 0.04, 0.02, (0, GY, 4.13), axis='z', seg=8)
tbox('dark', (0.14, 0.14, 0.16), (0.26, GY - 0.04, 1.12), bevel=0.02)  # co-axial MG
tcyl('metal', 0.022, 0.3, (0.26, GY - 0.02, 1.3), axis='z', seg=6)
tbox('glass', (0.1, 0.09, 0.02), (-0.3, GY + 0.06, 1.2), bevel=0.0)  # sight
# hatches: commander (left, large round) and loader (right)
tcyl('paint', 0.3, 0.09, (-0.38, 2.08, -0.12), seg=16, bevel=0.015)
tcyl('metal', 0.32, 0.03, (-0.38, 2.12, -0.12), seg=16)
tbox('metal', (0.08, 0.05, 0.12), (-0.38, 2.15, 0.05), bevel=0.0)
tcyl('paint', 0.27, 0.09, (0.4, 2.08, -0.14), seg=16, bevel=0.015)
tcyl('metal', 0.29, 0.03, (0.4, 2.12, -0.14), seg=16)
tbox('dark', (0.18, 0.12, 0.1), (0.0, 2.1, 0.55), bevel=0.01)  # periscope
tbox('glass', (0.14, 0.02, 0.02), (0.0, 2.17, 0.6), bevel=0.0)
tcyl('metal', 0.1, 0.08, (0.0, 2.1, -0.55), seg=10)  # ventilator
tcyl('dark', 0.12, 0.04, (0.0, 2.17, -0.55), seg=10)
tbox('accent', (0.6, 0.012, 0.5), (0.02, 2.095, -0.62), bevel=0.0)  # roof recognition panel
tbox('accent', (0.012, 0.2, 0.4), (1.095, 1.78, 0.25), bevel=0.0)  # side marking
tbox('accent', (0.012, 0.2, 0.4), (-1.095, 1.78, 0.25), bevel=0.0)
# handrails for tank riders
for s in (-1, 1):
    ttube('metal', [(s * 1.02, 1.85, -0.6), (s * 1.14, 1.98, -0.55), (s * 1.17, 1.98, 0.5), (s * 1.1, 1.9, 0.75)], 0.022, seg=5)
    for z in (-0.5, 0.45):
        ttube('metal', [(s * 1.02 + s * 0.04, 1.8, z), (s * 1.16, 1.97, z)], 0.02, seg=4)
# rear antenna
tcyl('dark', 0.05, 0.1, (0.5, 2.1, -0.75), seg=8)
ttube('tyre', [(0.5, 2.15, -0.75), (0.51, 2.7, -0.82), (0.52, 3.05, -0.95)], 0.012, seg=4)

export([hull, turret], 'SovietT34', 'Units', texture=1536, muzzle=(0, GY, 4.15))
