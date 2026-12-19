"""Defensive bunkers (8 x 8 m, entrance / firing slits towards +z): a German concrete pillbox and a Soviet log-and-earth bunker.
Run: blender -b --python Tools/Blender/models/bunker.py [-- GermanBunker SovietBunker]
Writes Assets/_Project/Models/Buildings/<name>.fbx; the 'accent' pennant is recoloured per team by Unity."""
import math
import os
import random
import sys

sys.path.append(os.path.join(os.path.dirname(__file__), '..'))
sys.path.append(os.path.dirname(__file__))
import lib  # noqa: E402
from lib import Part, export  # noqa: E402
from parts import sandbags, crate  # noqa: E402

W = D = 8.0


def setup():
    lib.reset()
    lib.AO_DISTANCE = 0.6
    lib.MUD = 1.0
    lib.PAINT.update({
        'earth': (0x5d4f39, 'noise', None), 'grass2': (0x5f6238, 'noise', None), 'slit': (0x151412, 'noise', None),
        'logs': (0x6b5435, 'slats', (0.28, 0.28)), 'conc': (0x8d8a7e, 'panel', (1.6, 1.2)), 'conc2': (0x77756b, 'noise', None),
        'sand': (0x8f825f, 'noise', None), 'steel': (0x5d6064, 'noise', None), 'wood': (0x6a5439, 'slats', (0.17, 0.17)),
        'camo': (0x57603a, 'noise', None), 'rebar': (0x6a3f26, 'noise', None),
    })


def ground(p, seed):
    """A ragged apron of churned earth round the bunker."""
    r = random.Random(seed)
    n = 24
    low, high = [], []
    for i in range(n):
        a = i * math.tau / n
        c, s = math.cos(a), math.sin(a)
        k = min(W / 2 / max(abs(c), 1e-3), D / 2 / max(abs(s), 1e-3)) * r.uniform(0.96, 1.04)
        low.append((c * k, s * k))
        high.append((c * k * 0.9, s * k * 0.9))
    p.loft('earth', low, 0.0, high, 0.1, bevel=0.0)


def slits(p, y, z, xs, w=1.1, h=0.34, mat='slit'):
    for x in xs:
        p.box(mat, (w, h, 0.12), (x, y, z), bevel=0.0)
        p.box('conc2', (w + 0.5, 0.12, 0.2), (x, y + h, z + 0.03), bevel=0.0)       # lintel
        p.box('conc2', (w + 0.5, 0.1, 0.24), (x, y - 0.1, z + 0.05), bevel=0.0)     # sill


def pennant(p, x, y, z):
    p.box('steel', (0.06, 2.2, 0.06), (x, y, z), bevel=0.0)
    p.box('accent', (0.9, 0.55, 0.04), (x + 0.48, y + 1.6, z), bevel=0.0)


def german():
    setup()
    p = Part('bunker')
    ground(p, 3)
    p.box('conc2', (7.4, 0.3, 7.2), (0, 0.0, 0.0), bevel=0.0)                               # foundation slab
    # main block: side profile (z, y) with sloped front face, chamfered rear
    p.prism('conc', [(-3.4, 0.2), (3.4, 0.2), (3.4, 1.7), (3.0, 2.5), (-3.0, 2.5), (-3.4, 1.9)], 6.6, bevel=0.1)
    p.box('conc2', (6.9, 0.28, 6.6), (0, 2.5, -0.1), bevel=0.05)                              # roof slab, overhanging
    p.box('earth', (5.6, 0.22, 5.0), (0, 2.78, -0.4), bevel=0.1)                              # earth and turf on top
    p.box('camo', (3.2, 0.14, 2.4), (-0.8, 3.0, -0.5), bevel=0.06)
    # firing slits across the front and one in each flank
    slits(p, 1.55, 3.42, (-2.0, 0.0, 2.0))
    for s in (-1, 1):
        p.box('slit', (0.12, 0.34, 0.9), (s * 3.34, 1.55, 0.2), bevel=0.0)
        p.box('conc2', (0.2, 0.12, 1.4), (s * 3.36, 1.9, 0.2), bevel=0.0)
    # armoured door at the rear corner and a stepped entrance
    p.box('steel', (1.0, 1.6, 0.1), (-2.4, 0.3, -3.46), bevel=0.02)
    p.box('conc2', (1.6, 0.18, 0.8), (-2.4, 0.15, -3.9), bevel=0.0)
    # ventilation cowl and periscope on the roof
    p.cyl('steel', 0.3, 0.7, (2.0, 3.25, -1.6), seg=10)
    p.cyl('steel', 0.34, 0.1, (2.0, 3.65, -1.6), seg=10)
    p.box('steel', (0.5, 0.35, 0.5), (-1.8, 2.92, 1.2), bevel=0.04)
    p.box('slit', (0.34, 0.1, 0.06), (-1.8, 3.1, 1.46), bevel=0.0)
    # sandbag aprons and a few crates
    sandbags(p, [(-3.6, 3.2), (-1.0, 3.9), (1.0, 3.9), (3.6, 3.2)], rows=2)
    crate(p, 3.4, -2.4, 0.6)
    crate(p, 3.5, -1.6, 0.45)
    # tank traps: three crossed girders
    for x in (-2.6, 0.0, 2.6):
        for yaw in (0, 60, 120):
            with p.rot((x, 0.0, 4.4), yaw=0, pitch=0, roll=yaw):
                p.box('steel', (0.12, 1.1, 0.12), (x, 0.0, 4.4), bevel=0.0)
    pennant(p, -3.0, 2.78, -2.6)
    export([p], 'GermanBunker', 'Buildings', texture=2048, clean=False)


def soviet():
    setup()
    p = Part('bunker')
    ground(p, 5)
    p.box('earth', (7.6, 0.3, 7.4), (0, 0.0, 0.0), bevel=0.0)
    # log walls, laid in courses
    for i in range(7):
        y = 0.15 + i * 0.3
        for s in (-1, 1):
            p.box('logs', (0.5, 0.3, 6.4), (s * 3.0, y, 0.0), bevel=0.1)
        p.box('logs', (5.6, 0.3, 0.5), (0, y, -3.0), bevel=0.1)
        if i not in (4, 5):
            p.box('logs', (5.6, 0.3, 0.5), (0, y, 3.0), bevel=0.1)
    # the open slit under the roof line at the front, framed in planks
    p.box('slit', (4.4, 0.55, 0.2), (0, 1.35, 3.05), bevel=0.0)
    for x in (-1.5, 1.5):
        p.box('wood', (0.18, 0.7, 0.3), (x, 1.3, 3.1), bevel=0.0)
    # roof: heavy beams under a mound of earth and turf
    p.box('logs', (6.8, 0.3, 7.0), (0, 2.25, 0.0), bevel=0.1)
    p.prism('earth', [(-3.5, 2.5), (3.5, 2.5), (2.4, 3.15), (-2.4, 3.3)], 6.8, bevel=0.12)
    p.box('grass2', (4.4, 0.12, 4.6), (0, 3.2, -0.2), bevel=0.08)
    # earth banked against the sides and back
    for s in (-1, 1):
        p.prism('earth', [(-3.6, 0.1), (3.6, 0.1), (2.4, 1.7), (-2.4, 1.9)], 1.4, x=s * 3.7, bevel=0.15)
    p.prism('earth', [(-4.6, 0.1), (-3.0, 0.1), (-3.0, 2.0), (-3.9, 1.5)], 6.2, bevel=0.15)
    # entrance at the rear, sandbag screen and an ammunition crate stack
    p.box('wood', (1.0, 1.5, 0.12), (-1.8, 0.2, -3.28), bevel=0.0)
    sandbags(p, [(-3.4, 3.7), (-1.2, 4.2), (1.2, 4.2), (3.4, 3.7)], rows=2)
    crate(p, 3.3, -2.3, 0.6)
    crate(p, 3.4, -1.5, 0.5)
    # a stovepipe, two hedgehogs and a flag
    p.cyl('steel', 0.1, 1.0, (-2.2, 3.7, -1.8), seg=8)
    for x in (-2.8, 2.8):
        for roll in (0, 60, 120):
            with p.rot((x, 0.0, 5.0), roll=roll):
                p.box('steel', (0.1, 1.0, 0.1), (x, 0.0, 5.0), bevel=0.0)
    pennant(p, 3.0, 3.1, -2.6)
    export([p], 'SovietBunker', 'Buildings', texture=2048, clean=False)


if __name__ == '__main__':
    names = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else ['GermanBunker', 'SovietBunker']
    for n in names:
        {'GermanBunker': german, 'SovietBunker': soviet}[n]()
