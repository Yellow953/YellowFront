"""Ju 87 Stuka, Il-2 Sturmovik, Bf 109 G and Yak-3, in metres. Nodes: body, prop (spins), gear (hidden in flight; Stuka's is fixed).
Pivot: on the ground under the aircraft. Run: blender -b --python Tools/Blender/models/planes.py [-- Id ...]"""
import math
import os
import sys

sys.path.append(os.path.join(os.path.dirname(__file__), '..'))
sys.path.append(os.path.dirname(__file__))
import lib  # noqa: E402
from lib import Part, export  # noqa: E402
from parts import fin, fuselage, wing  # noqa: E402
from vkit import start  # noqa: E402

SKIN = {
    'GermanBf109': ('german', (0x767f82, 'camo', ((0x5d6668, 0x4a5356, 0x767f82), 0.55, False))),
    'GermanStuka': ('german', (0x565f45, 'camo', ((0x3d4734, 0x2f3a30, 0x565f45), 0.45, False))),
    'SovietYak3': ('soviet', (0x7b8288, 'camo', ((0x565e66, 0x7b8288, 0x565e66), 0.45, False))),
    'SovietIl2': ('soviet', (0x55653a, 'camo', ((0x3f4a2c, 0x6b5a3a, 0x55653a), 0.45, False))),
}


def begin(uid):
    c, paint = SKIN[uid]
    start(c, mud=0.0, ao=0.45)
    lib.PAINT.update({'paint': paint, 'belly': (0x9fb4bd, 'noise', None), 'nose': (0xc9a22c if c == 'german' else 0xb8b8b0, 'noise', None)})
    return Part('body'), c


def prop(y, z, radius, spinner, blades=3):
    p = Part('prop', origin=(0, y, z))
    p.skin('nose', [(z - 0.02, ring(spinner, spinner, y)), (z + spinner * 0.8, ring(spinner * 0.65, spinner * 0.65, y)), (z + spinner * 1.5, ring(0.03, 0.03, y))])
    for k in range(blades):
        with p.rot((0, y, z), roll=k * 360 / blades + 20):
            p.hexa('dark', [(-0.07, y, z + 0.08), (0.07, y, z + 0.14), (0.13, y + radius * 0.55, z + 0.15), (-0.13, y + radius * 0.55, z + 0.09)],
                   [(-0.07, y + 0.01, z + 0.05), (0.07, y + 0.01, z + 0.11), (0.13, y + radius * 0.56, z + 0.12), (-0.13, y + radius * 0.56, z + 0.06)])
            p.hexa('dark', [(-0.13, y + radius * 0.55, z + 0.09), (0.13, y + radius * 0.55, z + 0.15), (0.05, y + radius, z + 0.13), (-0.05, y + radius, z + 0.11)],
                   [(-0.13, y + radius * 0.55, z + 0.06), (0.13, y + radius * 0.55, z + 0.12), (0.05, y + radius, z + 0.1), (-0.05, y + radius, z + 0.08)])
            p.hexa('nose', [(-0.075, y + radius * 0.86, z + 0.101), (0.085, y + radius * 0.86, z + 0.155), (0.05, y + radius, z + 0.14), (-0.05, y + radius, z + 0.12)],
                   [(-0.075, y + radius * 0.86, z + 0.05), (0.085, y + radius * 0.86, z + 0.1), (0.05, y + radius, z + 0.09), (-0.05, y + radius, z + 0.07)])
    return p


def ring(w, h, y, n=12):
    return [(w * math.sin(k * math.tau / n), y + h * math.cos(k * math.tau / n)) for k in range(n)]


def marking(b, x, y, z, w, d):
    """Team panel lying on top of a wing, both sides."""
    for s in (-1, 1):
        b.box('accent', (w, 0.02, d), (s * x, y, z), bevel=0.0)


def canopy(b, z0, z1, y, w, h, frames=3):
    b.skin('glass', [(z0, ring(w * 0.55, h * 0.35, y)), (z0 + (z1 - z0) * 0.25, ring(w, h, y)), (z1 - (z1 - z0) * 0.22, ring(w, h * 0.95, y)), (z1, ring(w * 0.6, h * 0.4, y))])
    for i in range(frames):
        z = z0 + (z1 - z0) * (i + 1) / (frames + 1)
        b.tube('paint', [(x, yy, z) for x, yy in ring(w * 1.02, h * 1.02, y)[-3:] + ring(w * 1.02, h * 1.02, y)[:4]], 0.025, seg=4)


def tail(b, z, y, span, height):
    wing(b, 'paint', (0.12, y, z + 0.75, z - 0.15), (span, y + 0.02, z + 0.35, z - 0.15), t=0.1)
    fin(b, 'paint', 0.0, y + 0.15, (z + 0.9, z - 0.35), (z + 0.15, z - 0.35), height)
    b.box('accent', (0.13, height * 0.4, 0.3), (0, y + 0.15 + height * 0.5, z - 0.08), bevel=0.0)


def legs_down(x, z, top, r, parts_name='gear'):
    g = Part(parts_name, origin=(0, top, z))
    for s in (-1, 1):
        g.tube('metal', [(s * x, top, z), (s * (x + 0.12), r, z + 0.1)], 0.06, seg=6)
        g.cyl('tyre', r, 0.2, (s * (x + 0.12), r, z + 0.1), axis='x', seg=16, bevel=0.04)
        g.cyl('metal', r * 0.45, 0.22, (s * (x + 0.12), r, z + 0.1), axis='x', seg=8)
        g.box('paint', (0.05, (top - r) * 0.7, 0.3), (s * (x + 0.24), r + 0.2, z + 0.08), bevel=0.01)
    return g


def bf109():
    b, c = begin('GermanBf109')
    Y = 1.75
    fuselage(b, 'paint', [(-4.4, 0.05, 0.14, Y + 0.25), (-3.6, 0.2, 0.32, Y + 0.15), (-1.8, 0.38, 0.52, Y), (0.0, 0.45, 0.6, Y), (1.6, 0.44, 0.55, Y), (2.7, 0.4, 0.45, Y)], n=14, flat=0.85)
    fuselage(b, 'nose', [(2.7, 0.405, 0.455, Y), (3.15, 0.34, 0.36, Y)], n=14, flat=0.9)
    b.box('dark', (0.35, 0.16, 0.9), (0, Y - 0.72, 2.1), bevel=0.05)   # oil cooler
    for s in (-1, 1):
        for i in range(5):
            b.box('dark', (0.06, 0.07, 0.14), (s * 0.43, Y + 0.12, 1.5 + i * 0.2), bevel=0.0)   # exhaust stubs
    wing(b, 'paint', (0.3, Y - 0.35, 1.25, -0.65), (4.9, Y + 0.05, 0.55, -0.35), t=0.2)
    for s in (-1, 1):
        b.box('belly', (1.2, 0.05, 0.6), (s * 1.5, Y - 0.42, 0.0), bevel=0.01)
        b.cyl('metal', 0.03, 0.4, (s * 2.4, Y - 0.14, 1.15), axis='z', seg=6)
    marking(b, 3.3, Y + 0.01, 0.1, 0.9, 0.45)
    canopy(b, -1.1, 0.8, Y + 0.55, 0.3, 0.34)
    tail(b, -4.0, Y + 0.15, 1.6, 1.1)
    g = legs_down(1.0, 0.7, Y - 0.3, 0.33)
    b.cyl('tyre', 0.14, 0.1, (0, 0.55, -3.9), axis='x', seg=10)
    b.tube('metal', [(0, Y - 0.1, -3.8), (0, 0.55, -3.9)], 0.04, seg=5)
    export([b, prop(Y, 3.15, 1.5, 0.3), g], 'GermanBf109', 'Units', texture=1536, muzzle=(0, Y, 3.4))


def yak3():
    b, c = begin('SovietYak3')
    Y = 1.65
    fuselage(b, 'paint', [(-4.1, 0.05, 0.12, Y + 0.2), (-3.3, 0.2, 0.3, Y + 0.12), (-1.6, 0.38, 0.5, Y), (0.0, 0.44, 0.56, Y), (1.6, 0.43, 0.5, Y), (2.6, 0.34, 0.37, Y)], n=14, flat=0.95)
    fuselage(b, 'nose', [(2.6, 0.345, 0.375, Y), (2.95, 0.27, 0.28, Y)], n=14)
    b.box('dark', (0.5, 0.2, 1.1), (0, Y - 0.72, -0.5), bevel=0.08)    # belly radiator
    for s in (-1, 1):
        for i in range(5):
            b.box('dark', (0.06, 0.07, 0.14), (s * 0.41, Y + 0.14, 1.4 + i * 0.2), bevel=0.0)
    wing(b, 'paint', (0.3, Y - 0.35, 1.2, -0.55), (4.6, Y - 0.02, 0.35, -0.3), t=0.19)
    marking(b, 3.0, Y - 0.05, 0.0, 0.85, 0.4)
    canopy(b, -1.2, 0.55, Y + 0.5, 0.28, 0.33)
    tail(b, -3.75, Y + 0.12, 1.55, 1.05)
    g = legs_down(1.05, 0.65, Y - 0.3, 0.3)
    b.cyl('tyre', 0.14, 0.1, (0, 0.5, -3.6), axis='x', seg=10)
    b.tube('metal', [(0, Y - 0.1, -3.5), (0, 0.5, -3.6)], 0.04, seg=5)
    export([b, prop(Y, 2.95, 1.45, 0.25), g], 'SovietYak3', 'Units', texture=1536, muzzle=(0, Y, 3.2))


def stuka():
    b, c = begin('GermanStuka')
    Y = 2.2
    fuselage(b, 'paint', [(-5.2, 0.06, 0.18, Y + 0.25), (-4.2, 0.24, 0.38, Y + 0.15), (-2.0, 0.42, 0.6, Y), (0.2, 0.55, 0.72, Y), (2.0, 0.52, 0.66, Y), (3.0, 0.42, 0.52, Y)], n=14, flat=0.72)
    fuselage(b, 'nose', [(3.0, 0.43, 0.53, Y), (3.45, 0.34, 0.4, Y)], n=14, flat=0.85)
    b.box('dark', (0.5, 0.42, 0.55), (0, Y - 1.02, 2.55), bevel=0.14)   # chin radiator
    for s in (-1, 1):   # inverted gull wing
        wing(b, 'paint', (0.35, Y - 0.25, 1.5, -0.9), (1.9, Y - 0.85, 1.35, -0.8), t=0.28, side=s)
        wing(b, 'paint', (1.9, Y - 0.85, 1.35, -0.8), (6.3, Y - 0.2, 0.55, -0.55), t=0.22, side=s)
        # fixed spatted gear at the bend
        b.hexa('paint', [(s * 1.75, 0.55, 1.0), (s * 2.05, 0.55, 1.0), (s * 2.05, 0.55, 0.3), (s * 1.75, 0.55, 0.3)],
               [(s * 1.78, Y - 0.9, 0.85), (s * 2.02, Y - 0.9, 0.85), (s * 2.02, Y - 0.9, 0.25), (s * 1.78, Y - 0.9, 0.25)])
        b.prism('paint', [(-0.1, 0.4), (0.3, 0.72), (1.0, 0.72), (1.35, 0.45), (1.0, 0.25), (0.3, 0.25)], 0.4, x=s * 1.9, bevel=0.1)
        b.cyl('tyre', 0.34, 0.24, (s * 1.9, 0.34, 0.65), axis='x', seg=16, bevel=0.05)
        b.tube('metal', [(s * 3.3, Y - 0.75, 0.6), (s * 3.3, Y - 0.95, 0.7)], 0.05, seg=5)
        b.cyl('warhead', 0.13, 0.8, (s * 3.3, Y - 1.05, 0.55), axis='z', seg=10, bevel=0.04)   # wing bombs
    b.cyl('warhead', 0.24, 1.5, (0, Y - 1.0, 0.2), axis='z', seg=12, bevel=0.1)   # centre bomb
    marking(b, 4.4, Y - 0.36, 0.1, 1.1, 0.55)
    canopy(b, -1.9, 0.9, Y + 0.68, 0.34, 0.4, frames=5)
    b.tube('metal', [(0, Y + 0.95, -1.7), (0, Y + 1.0, -2.3)], 0.035, seg=5)   # rear gun
    tail(b, -4.75, Y + 0.15, 2.3, 1.25)
    for s in (-1, 1):
        b.tube('metal', [(s * 1.4, Y + 0.14, -4.6), (s * 0.3, Y - 0.2, -4.5)], 0.04, seg=5)   # tail struts
    b.cyl('tyre', 0.18, 0.12, (0, 0.75, -4.6), axis='x', seg=10)
    b.tube('metal', [(0, Y - 0.1, -4.5), (0, 0.75, -4.6)], 0.05, seg=5)
    export([b, prop(Y, 3.45, 1.7, 0.34)], 'GermanStuka', 'Units', texture=1536, muzzle=(0, Y - 0.6, 1.5))


def il2():
    b, c = begin('SovietIl2')
    Y = 1.95
    fuselage(b, 'paint', [(-5.0, 0.06, 0.16, Y + 0.2), (-4.0, 0.24, 0.36, Y + 0.12), (-2.0, 0.44, 0.58, Y), (0.0, 0.56, 0.7, Y), (1.8, 0.52, 0.62, Y), (3.0, 0.38, 0.44, Y)], n=14, flat=0.82)
    fuselage(b, 'nose', [(3.0, 0.385, 0.445, Y), (3.4, 0.29, 0.31, Y)], n=14)
    b.box('dark', (0.3, 0.18, 0.7), (0, Y + 0.55, 1.7), bevel=0.08)   # dorsal air intake
    for s in (-1, 1):
        for i in range(6):
            b.box('dark', (0.07, 0.08, 0.14), (s * 0.5, Y + 0.18, 1.0 + i * 0.22), bevel=0.0)
    wing(b, 'paint', (0.4, Y - 0.45, 1.55, -0.95), (6.4, Y - 0.05, 0.3, -0.7), t=0.26)
    for s in (-1, 1):
        b.skin('paint', [(z, [(s * 1.7 + x, y) for x, y in ring(w, w, Y - 0.55, 10)]) for z, w in ((-1.3, 0.06), (-0.6, 0.26), (0.9, 0.28), (1.45, 0.16))])   # gear fairings
        b.cyl('metal', 0.045, 0.9, (s * 2.7, Y - 0.25, 1.3), axis='z', seg=6)   # cannon
        for k in range(3):
            b.cyl('warhead', 0.06, 0.9, (s * (3.2 + k * 0.5), Y - 0.48, 0.3), axis='z', seg=8)
    marking(b, 4.4, Y - 0.07, -0.05, 1.1, 0.5)
    canopy(b, -1.6, 0.7, Y + 0.65, 0.33, 0.38, frames=4)
    tail(b, -4.55, Y + 0.12, 2.2, 1.2)
    g = legs_down(1.55, 0.55, Y - 0.5, 0.36)
    b.cyl('tyre', 0.18, 0.12, (0, 0.65, -4.4), axis='x', seg=10)
    b.tube('metal', [(0, Y - 0.1, -4.3), (0, 0.65, -4.4)], 0.05, seg=5)
    export([b, prop(Y, 3.4, 1.65, 0.3), g], 'SovietIl2', 'Units', texture=1536, muzzle=(0, Y - 0.3, 1.8))


BUILD = {'GermanBf109': bf109, 'SovietYak3': yak3, 'GermanStuka': stuka, 'SovietIl2': il2}

if __name__ == '__main__':
    for uid in (sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else BUILD):
        BUILD[uid]()
