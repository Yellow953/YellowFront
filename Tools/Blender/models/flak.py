"""Self-propelled anti-aircraft guns, in metres (x right, y up, z forward): Flakpanzer IV "Wirbelwind" and ZSU-37.
Run: blender -b --python Tools/Blender/models/flak.py -- <Id> [<Id> ...]"""
import math
import os
import runpy
import sys

from mathutils import Matrix

sys.path.append(os.path.join(os.path.dirname(__file__), '..'))
sys.path.append(os.path.dirname(__file__))
import lib  # noqa: E402
from lib import Part, export  # noqa: E402
from parts import tracks  # noqa: E402
from vkit import crew, mirror, start  # noqa: E402


def crew_at(p, c, x, y, z, yaw=0.0, crouch=0.0):
    """vkit.crew raised to stand on a floor at height y."""
    mark = len(p.pieces)
    crew(p, c, x, z, yaw, crouch)
    for ob in p.pieces[mark:]:
        ob.data.transform(Matrix.Translation((0, 0, y)))


def open_walls(t, mat, rings, thick=0.07, centre=(0.0, 0.0)):
    """An open-topped turret shell: rings = [(y, [(x, z), ...]), ...] bottom to top, same point count."""
    cx, cz = centre
    for (y0, a), (y1, b) in zip(rings, rings[1:]):
        for i in range(len(a)):
            j = (i + 1) % len(a)

            def inner(q):
                dx, dz = q[0] - cx, q[1] - cz
                d = math.hypot(dx, dz)
                return (q[0] - dx / d * thick, q[1] - dz / d * thick)
            t.hexa(mat, [(a[i][0], y0, a[i][1]), (a[j][0], y0, a[j][1]), (inner(a[j])[0], y0, inner(a[j])[1]), (inner(a[i])[0], y0, inner(a[i])[1])],
                   [(b[i][0], y1, b[i][1]), (b[j][0], y1, b[j][1]), (inner(b[j])[0], y1, inner(b[j])[1]), (inner(b[i])[0], y1, inner(b[i])[1])])


def ring(r, z, n, squash=1.0):
    return [(r * math.sin((k + 0.5) * math.tau / n), z + r * squash * math.cos((k + 0.5) * math.tau / n)) for k in range(n)]


def wirbelwind():
    ns = runpy.run_path(os.path.join(os.path.dirname(__file__), 'panzer4.py'), init_globals={'HULL_ONLY': True})
    b = ns['hull']
    from infantry import paint
    paint('german')
    lib.PAINT['brass'] = (0x8d7a44, 'noise', None)
    CZ, Y0, PY, EL = 0.25, 1.92, 2.5, 25.0
    b.box('accent', (1.1, 0.012, 0.3), (0, 1.925, 1.95), bevel=0.0)   # recognition panel ahead of the turret
    t = Part('turret', origin=(0, Y0, CZ))
    t.cyl('dark', 1.05, 0.08, (0, Y0 + 0.04, CZ), seg=28)
    open_walls(t, 'paint', [(Y0, ring(1.25, CZ, 8)), (Y0 + 0.36, ring(1.48, CZ, 8)), (Y0 + 0.82, ring(1.28, CZ, 8))])
    top = ring(1.28, CZ, 8)
    t.tube('metal', [(x, Y0 + 0.83, z) for x, z in top], 0.035, seg=5, closed=True)
    for k in (1, 2, 5, 6):   # team panels on the side plates
        (x0, z0), (x1, z1) = top[k], top[(k + 1) % 8]
        mx, mz = (x0 + x1) / 2, (z0 + z1) / 2
        yaw = math.degrees(math.atan2(mx, mz - CZ))
        out = math.hypot(mx, mz - CZ)
        with t.rot((mx, Y0 + 0.59, mz), pitch=23, yaw=yaw):
            t.box('accent', (0.55, 0.3, 0.02), (mx, Y0 + 0.45, mz + (1.3815 * math.cos(math.pi / 8) - out) + 0.015), bevel=0.0)
    # pedestal and cradle
    t.cyl('paint', 0.4, 0.35, (0, Y0 + 0.25, CZ), seg=14, bevel=0.03)
    for s in (-1, 1):
        t.box('paint', (0.09, 0.6, 0.55), (s * 0.5, Y0 + 0.3, CZ), bevel=0.02)
    with t.rot((0, PY, CZ), pitch=EL):
        t.box('metal', (0.85, 0.16, 0.5), (0, PY - 0.08, CZ), bevel=0.03)
        for x in (-0.3, 0.3):
            for dy in (-0.14, 0.2):
                y = PY + dy
                t.box('metal', (0.14, 0.18, 0.75), (x, y - 0.09, CZ + 0.15), bevel=0.02)   # receiver
                t.cyl('dark', 0.052, 0.9, (x, y, CZ + 0.95), axis='z', seg=8)    # jacket
                t.cyl('metal', 0.033, 0.75, (x, y, CZ + 1.75), axis='z', seg=8)
                t.cyl('dark', 0.06, 0.2, (x, y, CZ + 2.18), axis='z', seg=8)     # flash hider
                t.box('paint', (0.2, 0.26, 0.2), (x + math.copysign(0.19, x), y - 0.12, CZ + 0.2), bevel=0.02)  # magazine
        for s in (-1, 1):   # gun shield plates beside the barrels
            t.box('paint', (0.32, 0.62, 0.05), (s * 0.62, PY - 0.25, CZ + 0.55), bevel=0.01)
    crew_at(t, 'german', 0, Y0 - 0.85, CZ - 0.75, 0, crouch=0.25)
    crew_at(t, 'german', -0.82, Y0 - 1.0, CZ - 0.2, 20, crouch=0.2)
    for i in range(4):
        t.box('dark', (0.22, 0.28, 0.14), (0.85, Y0 + 0.08, CZ - 0.45 + i * 0.22), bevel=0.02)
    L = 2.28
    export([b, t], 'GermanFlak', 'Units', texture=1536,
           muzzle=(0, PY + L * math.sin(math.radians(EL)), CZ + L * math.cos(math.radians(EL))))


def zsu37():
    start('soviet', mud=1.15)
    b = Part('body')
    b.prism('dark', [(2.3, 0.42), (2.55, 0.62), (-2.55, 0.62), (-2.35, 0.42)], 1.65, bevel=0.02)
    b.prism('paint', [(2.75, 0.88), (2.35, 0.46), (-2.55, 0.46), (-2.75, 0.8), (-2.75, 1.3), (1.5, 1.35), (2.75, 1.0)], 1.9, bevel=0.035)
    for s in (-1, 1):
        b.prism('paint', [(2.8, 0.98), (2.55, 1.14), (-2.65, 1.14), (-2.8, 0.98), (-2.65, 1.07), (2.5, 1.07)], 0.52, x=s * 1.14, bevel=0.012)
        b.box('paint', (0.34, 0.24, 1.0), (s * 1.14, 1.14, 0.9), bevel=0.04)
        b.box('timber', (0.1, 0.1, 1.5), (s * 1.2, 1.38, 0.9), bevel=0.0)
        b.cyl('lamp', 0.08, 0.06, (s * 0.82, 1.25, 2.4), axis='z', seg=10)
        b.box('accent', (0.014, 0.22, 0.7), (s * 0.962, 0.82, -0.4), bevel=0.0)
    b.box('paint', (0.62, 0.1, 0.6), (-0.45, 1.33, 1.25), bevel=0.02)   # driver's hatch
    b.box('dark', (0.3, 0.07, 0.05), (-0.45, 1.36, 1.6), bevel=0.0)
    for i in range(6):
        b.box('dark', (0.6, 0.03, 0.08), (0.48, 1.33, 0.9 + i * 0.13), bevel=0.0)
    b.box('accent', (0.8, 0.012, 0.4), (0.1, 1.335, 1.9 - 0.18), bevel=0.0)
    road = [1.65, 0.95, 0.25, -0.45, -1.15, -1.85]
    tracks(b, x=1.15, width=0.32, road=road, road_r=0.29, idler=(-2.45, 0.5, 0.3), sprocket=(2.35, 0.6, 0.33), pitch=0.14, road_mat='paint', top_y=0.95)
    CZ, Y0, PY, EL = -0.85, 1.34, 2.05, 25.0
    t = Part('turret', origin=(0, Y0, CZ))
    t.cyl('dark', 0.95, 0.08, (0, Y0 + 0.03, CZ), seg=28)
    shape = mirror([(0.6, 1.0), (1.12, 0.45), (1.18, -0.75), (0.75, -1.3)])
    rings = [(Y0 + 0.02, [(x, z + CZ) for x, z in shape]), (Y0 + 0.85, [(x * 0.88, z * 0.88 + CZ) for x, z in shape])]
    open_walls(t, 'paint', rings, centre=(0, CZ))
    t.tube('metal', [(x, Y0 + 0.86, z) for x, z in rings[1][1]], 0.03, seg=5, closed=True)
    for s in (-1, 1):
        t.hexa('accent', [(s * 1.2, Y0 + 0.2, CZ + 0.25), (s * 1.215, Y0 + 0.2, CZ - 0.55), (s * 1.19, Y0 + 0.2, CZ - 0.55), (s * 1.175, Y0 + 0.2, CZ + 0.25)],
               [(s * 1.13, Y0 + 0.62, CZ + 0.25), (s * 1.145, Y0 + 0.62, CZ - 0.55), (s * 1.12, Y0 + 0.62, CZ - 0.55), (s * 1.105, Y0 + 0.62, CZ + 0.25)])
    t.cyl('paint', 0.3, 0.45, (0, Y0 + 0.28, CZ), seg=14, bevel=0.03)
    for s in (-1, 1):
        t.box('paint', (0.08, 0.5, 0.45), (s * 0.24, Y0 + 0.4, CZ), bevel=0.02)
    with t.rot((0, PY, CZ), pitch=EL):
        t.box('metal', (0.28, 0.32, 1.0), (0, PY - 0.16, CZ - 0.05), bevel=0.04)
        t.cyl('paint', 0.12, 0.75, (0, PY, CZ + 0.8), axis='z', seg=10, bevel=0.02)
        t.cyl('metal', 0.066, 2.0, (0, PY, CZ + 1.9), axis='z', seg=10)
        t.cyl('dark', 0.11, 0.3, (0, PY, CZ + 2.98), axis='z', seg=10, bevel=0.02)
        t.box('brass', (0.12, 0.34, 0.2), (0, PY + 0.14, CZ + 0.05), bevel=0.0)   # five-round clip
        for s in (-1, 1):
            t.box('paint', (0.55, 0.65, 0.05), (s * 0.45, PY - 0.3, CZ + 0.55), bevel=0.01)
    crew_at(t, 'soviet', -0.62, Y0 - 0.85, CZ - 0.35, 5, crouch=0.25)
    crew_at(t, 'soviet', 0.62, Y0 - 0.95, CZ - 0.5, -10, crouch=0.15)
    for i in range(5):
        t.cyl('brass', 0.045, 0.42, (-0.3 + i * 0.15, Y0 + 0.3, CZ - 0.98), seg=6)
    L = 3.15
    export([b, t], 'SovietFlak', 'Units', texture=1536,
           muzzle=(0, PY + L * math.sin(math.radians(EL)), CZ + L * math.cos(math.radians(EL))))


BUILD = {'GermanFlak': wirbelwind, 'SovietFlak': zsu37}

if __name__ == '__main__':
    for uid in (sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else BUILD):
        BUILD[uid]()
