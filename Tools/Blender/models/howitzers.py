"""Towed field howitzers: leFH 18 (105 mm) and M-30 (122 mm), split trails, barrel at 30 degrees, with crews.
Run: blender -b --python Tools/Blender/models/howitzers.py -- <Id> [<Id> ...]"""
import math
import os
import sys

sys.path.append(os.path.join(os.path.dirname(__file__), '..'))
sys.path.append(os.path.dirname(__file__))
from lib import Part, export  # noqa: E402
from vkit import crew, start, wheel  # noqa: E402

EL = 30.0


def howitzer(uid, c):
    german = c == 'german'
    start(c, mud=0.9, ao=0.4)
    b = Part('body')
    R = 0.66 if german else 0.62
    PY, PZ = 1.2, -0.05
    for s in (-1, 1):
        wheel(b, s, 1.02, 0.0, R, 0.2 if german else 0.3)
        # split trails, box section, with spades
        b.tube('paint', [(s * 0.3, R, -0.1), (s * 0.85, 0.36, -1.7), (s * 1.3, 0.14, -3.1)], 0.11, seg=6)
        b.box('metal', (0.45, 0.42, 0.09), (s * 1.34, 0.0, -3.18), bevel=0.01)
        b.tube('metal', [(s * 1.1, 0.34, -2.65), (s * 1.28, 0.42, -2.75), (s * 1.34, 0.26, -2.95)], 0.025, seg=5)
    b.cyl('metal', 0.09, 2.05, (0, R, 0.0), axis='x', seg=8)
    b.box('paint', (0.8, 0.34, 0.6), (0, R - 0.05, -0.05), bevel=0.06)
    for s in (-1, 1):   # cheeks of the top carriage
        b.box('paint', (0.1, 0.62, 0.55), (s * 0.27, R, -0.1), bevel=0.02)
        b.cyl('metal', 0.11, 0.14, (s * 0.33, PY, PZ), axis='x', seg=10)
    # shield: two plates either side of the gun, top raked back
    top = 1.98 if german else 2.12
    for s in (-1, 1):
        b.hexa('paint', [(s * 0.23, 0.55, 0.36), (s * 0.9, 0.55, 0.3), (s * 0.9, 0.55, 0.36), (s * 0.23, 0.55, 0.42)],
               [(s * 0.23, top, 0.22), (s * 0.86, top - (0.22 if german else 0.05), 0.14), (s * 0.86, top - (0.22 if german else 0.05), 0.2), (s * 0.23, top, 0.28)])
        b.box('paint', (0.7, 0.06, 0.2), (s * 0.57, 0.5, 0.38), bevel=0.0)
        b.box('accent', (0.46, 0.3, 0.02), (s * 0.56, 1.25, 0.39), bevel=0.0)
        b.hexa('accent', [(s * 0.3, top - 0.32, 0.215), (s * 0.78, top - 0.34, 0.165), (s * 0.78, top - 0.34, 0.14), (s * 0.3, top - 0.32, 0.19)],
               [(s * 0.3, top - 0.08, 0.195), (s * 0.78, top - 0.2, 0.145), (s * 0.78, top - 0.2, 0.12), (s * 0.3, top - 0.08, 0.17)])
    L = 2.95 if german else 2.6
    with b.rot((0, PY, PZ), pitch=EL):
        b.box('metal', (0.3, 0.34, 0.6), (0, PY - 0.17, PZ - 0.5), bevel=0.04)   # breech
        b.box('paint', (0.34, 0.14, 1.7), (0, PY - 0.26, PZ + 0.35), bevel=0.03)   # cradle
        b.cyl('paint', 0.12, 1.45, (0, PY - 0.25, PZ + 0.55), axis='z', seg=10, bevel=0.02)
        r = 0.08 if german else 0.1
        if german:
            b.cyl('paint', 0.085, 1.1, (0, PY + 0.16, PZ + 0.35), axis='z', seg=10, bevel=0.02)   # recuperator on top
        b.cyl('paint', r * 1.35, 0.9, (0, PY, PZ + 0.25), axis='z', seg=12, bevel=0.02)
        b.cyl('paint', r, L - 0.6, (0, PY, PZ + 0.6 + (L - 0.6) / 2), axis='z', seg=12)
        if german:
            b.box('paint', (r * 3.4, r * 2.5, 0.32), (0, PY - r * 1.25, PZ + L - 0.1), bevel=0.03)
            for s in (-1, 1):
                b.box('tyre', (0.02, r * 1.3, 0.12), (s * r * 1.7, PY - r * 0.65, PZ + L - 0.1), bevel=0.0)
        else:
            b.cyl('paint', r * 1.18, 0.16, (0, PY, PZ + L - 0.08), axis='z', seg=12, bevel=0.01)
        b.cyl('tyre', r * 0.65, 0.02, (0, PY, PZ + L + (0.07 if german else 0.012)), axis='z', seg=10)
    b.cyl('dark', 0.11, 0.05, (-0.38, PY + 0.2, -0.3), axis='x', seg=10)   # sight and hand wheel
    b.box('dark', (0.08, 0.3, 0.08), (-0.38, PY + 0.15, -0.25), bevel=0.0)
    # ammunition
    for i in range(4):
        x = 1.75 + 0.22 * (i % 2)
        b.cyl('brass', 0.075, 0.36, (x, 0.18, -1.0 - i * 0.2), seg=8)
        b.cyl('warhead', 0.072, 0.26, (x, 0.49, -1.0 - i * 0.2), seg=8, bevel=0.03)
    b.box('timber', (0.55, 0.34, 0.9), (-1.95, 0.0, -1.5), bevel=0.02)
    crew(b, c, -0.62, -0.62, 6, crouch=0.6)
    crew(b, c, 0.66, -0.85, -12, crouch=0.15)
    crew(b, c, -0.2, -2.05, 4, crouch=0.35)
    b.cyl('brass', 0.08, 0.42, (-0.2, 1.05, -1.55), axis='z', seg=8)   # round in the loader's hands
    b.cyl('warhead', 0.076, 0.24, (-0.2, 1.05, -1.23), axis='z', seg=8, bevel=0.03)
    e = math.radians(EL)
    d = L + 0.1
    export([b], uid, 'Units', texture=1536, muzzle=(0, PY + d * math.sin(e), PZ + d * math.cos(e)))


BUILD = {'GermanHowitzer': lambda: howitzer('GermanHowitzer', 'german'), 'SovietHowitzer': lambda: howitzer('SovietHowitzer', 'soviet')}

if __name__ == '__main__':
    for uid in (sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else BUILD):
        BUILD[uid]()
