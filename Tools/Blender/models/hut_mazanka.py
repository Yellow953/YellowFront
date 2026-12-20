"""Kursk mazanka hut: whitewashed clay walls, hipped thatch roof, painted window frames, stove chimney, wattle fence + garden.
Three states in separate FBXs (same footprint 7.4 x 5.6 m incl. eaves, front = +z): KurskHutIntact, KurskHutDamaged, KurskHutBurnt.
Run: Blender -b --python Tools/Blender/models/hut_mazanka.py -- [intact damaged burnt] [--preview]
"""
import math
import os
import sys

sys.path.append(os.path.join(os.path.dirname(__file__), '..'))
import bpy  # noqa: E402
import lib  # noqa: E402
import yf_kit as yk  # noqa: E402

WX, WZ, WH = 6.6, 4.8, 2.1          # wall plan (x, z) and height: the eaves bring it to 7.4 x 5.6
HX, HZ = WX / 2, WZ / 2


from yf_kit import Side, yaw_of  # noqa: E402


FRONT = Side((-HX, HZ), (HX, HZ), (0, 1))
RIGHT = Side((HX, HZ), (HX, -HZ), (1, 0))
BACK = Side((HX, -HZ), (-HX, -HZ), (0, -1))
LEFT = Side((-HX, -HZ), (-HX, HZ), (-1, 0))
# openings per side: (centre along, y0, w, h, kind)
OPEN = {
    'FRONT': [(2.9, 0.0, 0.92, 1.75, 'door'), (1.1, 0.95, 0.72, 0.9, 'window'), (5.2, 0.95, 0.72, 0.9, 'window')],
    'RIGHT': [(2.2, 0.95, 0.68, 0.85, 'window')],
    'BACK': [(1.5, 0.95, 0.68, 0.85, 'window'), (4.8, 0.95, 0.68, 0.85, 'window')],
    'LEFT': [(2.1, 0.95, 0.68, 0.85, 'window')],
}
SIDES = {'FRONT': FRONT, 'RIGHT': RIGHT, 'BACK': BACK, 'LEFT': LEFT}
# variant B: door and windows mirrored, stove on the other side (the village needs two intact houses that are not clones)
OPEN_B = {
    'FRONT': [(3.7, 0.0, 0.92, 1.75, 'door'), (1.4, 0.95, 0.72, 0.9, 'window'), (5.55, 0.95, 0.72, 0.9, 'window')],
    'RIGHT': [(2.5, 0.95, 0.68, 0.85, 'window')],
    'BACK': [(1.8, 0.95, 0.68, 0.85, 'window'), (4.9, 0.95, 0.68, 0.85, 'window')],
    'LEFT': [(1.5, 0.95, 0.68, 0.85, 'window'), (3.3, 0.95, 0.68, 0.85, 'window')],
}


def cell_hash(x, y, k=0):
    return ((int(x * 13.7) * 73856093) ^ (int(y * 17.3) * 19349663) ^ (k * 83492791)) % 1000 / 1000.0


def wall_key(side_name, burnt=False):
    def fn(x, y):
        if y < 0.5:
            return 'r:band_blue' if cell_hash(x, y, 1) > 0.1 else 'r:clay'
        if y < 1.2 and cell_hash(x, y, 2) < 0.12:
            return 'r:clay'          # plaster has fallen off, the clay shows
        return 't:plaster'
    return fn


def ragged(seed, lo, hi, L, steps=7):
    pts = [(i / steps * L, lo + (hi - lo) * cell_hash(i, seed, 5)) for i in range(steps + 1)]
    def fn(x):
        for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
            if x0 <= x <= x1:
                t = (x - x0) / (x1 - x0)
                return y0 + (y1 - y0) * t
        return pts[-1][1]
    return fn


def build(state, variant='A', garden=True):
    OPEN = OPEN_B if variant == 'B' else globals()['OPEN']
    k = yk.Kit(seed={'intact': 3, 'damaged': 5, 'burnt': 8}[state] + (40 if variant == 'B' else 0))
    burnt, damaged = state == 'burnt', state == 'damaged'
    tops = {}
    if burnt:
        tops = {'FRONT': ragged(1, 0.5, 1.4, FRONT.L), 'RIGHT': ragged(2, 0.3, 1.1, RIGHT.L), 'BACK': ragged(3, 0.4, 1.7, BACK.L), 'LEFT': ragged(4, 0.3, 1.0, LEFT.L)}
    elif damaged:
        def breach(x):   # the right-hand wall is blown in towards the back
            if 1.4 < x < 4.4:
                return 0.7 + 0.9 * abs(math.sin(x * 2.3)) * (0.5 + 0.5 * math.cos((x - 2.9) * 1.6))
            return WH
        tops = {'RIGHT': breach}

    # --- walls (outside), inner skin, reveals, frames
    for name, s in SIDES.items():
        ops = [(c, y0, w, h) for c, y0, w, h, _ in OPEN[name]]
        if burnt:
            ops = [o for o in ops if o[1] + o[3] < 0.9]   # only low openings survive
        frame = k.wall(wall_key(name, burnt), s.a, s.b, WH, s.out, cell=0.6, openings=ops, top_fn=tops.get(name), yticks=(0.5,), cap=0.3 if (burnt or damaged) else 0.0, cap_key='r:char' if burnt else 't:plaster')
        # inner skin, inset by the wall thickness (clay walls are ~0.3 m)
        ia = (s.a[0] - s.out[0] * 0.3 - s.u[0] * 0.3 * 0, s.a[1] - s.out[1] * 0.3)
        ib = (s.b[0] - s.out[0] * 0.3, s.b[1] - s.out[1] * 0.3)
        k.wall(lambda x, y: 't:plaster', s.a, s.b, WH, (-s.out[0], -s.out[1]), cell=1.2, openings=ops, top_fn=tops.get(name), tile=2.0) if False else None
        inner = Side((s.a[0] - s.out[0] * 0.3, s.a[1] - s.out[1] * 0.3), (s.b[0] - s.out[0] * 0.3, s.b[1] - s.out[1] * 0.3), (-s.out[0], -s.out[1]))
        # the inner skin is built along the same direction but faces inward: swap ends so the along-frame stays aligned
        k.wall((lambda x, y: 'r:char') if burnt else (lambda x, y: 't:plaster'), inner.a, inner.b, WH, inner.out, cell=1.2, openings=ops, top_fn=tops.get(name))
        for (c, y0, w, h, kind) in OPEN[name]:
            if (c, y0, w, h) not in ops:
                continue
            k.reveal('t:plaster', s.a, (s.u[0], s.u[1], s.L), (c, y0, w, h), 0.3, s.out)
            if kind == 'window':
                if state != 'burnt':
                    # dark glass set deep, two muntins
                    g0, g1 = s.W(c - w / 2, y0, -0.22), s.W(c + w / 2, y0, -0.22)
                    k.quad('r:glass', g0, g1, (g1[0], y0 + h, g1[2]), (g0[0], y0 + h, g0[2]), up_hint=(s.out[0], 0, s.out[1]))
                    k.box('r:frame_white', (0.03, h, 0.03), s.W(c, y0, -0.2), yaw=s.yaw, bevel=0.0)
                    k.box('r:frame_white', (w, 0.03, 0.03), s.W(c, y0 + h * 0.5, -0.2), yaw=s.yaw, bevel=0.0)
                fw = 0.11
                broken = damaged and name == 'FRONT' and c < 2
                # painted frame (outside), sill and lintel with the carved strip
                k.box('r:frame_blue', (w + 2 * fw, fw, 0.09), s.W(c, y0 + h, 0.0), yaw=s.yaw, bevel=0.012)
                k.box('r:frame_blue', (fw, h, 0.09), s.W(c - w / 2 - fw / 2 + 0.0, y0, 0.0), yaw=s.yaw, bevel=0.012)
                k.box('r:frame_blue', (fw, h, 0.09), s.W(c + w / 2 + fw / 2 - 0.0, y0, 0.0), yaw=s.yaw, bevel=0.012)
                k.box('r:frame_white', (w + 2 * fw + 0.1, 0.07, 0.16), s.W(c, y0 - 0.07, 0.04), yaw=s.yaw, bevel=0.012)
                if name == 'FRONT' and not burnt:   # shutters, one hanging crooked in the damaged state
                    for sgn, tilt in ((-1, 0.0), (1, 0.35 if broken else 0.0)):
                        k.box('r:band_blue', (0.36, h + 0.05, 0.04), s.W(c + sgn * (w / 2 + fw + 0.2), y0 - 0.02, 0.05), yaw=s.yaw + sgn * tilt * 40, bevel=0.008)
            else:   # door: plank leaf in a blue frame, a worn step
                if not burnt:
                    k.box('r:plank_dark', (w - 0.02, h - 0.02, 0.07), s.W(c, y0 + 0.01, -0.1), yaw=s.yaw, bevel=0.01)
                else:
                    k.quad('r:char', s.W(c - w / 2, y0, -0.2), s.W(c + w / 2, y0, -0.2), s.W(c + w / 2, y0 + h, -0.2), s.W(c - w / 2, y0 + h, -0.2), up_hint=(s.out[0], 0, s.out[1]))
                k.box('r:frame_blue', (w + 0.26, 0.13, 0.1), s.W(c, y0 + h, 0.0), yaw=s.yaw, bevel=0.012)
                k.box('r:frame_blue', (0.13, h, 0.1), s.W(c - w / 2 - 0.065, y0, 0.0), yaw=s.yaw, bevel=0.012)
                k.box('r:frame_blue', (0.13, h, 0.1), s.W(c + w / 2 + 0.065, y0, 0.0), yaw=s.yaw, bevel=0.012)
                k.box('r:beam', (w + 0.5, 0.14, 0.45), s.W(c, 0.0, 0.2), yaw=s.yaw, bevel=0.03)
    # wall-top cap and floor (seen through breaches and roof holes)
    for name, s in SIDES.items():
        if not burnt:
            k.box('r:clay', (s.L, 0.1, 0.34), s.W(s.L / 2, WH - 0.3, -0.15), yaw=s.yaw, bevel=0.02)
    k.box('r:char' if burnt else 'r:plank_dark', (WX - 0.6, 0.06, WZ - 0.6), (0, 0.02, 0), bevel=0.0, cell=1.5)

    # --- earth bench (zavalinka) and porch posts: both inside the 7.4 x 5.6 envelope
    if not burnt:
        k.box('r:clay', (WX - 0.4, 0.42, 0.34), (0, 0.0, HZ + 0.17), bevel=0.06, taper=0.98)
        k.box('r:plank', (WX - 0.4, 0.05, 0.4), (0, 0.42, HZ + 0.2), bevel=0.01)
        for px in ((-1.7, 0.9) if variant == 'A' else (-0.95, 1.75)):
            k.beam('r:beam', (px, 0.0, HZ + 0.4), (px + 0.02, 2.05, HZ + 0.4), 0.13, 0.13, 0.015)
        pa, pb = (-1.75, 0.95) if variant == 'A' else (-1.0, 1.8)
        k.beam('r:beam', (pa, 1.95, HZ + 0.4), (pb, 1.95, HZ + 0.4), 0.14, 0.12, 0.015)

    # --- stove and chimney
    cx, cz = (-0.9, -0.5) if variant == 'A' else (0.9, -0.4)
    if burnt:
        k.box('r:stove', (1.5, 1.35, 1.25), (cx, 0.0, cz), bevel=0.06, cell=0.5)
    else:
        k.box('r:stove', (1.4, 1.2, 1.15), (cx, 0.0, cz), bevel=0.06, cell=0.5)
    ch_top = 4.95 if not burnt else 4.5
    k.box('t:plaster', (0.62, ch_top - 1.2, 0.62), (cx, 1.2, cz), bevel=0.035, taper=0.88, tile=2.0, cell=0.8, tilt=0.04 if not burnt else 0.1)
    k.box('r:brick', (0.66, 0.32, 0.66), (cx + (0.04 if not burnt else 0.1), ch_top - 0.12, cz), bevel=0.02)
    if burnt:
        k.box('r:brick', (0.4, 0.2, 0.3), (cx + 0.06, ch_top + 0.1, cz + 0.12), bevel=0.02, yaw=15)   # broken crown
    k.soot_pts += [(cx, ch_top, cz, 0.9, 0.55)]

    # --- roof
    holes = [(1.6, -0.9, 0.95), (-2.1, 0.7, 0.6)] if damaged else []
    ridge_y0 = 2.0
    if not burnt:
        H = k.thatch_hip((0, 0), WX, WZ, ridge_y0, 2.0, 3.2, over=0.4, thick=0.36, sag=0.14, holes=holes, seed=k.seed)
        if damaged:   # rafters, visible through the holes (kept below the thatch skin so they never poke through the hips)
            for sx in (-1, 1):
                for z in (-1.6, -0.55, 0.55, 1.6):
                    k.beam('r:beam', (sx * (HX + 0.2), ridge_y0 - 0.05, z * 1.3), (sx * 0.8, ridge_y0 + 1.25, z * 0.3), 0.1, 0.1, 0.0)
            k.beam('r:beam', (-1.6, ridge_y0 + 1.3, 0), (1.6, ridge_y0 + 1.3, 0), 0.14, 0.12, 0.01)
        for h in holes:
            k.soot_pts.append((h[0], ridge_y0 + 2.0, h[1], 1.8, 0.8))
            k.soot_pts.append((h[0], ridge_y0 + 0.5, h[1], 1.6, 0.8))
    else:
        # charred rafters that fell across the walls and into the room
        for (p0, p1) in (((-3.2, 2.1, 1.8), (-0.4, 0.9, 1.2)), ((3.1, 1.6, 1.0), (1.2, 0.35, -0.2)), ((-2.9, 1.2, -2.1), (2.1, 0.3, -1.1)),
                         ((2.8, 1.0, 2.0), (0.6, 0.12, 0.9)), ((-1.0, 0.18, 1.6), (2.6, 0.12, 2.0))):
            k.beam('r:char', p0, p1, 0.12, 0.14, 0.012)
        k.soot_pts += [(0, 0.6, 0, 5.5, 0.7), (-2.5, 0.8, 0, 3.0, 0.6), (2.5, 0.8, 0, 3.0, 0.6)]

    # --- decals: soot above windows, damp at the foot, a crack by a corner, fire scars
    def decal(key, side, s_along, y, w, h, d=0.012):
        k.quad(key, side.W(s_along - w / 2, y, d), side.W(s_along + w / 2, y, d), side.W(s_along + w / 2, y + h, d), side.W(s_along - w / 2, y + h, d), up_hint=(side.out[0], 0, side.out[1]))
    if not burnt:
        decal('d:stain', FRONT, 0.9, 0.5, 1.6, 0.9)
        decal('d:stain', BACK, 3.4, 0.5, 1.8, 0.9)
        decal('d:crack', FRONT, 6.2, 0.7, 0.7, 1.3)
        decal('d:crack', LEFT, 0.5, 0.9, 0.7, 1.2)
        decal('d:soot', BACK, 1.5, 1.85, 0.8, 1.2) if False else None
    if damaged:
        decal('d:scorch', RIGHT, 2.3, 0.3, 3.0, 2.0)
        decal('d:soot', FRONT, 5.2, 1.85, 0.9, 1.3)
        decal('d:soot', FRONT, 1.1, 1.85, 0.9, 1.3)
        decal('d:scorch', BACK, 1.5, 0.5, 2.2, 1.7)
    if burnt:
        k.quad('d:scorch', (-5.2, 0.03, -4.2), (5.2, 0.03, -4.2), (5.2, 0.03, 4.2), (-5.2, 0.03, 4.2), up_hint=(0, 1, 0), tile=1.0)

    # --- rubble: fallen clay and plaster at the foot of broken walls
    rub = {'damaged': [(3.9, -0.4, 5), (3.6, 0.9, 4), (4.3, -1.4, 4)], 'burnt': [(x, z, 5) for x, z in
           ((-3.6, 1.4), (3.7, 0.3), (2.9, -2.8), (-2.1, -2.8), (0.0, 2.8), (-3.5, -1.2), (3.6, 2.2), (-1.4, 1.3), (1.9, 0.6))]}.get(state, [])
    for (x, z, n) in rub:
        for i in range(n):
            ra = k.r(0.1, 0.3)
            k.blob(k.rng.choice(['r:clay', 'r:clay', 't:plaster', 'r:brick', 'r:char']) if burnt else k.rng.choice(['r:clay', 't:plaster', 'r:clay']),
                   (x + k.r(-0.9, 0.9), ra * 0.3, z + k.r(-0.9, 0.9)), (ra, ra * 0.55, ra * 0.8), seg=6, rings=3, jitter=0.3, bevel=0.0)
    if damaged:
        k.beam('r:beam', (3.8, 1.9, 1.6), (4.6, 0.15, -0.2), 0.12, 0.12, 0.01)   # a rafter hanging out of the breach

    # --- garden group: wattle fence, two beds, cabbages
    with k.group('Garden'):
        def fence(p0, p1, gap=False):
            dx, dz = p1[0] - p0[0], p1[1] - p0[1]
            L = math.hypot(dx, dz)
            n = max(1, round(L / 1.9))
            for i in range(n):
                if gap and i == n // 2:
                    continue
                a = (p0[0] + dx * i / n, p0[1] + dz * i / n)
                b = (p0[0] + dx * (i + 1) / n, p0[1] + dz * (i + 1) / n)
                yw = math.degrees(math.atan2(-(b[1] - a[1]), b[0] - a[0])) + k.r(-5, 5)
                mid = ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2)
                hgt = 1.15 + k.r(-0.12, 0.12)
                k.box('r:wattle', (L / n, hgt, 0.06), (mid[0], 0, mid[1]), yaw=yw, bevel=0.008, tilt=k.r(-0.1, 0.1))
                for t in (0.0, 0.5, 1.0):
                    sx, sz = a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t
                    k.cyl('r:beam', 0.032, hgt + 0.2 + k.r(0, 0.15), (sx, 0, sz), seg=5, r2=0.026)
        fz = -6.6
        fence((-3.9, fz), (3.9, fz))
        fence((-3.9, fz), (-3.9, -2.9))
        fence((3.9, fz), (3.9, -2.9), gap=damaged)
        for bx in (-1.6, 1.6):
            k.box('r:soil', (3.0, 0.2, 0.8), (bx, 0.0, -4.3), bevel=0.05, yaw=k.r(-3, 3))
            k.box('r:soil', (3.0, 0.2, 0.8), (bx, 0.0, -5.5), bevel=0.05, yaw=k.r(-3, 3))
            if state != 'burnt':
                for i in range(5):
                    for zz in (-4.3, -5.5):
                        k.blob('r:leaf', (bx - 1.2 + i * 0.6 + k.r(-0.08, 0.08), 0.3, zz), (0.22, 0.14, 0.22), seg=6, rings=3, jitter=0.15)

    if not garden:
        import bmesh
        gl = k.bm.faces.layers.int['grp']
        gi = k.groups.index('Garden')
        bmesh.ops.delete(k.bm, geom=[f for f in k.bm.faces if f[gl] == gi], context='FACES')
        k.groups.remove('Garden') if False else None
    k.finalize(wobble=0.05)
    return k


def main():
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    states = [a for a in argv if a in ('intact', 'damaged', 'burnt')] or ['intact', 'damaged', 'burnt']
    shots = os.environ.get('YF_SHOTS', os.path.join(os.path.dirname(__file__), '..', '..', '..', 'Screenshots', 'Buildings'))
    os.makedirs(shots, exist_ok=True)
    if 'house' in argv:   # the village houses: intact A/B without the garden (the map lays its own fences and trees)
        for v in 'AB':
            k = build('intact', v, garden=False)
            k.export('HouseMazanka' + v, folder='Buildings', extra_empties=[('smoke', (-0.9 if v == 'A' else 0.9, 5.0, -0.5))])
            if '--preview' in argv:
                yk.person(-4.8, 3.6)
                yk.preview(os.path.join(shots, 'HouseMazanka' + v), target=(0, 1.2, 0), views=('rts', 'closeB'))
        return
    for st in states:
        k = build(st)
        name = 'KurskHut' + st.capitalize()
        objs = k.export(name, folder='Buildings', extra_empties=[('smoke', (-0.9, 5.0, -0.5))] if st != 'burnt' else [('smoke', (-0.9, 4.6, -0.5))])
        print('STATE', st, 'tris', k.stats())
        if '--preview' in argv:
            yk.person(-4.8, 3.6)
            yk.preview(os.path.join(shots, name), target=(0, 1.2, 0), views=('rts', 'closeB'))


if __name__ == '__main__':
    main()
