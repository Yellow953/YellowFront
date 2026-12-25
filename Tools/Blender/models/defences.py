"""Static defences, footprint 6 x 6 m: machine gun nests, dug-in anti-tank guns, heavy AA guns.
Each exports `body` (the emplacement) and `turret` (mount, gun, shield, gunner), pivot on the middle axis, gun towards +z.
Run: blender -b --python Tools/Blender/models/defences.py -- <Id> [<Id> ...]"""
import math
import os
import random
import sys

sys.path.append(os.path.join(os.path.dirname(__file__), '..'))
sys.path.append(os.path.dirname(__file__))
import lib  # noqa: E402
from lib import Part, export  # noqa: E402
from vkit import start, wheel  # noqa: E402
from flak import crew_at  # noqa: E402


def begin(c):
    start(c, mud=0.0, ao=0.9)
    german = c == 'german'
    lib.PAINT.update({
        'earth': (0x6e5a3e, 'noise', None), 'soil': (0x55432d, 'noise', None), 'grass': (0x5c6132, 'noise', None),
        'sandbag': (0xa59468, 'noise', None), 'sandbag2': (0x8b7b55, 'noise', None), 'log': (0x6b4a2c, 'noise', None),
        'logend': (0xb08a57, 'noise', None), 'iron': (0x6f766f, 'slats', (0.3, 0.3)), 'ammo': (0x55594a if german else 0x4a5236, 'noise', None),
    })
    b = Part('body')
    b.box('soil', (5.9, 0.56, 5.9), (0, -0.5, 0), bevel=0.0)
    return b


def polar(r, deg):
    """deg 0 = front (+z), positive to the right."""
    a = math.radians(deg)
    return r * math.sin(a), r * math.cos(a)


def bags(b, r, a0, a1, rows, seed=3, length=0.66):
    rr = random.Random(seed)
    for row in range(rows):
        step = math.degrees((length + 0.02) / r)
        n = max(1, round((a1 - a0) / step))
        step = (a1 - a0) / n
        for i in range(n - row % 2):
            a = a0 + step * (i + 0.5 + 0.5 * (row % 2))
            x, z = polar(r - row * 0.035, a)
            y = 0.04 + row * 0.22
            with b.rot((x, y, z), yaw=a + rr.uniform(-4, 4)):
                b.box('sandbag' if rr.random() < 0.65 else 'sandbag2', (length, 0.25, 0.44), (x, y, z), bevel=0.09)


def berm(b, inner, a0, a1, h, seg=14):
    """An earth bank: steep inside face at radius `inner`, sloping away outside."""
    rr = random.Random(5)
    step = (a1 - a0) / seg
    hs = [h * rr.uniform(0.9, 1.08) for _ in range(seg + 1)]
    for i in range(seg):
        a, c = a0 + step * i, a0 + step * (i + 1)

        def p(r, deg, y):
            x, z = polar(r, deg)
            return (max(-2.95, min(2.95, x)), y, max(-2.95, min(2.95, z)))
        b.hexa('earth', [p(inner, a, 0), p(inner, c, 0), p(inner + 1.0, c, 0), p(inner + 1.0, a, 0)],
               [p(inner + 0.1, a, hs[i]), p(inner + 0.1, c, hs[i + 1]), p(inner + 0.42, c, hs[i + 1]), p(inner + 0.42, a, hs[i])])


def log_wall(b, r, a0, a1, rows, seg=10):
    for row in range(rows):
        y = 0.14 + row * 0.2
        step = (a1 - a0) / seg
        for i in range(seg):
            (x0, z0), (x1, z1) = polar(r, a0 + step * i), polar(r, a0 + step * (i + 1))
            b.tube('log', [(x0, y, z0), (x1, y, z1)], 0.1, seg=7)
    for i in range(seg + 1):
        x, z = polar(r - 0.12, a0 + (a1 - a0) * i / seg)
        b.cyl('log', 0.09, rows * 0.2 + 0.2, (x, (rows * 0.2 + 0.2) / 2, z), seg=8)
        b.cyl('logend', 0.092, 0.02, (x, rows * 0.2 + 0.21, z), seg=8)


def flag(b, x, z, h=4.4, w=1.9, d=1.25):
    """Team flag on a pole, flying towards the middle of the emplacement."""
    s = -1 if x > 0 else 1
    b.cyl('metal', 0.055, h, (x, h / 2, z), seg=6)
    b.cyl('brass', 0.1, 0.12, (x, h + 0.04, z), seg=8)
    n = 5
    for i in range(n):
        x0, x1 = x + s * (0.05 + w * i / n), x + s * (0.05 + w * (i + 1) / n)
        z0, z1 = z + 0.12 * math.sin(i * 1.5), z + 0.12 * math.sin((i + 1) * 1.5)
        y0, y1 = h - d - 0.06 * i, h - d - 0.06 * (i + 1)
        b.hexa('accent', [(x0, y0, z0 - 0.02), (x1, y1, z1 - 0.02), (x1, y1, z1 + 0.02), (x0, y0, z0 + 0.02)],
               [(x0, y0 + d, z0 - 0.02), (x1, y1 + d, z1 - 0.02), (x1, y1 + d, z1 + 0.02), (x0, y0 + d, z0 + 0.02)])


def ground_panel(b, x, z, w, d, yaw=0.0):
    """An air-recognition panel pegged out flat: reads from straight above."""
    with b.rot((x, 0.1, z), yaw=yaw):
        b.box('accent', (w, 0.04, d), (x, 0.07, z), bevel=0.0)
        for s in (-1, 1):
            for t in (-1, 1):
                b.box('timber', (0.08, 0.14, 0.08), (x + s * w / 2, 0.04, z + t * d / 2), bevel=0.0)


def ammo_boxes(b, x, z, n, yaw=0.0):
    rr = random.Random(int(abs(x * 31 + z * 17)))
    for i in range(n):
        px, pz, py = x + (i % 3) * 0.44, z, 0.05 + (i // 3) * 0.27
        with b.rot((px, py, pz), yaw=yaw + rr.uniform(-6, 6)):
            b.box('ammo', (0.4, 0.26, 0.62), (px, py, pz), bevel=0.02)
            b.box('metal', (0.3, 0.02, 0.06), (px, py + 0.26, pz), bevel=0.0)


def mg_nest(uid, c):
    german = c == 'german'
    b = begin(c)
    b.box('timber', (2.8, 0.05, 2.8), (0, 0.05, 0), bevel=0.0)
    if german:
        bags(b, 2.35, -135, 135, 4)
        bags(b, 2.75, -100, 100, 2, seed=8)
        bags(b, 2.35, 150, 185, 2, seed=9)
        ground_panel(b, -1.85, -2.35, 1.7, 0.95, 8)
        ammo_boxes(b, 0.7, -2.3, 5, 4)
    else:
        berm(b, 1.95, -140, 140, 0.82)
        log_wall(b, 1.92, -125, 125, 4)
        # a small log-roofed dugout at the back
        for x in (-1.0, 1.0):
            for z in (-2.85, -1.95):
                b.cyl('log', 0.09, 0.9, (x - 0.9, 0.45, z), seg=8)
        for i in range(10):
            x = -1.9 - 0.02 + i * 0.22
            b.cyl('log', 0.11, 1.25, (x, 0.98, -2.35), axis='z', seg=8)
            b.cyl('logend', 0.095, 0.02, (x, 0.98, -1.715), axis='z', seg=8)
        b.box('earth', (1.9, 0.18, 0.8), (-0.93, 1.05, -2.45), bevel=0.06)
        ground_panel(b, -0.93, -2.45, 1.5, 0.6)
        b.box('accent', (1.5, 0.06, 0.65), (-0.93, 1.23, -2.45), bevel=0.0)
        ammo_boxes(b, 0.55, -2.3, 5, -6)
    flag(b, 2.6, -2.5)
    t = Part('turret', origin=(0, 0.1, 0))
    GY = 1.38
    t.cyl('dark', 0.34, 0.07, (0, 0.14, 0), seg=14)
    for a in (0, 130, 230):   # tripod
        x, z = polar(0.62, a)
        t.tube('metal', [(0, 1.05, 0.05), (x, 0.14, z)], 0.04, seg=6)
    t.cyl('metal', 0.06, 0.3, (0, 1.12, 0.05), seg=8)
    if german:   # MG 42 with a shield
        t.box('metal', (0.13, 0.17, 0.62), (0, GY - 0.09, 0.05), bevel=0.02)
        t.cyl('dark', 0.055, 0.7, (0, GY, 0.7), axis='z', seg=8)
        t.cyl('metal', 0.065, 0.1, (0, GY, 1.09), axis='z', seg=8)
        t.box('timber', (0.09, 0.16, 0.3), (0, GY - 0.12, -0.4), bevel=0.02)
    else:        # Maxim M1910 with its water jacket and shield
        t.box('metal', (0.16, 0.2, 0.55), (0, GY - 0.1, 0.0), bevel=0.02)
        t.cyl('paint', 0.11, 0.66, (0, GY, 0.6), axis='z', seg=12, bevel=0.02)
        t.cyl('metal', 0.04, 0.2, (0, GY, 1.03), axis='z', seg=8)
    for s in (-1, 1):
        t.box('paint', (0.42, 0.6, 0.05), (s * 0.31, GY - 0.3, 0.32), bevel=0.01)
        t.box('accent', (0.26, 0.2, 0.012), (s * 0.31, GY - 0.02, 0.35), bevel=0.0)
    t.box('ammo', (0.24, 0.24, 0.34), (-0.34, GY - 0.3, 0.0), bevel=0.02)
    crew_at(t, c, 0.0, -0.42, -0.95, 0, crouch=0.55)
    crew_at(t, c, -0.72, -0.62, -0.35, 25, crouch=0.8)
    export([b, t], uid, 'Buildings', texture=1024, muzzle=(0, GY, 1.16))


def at_emplacement(uid, c):
    german = c == 'german'
    b = begin(c)
    b.cyl('earth', 2.25, 0.04, (0, 0.07, 0), seg=28)
    # a crescent parapet, kept below the barrel so it can swing all round
    if german:
        berm(b, 2.45, -130, 130, 0.4)
        bags(b, 2.5, -112, 112, 4)
    else:
        berm(b, 2.3, -140, 140, 0.78)
        bags(b, 2.42, -105, 105, 3, seed=12)
        log_wall(b, 2.16, 95, 135, 3, seg=3)
        log_wall(b, 2.16, -135, -95, 3, seg=3)
    ammo_boxes(b, -2.2, -2.5, 6, 12)
    for i in range(6):
        x = 0.3 + i * 0.17
        b.cyl('brass', 0.06, 0.55, (x, 0.12, -2.55), axis='z', seg=8)
        b.cyl('warhead', 0.055, 0.2, (x, 0.12, -2.19), axis='z', seg=8, bevel=0.02)
    b.box('timber', (1.3, 0.05, 0.75), (0.73, 0.02, -2.45), bevel=0.0)
    flag(b, 2.65, -2.5)
    t = Part('turret', origin=(0, 0.1, 0))
    GY = 1.3
    for s in (-1, 1):
        wheel(t, s, 0.85, 0.15, 0.48, 0.2)
        t.tube('paint', [(s * 0.25, 0.5, 0.05), (s * 0.55, 0.22, -0.9), (s * 0.7, 0.13, -1.75)], 0.08, seg=8)
        t.box('metal', (0.28, 0.26, 0.07), (s * 0.72, 0.05, -1.83), bevel=0.01)
    t.cyl('metal', 0.07, 1.7, (0, 0.48, 0.15), axis='x', seg=8)
    t.box('paint', (0.55, 0.45, 0.5), (0, 0.45, 0.1), bevel=0.05)
    t.box('paint', (0.22, 0.45, 0.3), (0, 0.8, 0.1), bevel=0.03)
    for s in (-1, 1):
        t.hexa('paint', [(s * 0.13, 0.55, 0.55), (s * 1.05, 0.55, 0.4), (s * 1.05, 0.55, 0.46), (s * 0.13, 0.55, 0.61)],
               [(s * 0.13, GY + 0.55, 0.3), (s * 0.95, GY + 0.36, 0.16), (s * 0.95, GY + 0.36, 0.22), (s * 0.13, GY + 0.55, 0.36)])
        t.box('accent', (0.55, 0.32, 0.02), (s * 0.6, GY - 0.22, 0.54), bevel=0.0)
    t.box('metal', (0.24, 0.27, 1.0), (0, GY - 0.13, -0.2), bevel=0.04)
    t.cyl('paint', 0.11, 1.1, (0, GY - 0.15, 0.85), axis='z', seg=10, bevel=0.02)
    L = 2.82 if german else 2.72
    t.cyl('paint', 0.068, L, (0, GY, L / 2), axis='z', seg=12)
    t.box('paint', (0.24, 0.17, 0.28), (0, GY - 0.085, L), bevel=0.02)
    t.cyl('tyre', 0.045, 0.02, (0, GY, L + 0.145), axis='z', seg=10)
    crew_at(t, c, -0.55, -0.42, -0.7, 8, crouch=0.55)
    crew_at(t, c, 0.52, -0.25, -1.0, -12, crouch=0.45)
    export([b, t], uid, 'Buildings', texture=1536, muzzle=(0, GY, L + 0.16))


def flak_emplacement(uid, c):
    german = c == 'german'
    b = begin(c)
    # platform: planks (German) or round logs (Soviet) with the cruciform base on it
    b.cyl('timber' if german else 'earth', 2.2, 0.16, (0, 0.14, 0), seg=10 if german else 24, bevel=0.02)
    if not german:
        for i in range(17):
            x = -1.84 + i * 0.23
            b.cyl('log', 0.1, 2 * math.sqrt(2.1 ** 2 - x * x), (x, 0.2, 0), axis='z', seg=7)
    for yaw in (45, 135, 225, 315):   # outriggers on the diagonals
        with b.rot((0, 0.3, 0), yaw=yaw):
            b.box('paint', (0.36, 0.18, 2.05), (0, 0.24, 1.05), bevel=0.04)
            b.cyl('metal', 0.26, 0.12, (0, 0.34, 1.95), seg=12, bevel=0.02)
    b.cyl('paint', 0.62, 0.42, (0, 0.5, 0), seg=16, bevel=0.05)
    if german:
        bags(b, 2.55, -150, 150, 4)
        bags(b, 2.92, -125, -60, 2, seed=6)
        bags(b, 2.92, 60, 125, 2, seed=7)
    else:
        berm(b, 2.25, -145, 145, 0.8, seg=16)
        bags(b, 2.36, -145, 145, 3, seed=21)
    ammo_boxes(b, -2.55, -2.55, 6, 15)
    ground_panel(b, 1.0, -2.55, 1.5, 0.75, -5)
    flag(b, 2.65, -2.45, h=4.6)
    t = Part('turret', origin=(0, 0.72, 0))
    PY, EL = 1.85, 45.0
    t.cyl('dark', 0.66, 0.09, (0, 0.75, 0), seg=20)
    t.cyl('paint', 0.46, 0.4, (0, 0.98, 0), seg=14, bevel=0.04)
    for s in (-1, 1):
        t.prism('paint', [(-0.5, 1.1), (0.45, 1.1), (0.2, PY + 0.2), (-0.2, PY + 0.2)], 0.12, x=s * 0.36, bevel=0.02)
        t.cyl('metal', 0.14, 0.14, (s * 0.46, PY, 0), axis='x', seg=10)
    t.box('timber', (1.9, 0.06, 0.7), (0, 0.8, -0.75), bevel=0.0)   # crew platform
    for s in (-1, 1):   # flak shield, open in the middle for the elevating barrel
        t.hexa('paint', [(s * 0.46, 1.05, 0.72), (s * 1.3, 1.05, 0.55), (s * 1.3, 1.05, 0.61), (s * 0.46, 1.05, 0.78)],
               [(s * 0.46, 2.45, 0.42), (s * 1.18, 2.2, 0.28), (s * 1.18, 2.2, 0.34), (s * 0.46, 2.45, 0.48)])
        t.box('accent', (0.6, 0.4, 0.02), (s * 0.86, 1.4, 0.73), bevel=0.0)
        t.tube('paint', [(s * 0.46, 1.1, 0.7), (s * 0.3, 0.9, 0.2)], 0.05, seg=6)
    L = 3.6 if german else 3.4
    with t.rot((0, PY, 0), pitch=EL):
        t.box('metal', (0.42, 0.42, 0.9), (0, PY - 0.21, -0.45), bevel=0.05)
        t.box('paint', (0.34, 0.16, 1.9), (0, PY - 0.3, 0.45), bevel=0.03)
        t.cyl('paint', 0.13, 1.6, (0, PY + 0.24, 0.6), axis='z', seg=10, bevel=0.02)   # recuperator
        t.cyl('paint', 0.16, 1.2, (0, PY, 0.5), axis='z', seg=12, bevel=0.02)
        t.cyl('paint', 0.11, 1.4, (0, PY, 1.7), axis='z', seg=12)
        t.cyl('paint', 0.085, L - 2.3, (0, PY, 2.3 + (L - 2.3) / 2), axis='z', seg=12)
        if german:
            t.cyl('dark', 0.11, 0.12, (0, PY, L), axis='z', seg=12, bevel=0.015)
        else:
            t.box('paint', (0.27, 0.21, 0.36), (0, PY - 0.105, L), bevel=0.03)   # muzzle brake
        t.cyl('tyre', 0.065, 0.02, (0, PY, L + 0.19), axis='z', seg=10)
    for s in (-1, 1):
        t.cyl('dark', 0.17, 0.05, (s * 0.58, 1.6, -0.1), axis='x', seg=12)   # hand wheels
    crew_at(t, c, -0.9, -0.1, -0.55, 12, crouch=0.35)
    crew_at(t, c, 0.9, -0.1, -0.6, -12, crouch=0.5)
    t.cyl('brass', 0.08, 0.75, (0.55, 1.45, -0.55), axis='z', seg=8)
    e = math.radians(EL)
    d = L + 0.2
    export([b, t], uid, 'Buildings', texture=1536, muzzle=(0, PY + d * math.sin(e), d * math.cos(e)))


BUILD = {
    'GermanMGNest': lambda: mg_nest('GermanMGNest', 'german'), 'SovietMGNest': lambda: mg_nest('SovietMGNest', 'soviet'),
    'GermanATGun': lambda: at_emplacement('GermanATGun', 'german'), 'SovietATGun': lambda: at_emplacement('SovietATGun', 'soviet'),
    'GermanFlakGun': lambda: flak_emplacement('GermanFlakGun', 'german'), 'SovietFlakGun': lambda: flak_emplacement('SovietFlakGun', 'soviet'),
}

if __name__ == '__main__':
    for uid in (sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else BUILD):
        BUILD[uid]()
