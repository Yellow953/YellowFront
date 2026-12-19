"""City pieces for Moscow and Berlin: tenement blocks (whole, snow-roofed and shelled), landmarks and street furniture.
Run: blender -b --python Tools/Blender/models/city.py -- Name [Name ...]"""
import math
import os
import random
import sys

sys.path.append(os.path.dirname(__file__))
sys.path.append(os.path.join(os.path.dirname(__file__), '..'))
import lib  # noqa: E402
from lib import export  # noqa: E402
import props  # noqa: E402
from props import broken_wall, rubble  # noqa: E402

FLOOR = 3.1


def setup(extra=None):
    p = props.setup(0.9)
    lib.PAINT.update({
        'ochre': (0xb08a56, 'noise', None), 'cream': (0xc2b698, 'noise', None), 'sage': (0x8d9580, 'noise', None),
        'rose': (0xa87c6c, 'noise', None), 'grey': (0x8c8a84, 'noise', None), 'stone': (0xb3a88f, 'panel', (0.9, 0.45)),
        'roof': (0x474b50, 'noise', None), 'redroof': (0x74463a, 'noise', None), 'snow': (0xd9dee6, 'noise', None),
        'frame': (0xd8d2c0, 'noise', None), 'iron': (0x2b2c2c, 'noise', None), 'tram': (0x7c3128, 'noise', None),
        'bronze': (0x4d6256, 'noise', None), 'green': (0x3f6b50, 'noise', None), 'gilt': (0xc9a43c, 'noise', None),
        'red': (0x9c2f26, 'noise', None), 'azure': (0x2e5d86, 'noise', None),
        'awning': (0x9a3528, 'noise', None), 'canvas': (0xd6caa8, 'noise', None), 'sign': (0x2f4a3c, 'noise', None),
        'sign2': (0x6d2f27, 'noise', None), 'tar': (0x4a4640, 'noise', None), 'teal': (0x44655f, 'noise', None),
        'sienna': (0xa06a4c, 'noise', None),
    })
    if extra:
        lib.PAINT.update(extra)
    return p


def facade(p, w, d, floors, y0=0.6, shops=False, balconies=False, shutter=None, awnings=('awning', 'canvas'), seed=1):
    """All four walls: framed windows with sills and lintels, shutters, iron balconies and a shop storey."""
    r = random.Random(seed * 31 + 7)
    for side, length, off in ((0, w, d / 2), (1, d, w / 2), (2, w, d / 2), (3, d, w / 2)):
        n = max(2, int(length / 2.6))
        bay = length / n
        with p.rot((0, 0, 0), yaw=side * 90):
            for f in range(floors):
                y = y0 + f * FLOOR + 0.8
                for i in range(n):
                    x = -length / 2 + bay * (i + 0.5)
                    if side == 0 and f == 0 and i == n // 2:
                        p.box('frame', (1.7, 2.7, 0.16), (x, y0, off + 0.02), bevel=0.02)
                        p.box('timber', (1.3, 2.3, 0.16), (x, y0, off + 0.06), bevel=0.02)
                        p.box('stone', (2.0, 0.18, 0.7), (x, y0 - 0.14, off + 0.35), bevel=0.03)
                        continue
                    if shops and f == 0:  # display window, signboard and a striped awning
                        gw = bay - 0.45
                        p.box('timber', (gw + 0.16, 2.2, 0.12), (x, y0 + 0.15, off + 0.02), bevel=0.0)
                        p.box('glass', (gw, 1.7, 0.12), (x, y0 + 0.55, off + 0.06), bevel=0.0)
                        p.box('timber', (0.09, 1.7, 0.14), (x, y0 + 0.55, off + 0.08), bevel=0.0)
                        if side in (0, 2) or i % 2 == 0:
                            cloth = awnings[side % len(awnings)]
                            stripes = 5
                            for k in range(stripes):
                                sx = x - gw / 2 + gw * (k + 0.5) / stripes
                                with p.rot((sx, y0 + 2.45, off), pitch=22):
                                    p.box(cloth if k % 2 == 0 else 'canvas', (gw / stripes, 0.09, 1.1), (sx, y0 + 2.45, off + 0.55), bevel=0.0)
                        p.box(r.choice(('sign', 'sign2', 'timber')), (gw, 0.42, 0.14), (x, y0 + 2.55, off + 0.07), bevel=0.02)
                        continue
                    p.box('frame', (1.16, 1.68, 0.12), (x, y - 0.09, off + 0.01), bevel=0.0)
                    p.box('glass', (0.92, 1.46, 0.12), (x, y + 0.02, off + 0.04), bevel=0.0)
                    p.box('frame', (0.08, 1.46, 0.15), (x, y + 0.02, off + 0.05), bevel=0.0)
                    p.box('frame', (0.92, 0.07, 0.15), (x, y + 0.98, off + 0.05), bevel=0.0)
                    p.box('stone', (1.38, 0.13, 0.34), (x, y - 0.18, off + 0.1), bevel=0.0)  # sill
                    p.box('stone', (1.42, 0.2, 0.26), (x, y + 1.62, off + 0.08), bevel=0.0)  # lintel
                    if balconies and 0 < f and side in (0, 2) and (i + f) % 3 == 1:
                        by = y - 0.3
                        p.box('stone', (1.9, 0.18, 0.95), (x, by, off + 0.45), bevel=0.03)
                        for k in range(7):
                            p.box('iron', (0.06, 0.9, 0.06), (x - 0.87 + k * 0.29, by + 0.18, off + 0.86), bevel=0.0)
                        p.box('iron', (1.86, 0.08, 0.1), (x, by + 1.08, off + 0.86), bevel=0.0)
                        for sx in (-0.9, 0.9):
                            p.box('iron', (0.07, 0.08, 0.86), (x + sx, by + 1.08, off + 0.45), bevel=0.0)
                            p.box('stone', (0.2, 0.45, 0.5), (x + sx * 0.8, by - 0.45, off + 0.22), bevel=0.02)
                    elif shutter and r.random() < 0.55:
                        for sx in (-0.74, 0.74):
                            p.box(shutter, (0.42, 1.46, 0.09), (x + sx, y + 0.02, off + 0.07), bevel=0.0)
            # downpipe and corner stones
            p.tube('iron', [(length / 2 - 0.32, y0, off + 0.14), (length / 2 - 0.32, y0 + floors * FLOOR, off + 0.14)], 0.07, seg=4)
            k, y = 0, y0
            while y < y0 + floors * FLOOR - 0.45:
                wide = 0.7 if k % 2 else 0.45
                p.box('stone', (wide, 0.36, 0.1), (-length / 2 + wide / 2 - 0.05, y, off + 0.02), bevel=0.0)
                k, y = k + 1, y + 0.46
            # cornice with dentils
            top = y0 + floors * FLOOR
            p.box('stone', (length + 0.5, 0.16, 0.3), (0, top - 0.3, off + 0.1), bevel=0.0)
            for i in range(int(length / 0.55)):
                p.box('stone', (0.22, 0.2, 0.22), (-length / 2 + 0.3 + i * 0.55, top - 0.5, off + 0.1), bevel=0.0)


def chimney_stack(p, x, y, z, h=1.7):
    p.box('brick', (0.9, h, 0.6), (x, y, z), bevel=0.02)
    p.box('stone', (1.05, 0.14, 0.75), (x, y + h, z), bevel=0.0)
    for dx in (-0.24, 0.24):
        p.cyl('redroof', 0.13, 0.4, (x + dx, y + h + 0.3, z), seg=6)


def tenement(name, w, d, floors, wall, roof='redroof', snow=False, seed=1, flat=False, shops=True, balconies=True, shutter=None):
    p = setup()
    r = random.Random(seed)
    h = floors * FLOOR
    p.box('stone', (w + 0.3, 0.7, d + 0.3), (0, 0, 0), bevel=0.05)
    p.box(wall, (w, h, d), (0, 0.6, 0), bevel=0.03)
    p.box('stone', (w + 0.1, FLOOR - 0.2, d + 0.1), (0, 0.6, 0), bevel=0.02)  # rusticated ground storey
    p.box('stone', (w + 0.42, 0.24, d + 0.42), (0, 0.6 + FLOOR - 0.2, 0), bevel=0.02)
    facade(p, w, d, floors, shops=shops, balconies=balconies, shutter=shutter, seed=seed)
    top = 0.6 + h
    mat = 'snow' if snow else roof
    p.box('stone', (w + 0.7, 0.3, d + 0.7), (0, top - 0.05, 0), bevel=0.05)
    if flat:  # tarred roof behind a parapet: stair hut, water tank, skylights, vents
        p.box('snow' if snow else 'tar', (w - 0.3, 0.12, d - 0.3), (0, top + 0.25, 0), bevel=0.0)
        for s in (-1, 1):
            p.box(wall, (w + 0.2, 0.75, 0.3), (0, top + 0.25, s * (d / 2 - 0.05)), bevel=0.02)
            p.box(wall, (0.3, 0.75, d - 0.4), (s * (w / 2 - 0.05), top + 0.25, 0), bevel=0.02)
            p.box('stone', (w + 0.4, 0.14, 0.46), (0, top + 1.0, s * (d / 2 - 0.05)), bevel=0.02)
            p.box('stone', (0.46, 0.14, d - 0.5), (s * (w / 2 - 0.05), top + 1.0, 0), bevel=0.02)
        p.box(wall, (2.6, 2.1, 2.4), (-w * 0.25, top + 0.3, -d * 0.12), bevel=0.04)
        p.box(mat, (3.0, 0.2, 2.8), (-w * 0.25, top + 2.4, -d * 0.12), bevel=0.03)
        p.box('timber', (0.8, 1.5, 0.1), (-w * 0.25, top + 0.35, -d * 0.12 + 1.22), bevel=0.0)
        for dx in (-0.6, 0.6):
            for dz in (-0.6, 0.6):
                p.box('iron', (0.1, 1.0, 0.1), (w * 0.24 + dx, top + 0.3, d * 0.14 + dz), bevel=0.0)
        p.cyl('rust', 0.95, 1.3, (w * 0.24, top + 1.95, d * 0.14), seg=12)
        p.cyl('tar', 1.02, 0.1, (w * 0.24, top + 2.65, d * 0.14), seg=12)
        p.box('frame', (1.9, 0.35, 1.3), (w * 0.02, top + 0.3, d * 0.2), bevel=0.02)
        p.box('glass', (1.7, 0.1, 1.1), (w * 0.02, top + 0.66, d * 0.2), bevel=0.0)
        for i in range(4):
            p.box('steel', (0.55, 0.45, 0.55), (r.uniform(-w * 0.35, w * 0.35), top + 0.3, -d * 0.3 + r.uniform(-0.3, 0.3)), bevel=0.04)
        chimney_stack(p, w * 0.36, top + 0.3, -d * 0.3, 1.5)
    else:  # hipped tile roof with ridge, dormers and chimneys
        eave = [(-w / 2 - 0.25, -d / 2 - 0.25), (w / 2 + 0.25, -d / 2 - 0.25), (w / 2 + 0.25, d / 2 + 0.25), (-w / 2 - 0.25, d / 2 + 0.25)]
        ridge = [(-w * 0.3, -0.06), (w * 0.3, -0.06), (w * 0.3, 0.06), (-w * 0.3, 0.06)]
        p.loft(mat, eave, top + 0.25, ridge, top + 3.0, bevel=0.0)
        p.box('timber' if not snow else 'snow', (w * 0.6 + 0.2, 0.16, 0.34), (0, top + 2.95, 0), bevel=0.03)
        for sx, sz in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
            p.tube('frame' if snow else 'stone', [(sx * (w / 2 + 0.25), top + 0.3, sz * (d / 2 + 0.25)), (sx * w * 0.3, top + 3.02, 0)], 0.09, seg=4)
        for i in range(3):
            x = -w * 0.26 + i * w * 0.26 + r.uniform(-0.4, 0.4)
            chimney_stack(p, x, top + 1.3, r.choice((-1, 1)) * d * 0.14)
        for x in (-w * 0.24, 0.0, w * 0.24):
            for s in ((1,) if x else (-1,)):
                z = s * d * 0.33
                p.box(wall, (1.3, 1.2, 1.3), (x, top + 0.55, z), bevel=0.02)
                p.box('frame', (0.92, 0.92, 0.1), (x, top + 0.72, z + s * 0.66), bevel=0.0)
                p.box('glass', (0.72, 0.72, 0.1), (x, top + 0.82, z + s * 0.69), bevel=0.0)
                p.box(mat, (1.55, 0.22, 1.6), (x, top + 1.75, z + s * 0.08), bevel=0.06)
    export([p], name, 'Props', texture=3072)


def warehouse(name, w, d, wall, snow=False, seed=1):
    """A low brick goods shed: pilasters, big doors and a gabled roof with skylights."""
    p = setup()
    h = 4.6
    p.box('stone', (w + 0.3, 0.5, d + 0.3), (0, 0, 0), bevel=0.04)
    p.box(wall, (w, h, d), (0, 0.4, 0), bevel=0.03)
    for i in range(int(w / 3) + 1):
        x = -w / 2 + i * w / int(w / 3)
        for s in (-1, 1):
            p.box(wall, (0.45, h, 0.3), (x, 0.4, s * d / 2), bevel=0.02)
    for i in range(int(w / 3)):
        x = -w / 2 + (i + 0.5) * w / int(w / 3)
        for s in (-1, 1):
            if i % 2 == 0:
                p.box('frame', (1.9, 2.9, 0.1), (x, 0.4, s * (d / 2 + 0.02)), bevel=0.0)
                p.box('timber', (1.65, 2.7, 0.12), (x, 0.4, s * (d / 2 + 0.05)), bevel=0.0)
            else:
                p.box('frame', (1.5, 1.3, 0.1), (x, 2.4, s * (d / 2 + 0.02)), bevel=0.0)
                p.box('glass', (1.3, 1.1, 0.12), (x, 2.5, s * (d / 2 + 0.04)), bevel=0.0)
    mat = 'snow' if snow else 'tar'
    top = 0.4 + h
    for s in (-1, 1):
        with p.rot((0, top + 1.1, s * d / 4), pitch=s * 22):
            p.box(mat, (w + 0.6, 0.18, d / 2 + 0.75), (0, top + 1.0, s * d / 4), bevel=0.02)
            for x in (-w * 0.25, w * 0.25):
                p.box('frame', (2.0, 0.14, 1.5), (x, top + 1.14, s * d / 4), bevel=0.0)
                p.box('glass', (1.8, 0.16, 1.3), (x, top + 1.15, s * d / 4), bevel=0.0)
    for x in (-w / 2 + 0.2, w / 2 - 0.2):
        p.prism(wall, [(-d / 2, top), (d / 2, top), (0, top + 1.95)], 0.4, x, bevel=0.0)
    chimney_stack(p, w * 0.32, top + 0.8, -d * 0.18, 2.2)
    export([p], name, 'Props', texture=1024)


def shelled(name, w, d, floors, wall, seed, snow=False):
    """A burnt-out block: ragged outer walls with rows of empty windows, floor stubs and a mountain of rubble."""
    p = setup()
    r = random.Random(seed)
    h = floors * FLOOR
    hw, hd = w / 2, d / 2
    p.box('rubble', (w + 0.6, 0.25, d + 0.6), (0, 0, 0), bevel=0.0)
    sides = (((-hw, hd), (hw, hd), 1.0), ((hw, hd), (hw, -hd), 0.8), ((hw, -hd), (-hw, -hd), 0.65), ((-hw, -hd), (-hw, hd), 0.9))
    for i, ((x0, z0), (x1, z1), k) in enumerate(sides):
        ln = math.hypot(x1 - x0, z1 - z0)
        cx, cz = (x0 + x1) / 2, (z0 + z1) / 2
        yaw = math.degrees(math.atan2(x1 - x0, z1 - z0))
        n = int(ln / 0.55)
        step = ln / n
        bays = max(2, int(ln / 2.3))
        phase = r.uniform(0, 6)
        with p.rot((cx, 0, cz), yaw=yaw):
            corners = [max(1.4, min(h + 0.4, h * k * (0.74 + 0.22 * math.sin(c * 2.3 + phase) + r.uniform(-0.2, 0.2))))
                       for c in range(int(ln / 1.7) + 2)]

            def edge(u):
                c = u * (len(corners) - 2)
                i = int(c)
                return corners[i] + (corners[i + 1] - corners[i]) * (c - i)

            for s in range(n):
                z0, z1 = cz - ln / 2 + s * step, cz - ln / 2 + (s + 1) * step
                t0, t1 = edge(s / n), edge((s + 1) / n)

                def strip(mat, thick, a, b):  # the part of this slice between heights a and b, under the broken edge
                    a0, a1, b0, b1 = min(a, t0), min(a, t1), min(b, t0), min(b, t1)
                    if b0 - a0 > 0.01 or b1 - a1 > 0.01:
                        p.prism(mat, [(z0, a0), (z1, a1), (z1, max(b1, a1 + 0.005)), (z0, max(b0, a0 + 0.005))], thick, cx, bevel=0.0)

                if not 0.28 < ((s + 0.5) / n * bays) % 1.0 < 0.72:
                    strip(wall, 0.45, 0.0, h + 1.0)
                else:
                    y = 0.0
                    for f in range(floors):
                        sill, head = f * FLOOR + 1.2, f * FLOOR + 2.8
                        strip(wall, 0.45, y, sill)
                        if min(t0, t1) > sill:
                            p.box('soot', (0.56, 0.12, step), (cx, sill, (z0 + z1) / 2), bevel=0.0)
                        y = head
                    strip(wall, 0.45, y, h + 1.0)
                if max(t0, t1) < h - 0.3:  # bare brick along the break
                    p.prism('rubble', [(z0, t0), (z1, t1), (z1, t1 + 0.07), (z0, t0 + 0.07)], 0.4, cx, bevel=0.0)
    for f in range(1, floors):  # sagging floor slabs and joists
        for k in range(3):
            x, z = r.uniform(-hw * 0.7, hw * 0.7), r.choice((-1, 1)) * (hd - 1.1)
            with p.rot((x, f * FLOOR, z), pitch=r.uniform(-14, 14), roll=r.uniform(-18, 18)):
                p.box('plaster', (r.uniform(1.6, 3.0), 0.2, r.uniform(1.2, 2.0)), (x, f * FLOOR, z), bevel=0.02)
        for k in range(3):
            z = r.uniform(-hd * 0.8, hd * 0.8)
            p.tube('soot', [(-hw + 0.3, f * FLOOR, z), (r.uniform(-1, hw * 0.6), f * FLOOR - r.uniform(0.4, 2.4), z + r.uniform(-1, 1))], 0.1, seg=4)
    p.box('brick', (1.0, h + 1.5, 1.0), (-hw + 1.4, 0, -hd + 1.4), bevel=0.0)
    rubble(p, 0, 0, min(hw, hd), 90, seed + 3, 0.6)
    for k in range(10):  # spill into the street
        rubble(p, r.uniform(-hw, hw), hd + r.uniform(0.2, 1.4), 1.0, 7, seed + 10 + k, 0.45)
    if snow:
        for k in range(14):
            x, z = r.uniform(-hw * 0.9, hw * 0.9), r.uniform(-hd * 0.9, hd * 0.9)
            p.box('snow', (r.uniform(0.8, 2.2), 0.14, r.uniform(0.8, 2.0)), (x, 0.4, z), bevel=0.05)
    export([p], name, 'Props', texture=1024)


def onion(p, x, y, z, r, mat, stripe):
    prof = [(0, 0), (0, r * 0.75), (r * 0.45, r * 1.05), (r * 0.95, r * 0.9), (r * 1.4, r * 0.45), (r * 1.75, r * 0.14), (r * 2.2, 0)]
    p.lathe(mat, prof, (x, y, z), seg=12, axis='y')
    for k in range(6):  # raised ribs in the second colour
        a = k * math.tau / 6
        p.tube(stripe, [(x + math.sin(a) * rr * 1.02, y + yy, z + math.cos(a) * rr * 1.02) for yy, rr in prof[1:-1]], r * 0.07, seg=4)
    p.box('gilt', (0.08, 1.0, 0.08), (x, y + r * 2.15, z), bevel=0.0)
    p.box('gilt', (0.5, 0.08, 0.08), (x, y + r * 2.15 + 0.62, z), bevel=0.0)


def basil(name):
    p = setup()
    p.box('stone', (15, 1.2, 15), (0, 0, 0), bevel=0.08)
    p.box('brick', (11, 4.2, 11), (0, 1.2, 0), bevel=0.05)
    p.box('frame', (11.4, 0.3, 11.4), (0, 5.4, 0), bevel=0.02)
    facade(p, 11, 11, 1, 1.4)

    def tower(x, z, rad, h, dome, a, b):
        p.lathe('brick', [(0, 0), (0, rad), (h, rad), (h, 0)], (x, 5.4, z), seg=10, axis='y')
        p.lathe('frame', [(0, 0), (0, rad * 1.18), (0.35, rad * 1.18), (0.35, 0)], (x, 5.4 + h * 0.62, z), seg=10, axis='y')
        for k in range(8):
            ang = k * math.tau / 8
            p.box('glass', (0.35, 1.0, 0.12), (x + math.sin(ang) * rad, 5.4 + h * 0.3, z + math.cos(ang) * rad), bevel=0.0)
        onion(p, x, 5.4 + h, z, dome, a, b)

    tower(0, 0, 2.2, 8.0, 1.6, 'gilt', 'gilt')
    p.lathe('green', [(0, 0), (0, 2.2), (4.2, 0.5), (4.2, 0)], (0, 13.4, 0), seg=8, axis='y')
    onion(p, 0, 17.4, 0, 0.8, 'gilt', 'gilt')
    colours = (('green', 'gilt'), ('red', 'frame'), ('azure', 'frame'), ('green', 'red'))
    for i, (sx, sz) in enumerate(((1, 1), (-1, 1), (-1, -1), (1, -1))):
        tower(sx * 4.2, sz * 4.2, 1.5, 5.2, 1.7, *colours[i])
    export([p], name, 'Props', texture=3072)


def brandenburg(name):
    p = setup()
    for x in (-11.0, -6.6, -2.4, 2.4, 6.6, 11.0):
        for z in (-2.2, 2.2):
            p.box('stone', (1.7, 0.6, 1.7), (x, 0, z), bevel=0.06)
            p.lathe('stone', [(0, 0), (0, 0.72), (0.3, 0.64), (8.6, 0.54), (8.9, 0.72), (8.9, 0)], (x, 0.6, z), seg=14, axis='y')
        p.box('stone', (0.7, 7.0, 3.4), (x, 0.6, 0), bevel=0.04)
    p.box('stone', (25.0, 1.5, 6.4), (0, 9.5, 0), bevel=0.08)
    p.box('frame', (25.6, 0.35, 7.0), (0, 11.0, 0), bevel=0.05)
    p.box('stone', (9.5, 1.7, 4.6), (0, 11.35, 0), bevel=0.08)
    # the quadriga: four horses, a chariot and Victory with her standard
    for x in (-2.7, -0.9, 0.9, 2.7):
        p.box('bronze', (0.62, 0.85, 1.7), (x, 14.1, 1.1), bevel=0.2)
        p.box('bronze', (0.36, 1.1, 0.4), (x, 14.7, 1.9), bevel=0.1)
        p.box('bronze', (0.3, 0.36, 0.8), (x, 15.6, 2.25), bevel=0.1)
        for sx in (-0.2, 0.2):
            for z in (0.45, 1.75):
                p.box('bronze', (0.14, 1.1, 0.14), (x + sx, 13.05, z), bevel=0.02)
    p.box('bronze', (2.4, 1.2, 1.2), (0, 13.2, -0.8), bevel=0.2)
    p.lathe('bronze', [(0, 0), (0, 0.55), (1.8, 0.28), (2.4, 0.3), (2.4, 0)], (0, 14.0, -0.8), seg=10, axis='y')
    p.box('bronze', (0.12, 3.0, 0.12), (0.6, 14.6, -0.7), bevel=0.0)
    p.box('bronze', (1.8, 0.14, 0.14), (0, 16.0, -0.8), bevel=0.0)
    # guard houses
    for x in (-15.6, 15.6):
        p.box('stone', (6.0, 5.4, 6.0), (x, 0, 0), bevel=0.08)
        p.box('frame', (6.6, 0.4, 6.6), (x, 5.4, 0), bevel=0.04)
        p.loft('roof', [(x - 3.1, -3.1), (x + 3.1, -3.1), (x + 3.1, 3.1), (x - 3.1, 3.1)], 5.8,
               [(x - 1.2, -0.2), (x + 1.2, -0.2), (x + 1.2, 0.2), (x - 1.2, 0.2)], 7.4, bevel=0.04)
        for z in (-3.02, 3.02):
            for dx in (-1.6, 0, 1.6):
                p.box('soot', (0.8, 2.8, 0.14), (x + dx, 0.8, z), bevel=0.0)
    export([p], name, 'Props', texture=3072)


def lamp(name):
    p = setup()
    p.lathe('iron', [(0, 0), (0, 0.3), (0.5, 0.2), (0.6, 0.09), (4.4, 0.07), (4.4, 0)], (0, 0, 0), seg=8, axis='y')
    p.box('iron', (1.0, 0.09, 0.09), (0, 4.1, 0), bevel=0.0)
    p.box('glass', (0.4, 0.5, 0.4), (0, 4.4, 0), bevel=0.08)
    p.box('iron', (0.55, 0.1, 0.55), (0, 4.9, 0), bevel=0.03)
    export([p], name, 'Props', texture=256)


def tram(name):
    p = setup()
    p.box('iron', (2.3, 0.4, 8.6), (0, 0.45, 0), bevel=0.05)
    p.box('tram', (2.5, 1.1, 9.4), (0, 0.85, 0), bevel=0.12)
    for i in range(8):
        z = -4.4 + i * 1.255
        for x in (-1.2, 1.2):
            p.box('tram', (0.1, 1.15, 0.14), (x, 1.95, z), bevel=0.0)
    p.box('frame', (2.55, 0.12, 9.45), (0, 1.9, 0), bevel=0.0)
    p.box('roof', (2.6, 0.35, 9.6), (0, 3.1, 0), bevel=0.15)
    p.box('roof', (1.5, 0.3, 7.0), (0, 3.45, 0), bevel=0.1)
    for z in (-3.0, 3.0):
        for x in (-0.95, 0.95):
            p.cyl('iron', 0.42, 0.22, (x, 0.42, z), axis='x', seg=14)
    p.tube('iron', [(0, 3.7, -1.0), (0, 4.7, 0.2), (0, 4.2, 1.2)], 0.05, seg=4)
    export([p], name, 'Props', texture=1024)


def barricade(name):
    p = setup()
    r = random.Random(17)
    rubble(p, 0, 0, 1.2, 25, 5, 0.5)
    for i in range(22):
        x, y = r.uniform(-2.8, 2.8), r.uniform(0.0, 0.9)
        with p.rot((x, y, 0), yaw=r.uniform(-40, 40), roll=r.uniform(-25, 25), pitch=r.uniform(-15, 15)):
            p.box(r.choice(('timber', 'wood', 'rubble', 'iron', 'sand', 'stone')), (r.uniform(0.5, 1.4), r.uniform(0.2, 0.55), r.uniform(0.3, 0.9)),
                  (x, y, r.uniform(-0.4, 0.4)), bevel=0.06)
    for x in (-2.4, 0.2, 2.5):
        with p.rot((x, 0, 0), pitch=-38):
            p.box('iron', (0.14, 2.2, 0.14), (x, 0, 0), bevel=0.0)
    export([p], name, 'Props', texture=512)


def chimney(name):
    p = setup()
    p.lathe('brick', [(0, 0), (0, 1.7), (18, 1.05), (18, 0)], (0, 0, 0), seg=14, axis='y')
    for y in (5.0, 11.0, 17.2):
        p.lathe('iron', [(0, 0), (0, 1.75 - y * 0.036), (0.3, 1.74 - y * 0.036), (0.3, 0)], (0, y, 0), seg=14, axis='y')
    p.box('brick', (9, 5, 7), (5.8, 0, 0), bevel=0.05)
    p.loft('roof', [(1.3, -3.7), (10.3, -3.7), (10.3, 3.7), (1.3, 3.7)], 5.0, [(1.3, -0.2), (10.3, -0.2), (10.3, 0.2), (1.3, 0.2)], 7.0, bevel=0.04)
    for x in (3.0, 5.8, 8.6):
        p.box('glass', (1.3, 2.2, 0.14), (x, 1.4, 3.52), bevel=0.0)
    export([p], name, 'Props', texture=1024)


BUILD = {
    # Moscow: snow on the roofs
    'MoscowBlockA': lambda: tenement('MoscowBlockA', 14, 10, 4, 'ochre', snow=True, seed=1),
    'MoscowBlockB': lambda: tenement('MoscowBlockB', 11, 10, 3, 'rose', snow=True, seed=2, shutter='teal', balconies=False),
    'MoscowBlockC': lambda: tenement('MoscowBlockC', 18, 10, 3, 'sage', snow=True, seed=3, flat=True),
    'MoscowHouseA': lambda: tenement('MoscowHouseA', 7.5, 7, 2, 'cream', snow=True, seed=21, shutter='teal', balconies=False, shops=False),
    'MoscowHouseB': lambda: tenement('MoscowHouseB', 8.5, 7, 2, 'sienna', snow=True, seed=22, balconies=False),
    'MoscowShed': lambda: warehouse('MoscowShed', 12, 7, 'brick', snow=True, seed=23),
    'BerlinHouseA': lambda: tenement('BerlinHouseA', 7.5, 7, 2, 'cream', 'redroof', seed=24, shutter='sign', balconies=False, shops=False),
    'BerlinHouseB': lambda: tenement('BerlinHouseB', 8.5, 7, 3, 'ochre', 'roof', seed=25, balconies=False, flat=True),
    'BerlinShed': lambda: warehouse('BerlinShed', 12, 7, 'brick', seed=26),
    'MoscowRuinA': lambda: shelled('MoscowRuinA', 13, 10, 4, 'cream', 41, snow=True),
    # more variations: different storeys, colours, roofs, shutters and shop fronts
    'MoscowHouseC': lambda: tenement('MoscowHouseC', 8.0, 7, 3, 'sage', snow=True, seed=31, shutter='sign2', balconies=True, shops=False),
    'MoscowHouseD': lambda: tenement('MoscowHouseD', 7.0, 7, 2, 'rose', snow=True, seed=32, shutter='teal', balconies=False, shops=True),
    'MoscowHouseE': lambda: tenement('MoscowHouseE', 9.0, 7, 2, 'ochre', snow=True, seed=33, balconies=False, shops=False, flat=True),
    'MoscowShedB': lambda: warehouse('MoscowShedB', 10, 7, 'sienna', snow=True, seed=34),
    'MoscowBlockD': lambda: tenement('MoscowBlockD', 13, 10, 5, 'cream', snow=True, seed=35, shutter='teal'),
    'MoscowBlockE': lambda: tenement('MoscowBlockE', 15, 10, 4, 'sienna', snow=True, seed=36, flat=True, balconies=False),
    'MoscowRuinB': lambda: shelled('MoscowRuinB', 11, 10, 3, 'rose', 43, snow=True),
    'MoscowRuinC': lambda: shelled('MoscowRuinC', 14, 10, 4, 'ochre', 45, snow=True),
    'BerlinHouseC': lambda: tenement('BerlinHouseC', 8.0, 7, 3, 'sage', 'roof', seed=37, shutter='teal', balconies=True, shops=False),
    'BerlinHouseD': lambda: tenement('BerlinHouseD', 7.0, 7, 2, 'rose', 'redroof', seed=38, balconies=False, shops=True),
    'BerlinHouseE': lambda: tenement('BerlinHouseE', 9.0, 7, 2, 'sienna', 'roof', seed=39, balconies=False, shops=False, shutter='sign'),
    'BerlinShedB': lambda: warehouse('BerlinShedB', 10, 7, 'sienna', seed=40),
    'BerlinBlockE': lambda: tenement('BerlinBlockE', 13, 10, 5, 'sage', 'redroof', seed=42, shutter='sign'),
    'BerlinBlockF': lambda: tenement('BerlinBlockF', 15, 10, 4, 'rose', 'roof', seed=44, flat=True),
    # Berlin
    'BerlinBlockA': lambda: tenement('BerlinBlockA', 14, 10, 5, 'sienna', 'roof', seed=4, flat=True),
    'BerlinBlockB': lambda: tenement('BerlinBlockB', 12, 10, 4, 'cream', 'redroof', seed=5, shutter='teal'),
    'BerlinBlockC': lambda: tenement('BerlinBlockC', 18, 10, 3, 'ochre', 'redroof', seed=8, shutter='sign'),
    'BerlinBlockD': lambda: tenement('BerlinBlockD', 11, 10, 4, 'rose', flat=True, seed=9, balconies=False, shutter='teal'),
    'BerlinRuinA': lambda: shelled('BerlinRuinA', 14, 10, 4, 'sienna', 51),
    'BerlinRuinB': lambda: shelled('BerlinRuinB', 11, 10, 3, 'cream', 63),
    'BerlinRuinC': lambda: shelled('BerlinRuinC', 18, 10, 3, 'rose', 77),
    'BerlinRuinD': lambda: shelled('BerlinRuinD', 13, 10, 4, 'ochre', 81),
    'BerlinRuinE': lambda: shelled('BerlinRuinE', 11, 10, 3, 'sage', 85),
    'Basil': lambda: basil('Basil'), 'Brandenburg': lambda: brandenburg('Brandenburg'),
    'StreetLamp': lambda: lamp('StreetLamp'), 'TramWreck': lambda: tram('TramWreck'), 'Barricade': lambda: barricade('Barricade'),
    'Chimney': lambda: chimney('Chimney'),
}

if __name__ == '__main__':
    names = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else list(BUILD)
    for n in names:
        BUILD[n]()
