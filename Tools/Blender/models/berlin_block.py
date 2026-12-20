"""Berlin perimeter-block pieces: corner tenements (chamfered corner bay, corner bar, turret) and free-standing party-wall (firewall) modules.
Run: Blender -b --python Tools/Blender/models/berlin_block.py -- Corner_intact_g0 Corner_shell Fw_blank_5 Fw_scar_4 [--preview]
Corner origin = the point where the two street facade planes meet (the building stands in -x/-z, facades face +z and +x).
Firewall origin = centre of the slab on the ground; the exposed face is +x (rotate 180 for the other side)."""
import math
import os
import random
import sys

sys.path.append(os.path.dirname(__file__))
sys.path.append(os.path.join(os.path.dirname(__file__), '..'))
import bpy  # noqa: E402
from mathutils import Vector  # noqa: E402
import lib  # noqa: E402
import yf_kit as yk  # noqa: E402
from yf_kit import Side  # noqa: E402
import berlin_tenement as bt  # noqa: E402
from berlin_tenement import T, H0, HF, BAY, D, hsh, profile, Roof, dormer, chimney, window, balcony, shopfront, simulate, Dropper, rubble_set, rubble_geometry  # noqa: E402

SQ = math.sqrt(0.5)
CH = 2.8                      # chamfer leg
NB = 3                        # bays on each street wing
WA = NB * BAY + CH            # facade run along each street incl. the chamfer leg (12.4)
FLOORS = 5
HC = H0 + (FLOORS - 1) * HF
FY = [0.0] + [H0 + i * HF for i in range(FLOORS - 1)]


class Xf:
    """Point transform with a hint rotation (see Kit._commit): wing roofs built in local space are placed in the L."""
    def __init__(self, fn, hint=None):
        self.fn, self.hint = fn, hint

    def __call__(self, v):
        return self.fn(v)


WING_A = Xf(lambda v: (v[0] - WA / 2 - CH * 0 + (CH * 0), v[1], v[2] - D / 2))
# wing A local frame: centre of the rectangle x in [-WA, 0], z in [-D, 0]  -> shift (-WA/2, -D/2)
WING_A = Xf(lambda v: (v[0] - WA / 2, v[1], v[2] - D / 2))
# wing B local frame (ridge along z): local x -> world -z, local z -> world +x; rectangle x in [-D, 0], z in [-WA, 0]
WING_B = Xf(lambda v: (v[2] - D / 2, v[1], -WA / 2 - v[0]), hint=lambda h: Vector((-h.y, h.x, h.z)))


def sides():
    P = [(-WA, 0.0), (-CH, 0.0), (0.0, -CH), (0.0, -WA), (-D, -WA), (-D, -D), (-WA, -D)]
    return {
        'A': Side(P[0], P[1], (0, 1)), 'CH': Side(P[1], P[2], (SQ, SQ)), 'B': Side(P[2], P[3], (1, 0)),
        'E': Side(P[3], P[4], (0, -1)), 'C': Side(P[4], P[5], (-1, 0)), 'K': Side(P[5], P[6], (0, -1)), 'P': Side(P[6], P[0], (-1, 0)),
    }


def poly_boxes(S, tops, state):
    out = []
    for n, s in S.items():
        top = tops.get(n)
        m = max(1, int(s.L / 0.7))
        for i in range(m):
            a, b = s.L * i / m, s.L * (i + 1) / m
            hh = max(0.2, min(top(a), top(b), top((a + b) / 2))) if top else HC
            pts = [s.W(a, 0, 0), s.W(b, 0, 0), s.W(a, 0, -T), s.W(b, 0, -T)]
            out.append((min(p[0] for p in pts), max(p[0] for p in pts), 0, hh, min(p[2] for p in pts), max(p[2] for p in pts)))
    return out


def heap_rect(cx, cz, hx, hz, x, z, peak=4.3):
    r = ((abs(x - cx) / hx) ** 2.6 + (abs(z - cz) / hz) ** 2.6) ** (1 / 2.6)
    if r >= 1.0:
        return 0.0
    base = (1 - r) ** 0.75
    lump = 0.5 + 0.5 * math.sin(x * 0.9 + z * 0.4) * math.sin(z * 1.1 - x * 0.3) + 0.25 * math.sin(x * 2.3 + z * 1.7)
    return max(0.0, peak * base + 0.45 * lump * base)


def corner_heap(x, z):
    a = heap_rect(-WA / 2, -D / 2 + 0.8, WA / 2 + 0.6, D / 2 + 2.6, x, z)
    b = heap_rect(-D / 2 + 0.8, -WA / 2, D / 2 + 2.6, WA / 2 + 0.6, x, z)
    return max(a, b)


def build_corner(state, gf=0, seed=1):
    rng = random.Random(1000 + {'intact': 0, 'damaged': 10, 'shell': 20, 'collapsed': 30}[state] + gf)
    k = yk.Kit(seed=seed + 77 + {'intact': 0, 'damaged': 10, 'shell': 20, 'collapsed': 30}[state])
    S = sides()
    ruined = state != 'intact'
    stucco = 't:stucco_beige'

    # ---- openings per side
    OPS = {n: [] for n in S}
    for i in range(NB):
        for nm, rev in (('A', False), ('B', True)):
            c = BAY * (i + 0.5) if nm == 'A' else S['B'].L - BAY * (i + 0.5)       # A runs away from the party wall; B starts at the chamfer, so count from its far end
            if nm == 'B':
                c = S['B'].L - BAY * (i + 0.5)
            kind_gf = 'shop' if gf != 2 else 'shutter'
            if nm == 'A' and i == 0 and gf == 1:
                OPS[nm].append((c, 0.0, 2.6, 3.3, 'gate'))
            elif nm == 'B' and i == 0 and gf != 1:
                OPS[nm].append((c, 0.0, 1.7, 2.9, 'door'))
            else:
                OPS[nm].append((c, 0.55, BAY - 0.75, 2.9, kind_gf))
            for f in range(1, FLOORS):
                if f == 1 and i == 1 and gf != 2:
                    OPS[nm].append((c, FY[f] + 0.04, 1.3, 2.3, 'balcony'))
                else:
                    OPS[nm].append((c, FY[f] + 0.85, 1.25, 2.3 if f == 1 else 2.1, 'win'))
    # chamfer: corner bar entrance at the ground floor, wide windows above
    OPS['CH'].append((S['CH'].L / 2, 0.0, 2.0, 3.0, 'door'))
    for f in range(1, FLOORS):
        OPS['CH'].append((S['CH'].L / 2, FY[f] + 0.8, 1.7, 2.3 if f == 1 else 2.15, 'win'))
    for n in ('C', 'K'):
        L = S[n].L
        m = max(1, int(L / 3.2))
        for j in range(m):
            c = L * (j + 0.5) / m
            OPS[n].append((c, 0.9, 0.9, 1.4, 'win'))
            for f in range(1, FLOORS):
                OPS[n].append((c, FY[f] + 0.9, 1.1, 1.7, 'win'))

    # ---- damage profiles: tops per side (x along the Side)
    tops = {}
    roof_holes = []
    burnt = {}
    holes = []
    if state == 'damaged':
        # the B wing end (far from the corner) lost its roof and top floor, a shell hit in A's facade
        tops['B'] = lambda x: HC if x > 5.6 else max(FY[FLOORS - 2] + 0.2, HC - (5.6 - x) / 5.6 * 3.2 * 0.0 - (5.6 - x) * 0.55 * (hsh(round(x * 2.5), 4) * 0.4 + 0.8))
        tops = {n: v for n, v in tops.items() if v}
        holes += [('A', 4.2, FY[2] + 0.2, 1.9, 1.8), ('A', 4.9, FY[2] + 1.3, 1.1, 1.6), ('CH', S['CH'].L / 2 + 0.3, FY[3] + 0.4, 1.5, 1.6)]
        roof_holes = [(-WA * 0.12, 0.0, 3.6)]
        burnt = {(n, o[0], o[1]): rng.random() < 0.55 for n in ('A', 'CH', 'B') for o in OPS[n]}
    elif state == 'shell':
        tops['A'] = profile([(0, FY[FLOORS - 2] + 0.5), (2.5, HC - 0.6), (4.8, FY[3] + 0.8), (7.2, HC), (S['A'].L, FY[FLOORS - 2] - 0.8)], 31, 0.5)
        tops['CH'] = profile([(0, FY[FLOORS - 2] - 0.8), (S['CH'].L, FY[3] + 1.0)], 32, 0.5)
        tops['B'] = profile([(0, FY[3] + 1.0), (4.0, FY[2] + 1.4), (7.0, FY[3] - 0.2), (S['B'].L, FY[2] + 0.9)], 33, 0.5)
        tops['E'] = profile([(0, FY[2] + 1.0), (D * 0.5, FY[3] + 1.6), (D, FY[2] + 0.2)], 34, 0.5)
        tops['C'] = profile([(0, FY[2] + 0.6), (S['C'].L * 0.5, FY[3] + 1.3), (S['C'].L, FY[2] + 0.4)], 35, 0.5)
        tops['K'] = profile([(0, FY[3] + 0.3), (S['K'].L * 0.5, FY[2] + 1.2), (S['K'].L, HC - 1.4)], 36, 0.5)
        tops['P'] = profile([(0, HC - 1.8), (D * 0.5, FY[3] + 1.0), (D, HC - 0.4)], 37, 0.5)
    elif state == 'collapsed':
        tops['A'] = profile([(0, 6.8), (2.0, 5.6), (4.2, 2.4), (S['A'].L, 0.9)], 41, 0.4)
        tops['CH'] = profile([(0, 0.8), (S['CH'].L, 1.4)], 42, 0.3)
        tops['B'] = profile([(0, 1.2), (5.0, 1.7), (S['B'].L, 5.2)], 43, 0.4)
        for n in ('E', 'C', 'K'):
            tops[n] = profile([(0, 0.7), (S[n].L, 1.3)], 44, 0.3)
        tops['P'] = profile([(0, 6.0), (D * 0.6, 4.2), (D, 1.4)], 45, 0.4)
    ragged = state in ('shell', 'collapsed', 'damaged')
    extra = {n: [] for n in S}
    for (sn, c, y0, w, h) in holes:
        extra[sn].append((c, y0, w, h))

    def wall_key(n):
        def fn(x, y):
            if y < 0.55 and n in ('A', 'CH', 'B'):
                return 'u:concrete'
            if y < H0 - 0.05 and n in ('A', 'CH', 'B'):
                return 't:stucco_grey'
            return stucco
        return fn

    def interior_key(n):
        def fn(x, y):
            if y < H0 - 0.05:
                return 'u:plaster_int'
            f = max(1, min(FLOORS - 1, 1 + int((y - H0) // HF)))
            return ('u:paper_a', 'u:paper_b', 'u:paper_c')[(f + len(n)) % 3]
        return fn

    for n, s in S.items():
        ops = [(c, y0, w, h) for c, y0, w, h, kd in OPS[n]]
        top = tops.get(n)
        if state == 'collapsed':
            ops = [o for o in ops if top and o[1] + o[3] < top(o[0]) - 0.3] if top else []
        k.wall(wall_key(n), s.a, s.b, HC, s.out, cell=1.4, openings=ops + extra[n], top_fn=top, yticks=(0.55, H0), cap=T if (ragged and top) else 0.0, cap_key='t:brick')
        if ruined:
            inner = Side((s.a[0] - s.out[0] * T, s.a[1] - s.out[1] * T), (s.b[0] - s.out[0] * T, s.b[1] - s.out[1] * T), (-s.out[0], -s.out[1]))
            k.wall(interior_key(n), inner.a, inner.b, HC, inner.out, cell=1.8, openings=ops + extra[n], top_fn=top, tile=2.0)
        facade = n in ('A', 'CH', 'B')
        for (c, y0, w, h, kd) in OPS[n]:
            if (c, y0, w, h) not in ops:
                continue
            if top and y0 + h > top(c) + 0.2:
                continue
            if facade and kd in ('shop', 'door', 'gate', 'shutter'):
                shopfront(k, s, c, y0, w, h, kd, state, rng)
            elif kd == 'balcony' or kd == 'win':
                bw = burnt.get((n, c, y0), False)
                window(k, s, c, y0, w, h, 'win' if kd == 'win' else kd, state, bw, intact_glass=not ruined, rng=rng, deco=facade, pediment=(facade and kd == 'win' and y0 < FY[2] and state == 'intact'))
                if ruined and bw and facade and y0 + h < (top(c) if top else HC) - 0.5:
                    k.quad('d:soot', s.W(c - 1.0, y0 + h + 0.05, 0.03), s.W(c + 1.0, y0 + h + 0.05, 0.03), s.W(c + 0.75, y0 + h + 2.7, 0.03), s.W(c - 0.75, y0 + h + 2.7, 0.03), up_hint=(s.out[0], 0, s.out[1]))
            else:
                window(k, s, c, y0, w, h, 'win', state, False, intact_glass=not ruined, rng=rng, deco=False)
        for (c, y0, w, h) in extra[n]:
            k.reveal('t:brick', s.a, (s.u[0], s.u[1], s.L), (c, y0, w, h), T, s.out)

    # ---- facade ornament: cornice, belt course, balconies, chamfer pilasters
    if state in ('intact', 'damaged'):
        for n in ('A', 'CH', 'B'):
            s = S[n]
            tp = tops.get(n)
            k.box('u:stucco_trim', (s.L + 0.3, 0.36, 0.3), s.W(s.L / 2, H0 - 0.22, 0.03), yaw=s.yaw, bevel=0.0)
            for f in range(2, FLOORS):
                k.box('u:stucco_trim', (s.L + 0.1, 0.18, 0.18), s.W(s.L / 2, FY[f] - 0.14, 0.0), yaw=s.yaw, bevel=0.0)
            if not tp:
                k.box('u:stucco_trim', (s.L + 0.6, 0.5, 0.9), s.W(s.L / 2, HC - 0.25, 0.15), yaw=s.yaw, bevel=0.0)
                k.box('u:stucco_trim', (s.L + 0.3, 0.28, 0.5), s.W(s.L / 2, HC + 0.25, 0.05), yaw=s.yaw, bevel=0.0)
            for (c, y0, w, h, kd) in OPS[n]:
                if kd == 'balcony' and not (tp and tp(c) < y0 + 2.4):
                    balcony(k, s, c, y0 - 0.04, 2.1, rng, damaged=(state == 'damaged'))
        for sx in (S['A'].b, S['B'].a):
            k.box('u:stucco_trim', (0.5, HC - 0.3, 0.5), (sx[0], 0.3, sx[1]), yaw=45.0, bevel=0.0)
    elif state == 'shell':
        for n in ('A', 'CH', 'B'):
            s = S[n]
            k.box('u:stucco_trim', (s.L + 0.3, 0.36, 0.3), s.W(s.L / 2, H0 - 0.22, 0.03), yaw=s.yaw, bevel=0.0)

    # ---- roofs (two wings, B 6 cm lower so coplanar surfaces never z-fight), chamfer clipped, turret over the clip
    if state in ('intact', 'damaged'):
        def world_clip(fn):
            return lambda p: (lambda w: w[0] + w[2] > -CH + 0.55)(fn(p))
        roofA = Roof(WA, HC + 0.5, 'mansard')
        roofB = Roof(WA, HC + 0.44, 'mansard')
        holeA = None
        holeB = None
        if state == 'damaged':
            # wing B burns from its far end: roof gone over the outer 5 m, charred rafters
            holeB = lambda p: p[0] > WA / 2 - 5.4 and (hsh(round(p[0] * 2), round(p[2] * 2), 5) > 0.12)
        k.tmat = WING_A
        roofA.build(k, holeA, world_clip(lambda p: WING_A(p)), soffit=False)
        k.tmat = WING_B
        roofB.build(k, holeB, world_clip(lambda p: WING_B(p)), soffit=False)
        for i in range(2):                    # dormers on the street slopes
            ca = -WA / 2 + BAY * (i + 0.5) + 0.0
            k.tmat = WING_A
            yb = roofA.y0 + 0.5
            dormer(k, -WA / 2 + BAY * (i + 0.5), roofA.zslope(yb), yb, roofA, broken=(state == 'damaged'), rng=rng)
            if not (state == 'damaged' and i == 1):
                k.tmat = WING_B
                yb = roofB.y0 + 0.5
                dormer(k, -WA / 2 + BAY * (i + 0.5), roofB.zslope(yb), yb, roofB, broken=(state == 'damaged'), rng=rng)
        k.tmat = None
        for (x, z) in ((-WA + 3.0, -D / 2), (-WA + 8.0, -D / 2), (-D / 2, -WA + 3.0)):
            if state == 'damaged' and z < -WA + 6.0:
                continue
            chimney(k, x, z, HC + 3.2, 2.8, rng)
        # corner turret: drum on a cornice ring over the chamfer, conical slate cap
        tc = (-CH / 2 - 0.5, -CH / 2 - 0.5)
        k.cyl('t:stucco_beige', 2.25, 3.6, (tc[0], HC - 0.9, tc[1]), seg=14, tile=2.4)
        k.cyl('u:stucco_trim', 2.5, 0.35, (tc[0], HC + 2.55, tc[1]), seg=14)
        for a in range(0, 360, 45):
            ax, az = tc[0] + math.cos(math.radians(a)) * 2.27, tc[1] + math.sin(math.radians(a)) * 2.27
            k.box('u:void', (0.8, 1.2, 0.1), (ax, HC + 0.5, az), yaw=-a + 90, bevel=0.0)
            k.box('u:stucco_trim', (1.0, 0.14, 0.18), (ax, HC + 0.46, az), yaw=-a + 90, bevel=0.0)
        k.cyl('t:slate', 2.7, 3.8, (tc[0], HC + 2.9, tc[1]), seg=14, r2=0.12, tile=2.4)
        k.cyl('u:zinc', 0.12, 1.0, (tc[0], HC + 6.6, tc[1]), seg=6)
        if state == 'damaged':
            ra = [(cx, 0, r) for cx, cz, r in []]
            for sx in range(-1, 1):
                pass
        # eave soffits as a belt around the wings
        for n in ('A', 'B'):
            s = S[n]
            k.box('u:stucco_trim', (s.L + 0.8, 0.12, 0.6), s.W(s.L / 2, HC + 0.36, 0.3), yaw=s.yaw, bevel=0.0)
    # ---- interiors
    statics = poly_boxes(S, tops, state)
    if state == 'damaged':
        for f in range(1, FLOORS):
            k.box('u:plank_dark', (WA - 2 * T - 1.0, 0.26, D - 2 * T), (-WA / 2 - 0.0, FY[f] - 0.26, -D / 2), bevel=0.0)
            k.box('u:plank_dark', (D - 2 * T, 0.26, WA - D - 1.0), (-D / 2, FY[f] - 0.26, -(WA + D) / 2), bevel=0.0)
        for x in [-WA + 1 + i for i in range(int(WA - 3))]:
            k.beam('u:char', (x, HC - 0.1, -D + T), (x, HC - 0.1, -T), 0.12, 0.2, 0.0)
        for (n, c, y0, w, h, kd) in [(n, *o) for n in ('A', 'CH', 'B') for o in OPS[n] if burnt.get((n, o[0], o[1]))]:
            pass
    if state == 'shell':
        for sg, (n, zc) in enumerate((('P', -3.0), ('E', 3.0))):
            s = S[n]
            for off in (3.0, 7.0):
                k.box('u:brick', (0.6, 7.0 + 3.0 * hsh(off, sg, 3), 1.15), s.W(off, 0.0, -T - 0.3), yaw=s.yaw, bevel=0.0)
        for f in range(1, FLOORS):
            for n in ('A', 'B', 'C', 'K'):
                s = S[n]
                top = tops.get(n)
                for c in [s.L * (j + 0.5) / 4 for j in range(4)]:
                    if top and top(c) < FY[f] + 0.6:
                        continue
                    L = rng.uniform(0.6, 2.2)
                    a = s.W(c, FY[f] - 0.3, -T)
                    b = s.W(c, FY[f] - 0.3 + rng.uniform(-0.6, 0.1), -T - L)
                    k.beam('u:char', a, b, 0.2, 0.26, 0.0)
    if state in ('damaged', 'shell', 'collapsed'):
        if state == 'collapsed':
            xs = [-WA - 0.6 + i for i in range(int(WA + 3.2))]
            zs = [-WA - 0.6 + j for j in range(int(WA + 3.2))]
            bt.polar_mound(k, -WA / 2, -D / 2 + 0.8, WA / 2 + 0.6, D / 2 + 2.6, 2.6, lambda x, z: heap_rect(-WA / 2, -D / 2 + 0.8, WA / 2 + 0.6, D / 2 + 2.6, x, z))
            bt.polar_mound(k, -D / 2 + 0.8, -WA / 2, D / 2 + 2.6, WA / 2 + 0.6, 2.6, lambda x, z: heap_rect(-D / 2 + 0.8, -WA / 2, D / 2 + 2.6, WA / 2 + 0.6, x, z))
            for x in xs[:-1]:
                for z in zs[:-1]:
                    hh = max(corner_heap(x + 0.5, z + 0.5), corner_heap(x, z)) * 0.97
                    if hh > 0.1:
                        statics.append((x, x + 1.0, 0.0, hh, z, z + 1.0))
            k.box('u:brick', (0.6, 5.0, 1.15), (-WA + T + 0.3, 0.0, -2.6), bevel=0.0)

        def spill():
            r = rng.random()
            h0 = 6.0 if state != 'collapsed' else 9.0
            if r < 0.3:
                return (rng.uniform(-WA + 1.0, -CH - 0.5), rng.uniform(1.0, h0), 0.4 + rng.random() ** 1.5 * 3.2)
            if r < 0.6:
                return (0.4 + rng.random() ** 1.5 * 3.2, rng.uniform(1.0, h0), rng.uniform(-WA + 1.0, -CH - 0.5))
            if r < 0.8:
                return (rng.uniform(-D + 1.0, -1.0), rng.uniform(1.0, h0), rng.uniform(-D + 1.0, -1.0))
            return (rng.uniform(-WA + 1.0, -1.0), rng.uniform(1.0, h0), rng.uniform(-D + 1.0, -1.0))
        dr = Dropper(rng, statics)
        sc = {'damaged': 0.8, 'shell': 1.2, 'collapsed': 2.4}[state]
        for kind, key, size, mass in rubble_set(rng, 'beige', spill, int(34 * sc * 1.6), int(22 * sc * 1.6), int(8 * sc), int(7 * sc), int(5 * sc), int(3 * sc)):
            dr.add(kind, key, size, spill, mass=mass)
        kept = simulate(statics, dr.chunks, frames=190, bounds=(WA + 4, 9))
        print('rubble chunks', len(kept), 'of', len(dr.chunks))
        rubble_geometry(k, kept)
    k.finalize(wobble=0.0)
    return k


# ------------------------------------------------------------------ firewalls
def build_firewall(floors, variant, seed=1):
    """Free-standing party wall of a lost neighbour: 'blank' (plain plaster, brick above the old roofs, ghost mansard silhouette) or 'scar'
    (+x face shows rooms: wallpaper patches, floor slab stubs, a chimney breast, the stair's diagonal; jagged top)."""
    rng = random.Random(500 + floors * 7 + (variant == 'scar'))
    k = yk.Kit(seed=seed + floors + (3 if variant == 'scar' else 0))
    Hc = H0 + (floors - 1) * HF
    fy = [0.0] + [H0 + i * HF for i in range(floors - 1)]
    HZ, xr = D / 2, T / 2
    if variant == 'blank':
        topz = profile([(0, Hc + 0.5), (1.9, Hc + 3.0), (D - 1.9, Hc + 3.0), (D, Hc + 0.5)], 5, 0.0)
    else:
        topz = profile([(0, Hc - 0.2), (D * 0.2, Hc - 2.4), (D * 0.4, fy[floors - 2] + 0.4), (D * 0.6, Hc - 0.8), (D * 0.8, fy[floors - 2] + 0.3), (D, fy[floors - 2] - 1.4)], 7, 0.45)
    top_pos = lambda s: topz(D - s)       # +x face runs from z=+HZ to z=-HZ
    top_neg = lambda s: topz(s)
    # rooms on the exposed face: per floor 2-3 rooms along z
    rooms = {}
    for f in range(0, floors):
        y0 = 0.1 if f == 0 else fy[f]
        h = (H0 if f == 0 else HF) - 0.3
        s0 = 0.0
        j = 0
        while s0 < D - 1.0:
            w = rng.uniform(2.6, 4.6)
            s1 = min(D, s0 + w)
            present = variant == 'scar' and (rng.random() < 0.75)
            rooms[(f, j)] = (s0, s1, y0, y0 + h, present)
            s0 = s1 + rng.uniform(0.1, 0.25)
            j += 1

    def key_pos(s, y):
        if variant == 'blank':
            return 't:brick' if y > Hc + 0.4 else 't:stucco_beige'
        for (f, j), (a, b, y0, y1, present) in rooms.items():
            if present and a <= s <= b and y0 <= y <= y1:
                kitchen = f == 1 and j == 0
                return 'u:tile_kitchen' if (kitchen and y < y0 + 1.5) else ('u:paper_a', 'u:paper_b', 'u:paper_c')[(f + j) % 3]
        if variant == 'scar' and y > fy[1] and any(a - 0.3 <= s <= b + 0.3 and y0 - 0.3 <= y <= y1 for (f, j), (a, b, y0, y1, p) in rooms.items()):
            return 'u:plaster_int'
        return 't:stucco_soot' if y > fy[2] else 't:stucco_beige'

    key_neg = lambda s, y: ('t:brick' if (variant == 'blank' and y > Hc + 0.4) else 't:stucco_beige')
    ops_p = []
    pos = Side((xr, HZ), (xr, -HZ), (1, 0))
    neg = Side((-xr, -HZ), (-xr, HZ), (-1, 0))
    k.wall(key_pos, pos.a, pos.b, Hc + 3.2, pos.out, cell=1.4, top_fn=top_pos, yticks=tuple(fy[1:]) + (0.1,), cap=T, cap_key='t:brick')
    k.wall(key_neg, neg.a, neg.b, Hc + 3.2, neg.out, cell=1.4, top_fn=top_neg, yticks=tuple(fy[1:]))
    for sz in (-1, 1):       # thin end faces
        e = Side((-xr, sz * HZ), (xr, sz * HZ), (0, sz)) if sz > 0 else Side((xr, sz * HZ), (-xr, sz * HZ), (0, sz))
        k.wall(lambda x, y: 't:brick', e.a, e.b, Hc + 3.2, e.out, cell=1.0, top_fn=(lambda x, v=topz(0 if sz < 0 else D): v))
    if variant == 'scar':
        for (f, j), (a, b, y0, y1, present) in rooms.items():
            if not present or f == 0:
                continue
            zc = HZ - (a + b) / 2
            if topz((a + b) / 2 if False else D - (a + b) / 2) < y0 + 0.8:
                continue
            # floor slab stub + joist ends under each remaining room, a skirting strip
            k.box('u:plank_dark', (0.45, 0.26, b - a), (xr + 0.22, y0 - 0.26, zc), bevel=0.0)
            for q in range(int((b - a) / 0.8)):
                k.beam('u:char', (xr, y0 - 0.2, zc + (b - a) / 2 - 0.4 - q * 0.8), (xr + 0.5 + rng.random() * 0.3, y0 - 0.2, zc + (b - a) / 2 - 0.4 - q * 0.8), 0.16, 0.22, 0.0)
        # chimney breast and the stair diagonal
        zcb = rng.uniform(-1.6, 1.6)
        k.box('u:brick', (0.14, Hc * 0.8, 1.1), (xr + 0.07, 0.1, zcb), bevel=0.0)
        for q in range(int((Hc - 2) / 0.6)):
            if topz(D - (HZ - (-HZ + 2.0 + q * 0.2))) < 1.2 + q * 0.6:
                continue
            k.box('u:char', (0.1, 0.1, 0.5), (xr + 0.05, 1.2 + q * 0.6, -HZ + 1.0 + q * 0.2), bevel=0.0)
    else:
        # ghost silhouette of the missing neighbour's mansard in dark plaster
        zs = [(-HZ, Hc + 0.5), (-HZ + 1.9, Hc + 3.0), (HZ - 1.9, Hc + 3.0), (HZ, Hc + 0.5)]
        for (z0, y0_), (z1, y1_) in zip(zs, zs[1:]):
            k.beam('u:stucco_trim_soot', (xr + 0.02, y0_ - 0.9, z0), (xr + 0.02, y1_ - 0.9, z1), 0.04, 0.5, 0.0)
    k.box('u:concrete', (T + 0.4, 0.3, D + 0.4), (0, 0.0, 0), bevel=0.0)
    k.finalize(wobble=0.0)
    return k, Hc


# ------------------------------------------------------------------ main
def main():
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    names = [a for a in argv if not a.startswith('--')]
    if not names:
        names = [f'Corner_{s}_g{g}' for s in ('intact', 'damaged', 'shell') for g in (0, 1, 2)] + ['Corner_collapsed'] + \
                [f'Fw_{v}_{f}' for v in ('blank', 'scar') for f in (4, 5)]
    shots = os.environ.get('YF_SHOTS', os.path.join(os.path.dirname(__file__), '..', '..', '..', 'Screenshots', 'Berlin'))
    os.makedirs(shots, exist_ok=True)
    for nm in names:
        parts = nm.split('_')
        if parts[0] == 'Corner':
            state = parts[1]
            gf = int(parts[2][1:]) if len(parts) > 2 else 0
            k = build_corner(state, 0 if state == 'collapsed' else gf)
            name = f'BerlinCorner_{state.capitalize()}' + ('' if state == 'collapsed' else f'_g{gf}')
            k.export(name, folder='Buildings', lods=(0.4, 0.15))
            print('TRIS', name, k.stats())
            if '--preview' in argv:
                yk.person(2.5, 6.0)
                yk.preview(os.path.join(shots, name), target=(-WA / 2 + 1, HC * 0.4, -WA / 2 + 1), views=('rtsF', 'closeB'), dist=75.0, close=1.9)
        else:
            v, f = parts[1], int(parts[2])
            k, Hc = build_firewall(f, v)
            name = f'BerlinFw_{v.capitalize()}_{f}'
            k.export(name, folder='Buildings', lods=(0.4, 0.15))
            print('TRIS', name, k.stats())
            if '--preview' in argv:
                yk.person(3.0, 6.0)
                yk.preview(os.path.join(shots, name), target=(0, Hc * 0.4, 0), views=('rtsF', 'closeB'), dist=60.0, close=1.9)


if __name__ == '__main__':
    main()
