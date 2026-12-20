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


def tr(ox, oz, oy=0.0):
    return lambda v: (v[0] + ox, v[1] + oy, v[2] + oz)


def tmul(ox, oz):
    return Matrix.Translation(lib.pt(ox, 0.0, oz))


def new(seed):
    return yk.Kit(seed=seed)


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


def car_wreck(k, at=(0, 0), yaw=0.0):
    k.tmat = lambda v: (lambda c, s: (at[0] + v[0] * c + v[2] * s, v[1], at[1] - v[0] * s + v[2] * c))(math.cos(math.radians(yaw)), math.sin(math.radians(yaw)))
    k.box('u:tarred', (1.7, 0.7, 4.3), (0, 0.32, 0), bevel=0.08)
    k.box('u:iron', (1.55, 0.6, 2.1), (0, 1.0, -0.2), bevel=0.08, taper=0.8)
    k.box('u:void', (1.58, 0.35, 1.8), (0, 1.1, -0.2), bevel=0.0)
    for sx in (-1, 1):
        for z in (-1.4, 1.4):
            k.cyl('u:iron', 0.34, 0.24, (sx * 0.88, 0.34, z), seg=10, axis='x')
    k.box('u:iron', (0.06, 0.6, 1.1), (0.95, 0.55, -0.2), bevel=0.01, tilt=0.4)       # open door
    k.box('u:iron', (1.6, 0.06, 1.2), (0, 0.98, 1.4), bevel=0.01, tilt=0.12)         # bonnet buckled
    k.soot_pts += [(0, 1.0, 0, 2.2, 0.5)]
    k.tmat = None


# ------------------------------------------------------------------ ground features
def crater(k, at=(0, 0), r=3.5):
    """Shell crater in the paving: a bowl with a torn rim of setts and upturned stones. The mesh is a ring that overlays the ground."""
    rng = k.rng
    n, m = 18, 5
    verts, faces = [], []
    ph = rng.uniform(0, 6)
    for j in range(m + 1):
        t = j / m
        for i in range(n):
            a = math.tau * i / n
            rr = r * (0.25 + 0.95 * t) * (1 + 0.1 * math.sin(a * 3 + ph))
            if t < 0.5:
                y = -1.5 * (1 - t / 0.5) ** 1.1 * (r / 3.5)
            else:
                y = 0.62 * math.sin((t - 0.5) / 0.5 * math.pi) * (r / 3.5) * (0.7 + 0.5 * math.sin(a * 5 + ph))
            verts.append((at[0] + math.cos(a) * rr, y + 0.02, at[1] + math.sin(a) * rr))
    for j in range(m):
        for i in range(n):
            a, b = j * n + i, j * n + (i + 1) % n
            faces.append((a, b, b + n, a + n))
    k._commit(verts, faces, 'u:rubble', 2.4, 0.0, closed=False, up_hint=lib.pt(0, 1, 0))
    k.tmat = tr(*at)
    for _ in range(int(r * 5)):
        a = rng.uniform(0, math.tau)
        d = r * rng.uniform(0.75, 1.15)
        k.box('t:cobble', (rng.uniform(0.25, 0.5), 0.12, rng.uniform(0.2, 0.4)), (math.cos(a) * d, 0.2, math.sin(a) * d), yaw=rng.uniform(0, 360), tilt=rng.uniform(-0.1, 0.1), bevel=0.02, tile=2.4)
    k.tmat = None


def stump(k, at=(0, 0), variant=0):
    """Shattered linden: stump of ~0.7 m trunk with a splintered top, root flare, optional fallen trunk (variant 1) or one broken limb (variant 2)."""
    rng = k.rng
    k.tmat = tr(*at)
    h = (1.4, 3.6, 2.4)[variant]
    k.cyl('r:log', 0.36, 0.5, (0, 0, 0), seg=10, r2=0.3, smooth=True)
    k.cyl('r:log', 0.3, h, (0, 0.45, 0), seg=10, r2=0.24, smooth=True)
    for i in range(5):   # splinters at the break
        a = i * math.tau / 5 + rng.uniform(-0.3, 0.3)
        k.beam('r:log', (math.cos(a) * 0.1, 0.45 + h - 0.1, math.sin(a) * 0.1), (math.cos(a) * 0.2, 0.45 + h + rng.uniform(0.3, 0.9), math.sin(a) * 0.2), 0.08, 0.14, 0.01)
    k.cyl('u:char', 0.25, 0.3, (0, 0.45 + h - 0.05, 0), seg=8, r2=0.1)
    for i in range(4):   # roots
        a = i * math.tau / 4 + rng.uniform(-0.4, 0.4)
        k.beam('r:log', (math.cos(a) * 0.2, 0.15, math.sin(a) * 0.2), (math.cos(a) * 0.9, 0.0, math.sin(a) * 0.9), 0.2, 0.18, 0.0)
    if variant == 1:
        k.tmat = tr(at[0] + 2.2, at[1] + 0.8)
        k.cyl('r:log', 0.28, 5.5, (0, 0.3, 0), seg=10, r2=0.2, axis='z', smooth=True)
        for i in range(3):
            k.beam('r:log', (0, 0.4, -1.0 + i * 1.5), (0.9, 0.9 + i * 0.2, -0.6 + i * 1.5), 0.1, 0.12, 0.0)
    k.tmat = None


# ------------------------------------------------------------------ rubble piles and mountains
def rubble_pile(k, at, w, d, h, tone='beige', n=1.0, mound=True):
    """A rigid-body rubble pile of footprint w x d (spill into the street), heightfield core of height h."""
    rng = k.rng
    ox, oz = at

    def height(x, z):
        r = ((abs(x) / (w / 2)) ** 2.4 + (abs(z) / (d / 2)) ** 2.4) ** (1 / 2.4)
        if r >= 1:
            return 0.0
        return h * (1 - r) ** 0.8 * (0.8 + 0.25 * math.sin(x * 1.3 + z * 0.7) * math.sin(z * 1.1 - x * 0.5))
    xs = [-w / 2 - 0.5 + i for i in range(int(w + 2))]
    zs = [-d / 2 - 0.5 + j for j in range(int(d + 2))]
    verts, faces, idx = [], [], {}

    def vid(i, j):
        if (i, j) not in idx:
            idx[(i, j)] = len(verts)
            verts.append((ox + xs[i], height(xs[i], zs[j]) + 0.02, oz + zs[j]))
        return idx[(i, j)]
    if mound:
        for j in range(len(zs) - 1):
            for i in range(len(xs) - 1):
                if max(height(xs[i + a], zs[j + b]) for a in (0, 1) for b in (0, 1)) <= 0.0:
                    continue
                faces.append((vid(i, j), vid(i + 1, j), vid(i + 1, j + 1), vid(i, j + 1)))
        if faces:
            k._commit(verts, faces, 'u:rubble', 2.4, 0.0, closed=False, up_hint=lib.pt(0, 1, 0))
    statics = []
    for x in xs[:-1]:
        for z in zs[:-1]:
            hh = max(height(x + 0.5, z + 0.5), height(x, z)) * 0.97
            if hh > 0.1:
                statics.append((x, x + 1.0, 0.0, hh, z, z + 1.0))

    def reg():
        return (rng.uniform(-w / 2 + 0.6, w / 2 - 0.6), rng.uniform(h + 1.0, h + 5.0), rng.uniform(-d / 2 + 0.6, d / 2 - 0.6))
    dr = bt.Dropper(rng, statics)
    area = w * d / 60.0
    for kind, key, size, mass in bt.rubble_set(rng, tone, reg, int(95 * area * n), int(52 * area * n), int(18 * area), int(14 * area), int(7 * area), int(5 * area)):
        dr.add(kind, key, size, reg, mass=mass)
    kept = bt.simulate(statics, dr.chunks, frames=180, bounds=(w / 2 + 4, d / 2 + 4))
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
        'BarricadeRubble': lambda: barricade_rubble(k), 'BarricadeAT': lambda: barricade_at(k), 'TramWreck': lambda: tram_wreck(k), 'CarWreck': lambda: car_wreck(k),
        'CraterS': lambda: crater(k, r=2.4), 'CraterM': lambda: crater(k, r=3.4), 'CraterL': lambda: crater(k, r=5.0),
        'StumpA': lambda: stump(k, variant=0), 'StumpB': lambda: stump(k, variant=1), 'StumpC': lambda: stump(k, variant=2),
        'RubblePileS': lambda: rubble_pile(k, (0, 0), 4.0, 3.0, 0.8, mound=True), 'RubblePileM': lambda: rubble_pile(k, (0, 0), 6.0, 4.0, 1.2),
        'RubbleMountainM': lambda: rubble_pile(k, (0, 0), 13.0, 11.0, 3.4, n=1.3), 'RubbleMountainL': lambda: rubble_pile(k, (0, 0), 18.0, 15.0, 4.4, n=1.5),
    }[name]
    p()
    k.finalize(wobble=0.0)
    return k


NAMES = ['Kerb', 'KerbCorner', 'Sidewalk', 'SidewalkBroken', 'TramTrack', 'TramTrackTorn', 'WirePole', 'WirePoleBent', 'Lamp', 'LampBent', 'UBahn',
         'BarricadeRubble', 'BarricadeAT', 'TramWreck', 'CarWreck', 'CraterS', 'CraterM', 'CraterL', 'StumpA', 'StumpB', 'StumpC',
         'RubblePileS', 'RubblePileM', 'RubbleMountainM', 'RubbleMountainL']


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
        rubble_pile(k, (-10, 0), 4.0, 3.0, 0.8); rubble_pile(k, (-3, 0), 6.0, 4.0, 1.2); rubble_pile(k, (10, 4), 13.0, 11.0, 3.4, n=1.3)
    else:
        barricade_rubble(k, (-8, 0)); barricade_at(k, (-8, 8))
        tram_wreck(k, (6, -2)); car_wreck(k, (-6, -9), 25); car_wreck(k, (-2, -12), -40)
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
        k.export('BerlinStreet_' + nm)


if __name__ == '__main__':
    main()
