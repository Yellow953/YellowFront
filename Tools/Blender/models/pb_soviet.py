"""Soviet set, rebuilt so each building reads as Soviet by silhouette alone (the German set is corrugated/plank prefabs, canvas, sandbags, camo nets):
  HQ         dugout command post (earth-covered, log-framed entrance, sod roof) + a log izba, a trench line, a wooden mast. No sandbag ring.
  Barracks   round-log barracks (notched corners, steep plank roof) + an earth-roofed zemlyanka. No tents.
  MotorPool  converted kolkhoz machine-tractor station: tall brick-and-timber barn, two-leaf doors, high gable, forge chimney.
  Depot      log storehouse under a hipped thatch roof.
Run through pb_buildings.py like the others."""
import math
import os
import random
import sys

sys.path.append(os.path.dirname(__file__))
import pb  # noqa: E402
from pb import Flags, flagpole, crate_stack, drums, sacks, stovepipe  # noqa: E402
import pb_more as pm  # noqa: E402
import hq_german_field as hq  # noqa: E402
import yf_kit as yk  # noqa: E402


# ------------------------------------------------------------------ pieces
def log_hall(k, hc, w, d, wh, ops, st, r=0.17, prot=0.3, skip=()):
    """Walls of round logs (12-sided) with notched, protruding corners: front/back logs on one set of courses, the side logs half a course
    higher. Logs are cut around the openings. A plank core inside hides the chinks."""
    S = pb.sides_of(hc[0], hc[1], w, d)
    pitch = r * 1.86
    n = int((wh - r) / pitch) + 1
    for name, s in S.items():
        o = ops.get(name, [])
        o4 = [(c, y0, ww, hh) for c, y0, ww, hh, kd in o]
        i = pb.inner_of(s, r * 0.9)
        k.wall(lambda x, y: 'r:plank_dark', i.a, i.b, wh, i.out, cell=1.5, openings=o4)
        for c in range(n):
            y = r + c * pitch + (0.0 if name in ('FRONT', 'BACK') else pitch / 2)
            if y + r > wh + 0.05:
                continue
            cuts = [(-prot, s.L + prot)]
            for (cc, y0, ww, hh, kd) in o:
                if y + r > y0 + 0.02 and y - r < y0 + hh:
                    lo, hi = cc - ww / 2, cc + ww / 2
                    new = []
                    for (p, q) in cuts:
                        if hi <= p or lo >= q:
                            new.append((p, q))
                            continue
                        if lo > p:
                            new.append((p, lo))
                        if hi < q:
                            new.append((hi, q))
                    cuts = new
            for (p, q) in cuts:
                if q - p < 0.14:
                    continue
                k.cyl('r:log', r, q - p, s.W((p + q) / 2, y, -r * 0.95), seg=12, yaw=s.yaw, axis='x')
        for (c, y0, ww, hh, kd) in o:
            pb.frame_opening(k, s, c, y0, ww, hh, kd, st)
    k.box('r:plank_dark', (w - 0.5, 0.05, d - 0.5), (hc[0], 0.02, hc[1]), bevel=0.0, cell=2.0)
    return S


def brick_chimney(k, x, z, y_base, y_top, w=0.62):
    k.box('t:plaster', (w, y_top - y_base, w), (x, y_base, z), bevel=0.03, taper=0.88, tile=2.0)
    k.box('r:brick', (w + 0.08, 0.3, w + 0.08), (x, y_top - 0.12, z), bevel=0.02)


def zemlyanka(k, cx, cz, w=4.6, d=3.6, h=1.9, taper=0.55, pipe=True, seed=1):
    """Earth-roofed dugout facing +z: sloped earth mound, sod crown, log-framed entrance with a plank door, stovepipe."""
    rr = random.Random(seed)
    k.box('t:earth', (w, h, d), (cx, 0.0, cz), bevel=0.0, taper=taper, cell=1.4)
    k.box('t:earth', (w * 0.62, 0.35, d * 0.62), (cx, h - 0.05, cz), bevel=0.0, taper=0.7)
    for _ in range(7):   # tufts of grass on the sod
        k.blob('r:leaf', (cx + rr.uniform(-w * 0.3, w * 0.3), h + 0.18, cz + rr.uniform(-d * 0.28, d * 0.28)), (0.32, 0.1, 0.28), seg=5, rings=2, jitter=0.2)
    zf = cz + d / 2
    # log revetment of the entrance: two short log walls and a lintel, plank door at the back
    for sg in (-1, 1):
        for j in range(4):
            k.cyl('r:log', 0.14, 1.25, (cx + sg * 0.78, 0.14 + j * 0.26, zf - 0.05), seg=12, axis='z')
        k.cyl('r:log', 0.15, 2.1, (cx + sg * 0.55, 0.0, zf + 0.55), seg=12)
    k.cyl('r:log', 0.17, 2.0, (cx, 1.95, zf + 0.55), seg=12, axis='x')
    k.box('r:plank_dark', (1.0, 1.55, 0.1), (cx, 0.0, zf - 0.55), bevel=0.0)
    k.box('t:earth', (2.1, 0.28, 1.5), (cx, 2.03, zf + 0.05), bevel=0.0, taper=0.85)     # the little sod roof over the entrance
    for st in range(2):
        k.cyl('r:log', 0.11, 1.2, (cx, 0.11 + st * 0.0, zf + 1.1 + st * 0.3), seg=10, axis='x')
    if pipe:
        pb.stovepipe(k, cx - w * 0.22, cz - d * 0.1, h + 0.1, h + 1.0)


def trench(k, pts, w=1.0):
    """One continuous trench along the plan polyline: plank-revetted inner walls, a duckboard floor, and a single continuous earth parapet each
    side (mitred at the bends)."""
    n = len(pts)
    if n < 2:
        return
    seg = []
    for a, b in zip(pts, pts[1:]):
        L = math.hypot(b[0] - a[0], b[1] - a[1])
        seg.append(((b[0] - a[0]) / L, (b[1] - a[1]) / L))
    nor = [(-u[1], u[0]) for u in seg]
    mit = []
    for i in range(n):
        if i == 0:
            m, sc = nor[0], 1.0
        elif i == n - 1:
            m, sc = nor[-1], 1.0
        else:
            mx, mz = nor[i - 1][0] + nor[i][0], nor[i - 1][1] + nor[i][1]
            ml = math.hypot(mx, mz)
            m = (mx / ml, mz / ml)
            sc = 1.0 / max(0.5, m[0] * nor[i][0] + m[1] * nor[i][1])
        mit.append((m, sc))
    hw = w / 2
    prof = [(hw, 0.0, 'r:plank_dark'), (hw + 0.04, 0.55, 't:earth'), (hw + 0.5, 0.74, 't:earth'), (hw + 1.0, 0.55, 't:earth'), (hw + 1.25, 0.0, None)]

    def P(i, off, y):
        (m, sc) = mit[i]
        return (pts[i][0] + m[0] * off * sc, y, pts[i][1] + m[1] * off * sc)
    for i in range(n - 1):
        for sg in (-1, 1):
            for j in range(len(prof) - 1):
                o0, y0, _ = prof[j]
                o1, y1, key = prof[j + 1]
                key = 'r:plank_dark' if j == 0 else 't:earth'
                q0, q1 = P(i, sg * o0, y0), P(i + 1, sg * o0, y0)
                q2, q3 = P(i + 1, sg * o1, y1), P(i, sg * o1, y1)
                hint = (-sg * nor[i][0] * 0.8, 0.3, -sg * nor[i][1] * 0.8) if j == 0 else (sg * nor[i][0] * 0.4, 1.0, sg * nor[i][1] * 0.4)
                k.quad(key, q0, q1, q2, q3, up_hint=hint)
        a0, a1 = P(i, -hw, 0.03), P(i + 1, -hw, 0.03)
        b0, b1 = P(i, hw, 0.03), P(i + 1, hw, 0.03)
        k.quad('r:plank_dark', a0, a1, b1, b0, up_hint=(0, 1, 0))


def wood_mast(k, x, z, height=10.0):
    """A telegraph-style wooden pole: two pole legs braced at the foot, cross-arms with insulators, guy wires to ground anchors."""
    for sx in (-0.18, 0.18):
        k.cyl('r:log', 0.14, height, (x + sx, 0.0, z), seg=12, r2=0.09)
    for y in (height * 0.25, height * 0.55):
        k.beam('r:beam', (x - 0.18, y, z), (x + 0.18, y, z), 0.08, 0.08, 0.0)
    for y, ln in ((height - 0.8, 2.6), (height - 2.0, 1.8)):
        k.beam('r:beam', (x - ln / 2, y, z), (x + ln / 2, y, z), 0.12, 0.12, 0.01)
        for t in (-1, -0.5, 0, 0.5, 1):
            k.cyl('m:steel', 0.035, 0.12, (x + t * ln / 2, y + 0.1, z), seg=5)
    k.beam('r:beam', (x, 0, z - 0.9), (x, 1.6, z), 0.1, 0.1, 0.0)    # a prop
    k.beam('m:steel', (x - 1.3, height - 0.7, z), (x - 1.3, height + 0.8, z), 0.03, 0.03, 0.0)   # whip aerial
    for ax, az in ((-3.4, -2.6), (3.2, -2.6), (-3.2, 2.2), (3.4, 2.2)):
        k.wire('m:tarred', (x + ax * 0.0, height * 0.9, z), (x + ax, 0.0, z + az), sag=0.2, r=0.012, n=8)


def awning(k, s, c, y, w=2.4, depth=1.5):
    """A canvas awning (team colour, folds) on two posts over a door."""
    for sg in (-1, 1):
        k.cyl('r:log', 0.07, y + 0.1, (s.W(c + sg * (w / 2 - 0.1), 0, depth)[0], 0, s.W(c, 0, depth)[2]), seg=10) if False else None
        p = s.W(c + sg * (w / 2 - 0.1), 0.0, depth)
        k.cyl('r:log', 0.07, y, (p[0], 0.0, p[2]), seg=10)
    k.quad('team', s.W(c - w / 2, y + 0.2, 0.0), s.W(c + w / 2, y + 0.2, 0.0), s.W(c + w / 2, y - 0.1, depth), s.W(c - w / 2, y - 0.1, depth), up_hint=(0, 1, 1), cell=0.9)


# ------------------------------------------------------------------ HQ
def soviet_hq():
    k = yk.Kit(seed=12)
    fl = Flags()
    hc, w, d, wh = (0.0, -0.5), 15.0, 13.0, 2.2
    S = pb.sides_of(hc[0], hc[1], w, d)
    DX, DZ, DW, DD = -3.4, -3.4, 10.2, 7.6          # dugout
    IX, IZ, IW, ID, IH, IR = 4.9, -3.9, 6.4, 5.4, 2.3, 2.7   # izba
    st = dict(frame='r:frame_white', leaf='r:plank_dark')

    def earthworks(part=3):
        trench(k, [(-7.4, 3.7), (-5.4, 4.5), (-3.0, 3.7), (-0.5, 3.7), (2.0, 3.7), (4.4, 4.5), (6.4, 3.7), (7.6, 4.5)])
        trench(k, [(DX, DZ + DD / 2 + 1.6), (DX, 3.7)])             # communication trench from the dugout door

    def final():
        k.box('r:soil', (w - 1.0, 0.05, d - 0.5), (0, 0.0, hc[1] - 0.5), bevel=0.0, cell=2.0)
        zemlyanka(k, DX, DZ, DW, DD, 2.6, 0.5, seed=3)
        k.box('t:earth', (DW * 0.8, 1.0, DD * 0.8), (DX, 2.5, DZ), bevel=0.0, taper=0.6)            # raised, camouflaged command room
        for xx in (-1.8, 0.0, 1.8):
            k.blob('r:leaf', (DX + xx * 1.3, 3.65, DZ + 0.2), (0.4, 0.14, 0.34), seg=5, rings=2, jitter=0.2)
        k.cyl('m:steel', 0.07, 0.9, (DX + 3.4, 3.1, DZ - 1.0), seg=8)                               # vent pipe / periscope
        # the izba: round logs, steep plank roof, chimney
        ops = {'FRONT': [(1.6, 0.0, 1.0, 1.95, 'door'), (3.9, 0.95, 0.9, 0.95, 'window')], 'LEFT': [(2.4, 0.95, 0.9, 0.95, 'window')],
               'RIGHT': [(2.4, 0.95, 0.9, 0.95, 'window')], 'BACK': [(3.0, 0.95, 0.9, 0.95, 'window')]}
        log_hall(k, (IX, IZ), IW, ID, IH, ops, st)
        rh = k.gable((IX, IZ), IW, ID, IH, IR, 0.5, 0.5, 0.2, 't:shingle', 'r:plank_dark', 'r:log', cell=0.8, ridge_key='r:log')
        brick_chimney(k, IX + 1.8, IZ - 0.9, rh(IX + 1.8, IZ - 0.9) - 0.5, rh(IX + 1.8, IZ - 0.9) + 1.2)
        Si = pb.sides_of(IX, IZ, IW, ID)['FRONT']
        awning(k, Si, 1.6, 2.35, 2.0, 1.3)
        earthworks()
        # radio table and crates in the yard, a woodpile, a field kitchen drum
        k.box('r:plank', (1.6, 0.06, 0.8), (-0.6, 0.78, 1.0), bevel=0.01)
        for sx in (-0.7, 0.7):
            k.box('r:beam', (0.08, 0.78, 0.08), (-0.6 + sx, 0.0, 1.0), bevel=0.0)
        k.box('m:paint_olive', (0.5, 0.3, 0.4), (-0.7, 0.84, 1.0), bevel=0.03)
        crate_stack(k, 6.4, 0.2, 2, 5, 0.8)
        for i in range(3):
            k.cyl('r:log', 0.16, 3.0, (-6.2, 0.16 + i * 0.28, 0.2 + (i % 2) * 0.1), seg=10, axis='x')
        flagpole(k, 2.0, 6.0, 9.2)
    fl.add(k, 2.0, 6.0, 9.2, 3.4, 2.1)
    with k.group('Antenna'):
        wood_mast(k, -7.6, 1.6, 10.5)

    def site_fn():
        pb.site(k, hc[0], hc[1] + 0.5, 12, 8, 'log')
        trench(k, [(-7.4, 3.7), (-5.4, 4.5), (-3.0, 3.7)])
        flagpole(k, 2.0, 6.0, 6.0)

    def frame_fn():
        k.box('r:soil', (w + 1.6, 0.05, d + 1.6), (0, 0.0, hc[1]), bevel=0.0, cell=2.0)
        k.box('t:earth', (DW, 1.2, DD), (DX, 0.0, DZ), bevel=0.0, taper=0.6, cell=1.4)
        for sx in (-1, 1):
            for sz in (-1, 1):
                k.cyl('r:log', 0.15, 2.4, (DX + sx * (DW / 2 - 0.4), 0.0, DZ + sz * (DD / 2 - 0.4)), seg=12)
        log_hall(k, (IX, IZ), IW, ID, 1.1, {'FRONT': [(1.6, 0.0, 1.0, 1.95, 'door')]}, st)
        earthworks()
        flagpole(k, 2.0, 6.0, 7.5)
    pm.assemble(k, random.Random(3), hc, w, d, wh, lambda x, z: 2.2, S, final, site_fn, frame_fn, 'r:log', simple=True, ruin_wh=0.6)
    return k, fl, [('smoke', (IX + 1.8, 4.6, IZ - 0.9)), ('spawn', (0.0, 0.0, 6.6)), ('flagTop', (2.0, 9.2, 6.0))], 50.0


# ------------------------------------------------------------------ BARRACKS
def soviet_barracks():
    k = yk.Kit(seed=22)
    fl = Flags()
    hc, w, d, wh, rise = (0.0, -2.2), 12.0, 5.2, 2.5, 2.5
    S = pb.sides_of(hc[0], hc[1], w, d)
    st = dict(frame='r:frame_white', leaf='r:plank_dark')
    ops = {'FRONT': [(1.4, 0.95, 0.9, 0.9, 'window'), (3.1, 0.95, 0.9, 0.9, 'window'), (4.8, 0.95, 0.9, 0.9, 'window'), (6.0, 0.0, 1.1, 1.95, 'door'),
                     (7.4, 0.95, 0.9, 0.9, 'window'), (9.1, 0.95, 0.9, 0.9, 'window'), (10.7, 0.95, 0.9, 0.9, 'window')],
           'RIGHT': [(2.6, 0.95, 0.9, 0.9, 'window')], 'LEFT': [(2.6, 0.95, 0.9, 0.9, 'window')],
           'BACK': [(2.0, 0.95, 0.9, 0.9, 'window'), (5.0, 0.95, 0.9, 0.9, 'window'), (8.0, 0.95, 0.9, 0.9, 'window'), (10.5, 0.95, 0.9, 0.9, 'window')]}
    ZX, ZZ = -4.6, 4.3     # the zemlyanka in front of the left half

    def final():
        log_hall(k, hc, w, d, wh, ops, st)
        rh = k.gable(hc, w, d, wh, rise, 0.55, 0.55, 0.22, 't:shingle', 'r:plank_dark', 'r:log', cell=0.8, ridge_key='r:log')
        for x in (-3.2, 3.4):
            z = hc[1] - 0.8
            brick_chimney(k, x, z, rh(x, z) - 0.5, rh(x, z) + 1.3)
        s = S['FRONT']
        awning(k, s, 6.0, 2.4, 2.6, 1.5)
        k.fabric((1.8, 0.9, 0.05), s.W(10.6, 1.4, 0.05), s.yaw) if False else None
        # log ends of the notched corners get a plank ground apron, woodpile at the back
        for i in range(3):
            k.cyl('r:log', 0.16, 3.4, (-6.6, 0.16 + i * 0.28, -6.0 + (i % 2) * 0.12), seg=10, axis='x')
        zemlyanka(k, ZX, ZZ, 4.8, 3.6, 1.9, 0.55, seed=5)
        # a short path of planks from the door and a boot-scraper post
        k.box('r:plank', (1.6, 0.06, 2.4), s.W(6.0, 0.0, 1.7), yaw=s.yaw, bevel=0.01, cell=1.0)
        crate_stack(k, 6.8, 5.6, 2, 5, 0.7)
        flagpole(k, 7.6, 4.6, 8.4)
        pb.pennant(k, ZX + 1.8, 2.6, ZZ + 1.2, 1.2, 0.6, 1) if False else None
    fl.add(k, 7.6, 4.6, 8.4, 3.0, 1.9)

    def site_fn():
        pb.site(k, hc[0], hc[1], w, d, style='log')
        flagpole(k, 7.6, 4.6, 5.0)

    def frame_fn():
        k.box('r:soil', (w + 1.4, 0.05, d + 1.4), (0, 0.0, hc[1]), bevel=0.0, cell=2.0)
        log_hall(k, hc, w, d, 1.5, {'FRONT': [(6.0, 0.0, 1.1, 1.95, 'door')]}, st)
        k.box('t:earth', (4.8, 1.0, 3.6), (ZX, 0.0, ZZ), bevel=0.0, taper=0.6)
        flagpole(k, 7.6, 4.6, 6.5)

    def roof_probe(x, z):
        return wh + rise - (rise / (d / 2)) * abs(z - hc[1])
    pm.assemble(k, random.Random(22), hc, w, d, wh, roof_probe, S, final, site_fn, frame_fn, 'r:log')
    return k, fl, [('smoke', (-3.2, 5.6, hc[1] - 0.8)), ('spawn', (0.0, 0.0, 6.3)), ('flagTop', (7.6, 8.4, 4.6))], 46.0


# ------------------------------------------------------------------ MOTOR POOL
def soviet_motorpool():
    k = yk.Kit(seed=32)
    fl = Flags()
    hc, w, d, wh, rise = (-1.0, -3.6), 13.0, 9.0, 6.2, 4.8
    S = pb.sides_of(hc[0], hc[1], w, d)
    st = dict(frame='r:frame_white', leaf='r:plank_dark', bayframe='r:beam')
    wall = lambda x, y: 'r:brick' if y < 2.4 else 'r:plank'
    BAYC = 6.5
    ops = {'FRONT': [(BAYC, 0.0, 4.4, 4.7, 'bay'), (1.6, 3.2, 1.0, 1.5, 'window'), (11.4, 3.2, 1.0, 1.5, 'window')],
           'RIGHT': [(2.6, 3.2, 1.1, 1.5, 'window'), (6.4, 3.2, 1.1, 1.5, 'window')], 'LEFT': [(2.6, 3.2, 1.1, 1.5, 'window'), (6.4, 3.2, 1.1, 1.5, 'window')],
           'BACK': [(3.0, 3.2, 1.1, 1.5, 'window'), (10.0, 3.2, 1.1, 1.5, 'window')]}

    def final():
        pb.hall(k, hc[0], hc[1], w, d, wh, wall, ops, st, cell=0.7, thick=0.34, inner_key='r:plank_dark')
        s = S['FRONT']
        for c in (0.0, 3.2, 9.8, 13.0):       # brick piers: corners and either side of the doors
            k.box('r:brick', (0.55, wh - 0.45, 0.55), s.W(c, 0, 0.0), yaw=s.yaw, bevel=0.03, cell=0.6) if c in (0.0, 13.0) else k.box('r:brick', (0.55, wh - 0.45, 0.5), s.W(c, 0, 0.05), yaw=s.yaw, bevel=0.03, cell=0.6)
        rh = k.gable(hc, w, d, wh, rise, 0.6, 0.6, 0.24, 't:shingle', 'r:plank_dark', 'r:plank', cell=1.0, ridge_key='r:beam')
        # hayloft hatch and a hoist beam at the front gable peak
        k.box('r:plank_dark', (1.2, 1.2, 0.1), s.W(w / 2, wh + 0.5, 0.0), yaw=s.yaw, bevel=0.0)
        k.beam('r:beam', s.W(w / 2, wh + rise - 0.2, 0.1), s.W(w / 2, wh + rise - 0.2, 1.8), 0.16, 0.16, 0.01)
        k.beam('m:tarred', s.W(w / 2, wh + rise - 0.3, 1.7), s.W(w / 2, wh + 0.7, 1.7), 0.02, 0.02, 0.0)
        # lintel timber and a canvas awning over the big doors
        k.beam('r:beam', s.W(BAYC - 2.5, 4.8, 0.08), s.W(BAYC + 2.5, 4.8, 0.08), 0.28, 0.24, 0.015)
        k.quad('team', s.W(BAYC - 2.0, 5.5, 0.0), s.W(BAYC + 2.0, 5.5, 0.0), s.W(BAYC + 2.0, 5.1, 1.5), s.W(BAYC - 2.0, 5.1, 1.5), up_hint=(0, 1, 1), cell=0.9)
        # the forge: a lean-to brick shed on the left end with a tall stack and an anvil
        fx = hc[0] - w / 2 - 1.7
        k.box('r:brick', (3.0, 2.2, 3.2), (fx, 0.0, hc[1] - 0.5), bevel=0.03, cell=0.6)
        k.gable((fx, hc[1] - 0.5), 3.4, 3.6, 2.2, 0.6, 0.3, 0.3, 0.18, 't:shingle', 'r:plank_dark', 'r:plank', cell=0.9)
        cx, cz = fx, hc[1] - 0.5
        k.box('r:brick', (1.1, 5.6, 1.1), (cx, 0, cz - 0.2), bevel=0.03, taper=0.8, cell=0.7)
        k.box('t:plaster', (0.8, 3.6, 0.8), (cx, 5.5, cz - 0.2), bevel=0.03, taper=0.85, tile=2.0, cell=0.8)
        k.box('r:brick', (0.9, 0.3, 0.9), (cx, 9.0, cz - 0.2), bevel=0.02)
        k.box('m:steel', (0.5, 0.45, 0.3), (cx - 0.2, 0.0, cz + 2.0), bevel=0.04)        # anvil on a stump
        k.cyl('r:log', 0.3, 0.55, (cx - 0.2, 0.0, cz + 2.0), seg=12) if False else None
        # a ChTZ-style wheeled tractor in the yard, barrels, a woodpile
        tx, tz = hc[0] + 2.6, 4.0
        k.box('m:paint_olive', (2.3, 0.8, 1.0), (tx, 0.6, tz), yaw=14, bevel=0.06)
        k.box('m:paint_olive', (0.9, 0.7, 0.9), (tx + 0.9, 1.4, tz - 0.1), yaw=14, bevel=0.05)
        k.cyl('m:steel', 0.05, 0.9, (tx - 0.7, 1.4, tz + 0.1), seg=8)
        for (ox, oz, rr_, ww) in ((-0.7, -0.75, 0.62, 0.36), (-0.7, 0.75, 0.62, 0.36), (1.0, -0.6, 0.38, 0.24), (1.0, 0.6, 0.38, 0.24)):
            k.cyl('m:tarred', rr_, ww, (tx + ox * 1.0, rr_, tz + oz * 0.8 + 0.0), seg=14, axis='z', yaw=14)
        drums(k, 7.0, 3.6, 2, 2, 'm:paint_grey')
        for i in range(3):
            k.cyl('r:log', 0.16, 3.0, (-8.0, 0.16 + i * 0.28, 5.4), seg=10, axis='x')
        flagpole(k, -8.4, 5.6, 9.6)
    fl.add(k, -8.4, 5.6, 9.6, 3.4, 2.1)
    with k.group('Door'):
        s = S['FRONT']
        for sg in (-1, 1):
            k.box('r:plank_dark', (2.1, 4.65, 0.1), s.W(BAYC + sg * 1.05, 0.02, -0.08), yaw=s.yaw, bevel=0.0, cell=0.9)
            k.beam('r:beam', s.W(BAYC + sg * 0.1, 0.2, 0.0), s.W(BAYC + sg * 2.0, 4.5, 0.0), 0.12, 0.05, 0.0)    # diagonal brace on each leaf
            k.beam('r:beam', s.W(BAYC + sg * 0.1, 4.5, 0.0), s.W(BAYC + sg * 2.0, 0.2, 0.0), 0.12, 0.05, 0.0)

    def site_fn():
        pb.site(k, hc[0], hc[1], w, d, 'log')
        flagpole(k, -8.4, 5.6, 5.5)

    def frame_fn():
        pb.frame(k, hc[0], hc[1], w, d, wh, rise, 'timber')
        flagpole(k, -8.4, 5.6, 7.5)
        drums(k, 7.0, 3.6, 1, 3, 'm:paint_grey')
    pm.assemble(k, random.Random(5), hc, w, d, wh, pm.probe(hc, wh, rise, d), S, final, site_fn, frame_fn, 'r:plank')
    return k, fl, [('smoke', (hc[0] - w / 2 - 1.7, 9.2, hc[1] - 0.7)), ('spawn', (hc[0] + 0.0, 0.0, 2.2)), ('flagTop', (-8.4, 9.6, 5.6))], 62.0


# ------------------------------------------------------------------ DEPOT
def soviet_depot():
    k = yk.Kit(seed=42)
    fl = Flags()
    hc, w, d, wh = (0.0, -2.4), 9.0, 6.2, 2.5
    S = pb.sides_of(hc[0], hc[1], w, d)
    st = dict(frame='r:frame_white', leaf='r:plank_dark')
    ops = {'FRONT': [(4.5, 0.0, 2.6, 2.1, 'door')], 'RIGHT': [(3.1, 1.2, 0.7, 0.6, 'window')], 'LEFT': [(3.1, 1.2, 0.7, 0.6, 'window')], 'BACK': [(2.5, 1.2, 0.7, 0.6, 'window'), (6.5, 1.2, 0.7, 0.6, 'window')]}

    def final():
        log_hall(k, hc, w, d, wh, ops, st)
        k.thatch_hip(hc, w, d, wh - 0.1, 2.6, 4.2, over=0.55, thick=0.4, sag=0.12, seed=7)     # hipped thatch: the silhouette the German gable lacks
        s = S['FRONT']
        k.fabric((2.2, 0.9, 0.05), s.W(4.5, 2.25, 0.05), s.yaw)
        k.box('r:plank', (5.2, 0.55, 1.8), s.W(4.5, 0.0, 0.9), yaw=s.yaw, bevel=0.02, cell=1.0)
        k.box('r:plank', (1.8, 0.28, 1.4), s.W(4.5, 0.0, 2.3), yaw=s.yaw, bevel=0.02)
        crate_stack(k, 5.2, 1.2, 3, 6, 0.9)
        k.box('m:canvas_sand', (2.6, 1.2, 1.8), (-5.4, 0.0, 1.6), bevel=0.25, yaw=10)
        k.box('m:canvas_sand', (1.8, 0.8, 1.2), (-5.2, 1.1, 1.5), bevel=0.2, yaw=14)
        drums(k, -6.2, -4.8, 1, 3, 'm:paint_grey')
        k.box('r:plank', (2.2, 0.12, 1.1), (-3.0, 0.5, 5.0), bevel=0.01)
        for sg in (-1, 1):
            k.cyl('r:plank_dark', 0.5, 0.12, (-3.0 + sg * 1.2, 0.5, 5.0), seg=12, axis='x')
        flagpole(k, 6.0, 5.4, 8.6)
    fl.add(k, 6.0, 5.4, 8.6, 3.2, 2.0)

    def site_fn():
        pb.site(k, hc[0], hc[1], w, d, 'log')
        flagpole(k, 6.0, 5.4, 5.0)

    def frame_fn():
        k.box('r:soil', (w + 1.4, 0.05, d + 1.4), (0, 0.0, hc[1]), bevel=0.0, cell=2.0)
        log_hall(k, hc, w, d, 1.5, {'FRONT': [(4.5, 0.0, 2.6, 2.1, 'door')]}, st)
        flagpole(k, 6.0, 5.4, 6.5)
    pm.assemble(k, random.Random(7), hc, w, d, wh, pm.probe(hc, wh, 2.4, d), S, final, site_fn, frame_fn, 'r:log')
    return k, fl, [('smoke', (0.0, 3.5, hc[1])), ('spawn', (0.0, 0.0, 5.8)), ('flagTop', (6.0, 8.6, 5.4))], 46.0
