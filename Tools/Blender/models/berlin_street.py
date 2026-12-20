"""Berlin street kit from the same trim sheets as the tenement: paving + kerb modules, tram track, overhead-wire poles, lamp posts (straight, bent),
U-Bahn entrance, barricades (rubble, anti-tank), burnt tram / car wrecks, craters in the paving, shattered linden stumps, rubble piles and mountains.
Each piece exports to Tools/Blender/staging/berlin as BerlinStreet_<Name>.fbx (origin = ground centre, front = +z).
Run: Blender -b --python Tools/Blender/models/berlin_street.py -- [Name ...] [--preview]   (no names = all)
"""
import math
import os
import random
import sys

sys.path.append(os.path.join(os.path.dirname(__file__), '..'))
sys.path.append(os.path.dirname(__file__))
import bpy  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402
import lib  # noqa: E402
import yf_kit as yk  # noqa: E402
import berlin_tenement as bt  # noqa: E402  (rigid-body helpers, rubble chunk sets, swing/gtrans)
bt.RUBBLE_BEVEL = False


def tr(ox, oz, oy=0.0):
    return lambda v: (v[0] + ox, v[1] + oy, v[2] + oz)


def tmul(ox, oz):
    return Matrix.Translation(lib.pt(ox, 0.0, oz))


def new(seed):
    return yk.Kit(seed=seed)


# ------------------------------------------------------------------ landmarks
def reichstag(k, at=(0, 0)):
    """The Reichstag after three weeks of shelling, 24 x 15 m footprint: sandstone block, four corner towers, a pillared portico on +z and the dome
    reduced to a bare iron rib cage over a broken drum. Origin = ground centre of the footprint, front = +z."""
    k.tmat = tr(*at)
    W, D = 24.0, 15.0
    k.box('t:stucco_grey', (W, 4.0, D), (0, 0, 0), bevel=0.0, tile=3.0)
    k.box('t:stucco_grey', (W - 1.0, 5.0, D - 1.0), (0, 4.0, 0), bevel=0.0, tile=3.0)
    k.box('u:stucco_trim', (W + 0.6, 0.5, D + 0.6), (0, 9.0, 0), bevel=0.0)
    k.box('t:stucco_grey', (W - 1.5, 4.5, D - 1.5), (0, 9.5, 0), bevel=0.0, tile=3.0)
    for sx in (-1, 1):
        for sz in (-1, 1):
            k.box('t:stucco_grey', (4.2, 12.5, 4.2), (sx * (W / 2 - 1.2), 0, sz * (D / 2 - 1.2)), bevel=0.0, tile=3.0)
            k.box('u:stucco_trim', (4.8, 0.6, 4.8), (sx * (W / 2 - 1.2), 12.5, sz * (D / 2 - 1.2)), bevel=0.0)
            k.box('u:brick', (3.4, 1.8 + 1.2 * (sx > 0), 3.4), (sx * (W / 2 - 1.2), 13.1, sz * (D / 2 - 1.2)), bevel=0.0)      # broken tower tops
    # portico: six columns, entablature, a flat pediment slab
    for i in range(6):
        k.cyl('u:concrete', 0.55, 9.0, (-5.5 + i * 2.2, 0.0, D / 2 + 1.6), seg=12)
    k.box('u:stucco_trim', (13.6, 1.2, 2.6), (0, 9.0, D / 2 + 0.9), bevel=0.0)
    k.box('t:stucco_grey', (13.0, 1.8, 1.0), (0, 10.2, D / 2 + 0.7), bevel=0.0, taper=0.6)
    k.box('u:concrete', (14.5, 0.5, 3.4), (0, -0.3, D / 2 + 1.7), bevel=0.0)
    # window rows
    for face, (nx, nz) in (('f', (0, 1)), ('b', (0, -1))):
        for row, y0 in enumerate((1.0, 4.6, 9.9)):
            for i in range(9):
                x = -9.6 + i * 2.4
                z = (D / 2 + 0.03) * nz
                k.quad('u:void', (x - 0.55, y0, z), (x + 0.55, y0, z), (x + 0.55, y0 + 2.2, z), (x - 0.55, y0 + 2.2, z), up_hint=(0, 0, nz))
    for sx in (-1, 1):
        for row, y0 in enumerate((1.0, 4.6, 9.9)):
            for i in range(5):
                z = -5.0 + i * 2.5
                x = (W / 2 + 0.03) * sx
                k.quad('u:void', (x, y0, z - 0.55), (x, y0, z + 0.55), (x, y0 + 2.2, z + 0.55), (x, y0 + 2.2, z - 0.55), up_hint=(sx, 0, 0))
    # dome: drum, then a bare rib cage, bent and half gone
    k.cyl('t:stucco_grey', 5.8, 6.0, (0, 14.0, 0), seg=20)
    k.cyl('u:stucco_trim', 6.2, 0.5, (0, 20.0, 0), seg=20)
    rng = k.rng
    for i in range(10):
        a = math.tau * i / 10
        pts = []
        for j in range(6):
            t = j / 5.0
            r = 5.6 * math.cos(t * 1.25)
            y = 20.4 + 8.5 * math.sin(t * 1.25) * (0.6 if (i in (2, 3, 7)) else 1.0) * (1.0 - 0.25 * rng.random())
            pts.append((math.cos(a) * r, y, math.sin(a) * r))
        for j in range(5):
            if i in (3, 4) and j >= 3:
                continue
            k.beam('u:iron', pts[j], pts[j + 1], 0.22, 0.22, 0.0)
    for j in range(1, 5):
        r = 5.6 * math.cos(j / 5.0 * 1.25)
        y = 20.4 + 8.5 * math.sin(j / 5.0 * 1.25)
        for i in range(10):
            a0, a1 = math.tau * i / 10, math.tau * (i + 1) / 10
            if j > 2 and i in (3, 4):
                continue
            k.beam('u:iron', (math.cos(a0) * r, y, math.sin(a0) * r), (math.cos(a1) * r, y, math.sin(a1) * r), 0.16, 0.16, 0.0)
    # rubble fallen from the north-west corner and the front steps
    k.blob('u:rubble', (-W / 2 - 1.5, 1.0, -2.0), (4.0, 1.6, 3.6), seg=9, rings=4, jitter=0.35)
    k.blob('u:rubble', (W / 2 + 1.0, 0.8, 3.0), (3.0, 1.2, 2.6), seg=9, rings=4, jitter=0.35)
    k.tmat = None


def flak_tower(k, at=(0, 0)):
    """A Flakturm for the skyline: a 40 m grey concrete block with a gun platform at each corner, seen only from far away. Origin = ground centre."""
    k.tmat = tr(*at)
    S = 36.0
    k.box('u:concrete', (S, 34.0, S), (0, 0, 0), bevel=0.0, tile=6.0)
    k.box('u:concrete', (S + 2.0, 1.6, S + 2.0), (0, 34.0, 0), bevel=0.0, tile=6.0)
    for sx in (-1, 1):
        for sz in (-1, 1):
            c = (sx * (S / 2 - 1.0), 35.6, sz * (S / 2 - 1.0))
            k.cyl('u:concrete', 5.2, 2.4, c, seg=14)
            k.cyl('u:iron', 1.0, 1.0, (c[0], c[1] + 2.4, c[2]), seg=8)
            for d in (-1, 1):
                k.beam('u:iron', (c[0] + d * 0.5, c[1] + 3.2, c[2]), (c[0] + d * 0.5 + sx * 5.0, c[1] + 6.2, c[2] + sz * 5.0), 0.3, 0.3, 0.0)
    for i in range(6):
        for j in range(3):
            k.quad('u:void', (-S / 2 + 4 + i * 5.4, 5 + j * 9, S / 2 + 0.05), (-S / 2 + 6 + i * 5.4, 5 + j * 9, S / 2 + 0.05), (-S / 2 + 6 + i * 5.4, 7.2 + j * 9, S / 2 + 0.05), (-S / 2 + 4 + i * 5.4, 7.2 + j * 9, S / 2 + 0.05), up_hint=(0, 0, 1))
    k.tmat = None


# ------------------------------------------------------------------ paving modules
def kerb(k, at=(0, 0)):
    k.tmat = tr(*at)
    for i in range(2):
        k.box('u:concrete', (2.0, 0.18, 0.26), (-1.0 + i * 2.0, 0.0, 0.0), bevel=0.02)
        k.box('u:concrete', (1.99, 0.07, 0.34), (-1.0 + i * 2.0, 0.0, -0.04), bevel=0.01) if False else None
    k.tmat = None


def kerb_corner(k, at=(0, 0), r=3.0):
    k.tmat = tr(*at)
    n = 8
    for i in range(n):
        a0, a1 = math.radians(i * 90 / n), math.radians((i + 1) * 90 / n)
        am = (a0 + a1) / 2
        L = r * (a1 - a0) * 1.02
        k.box('u:concrete', (L, 0.18, 0.26), (math.cos(am) * r, 0.0, math.sin(am) * r), yaw=-math.degrees(am) + 90, bevel=0.02)
    k.tmat = None


def sidewalk(k, at=(0, 0), broken=False, size=4.0):
    k.tmat = tr(*at)
    if not broken:
        k.box('t:sidewalk', (size, 0.16, size), (0, 0, 0), bevel=0.02, tile=3.2)
        k.box('u:concrete', (size, 0.18, 0.26), (0, 0, -size / 2 + 0.13), bevel=0.02)
    else:
        n = 2
        s2 = size / n
        for i in range(n):
            for j in range(n):
                tilt = k.r(-0.25, 0.25)
                lift = k.r(0.0, 0.22)
                k.box('t:sidewalk', (s2 - 0.04, 0.16, s2 - 0.04), (-size / 2 + s2 * (i + 0.5), lift - 0.06, -size / 2 + s2 * (j + 0.5)), bevel=0.02, tilt=tilt, tile=3.2, yaw=k.r(-6, 6))
        for _ in range(7):
            k.box('t:cobble', (k.r(0.3, 0.6), 0.1, k.r(0.2, 0.4)), (k.r(-1.8, 1.8), 0.12, k.r(-1.8, 1.8)), yaw=k.r(0, 360), bevel=0.02, tile=2.4)
    k.tmat = None


def tram_track(k, at=(0, 0), torn=False, length=4.0):
    """Setts road strip with two embedded rails (standard gauge) and tie plates."""
    k.tmat = tr(*at)
    k.box('t:cobble', (3.4, 0.07, length), (0, 0, 0), bevel=0.01, tile=2.4)
    for sx in (-0.7175, 0.7175):
        k.box('u:iron', (0.075, 0.16, length), (sx, 0.04, 0), bevel=0.012)
        k.box('u:iron', (0.2, 0.03, length), (sx, 0.04, 0), bevel=0.0)
        k.box('u:concrete', (0.24, 0.04, length), (sx, 0.06, 0), bevel=0.0) if False else None
    for z in [-length / 2 + 0.5 + i * 1.0 for i in range(int(length))]:
        k.box('u:iron', (1.6, 0.03, 0.16), (0, 0.07, z), bevel=0.0)
    if torn:   # the rails are lifted and bent where a shell hit
        k.tmat = lambda v: (v[0] + at[0], v[1], v[2] + at[1])
        for sx in (-0.7175, 0.7175):
            k.beam('u:iron', (sx, 0.12, -0.2), (sx + k.r(-0.15, 0.15), 0.9, 0.9), 0.08, 0.16, 0.01)
        for _ in range(6):
            k.box('t:cobble', (0.4, 0.1, 0.3), (k.r(-1.5, 1.5), 0.0, k.r(-1.8, 1.8)), yaw=k.r(0, 360), tilt=k.r(-0.1, 0.1), bevel=0.02, tile=2.4)
    k.tmat = None


# ------------------------------------------------------------------ poles and lamps
def wire_pole(k, at=(0, 0), bent=False):
    k.tmat = tr(*at)
    if bent:
        k.tmat = lambda v, at=at: (lambda M: (M[0] + at[0], M[1], M[2] + at[1]))(bt.gtrans(bt.swing((0, 0, 0), (1, 0, 0), 16))(v))
    k.box('u:concrete', (0.7, 0.4, 0.7), (0, 0, 0), bevel=0.03)
    k.cyl('u:iron', 0.16, 6.7, (0, 0.4, 0), seg=10, r2=0.09, bevel=0.0)
    k.cyl('u:iron', 0.2, 0.18, (0, 0.4, 0), seg=10)
    # bracket arm over the track (rope-and-bracket suspension)
    k.beam('u:iron', (0, 6.3, 0), (2.4, 6.3, 0), 0.07, 0.07, 0.0)
    k.beam('u:iron', (0, 5.4, 0), (2.4, 6.2, 0), 0.05, 0.05, 0.0)
    k.cyl('u:concrete', 0.05, 0.3, (2.4, 6.0, 0), seg=6)
    k.wire('u:iron', (2.4, 6.0, 0), (2.4, 6.1 if not bent else 5.0, 9.0), sag=0.15 if not bent else 0.9, r=0.013, n=5)
    k.wire('u:iron', (2.4, 6.0, 0), (2.4, 6.1 if not bent else 5.5, -9.0), sag=0.15, r=0.013, n=5)
    k.tmat = None


def lamp(k, at=(0, 0), bent=False):
    if bent:
        k.tmat = lambda v, at=at: (lambda M: (M[0] + at[0], M[1], M[2] + at[1]))(bt.gtrans(bt.swing((0, 0, 0), (1, 0, 0), 22))(v))
    else:
        k.tmat = tr(*at)
    k.cyl('u:iron', 0.24, 0.9, (0, 0, 0), seg=10, r2=0.13)
    k.cyl('u:iron', 0.085, 4.2, (0, 0.9, 0), seg=10, r2=0.06)
    k.cyl('u:iron', 0.14, 0.16, (0, 3.0, 0), seg=10)
    k.beam('u:iron', (0, 5.0, 0), (0.7, 5.25, 0), 0.06, 0.06, 0.0)
    k.beam('u:iron', (0.7, 5.25, 0), (1.05, 5.1, 0), 0.05, 0.05, 0.0)
    if not bent:
        k.cyl('u:glass', 0.2, 0.5, (1.05, 4.6, 0), seg=6, r2=0.26)
        k.cyl('u:iron', 0.3, 0.1, (1.05, 5.1, 0), seg=6, r2=0.1)
    else:
        k.cyl('u:iron', 0.28, 0.1, (1.05, 5.1, 0), seg=6, r2=0.1)
        k.beam('u:iron', (1.05, 5.0, 0), (1.15, 4.7, 0.1), 0.02, 0.02, 0.0)
    k.tmat = None


# ------------------------------------------------------------------ U-Bahn entrance
def ubahn(k, at=(0, 0)):
    k.tmat = tr(*at)
    Wd, L = 3.2, 4.6
    # stair well: iron railing round three sides, stair slope with a dark void, roofed head with a posted canopy
    k.box('u:concrete', (Wd + 0.5, 0.3, L + 0.5), (0, 0, 0.0), bevel=0.03)
    for sx in (-1, 1):
        k.box('u:brick', (0.5, 1.1, L), (sx * (Wd / 2 - 0.05), 0.3, 0.0), bevel=0.03)
        k.box('u:concrete', (0.64, 0.12, L + 0.1), (sx * (Wd / 2 - 0.05), 1.4, 0.0), bevel=0.02)
        for z in [-L / 2 + 0.3 + i * 0.5 for i in range(int(L / 0.5))]:
            k.beam('u:iron', (sx * (Wd / 2 - 0.05), 1.5, z), (sx * (Wd / 2 - 0.05), 2.35, z), 0.04, 0.04, 0.0)
        k.beam('u:iron', (sx * (Wd / 2 - 0.05), 2.38, -L / 2), (sx * (Wd / 2 - 0.05), 2.38, L / 2), 0.06, 0.06, 0.0)
    k.quad('u:void', (-Wd / 2 + 0.3, 0.32, L / 2), (Wd / 2 - 0.3, 0.32, L / 2), (Wd / 2 - 0.3, 0.32, -L / 2 + 1.6), (-Wd / 2 + 0.3, 0.32, -L / 2 + 1.6), up_hint=(0, 1, 0))
    for i in range(7):    # steps visible at the top of the flight
        k.box('u:concrete', (Wd - 0.6, 0.12, 0.34), (0, 0.32 - 0.1 * i, L / 2 - 0.3 - i * 0.34), bevel=0.01)
    # canopy over the head of the stair
    for sx in (-1, 1):
        for z in (-L / 2 + 1.5, -L / 2 + 3.2 + 0.4):
            k.cyl('u:iron', 0.07, 3.0, (sx * (Wd / 2 - 0.1), 0.3, z), seg=8)
    k.box('u:zinc', (Wd + 0.6, 0.12, 2.0), (0, 3.3, -L / 2 + 2.4), bevel=0.02, tilt=0.0)
    k.box('u:iron', (Wd + 0.7, 0.18, 0.2), (0, 3.28, -L / 2 + 3.4), bevel=0.02)
    k.cyl('u:iron', 0.38, 0.06, (0, 3.45, -L / 2 + 3.3), seg=12, axis='z')     # blank round sign disc (no text)
    k.tmat = None


# ------------------------------------------------------------------ barricades
def barricade_rubble(k, at=(0, 0), length=5.6):
    k.tmat = tr(*at)
    rng = k.rng
    n = int(length / 0.7)
    for i in range(n):
        x = -length / 2 + 0.35 + i * 0.7
        for lvl in range(2 if i % 3 else 3):
            k.box(rng.choice(['t:sidewalk', 't:brick', 'u:concrete', 't:cobble']), (rng.uniform(0.5, 0.75), rng.uniform(0.28, 0.4), rng.uniform(0.5, 0.9)),
                  (x + rng.uniform(-0.08, 0.08), lvl * 0.34, rng.uniform(-0.12, 0.12)), yaw=rng.uniform(-14, 14), bevel=0.03, taper=rng.uniform(0.75, 1.0), tile=2.0)
    for i in range(3):   # beams and a door leaf lashed into the heap
        x0 = -length / 2 + rng.uniform(0.3, length - 0.3)
        k.beam('u:beam', (x0, 0.5, -0.5), (x0 + rng.uniform(-0.6, 0.6), 1.5, 0.45), 0.14, 0.16, 0.01)
    k.box('u:dark_wood', (0.9, 1.9, 0.07), (-length * 0.15, 0.2, 0.0), yaw=rng.uniform(-20, 20), tilt=0.25, bevel=0.01)
    k.sandbag_stack((length * 0.28, 0.0, 0.1), n=(3, 3), yaw=0.0, y0=0.55) if False else None
    k.tmat = None


def barricade_at(k, at=(0, 0), length=5.6):
    """Anti-tank: two rows of concrete dragon's teeth and welded steel hedgehogs between them."""
    rng = k.rng
    for row, z in enumerate((-0.55, 0.55)):
        n = int(length / 1.1)
        for i in range(n):
            x = -length / 2 + 0.55 + i * 1.1 + (0.55 if row else 0.0)
            if abs(x) > length / 2:
                continue
            k.tmat = tr(at[0] + x, at[1] + z)
            k.box('u:concrete', (1.0, 0.95, 1.0), (0, 0, 0), bevel=0.05, taper=0.38, tilt=rng.uniform(-0.08, 0.08), tile=2.0)
            k.box('u:concrete', (1.05, 0.3, 1.05), (0, 0, 0), bevel=0.03)
    for x in (-1.5, 0.0, 1.5):
        k.tmat = tr(at[0] + x, at[1] + 0.0, 0.0)
        for (a, b, c) in ((1, 0, 0), (0, 1, 0), (0, 0, 1)):
            k.beam('u:iron', (-a * 0.9, 0.9 - b * 0.9 + 0.0, -c * 0.9), (a * 0.9, 0.9 + b * 0.9, c * 0.9), 0.1, 0.1, 0.01)
    k.tmat = None


# ------------------------------------------------------------------ wrecks
def tram_wreck(k, at=(0, 0)):
    """Burnt tram car, 10.4 x 2.5 x 3.4 m, along z, rolled a few degrees: paint patches, blown windows, bent pantograph, bogies."""
    rng = k.rng
    M = bt.swing((0, 0, 0), (0, 0, 1), 5.0)
    k.tmat = lambda v: (lambda q: (q[0] + at[0], q[1], q[2] + at[1]))(bt.gtrans(M)(v))
    L = 10.4
    k.box('u:iron', (2.4, 0.5, L), (0, 0.55, 0), bevel=0.04)                  # underframe
    k.box('u:green_wood', (2.5, 1.0, L - 0.2), (0, 1.0, 0), bevel=0.05)    # lower body (green paint, burnt patches)
    k.box('u:tarred', (2.52, 0.04, L - 0.4), (0, 1.02, 0), bevel=0.0)
    k.box('u:stucco_trim_soot', (2.5, 0.28, L - 0.2), (0, 1.5, 0), bevel=0.04)    # sill band (cream, sooty)
    k.box('u:stucco_trim_soot', (2.5, 0.3, L - 0.2), (0, 2.62, 0), bevel=0.04)    # top band
    k.box('u:void', (2.3, 0.85, L - 0.5), (0, 1.77, 0), bevel=0.0)                 # burnt-out interior seen through the blown windows
    for i in range(8):
        z = -L / 2 + 0.5 + i * (L - 1.0) / 7
        k.box('u:stucco_trim_soot', (2.52, 0.9, 0.16), (0, 1.76, z), bevel=0.01)
    k.box('u:zinc', (2.2, 0.14, L - 0.4), (0, 2.95, 0), bevel=0.05, taper=0.85)   # roof
    k.box('u:char', (1.9, 0.1, L - 1.6), (0, 3.08, 0), bevel=0.02)
    for sz in (-1, 1):
        for sx in (-0.9, 0.9):
            k.cyl('u:iron', 0.46, 0.3, (sx * 1.1, 0.25, sz * 3.4), seg=12, axis='x')
    # bent pantograph and a hanging door
    k.beam('u:iron', (0, 3.1, 1.0), (0.5, 3.9, 1.6), 0.06, 0.06, 0.0)
    k.beam('u:iron', (0.5, 3.9, 1.6), (0.3, 4.1, 2.4), 0.05, 0.05, 0.0)
    k.box('u:green_wood', (0.08, 1.7, 1.0), (1.45, 0.7, 2.1), bevel=0.01, tilt=0.5)
    k.soot_pts += [(0, 2.2, 0, 4.0, 0.6)]
    k.tmat = None


def _yawf(at, yaw):
    c, sn = math.cos(math.radians(yaw)), math.sin(math.radians(yaw))
    return lambda v: (at[0] + v[0] * c + v[2] * sn, v[1], at[1] - v[0] * sn + v[2] * c)


def car_wreck(k, at=(0, 0), yaw=0.0):
    """Burnt saloon car: rust-brown chassis, grey-green paint flaking off, blown glass, open doors, buckled bonnet, wheels with rims, bumpers."""
    rng = k.rng
    k.tmat = _yawf(at, yaw)
    k.box('u:iron', (1.7, 0.25, 4.3), (0, 0.28, 0), bevel=0.0)                                   # chassis
    k.box('u:green_wood', (1.75, 0.55, 4.2), (0, 0.5, 0), bevel=0.0, taper=0.92)               # lower body
    k.box('u:stucco_trim_soot', (1.76, 0.12, 4.2), (0, 0.92, 0), bevel=0.0)                      # belt line
    k.box('u:green_wood', (1.45, 0.5, 2.0), (0, 1.04, -0.35), bevel=0.0, taper=0.78)           # cabin
    k.box('u:void', (1.5, 0.34, 1.86), (0, 1.08, -0.35), bevel=0.0)                              # blown windows / burnt interior
    for sx in (-1, 1):
        for z in (-1.15, 0.45):
            k.box('u:green_wood', (0.07, 0.34, 0.1), (sx * 0.74, 1.08, z), bevel=0.0)            # pillars
    k.box('u:char', (1.5, 0.05, 2.0), (0, 1.55, -0.35), bevel=0.0, taper=0.82)                   # burnt roof skin
    for sx in (-1, 1):
        for z in (-1.45, 1.45):
            k.cyl('u:tarred', 0.33, 0.24, (sx * 0.9, 0.33, z), seg=10, axis='x')
            k.cyl('u:iron', 0.18, 0.26, (sx * 0.9, 0.33, z), seg=8, axis='x')
        k.box('u:green_wood', (0.45, 0.14, 1.1), (sx * 0.85, 0.72, 1.45), bevel=0.0, tilt=0.0)   # fenders
        k.box('u:green_wood', (0.45, 0.14, 1.0), (sx * 0.85, 0.72, -1.45), bevel=0.0)
        k.box('u:glass', (0.2, 0.18, 0.1), (sx * 0.5, 0.78, 2.12), bevel=0.0)                    # headlamps
    k.box('u:iron', (1.8, 0.1, 0.12), (0, 0.38, 2.18), bevel=0.0)                                # bumpers
    k.box('u:iron', (1.8, 0.1, 0.12), (0, 0.38, -2.18), bevel=0.0)
    k.box('u:green_wood', (0.06, 0.62, 1.05), (0.92, 0.55, -0.35), bevel=0.0, tilt=0.55)          # open door
    k.box('u:char', (1.2, 0.05, 1.1), (0, 0.9, 1.4), bevel=0.0, tilt=0.14)                       # bonnet burnt and buckled
    k.box('u:iron', (0.5, 0.12, 0.7), (0.1, 0.98, 1.4), bevel=0.0)                                # engine block showing
    k.soot_pts += [(at[0], 1.0, at[1], 2.2, 0.5)]
    k.tmat = None


def truck_wreck(k, at=(0, 0), yaw=0.0):
    """Burnt 3-ton lorry: cab with blown glass, ladder frame, canvas hoops stripped to wire, drop sides, six wheels' worth of tyres."""
    k.tmat = _yawf(at, yaw)
    k.box('u:iron', (1.0, 0.28, 6.6), (-0.0, 0.5, 0.0), bevel=0.0)
    for sx in (-1, 1):
        k.box('u:iron', (0.22, 0.3, 6.6), (sx * 0.62, 0.48, 0.0), bevel=0.0)
        for z in (-2.2, 1.9, 2.6) if False else (-2.4, 1.8):
            k.cyl('u:tarred', 0.52, 0.34, (sx * 1.04, 0.52, z), seg=12, axis='x')
            k.cyl('u:iron', 0.26, 0.36, (sx * 1.04, 0.52, z), seg=8, axis='x')
        k.cyl('u:tarred', 0.52, 0.34, (sx * 1.04, 0.52, -2.4 + 1.2), seg=12, axis='x') if False else None
    k.box('u:green_wood', (2.1, 1.0, 2.0), (0, 0.9, 2.3), bevel=0.0, taper=0.95)             # cab
    k.box('u:void', (2.14, 0.6, 1.5), (0, 1.55, 2.3), bevel=0.0)
    k.box('u:char', (2.0, 0.08, 1.8), (0, 2.2, 2.3), bevel=0.0)
    k.box('u:green_wood', (1.9, 0.9, 1.0), (0, 0.9, 3.7), bevel=0.0, taper=0.85)             # bonnet
    k.box('u:iron', (1.7, 0.7, 0.1), (0, 0.9, 4.22), bevel=0.0)                              # radiator
    k.box('u:plank_dark', (2.3, 0.24, 4.2), (0, 0.78, -1.3), bevel=0.0)                      # load bed
    for sx in (-1, 1):
        k.box('u:plank_dark', (0.07, 0.7, 4.1), (sx * 1.12, 1.0, -1.3), bevel=0.0, tilt=0.22 * sx)   # drop sides, one hanging
    for z in (-3.0, -1.9, -0.8, 0.3):                                                         # hoops without canvas
        k.beam('u:iron', (-1.05, 1.0, z), (-0.5, 2.2, z), 0.05, 0.05, 0.0)
        k.beam('u:iron', (-0.5, 2.2, z), (0.5, 2.2, z), 0.05, 0.05, 0.0)
        k.beam('u:iron', (0.5, 2.2, z), (1.05, 1.0, z), 0.05, 0.05, 0.0)
    k.soot_pts += [(at[0], 1.2, at[1], 3.0, 0.5)]
    k.tmat = None


# ------------------------------------------------------------------ ground features
def crater(k, at=(0, 0), r=3.5):
    """Shell crater rim for any ground: an irregular, stretched ring of thrown earth and setts (inner slope, crest, ejecta apron) with lifted paving
    chunks, splinters and a few charred beams. No floor: the terrain carries the dip (Berlin.Def.craters), the scorch is a Unity decal."""
    rng = k.rng
    n, m = 28, 7
    verts, faces = [], []
    ph = [rng.uniform(0, 6.3) for _ in range(4)]
    sx, sz = rng.uniform(0.85, 1.2), rng.uniform(0.85, 1.2)
    th = rng.uniform(0, math.pi)
    for j in range(m + 1):
        t = j / m
        for i in range(n):
            a = math.tau * i / n
            wob = 1 + 0.16 * math.sin(a * 2 + ph[0]) + 0.1 * math.sin(a * 3 + ph[1]) + 0.06 * math.sin(a * 5 + ph[2])
            rr = r * (0.55 + 0.75 * t) * wob
            lip = 0.55 + 0.45 * math.sin(a * 4 + ph[3])
            peak = (0.30 + 0.28 * lip) * (r / 3.5)
            if t < 0.3:                     # inner wall rising from the pit edge
                y = peak * (t / 0.3) ** 1.2
            elif t < 0.5:                   # crest
                y = peak * (1 - 0.12 * (t - 0.3) / 0.2)
            else:                           # ejecta apron falling to the ground
                y = peak * 0.88 * max(0.0, 1 - (t - 0.5) / 0.5) ** 1.4
            x0, z0 = math.cos(a) * rr * sx, math.sin(a) * rr * sz
            verts.append((at[0] + x0 * math.cos(th) - z0 * math.sin(th), y + 0.02, at[1] + x0 * math.sin(th) + z0 * math.cos(th)))
    for j in range(m):
        for i in range(n):
            a, b = j * n + i, j * n + (i + 1) % n
            faces.append((a, b, b + n, a + n))
    k._commit(verts, faces, 'u:rubble', 2.4, 0.0, closed=False, up_hint=lib.pt(0, 1, 0))
    k.tmat = tr(*at)
    for _ in range(int(r * 6)):
        a = rng.uniform(0, math.tau)
        d = r * rng.uniform(0.6, 1.25)
        key = rng.choice(['t:cobble', 't:cobble', 't:sidewalk', 'u:concrete', 't:brick'])
        hh = 0.2 + 0.4 * rng.random()
        k.box(key, (rng.uniform(0.25, 0.65), hh * 0.5, rng.uniform(0.2, 0.5)), (math.cos(a) * d, 0.25 if d > r * 0.8 else 0.1, math.sin(a) * d), yaw=rng.uniform(0, 360), tilt=rng.uniform(-0.3, 0.3), bevel=0.0, tile=2.4)
    for _ in range(int(r)):
        a = rng.uniform(0, math.tau)
        k.beam('u:char', (math.cos(a) * r * 0.7, 0.2, math.sin(a) * r * 0.7), (math.cos(a) * r * 1.1, 0.5 + rng.random() * 0.4, math.sin(a) * r * 1.1), 0.1, 0.12, 0.0)
    k.tmat = None


def stump(k, at=(0, 0), variant=0):
    """Shattered linden: barked trunk (vertical ridges, fissures, charred side), root flare, a splintered break with pale wood, hanging strips;
    variant 1 also has the felled upper trunk lying beside it with limb stubs, variant 2 keeps one broken limb."""
    rng = k.rng
    lean = rng.uniform(-4, 4)
    k.tmat = lambda v: (lambda q: (q[0] + at[0], q[1], q[2] + at[1]))(bt.gtrans(bt.swing((0, 0, 0), (1, 0, 0), lean))(v))
    h = (1.6, 3.8, 2.6)[variant]
    r0 = 0.42
    k.cyl('r:log', r0 + 0.12, 0.55, (0, 0, 0), seg=12, r2=r0, smooth=True)
    k.cyl('r:log', r0, h, (0, 0.5, 0), seg=12, r2=r0 * 0.78, smooth=True)
    for i in range(7):      # bark ridges and fissures
        a = i * math.tau / 7 + rng.uniform(-0.15, 0.15)
        rr = r0 * 0.97
        k.beam('u:beam', (math.cos(a) * rr, 0.35, math.sin(a) * rr), (math.cos(a + 0.12) * rr * 0.82, 0.5 + h * 0.95, math.sin(a + 0.12) * rr * 0.82), 0.1, 0.07, 0.0)
        k.beam('u:char', (math.cos(a + 0.45) * rr, 0.3, math.sin(a + 0.45) * rr), (math.cos(a + 0.5) * rr * 0.82, 0.4 + h * rng.uniform(0.4, 0.9), math.sin(a + 0.5) * rr * 0.82), 0.05, 0.05, 0.0)
    k.blob('u:char', (r0 * 0.8, 0.5 + h * 0.35, 0.0), (0.14, h * 0.32, 0.3), seg=6, rings=3, jitter=0.2)      # fire-blackened flank
    ytop = 0.5 + h
    k.cyl('u:plank', r0 * 0.78, 0.1, (0, ytop - 0.05, 0), seg=10)                                               # pale wood at the break
    for i in range(8):      # splinters, long and uneven
        a = i * math.tau / 8 + rng.uniform(-0.25, 0.25)
        rr = r0 * 0.6
        ln = rng.uniform(0.5, 1.6) if i % 3 else rng.uniform(1.4, 2.2)
        k.beam('u:plank', (math.cos(a) * rr, ytop - 0.2, math.sin(a) * rr), (math.cos(a) * rr * 1.3 + rng.uniform(-0.1, 0.1), ytop + ln, math.sin(a) * rr * 1.3), 0.07, 0.15, 0.0)
    for i in range(3):      # strips of bark still hanging
        a = rng.uniform(0, math.tau)
        k.beam('r:log', (math.cos(a) * r0 * 0.8, ytop - 0.1, math.sin(a) * r0 * 0.8), (math.cos(a) * r0 * 1.35, ytop - 1.0 - rng.random() * 0.6, math.sin(a) * r0 * 1.35), 0.12, 0.05, 0.0)
    for i in range(5):      # roots
        a = i * math.tau / 5 + rng.uniform(-0.35, 0.35)
        k.beam('r:log', (math.cos(a) * 0.25, 0.25, math.sin(a) * 0.25), (math.cos(a) * 1.2, 0.0, math.sin(a) * 1.2), 0.24, 0.2, 0.0)
    if variant == 2:
        k.beam('r:log', (0.2, 2.2, 0.0), (1.5, 3.1, 0.35), 0.22, 0.24, 0.0)
        k.beam('u:plank', (1.5, 3.1, 0.35), (1.9, 3.4, 0.4), 0.1, 0.12, 0.0)
    k.tmat = None
    if variant == 1:
        k.tmat = tr(at[0] + 2.4, at[1] + 0.9)
        k.cyl('r:log', 0.32, 5.6, (0, 0.3, 0), seg=12, r2=0.2, axis='z', smooth=True)
        for i in range(4):
            k.beam('r:log', (0, 0.45, -1.8 + i * 1.5), (0.9, 0.85 + i * 0.15, -1.4 + i * 1.5), 0.1, 0.12, 0.0)
        k.cyl('u:plank', 0.3, 0.08, (0, 0.3, 2.85), seg=10, axis='z')
        k.tmat = None


# ------------------------------------------------------------------ rubble piles and mountains
def rubble_pile(k, at, w, d, h, tone='beige', n=1.0, mound=True):
    """Rubble heap of footprint w x d and peak h: a steep, lumpy heightfield mound (earth, plaster and brick dust) that chunks are dropped onto, so
    the mass reads as a mounded heap from the RTS camera, not loose debris on a patch. Chunks are unbevelled (detail comes from the normal maps)."""
    rng = k.rng
    ox, oz = at
    ph = (rng.uniform(0, 6), rng.uniform(0, 6))

    def height(x, z):
        r = ((abs(x) / (w / 2)) ** 2.2 + (abs(z) / (d / 2)) ** 2.2) ** (1 / 2.2)
        if r >= 1:
            return 0.0
        lump = 0.82 + 0.22 * math.sin(x * 1.1 + ph[0]) * math.sin(z * 0.9 + ph[1]) + 0.1 * math.sin(x * 2.3 - z * 1.9)
        ridge = 1.0 + 0.25 * math.exp(-((z * 0.9 + x * 0.35) ** 2) / (d * 0.18))         # a spine along the heap
        return h * (1 - r) ** 1.05 * lump * ridge * 0.9
    cs = 0.9
    xs = [-w / 2 - cs + i * cs for i in range(int(w / cs) + 3)]
    zs = [-d / 2 - cs + j * cs for j in range(int(d / cs) + 3)]
    if mound:
        bt.polar_mound(k, 0.0, 0.0, w / 2, d / 2, 2.2, height, off=(ox, oz), nr=7, na=32)
    statics = []
    for x in xs[:-1]:
        for z in zs[:-1]:
            hh = max(height(x + cs / 2, z + cs / 2), height(x, z), height(x + cs, z + cs)) * 0.96
            if hh > 0.1:
                statics.append((x, x + cs, 0.0, hh, z, z + cs))

    def reg():
        for _ in range(20):
            x, z = rng.uniform(-w / 2, w / 2), rng.uniform(-d / 2, d / 2)
            if height(x, z) > 0.05 or rng.random() < 0.1:
                return (x, height(x, z) + rng.uniform(0.8, 3.0), z)
        return (0.0, h + 2.0, 0.0)
    dr = bt.Dropper(rng, statics)
    cnt = max(8, int(w * d * 0.55 * n))
    for kind, key, size, mass in bt.rubble_set(rng, tone, reg, int(cnt * 0.46), int(cnt * 0.28), int(cnt * 0.05), int(cnt * 0.08), int(cnt * 0.04), int(cnt * 0.03)):
        dr.add(kind, key, size, reg, mass=mass)
    kept = bt.simulate(statics, dr.chunks, frames=170, bounds=(w / 2 + 4, d / 2 + 4))
    for c in kept:
        c.M = tmul(ox, oz) @ c.M
    bt.rubble_geometry(k, kept)
    print('pile chunks', len(kept))


# ------------------------------------------------------------------ registry
def piece(name):
    k = new(sum(map(ord, name)))
    p = {
        'Kerb': lambda: kerb(k), 'KerbCorner': lambda: kerb_corner(k), 'Sidewalk': lambda: sidewalk(k), 'SidewalkBroken': lambda: sidewalk(k, broken=True),
        'TramTrack': lambda: tram_track(k), 'TramTrackTorn': lambda: tram_track(k, torn=True), 'WirePole': lambda: wire_pole(k), 'WirePoleBent': lambda: wire_pole(k, bent=True),
        'Lamp': lambda: lamp(k), 'LampBent': lambda: lamp(k, bent=True), 'UBahn': lambda: ubahn(k),
        'BarricadeRubble': lambda: barricade_rubble(k), 'BarricadeAT': lambda: barricade_at(k), 'TramWreck': lambda: tram_wreck(k), 'CarWreck': lambda: car_wreck(k), 'TruckWreck': lambda: truck_wreck(k),
        'CraterS': lambda: crater(k, r=2.4), 'CraterM': lambda: crater(k, r=3.4), 'CraterL': lambda: crater(k, r=5.0),
        'StumpA': lambda: stump(k, variant=0), 'StumpB': lambda: stump(k, variant=1), 'StumpC': lambda: stump(k, variant=2),
        'RubblePileS': lambda: rubble_pile(k, (0, 0), 4.5, 3.5, 1.3, n=3.0), 'RubblePileM': lambda: rubble_pile(k, (0, 0), 7.0, 5.0, 2.0, n=3.0),
        'Reichstag': lambda: reichstag(k), 'FlakTower': lambda: flak_tower(k),
        'RubbleMountainM': lambda: rubble_pile(k, (0, 0), 13.0, 11.0, 4.0, n=2.6), 'RubbleMountainL': lambda: rubble_pile(k, (0, 0), 18.0, 15.0, 5.2, n=1.8),
    }[name]
    p()
    k.finalize(wobble=0.0)
    return k


NAMES = ['Kerb', 'KerbCorner', 'Sidewalk', 'SidewalkBroken', 'TramTrack', 'TramTrackTorn', 'WirePole', 'WirePoleBent', 'Lamp', 'LampBent', 'UBahn',
         'BarricadeRubble', 'BarricadeAT', 'TramWreck', 'CarWreck', 'TruckWreck', 'CraterS', 'CraterM', 'CraterL', 'StumpA', 'StumpB', 'StumpC',
         'RubblePileS', 'RubblePileM', 'RubbleMountainM', 'RubbleMountainL', 'Reichstag', 'FlakTower']


def composite(which):
    """Several pieces side by side in one scene for the preview shots."""
    k = new(99)
    if which == 'paving':
        for i in range(3):
            sidewalk(k, (-6 + i * 4.0, 0), broken=(i == 2))
        kerb(k, (-6, -3)); kerb(k, (-2, -3)); kerb_corner(k, (2, -3), 3.0)
        for i in range(3):
            tram_track(k, (-10, -6 + i * 4.0), torn=(i == 1))
        wire_pole(k, (10, -2)); wire_pole(k, (10, 9), bent=True)
        lamp(k, (-9, 6)); lamp(k, (-6, 6), bent=True)
    elif which == 'ground':
        ubahn(k, (-9, 0))
        crater(k, (0, 0), 3.4); crater(k, (8, 6), 2.4)
        stump(k, (-4, 9), 0); stump(k, (2, 10), 1); stump(k, (-9, 9), 2)
    elif which == 'rubble':
        rubble_pile(k, (-10, 0), 4.5, 3.5, 1.3); rubble_pile(k, (-2, 0), 7.0, 5.0, 2.0); rubble_pile(k, (12, 4), 13.0, 11.0, 4.0, n=2.6)
    else:
        barricade_rubble(k, (-8, 0)); barricade_at(k, (-8, 8))
        tram_wreck(k, (8, -2)); car_wreck(k, (-6, -9), 25); truck_wreck(k, (0, -14), -30); car_wreck(k, (-12, -12), -40)
    k.finalize(wobble=0.0)
    return k


def main():
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    names = [a for a in argv if not a.startswith('--')] or NAMES
    shots = os.environ.get('YF_SHOTS', os.path.join(os.path.dirname(__file__), '..', '..', '..', 'Screenshots', 'Berlin'))
    os.makedirs(shots, exist_ok=True)
    for nm in names:
        if nm.startswith('comp'):
            which = nm[4:].lower()
            k = composite(which)
            k.export('BerlinStreet_Preview_' + nm)
            tgt = {'paving': (0, 1.0, 0), 'ground': (0, 0.8, 4), 'rubble': (2, 1.0, 2), 'wreck': (0, 1.0, -2)}[which]
            yk.person(tgt[0] + 1.0, tgt[2] - 3.0)
            yk.preview(os.path.join(shots, 'BerlinStreet_' + nm), target=tgt, views=('rtsF', 'closeB'), dist={'paving': 44.0, 'ground': 36.0, 'rubble': 52.0, 'wreck': 38.0}[which], close=1.7)
            continue
        k = piece(nm)
        k.export('BerlinStreet_' + nm, lods=((0.5, 0.2) if nm.startswith(('Rubble', 'Tram', 'UBahn', 'Barricade')) else ()))
        print('TRIS', nm, k.stats())


if __name__ == '__main__':
    main()
