"""The rest of the player buildings (both factions). Imported by pb_buildings.py."""
import math
import os
import random
import sys

sys.path.append(os.path.dirname(__file__))
import pb  # noqa: E402
from pb import Flags, flagpole, eave_band, crate_stack, drums, sacks, stovepipe, camo_net, pennant, band  # noqa: E402
import ruin_mazanka as rm  # noqa: E402
import hq_german_field as hq  # noqa: E402
import yf_kit as yk  # noqa: E402


# ------------------------------------------------------------------ shared pieces
def assemble(k, rng, hc, w, d, wh, roof_probe, S, final, site_fn, frame_fn, wall_key='r:plank', simple=False, ruin_wh=None, ruin_key='r:plank', ruin_walls=True):
    with k.group('Stage1'):
        site_fn()
    with k.group('Stage2'):
        frame_fn()
    with k.group('Final'):
        final()
    with k.group('Damaged'):
        r = random.Random(rng.random())
        kept = pb.simple_damage(k, hc[0], hc[1], w, d, r) if simple else pb.damaged(k, hc[0], hc[1], w, d, wh, roof_probe, S, r, ruin_key)
        rm.fill_chunk_geometry(k, kept)
    with k.group('Ruin'):
        kept = pb.ruin(k, hc[0], hc[1], w, d, ruin_wh or wh, random.Random(rng.random()), wall_key=wall_key, walls=ruin_walls)
        rm.fill_chunk_geometry(k, kept)


def probe(hc, wh, rise, d):
    return lambda x, z: wh + rise - (rise / (d / 2)) * abs(z - hc[1])


def rails(k, x0, x1, z, gauge=1.5):
    for sg in (-1, 1):
        k.box('m:steel_rust', (x1 - x0, 0.15, 0.1), ((x0 + x1) / 2, 0.14, z + sg * gauge / 2), bevel=0.01)
    n = int((x1 - x0) / 0.75)
    for i in range(n + 1):
        k.box('r:plank_dark', (0.22, 0.14, gauge + 0.9), (x0 + i * (x1 - x0) / n, 0.0, z), bevel=0.01)


def wheelset(k, x, z, r=0.42, gauge=1.5):
    for sg in (-1, 1):
        k.cyl('m:steel', r, 0.14, (x, r + 0.18, z + sg * gauge / 2), seg=12, axis='z')
    k.cyl('m:steel_rust', 0.07, gauge, (x, r + 0.18, z), seg=6, axis='z')


def boxcar(k, x, z, L=6.6, body='m:paint_olive', door_open=True, team_stripe=True):
    """Covered goods wagon on rails running along x, centred at (x, z)."""
    H = 2.5
    k.box('m:steel_rust', (L, 0.3, 2.3), (x, 0.55, z), bevel=0.03)
    k.box(body, (L - 0.2, H, 2.4), (x, 0.85, z), bevel=0.04, cell=0.9, tile=5.0)
    k.box('m:corrugated', (L, 0.12, 2.6), (x, 0.85 + H, z), bevel=0.03, taper=0.96)
    for sx in (-1, 1):
        wheelset(k, x + sx * (L / 2 - 1.2), z)
        k.box('m:steel', (0.5, 0.3, 0.4), (x + sx * (L / 2 + 0.2), 0.55, z), bevel=0.02)   # buffer
    if door_open:   # sliding door pushed back, the black opening toward the platform (+z side faces the yard: put it on -z)
        k.box('m:tarred', (2.0, 1.9, 0.06), (x, 1.05, z - 1.21), bevel=0.0)
        k.box('m:paint_olive', (1.0, 2.0, 0.07), (x - 1.2, 1.0, z - 1.28), bevel=0.01)
    if team_stripe:
        k.box('team', (L - 0.25, 0.4, 0.05), (x, 2.4, z + 1.23), bevel=0.0)
        k.box('team', (L - 0.25, 0.4, 0.05), (x, 2.4, z - 1.23), bevel=0.0)


def portal_crane(k, x0, x1, z, depth=1.4, h=5.0, key='m:steel'):
    """Portal gantry along x with a trolley and hook; a team stripe along the top beam."""
    for x in (x0, x1):
        for sz in (-1, 1):
            k.beam(key, (x, 0, z + sz * depth / 2), (x, h, z + sz * depth / 2), 0.2, 0.2, 0.01)
        k.beam(key, (x, h, z - depth / 2), (x, h, z + depth / 2), 0.18, 0.18, 0.01)
        k.beam(key, (x, 0.2, z - depth / 2), (x, h - 0.3, z + depth / 2), 0.08, 0.08, 0.0)
    for sz in (-1, 1):
        k.beam(key, (x0, h, z + sz * depth / 2), (x1, h, z + sz * depth / 2), 0.26, 0.3, 0.01)
    k.box('team', (x1 - x0, 0.34, 0.06), ((x0 + x1) / 2, h - 0.05, z + depth / 2 + 0.17), bevel=0.0)
    tx = (x0 + x1) / 2 + 0.6
    k.box('m:paint_olive', (0.9, 0.35, depth + 0.4), (tx, h - 0.35, z), bevel=0.03)
    k.wire('m:tarred', (tx, h - 0.35, z), (tx, h - 2.2, z), sag=0.0, r=0.02, n=3)
    k.cyl('m:steel', 0.1, 0.26, (tx, h - 2.46, z), seg=8)
    k.box('m:steel', (0.22, 0.12, 0.08), (tx, h - 2.6, z), bevel=0.0)


def lean_sheet_roof(k, x0, x1, z0, z1, y_hi, y_lo, key='t:corrugated'):
    k.quad(key, (x0, y_hi, z0), (x1, y_hi, z0), (x1, y_lo, z1), (x0, y_lo, z1), up_hint=(0, 1, 0.3), cell=0.9)
    k.quad('r:plank_dark', (x0, y_hi - 0.1, z0), (x1, y_hi - 0.1, z0), (x1, y_lo - 0.1, z1), (x0, y_lo - 0.1, z1), up_hint=(0, -1, -0.3), cell=1.5)


def posts(k, pts, h, key='r:beam', w=0.2):
    for (x, z) in pts:
        k.beam(key, (x, 0, z), (x, h, z), w, w, 0.015)


# ------------------------------------------------------------------ HQ
def german_hq():
    k = yk.Kit(seed=11)
    rng = random.Random(11)
    fl = Flags()
    S = hq.house_sides()
    with k.group('Stage1'):
        hq.stage_one(k)
    with k.group('Stage2'):
        hq.stage_two(k)
    with k.group('Final'):
        hq.stage_three(k)
        eave_band(k, S, hq.HH, 'team', 0.42)
    with k.group('Antenna'):
        hq.mast(k, -5.5, 4.8)
        cx, cz = hq.HC
        k.wire('m:tarred', (-5.5, 9.0, 4.8), (cx - hq.HX + 0.6, hq.HH + hq.RISE, cz + 0.4), sag=0.5, r=0.01, n=8)
        k.wire('m:tarred', (-5.5, 8.0, 4.8), (-3.5, 2.6, 1.7), sag=0.35, r=0.008, n=6)
    fl.add(k, 3.3, 5.0, 8.2, 3.4, 2.1)
    with k.group('Damaged'):
        kept = pb.damaged(k, hq.HC[0], hq.HC[1], hq.HW, hq.HD, hq.HH, probe(hq.HC, hq.HH, hq.RISE, hq.HD), S, random.Random(5), 't:corrugated')
        rm.fill_chunk_geometry(k, kept)
    with k.group('Ruin'):
        kept = pb.ruin(k, hq.HC[0], hq.HC[1], hq.HW, hq.HD, hq.HH, random.Random(6), wall_key='t:plaster')
        hq.sandbag_ring(k, 'BL')
        rm.fill_chunk_geometry(k, kept)
    return k, fl, [('smoke', (-4.2, 6.9, -3.2)), ('spawn', (0.0, 0.0, 7.4)), ('flagTop', (3.3, 8.2, 5.0))], 50.0


def soviet_hq():
    k = yk.Kit(seed=12)
    rng = random.Random(12)
    fl = Flags()
    hc, w, d, wh, rise = (-1.0, -3.6), 9.6, 5.4, 2.4, 2.1
    S = pb.sides_of(hc[0], hc[1], w, d)
    st = dict(frame='r:frame_white', leaf='r:plank_dark')
    wall = lambda x, y: 'r:log'
    ops = {'FRONT': [(1.6, 0.0, 1.0, 1.95, 'door'), (3.5, 0.95, 0.9, 1.0, 'window'), (5.4, 0.95, 0.9, 1.0, 'window'), (7.4, 0.95, 0.9, 1.0, 'window'), (8.9, 0.95, 0.6, 0.9, 'window')],
           'RIGHT': [(2.7, 0.95, 0.9, 1.0, 'window')], 'LEFT': [(2.7, 0.95, 0.9, 1.0, 'window')],
           'BACK': [(2.0, 0.95, 0.9, 1.0, 'window'), (4.8, 0.95, 0.9, 1.0, 'window'), (7.6, 0.95, 0.9, 1.0, 'window')]}
    RX, RZ = 7.2, 6.6

    def bank(p0, p1, h=1.1, out=-1):
        k.sandbag_path([p0, p1], courses=2, out=out, bag=(0.7, 0.4, 0.22), inner='bulge', ring=4, base_y=h - 0.06, seed=int(abs(p0[0]) * 3 + abs(p0[1])), core=False)   # sandbag crown on the earth bank
        L = math.hypot(p1[0] - p0[0], p1[1] - p0[1])
        yaw = math.degrees(math.atan2(-(p1[1] - p0[1]), p1[0] - p0[0]))
        mid = ((p0[0] + p1[0]) / 2, (p0[1] + p1[1]) / 2)
        k.box('t:earth', (L + 0.1, h, 1.7), (mid[0], 0, mid[1]), yaw=yaw, bevel=0.0, taper=0.55, cell=1.5)
        for sgn in (-1, 1):   # log revetment on both faces
            o = k._xf(yaw, (mid[0], 0, mid[1]), [(0, 0, sgn * 0.62)])[0]
            k.box('r:log', (L, h * 0.82, 0.16), (o[0], 0, o[2]), yaw=yaw, bevel=0.03, cell=0.6)

    def ring(sides):
        if 'B' in sides:
            bank((-RX, -RZ), (RX, -RZ), out=-1)
        if 'L' in sides:
            bank((-RX, -RZ), (-RX, RZ), out=1)
        if 'R' in sides:
            bank((RX, -RZ), (RX, RZ), out=-1)
        if 'F' in sides:
            bank((-RX, RZ), (-2.0, RZ), out=1)
            bank((2.0, RZ), (RX, RZ), out=1)
            for gx in (-2.25, 2.25):
                k.beam('r:beam', (gx, 0, RZ), (gx, 3.2, RZ), 0.24, 0.24, 0.02)
            k.beam('r:beam', (-2.25, 3.0, RZ), (2.25, 3.0, RZ), 0.2, 0.2, 0.015)
            k.box('team', (4.2, 0.55, 0.07), (0, 2.38, RZ), bevel=0.0)    # team board under the gate beam
        for (x, z) in ((-RX, -RZ), (RX, -RZ), (-RX, RZ), (RX, RZ)):
            if x * z != 0:
                k.box('t:earth', (1.9, 1.4, 1.9), (x, 0, z), yaw=45, bevel=0.0, taper=0.6)
                ang = math.degrees(math.atan2(z, x))
                k.sandbag_arc((x, z), 1.0, ang - 105, ang + 105, courses=3, out=-1, bag=(0.7, 0.4, 0.22), inner='bulge', ring=4, base_y=1.3, seed=int(x * 5 + z), core=False)

    def final():
        pb.hall(k, hc[0], hc[1], w, d, wh, wall, ops, st, cell=0.5, yticks=())
        rh = k.gable(hc, w, d, wh, rise, 0.6, 0.55, 0.24, 't:planks', 'r:plank_dark', 'r:log', cell=0.9, ridge_key='r:log')
        eave_band(k, S, wh, 'team', 0.4)
        s = S['FRONT']
        k.box('r:plank', (4.4, 0.28, 1.6), s.W(2.6, 0.0, 0.8), yaw=s.yaw, bevel=0.02, cell=1.0)
        for px in (0.6, 4.6):
            k.beam('r:beam', s.W(px, 0.28, 1.4), s.W(px, 2.3, 1.4), 0.14, 0.14, 0.012)
        k.quad('team', s.W(0.4, 2.45, 0.0), s.W(4.8, 2.45, 0.0), s.W(4.8, 2.1, 1.7), s.W(0.4, 2.1, 1.7), up_hint=(0, 1, 1), cell=1.0)
        k.quad('team', s.W(0.4, 2.41, 0.0), s.W(4.8, 2.41, 0.0), s.W(4.8, 2.06, 1.7), s.W(0.4, 2.06, 1.7), up_hint=(0, -1, -1), cell=1.0)
        x, z = -3.6, hc[1] - 0.8
        k.box('t:plaster', (0.65, 2.0, 0.65), (x, rh(x, z) - 0.6, z), bevel=0.03, taper=0.9, tile=2.0)
        k.box('r:brick', (0.7, 0.3, 0.7), (x, rh(x, z) + 1.35, z), bevel=0.02)
        ring('FBLR')
        hq.tent(k, (4.6, -4.6), 90, 3.8, 2.7, 1.3, 2.25)
        flagpole(k, 4.0, 5.0, 9.4)
        crate_stack(k, -6.0, 1.4, 3, 5, 0.8)
        hq.car(k, (-4.0, 3.6), -20)

    fl.add(k, 4.0, 5.0, 9.4, 3.6, 2.2)
    with k.group('Antenna'):
        hq.mast(k, -5.6, 3.6, 10.5)
        k.wire('m:tarred', (-5.6, 10.0, 3.6), (hc[0] - w / 2 + 0.6, wh + rise, hc[1] + 0.4), sag=0.5, r=0.01, n=8)

    def site_fn():
        pb.site(k, hc[0], hc[1], w, d, 'log')
        ring('BL')
        flagpole(k, 4.0, 5.0, 6.0)

    def frame_fn():
        pb.frame(k, hc[0], hc[1], w, d, wh, rise, 'log')
        ring('BLR')
        flagpole(k, 4.0, 5.0, 7.5)
        hq.car(k, (-4.0, 3.6), -20)
    assemble(k, random.Random(3), hc, w, d, wh, probe(hc, wh, rise, d), S, final, site_fn, frame_fn, 'r:log')
    return k, fl, [('smoke', (-3.6, 6.1, hc[1] - 0.8)), ('spawn', (0.0, 0.0, 7.6)), ('flagTop', (4.0, 9.4, 5.0))], 52.0


# ------------------------------------------------------------------ WAR FACTORY
def german_motorpool():
    k = yk.Kit(seed=31)
    fl = Flags()
    hc, w, d, wh, rise = (0.0, -3.4), 15.0, 8.8, 4.0, 2.1
    st = dict(frame='m:paint_grey', leaf='m:paint_olive', bayframe='m:steel')
    wall = lambda x, y: 'm:concrete' if y < 0.5 else 'm:paint_grey'
    ops = {'FRONT': [(1.6, 0.0, 1.0, 2.1, 'door'), (7.5, 0.0, 5.6, 3.6, 'bay'), (3.8, 2.3, 1.4, 1.0, 'window'), (11.2, 2.3, 1.4, 1.0, 'window'), (13.4, 2.3, 1.4, 1.0, 'window')],
           'RIGHT': [(4.4, 2.3, 1.6, 1.0, 'window')], 'LEFT': [(4.4, 2.3, 1.6, 1.0, 'window')],
           'BACK': [(2.5, 2.3, 1.6, 1.0, 'window'), (7.5, 2.3, 1.6, 1.0, 'window'), (12.5, 2.3, 1.6, 1.0, 'window')]}
    S = pb.sides_of(hc[0], hc[1], w, d)

    def final():
        pb.hall(k, hc[0], hc[1], w, d, wh, wall, ops, st, cell=0.75, thick=0.35, inner_key='m:paint_olive')
        k.gable(hc, w, d, wh, rise, 0.5, 0.5, 0.24, 't:corrugated', 'm:steel_rust', 'm:paint_grey', cell=1.0, ridge_key='m:steel')
        # raised roof light along the ridge
        ry = wh + rise
        k.box('m:paint_olive', (9.0, 0.9, 1.6), (0, ry - 0.25, hc[1]), bevel=0.03)
        for sg in (-1, 1):
            k.quad('r:glass', (-4.4, ry + 0.1, hc[1] + sg * 0.82), (4.4, ry + 0.1, hc[1] + sg * 0.82), (4.4, ry + 0.55, hc[1] + sg * 0.82), (-4.4, ry + 0.55, hc[1] + sg * 0.82), up_hint=(0, 0, sg))
        k.box('t:corrugated', (9.6, 0.12, 2.3), (0, ry + 0.62, hc[1]), bevel=0.03)
        eave_band(k, S, wh, 'team', 0.5)
        s = S['FRONT']
        k.box('team', (7.0, 0.55, 0.07), s.W(7.5, 3.95, 0.05), yaw=s.yaw, bevel=0.0)         # bay header board
        stovepipe(k, -4.8, hc[1] - 1.5, ry - 2.6, ry + 1.0, 'm:steel', 0.14)
        # gantry crane over the yard beside the bay, drums, spare wheels and track links
        portal_crane(k, 3.2, 9.0, 5.0, 1.6, 5.4)
        drums(k, 8.3, -2.8, 2, 3)
        for i in range(3):
            k.cyl('m:tarred', 0.55, 0.38, (-8.2, 0.55 + i * 0.0, -5.5 + i * 1.3), seg=12, axis='x') if False else None
        for i in range(4):
            k.cyl('m:tarred', 0.5, 0.42, (-9.1, 0.5, -2.2 + i * 0.5), seg=12, axis='x')
        for i in range(6):
            k.box('m:steel_rust', (1.0, 0.1, 0.5), (-8.9 + (i % 2) * 0.3, 0.1 * (i // 2) + 0.02, 3.6 + (i // 2) * 0.0), yaw=k.r(-6, 6), bevel=0.01)
        k.box('m:canvas_sand', (2.2, 1.0, 1.4), (-8.6, 0.0, 1.8), bevel=0.2, yaw=10)
        flagpole(k, -7.8, 6.6, 9.4)
    fl.add(k, -7.8, 6.6, 9.4, 3.4, 2.1)
    with k.group('Door'):
        s = S['FRONT']
        k.box('m:corrugated', (5.5, 3.55, 0.1), s.W(7.5, 0.02, -0.08), yaw=s.yaw, bevel=0.0, cell=1.1)
        k.box('team', (5.5, 0.3, 0.12), s.W(7.5, 3.25, -0.03), yaw=s.yaw, bevel=0.0)

    def site_fn():
        pb.site(k, hc[0], hc[1], w, d)
        flagpole(k, -7.8, 6.6, 5.5)

    def frame_fn():
        pb.frame(k, hc[0], hc[1], w, d, wh, rise)
        portal_crane(k, 3.2, 9.0, 5.0, 1.6, 3.5) if False else None
        flagpole(k, -7.8, 6.6, 7.5)
        drums(k, 8.3, -2.8, 1, 3)
    assemble(k, random.Random(4), hc, w, d, wh, probe(hc, wh, rise, d), S, final, site_fn, frame_fn, 'm:concrete', ruin_key='t:corrugated')
    return k, fl, [('smoke', (-4.8, 7.2, hc[1] - 1.5)), ('spawn', (7.5, 0.0, 2.6)), ('flagTop', (-7.8, 9.4, 6.6))], 62.0


def soviet_motorpool():
    k = yk.Kit(seed=32)
    fl = Flags()
    hc, w, d, wh, rise = (-1.0, -3.2, ), 14.0, 8.4, 3.6, 2.6
    hc = (-1.0, -3.2)
    st = dict(frame='r:frame_white', leaf='r:plank_dark', bayframe='r:beam')
    wall = lambda x, y: 'r:brick' if y < 0.5 else 'r:plank'
    ops = {'FRONT': [(1.5, 0.0, 1.0, 2.0, 'door'), (7.0, 0.0, 5.0, 3.3, 'bay'), (3.6, 1.8, 1.2, 1.1, 'window'), (10.8, 1.8, 1.2, 1.1, 'window'), (12.6, 1.8, 1.2, 1.1, 'window')],
           'RIGHT': [(4.2, 1.8, 1.4, 1.1, 'window')], 'LEFT': [(4.2, 1.8, 1.4, 1.1, 'window')],
           'BACK': [(2.5, 1.8, 1.4, 1.1, 'window'), (7.0, 1.8, 1.4, 1.1, 'window'), (11.5, 1.8, 1.4, 1.1, 'window')]}
    S = pb.sides_of(hc[0], hc[1], w, d)

    def final():
        pb.hall(k, hc[0], hc[1], w, d, wh, wall, ops, st, cell=0.7, thick=0.32, inner_key='r:plank_dark')
        k.gable(hc, w, d, wh, rise, 0.55, 0.5, 0.24, 't:planks', 'r:plank_dark', 'r:plank', cell=1.0, ridge_key='r:beam')
        eave_band(k, S, wh, 'team', 0.45)
        s = S['FRONT']
        k.box('team', (6.2, 0.55, 0.07), s.W(7.0, 3.45, 0.05), yaw=s.yaw, bevel=0.0)
        # the forge: a tall chimney stack at the back corner, whitewashed shaft and a brick top
        cx, cz = hc[0] - w / 2 + 1.0, hc[1] - d / 2 + 0.2
        k.box('r:brick', (1.3, 3.6, 1.3), (cx, 0, cz - 0.3), bevel=0.03, taper=0.9, cell=0.8)
        k.box('t:plaster', (0.9, 4.6, 0.9), (cx, 3.5, cz - 0.3), bevel=0.03, taper=0.85, tile=2.0, cell=0.8)
        k.box('r:brick', (0.95, 0.35, 0.95), (cx, 8.0, cz - 0.3), bevel=0.02)
        # lean-to shed on the right with a stripped-down tractor
        lx0, lx1 = hc[0] + w / 2 + 0.1, hc[0] + w / 2 + 3.4
        posts(k, [(lx1, hc[1] - 2.8), (lx1, hc[1] + 0.2), (lx1, hc[1] + 3.2)], 2.6)
        lean_sheet_roof(k, lx0, lx1 + 0.4, hc[1] - 3.6, hc[1] + 3.8, 3.4, 2.5)
        k.box('m:paint_olive', (2.0, 0.9, 1.0), (lx0 + 1.6, 0.55, hc[1] + 0.2), bevel=0.05)
        for sx, sz, r_ in ((-0.7, -0.6, 0.45), (-0.7, 0.9, 0.45), (0.8, -0.5, 0.3), (0.8, 0.8, 0.3)):
            k.cyl('m:tarred', r_, 0.3, (lx0 + 1.6 + sx, r_, hc[1] + 0.2 + sz), seg=12, axis='z')
        crate_stack(k, lx0 + 0.4, hc[1] + 2.4, 2, 5, 0.7)
        # water barrels and oil drums in front
        drums(k, 7.0, 3.6, 2, 3, 'm:paint_grey')
        flagpole(k, -8.2, 6.2, 9.6)
        k.box('r:log', (3.0, 0.4, 0.5), (3.6, 0, 6.6), yaw=20, bevel=0.03)
    fl.add(k, -8.2, 6.2, 9.6, 3.4, 2.1)
    with k.group('Door'):
        s = S['FRONT']
        for i, sg in enumerate((-1, 1)):
            k.box('r:plank_dark', (2.5, 3.3, 0.1), s.W(7.0 + sg * 1.25, 0.02, -0.08), yaw=s.yaw, bevel=0.0, cell=0.9)
            k.box('team', (2.5, 0.28, 0.12), s.W(7.0 + sg * 1.25, 3.0, -0.02), yaw=s.yaw, bevel=0.0)

    def site_fn():
        pb.site(k, hc[0], hc[1], w, d, 'log')
        flagpole(k, -8.2, 6.2, 5.5)

    def frame_fn():
        pb.frame(k, hc[0], hc[1], w, d, wh, rise, 'timber')
        flagpole(k, -8.2, 6.2, 7.5)
        drums(k, 7.0, 3.6, 1, 3, 'm:paint_grey')
    assemble(k, random.Random(5), hc, w, d, wh, probe(hc, wh, rise, d), S, final, site_fn, frame_fn, 'r:plank')
    return k, fl, [('smoke', (hc[0] - w / 2 + 1.0, 8.4, hc[1] - d / 2 - 0.1)), ('spawn', (hc[0] + 0.0, 0.0, 2.2)), ('flagTop', (-8.2, 9.6, 6.2))], 62.0


def hsh_(x, y):
    return pb.hsh(x, y)


# ------------------------------------------------------------------ DEPOT
def open_frame(k, hc, w, d, wh, rise, n=4, key='r:beam', cap=True):
    for i in range(n + 1):
        x = hc[0] - w / 2 + w * i / n
        for sz in (-1, 1):
            k.beam(key, (x, 0, hc[1] + sz * d / 2), (x, wh, hc[1] + sz * d / 2), 0.24, 0.24, 0.015)
        k.beam(key, (x, wh, hc[1] - d / 2), (x, wh + rise, hc[1]), 0.16, 0.14, 0.01)
        k.beam(key, (x, wh, hc[1] + d / 2), (x, wh + rise, hc[1]), 0.16, 0.14, 0.01)
        k.beam(key, (x, wh, hc[1] - d / 2), (x, wh, hc[1] + d / 2), 0.16, 0.16, 0.01)
    for sz in (-1, 1):
        k.beam(key, (hc[0] - w / 2, wh, hc[1] + sz * d / 2), (hc[0] + w / 2, wh, hc[1] + sz * d / 2), 0.2, 0.2, 0.01)
    k.beam(key, (hc[0] - w / 2, wh + rise, hc[1]), (hc[0] + w / 2, wh + rise, hc[1]), 0.18, 0.18, 0.01)


def german_depot():
    k = yk.Kit(seed=41)
    fl = Flags()
    hc, w, d, wh, rise = (0.0, -2.2), 11.0, 6.4, 3.1, 1.5
    S = pb.sides_of(hc[0], hc[1], w, d)

    def final():
        k.box('m:concrete', (w + 0.6, 0.2, d + 0.6), (hc[0], 0.0, hc[1]), bevel=0.03, cell=2.0)
        open_frame(k, hc, w, d, wh, rise, 4)
        k.gable(hc, w, d, wh, rise, 0.6, 0.6, 0.2, 't:corrugated', 'r:plank_dark', 'm:paint_grey', cell=1.0)
        # back wall of sandbags and planks, team canvas banners hung between the front posts
        k.sandbag_path([(hc[0] - w / 2, hc[1] - d / 2 + 0.2), (hc[0] + w / 2, hc[1] - d / 2 + 0.2)], courses=5, out=-1, bag=(0.7, 0.38, 0.24), inner='bulge', ring=5, seed=21)
        k.wall(lambda x, y: 'r:plank_dark', (hc[0] - w / 2, hc[1] - d / 2 + 0.05), (hc[0] + w / 2, hc[1] - d / 2 + 0.05), wh, (0, 1), cell=0.8)
        for i in range(4):
            x = hc[0] - w / 2 + w * (i + 0.5) / 4
            k.quad('team', (x - 1.1, wh - 0.1, hc[1] + d / 2 + 0.05), (x + 1.1, wh - 0.1, hc[1] + d / 2 + 0.05), (x + 1.1, wh - 1.0, hc[1] + d / 2 + 0.05), (x - 1.1, wh - 1.0, hc[1] + d / 2 + 0.05), up_hint=(0, 0, 1), cell=1.0)
        # stock: crate blocks, sack stacks, drums, a covered pile; a hand cart at the front
        for i, x in enumerate((-4.2, -2.4, -0.6)):
            crate_stack(k, hc[0] + x, hc[1] - 1.6, 3, i * 7, 0.9)
        for i in range(3):
            crate_stack(k, hc[0] + 1.6 + i * 1.1, hc[1] - 1.8, 2, 5, 0.95)
        sacks(k, hc[0] + 4.3, hc[1] + 0.3, 3, 2)
        drums(k, hc[0] - 4.6, hc[1] + 1.6, 2, 2)
        k.box('m:canvas_sand', (2.2, 1.0, 1.6), (hc[0] + 3.2, 0.0, hc[1] - 2.2), bevel=0.22, yaw=-8)
        k.box('r:plank', (1.6, 0.12, 0.9), (hc[0] - 1.0, 0.45, hc[1] + 2.0), bevel=0.01)
        for sg in (-1, 1):
            k.cyl('m:tarred', 0.42, 0.1, (hc[0] - 1.0 + sg * 0.5, 0.42, hc[1] + 2.5), seg=12, axis='z') if False else None
            k.cyl('m:tarred', 0.42, 0.1, (hc[0] - 1.0 + sg * 0.92, 0.42, hc[1] + 2.0), seg=12, axis='x')
        # camouflage net draped over the right-hand side, loading ramp at the front
        camo_net(k, (hc[0] + 5.5, hc[1] - 3.2 - 1.6), (hc[0] + 5.5, hc[1] + 3.0 + 1.0), 3.0, 0.2) if False else None
        k.quad('m:camo', (hc[0] + 5.6, 3.2, hc[1] - 3.9), (hc[0] + 8.1, 1.2, hc[1] - 3.9), (hc[0] + 8.1, 1.2, hc[1] + 3.6), (hc[0] + 5.6, 3.2, hc[1] + 3.6), up_hint=(1, 1, 0), cell=1.2)
        k.box('r:plank', (4.0, 0.14, 1.8), (hc[0] + 1.0, 0.0, hc[1] + d / 2 + 1.4), bevel=0.02, tilt=0.0, cell=1.0)
        flagpole(k, 6.4, 5.2, 8.6)
    fl.add(k, 6.4, 5.2, 8.6, 3.2, 2.0)

    def site_fn():
        pb.site(k, hc[0], hc[1], w, d)
        flagpole(k, 6.4, 5.2, 5.0)

    def frame_fn():
        k.box('m:concrete', (w + 0.6, 0.2, d + 0.6), (hc[0], 0.0, hc[1]), bevel=0.03, cell=2.0)
        open_frame(k, hc, w, d, wh, rise, 4)
        for x in (-4.0, -1.5):
            crate_stack(k, hc[0] + x, hc[1] - 1.6, 2, 4, 0.9)
        flagpole(k, 6.4, 5.2, 6.5)
    assemble(k, random.Random(6), hc, w, d, wh, probe(hc, wh, rise, d), S, final, site_fn, frame_fn, 'r:plank_dark', simple=True, ruin_wh=0.8, ruin_walls=False)
    return k, fl, [('smoke', (0.0, 2.0, hc[1])), ('spawn', (1.0, 0.0, 5.8)), ('flagTop', (6.4, 8.6, 5.2))], 46.0


def soviet_depot():
    k = yk.Kit(seed=42)
    fl = Flags()
    hc, w, d, wh, rise = (0.0, -2.4), 9.0, 6.2, 2.5, 1.4
    S = pb.sides_of(hc[0], hc[1], w, d)
    st = dict(frame='r:frame_white', leaf='r:plank_dark')
    ops = {'FRONT': [(4.5, 0.0, 2.6, 2.1, 'door')], 'RIGHT': [(3.1, 1.2, 0.7, 0.6, 'window')], 'LEFT': [(3.1, 1.2, 0.7, 0.6, 'window')], 'BACK': [(2.5, 1.2, 0.7, 0.6, 'window'), (6.5, 1.2, 0.7, 0.6, 'window')]}

    def final():
        pb.hall(k, hc[0], hc[1], w, d, wh, lambda x, y: 'r:log', ops, st, cell=0.5, yticks=())
        k.gable(hc, w, d, wh, rise, 0.7, 0.6, 0.45, 't:earth', 'r:plank_dark', 'r:log', cell=1.2, ridge_key='r:log')    # sod roof
        eave_band(k, S, wh, 'team', 0.36)
        s = S['FRONT']
        k.box('team', (3.2, 0.45, 0.06), s.W(4.5, 2.2, 0.05), yaw=s.yaw, bevel=0.0)
        # raised loading platform and ramp in front of the doors, stock under tarps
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
        pb.frame(k, hc[0], hc[1], w, d, wh, rise, 'log')
        flagpole(k, 6.0, 5.4, 6.5)
    assemble(k, random.Random(7), hc, w, d, wh, probe(hc, wh, rise, d), S, final, site_fn, frame_fn, 'r:log')
    return k, fl, [('smoke', (0.0, 3.0, hc[1])), ('spawn', (0.0, 0.0, 5.8)), ('flagTop', (6.0, 8.6, 5.4))], 46.0


# ------------------------------------------------------------------ HOUSE (billets)
def german_house():
    k = yk.Kit(seed=51)
    fl = Flags()
    hc, w, d = (0.0, -0.4), 8.0, 6.6
    S = pb.sides_of(hc[0], hc[1], w, d)

    def final():
        hq.tent(k, (-2.2, -1.8), 0, 4.4, 2.9, 1.4, 2.4)
        hq.tent(k, (2.4, -1.8), 0, 4.4, 2.9, 1.4, 2.4)
        # Feldkueche: field kitchen on a two-wheel limber with a chimney and a cauldron lid
        kx, kz = 0.1, 2.7
        k.box('m:paint_olive', (1.9, 0.85, 1.0), (kx, 0.6, kz), bevel=0.05, cell=0.8)
        k.box('m:steel', (1.9, 0.1, 1.0), (kx, 1.45, kz), bevel=0.02)
        k.cyl('m:steel', 0.34, 0.16, (kx - 0.4, 1.45, kz), seg=10)
        k.cyl('m:steel', 0.11, 1.1, (kx + 0.55, 1.45, kz), seg=8)
        k.cyl('m:steel', 0.17, 0.1, (kx + 0.55, 2.5, kz), seg=8)
        for sg in (-1, 1):
            k.cyl('m:tarred', 0.5, 0.12, (kx + 0.15, 0.5, kz + sg * 0.62), seg=12, axis='z')
        k.beam('m:steel', (kx - 0.95, 0.55, kz), (kx - 2.2, 0.35, kz), 0.1, 0.1, 0.0)          # drawbar
        # table and benches, pennant mast with the big pennant
        k.box('r:plank', (2.2, 0.07, 0.8), (-2.4, 0.8, 2.4), bevel=0.01)
        for sx in (-1, 1):
            k.beam('r:beam', (-2.4 + sx * 0.95, 0, 2.4), (-2.4 + sx * 0.95, 0.8, 2.4), 0.09, 0.09, 0.0)
            k.box('r:plank', (2.1, 0.06, 0.28), (-2.4, 0.46, 2.4 + sx * 0.65), bevel=0.01)
        drums(k, 3.2, 1.9, 1, 2)
        sacks(k, 3.0, -4.8, 2, 3)
        flagpole(k, -3.8, 3.0, 6.6)
    fl.add(k, -3.8, 3.0, 6.6, 2.4, 1.5)

    def site_fn():
        k.box('r:soil', (w + 1.0, 0.05, d + 1.0), (0, 0.0, hc[1]), bevel=0.0, cell=2.0)
        for sx in (-2.2, 2.4):   # pegged-out tent plots and folded bundles
            k.box('r:soil', (3.2, 0.03, 4.6), (sx, 0.06, -1.8), bevel=0.0)
            hq.tent(k, (sx, -1.8), 0, up=False)
        for i in range(6):
            k.beam('r:beam', (-3.9 + i * 1.6, 0, -3.8), (-3.9 + i * 1.6, 0.4, -3.8), 0.04, 0.04, 0.0)
        crate_stack(k, 2.6, 2.4, 2, 5, 0.8)
        flagpole(k, -3.8, 3.0, 4.0)

    def frame_fn():
        hq.tent(k, (-2.2, -1.8), 0, 4.4, 2.9, 1.4, 2.4)
        hq.tent(k, (2.4, -1.8), 0, up=False)
        k.box('m:paint_olive', (1.9, 0.85, 1.0), (0.1, 0.6, 2.7), bevel=0.05)
        flagpole(k, -3.8, 3.0, 5.5)
    assemble(k, random.Random(8), hc, w, d, 1.2, None, S, final, site_fn, frame_fn, 'r:plank', simple=True, ruin_wh=0.3, ruin_walls=False)
    return k, fl, [('smoke', (0.65, 2.7, 2.7)), ('spawn', (0.0, 0.0, 4.4)), ('flagTop', (-3.8, 6.6, 3.0))], 30.0


def soviet_house():
    k = yk.Kit(seed=52)
    fl = Flags()
    hc, w, d = (0.0, -0.3), 8.0, 6.8
    S = pb.sides_of(hc[0], hc[1], w, d)

    def dugout(x, z, L, W, H, yaw=0):
        """An earth-roofed zemlyanka: a low mound with a timber doorway on its +z face, a stovepipe and a slit window."""
        k.box('t:earth', (L, H, W), (x, 0, z), yaw=yaw, bevel=0.0, taper=0.58, cell=1.2)
        k.box('t:earth', (L * 0.8, 0.35, W * 0.7), (x, H - 0.05, z), yaw=yaw, bevel=0.0, taper=0.7)
        p = lambda ox, oy, oz: k._xf(yaw, (x, 0, z), [(ox, oy, oz)])[0]
        fz = W / 2 - 0.15
        for sg in (-1, 1):
            q = p(sg * 0.6, 0, fz)
            k.beam('r:beam', (q[0], 0, q[2]), (q[0], 1.6, q[2]), 0.18, 0.18, 0.015)
        q = p(0, 1.6, fz)
        k.box('r:beam', (1.6, 0.2, 0.26), (q[0], 1.6, q[2]), yaw=yaw, bevel=0.02)
        q = p(0, 0, fz - 0.15)
        k.box('r:plank_dark', (1.0, 1.55, 0.08), (q[0], 0, q[2]), yaw=yaw, bevel=0.01)
        k.box('team', (1.7, 0.18, 0.28), (p(0, 1.8, fz + 0.05)[0], 1.78, p(0, 1.8, fz + 0.05)[2]), yaw=yaw, bevel=0.0)
        q = p(L * 0.25, H, -W * 0.1)
        stovepipe(k, q[0], q[2], H - 0.1, H + 0.9)
        q = p(-L * 0.28, 0.55, fz - 0.2)
        k.box('m:tarred', (0.6, 0.22, 0.1), (q[0], 0.55, q[2]), yaw=yaw, bevel=0.0)
        k.box('r:log', (1.6, 0.4, 0.5), (p(1.2, 0, fz + 0.5)[0], 0, p(1.2, 0, fz + 0.5)[2]), yaw=yaw + 8, bevel=0.03)

    def final():
        dugout(-2.1, -1.4, 4.4, 3.4, 1.7, 0)
        dugout(2.3, -1.6, 4.0, 3.2, 1.55, 0)
        dugout(0.3, 2.3, 3.0, 2.5, 1.4, 12)
        crate_stack(k, -3.5, 2.6, 2, 5, 0.7)
        flagpole(k, 3.6, 2.9, 7.0)
    fl.add(k, 3.6, 2.9, 7.0, 2.4, 1.5)

    def site_fn():
        for (x, z, L, W) in ((-2.1, -1.4, 4.4, 3.4), (2.3, -1.6, 4.0, 3.2), (0.3, 2.3, 3.0, 2.5)):
            k.box('r:soil', (L + 1.2, 0.05, W + 1.0), (x, 0.0, z), bevel=0.0)
            k.box('t:earth', (L + 0.6, 0.3, 0.9), (x, 0.0, z - W / 2 - 0.3), bevel=0.0, taper=0.5)   # spoil heap from the pit
        for i in range(8):
            k.box('r:log', (2.6, 0.26, 0.26), (-3.4, i % 4 * 0.26, 3.6 + (i // 4) * 0.0 + (i % 2) * 0.0), yaw=90 * 0 + 4, bevel=0.03)
        flagpole(k, 3.6, 2.9, 4.0)

    def frame_fn():
        for (x, z, L, W, H) in ((-2.1, -1.4, 4.4, 3.4, 1.7), (2.3, -1.6, 4.0, 3.2, 1.55), (0.3, 2.3, 3.0, 2.5, 1.4)):
            k.box('r:soil', (L + 1.0, 0.05, W + 0.8), (x, 0.0, z), bevel=0.0)
            for i in range(6):   # log walls of the pit and the roof poles
                k.beam('r:log', (x - L / 2 + L * i / 5, 0, z + W / 2 - 0.2), (x - L / 2 + L * i / 5, H, z + W / 2 - 0.2), 0.22, 0.22, 0.02)
                k.beam('r:log', (x - L / 2 + L * i / 5, H, z - W / 2), (x - L / 2 + L * i / 5, H, z + W / 2), 0.2, 0.2, 0.02)
        k.box('t:earth', (4.0, 0.5, 3.0), (-2.1, 1.7, -1.4), bevel=0.0, taper=0.6)    # first earth on one roof
        flagpole(k, 3.6, 2.9, 5.5)
    assemble(k, random.Random(9), hc, w, d, 1.2, None, S, final, site_fn, frame_fn, 'r:log', simple=True, ruin_wh=0.3, ruin_walls=False)
    return k, fl, [('smoke', (-1.0, 2.6, -1.4)), ('spawn', (0.0, 0.0, 4.2)), ('flagTop', (3.6, 7.0, 2.9))], 30.0


# ------------------------------------------------------------------ PROCESSING PLANT (rail transfer depot)
def german_plant():
    k = yk.Kit(seed=61)
    fl = Flags()
    hc, w, d, wh = (0.0, -3.4), 11.0, 3.6, 1.2          # the loading platform
    S = pb.sides_of(hc[0], hc[1], w, d)

    def final():
        # platform: concrete edge, plank deck, ramp at one end, bumpers
        k.box('m:concrete', (w, 1.1, d), (hc[0], 0.0, hc[1]), bevel=0.04, cell=1.5)
        k.box('r:plank', (w - 0.2, 0.08, d - 0.2), (hc[0], 1.1, hc[1]), bevel=0.01, cell=1.2)
        k.box('r:plank', (3.0, 0.14, d - 0.6), (hc[0] - w / 2 - 1.4, 0.0, hc[1]), bevel=0.02, cell=1.2)
        k.box('team', (w, 0.28, 0.06), (hc[0], 0.7, hc[1] + d / 2 + 0.03), bevel=0.0)
        # signal hut on the platform
        hx, hz = hc[0] - 3.8, hc[1] - 0.4
        old = k.tmat
        k.tmat = lambda v: (v[0], v[1] + 1.1, v[2])
        pb.hall(k, hx, hz, 3.0, 2.2, 2.1, lambda x, y: 'm:paint_olive', {'FRONT': [(1.5, 0.0, 0.8, 1.7, 'door')], 'RIGHT': [(1.1, 0.9, 0.7, 0.7, 'window')]},
                dict(frame='m:paint_grey', leaf='m:paint_grey'), cell=0.7, yticks=())
        k.gable((hx, hz), 3.0, 2.2, 2.1, 0.8, 0.35, 0.3, 0.15, 't:corrugated', 'm:tarred', 'm:paint_olive', cell=0.9)
        k.tmat = old
        # rail spur in front, boxcar and gantry crane across platform and rail
        rails(k, -9.0, 9.0, 1.9)
        boxcar(k, 1.0, 1.9, 6.8)
        portal_crane(k, 2.8, 8.0, -0.6, 4.4, 6.2)
        for i, x in enumerate((-1.5, 0.5)):
            crate_stack(k, hc[0] + x, hc[1] + 0.8, 2, 4, 0.85)
        sacks(k, hc[0] + 2.6, hc[1] - 0.6, 3, 4)
        drums(k, hc[0] + 4.4, hc[1] + 0.4, 2, 2)
        # buffer stop at the end of the spur
        k.box('m:steel_rust', (0.5, 0.8, 1.9), (-9.3, 0.0, 1.9), bevel=0.03)
        flagpole(k, 7.0, -5.8, 9.0) if False else flagpole(k, -7.0, 4.7, 8.6)
    fl.add(k, -7.0, 4.7, 8.6, 3.2, 2.0)

    def site_fn():
        pb.site(k, hc[0], hc[1], w, d)
        rails(k, -9.0, 0.0, 1.9)
        flagpole(k, -7.0, 4.7, 5.0)

    def frame_fn():
        k.box('m:concrete', (w, 0.6, d), (hc[0], 0.0, hc[1]), bevel=0.04, cell=1.5)
        rails(k, -9.0, 9.0, 1.9)
        for x in (-4.5, 0, 4.5):
            for sz in (-1, 1):
                k.beam('m:steel', (hc[0] + x, 0.6, hc[1] + sz * 1.2), (hc[0] + x, 4.4, hc[1] + sz * 1.2), 0.2, 0.2, 0.01)
        flagpole(k, -7.0, 4.7, 6.5)
        crate_stack(k, 2.0, -3.0, 2, 4, 0.85)
    assemble(k, random.Random(10), hc, w, d, wh, None, S, final, site_fn, frame_fn, 'm:concrete', simple=True, ruin_wh=0.5, ruin_walls=False)
    return k, fl, [('smoke', (-3.8, 3.6, -3.8)), ('spawn', (0.0, 0.0, 5.6)), ('flagTop', (-7.0, 8.6, 4.7))], 50.0


def soviet_plant():
    k = yk.Kit(seed=62)
    fl = Flags()
    hc, w, d, wh, rise = (-1.5, -3.0), 8.0, 5.2, 2.6, 4.0
    S = pb.sides_of(hc[0], hc[1], w, d)
    st = dict(frame='r:frame_white', leaf='r:plank_dark')
    LIFT = 1.2

    def final():
        # granary on stone piers: raised floor, plank walls, a very steep roof
        for i in range(4):
            for j in range(3):
                k.box('m:concrete', (0.6, LIFT, 0.6), (hc[0] - w / 2 + 0.5 + i * (w - 1.0) / 3, 0.0, hc[1] - d / 2 + 0.5 + j * (d - 1.0) / 2), bevel=0.04, taper=0.8)
        k.box('r:plank', (w + 0.2, 0.22, d + 0.2), (hc[0], LIFT - 0.05, hc[1]), bevel=0.02, cell=1.2)
        # walls built from floor level: shift via building the hall then raising? build it at LIFT by writing walls directly
        for name, s in S.items():
            ops = [(3.8, 0.0, 1.5, 2.0)] if name == 'FRONT' else ([(2.0, 1.2, 0.7, 0.7)] if name in ('RIGHT', 'LEFT') else [])
            k.wall(lambda x, y: 'r:plank', s.a, s.b, wh, s.out, cell=0.6, openings=ops, base=LIFT) if False else None
        old = k.tmat
        k.tmat = lambda v: (v[0], v[1] + LIFT, v[2])
        ops = {'FRONT': [(3.8, 0.0, 1.5, 2.0, 'door')], 'RIGHT': [(2.0, 1.2, 0.7, 0.7, 'window')], 'LEFT': [(2.0, 1.2, 0.7, 0.7, 'window')], 'BACK': [(4.0, 1.2, 0.7, 0.7, 'window')]}
        pb.hall(k, hc[0], hc[1], w, d, wh, lambda x, y: 'r:plank', ops, st, cell=0.6, yticks=())
        k.gable(hc, w, d, wh, rise, 0.6, 0.6, 0.22, 't:shingle', 'r:plank_dark', 'r:plank', cell=0.9, ridge_key='r:log')   # very steep shingled roof
        s = S['FRONT']
        k.beam('r:beam', s.W(w / 2, wh + rise - 0.3, 0.1), s.W(w / 2, wh + rise - 0.3, 1.9), 0.18, 0.18, 0.01)   # hoist beam at the gable peak
        k.box('r:plank_dark', (0.9, 1.1, 0.1), s.W(w / 2, wh + 0.6, 0.0), yaw=s.yaw, bevel=0.0)
        k.cyl('r:log', 0.45, 0.8, (hc[0], wh + rise - 0.1, hc[1]), seg=8)   # roof ventilator
        k.box('team', (1.6, 0.5, 0.07), s.W(3.8, 2.7, 0.04), yaw=s.yaw, bevel=0.0)
        k.tmat = old
        # loading ramp from the ground to the door, with side rails
        s = S['FRONT']
        k.box('r:plank', (2.0, 0.12, 3.6), s.W(3.8, 0.0, 1.8 + 0.2), yaw=s.yaw, bevel=0.02, tilt=0.0, cell=1.0)
        for sg in (-1, 1):
            k.beam('r:beam', s.W(3.8 + sg * 1.0, 0.0, 3.6), s.W(3.8 + sg * 1.0, LIFT, 0.2), 0.12, 0.14, 0.01)
        # rail spur with a flat wagon, sacks, drums
        rails(k, -7.0, 7.0, 3.6)
        k.box('m:steel_rust', (4.6, 0.25, 2.2), (1.0, 0.65, 3.6), bevel=0.03)
        k.box('r:plank', (4.4, 0.12, 2.1), (1.0, 0.9, 3.6), bevel=0.01, cell=1.2)
        for sx in (-1, 1):
            wheelset(k, 1.0 + sx * 1.5, 3.6)
        for sz in (-1, 1):
            k.box('r:plank_dark', (4.4, 0.5, 0.06), (1.0, 1.0, 3.6 + sz * 1.03), bevel=0.0)
        sacks(k, -0.6, 3.1, 2, 3)
        k.box('team', (4.5, 0.3, 0.05), (1.0, 0.7, 4.72), bevel=0.0)
        drums(k, -6.2, -1.6, 2, 2, 'm:paint_grey')
        sacks(k, 5.4, 0.6, 2, 3)
        flagpole(k, 5.6, 5.8, 8.8)
    fl.add(k, 5.6, 5.8, 8.8, 3.2, 2.0)

    def site_fn():
        pb.site(k, hc[0], hc[1], w, d, 'log')
        rails(k, -7.0, 0.0, 3.6)
        flagpole(k, 5.6, 5.8, 5.0)

    def frame_fn():
        for i in range(4):
            for j in range(3):
                k.box('m:concrete', (0.6, LIFT, 0.6), (hc[0] - w / 2 + 0.5 + i * (w - 1.0) / 3, 0.0, hc[1] - d / 2 + 0.5 + j * (d - 1.0) / 2), bevel=0.04, taper=0.8)
        old = k.tmat
        k.tmat = lambda v: (v[0], v[1] + LIFT, v[2])
        pb.frame(k, hc[0], hc[1], w, d, wh, rise, 'timber')
        k.tmat = old
        rails(k, -7.0, 7.0, 3.6)
        flagpole(k, 5.6, 5.8, 6.5)
    assemble(k, random.Random(11), hc, w, d, wh, probe((hc[0], hc[1]), wh + LIFT, rise, d), S, final, site_fn, frame_fn, 'r:plank')
    return k, fl, [('smoke', (0.0, 4.0, hc[1])), ('spawn', (0.0, 0.0, 6.0)), ('flagTop', (5.6, 8.8, 5.8))], 48.0


# ------------------------------------------------------------------ BUNKERS
def camo_net_draped(k, x0, x1, z0, z1, y_hi, y_lo, seed=3, nx=None, nz=5):
    """Camouflage net draped over poles: an uneven grid of mesh with ragged holes, sagging between the poles, knotted burlap and foliage strips
    hanging from it. Both faces; the corners sit on the pole tops (y_hi), the middle sags toward y_lo."""
    rr = random.Random(seed)
    nx = nx or max(6, round((x1 - x0) / 0.62))
    P = {}
    for j in range(nz + 1):
        for i in range(nx + 1):
            u, v = i / nx, j / nz
            sag = math.sin(u * math.pi) ** 0.8 * (0.35 + 0.65 * math.sin(v * math.pi))
            ripple = math.sin(u * 17 + v * 5 + seed) * 0.05 + math.sin(u * 7 - v * 11) * 0.04
            y = y_hi - (y_hi - y_lo) * sag + rr.uniform(-0.05, 0.05) + ripple
            P[i, j] = (x0 + (x1 - x0) * u + rr.uniform(-0.07, 0.07), y, z0 + (z1 - z0) * v + rr.uniform(-0.08, 0.08))
    for j in range(nz):
        for i in range(nx):
            border = i in (0, nx - 1) or j in (0, nz - 1)
            if not border and rr.random() < 0.16:
                continue   # a hole
            q = [P[i, j], P[i + 1, j], P[i + 1, j + 1], P[i, j + 1]]
            key = 'm:camo_net'
            k.quad(key, *q, up_hint=(0, 1, 0))
            k.quad(key, q[0], q[3], q[2], q[1], up_hint=(0, -1, 0))
    # frayed strips: burlap and foliage dangling from the edges and a few knots in the middle
    for _ in range(26):
        i, j = rr.randrange(nx), rr.choice((0, nz, rr.randrange(nz + 1)))
        a, b = P[i, j], P[min(i + 1, nx), j]
        t = rr.random()
        px, py, pz = a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, a[2] + (b[2] - a[2]) * t
        ln = rr.uniform(0.3, 0.75)
        key = rr.choice(('m:camo_net', 'r:leaf', 'm:canvas_olive', 'm:camo_net'))
        k.quad(key, (px, py, pz), (px + 0.1, py, pz), (px + 0.12 + rr.uniform(-0.05, 0.05), py - ln, pz + rr.uniform(-0.08, 0.08)), (px + rr.uniform(-0.05, 0.05), py - ln, pz + rr.uniform(-0.08, 0.08)), up_hint=(0, 0, 1))
        k.quad(key, (px, py, pz), (px, py - ln, pz), (px + 0.12, py - ln, pz), (px + 0.1, py, pz), up_hint=(0, 0, -1))
    return P


def german_bunker():
    k = yk.Kit(seed=71)
    fl = Flags()
    hc, w, d, wh = (0.0, 0.0), 5.8, 4.6, 1.5
    S = pb.sides_of(0.0, 0.0, w, d)
    BAG = (0.62, 0.36, 0.21)
    SLIT = 1.15   # half width of the firing embrasure

    def walls(courses, base_y=-0.01, seed=5):
        # one running-bond wall around the box, open at the embrasure; outward = -1 (see Kit.sandbag_path)
        pts = [(-SLIT, d / 2), (-w / 2, d / 2), (-w / 2, -d / 2), (w / 2, -d / 2), (w / 2, d / 2), (SLIT, d / 2)]
        return k.sandbag_path(pts, courses=courses, out=-1, bag=BAG, inner='bulge', ring=6, seed=seed, base_y=base_y)

    def final():
        k.box('r:soil', (w + 1.6, 0.05, d + 1.6), (0, 0.0, 0), bevel=0.0, cell=2.0)
        h = walls(7)
        # firing embrasure: a sill of bags, a dark opening framed in timber, a log lintel with bags over it, the MG barrel inside
        k.sandbag_path([(-SLIT, d / 2), (SLIT, d / 2)], courses=2, out=1, bag=BAG, inner='bulge', ring=6, seed=9)
        k.box('r:char', (2.0 * SLIT + 0.7, 0.9, 0.3), (0, 0.1, d / 2 - 1.5), bevel=0.0)
        k.box('r:char', (2.0 * SLIT + 0.7, 0.05, 1.2), (0, 0.04, d / 2 - 0.9), bevel=0.0)                   # the dark opening / bunker interior seen through it
        k.soot_pts.append((0.0, 0.6, d / 2 - 0.9, 1.3, 0.9))
        for zz, sc in ((d / 2 - 0.8, 1.0), (d / 2 - 1.25, 1.15)):   # soot-black interior: scorch decals layered in front of the charred back panel
            hw = SLIT + 0.25
            k.quad('d:scorch', (-hw, 0.06, zz), (hw, 0.06, zz), (hw, 1.0, zz), (-hw, 1.0, zz), up_hint=(0, 0, 1), tile=1.0)
        for sg in (-1, 1):
            k.beam('r:beam', (sg * (SLIT + 0.02), 0.2, d / 2 + 0.2), (sg * (SLIT + 0.02), 1.12, d / 2 + 0.2), 0.14, 0.16, 0.012)
        k.beam('r:log', (-SLIT - 0.4, 1.2, d / 2 + 0.2), (SLIT + 0.4, 1.2, d / 2 + 0.2), 0.3, 0.26, 0.02)
        k.box('r:plank', (2.0 * SLIT, 0.05, 0.4), (0, 0.34, d / 2 + 0.2), bevel=0.01)                      # sill plank
        k.sandbag_path([(-SLIT - 0.2, d / 2), (SLIT + 0.2, d / 2)], courses=1, out=1, bag=BAG, inner='bulge', ring=5, seed=10, base_y=1.32)
        k.cyl('m:steel', 0.045, 1.2, (0.0, 0.68, d / 2 + 0.45), seg=6, axis='z')                           # MG barrel with its jacket
        k.cyl('m:steel', 0.07, 0.42, (0.0, 0.68, d / 2 + 0.15), seg=6, axis='z')
        k.box('m:steel', (0.34, 0.24, 0.5), (0.0, 0.56, d / 2 - 0.25), bevel=0.02)
        for sg in (-1, 1):   # ammo boxes beside the gun
            k.box('m:crates', (0.35, 0.22, 0.25), (sg * 0.55, 0.0, d / 2 - 0.5), yaw=sg * 8, bevel=0.01)
        # log roof: round logs across the box, ends resting on the left and right walls
        wt = h - 0.03
        nlogs = 16
        for i in range(nlogs):
            x = -w / 2 - 0.15 + (w + 0.3) * i / (nlogs - 1)
            k.cyl('r:log', 0.15, d + 0.9 + k.r(-0.1, 0.1), (x, wt + 0.13, k.r(-0.05, 0.05)), seg=8, axis='z')
        # earth blanket pressed into the logs, then a parapet of bags around the roof edge and loose bags on top
        k.box('t:earth', (w + 0.1, 0.2, d + 0.5), (0, wt + 0.24, 0), bevel=0.0, taper=0.86, cell=1.4)
        yt = wt + 0.4
        k.sandbag_path([(-w / 2 + 0.2, d / 2 - 0.05), (-w / 2 + 0.2, -d / 2 + 0.05), (w / 2 - 0.2, -d / 2 + 0.05), (w / 2 - 0.2, d / 2 - 0.05)], courses=2, out=-1, bag=BAG, inner='bulge', ring=5, seed=12, base_y=yt)
        k.sandbag_stack((0.3, -0.4), (3, 2), yaw=8, y0=wt + 0.35)
        # camo net: a short draped rear/top section on poles, front and slit left open; team canvas strip along its front edge
        nz0, nz1 = -d / 2 - 0.9, 0.3
        x0, x1 = -w / 2 - 0.9, w / 2 + 0.9
        poles = [(x0, nz0), (x1, nz0), (x0, nz1), (x1, nz1), (0.0, nz0)]
        for (x, z) in poles:
            k.beam('r:beam', (x, 0, z), (x, 2.5, z), 0.12, 0.12, 0.01)
        camo_net_draped(k, x0, x1, nz0, nz1, 2.5, 1.9, seed=4)
        for xc in (-w / 4 - 0.3, w / 4 + 0.3):    # two short team-colour canvas valances hung from the net's front edge
            k.fabric((1.7, 0.75, 0.05), (xc, 1.55, nz1 + 0.05), 0.0)
        crate_stack(k, w / 2 + 0.6, d / 2 + 0.8, 2, 4, 0.5)
        flagpole(k, 3.4, 3.2, 5.0)
    fl.add(k, 3.4, 3.2, 5.0, 1.8, 1.1)

    def site_fn():
        k.box('r:soil', (w + 1.4, 0.05, d + 1.4), (0, 0.0, 0), bevel=0.0, cell=2.0)
        k.box('t:earth', (w + 1.2, 0.4, 1.0), (0, 0.0, -d / 2 - 1.0), bevel=0.0, taper=0.5)
        for i in range(6):
            k.box('r:log', (3.4, 0.26, 0.26), (3.3, (i // 3) * 0.26, 2.6 + (i % 3) * 0.28), yaw=4, bevel=0.03)
        k.sandbag_stack((-2.8, 3.0), (3, 2), yaw=4)
        flagpole(k, 3.4, 3.2, 3.5)

    def frame_fn():
        k.box('r:soil', (w + 1.4, 0.05, d + 1.4), (0, 0.0, 0), bevel=0.0, cell=2.0)
        k.sandbag_path([(w / 2, -d / 2), (-w / 2, -d / 2), (-w / 2, d / 2)], courses=3, out=-1, bag=BAG, inner='bulge', ring=5, seed=6)
        for i in range(0, 8, 2):
            k.beam('r:log', (-w / 2 - 0.3, 1.5, -d / 2 + 0.4 + i * (d - 0.8) / 7), (w / 2 + 0.3, 1.5, -d / 2 + 0.4 + i * (d - 0.8) / 7), 0.28, 0.28, 0.02)
        for sx in (-1, 1):
            for sz in (-1, 1):
                k.beam('r:log', (sx * w / 2, 0, sz * d / 2), (sx * w / 2, 1.5, sz * d / 2), 0.28, 0.28, 0.02)
        k.sandbag_stack((2.2, 3.0), (3, 2), yaw=-6)
        flagpole(k, 3.4, 3.2, 4.5)
    assemble(k, random.Random(12), hc, w, d, wh, lambda x, z: 1.9, S, final, site_fn, frame_fn, 'm:sandbag', simple=True, ruin_wh=0.5)
    return k, fl, [('smoke', (0.0, 1.8, 0.0)), ('flagTop', (3.4, 5.0, 3.2)), ('muzzle', (0.0, 0.68, d / 2 + 1.05))], 26.0


def soviet_bunker():
    k = yk.Kit(seed=72)
    fl = Flags()
    hc, w, d, wh = (0.0, 0.0), 6.0, 5.0, 1.7
    S = pb.sides_of(0.0, 0.0, w, d)

    def final():
        # DZOT: log walls banked in earth, a turf roof on log beams, a firing slit in the front, a trench entrance on the right
        k.box('r:soil', (w + 2.6, 0.05, d + 2.6), (0, 0.0, 0), bevel=0.0, cell=2.0)
        k.box('t:earth', (w + 2.2, wh + 0.25, d + 2.0), (0, 0, 0.0), bevel=0.0, taper=0.62, cell=1.6)       # the mound
        k.box('t:earth', (w - 0.4, 0.3, d - 0.4), (0, wh + 0.1, 0), bevel=0.0, taper=0.8)                  # crown
        for i in range(6):   # grass tufts on the roof
            k.blob('r:leaf', (k.r(-2.2, 2.2), wh + 0.4, k.r(-1.6, 1.6)), (0.35, 0.12, 0.3), seg=5, rings=2, jitter=0.2)
        s = S['FRONT']
        # log face of the front with the slit
        for i in range(5):
            k.box('r:log', (w - 0.2, 0.28, 0.35), s.W(s.L / 2, 0.15 + i * 0.28, 0.45), yaw=s.yaw, bevel=0.03, cell=1.0) if i not in (2,) else None
        for sg in (-1, 1):
            k.box('r:log', (w / 2 - 0.75, 0.28, 0.35), s.W(s.L / 2 + sg * (w / 4 + 0.4), 0.15 + 2 * 0.28, 0.45), yaw=s.yaw, bevel=0.03)
        k.box('m:tarred', (1.5, 0.28, 0.4), s.W(s.L / 2, 0.15 + 2 * 0.28, 0.4), yaw=s.yaw, bevel=0.0)
        k.cyl('m:steel', 0.045, 0.9, (0.0, 0.85, d / 2 + 0.55), seg=6, axis='z')
        # entrance trench with log steps on the right side
        k.box('r:soil', (1.2, 0.05, 2.6), (w / 2 + 1.3, 0.0, 0.4), bevel=0.0)
        for i in range(3):
            k.box('r:log', (1.0, 0.18, 0.22), (w / 2 + 1.3, i * 0.18, 1.1 - i * 0.55), bevel=0.02)
        k.box('r:plank_dark', (0.1, 1.3, 0.9), (w / 2 + 0.55, 0.0, -0.4), bevel=0.01)
        k.box('team', (1.7, 0.4, 0.06), s.W(s.L / 2, 1.05, 0.7), yaw=s.yaw, bevel=0.0)
        sacks(k, -2.6, 3.0, 1, 3)
        flagpole(k, -3.4, 3.4, 5.2)
    fl.add(k, -3.4, 3.4, 5.2, 1.9, 1.2)

    def site_fn():
        k.box('r:soil', (w + 2.0, 0.05, d + 1.6), (0, 0.0, 0), bevel=0.0, cell=2.0)
        k.box('t:earth', (w + 1.0, 0.5, 1.2), (0, 0.0, -d / 2 - 1.2), bevel=0.0, taper=0.5)
        for i in range(6):
            k.box('r:log', (3.4, 0.26, 0.26), (-3.4, (i // 3) * 0.26, 2.6 + (i % 3) * 0.28), yaw=4, bevel=0.03)
        flagpole(k, -3.4, 3.4, 3.5)

    def frame_fn():
        k.box('r:soil', (w + 2.0, 0.05, d + 1.6), (0, 0.0, 0), bevel=0.0, cell=2.0)
        k.box('t:earth', (w + 1.6, 0.9, 1.4), (0, 0.0, -d / 2 - 0.9), bevel=0.0, taper=0.5)
        for name, s in S.items():
            if name in ('BACK', 'LEFT', 'FRONT'):
                for i in range(3):
                    k.box('r:log', (s.L, 0.28, 0.34), s.W(s.L / 2, i * 0.28, 0.0), yaw=s.yaw, bevel=0.03, cell=1.0)
        flagpole(k, -3.4, 3.4, 4.5)
    assemble(k, random.Random(13), hc, w, d, wh, lambda x, z: 2.0, S, final, site_fn, frame_fn, 'r:log', simple=True, ruin_wh=0.5)
    return k, fl, [('smoke', (0.0, 2.0, 0.0)), ('flagTop', (-3.4, 5.2, 3.4)), ('muzzle', (0.0, 0.85, d / 2 + 1.0))], 24.0
