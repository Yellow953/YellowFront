"""Moscow, December 1941: log izbas, banya, well, wooden church, brick city-edge buildings, factory, military props.
Run: Blender -b --python Tools/Blender/models/moscow_kit.py -- <Name> ... [--preview]
Names: IzbaA_intact IzbaA_damaged IzbaA_burnt IzbaB_* Banya Well Woodpile LogFence Church
       BrickA_intact BrickA_damaged BrickA_shell BrickB_* Factory_intact Factory_damaged
       LogBunker SnowTrench BarbedWire HedgehogM
Front = +z. Exports to Tools/Blender/staging/moscow (copy to Assets/_Project/Models/Buildings once reviewed). Mirror-baked for Unity (YF_FLIPX).
Pieces with LODs: 0.4 / 0.15. No snow is modelled: the shader puts it on every upward face.
"""
import math
import os
import sys

sys.path.append(os.path.join(os.path.dirname(__file__), '..'))
sys.path.append(os.path.dirname(__file__))
import bpy  # noqa: E402
import lib  # noqa: E402
import yf_kit as yk  # noqa: E402
from yf_kit import Side  # noqa: E402

STAGE = os.path.normpath(os.path.join(os.path.dirname(__file__), '..', 'staging', 'moscow'))
os.makedirs(STAGE, exist_ok=True)
os.environ.setdefault('YF_EXPORT_DIR', STAGE)
os.environ.setdefault('YF_FLIPX', '1')


def hsh(a, b, k=0):
    return ((int(a * 13.7) * 73856093) ^ (int(b * 17.3) * 19349663) ^ (k * 83492791)) % 1000 / 1000.0


def sides(WX, WZ):
    hx, hz = WX / 2, WZ / 2
    return {'FRONT': Side((-hx, hz), (hx, hz), (0, 1)), 'RIGHT': Side((hx, hz), (hx, -hz), (1, 0)),
            'BACK': Side((hx, -hz), (-hx, -hz), (0, -1)), 'LEFT': Side((-hx, -hz), (-hx, hz), (-1, 0))}


def ragged(seed, lo, hi, L, steps=7):
    pts = [(i / steps * L, lo + (hi - lo) * hsh(i, seed, 5)) for i in range(steps + 1)]

    def fn(x):
        for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
            if x0 <= x <= x1:
                return y0 + (y1 - y0) * (x - x0) / (x1 - x0)
        return pts[-1][1]
    return fn


def walls(k, S, WH, ops, wallkey, tops=None, innerkey=None, cell=0.6, cap=0.0, capkey=None, frame=True, glass=True, burnt=False, thick=0.3):
    """Four walls with openings, an inner skin, reveals, glass and painted frames. ops: side -> [(centre, y0, w, h, kind)]"""
    tops = tops or {}
    for name, s in S.items():
        o = [(c, y0, w, h, kd) for c, y0, w, h, kd in ops.get(name, [])]
        if burnt:
            o = [x for x in o if x[1] + x[3] < 0.9]
        oo = [(c, y0, w, h) for c, y0, w, h, _ in o]
        k.wall(wallkey, s.a, s.b, WH, s.out, cell=cell, openings=oo, top_fn=tops.get(name), cap=cap, cap_key=capkey or 'r:char')
        inn = Side((s.a[0] - s.out[0] * thick, s.a[1] - s.out[1] * thick), (s.b[0] - s.out[0] * thick, s.b[1] - s.out[1] * thick), (-s.out[0], -s.out[1]))
        k.wall(innerkey or wallkey, inn.a, inn.b, WH, inn.out, cell=1.2, openings=oo, top_fn=tops.get(name))
        for (c, y0, w, h, kind) in o:
            k.reveal('r:clay', s.a, (s.u[0], s.u[1], s.L), (c, y0, w, h), thick, s.out)
            if kind == 'window':
                if glass and not burnt:
                    g0, g1 = s.W(c - w / 2, y0, -0.2), s.W(c + w / 2, y0, -0.2)
                    k.quad('r:glass', g0, g1, (g1[0], y0 + h, g1[2]), (g0[0], y0 + h, g0[2]), up_hint=(s.out[0], 0, s.out[1]))
                    k.box('r:frame_white', (0.03, h, 0.03), s.W(c, y0, -0.18), yaw=s.yaw, bevel=0.0)
                    k.box('r:frame_white', (w, 0.03, 0.03), s.W(c, y0 + h * 0.58, -0.18), yaw=s.yaw, bevel=0.0)
                if frame:
                    fw = 0.12
                    k.box('r:frame_blue', (w + 2 * fw, fw, 0.09), s.W(c, y0 + h, 0.0), yaw=s.yaw, bevel=0.012)
                    for sg in (-1, 1):
                        k.box('r:frame_blue', (fw, h, 0.09), s.W(c + sg * (w / 2 + fw / 2), y0, 0.0), yaw=s.yaw, bevel=0.012)
                    k.box('r:frame_white', (w + 2 * fw + 0.1, 0.07, 0.16), s.W(c, y0 - 0.07, 0.04), yaw=s.yaw, bevel=0.012)
                    # carved pediment (kokoshnik) over the lintel
                    k.box('r:frame_white', (w + 2 * fw + 0.16, 0.1, 0.07), s.W(c, y0 + h + fw, 0.03), yaw=s.yaw, bevel=0.01, taper=0.55)
            elif kind == 'door':
                if not burnt:
                    k.box('r:plank_dark', (w - 0.02, h - 0.02, 0.07), s.W(c, y0 + 0.01, -0.1), yaw=s.yaw, bevel=0.01)
                k.box('r:frame_blue', (w + 0.26, 0.13, 0.1), s.W(c, y0 + h, 0.0), yaw=s.yaw, bevel=0.012)
                for sg in (-1, 1):
                    k.box('r:frame_blue', (0.13, h, 0.1), s.W(c + sg * (w / 2 + 0.065), y0, 0.0), yaw=s.yaw, bevel=0.012)
            elif kind == 'gate':
                k.box('r:plank_dark', (w - 0.04, h - 0.03, 0.08), s.W(c, y0 + 0.01, -0.12), yaw=s.yaw, bevel=0.01)


def log_corners(k, WX, WZ, WH, burnt=False, course=0.27, r=0.15, short=False):
    """Notched log ends sticking out at the four corners, alternating x / z courses."""
    hx, hz = WX / 2, WZ / 2
    n = int((WH - 0.1) / course)
    key = 'r:char' if burnt else 'r:log'
    for i in range(n):
        y = 0.18 + i * course
        if burnt and hsh(i, WX, 9) < 0.35 * (i / n + 0.3):
            continue
        for sx in (-1, 1):
            for sz in (-1, 1):
                if i % 2 == 0:
                    k.cyl(key, r, 0.62, (sx * (hx - 0.05), y, sz * (hz - 0.15)), seg=8, axis='x')
                else:
                    k.cyl(key, r, 0.62, (sx * (hx - 0.15), y, sz * (hz - 0.05)), seg=8, axis='z')


def roof_slab(k, sg, x0, x1, WZ, y0, rise, over, thick=0.12, top='r:plank_dark', under='r:plank', cell=0.9):
    """One slope of a steep gable (ridge along x at z=0), only between x0 and x1."""
    hz = WZ / 2
    slope = rise / hz
    hzo = hz + over
    ye = y0 - slope * over
    a, b = (x0, ye, sg * hzo), (x1, ye, sg * hzo)
    c, d = (x1, y0 + rise, 0.0), (x0, y0 + rise, 0.0)
    lo = lambda p: (p[0], p[1] - thick, p[2])
    k.quad(top, a, b, c, d, up_hint=(0, 1, sg), cell=cell)
    k.quad(under, lo(a), lo(b), lo(c), lo(d), up_hint=(0, -1, -sg), cell=cell * 1.6)
    k.quad(top, lo(a), lo(b), b, a, up_hint=(0, 0, sg), cell=cell)
    for xx, sx in ((x0, -1), (x1, 1)):
        k._commit([(xx, ye, sg * hzo), (xx, y0 + rise, 0.0), (xx, y0 + rise - thick, 0.0), (xx, ye - thick, sg * hzo)], [(0, 1, 2, 3)], top, None, 0.0, closed=False, up_hint=(sx, 0, 0))
    return lambda x, z: y0 + rise - slope * abs(z)


def gable_ends(k, WX, WZ, y0, rise, key='r:plank'):
    hx, hz = WX / 2, WZ / 2
    for sx in (-1, 1):
        k._commit([(sx * hx, y0 - 0.02, -hz), (sx * hx, y0 - 0.02, hz), (sx * hx, y0 + rise, 0.0)], [(0, 1, 2)], key, 2.0, 0.0, closed=False, up_hint=(sx, 0, 0))
        # vertical plank boarding on the gable, a small round vent
        k.cyl('r:frame_blue', 0.22, 0.05, (sx * (hx + 0.02), y0 + rise * 0.35, 0), seg=10, axis='x')


def rafters(k, WX, WZ, y0, rise, over, x0, x1, step=0.9, burnt=False):
    hz = WZ / 2
    slope = rise / hz
    key = 'r:char' if burnt else 'r:beam'
    x = x0
    while x <= x1 + 1e-3:
        for sg in (-1, 1):
            k.beam(key, (x, y0 - slope * over - 0.05, sg * (hz + over)), (x, y0 + rise - 0.1, 0.0), 0.1, 0.1, 0.0)
        x += step


def chimney(k, cx, cz, base, top, burnt=False):
    k.box('r:brick', (0.7, top - base, 0.7), (cx, base, cz), bevel=0.03, taper=0.9, cell=0.5)
    k.box('r:brick', (0.8, 0.22, 0.8), (cx, top - 0.1, cz), bevel=0.02)
    k.soot_pts += [(cx, top, cz, 0.9, 0.55)]


def stove(k, cx, cz, burnt=False):
    k.box('r:stove', (1.5, 1.3, 1.3), (cx, 0.0, cz), bevel=0.06, cell=0.5)
    k.box('r:brick', (0.64, 1.5, 0.64), (cx, 1.3, cz), bevel=0.03, taper=0.9)


def decal(k, key, side, s_along, y, w, h, d=0.012):
    k.quad(key, side.W(s_along - w / 2, y, d), side.W(s_along + w / 2, y, d), side.W(s_along + w / 2, y + h, d), side.W(s_along - w / 2, y + h, d), up_hint=(side.out[0], 0, side.out[1]))


def rubble(k, items, keys):
    for (x, z, n) in items:
        for i in range(n):
            ra = k.r(0.1, 0.32)
            k.blob(k.rng.choice(keys), (x + k.r(-0.9, 0.9), ra * 0.3, z + k.r(-0.9, 0.9)), (ra, ra * 0.55, ra * 0.8), seg=6, rings=3, jitter=0.3, bevel=0.0)


def fallen_logs(k, pts, key='r:char', r=0.14):
    for (x, z, ln, yaw) in pts:
        k.cyl(key, r, ln, (x, r, z), seg=8, axis='x', yaw=yaw)


# ---------------------------------------------------------------- izba
IZBA = {
    'A': dict(WX=6.4, WZ=5.0, door=4.9, win=[1.3, 3.1], side=[2.0], back=[1.5, 4.4], porch=True, chim=(-0.9, -0.5)),
    'B': dict(WX=7.8, WZ=5.2, door=1.3, win=[3.0, 4.7, 6.4], side=[1.7, 3.4], back=[1.8, 3.9, 6.0], porch=False, chim=(1.4, -0.3)),
}
WH = 2.5


def izba(variant, state):
    P = IZBA[variant]
    WX, WZ = P['WX'], P['WZ']
    S = sides(WX, WZ)
    hx, hz = WX / 2, WZ / 2
    k = yk.Kit(seed={'intact': 3, 'damaged': 5, 'burnt': 8}[state] + (30 if variant == 'B' else 0))
    burnt, damaged = state == 'burnt', state == 'damaged'
    ops = {
        'FRONT': [(P['door'], 0.0, 0.95, 1.8, 'door')] + [(c, 1.0, 0.72, 0.95, 'window') for c in P['win']],
        'RIGHT': [(c, 1.0, 0.7, 0.9, 'window') for c in P['side']],
        'BACK': [(c, 1.0, 0.7, 0.9, 'window') for c in P['back']],
        'LEFT': [(2.1, 1.0, 0.7, 0.9, 'window')],
    }
    tops = {}
    if burnt:
        tops = {'FRONT': ragged(1, 0.5, 1.5, S['FRONT'].L), 'RIGHT': ragged(2, 0.3, 1.2, S['RIGHT'].L), 'BACK': ragged(3, 0.4, 1.8, S['BACK'].L), 'LEFT': ragged(4, 0.3, 1.1, S['LEFT'].L)}
    elif damaged:
        tops = {'RIGHT': lambda x: 0.7 + 0.9 * abs(math.sin(x * 2.3)) * (0.5 + 0.5 * math.cos((x - 2.5) * 1.6)) if 1.2 < x < 4.0 else WH}
    walls(k, S, WH, ops, lambda x, y: 'r:char' if (burnt and y > 0.2) else 'r:log', tops=tops, innerkey=lambda x, y: 'r:char' if burnt else 'r:log', cell=0.9, cap=0.25 if (burnt or damaged) else 0.0, burnt=burnt)
    log_corners(k, WX, WZ, WH, burnt)
    # floor, earth bench
    k.box('r:char' if burnt else 'r:plank_dark', (WX - 0.6, 0.06, WZ - 0.6), (0, 0.02, 0), bevel=0.0, cell=1.5)
    if not burnt:
        k.box('r:clay', (WX - 0.3, 0.45, 0.4), (0, 0.0, hz + 0.2), bevel=0.06, taper=0.98)
        k.box('r:plank', (WX - 0.3, 0.05, 0.46), (0, 0.45, hz + 0.23), bevel=0.01)
        if P['porch']:   # kryltso: two carved posts under a small plank hood, three steps
            px = P['door'] - WX / 2
            for sg in (-1, 1):
                k.beam('r:beam', (px + sg * 0.62, 0.0, hz + 1.1), (px + sg * 0.62, 2.15, hz + 1.1), 0.13, 0.13, 0.015)
            k.box('r:plank_dark', (1.7, 0.12, 1.5), (px, 2.15, hz + 0.45), bevel=0.02, tilt=0.0)
            k.box('r:plank', (1.4, 0.18, 1.1), (px, 0.0, hz + 0.9), bevel=0.02)
            k.box('r:plank', (1.4, 0.36, 0.5), (px, 0.0, hz + 1.2), bevel=0.02)
    # chimney, stove, roof
    cx, cz = P['chim']
    stove(k, cx, cz)
    rise = 2.1
    if burnt:
        chimney(k, cx, cz, 2.8, 4.4)
        fallen_logs(k, [(-1.6, 0.8, 3.4, 12), (1.4, -0.6, 3.0, -20), (0.2, 1.7, 2.6, 78), (-2.2, -1.5, 2.4, 40)])
        for (p0, p1) in (((-3.0, 2.1, 1.7), (-0.4, 0.9, 1.1)), ((2.9, 1.6, 1.0), (1.1, 0.35, -0.2)), ((-2.7, 1.2, -2.0), (2.0, 0.3, -1.1))):
            k.beam('r:char', p0, p1, 0.12, 0.14, 0.012)
        k.soot_pts += [(0, 0.6, 0, 5.5, 0.7), (-2.5, 0.8, 0, 3.0, 0.6), (2.5, 0.8, 0, 3.0, 0.6)]
    else:
        over = 0.5
        if damaged:   # the back slope is torn open towards the stove, the front slope holds
            roof_slab(k, 1, -hx - over, hx + over, WZ, WH, rise, over)
            roof_slab(k, -1, -hx - over, -hx * 0.05, WZ, WH, rise, over)
            roof_slab(k, -1, hx * 0.62, hx + over, WZ, WH, rise, over)
            rafters(k, WX, WZ, WH, rise, over, -hx * 0.05, hx * 0.62 + 0.1, 0.8, True)
            k.beam('r:beam', (-hx - 0.3, WH + rise - 0.06, 0), (hx + 0.3, WH + rise - 0.06, 0), 0.16, 0.14, 0.01)
            k.soot_pts += [(hx * 0.3, WH + 0.5, -1.0, 1.8, 0.8)]
        else:
            roof_slab(k, 1, -hx - over, hx + over, WZ, WH, rise, over)
            roof_slab(k, -1, -hx - over, hx + over, WZ, WH, rise, over)
            k.box('r:plank_dark', (WX + 2 * over + 0.1, 0.16, 0.34), (0, WH + rise - 0.06, 0), bevel=0.03)
            for sg in (-1, 1):   # carved ridge end (okhlupen) and a barge board
                k.box('r:frame_white', (0.5, 0.2, 0.2), (sg * (hx + over + 0.1), WH + rise - 0.1, 0), bevel=0.04, taper=0.5)
        gable_ends(k, WX, WZ, WH, rise)
        chimney(k, cx, cz, WH + 0.9, WH + rise + 0.8)
    # decals
    if not burnt:
        decal(k, 'd:stain', S['FRONT'], 0.9, 0.3, 1.8, 0.9)
        decal(k, 'd:stain', S['BACK'], WX * 0.6, 0.3, 1.8, 0.9)
        decal(k, 'd:crack', S['FRONT'], WX - 0.8, 0.5, 0.7, 1.3)
    if damaged:
        decal(k, 'd:scorch', S['RIGHT'], 2.2, 0.3, 3.0, 2.0)
        decal(k, 'd:soot', S['FRONT'], WX - 1.0, 1.9, 0.9, 1.3)
    if burnt:
        k.quad('d:scorch', (-hx - 0.8, 0.03, -hz - 0.8), (hx + 0.8, 0.03, -hz - 0.8), (hx + 0.8, 0.03, hz + 0.8), (-hx - 0.8, 0.03, hz + 0.8), up_hint=(0, 1, 0), tile=1.0)
    if damaged:
        rubble(k, [(hx + 0.4, -0.4, 5), (hx + 0.2, 1.0, 4), (hx + 0.9, -1.4, 4)], ['r:log', 'r:plank', 'r:char'])
        k.beam('r:beam', (hx - 0.2, 1.9, 1.6), (hx + 0.9, 0.15, -0.2), 0.12, 0.12, 0.01)
    if burnt:
        rubble(k, [(x, z, 4) for x, z in ((-2.6, 1.2), (2.7, 0.3), (2.0, -2.0), (-1.6, -2.0), (0.0, 2.0), (-2.5, -0.8), (2.6, 1.6))], ['r:char', 'r:char', 'r:brick', 'r:clay'])
    k.finalize(wobble=0.05)
    return k, [('smoke', (cx, WH + rise + (1.5 if not burnt else 0.0) if not burnt else 4.4, cz))]


# ---------------------------------------------------------------- small village pieces
def banya():
    WX, WZ, H = 3.6, 3.2, 2.0
    S = sides(WX, WZ)
    k = yk.Kit(seed=21)
    walls(k, S, H, {'FRONT': [(0.9, 0.0, 0.7, 1.4, 'door')], 'RIGHT': [(1.6, 0.9, 0.45, 0.45, 'window')]}, lambda x, y: 'r:log', cell=0.9, innerkey=lambda x, y: 'r:log')
    log_corners(k, WX, WZ, H)
    over = 0.4
    roof_slab(k, 1, -WX / 2 - over, WX / 2 + over, WZ, H, 1.3, over)
    roof_slab(k, -1, -WX / 2 - over, WX / 2 + over, WZ, H, 1.3, over)
    k.box('r:plank_dark', (WX + 0.9, 0.14, 0.3), (0, H + 1.24, 0), bevel=0.03)
    gable_ends(k, WX, WZ, H, 1.3)
    k.cyl('r:tin', 0.16, 1.6, (-0.9, H + 0.5, -0.8), seg=8)   # stovepipe
    k.box('r:plank', (1.2, 0.14, 0.9), (0.9, 0.0, WZ / 2 + 0.5), bevel=0.02)
    k.finalize(wobble=0.04)
    return k, [('smoke', (-0.9, H + 2.2, -0.8))]


def well():
    k = yk.Kit(seed=5)
    k.cyl('r:log', 0.78, 0.9, (0, 0, 0), seg=12, cap=False)
    k.cyl('r:log', 0.7, 0.9, (0, 0, 0), seg=12, cap=True)
    for sg in (-1, 1):
        k.beam('r:beam', (sg * 0.82, 0, 0), (sg * 0.82, 2.2, 0), 0.14, 0.14, 0.015)
    k.beam('r:beam', (-0.9, 1.6, 0), (0.9, 1.6, 0), 0.14, 0.14, 0.015)   # windlass
    k.cyl('r:log', 0.1, 1.8, (0, 1.6, 0), seg=8, axis='x')
    roof_slab(k, 1, -1.1, 1.1, 1.6, 2.15, 0.7, 0.2, 0.06)
    roof_slab(k, -1, -1.1, 1.1, 1.6, 2.15, 0.7, 0.2, 0.06)
    k.cyl('r:plank_dark', 0.18, 0.28, (0.55, 0.9, 0.3), seg=8, r2=0.14)   # bucket
    k.finalize(wobble=0.03)
    return k, []


def woodpile():
    k = yk.Kit(seed=7)
    for row in range(5):
        for i in range(9 - row // 2):
            k.cyl('r:log', 0.13, 1.6, (-1.0 + i * 0.27 + (row % 2) * 0.13, 0.14 + row * 0.24, 0), seg=8, axis='z')
    for sx in (-1.3, 1.3):
        k.beam('r:beam', (sx, 0, -0.9), (sx, 1.4, -0.9), 0.1, 0.1, 0.0)
        k.beam('r:beam', (sx, 0, 0.9), (sx, 1.4, 0.9), 0.1, 0.1, 0.0)
    k.finalize(wobble=0.03)
    return k, []


def logfence():
    k = yk.Kit(seed=9)
    L = 3.6
    for i in range(3):
        x = -L / 2 + (i + 0.5) * L / 3
        k.beam('r:beam', (x, 0, 0), (x + 0.02, 1.55, 0), 0.14, 0.14, 0.015)
    for y in (0.4, 0.8, 1.2):
        k.beam('r:log', (-L / 2, y, 0.02), (L / 2, y + 0.04, 0.02), 0.1, 0.1, 0.01)
    for i in range(8):
        k.box('r:plank', (0.16, 1.35 - 0.1 * (i % 2), 0.04), (-L / 2 + 0.25 + i * 0.44, 0.05, -0.05), bevel=0.008)
    k.finalize(wobble=0.03)
    return k, []


# ---------------------------------------------------------------- wooden church
def church():
    k = yk.Kit(seed=31)
    NX, NZ, NH = 6.6, 9.0, 4.6
    S = sides(NX, NZ)
    ops = {'FRONT': [(NX / 2, 0.0, 1.3, 2.6, 'door')], 'RIGHT': [(2.2, 1.4, 0.8, 1.9, 'window'), (4.5, 1.4, 0.8, 1.9, 'window'), (6.8, 1.4, 0.8, 1.9, 'window')],
           'LEFT': [(2.2, 1.4, 0.8, 1.9, 'window'), (4.5, 1.4, 0.8, 1.9, 'window'), (6.8, 1.4, 0.8, 1.9, 'window')], 'BACK': []}
    walls(k, S, NH, ops, lambda x, y: 'r:log', cell=0.9, innerkey=lambda x, y: 'r:plank', thick=0.35)
    log_corners(k, NX, NZ, NH, course=0.31, r=0.17)
    over = 0.6
    ry = 2.6
    roof_slab(k, 1, -NX / 2 - over, NX / 2 + over, NZ, NH, ry, over, 0.12, cell=1.2)
    roof_slab(k, -1, -NX / 2 - over, NX / 2 + over, NZ, NH, ry, over, 0.12, cell=1.2)
    # ridge runs along x, so the long nave faces front/back: turn the nave plan to run along z by pairing with a transept-free tower
    k.box('r:plank_dark', (NX + 1.5, 0.18, 0.4), (0, NH + ry - 0.08, 0), bevel=0.03)
    gable_ends(k, NX, NZ, NH, ry)
    # bell tower over the entrance: square log base, octagonal drum, onion dome, cross
    tz = NZ / 2 + 0.0
    TW = 3.2
    for yy in range(14):
        for sx in (-1, 1):
            k.cyl('r:log', 0.15, TW + 0.4, (0, NH + 0.12 + yy * 0.3 if yy < 0 else 0.0, 0), seg=6) if False else None
    k.box('r:log', (TW, 4.0, TW), (0, NH - 0.3, tz - 0.3), bevel=0.03, cell=0.9)
    k.box('r:plank_dark', (TW + 0.6, 0.18, TW + 0.6), (0, NH + 3.7, tz - 0.3), bevel=0.03)
    k.cyl('r:plank', 1.25, 1.6, (0, NH + 3.88, tz - 0.3), seg=8, r2=1.1)
    for a in range(8):
        k.box('r:frame_blue', (0.12, 0.9, 0.06), (math.sin(a * math.pi / 4) * 1.17, NH + 4.2, tz - 0.3 + math.cos(a * math.pi / 4) * 1.17), yaw=math.degrees(a * math.pi / 4), bevel=0.0)
    k.cyl('r:plank_dark', 1.45, 0.14, (0, NH + 5.5, tz - 0.3), seg=8)
    base = NH + 5.64
    prof = [(0.8, 1.0, 0.2), (1.0, 1.3, 0.35), (1.3, 1.35, 0.3), (1.35, 1.05, 0.3), (1.05, 0.55, 0.35), (0.55, 0.2, 0.3), (0.2, 0.06, 0.3)]
    y = base
    for r0, r1, h in prof:
        k.cyl('r:tin', r0, h, (0, y, tz - 0.3), seg=12, r2=r1)
        y += h
    k.beam('r:iron' if False else 'm:steel', (0, y - 0.1, tz - 0.3), (0, y + 1.1, tz - 0.3), 0.07, 0.07, 0.0)
    k.beam('m:steel', (-0.32, y + 0.7, tz - 0.3), (0.32, y + 0.7, tz - 0.3), 0.06, 0.06, 0.0)
    # apse with a small onion on the back
    k.box('r:log', (3.0, 3.2, 2.4), (0, 0.0, -NZ / 2 - 1.0), bevel=0.03, cell=0.9)
    k.box('r:plank_dark', (3.4, 0.16, 2.8), (0, 3.2, -NZ / 2 - 1.0), bevel=0.03, taper=0.5)
    k.cyl('r:tin', 0.5, 0.5, (0, 3.5, -NZ / 2 - 1.0), seg=10, r2=0.7)
    k.cyl('r:tin', 0.7, 0.35, (0, 4.0, -NZ / 2 - 1.0), seg=10, r2=0.1)
    k.beam('m:steel', (0, 4.3, -NZ / 2 - 1.0), (0, 5.0, -NZ / 2 - 1.0), 0.05, 0.05, 0.0)
    k.box('r:clay', (NX + 0.4, 0.5, NZ + 0.4), (0, 0.0, 0), bevel=0.05)   # stone plinth
    k.finalize(wobble=0.04)
    return k, []


# ---------------------------------------------------------------- brick buildings
BRICK = {
    'A': dict(W=14.0, D=9.0, floors=2, bays=4, roof='hip'),
    'B': dict(W=11.0, D=8.0, floors=3, bays=3, roof='gable'),
}


def brick(variant, state):
    P = BRICK[variant]
    W, D, FL = P['W'], P['D'], P['floors']
    FH = 3.4
    H = FL * FH
    S = sides(W, D)
    hx, hz = W / 2, D / 2
    k = yk.Kit(seed={'intact': 11, 'damaged': 13, 'shell': 17}[state] + (50 if variant == 'B' else 0))
    shell, damaged = state == 'shell', state == 'damaged'
    ops = {}
    bw = W / P['bays']
    for nm, L, nb in (('FRONT', W, P['bays']), ('BACK', W, P['bays']), ('RIGHT', D, 2), ('LEFT', D, 2)):
        lst = []
        step = L / nb
        for f in range(FL):
            for b in range(nb):
                c = step * (b + 0.5)
                if nm == 'FRONT' and f == 0 and b == nb // 2:
                    lst.append((c, 0.0, 1.5, 2.6, 'door'))
                else:
                    lst.append((c, f * FH + 1.0, 1.0, 1.6, 'window'))
        ops[nm] = lst
    tops = {}
    if shell:
        tops = {'FRONT': ragged(2, H * 0.45, H * 0.95, W, 9), 'RIGHT': ragged(3, H * 0.3, H * 0.8, D), 'BACK': ragged(4, H * 0.35, H * 0.9, W, 9), 'LEFT': ragged(5, H * 0.25, H * 0.85, D)}
    elif damaged:
        tops = {'RIGHT': lambda x: H * (0.55 + 0.45 * min(1.0, abs(x - D * 0.45) / 2.6)) if abs(x - D * 0.45) < 2.6 else H,
                'FRONT': lambda x: H * (0.6 + 0.4 * min(1.0, abs(x - W * 0.82) / 2.4)) if abs(x - W * 0.82) < 2.4 else H}
    walls(k, S, H, ops, lambda x, y: ('t:brick' if y < FH * 0.0 + 0.1 or True else 't:plaster'), tops=tops, innerkey=lambda x, y: 't:plaster', cell=1.2, cap=0.3 if (shell or damaged) else 0.0, capkey='t:brick', frame=True, thick=0.45)
    # cornice and plinth, white window trim comes from walls()
    for nm, s in S.items():
        if not shell:
            k.box('r:frame_white', (s.L + 0.3, 0.3, 0.3), s.W(s.L / 2, H - 0.3, 0.12), yaw=s.yaw, bevel=0.03)
        k.box('t:stucco_grey' if False else 'm:concrete', (s.L + 0.2, 0.7, 0.2), s.W(s.L / 2, 0.0, 0.08), yaw=s.yaw, bevel=0.03)
        for f in range(1, FL):
            k.box('r:frame_white', (s.L + 0.1, 0.18, 0.12), s.W(s.L / 2, f * FH - 0.1, 0.05), yaw=s.yaw, bevel=0.02)
    for f in range(FL):
        k.box('r:plank_dark', (W - 0.9, 0.12, D - 0.9), (0, f * FH + 0.02, 0), bevel=0.0, cell=2.0)
    rise = 2.6 if P['roof'] == 'hip' else 3.4
    if not shell:
        over = 0.5
        if damaged:
            roof_slab(k, 1, -hx - over, hx + over, D, H, rise, over, 0.12, 'r:tin', 'r:plank', 1.2)
            roof_slab(k, -1, -hx - over, -hx * 0.1, D, H, rise, over, 0.12, 'r:tin', 'r:plank', 1.2)
            rafters(k, W, D, H, rise, over, -hx * 0.1, hx + over, 0.9, True)
            k.soot_pts += [(hx * 0.5, H + 0.5, -1.0, 2.5, 0.8)]
        else:
            roof_slab(k, 1, -hx - over, hx + over, D, H, rise, over, 0.12, 'r:tin', 'r:plank', 1.2)
            roof_slab(k, -1, -hx - over, hx + over, D, H, rise, over, 0.12, 'r:tin', 'r:plank', 1.2)
        gable_ends(k, W, D, H, rise, 't:brick')
        k.box('r:tin', (W + 1.2, 0.18, 0.4), (0, H + rise - 0.08, 0), bevel=0.03)
        chimney(k, hx * 0.5, -1.0, H + 1.0, H + rise + 2.0)
        chimney(k, -hx * 0.4, 0.8, H + 1.0, H + rise + 1.6)
    else:
        for i in range(4):
            k.beam('r:char', (k.r(-hx, hx), H * 0.5, k.r(-hz, hz)), (k.r(-hx, hx), H * 0.5 + k.r(0.4, 1.4), k.r(-hz, hz)), 0.18, 0.2, 0.0)
        chimney(k, hx * 0.5, -1.0, H * 0.7, H + 1.8)
        k.soot_pts += [(0, H * 0.7, 0, 5.0, 0.8)]
    # rubble at the breaches
    if damaged or shell:
        rubble(k, [(D * 0.45 - hz + 0.0 + hx, 0.0, 6), (hx * 0.64, hz + 0.9, 6), (-hx * 0.3, -hz - 0.9, 5)] if damaged else [(hx * 0.2, hz + 1.0, 8), (-hx * 0.5, hz + 0.9, 6), (0.0, 0.0, 8), (hx + 0.8, 0.0, 6), (-hx - 0.8, 0.0, 6)], ['t:brick', 'r:brick', 'r:plank', 'm:concrete'])
        decal(k, 'd:scorch', S['FRONT'], W * 0.5, 0.4, 5.0, 5.0)
    decal(k, 'd:stain', S['FRONT'], W * 0.2, 0.1, 2.0, 1.6)
    decal(k, 'd:crack', S['BACK'], W * 0.7, 0.8, 1.2, 3.0)
    k.finalize(wobble=0.05)
    return k, [('smoke', (hx * 0.5, H + rise + 2.0, -1.0))]


def factory(state):
    """Brick works hall 34 x 14, saw-tooth-free steep gable, tall chimney, loading dock, water tower stub."""
    W, D = 34.0, 14.0
    H = 6.2
    S = sides(W, D)
    hx, hz = W / 2, D / 2
    k = yk.Kit(seed=71 if state == 'intact' else 73)
    damaged = state == 'damaged'
    ops = {'FRONT': [(c, 1.6, 1.6, 3.6, 'window') for c in range(3, 34, 4) if c not in (15, 19)] + [(17, 0.0, 4.4, 4.2, 'gate')],
           'BACK': [(c, 1.6, 1.6, 3.6, 'window') for c in range(3, 34, 4)],
           'RIGHT': [(7, 1.6, 1.6, 3.6, 'window')], 'LEFT': [(7, 1.6, 1.6, 3.6, 'window')]}
    tops = {'FRONT': lambda x: H * (0.55 + 0.45 * min(1.0, abs(x - 26.0) / 3.5)) if abs(x - 26.0) < 3.5 else H} if damaged else {}
    walls(k, S, H, ops, lambda x, y: 't:brick', tops=tops, innerkey=lambda x, y: 't:plaster', cell=1.6, cap=0.3 if damaged else 0.0, capkey='t:brick', thick=0.5)
    for nm, s in S.items():   # pilasters every bay and a plinth
        for i in range(0, int(s.L // 4) + 1):
            k.box('t:brick', (0.5, H, 0.3), s.W(min(i * 4.0, s.L - 0.25), 0.0, 0.12), yaw=s.yaw, bevel=0.03, tile=1.6)
        k.box('m:concrete', (s.L + 0.2, 0.8, 0.22), s.W(s.L / 2, 0.0, 0.08), yaw=s.yaw, bevel=0.03)
    k.box('r:plank_dark', (W - 1.0, 0.12, D - 1.0), (0, 0.02, 0), bevel=0.0, cell=3.0)
    rise = 3.0
    over = 0.5
    if damaged:
        roof_slab(k, 1, -hx - over, hx + over, D, H, rise, over, 0.12, 'r:tin', 'm:steel', 1.5)
        roof_slab(k, -1, -hx - over, hx * 0.35, D, H, rise, over, 0.12, 'r:tin', 'm:steel', 1.5)
        rafters(k, W, D, H, rise, over, hx * 0.35, hx + over, 1.6, True)
        for i in range(6):
            k.beam('r:char', (k.r(4, hx), 2.0, k.r(-hz, hz)), (k.r(4, hx), 2.5, k.r(-hz, hz)), 0.22, 0.25, 0.0)
        k.soot_pts += [(hx * 0.6, H + 1.0, 0, 4.0, 0.8)]
    else:
        roof_slab(k, 1, -hx - over, hx + over, D, H, rise, over, 0.12, 'r:tin', 'm:steel', 1.5)
        roof_slab(k, -1, -hx - over, hx + over, D, H, rise, over, 0.12, 'r:tin', 'm:steel', 1.5)
    gable_ends(k, W, D, H, rise, 't:brick')
    k.box('m:steel', (W + 1.2, 0.2, 0.45), (0, H + rise - 0.1, 0), bevel=0.03)
    # roof monitor (ventilation lantern) in the middle of the ridge
    k.box('t:brick', (10.0, 1.2, 1.8), (-4.0, H + rise - 0.5, 0), bevel=0.03)
    k.box('r:tin', (10.6, 0.14, 2.4), (-4.0, H + rise + 0.7, 0), bevel=0.03, taper=0.6)
    # boiler house annex and the tall chimney
    k.box('t:brick', (8.0, 4.6, 6.0), (hx + 3.6, 0.0, -hz + 3.0), bevel=0.04, cell=1.6)
    k.box('r:tin', (8.6, 0.16, 6.6), (hx + 3.6, 4.6, -hz + 3.0), bevel=0.03, taper=0.8)
    cxz = (hx + 3.6, -hz + 3.0)
    k.cyl('t:brick', 1.2, 4.0, (cxz[0] + 0.0, 4.6, cxz[1]), seg=12, r2=1.1, tile=1.6)
    k.cyl('t:brick', 1.1, 22.0, (cxz[0], 8.6, cxz[1]), seg=12, r2=0.7, tile=1.6)
    k.cyl('m:concrete', 0.85, 0.35, (cxz[0], 30.5, cxz[1]), seg=12, r2=0.75)
    for yy in (12.0, 19.0, 26.0):
        k.cyl('m:steel', 0.9 - yy * 0.012, 0.12, (cxz[0], yy, cxz[1]), seg=12, cap=False)
    # loading dock with canopy on the front gate
    k.box('m:concrete', (8.0, 1.1, 2.6), (0, 0.0, hz + 1.3), bevel=0.04)
    k.box('r:tin', (8.4, 0.14, 3.0), (0, 4.9, hz + 1.5), bevel=0.03, taper=0.9)
    for sx in (-3.7, 3.7):
        k.beam('m:steel', (sx, 1.1, hz + 2.6), (sx, 4.9, hz + 2.6), 0.16, 0.16, 0.0)
    decal(k, 'd:soot', S['FRONT'], 26.0, 2.0, 5.0, 4.0)
    decal(k, 'd:stain', S['FRONT'], 6.0, 0.0, 3.0, 2.0)
    decal(k, 'd:crack', S['BACK'], 22.0, 0.5, 1.4, 4.0)
    if damaged:
        rubble(k, [(hx - 2.0, hz + 1.2, 12), (hx - 5.0, hz + 1.8, 8), (hx * 0.7, 0.0, 10)], ['t:brick', 'r:brick', 'm:steel', 'm:concrete'])
    k.finalize(wobble=0.05)
    return k, [('smoke', (cxz[0], 31.0, cxz[1]))]


# ---------------------------------------------------------------- military props
def log_bunker():
    """Dugout bunker: log walls and earth roof, embrasure facing +z, sandbag lip. 5.2 x 4.0."""
    k = yk.Kit(seed=41)
    WX, WZ, H = 5.2, 4.0, 1.9
    for sz in (-1, 1):
        for i in range(7):
            k.cyl('r:log', 0.17, WX, (0, 0.17 + i * 0.3, sz * (WZ / 2 - 0.17)), seg=8, axis='x')
    for sx in (-1, 1):
        for i in range(7):
            k.cyl('r:log', 0.17, WZ, (sx * (WX / 2 - 0.17), 0.17 + i * 0.3, 0), seg=8, axis='z')
    k.box('r:soil', (WX + 0.8, 0.7, WZ + 0.8), (0, H - 0.05, 0), bevel=0.2, taper=0.85, cell=1.5)
    for i in range(10):
        k.cyl('r:log', 0.15, WX + 0.5, (0, H - 0.1, -WZ / 2 + 0.3 + i * 0.4), seg=8, axis='x')
    k.box('r:char', (1.6, 0.34, 0.3), (0, 1.0, WZ / 2 - 0.25), bevel=0.0)
    for sx in (-1.5, -0.6, 0.6, 1.5):
        k.bag((sx, 0.2, WZ / 2 + 0.5), yaw=k.r(-8, 8)) if hasattr(k, 'bag') else None
    k.box('r:soil', (WX + 2.0, 0.35, 1.0), (0, 0.0, WZ / 2 + 0.7), bevel=0.15, taper=0.8)
    k.finalize(wobble=0.04)
    return k, []


def snow_trench():
    """Straight 4 m trench section: dug-out channel with log revetment and a spoil bank on the enemy side (+z)."""
    k = yk.Kit(seed=43)
    L = 4.0
    for sg in (-1, 1):
        for i in range(3):
            k.cyl('r:log', 0.1, L, (0, 0.12 + i * 0.2, sg * 0.5), seg=8, axis='x')
        for i in range(3):
            k.beam('r:beam', (-L / 2 + 0.3 + i * 1.7, 0, sg * 0.62), (-L / 2 + 0.3 + i * 1.7, 0.9, sg * 0.62), 0.1, 0.1, 0.0)
    k.box('r:soil', (L, 0.55, 1.5), (0, 0.0, 1.3), bevel=0.2, taper=0.7, cell=1.5)
    k.box('r:soil', (L, 0.4, 1.0), (0, 0.0, -1.2), bevel=0.2, taper=0.7, cell=1.5)
    k.box('r:plank_dark', (L - 0.2, 0.05, 0.8), (0, 0.0, 0), bevel=0.0)
    k.finalize(wobble=0.05)
    return k, []


def barbed_wire():
    """3 m section: two iron stakes with three coiled strands, gap in the middle."""
    k = yk.Kit(seed=45)
    for sx in (-1.5, 0.0, 1.5):
        k.beam('r:steel_rust' if False else 'm:steel', (sx, 0, 0), (sx + 0.03, 1.15, 0.05), 0.05, 0.05, 0.0)
        k.beam('m:steel', (sx, 0.3, 0), (sx + 0.4, 0.0, 0.5), 0.03, 0.03, 0.0)
    for y in (0.35, 0.7, 1.05):
        for sx in (-1.5, 0.0):
            for i in range(6):
                a = i / 6
                k.wire('m:steel', (sx + a * 1.5, y + 0.05 * math.sin(a * 12), 0.02 * math.sin(a * 9)), (sx + (a + 1 / 6) * 1.5, y + 0.05 * math.sin((a + 1 / 6) * 12), 0.02 * math.sin((a + 1 / 6) * 9)), 0.0, 0.015, 4)
    k.finalize(wobble=0.0)
    return k, []


def hedgehog():
    """Czech hedgehog: three crossed steel angle beams."""
    k = yk.Kit(seed=47)
    L = 1.5
    for ax in ((1, 0, 1), (1, 0, -1), (0, 1, 0)):
        a = (ax[0] * L / 2, 0.75 + ax[1] * L / 2 * 0.0 + (0 if ax[1] == 0 else 0), ax[2] * L / 2)
        if ax == (0, 1, 0):
            k.beam('m:steel', (0, 0.0, 0), (0, 1.5, 0), 0.12, 0.12, 0.01)
        else:
            k.beam('m:steel', (-ax[0] * L / 2, 0.0, -ax[2] * L / 2), (ax[0] * L / 2, 1.3, ax[2] * L / 2), 0.12, 0.12, 0.01)
    k.finalize(wobble=0.02)
    return k, []


PIECES = {
    'Banya': banya, 'Well': well, 'Woodpile': woodpile, 'LogFence': logfence, 'Church': church,
    'Factory_intact': lambda: factory('intact'), 'Factory_damaged': lambda: factory('damaged'),
    'LogBunker': log_bunker, 'SnowTrench': snow_trench, 'BarbedWire': barbed_wire, 'HedgehogM': hedgehog,
}
for v in 'AB':
    for st in ('intact', 'damaged', 'burnt'):
        PIECES[f'Izba{v}_{st}'] = (lambda v=v, st=st: izba(v, st))
    for st in ('intact', 'damaged', 'shell'):
        PIECES[f'Brick{v}_{st}'] = (lambda v=v, st=st: brick(v, st))
# ---------------------------------------------------------------- bridges and railway
def bridge(broken=False):
    """Timber trestle bridge, deck along z (14 m, 5 m wide), log rails, three pier bents. broken: the middle span has dropped into the river."""
    k = yk.Kit(seed=61 if not broken else 63)
    L, Wd = 14.0, 5.0
    for sg in (-1, 1):
        k.beam('r:beam', (sg * 1.7, 0.1, -L / 2), (sg * 1.7, 0.1, L / 2), 0.34, 0.4, 0.02) if not broken else None
    spans = [(-L / 2, -L / 2 + 4.6), (-L / 2 + 4.6, L / 2 - 4.6), (L / 2 - 4.6, L / 2)]
    for i, (z0, z1) in enumerate(spans):
        drop = broken and i == 1
        y = 0.55 if not drop else -1.6
        tilt = 0.0
        zc = (z0 + z1) / 2
        if drop:
            k.box('r:plank_dark', (Wd - 0.6, 0.2, (z1 - z0) - 0.4), (0.3, y, zc), yaw=6, bevel=0.02, cell=1.2, tilt=0.0)
            continue
        for sg in (-1, 1):
            k.beam('r:beam', (sg * 1.7, y - 0.25, z0), (sg * 1.7, y - 0.25, z1), 0.34, 0.4, 0.02)
        k.box('r:plank', (Wd, 0.14, (z1 - z0)), (0, y, zc), bevel=0.01, cell=1.0)
        for sg in (-1, 1):
            k.beam('r:log', (sg * (Wd / 2 - 0.1), y + 0.9, z0), (sg * (Wd / 2 - 0.1), y + 0.9, z1), 0.16, 0.16, 0.01)
            k.beam('r:log', (sg * (Wd / 2 - 0.1), y + 0.5, z0), (sg * (Wd / 2 - 0.1), y + 0.5, z1), 0.14, 0.14, 0.01)
            for zz in (z0 + 0.1, zc, z1 - 0.1):
                k.beam('r:beam', (sg * (Wd / 2 - 0.1), y, zz), (sg * (Wd / 2 - 0.1), y + 1.05, zz), 0.14, 0.14, 0.01)
    for z in (-L / 2 + 4.6, L / 2 - 4.6):   # trestle bents down into the river bed
        for sg in (-1, 1):
            k.beam('r:beam', (sg * 1.8, -2.8, z - 0.3), (sg * 1.7, 0.4, z), 0.34, 0.34, 0.02)
            k.beam('r:beam', (sg * 1.8, -2.8, z + 0.3), (sg * 1.7, 0.4, z), 0.34, 0.34, 0.02)
        k.beam('r:beam', (-1.8, -0.4, z), (1.8, -0.4, z), 0.2, 0.2, 0.0)
    for z in (-L / 2 - 0.3, L / 2 + 0.3):
        k.box('r:soil', (Wd + 1.0, 0.7, 1.4), (0, -0.05, z), bevel=0.12, taper=0.9)
    if broken:
        k.beam('r:char', (-2.0, 0.6, -2.0), (1.0, -1.6, 0.8), 0.2, 0.2, 0.0)
        k.beam('r:char', (1.6, 0.6, 2.2), (-0.6, -1.3, 0.2), 0.2, 0.2, 0.0)
    k.finalize(wobble=0.03)
    return k, []


def rail(crossing=False):
    """6 m of single track along x: sleepers, two rails, ballast bed. crossing: planked level crossing with warning posts."""
    k = yk.Kit(seed=65)
    L = 6.0
    k.box('r:soil', (L, 0.32, 3.6), (0, 0.0, 0), bevel=0.14, taper=0.85, cell=2.0)
    for i in range(12):
        k.box('r:beam', (0.24, 0.14, 2.5), (-L / 2 + 0.25 + i * 0.5, 0.3, 0), bevel=0.015)
    for sg in (-1, 1):
        k.beam('m:steel', (-L / 2, 0.5, sg * 0.72), (L / 2, 0.5, sg * 0.72), 0.09, 0.16, 0.012)
    if crossing:
        for sg in (-1, 1):
            k.box('r:plank', (L, 0.12, 0.8), (0, 0.44, sg * 1.05), bevel=0.01, cell=1.0)
            k.box('r:plank', (L, 0.12, 0.8), (0, 0.44, sg * 0.0), bevel=0.01, cell=1.0) if False else None
        k.box('r:plank', (L, 0.1, 1.2), (0, 0.44, 0), bevel=0.01, cell=1.0)
        for sx in (-1.8, 1.8):
            for sg in (-1, 1):
                k.beam('r:beam', (sx, 0.3, sg * 2.4), (sx, 1.9, sg * 2.4), 0.12, 0.12, 0.01)
                k.beam('r:band_blue' if False else 'r:frame_white', (sx - 0.5 * sg, 1.5, sg * 2.4), (sx + 0.5 * sg, 1.85, sg * 2.4), 0.1, 0.1, 0.0)
    k.finalize(wobble=0.02)
    return k, []


PIECES.update({'Bridge': lambda: bridge(False), 'BridgeBroken': lambda: bridge(True), 'Rail': lambda: rail(False), 'RailCross': lambda: rail(True)})

LODS = {'Izba': (0.4, 0.15), 'Brick': (0.4, 0.15), 'Factory': (0.4, 0.15), 'Church': (0.4, 0.15)}


def main():
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    names = [a for a in argv if not a.startswith('--')] or list(PIECES)
    shots = os.path.join(os.path.dirname(__file__), '..', '..', '..', 'Screenshots', 'Buildings')
    os.makedirs(shots, exist_ok=True)
    for nm in names:
        k, empties = PIECES[nm]()
        lods = next((v for p, v in LODS.items() if nm.startswith(p)), ())
        out = 'Moscow' + nm.replace('_', '')
        k.export(out, folder='Buildings', extra_empties=empties, lods=lods)
        print('PIECE', nm, 'tris', k.stats())
        if '--preview' in argv:
            yk.preview(os.path.join(shots, out), target=(0, 2.0, 0), views=('rts', 'closeB'), dist=40.0 if nm.startswith(('Factory', 'Church')) else 24.0)


if __name__ == '__main__':
    main()
