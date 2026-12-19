"""Building-site scaffolding: a timber and rope scaffold ring that stands round a footprint until the building is finished.
Run: blender -b --python Tools/Blender/models/scaffold.py [-- 16x13 20x16 ...]   (footprints in metres, x by z)
Writes Assets/_Project/Models/Props/Scaffold_<W>x<D>.fbx, standing on the ground, centred under the origin, 4.4 m to the upper deck."""
import math
import os
import sys

sys.path.append(os.path.join(os.path.dirname(__file__), '..'))
sys.path.append(os.path.dirname(__file__))
import lib  # noqa: E402
from lib import Part, export  # noqa: E402
from parts import crate, sandbags  # noqa: E402

TOP = 4.4          # height of the upper deck
LIFT = TOP / 2     # height of the lower deck
DEPTH = 1.1        # walkway width, measured inward from the footprint edge
BAY = 2.6


def bar(p, mat, a, b, t):
    """Axis-aligned bar from a to b (x, y, z), t thick."""
    size = [max(abs(b[i] - a[i]), t) for i in range(3)]
    lo = [min(a[i], b[i]) - (t - abs(b[i] - a[i])) / 2 if abs(b[i] - a[i]) < t else min(a[i], b[i]) for i in range(3)]
    p.box(mat, tuple(size), (lo[0] + size[0] / 2, lo[1], lo[2] + size[2] / 2), bevel=0.0)


def scaffold(w, d):
    lib.reset()
    lib.AO_DISTANCE = 0.35
    lib.MUD = 0.0
    lib.PHOTO['plank'] = ('planks', 1.2, 0.8)
    lib.PAINT.update({
        'rope': (0x8c7a52, 'noise', None), 'timber': (0x7a5c3a, 'noise', None), 'canvas': (0x7b765d, 'noise', None), 'tube': (0x6b6a64, 'noise', None),
        'brickp': (0x7a3d2a, 'noise', None), 'plank': (0xa88c5a, 'noise', None), 'bucket': (0x4a4a46, 'noise', None),
    })
    p = Part('scaffold')
    hx, hz = w / 2, d / 2
    # sides: start, end, inward normal, along-x?
    sides = [((-hx, -hz), (hx, -hz), (0, 1)), ((hx, -hz), (hx, hz), (-1, 0)),
             ((hx, hz), (-hx, hz), (0, -1)), ((-hx, hz), (-hx, -hz), (1, 0))]

    def at(a, b, n, t, off):
        return (a[0] + (b[0] - a[0]) * t + n[0] * off, a[1] + (b[1] - a[1]) * t + n[1] * off)

    for si, (a, b, n) in enumerate(sides):
        length = math.dist(a, b)
        bays = max(2, round(length / BAY))
        ladder_bay = bays // 2 if si == 2 else -1  # the ladder stands on the entrance (+z) side
        for i in range(bays + 1):
            t = i / bays
            for off in (0.0, DEPTH):
                x, z = at(a, b, n, t, off)
                if (off > 0 and i in (0, bays)) or (off == 0 and i == bays):  # the end of one side is the start of the next
                    continue
                p.box('timber', (0.14, TOP + 1.1, 0.14), (x, -0.05, z), bevel=0.0)     # standard
                p.box('timber', (0.5, 0.06, 0.5), (x, -0.08, z), bevel=0.0)             # sole board
                if off == 0:
                    for y in (LIFT - 0.12, TOP - 0.12):
                        p.box('rope', (0.2, 0.14, 0.2), (x, y, z), bevel=0.0)           # lashing
            # transoms across the walkway under each deck, at every post
            x0, z0 = at(a, b, n, t, -0.05)
            x1, z1 = at(a, b, n, t, DEPTH + 0.05)
            for y in (LIFT - 0.22, TOP - 0.22):
                bar(p, 'timber', (x0, y, z0), (x1, y + 0.1, z1), 0.1)
        # ledgers (outer and inner), guard rails, toe boards and deck planks
        for y in (LIFT, TOP):
            for off in (0.0, DEPTH):
                s0, s1 = at(a, b, n, 0, off), at(a, b, n, 1, off)
                bar(p, 'timber', (s0[0], y - 0.14, s0[1]), (s1[0], y - 0.04, s1[1]), 0.1)
            for gy in (0.55, 1.05):
                s0, s1 = at(a, b, n, 0, -0.02), at(a, b, n, 1, -0.02)
                bar(p, 'timber', (s0[0], y + gy, s0[1]), (s1[0], y + gy + 0.09, s1[1]), 0.09)
            s0, s1 = at(a, b, n, 0, -0.05), at(a, b, n, 1, -0.05)
            bar(p, 'plank', (s0[0], y, s0[1]), (s1[0], y + 0.2, s1[1]), 0.04)             # toe board
            for k in range(4):                                                            # deck planks, small gaps between
                o = 0.1 + k * (DEPTH - 0.1) / 4
                s0, s1 = at(a, b, n, 0, o), at(a, b, n, 1, o + (DEPTH - 0.1) / 4 - 0.03)
                bar(p, 'plank', (s0[0], y - 0.04, s0[1]), (s1[0], y + 0.02, s1[1]), 0.06)
        # diagonal braces on the outer face, alternating, and rope at the crossings
        for i in range(bays):
            t0, t1 = i / bays, (i + 1) / bays
            for lo, hi in ((0.0, LIFT), (LIFT, TOP)):
                up = (i + si + (lo > 0)) % 2 == 0
                s0, s1 = at(a, b, n, t0, -0.1), at(a, b, n, t1, -0.1)
                pts = [(s0[0], lo + 0.1, s0[1]), (s1[0], hi - 0.1, s1[1])] if up else [(s0[0], hi - 0.1, s0[1]), (s1[0], lo + 0.1, s1[1])]
                p.tube('timber', pts, 0.045, seg=5)
            # a canvas sheet hung from the upper rail on some bays
            if (i * 7 + si * 3) % 4 == 0:
                s0, s1 = at(a, b, n, t0 + 0.04, -0.12), at(a, b, n, t1 - 0.04, -0.12)
                bar(p, 'canvas', (s0[0], TOP + 0.1, s0[1]), (s1[0], TOP + 1.05, s1[1]), 0.02)
                for tt in (0.1, 0.5, 0.9):
                    r = at(a, b, n, t0 + (t1 - t0) * tt, -0.14)
                    p.box('rope', (0.06, 0.06, 0.06), (r[0], TOP + 0.98, r[1]), bevel=0.0)
        # ladder to both decks on the entrance side
        if ladder_bay >= 0:
            t = (ladder_bay + 0.5) / bays
            for rail in (-0.28, 0.28):
                lo = at(a, b, n, t, -0.62)
                hi = at(a, b, n, t, -0.22)
                bx = (lo[0] + (b[0] - a[0]) / length * rail, lo[1] + (b[1] - a[1]) / length * rail)
                hx_ = (hi[0] + (b[0] - a[0]) / length * rail, hi[1] + (b[1] - a[1]) / length * rail)
                p.tube('timber', [(bx[0], 0.0, bx[1]), (hx_[0], LIFT + 0.9, hx_[1])], 0.05, seg=5)
            for k in range(1, 9):
                f = k / 9
                c = at(a, b, n, t, -0.62 + 0.4 * f)
                dx, dz = (b[0] - a[0]) / length * 0.28, (b[1] - a[1]) / length * 0.28
                p.tube('timber', [(c[0] - dx, f * (LIFT + 0.9), c[1] - dz), (c[0] + dx, f * (LIFT + 0.9), c[1] + dz)], 0.03, seg=4)

    # corner decks, so the walkway is continuous round the ring
    for sx, sz in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
        for y in (LIFT, TOP):
            x0, x1 = sorted((sx * hx, sx * (hx - DEPTH)))
            z0, z1 = sorted((sz * hz, sz * (hz - DEPTH)))
            p.box('plank', (x1 - x0, 0.06, z1 - z0), ((x0 + x1) / 2, y - 0.04, (z0 + z1) / 2), bevel=0.0)

    # ---- site clutter on the lower deck, on the +x side: bricks, a crate, sandbags, a bucket
    cx = hx - 0.55
    for k in range(3):
        p.box('brickp', (0.8, 0.12 + 0.12 * k, 0.4), (cx, LIFT + 0.02, -hz * 0.3 + k * 0.05), bevel=0.01)
    p.box('brickp', (0.7, 0.3, 0.35), (cx, LIFT + 0.02, -hz * 0.3 + 0.7), bevel=0.01)
    crate(p, cx, hz * 0.25, 0.5, y=LIFT + 0.02)
    p.cyl('bucket', 0.17, 0.3, (cx, LIFT + 0.17, hz * 0.25 + 0.6), seg=10)
    sandbags(p, [(cx - 0.1, hz * 0.55), (cx - 0.1, hz * 0.55 + 0.9)], rows=2, y=LIFT + 0.02)

    # ---- a hoist: a gallows beam at the far corner with a rope and a bucket
    gx, gz = -hx + 0.1, -hz + 0.1
    p.box('timber', (0.16, 1.0, 0.16), (gx, TOP + 0.9, gz), bevel=0.0)
    p.box('timber', (0.12, 0.12, 1.5), (gx, TOP + 1.85, gz - 0.55), bevel=0.0)
    p.tube('timber', [(gx, TOP + 1.0, gz + 0.1), (gx, TOP + 1.85, gz - 0.2)], 0.04, seg=5)
    p.tube('rope', [(gx, TOP + 1.8, gz - 1.25), (gx, TOP + 0.4, gz - 1.25)], 0.015, seg=4)
    p.cyl('bucket', 0.2, 0.32, (gx, TOP + 0.3, gz - 1.25), seg=10)
    export([p], f'Scaffold_{round(w)}x{round(d)}', 'Props', texture=2048, clean=True)


if __name__ == '__main__':
    names = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else ['16x13', '20x16', '14x12', '9x8', '15x13']
    for n in names:
        w, d = (float(v) for v in n.split('x'))
        scaffold(w, d)
