"""Player-building framework (Step 3): shared helpers for every faction building built from the kit.
Every model is front = +z (door / bay / flag toward +z), centred on the footprint, and is exported with these node groups:
  Stage1 (site), Stage2 (frame), Final (complete)   alternatives, driven by construction progress
  Damaged                                           overlay on Final below 50 % health (scorch, holes, rubble)
  Ruin                                              replaces everything when destroyed (rigid-body-dropped rubble)
  Flag, Antenna, Door                               always-present nodes the game animates (cloth wave, sway, door lift)
Empties: smoke (chimney), spawn (unit exit), flagTop, fire (damage fire anchor).
"""
import math
import os
import random
import sys

sys.path.append(os.path.join(os.path.dirname(__file__), '..'))
sys.path.append(os.path.dirname(__file__))
import bpy  # noqa: E402
from mathutils import Vector  # noqa: E402
import lib  # noqa: E402
import yf_kit as yk  # noqa: E402
from yf_kit import Side  # noqa: E402
import ruin_mazanka as rm  # noqa: E402  (rigid-body drop helpers)
import hq_german_field as hq  # noqa: E402  (tent, mast, car, sandbag runs)

SHOTS = os.environ.get('YF_SHOTS', os.path.join(os.path.dirname(__file__), '..', '..', '..', 'Screenshots', 'Buildings', 'Player'))


def hsh(x, y, k=0):
    return ((int(x * 13.7) * 73856093) ^ (int(y * 17.3) * 19349663) ^ (k * 83492791)) % 1000 / 1000.0


# ------------------------------------------------------------------ plan helpers
def sides_of(cx, cz, w, d):
    hx, hz = w / 2, d / 2
    return {
        'FRONT': Side((cx - hx, cz + hz), (cx + hx, cz + hz), (0, 1)),
        'RIGHT': Side((cx + hx, cz + hz), (cx + hx, cz - hz), (1, 0)),
        'BACK': Side((cx + hx, cz - hz), (cx - hx, cz - hz), (0, -1)),
        'LEFT': Side((cx - hx, cz - hz), (cx - hx, cz + hz), (-1, 0)),
    }


def inner_of(s, t):
    return Side((s.a[0] - s.out[0] * t, s.a[1] - s.out[1] * t), (s.b[0] - s.out[0] * t, s.b[1] - s.out[1] * t), (-s.out[0], -s.out[1]))


def trim_quad(k, key, s, a0, a1, y0, y1, d=0.012, team=0):
    k.quad(key, s.W(a0, y0, d), s.W(a1, y0, d), s.W(a1, y1, d), s.W(a0, y1, d), up_hint=(s.out[0], 0, s.out[1]), team=team)


def band(k, s, a0, a1, y, h, key='team', d=0.03, team=1):
    """A painted/stuck-on stripe across a wall: a thin box so it reads as a board, with team colour for key 'team'."""
    k.box(key, (a1 - a0, h, 0.06), s.W((a0 + a1) / 2, y, d), yaw=s.yaw, bevel=0.0, team=team if key == 'team' else 0)


# ------------------------------------------------------------------ openings and walls
def frame_opening(k, s, c, y0, w, h, kind, st):
    fk = st.get('frame', 'r:frame_white')
    fw = 0.1
    if kind == 'window':
        g0, g1 = s.W(c - w / 2, y0, -0.2), s.W(c + w / 2, y0, -0.2)
        k.quad('r:glass', g0, g1, (g1[0], y0 + h, g1[2]), (g0[0], y0 + h, g0[2]), up_hint=(s.out[0], 0, s.out[1]))
        k.box(fk, (0.035, h, 0.035), s.W(c, y0, -0.18), yaw=s.yaw, bevel=0.0)
        k.box(fk, (w, 0.035, 0.035), s.W(c, y0 + h * 0.55, -0.18), yaw=s.yaw, bevel=0.0)
        k.box(fk, (w + 2 * fw, fw, 0.09), s.W(c, y0 + h, 0.0), yaw=s.yaw, bevel=0.01)
        for sg in (-1, 1):
            k.box(fk, (fw, h, 0.09), s.W(c + sg * (w / 2 + fw / 2), y0, 0.0), yaw=s.yaw, bevel=0.01)
        k.box(fk, (w + 0.28, 0.07, 0.16), s.W(c, y0 - 0.07, 0.04), yaw=s.yaw, bevel=0.01)
        sh = st.get('shutter')
        if sh:
            for sg in (-1, 1):
                k.box(sh, (0.4, h + 0.02, 0.04), s.W(c + sg * (w / 2 + fw + 0.22), y0 - 0.01, 0.05), yaw=s.yaw, bevel=0.01)
    elif kind == 'door':
        k.box(st.get('leaf', 'r:plank_dark'), (w - 0.02, h - 0.02, 0.07), s.W(c, y0 + 0.01, -0.1), yaw=s.yaw, bevel=0.01)
        k.box(fk, (w + 0.28, 0.14, 0.11), s.W(c, y0 + h, 0.0), yaw=s.yaw, bevel=0.01)
        for sg in (-1, 1):
            k.box(fk, (0.14, h, 0.11), s.W(c + sg * (w / 2 + 0.07), y0, 0.0), yaw=s.yaw, bevel=0.01)
        k.box('r:plank', (w + 0.5, 0.12, 0.5), s.W(c, 0.0, 0.28), yaw=s.yaw, bevel=0.02)   # step
    elif kind == 'bay':      # big vehicle opening: heavy posts and a lintel, no leaf (the Door node covers it)
        bk = st.get('bayframe', 'm:steel')
        for sg in (-1, 1):
            k.box(bk, (0.36, h + 0.3, 0.3), s.W(c + sg * (w / 2 + 0.18), 0.0, 0.05), yaw=s.yaw, bevel=0.02)
        k.box(bk, (w + 0.9, 0.42, 0.34), s.W(c, y0 + h, 0.06), yaw=s.yaw, bevel=0.02)
    elif kind == 'slit':
        k.box('m:tarred', (w + 0.1, h + 0.1, 0.05), s.W(c, y0 - 0.05, -0.15), yaw=s.yaw, bevel=0.0)


def hall(k, cx, cz, w, d, wh, wall_fn, ops, st, cell=0.6, yticks=(0.45,), tops=None, inner_key='r:plank_dark', floor_key='r:plank_dark', thick=0.3, sides_on='FRBL'):
    """Rectangular walls with openings. ops: side -> [(along, y0, w, h, kind)]. Returns the side dict."""
    S = sides_of(cx, cz, w, d)
    tops = tops or {}
    for name, s in S.items():
        if name[0] not in sides_on:
            continue
        o = ops.get(name, [])
        o4 = [(c, y0, ww, hh) for c, y0, ww, hh, kd in o]
        k.wall(wall_fn, s.a, s.b, wh, s.out, cell=cell, openings=o4, top_fn=tops.get(name), yticks=yticks)
        i = inner_of(s, thick)
        k.wall(lambda x, y: inner_key, i.a, i.b, wh, i.out, cell=1.6, openings=o4, top_fn=tops.get(name))
        for (c, y0, ww, hh, kd) in o:
            k.reveal(inner_key, s.a, (s.u[0], s.u[1], s.L), (c, y0, ww, hh), thick, s.out)
            frame_opening(k, s, c, y0, ww, hh, kd, st)
    k.box(floor_key, (w - 2 * thick, 0.05, d - 2 * thick), (cx, 0.02, cz), bevel=0.0, cell=2.0)
    return S


def eave_band(k, S, wh, key='team', h=0.4, team=1):
    """Team colour at the eaves: a canvas valance hung under the front eave (folds, sagging hem), not a band round the whole building."""
    s = S['FRONT']
    n = 2 if s.L > 9 else 1
    for i in range(n):
        c = s.L * (0.5 if n == 1 else (0.3 if i == 0 else 0.7))
        k.fabric((min(2.4, s.L * 0.38), h * 1.5, 0.05), s.W(c, wh - h * 1.5 - 0.05, 0.05), s.yaw)


# ------------------------------------------------------------------ props
def flagpole(k, x, z, h):
    k.cyl('m:steel', 0.08, h, (x, 0, z), seg=8, r2=0.045)
    k.cyl('m:paint_olive', 0.22, 0.3, (x, 0.0, z), seg=8)
    k.blob('m:concrete', (x, 0.0, z), (0.65, 0.2, 0.65), seg=7, rings=3, jitter=0.1)
    k.cyl('m:steel', 0.1, 0.12, (x, h, z), seg=6)


class Flags:
    def __init__(self):
        self.list = []

    def add(self, k, x, z, h, w=3.0, hh=1.9):
        """pole is part of the caller's geometry; the cloth goes into the Flag group."""
        with k.group('Flag'):
            k.cloth('team', (x + 0.05, h - 0.1, z), (w, 0, 0), (0, -hh, 0), 12, 5, wave=0.14, phase=len(self.list) * 1.3, up_hint=(0, 0, 1))
            k.box('m:steel', (0.05, hh + 0.1, 0.05), (x + 0.05, h - hh - 0.1, z), bevel=0.0)
        self.list.append((x, z, w))

    def weights(self, k):
        lst = self.list

        def fn(co):
            gx, gz = co.x, -co.y
            best = None
            for (x, z, w) in lst:
                dz = abs(gz - z)
                if best is None or dz < best[0]:
                    best = (dz, x, w)
            if best is None:
                return 0.0
            return min(max((gx - best[1] - 0.05) / best[2], 0.0), 1.0)
        k.cloth_weights['Flag'] = fn


def pennant(k, x, y, z, length=1.2, hh=0.6, sg=1):
    k.cloth('team', (x, y, z), (sg * length, -0.1, 0.0), (0, -hh, 0), 5, 2, wave=0.05, up_hint=(0, 0, 1))


def crate_stack(k, x, z, n=3, yaw=0, s=0.9, key='m:crates'):
    for i in range(n):
        for j in range(2 if i == 0 and n > 2 else 1):
            k.box(key, (s, s * 0.8, s * 1.25), (x + j * (s + 0.05) + k.r(-0.03, 0.03), 0 if i == 0 else s * 0.8 * (i), z + k.r(-0.03, 0.03)), yaw=yaw + k.r(-6, 6), bevel=0.025, cell=0.7, tile=4.0)


def drums(k, x, z, rows=2, cols=3, key='m:paint_olive'):
    for r in range(rows):
        for c in range(cols):
            px, pz = x + c * 0.66, z + r * 0.66
            k.cyl(key, 0.3, 0.88, (px, 0, pz), seg=10)
            for yy in (0.2, 0.62):
                k.cyl('m:steel', 0.315, 0.05, (px, yy, pz), seg=10)


def sacks(k, x, z, rows=3, cols=4, yaw=0):
    """A heap of burlap sandbags: `rows` x `cols` footprint, two layers, built from real bags."""
    for r in range(rows):
        for c in range(cols):
            for h in range(2):
                p = k._xf(yaw, (x, 0, z), [(c * 0.64 + (0.32 if h else 0), 0, r * 0.4)])[0]
                k.bag((p[0], h * 0.17, p[2]), yaw + k.r(-9, 9) + (90 if (r + h) % 3 == 2 else 0), (0.62, 0.34, 0.19), k.rng.randrange(4), 5, k.r(-3, 3), k.rng.choice(k.SANDBAG_KEYS))


def stovepipe(k, x, z, y0, y1, key='m:steel', r=0.1):
    k.cyl(key, r, y1 - y0, (x, y0, z), seg=8)
    k.cyl(key, r * 1.5, 0.14, (x, y1 - 0.05, z), seg=8)


def camo_net(k, p0, p1, h0, h1, sag=0.25, n=6):
    """A net draped between two heights as a slightly sagging cloth quad strip."""
    (x0, z0), (x1, z1) = p0, p1
    k.quad('m:camo', (x0, h0, z0), (x1, h0, z0), (x1, h1, z1), (x0, h1, z1), up_hint=(0, 1, 0), cell=1.0)
    k.quad('m:camo', (x0, h0 - 0.05, z0), (x1, h0 - 0.05, z0), (x1, h1 - 0.05, z1), (x0, h1 - 0.05, z1), up_hint=(0, -1, 0), cell=1.0)


def barbed_wire(k, p0, p1, h=0.9, posts=2.5):
    L = math.hypot(p1[0] - p0[0], p1[1] - p0[1])
    n = max(1, round(L / posts))
    for i in range(n + 1):
        t = i / n
        x, z = p0[0] + (p1[0] - p0[0]) * t, p0[1] + (p1[1] - p0[1]) * t
        k.beam('r:beam', (x, 0, z), (x, h + 0.2, z), 0.06, 0.06, 0.0)
    for yy in (0.35, 0.65, 0.95):
        k.wire('m:tarred', (p0[0], yy, p0[1]), (p1[0], yy, p1[1]), sag=0.04, r=0.008, n=max(4, n * 2))


# ------------------------------------------------------------------ generic construction stages
def site(k, cx, cz, w, d, style='timber'):
    """Stage 1: cleared plot, footing strips, stakes and string lines, a heap of materials."""
    k.box('r:soil', (w + 1.4, 0.05, d + 1.4), (cx, 0.0, cz), bevel=0.0, cell=2.0)
    hx, hz = w / 2, d / 2
    for (a, b, sx, sz) in ((w, 0.45, 0, 1), (w, 0.45, 0, -1), (0.45, d, 1, 0), (0.45, d, -1, 0)):
        k.box('m:concrete', (a, 0.22, b), (cx + sx * hx, 0.0, cz + sz * hz), bevel=0.04, cell=1.5)
    for sx in (-1, 1):
        for sz in (-1, 1):
            px, pz = cx + sx * (hx + 0.9), cz + sz * (hz + 0.9)
            k.beam('r:beam', (px, 0, pz), (px, 0.9, pz), 0.06, 0.06, 0.0)
    for zz in (hz + 0.9, -hz - 0.9):
        k.beam('m:tarred', (cx - hx - 0.9, 0.7, cz + zz), (cx + hx + 0.9, 0.7, cz + zz), 0.015, 0.015, 0.0)
    # materials stacked beside the plot
    for i in range(6):
        k.box('r:plank' if style == 'timber' else 'r:log', (3.0, 0.11, 0.38), (cx - hx + 1.8, i * 0.12, cz + hz + 1.6), yaw=3 + i, bevel=0.01)
    k.sandbag_stack((cx + hx - 1.2, cz + hz + 1.5), (2, 3), yaw=4)
    crate_stack(k, cx + hx + 0.2, cz + hz + 1.7, 3, 10, 0.8)


def frame(k, cx, cz, w, d, wh, rise, style='timber', front_done=True):
    """Stage 2: timber frame of the walls, front wall half-sheathed, the roof trusses, scaffold along the front."""
    S = sides_of(cx, cz, w, d)
    k.box('m:concrete', (w + 0.4, 0.2, d + 0.4), (cx, 0.0, cz), bevel=0.03, cell=2.0)
    for name, s in S.items():
        n = max(2, round(s.L / 1.6))
        for i in range(n + 1):
            k.beam('r:beam', s.W(s.L * i / n, 0.2, 0), s.W(s.L * i / n, wh, 0), 0.15, 0.15, 0.012)
        k.beam('r:beam', s.W(0, wh, 0), s.W(s.L, wh, 0), 0.17, 0.15, 0.012)
        k.beam('r:beam', s.W(0, 0.2, 0), s.W(s.L, 0.2, 0), 0.15, 0.12, 0.012)
        k.beam('r:beam', s.W(0, wh * 0.5, 0), s.W(s.L, wh * 0.5, 0), 0.1, 0.1, 0.01)
        if name in ('FRONT', 'RIGHT'):   # lower half already sheathed
            sheath = 'r:plank' if style == 'timber' else 'r:log'
            k.wall(lambda x, y: sheath, s.a, s.b, wh * 0.55, s.out, cell=0.8, thick=0.0)
    for i in range(6):
        x = cx - w / 2 + w * i / 5
        k.beam('r:beam', (x, wh, cz - d / 2), (x, wh + rise, cz), 0.12, 0.12, 0.01)
        k.beam('r:beam', (x, wh, cz + d / 2), (x, wh + rise, cz), 0.12, 0.12, 0.01)
        k.beam('r:beam', (x, wh, cz - d / 2), (x, wh, cz + d / 2), 0.12, 0.12, 0.01)
    k.beam('r:beam', (cx - w / 2, wh + rise, cz), (cx + w / 2, wh + rise, cz), 0.15, 0.15, 0.01)
    for fz in (-0.5, 0.5):
        for fx in (0.0, 1.0):
            pass
    s = S['FRONT']
    for i in range(int(s.L // 2.4) + 1):
        x = 0.3 + i * 2.4
        k.beam('r:beam', s.W(x, 0, 0.9), s.W(x, wh + 1.3, 0.9), 0.09, 0.09, 0.0)
        for yy in (1.5, 2.9):
            k.beam('r:beam', s.W(x, yy, 0.0), s.W(x, yy, 0.9), 0.07, 0.07, 0.0)
    for yy in (1.5, 2.9):
        k.beam('r:beam', s.W(0.3, yy, 0.9), s.W(s.L - 0.3, yy, 0.9), 0.08, 0.08, 0.0)
        k.box('r:plank', (s.L - 0.8, 0.05, 0.85), s.W(s.L / 2, yy, 0.45), yaw=s.yaw, bevel=0.01, cell=1.3)
    k.beam('r:beam', s.W(0.3, 0, 0.9), s.W(s.L * 0.5, 2.9, 0.9), 0.06, 0.06, 0.0)


# ------------------------------------------------------------------ damage and destruction
def damaged(k, cx, cz, w, d, wh, roof_h, S, rng, rubble_key='r:plank'):
    """Overlay: soot above every wall, scorched roof patches with a hole and splintered rafters, rubble spilt at one corner."""
    def dec(key, s, a, y, ww, hh):
        trim_quad(k, key, s, a - ww / 2, a + ww / 2, y, y + hh, 0.03)
    for name, s in S.items():
        for i in range(3):
            dec('d:soot', s, rng.uniform(1.0, s.L - 1.0), rng.uniform(0.6, wh - 1.2), rng.uniform(1.6, 2.6), rng.uniform(1.4, 2.2))
        dec('d:scorch', s, rng.uniform(1.5, s.L - 1.5), 0.05, rng.uniform(2.0, 3.0), 1.4)
    # roof: a dark hole patch laid on the slope with broken rafters standing out of it, plus scorch quads
    sg = rng.choice((-1, 1))
    hx0 = cx + rng.uniform(-w * 0.25, w * 0.25)
    for (x0, zz, ww, dd) in ((hx0, cz + sg * d * 0.22, 2.4, 1.6), (hx0 + rng.uniform(-3, 3), cz + sg * d * 0.2, 3.4, 2.4)):
        z0, z1 = zz - dd / 2, zz + dd / 2
        pts = [(x0 - ww / 2, z0), (x0 + ww / 2, z0), (x0 + ww / 2, z1), (x0 - ww / 2, z1)]
        P = [(px, roof_h(px, pz) + 0.05, pz) for px, pz in pts]
        k.quad('d:scorch' if ww > 3 else 'm:tarred', *P, up_hint=(0, 1, sg))
        if ww < 3:
            for i in range(4):
                bx, bz = x0 + rng.uniform(-ww / 2, ww / 2), zz + rng.uniform(-dd / 2, dd / 2)
                k.beam('r:char', (bx, roof_h(bx, bz) - 0.1, bz), (bx + rng.uniform(-0.3, 0.3), roof_h(bx, bz) + rng.uniform(0.35, 0.8), bz + rng.uniform(-0.3, 0.3)), 0.1, 0.1, 0.0)
    k.soot_pts += [(hx0, wh + 1.2, cz + sg * d * 0.2, 3.2, 0.85)]
    # rubble and fallen charred timbers spilling at the front corner
    side = rng.choice(('FRONT', 'RIGHT', 'LEFT'))
    s = S[side]
    stat = [(cx - w / 2, cx + w / 2, 0.0, wh, cz - d / 2, cz + d / 2)]
    dr = rm.Dropper(rng, stat)
    mid = s.W(s.L * rng.uniform(0.3, 0.7), 0, 0)
    reg = rm.spill_region(rng, mid, (s.out[0], 0, s.out[1]), min(2.5, s.L * 0.3), 0.5, 1.5, 0.6, 2.0)
    for _ in range(7):
        dr.add('box', rubble_key, (rng.uniform(0.8, 1.6), 0.04, rng.uniform(0.15, 0.25)), reg, mass=500)
    for _ in range(2):
        dr.add('beam', 'r:char', (rng.uniform(1.6, 2.8), 0.12, 0.14), reg, mass=600)
    for _ in range(10):
        dr.add('box', rng.choice(['m:concrete', 'r:clay', 'm:sandbag']), rm.chunk_clay(rng), reg)
    for _ in range(3):
        dr.add('blob', 'r:char', (rng.uniform(0.6, 1.0), 0.2, rng.uniform(0.5, 0.8)), reg, mass=100)
    return rm.simulate(stat, dr.chunks, frames=150)


def ruin(k, cx, cz, w, d, wh, rng, wall_key='r:plank', keep=None, extra_pts=(), walls=True):
    """Destroyed: ragged low wall fragments around the footprint, charred beams and boards, ash, spilt rubble."""
    S = sides_of(cx, cz, w, d)
    tops = {}
    for name, s in S.items():
        pts, x = [], 0.0
        while x < s.L:
            pts.append((x, rng.choice([0.08, 0.1, 0.2, 0.35, 0.6, 0.9, 1.3]) if rng.random() < 0.8 else rng.uniform(0.1, 0.4)))
            x += rng.uniform(0.7, 1.6)
        pts.append((s.L, rng.choice([0.2, 0.7])))
        tops[name] = rm.profile(pts, rng.randint(1, 99), 0.08, 0.08)
    for name, s in (S.items() if walls else []):
        k.wall(lambda x, y: 'r:char' if (y > 0.3 or hsh(x, y, 3) < 0.5) else wall_key, s.a, s.b, wh, s.out, cell=0.4, top_fn=tops[name], cap=0.1, cap_key='r:char')
        i = inner_of(s, 0.3)
        k.wall(lambda x, y: 'r:char', i.a, i.b, wh, i.out, cell=1.2, top_fn=tops[name])
    k.box('r:soil', (w - 0.5, 0.05, d - 0.5), (cx, 0.02, cz), bevel=0.0, cell=2.0)
    k.quad('d:scorch', (cx - w / 2 - 0.5, 0.1, cz - d / 2 - 0.5), (cx + w / 2 + 0.5, 0.1, cz - d / 2 - 0.5), (cx + w / 2 + 0.5, 0.1, cz + d / 2 + 0.5), (cx - w / 2 - 0.5, 0.1, cz + d / 2 + 0.5), up_hint=(0, 1, 0), tile=1.0)
    k.soot_pts += [(cx, 0.5, cz, max(w, d) * 0.6, 0.6)]
    stat = _wall_statics(S, tops) if walls else []
    dr = rm.Dropper(rng, stat)

    def inside(ymin=0.4, ymax=2.0, m=0.5):
        return lambda: (rng.uniform(cx - w / 2 + m, cx + w / 2 - m), rng.uniform(ymin, ymax), rng.uniform(cz - d / 2 + m, cz + d / 2 - m))
    n = int(w * d / 6)
    for _ in range(n):
        dr.add('beam', 'r:char', (rng.uniform(1.6, 3.6), rng.uniform(0.1, 0.16), rng.uniform(0.12, 0.18)), inside(0.7, 2.4), mass=600)
    for _ in range(n):
        dr.add('box', 'r:char', (rng.uniform(0.8, 1.9), 0.035, rng.uniform(0.14, 0.22)), inside(0.5, 2.2), mass=600)
    for _ in range(n):
        dr.add('blob', 'r:char', (rng.uniform(0.6, 1.2), 0.16, rng.uniform(0.5, 0.9)), inside(0.4, 1.8), mass=100)
    for _ in range(int(n * 1.4)):
        dr.add('box', rng.choice(['r:clay', 'm:concrete', 'r:plank_dark', 'r:clay']), rm.chunk_clay(rng, rng.random() < 0.2), inside(0.4, 1.8))
    for name in rng.sample(list(S), 2):
        s = S[name]
        reg = rm.spill_region(rng, s.W(s.L * 0.5, 0, 0), (s.out[0], 0, s.out[1]), s.L * 0.4, 0.5, 1.4, 0.6, 1.8)
        for _ in range(5):
            dr.add('box', rng.choice(['r:clay', 'm:concrete']), rm.chunk_clay(rng), reg)
        dr.add('beam', 'r:char', (rng.uniform(1.4, 2.4), 0.11, 0.13), reg, mass=600)
    kept = rm.simulate(stat, dr.chunks, frames=170)
    return kept


def _wall_statics(S, tops, thick=0.3):
    out = []
    for name, s in S.items():
        top = tops[name]
        n = int(s.L / 0.5 + 0.999)
        for i in range(n):
            a, b = i * s.L / n, (i + 1) * s.L / n
            h = max(0.1, min(top(a), top(b), top((a + b) / 2)))
            pa, pb = s.W(a, 0, -thick), s.W(b, 0, 0)
            out.append((min(pa[0], pb[0]), max(pa[0], pb[0]), 0.0, h, min(pa[2], pb[2]), max(pa[2], pb[2])))
    return out


# ------------------------------------------------------------------ export + preview
def finish_and_export(k, name, flags, empties, preview=False, dist=48.0, close=1.6, staging=True):
    os.environ['YF_TEAM'] = 'd02a22' if name.startswith('Soviet') else '2f6fd6'   # preview-only team colours: strongly saturated so the marking reads
    flags.weights(k)
    k.finalize(wobble=0.03)
    rootdir = os.environ.get('YF_STAGING')
    objs = k.export(name, folder='Buildings' if not staging else '../../../Tools/Blender/staging', extra_empties=empties)
    os.makedirs(SHOTS, exist_ok=True)
    if preview:
        names = {o.name: o for o in objs}

        def show(*vis):
            for o in objs:
                o.hide_render = o.name not in vis
        out = os.path.join(SHOTS, name)
        show('Final', 'Flag', 'Antenna', 'Door')
        yk.person(0.0, 0.0) if False else None
        yk.preview(out, target=(0, 1.6, 0), views=('rtsF', 'closeB'), dist=dist, close=close)
        if os.environ.get('YF_DETAIL'):   # YF_DETAIL="x,y,z,close": an extra close-up from the front-left and rear-right
            dx, dy, dz, dc = [float(v) for v in os.environ['YF_DETAIL'].split(',')]
            yk.preview(out + '_detail', target=(dx, dy, dz), views=('closeB', 'closeA'), dist=dist, close=dc, samples=40)
        for tag, vis in (('s1', ('Stage1', 'Flag')), ('s2', ('Stage2', 'Flag')), ('dmg', ('Final', 'Damaged', 'Flag', 'Antenna', 'Door')), ('ruin', ('Ruin',))):
            if all(v in names or v in ('Flag', 'Antenna', 'Door') for v in vis):
                show(*vis)
                yk.preview(out + '_' + tag, target=(0, 1.2, 0), views=('closeB',), samples=24, size=(960, 540), close=close)
    return objs


def simple_damage(k, cx, cz, w, d, rng, soot_h=1.2):
    """Damage overlay for buildings without walls: scorch on the ground, a few charred timbers, scattered rubble."""
    for i in range(3):
        px, pz = cx + rng.uniform(-w * 0.3, w * 0.3), cz + rng.uniform(-d * 0.3, d * 0.3)
        sz = rng.uniform(2.6, 4.0)
        k.quad('d:scorch', (px - sz / 2, 0.07, pz - sz / 2), (px + sz / 2, 0.07, pz - sz / 2), (px + sz / 2, 0.07, pz + sz / 2), (px - sz / 2, 0.07, pz + sz / 2), up_hint=(0, 1, 0), tile=1.0)
    k.soot_pts += [(cx, soot_h, cz, max(w, d) * 0.5, 0.75)]
    dr = rm.Dropper(rng, [])
    reg = lambda: (cx + rng.uniform(-w * 0.45, w * 0.45), rng.uniform(0.5, 2.0), cz + rng.uniform(-d * 0.45, d * 0.45))
    for _ in range(6):
        dr.add('beam', 'r:char', (rng.uniform(1.4, 2.8), 0.12, 0.14), reg, mass=600)
    for _ in range(8):
        dr.add('box', 'r:char', (rng.uniform(0.7, 1.5), 0.035, rng.uniform(0.14, 0.22)), reg, mass=600)
    for _ in range(10):
        dr.add('box', rng.choice(['r:clay', 'm:concrete', 'm:sandbag']), rm.chunk_clay(rng), reg)
    return rm.simulate([], dr.chunks, frames=140)
