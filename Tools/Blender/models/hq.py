"""Headquarters landmarks: the Reichstag (German) and the Kremlin (Soviet). Footprint 20 x 18 m, entrance faces +z.
Run: blender -b --python Tools/Blender/models/hq.py [-- GermanHQ SovietHQ]"""
import math
import os
import sys

sys.path.append(os.path.join(os.path.dirname(__file__), '..'))
sys.path.append(os.path.dirname(__file__))
import lib  # noqa: E402
from lib import export  # noqa: E402
from parts import walls, windows, gable_roof, hip_roof, fence, sandbags, crate, drum, lamp_post, lattice  # noqa: E402
from buildings import setup, flag, sandbag_nest, pad  # noqa: E402


def paints(**extra):
    lib.PAINT.update({
        'sandstone': (0xb3a58a, 'panel', (0.9, 0.5)), 'redbrick': (0x8a3f2c, 'panel', (0.5, 0.14)),
        'ochre': (0xc9a45a, 'noise', None), 'copper': (0x4f7a62, 'slats', (0.12, 0.12)),
        'slate': (0x4a4a4c, 'panel', (0.5, 0.35)), 'soot': (0x3a3631, 'noise', None), 'gold': (0xb89a3a, 'noise', None),
    })
    lib.PAINT.update(extra)


def dome(p, mat, x, y, z, r, h, seg=20):
    prof = [(0, 0)] + [(h * math.sin(a), r * math.cos(a)) for a in [i * math.pi / 2 / 8 for i in range(0, 9)]]
    prof[1] = (0.0, r)
    prof = [(0.0, 0.0), (0.0, r)] + [(h * math.sin(a), r * math.cos(a)) for a in [i * math.pi / 2 / 8 for i in range(1, 9)]]
    p.lathe(mat, prof, (x, y, z), seg=seg, axis='y')


def spire(p, mat, x, y, z, w0, w1, h):
    p.loft(mat, [(x - w0, z - w0), (x + w0, z - w0), (x + w0, z + w0), (x - w0, z + w0)], y,
           [(x - w1, z - w1), (x + w1, z - w1), (x + w1, z + w1), (x - w1, z + w1)], y + h, bevel=0.0)


def reichstag():
    p = setup(False)
    paints()
    lib.PAINT['wall'] = (0xb0a58d, 'panel', (0.9, 0.5))
    pad(p, 19.6, 17.6)
    cz = -0.8
    W, D, H = 15.6, 11.6, 8.6
    walls(p, 0, cz, W, D, H, 'sandstone', y=0.1)
    p.box('stone', (W + 0.12, 1.3, D + 0.12), (0, 0.1, cz), bevel=0.0)
    # window grid: three storeys on every face
    for y in (1.9, 4.2, 6.5):
        windows(p, '+z', 0, y, cz + D / 2, 9, 1.55, 0.7, 1.4)
        windows(p, '-z', 0, y, cz - D / 2, 9, 1.55, 0.7, 1.4)
        windows(p, '+x', W / 2, y, cz, 6, 1.7, 0.7, 1.4)
        windows(p, '-x', -W / 2, y, cz, 6, 1.7, 0.7, 1.4)
    p.box('trim', (W + 0.3, 0.3, D + 0.3), (0, H - 0.2, cz), bevel=0.0)
    p.box('trim', (W + 0.2, 0.2, D + 0.2), (0, 3.4, cz), bevel=0.0)
    # four corner towers
    for sx in (-1, 1):
        for sz in (-1, 1):
            tx, tz = sx * (W / 2 + 0.1), cz + sz * (D / 2 + 0.1)
            walls(p, tx, tz, 3.6, 3.6, 12.0, 'sandstone', y=0.1)
            for y in (2.0, 5.0, 8.0, 10.2):
                windows(p, '+z', tx, y, tz + 1.8, 2, 1.3, 0.55, 1.1)
                windows(p, '-z', tx, y, tz - 1.8, 2, 1.3, 0.55, 1.1)
                windows(p, '+x', tx + 1.8, y, tz, 2, 1.3, 0.55, 1.1)
                windows(p, '-x', tx - 1.8, y, tz, 2, 1.3, 0.55, 1.1)
            hip_roof(p, tx, 12.1, tz, 3.6, 3.6, 2.6, top=0.15, mat='slate', over=0.3)
    # grand portico: steps, six columns, entablature, pediment
    for i in range(5):
        p.box('stone', (11.0 - i * 0.2, 0.2, 3.4 - i * 0.5), (0, 0.1 + i * 0.2, cz + D / 2 + 0.2 + 1.9 - i * 0.2 + 0.6 * (4 - i) * 0.3), bevel=0.0)
    zc = cz + D / 2 + 2.6
    for i in range(6):
        x = -4.5 + i * 1.8
        p.cyl('sandstone', 0.46, 6.6, (x, 4.6, zc), seg=14)
        p.cyl('trim', 0.58, 0.3, (x, 1.45, zc), seg=14)
        p.cyl('trim', 0.58, 0.3, (x, 7.8, zc), seg=14)
    p.box('trim', (10.8, 0.9, 3.2), (0, 7.9, cz + D / 2 + 1.3), bevel=0.02)
    gable_roof(p, 0, 8.8, cz + D / 2 + 1.3, 10.8, 3.2, 1.9, mat='sandstone', along='z', over=0.1)
    p.box('accent', (4.0, 0.7, 0.08), (0, 8.0, zc + 0.2), bevel=0.0)  # banner under the pediment
    p.box('dark', (2.6, 3.8, 0.12), (0, 1.5, cz + D / 2 + 0.05), bevel=0.0)  # main doors
    # roof, central drum and glass cupola
    p.box('slate', (W - 3.0, 0.5, D - 3.0), (0, H, cz), bevel=0.0)
    for sx in (-1, 1):
        p.box('slate', (W - 2.0, 1.3, 0.3), (0, H + 0.4, cz + sx * (D / 2 - 1.6)), bevel=0.0)
    p.cyl('sandstone', 4.3, 3.4, (0, H + 2.0, cz), seg=28)
    for k in range(14):
        a = k * math.tau / 14
        p.box('glass', (0.7, 1.7, 0.1), (4.32 * math.sin(a), H + 1.6, cz + 4.32 * math.cos(a)), bevel=0.0) if False else None
    for k in range(14):
        a = k * math.tau / 14
        with p.rot((0, H, cz), yaw=math.degrees(a)):
            p.box('glass', (0.8, 1.6, 0.14), (0, H + 1.4, cz + 4.3), bevel=0.0)
    p.cyl('trim', 4.55, 0.4, (0, H + 3.8, cz), seg=28)
    dome(p, 'glass', 0, H + 3.9, cz, 4.0, 3.6, seg=24)
    for k in range(12):  # steel ribs
        a = k * 30
        with p.rot((0, H + 3.9, cz), yaw=a):
            p.tube('metal', [(0, H + 3.9 + 3.6 * math.sin(t * math.pi / 2 / 6), cz + 4.02 * math.cos(t * math.pi / 2 / 6)) for t in range(0, 7)], 0.05, seg=4)
    p.cyl('metal', 0.5, 0.5, (0, H + 7.6, cz), seg=8)
    flag(p, 0, cz, H + 12.5, 3.0, 1.6)
    # sandbag nests, hedgehogs, crates, lamps
    for x in (-8.0, 8.0):
        sandbag_nest(p, x, 7.2)
    for x, z in ((-7.8, 3.6), (7.8, 3.8)):
        p.box('concrete', (1.4, 1.0, 1.4), (x, 0.1, z), bevel=0.05)
    for x, z in ((8.6, -5.0), (8.8, -6.0), (8.2, -6.8)):
        crate(p, x, z, 0.8, y=0.1)
    drum(p, -8.6, -6.4, y=0.1, mat='paint', r=0.3, h=0.9)
    lamp_post(p, -3.4, 7.6, 3.2, y=0.1)
    lamp_post(p, 3.4, 7.6, 3.2, y=0.1)
    fence(p, 19.2, 17.2, front=False, h=1.2, y=0.1)
    # stonework that catches the light: cornice teeth, roof balustrades, a colonnade round the drum, statues and a lantern
    for face, length, off in ((0, W, D / 2), (90, D, W / 2), (180, W, D / 2), (270, D, W / 2)):
        with p.rot((0, 0, cz), yaw=face):
            for i in range(int(length / 0.5)):
                p.box('trim', (0.22, 0.24, 0.24), (-length / 2 + 0.3 + i * 0.5, H - 0.45, cz + off + 0.12), bevel=0.0)
            for i in range(int(length / 0.42)):
                p.box('trim', (0.14, 0.6, 0.14), (-length / 2 + 0.3 + i * 0.42, H + 0.1, cz + off - 0.05), bevel=0.0)
            p.box('trim', (length, 0.14, 0.3), (0, H + 0.7, cz + off - 0.05), bevel=0.0)
    for k in range(20):
        a = k * math.tau / 20
        x, z = 4.55 * math.sin(a), cz + 4.55 * math.cos(a)
        p.cyl('trim', 0.17, 2.6, (x, H + 2.3, z), seg=8)
        p.box('gold', (0.14, 0.45, 0.14), (x * 0.99, H + 4.2, cz + (z - cz) * 0.99), bevel=0.0)
    p.cyl('trim', 1.1, 0.25, (0, H + 7.45, cz), seg=16)
    for k in range(8):
        a = k * math.tau / 8
        p.box('gold', (0.14, 1.2, 0.14), (0.85 * math.sin(a), H + 7.55, cz + 0.85 * math.cos(a)), bevel=0.0)
    dome(p, 'gold', 0, H + 8.75, cz, 1.05, 0.9, seg=16)

    def statue(x, y, z, k=1.0):
        p.box('trim', (0.7 * k, 0.45 * k, 0.7 * k), (x, y, z), bevel=0.05)
        p.box('copper', (0.42 * k, 1.0 * k, 0.34 * k), (x, y + 0.45 * k, z), bevel=0.14)
        p.box('copper', (0.26 * k, 0.3 * k, 0.26 * k), (x, y + 1.45 * k, z), bevel=0.1)
        p.box('copper', (0.9 * k, 0.12 * k, 0.14 * k), (x, y + 1.15 * k, z), bevel=0.0)

    zp = cz + D / 2 + 2.75
    statue(0, 10.7, zp, 1.4)
    for x in (-5.0, 5.0):
        statue(x, 8.8, zp, 1.0)
    for sx in (-1, 1):
        for sz in (-1, 1):
            for dx in (-1.55, 1.55):
                p.box('trim', (0.3, 0.7, 0.3), (sx * (W / 2 + 0.1) + dx, 12.0, cz + sz * (D / 2 + 0.1) + sz * 1.55), bevel=0.08)
            p.box('gold', (0.1, 1.4, 0.1), (sx * (W / 2 + 0.1), 14.6, cz + sz * (D / 2 + 0.1)), bevel=0.0)
    export([p], 'GermanHQ', 'Buildings', texture=2048)


def merlons(p, x0, z0, x1, z1, y, step=0.95):
    n = max(1, int(math.hypot(x1 - x0, z1 - z0) / step))
    yaw = math.degrees(math.atan2(x1 - x0, z1 - z0))
    for i in range(n):
        t = (i + 0.5) / n
        x, z = x0 + (x1 - x0) * t, z0 + (z1 - z0) * t
        with p.rot((x, y, z), yaw=yaw - 0.0):
            p.box('redbrick', (0.55 if abs(x1 - x0) < abs(z1 - z0) else 0.55, 0.8, 0.55), (x, y, z), bevel=0.0)
            p.box('trim', (0.7, 0.12, 0.7), (x, y + 0.8, z), bevel=0.0)


def wall_run(p, x0, z0, x1, z1, h=4.6, t=1.5):
    cx, cz = (x0 + x1) / 2, (z0 + z1) / 2
    ln = math.hypot(x1 - x0, z1 - z0)
    yaw = math.degrees(math.atan2(x1 - x0, z1 - z0))
    with p.rot((cx, 0, cz), yaw=yaw):
        p.box('redbrick', (t, h, ln), (cx, 0.1, cz), bevel=0.0)
        p.box('trim', (t + 0.2, 0.2, ln), (cx, 0.1 + h, cz), bevel=0.0)
    merlons(p, x0, z0, x1, z1, 0.1 + h + 0.2)


def round_tower(p, x, z, r=1.6, h=8.6):
    p.cyl('redbrick', r, h, (x, 0.1 + h / 2, z), seg=16)
    p.cyl('trim', r + 0.15, 0.25, (x, 0.1 + h, z), seg=16)
    p.cyl('redbrick', r + 0.3, 0.9, (x, 0.1 + h + 0.7, z), seg=16)
    p.lathe('copper', [(0.0, 0.0), (0.0, r + 0.4), (1.0, r), (3.0, r * 0.35), (3.8, 0.0)], (x, 0.1 + h + 1.2, z), seg=16, axis='y')
    p.box('metal', (0.08, 1.2, 0.08), (x, 0.1 + h + 5.0, z), bevel=0.0)
    for k in range(3):
        a = k * 2.1
        p.box('dark', (0.4, 0.9, 0.12), (x + math.sin(a + 1.1) * (r + 0.01), 0.1 + h - 2.6, z + math.cos(a + 1.1) * (r + 0.01)), bevel=0.0)


def kremlin():
    p = setup(True)
    paints()
    pad(p, 19.6, 17.6)
    zf, zb, xs = 7.6, -7.6, 9.2
    # perimeter wall with a gap for the gate tower in the middle of the front
    wall_run(p, -xs, zf, -2.6, zf)
    wall_run(p, 2.6, zf, xs, zf)
    wall_run(p, -xs, zf, -xs, zb)
    wall_run(p, xs, zf, xs, zb)
    wall_run(p, -xs, zb, xs, zb)
    for sx in (-1, 1):
        round_tower(p, sx * xs, zf, 1.5, 9.0)
        round_tower(p, sx * xs, zb, 1.5, 8.4)
    # gate tower in the manner of the Spasskaya tower
    gx, gz = 0.0, zf
    p.box('redbrick', (5.2, 9.5, 5.2), (gx, 0.1, gz), bevel=0.0)
    p.box('dark', (2.4, 3.8, 0.3), (gx, 0.1, gz + 2.55), bevel=0.0)  # gate arch
    p.box('trim', (2.8, 0.25, 0.5), (gx, 3.9, gz + 2.55), bevel=0.0)
    for y in (4.6, 6.4):
        for sx in (-1.4, 0, 1.4):
            windows(p, '+z', gx + sx, y, gz + 2.6, 1, 1.0, 0.5, 1.0) if sx else None
    p.box('trim', (5.8, 0.4, 5.8), (gx, 9.6, gz), bevel=0.0)
    p.box('redbrick', (4.4, 4.0, 4.4), (gx, 10.0, gz), bevel=0.0)
    for ang in (0, 90, 180, 270):  # clock faces
        with p.rot((gx, 0, gz), yaw=ang):
            p.cyl('white', 1.2, 0.12, (gx, 12.0, gz + 2.22), axis='z', seg=20)
            p.cyl('dark', 1.0, 0.14, (gx, 12.0, gz + 2.24), axis='z', seg=20)
    p.box('trim', (4.9, 0.35, 4.9), (gx, 14.0, gz), bevel=0.0)
    for sx in (-1.7, 1.7):
        for sz in (-1.7, 1.7):
            p.box('trim', (0.5, 2.6, 0.5), (gx + sx, 14.35, gz + sz), bevel=0.0)  # lantern corner piers
    spire(p, 'copper', gx, 16.9, gz, 2.5, 0.2, 5.0)
    p.box('trim', (1.8, 0.3, 1.8), (gx, 16.4, gz), bevel=0.0)
    p.box('metal', (0.1, 2.0, 0.1), (gx, 21.7, gz), bevel=0.0)
    p.box('accent', (1.6, 1.6, 0.12), (gx, 22.2, gz), bevel=0.0)  # the red star
    p.box('accent', (0.12, 1.6, 1.6), (gx, 22.2, gz), bevel=0.0)
    # Senate: ochre block with a green dome behind the gate
    sx0, sz0 = 0.0, -1.6
    walls(p, sx0, sz0, 11.0, 7.4, 6.6, 'ochre', y=0.1)
    p.box('stone', (11.1, 1.0, 7.5), (sx0, 0.1, sz0), bevel=0.0)
    for y in (1.9, 4.2):
        windows(p, '+z', sx0, y, sz0 + 3.7, 5, 1.9, 0.9, 1.5)
        windows(p, '-z', sx0, y, sz0 - 3.7, 5, 1.9, 0.9, 1.5)
        windows(p, '+x', sx0 + 5.5, y, sz0, 3, 2.0, 0.9, 1.5)
        windows(p, '-x', sx0 - 5.5, y, sz0, 3, 2.0, 0.9, 1.5)
    p.box('trim', (11.4, 0.4, 7.8), (sx0, 6.6, sz0), bevel=0.0)
    p.box('copper', (10.6, 0.5, 7.0), (sx0, 7.0, sz0), bevel=0.0)
    p.cyl('ochre', 3.1, 2.4, (sx0, 8.2, sz0), seg=24)
    for k in range(12):
        with p.rot((sx0, 7.0, sz0), yaw=k * 30):
            p.box('trim', (0.55, 1.4, 0.14), (sx0, 7.9, sz0 + 3.1), bevel=0.0)
    p.cyl('trim', 3.35, 0.35, (sx0, 9.5, sz0), seg=24)
    dome(p, 'copper', sx0, 9.6, sz0, 3.2, 3.4, seg=24)
    p.cyl('gold', 0.25, 1.0, (sx0, 13.4, sz0), seg=8)
    flag(p, sx0, sz0, 18.0, 2.6, 1.5)
    # yard dressing
    for x, z in ((-6.5, 4.0), (6.5, 4.2)):
        sandbag_nest(p, x, z)
    for x, z in ((7.0, -5.2), (7.4, -4.3), (6.6, -4.4)):
        crate(p, x, z, 0.8, y=0.1)
    drum(p, -7.2, -4.8, y=0.1, mat='paint', r=0.3, h=0.9)
    lamp_post(p, -3.0, 5.6, 3.0, y=0.1)
    lamp_post(p, 3.0, 5.6, 3.0, y=0.1)
    export([p], 'SovietHQ', 'Buildings', texture=2048)


BUILD = {'GermanHQ': reichstag, 'SovietHQ': kremlin}

if __name__ == '__main__':
    names = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else list(BUILD)
    for n in names:
        BUILD[n]()
