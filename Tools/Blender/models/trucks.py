"""Soviet ZIS-5V and German Opel Blitz 3-ton supply trucks, metres (about 6.0 x 2.4 x 2.6).
Run: blender -b --python Tools/Blender/models/trucks.py [-- soviet|german]"""
import math
import os
import sys

sys.path.append(os.path.join(os.path.dirname(__file__), '..'))
import lib  # noqa: E402
from lib import Part, export, reset  # noqa: E402
from parts import axles, headlight, bumper  # noqa: E402

STYLE = {
    'soviet': dict(paint=0x4a5632, canvas=0x6c6b4a, name='SovietTruck'),
    'german': dict(paint=0x59605d, canvas=0x7a7456, name='GermanTruck'),
}


def build(c):
    reset()
    k = STYLE[c]
    german = c == 'german'
    lib.AO_DISTANCE = 0.45
    lib.MUD = 1.15
    lib.PAINT.update({
        'paint': (k['paint'], 'noise', None), 'canvas': (k['canvas'], 'noise', None), 'dark': (0x1c1c1b, 'noise', None),
        'metal': (0x56534c, 'noise', None), 'tyre': (0x1b1a19, 'noise', None), 'glass': (0x2a3a40, 'noise', None),
        'wood': (0x7a5a34, 'slats', (0.14, 0.14)), 'lamp': (0xb5b5a0, 'noise', None), 'rust': (0x6a3f26, 'noise', None),
        'amber': (0xb77a1c, 'noise', None),
    })
    b = Part('body')
    # ---- chassis, wheels ----
    fz, rz = (1.95, -1.55) if not german else (2.1, -1.5)
    axles(b, 0.98, (fz, rz), 0.5, 0.34, seg=18, tread=16)
    b.box('dark', (1.7, 0.18, 6.2), (0, 0.66, -0.2), bevel=0.0)
    for s in (-1, 1):
        b.box('dark', (0.12, 0.26, 6.0), (s * 0.7, 0.58, -0.2), bevel=0.0)
        b.cyl('metal', 0.25, 0.9, (s * 0.55, 0.62, -0.6), axis='z', seg=12, bevel=0.03)
    b.cyl('metal', 0.07, 1.0, (0.6, 0.45, -3.0), axis='z', seg=8)
    # ---- hood, grille, fenders ----
    hz0, hz1 = fz - 0.7, fz + 1.05
    b.prism('paint', [(hz0, 1.0), (hz1, 1.0), (hz1 + 0.05, 1.45), (hz1 - 0.1, 1.75), (hz0, 1.78)], 1.15, bevel=0.07)
    for i in range(6):
        for s in (-1, 1):
            b.box('dark', (0.02, 0.28, 0.05), (s * 0.58, 1.1, hz0 + 0.45 + i * 0.11), bevel=0.0)
    b.box('metal', (0.9, 0.85, 0.08), (0, 0.98, hz1 + 0.06), bevel=0.02)
    for i in range(7):
        b.box('dark', (0.04, 0.78, 0.04), (-0.36 + i * 0.12, 1.0, hz1 + 0.11), bevel=0.0)
    b.cyl('metal', 0.05, 0.12, (0, 1.76, hz1 - 0.05), seg=8)
    for s in (-1, 1):
        b.prism('paint', [(fz - 0.7, 1.1), (fz - 0.5, 1.2), (fz + 0.5, 1.2), (fz + 0.85, 1.0), (fz + 0.9, 0.85), (fz + 0.7, 0.85),
                          (fz + 0.45, 1.0), (fz - 0.45, 1.0), (fz - 0.7, 0.9)], 0.42, x=s * 0.98, bevel=0.03)
        b.box('paint', (0.34, 0.05, 1.5), (s * 1.0, 0.82, fz - 1.4), bevel=0.01)
        headlight(b, s * 0.95, 1.38, fz + 0.75, 0.12)
        b.box('paint', (0.4, 0.05, 1.5), (s * 1.02, 1.0, rz), bevel=0.02)
        b.box('paint', (0.42, 0.34, 0.05), (s * 1.02, 1.0, rz + 0.78), bevel=0.02)
        b.box('paint', (0.42, 0.34, 0.05), (s * 1.02, 1.0, rz - 0.78), bevel=0.02)
    bumper(b, 0.75, hz1 + 0.34, 2.0)
    b.tube('metal', [(0, 0.8, hz1 + 0.45), (0, 0.9, hz1 + 0.55), (0, 0.97, hz1 + 0.45)], 0.03, seg=5)
    # ---- cab ----
    z0, z1 = hz0 - 0.15, hz0 + 1.35
    cab_top = 2.45
    b.prism('paint', [(z0 - 0.05, 0.95), (z1, 0.95), (z1, 1.55), (z1 - 0.12, cab_top), (z0 + 0.1, cab_top), (z0 - 0.05, cab_top - 0.1)], 1.9, bevel=0.06)
    belt = 1.65
    for s in (-1, 1):
        b.box('dark', (0.025, 0.56, 1.06), (s * 0.96, belt + 0.07, (z0 + z1) / 2 - 0.05), bevel=0.0)
        b.box('glass', (0.03, 0.5, 1.0), (s * 0.97, belt + 0.1, (z0 + z1) / 2 - 0.05), bevel=0.0)
        b.box('metal', (0.05, 0.05, 0.16), (s * 0.99, belt - 0.12, z1 - 0.35), bevel=0.0)
        b.box('dark', (0.02, 1.2, 0.025), (s * 0.96, 0.98, z1 - 0.1), bevel=0.0)
        b.tube('metal', [(s * 0.96, belt + 0.45, z1 - 0.05), (s * 1.18, belt + 0.55, z1 + 0.1), (s * 1.18, belt + 0.25, z1 + 0.1)], 0.018, seg=4)
        b.box('dark', (0.1, 0.34, 0.06), (s * 1.2, belt + 0.12, z1 + 0.1), bevel=0.0)
        b.box('accent', (0.012, 0.3, 0.8), (s * 0.975, 1.0, (z0 + z1) / 2 - 0.1), bevel=0.0)  # door marking
    b.box('dark', (1.62, 0.6, 0.05), (0, belt + 0.1, z1), bevel=0.0)
    b.box('glass', (1.5, 0.52, 0.04), (0, belt + 0.14, z1 + 0.02), bevel=0.0)
    b.box('glass', (1.1, 0.4, 0.03), (0, belt + 0.18, z0 - 0.07), bevel=0.0)
    b.box('accent', (1.0, 0.012, 0.8), (0, cab_top + 0.002, (z0 + z1) / 2), bevel=0.0)  # roof recognition panel
    # ---- cargo bed with wooden sides and a tarp over bows ----
    bz0 = z0 - 0.3
    bz1 = rz - (1.6 if not german else 1.75)
    bed_len = bz0 - bz1
    bed_c = (bz0 + bz1) / 2
    b.box('wood', (2.2, 0.16, bed_len), (0, 1.1, bed_c), bevel=0.02)
    for s in (-1, 1):
        b.box('wood', (0.08, 0.55, bed_len), (s * 1.1, 1.26, bed_c), bevel=0.015)
        for i in range(7):
            b.box('metal', (0.12, 0.6, 0.07), (s * 1.12, 1.22, bz1 + 0.2 + i * (bed_len - 0.4) / 6), bevel=0.0)
        b.box('dark', (0.12, 0.12, bed_len), (s * 1.0, 0.98, bed_c), bevel=0.0)
    b.box('wood', (2.2, 0.7, 0.08), (0, 1.26, bz0 - 0.04), bevel=0.015)
    b.box('wood', (2.2, 0.55, 0.08), (0, 1.26, bz1 + 0.04), bevel=0.015)
    b.box('lamp', (0.14, 0.1, 0.04), (-0.8, 1.0, bz1 - 0.04), bevel=0.0)
    b.box('amber', (0.14, 0.1, 0.04), (0.8, 1.0, bz1 - 0.04), bevel=0.0)
    n = 9

    def arch(w, h, y):
        return [(w * math.cos(math.pi * i / n), y + h * math.sin(math.pi * i / n)) for i in range(n + 1)]

    sections = [(bz1 + 0.05, arch(1.0, 0.1, 1.5)), (bz1 + 0.18, arch(1.04, 0.85, 1.5)), (bz1 + bed_len * 0.5, arch(1.06, 0.95, 1.5)),
                (bz0 - 0.18, arch(1.04, 0.85, 1.5)), (bz0 - 0.05, arch(1.0, 0.1, 1.5))]
    b.skin('canvas', sections, bevel=0.0)
    for i in range(6):  # lashing straps across the tarp
        zz = bz1 + 0.5 + i * (bed_len - 1.0) / 5
        b.tube('dark', [(1.075 * math.cos(math.pi * j / 10), 1.5 + 0.97 * math.sin(math.pi * j / 10), zz) for j in range(11)], 0.018, seg=4)
    b.box('accent', (1.0, 0.012, 1.3), (0, 2.46, bed_c), bevel=0.0)  # tarp recognition panel
    if german:
        b.cyl('tyre', 0.46, 0.2, (-1.18, 0.62, fz - 1.1), axis='x', seg=18)  # spare wheel
        b.cyl('metal', 0.2, 0.22, (-1.18, 0.62, fz - 1.1), axis='x', seg=10)
    else:
        b.box('paint', (0.3, 0.3, 0.45), (1.1, 0.86, rz + 1.35), bevel=0.04)  # tool box
        b.cyl('metal', 0.2, 0.5, (-1.1, 0.8, rz + 1.2), axis='x', seg=10)     # fuel drum
    export([b], k['name'], 'Units', texture=1536)


if __name__ == '__main__':
    which = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else ['soviet', 'german']
    for c in which:
        build(c)
