"""Kursk mazanka ruins from the same kit as the intact hut: DAMAGED (roof partly gone, one wall + corner down, rubble spilling outward)
and BURNT (stove + brick chimney standing, charred posts, fallen beams, ash). Two seeded variants each.
Rubble is a Blender rigid-body drop simulation: proxies are dropped on the standing wall remnants, stepped until they settle, and the
final rigid transforms are applied to the real trim-sheet chunks (kit.tmat), so the piles are merged into the one mesh.
Footprint = the intact hut (7.4 x 5.6 m incl. eaves), front = +z. Exports RuinMazankaA/B (damaged) and BurntMazankaA/B.
Run: Blender -b --python Tools/Blender/models/ruin_mazanka.py -- [damagedA damagedB burntA burntB] [--preview]
"""
import math
import os
import random
import sys

sys.path.append(os.path.join(os.path.dirname(__file__), '..'))
sys.path.append(os.path.dirname(__file__))
import bpy  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402
import lib  # noqa: E402
import yf_kit as yk  # noqa: E402
from yf_kit import Side  # noqa: E402
import hut_mazanka as hm  # noqa: E402

WX, WZ, WH, HX, HZ = hm.WX, hm.WZ, hm.WH, hm.HX, hm.HZ
SIDES, OPEN = hm.SIDES, hm.OPEN
STOVE = (-0.9, -0.5)


# ------------------------------------------------------------------ helpers
def hsh(a, b, k=0):
    return hm.cell_hash(a, b, k)


def profile(pts, seed, jag=0.1, floor=0.12):
    """piecewise-linear wall-top height along the wall with a little deterministic jag."""
    def fn(x):
        for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
            if x0 <= x <= x1:
                t = (x - x0) / max(1e-6, x1 - x0)
                h = y0 + (y1 - y0) * t
                return max(floor, h + (hsh(round(x * 4), seed) - 0.5) * 2 * jag * (1 if h < WH - 0.01 else 0))
        return max(floor, pts[-1][1])
    return fn


def gtrans(M):
    """Blender-space rigid matrix -> game-space point function for Kit.tmat."""
    def fn(v):
        q = M @ lib.pt(*v)
        return (q.x, q.z, -q.y)
    return fn


def swing(pivot, axis, deg):
    p = lib.pt(*pivot)
    a = lib.pt(*axis).normalized()
    return Matrix.Translation(p) @ Matrix.Rotation(math.radians(deg), 4, a) @ Matrix.Translation(-p)


# ------------------------------------------------------------------ walls and openings
def wall_key(name, patches, burnt=False):
    mine = [p for p in patches if p[0] == name]

    def fn(x, y):
        for (_, ax, ay, rad) in mine:
            dx, dy = x - ax, (y - ay) * 1.2
            ang = math.atan2(dy, dx)
            wob = 0.72 + 0.5 * math.sin(ang * 3 + ax * 5) * math.cos(ang * 2 + ay * 7) + 0.25 * hsh(round(x * 3), round(y * 3), 9)
            d = math.hypot(dx, dy) / max(0.5, wob)
            if d < rad:
                return 'r:wattle'
            if d < rad + 0.26:
                return 'r:clay'
        if y < 0.5:
            return 'r:band_blue' if hsh(x, y, 1) > (0.55 if burnt else 0.15) else 'r:clay'
        return 't:plaster'
    return fn


def make_patches(k, tops, n=3):
    out = []
    for name, s in SIDES.items():
        low = [(x, tops[name](x)) for x in [i * 0.3 for i in range(int(s.L / 0.3))]] if name in tops else []
        for _ in range(n + (2 if name in ('FRONT', 'BACK') else 0)):
            along = k.r(0.5, s.L - 0.5)
            ay = k.r(0.45, 1.55)
            if name in tops and tops[name](along) < ay + 0.4:
                continue
            out.append((name, along, ay, k.r(0.3, 0.7)))
    return out


def window(k, s, c, y0, w, h, brk, name):
    fw = 0.11
    if 'noglass' not in brk:
        g0, g1 = s.W(c - w / 2, y0, -0.22), s.W(c + w / 2, y0, -0.22)
        k.quad('r:glass', g0, g1, (g1[0], y0 + h, g1[2]), (g0[0], y0 + h, g0[2]), up_hint=(s.out[0], 0, s.out[1]))
    k.box('r:frame_white', (0.03, h, 0.03), s.W(c, y0, -0.2), yaw=s.yaw, bevel=0.0)
    if 'sash' not in brk:
        k.box('r:frame_white', (w, 0.03, 0.03), s.W(c, y0 + h * 0.5, -0.2), yaw=s.yaw, bevel=0.0)
    k.box('r:frame_blue', (w + 2 * fw, fw, 0.09), s.W(c, y0 + h, 0.0), yaw=s.yaw, bevel=0.012)
    for sg in (-1, 1):
        if 'jamb' in brk and sg == brk['jamb']:
            # the jamb is snapped half-way
            k.box('r:frame_blue', (fw, h * 0.45, 0.09), s.W(c + sg * (w / 2 + fw / 2), y0, 0.0), yaw=s.yaw, bevel=0.012)
        else:
            k.box('r:frame_blue', (fw, h, 0.09), s.W(c + sg * (w / 2 + fw / 2), y0, 0.0), yaw=s.yaw, bevel=0.012)
    k.box('r:frame_white', (w + 2 * fw + 0.1, 0.07, 0.16), s.W(c, y0 - 0.07, 0.04), yaw=s.yaw, bevel=0.012)
    if name == 'FRONT' and 'shutter' in brk:   # one shutter hanging from its lower hinge, the other gone
        sg = brk['shutter']
        pivot = s.W(c + sg * (w / 2 + fw), y0 + h, 0.05)
        ax = (s.out[0], 0, s.out[1])
        old = k.tmat
        k.tmat = gtrans(swing(pivot, ax, sg * 38))
        k.box('r:band_blue', (0.36, h + 0.05, 0.04), s.W(c + sg * (w / 2 + fw + 0.2), y0 - 0.02, 0.05), yaw=s.yaw, bevel=0.008)
        k.tmat = old
    elif name == 'FRONT':
        k.box('r:band_blue', (0.36, h + 0.05, 0.04), s.W(c - (w / 2 + fw + 0.2), y0 - 0.02, 0.05), yaw=s.yaw, bevel=0.008)


def door(k, s, c, y0, w, h, mode, rng):
    fw = 0.13
    k.box('r:frame_blue', (w + 0.26, fw, 0.1), s.W(c, y0 + h, 0.0), yaw=s.yaw, bevel=0.012)
    k.box('r:frame_blue', (fw, h, 0.1), s.W(c - w / 2 - fw / 2, y0, 0.0), yaw=s.yaw, bevel=0.012)
    if mode == 'gone':
        k.box('r:frame_blue', (fw, h * 0.55, 0.1), s.W(c + w / 2 + fw / 2, y0, 0.0), yaw=s.yaw, bevel=0.012)
    else:
        k.box('r:frame_blue', (fw, h, 0.1), s.W(c + w / 2 + fw / 2, y0, 0.0), yaw=s.yaw, bevel=0.012)
    k.box('r:beam', (w + 0.5, 0.14, 0.45), s.W(c, 0.0, 0.2), yaw=s.yaw, bevel=0.03)
    if mode == 'hang':
        hinge = s.W(c - w / 2, y0, -0.1)
        out = (s.out[0], 0, s.out[1])
        # swing open outward, then droop on the lower hinge
        best = None
        for sg in (-1, 1):
            M = swing(hinge, (0, 1, 0), sg * 62)
            e = gtrans(M)(s.W(c + w / 2, y0 + h / 2, -0.1))
            sc = (e[0] - hinge[0]) * out[0] + (e[2] - hinge[2]) * out[2]
            if best is None or sc > best[0]:
                best = (sc, sg)
        M1 = swing(hinge, (0, 1, 0), best[1] * 62)
        n2 = M1.to_3x3() @ lib.pt(*out)
        top = (hinge[0], y0 + h, hinge[2])
        M2 = None
        for sg in (-1, 1):
            cand = Matrix.Translation(lib.pt(*top)) @ Matrix.Rotation(math.radians(sg * 11), 4, n2) @ Matrix.Translation(-lib.pt(*top))
            f = gtrans(cand @ M1)(s.W(c + w / 2, y0, -0.1))
            if M2 is None or f[1] < M2[0]:
                M2 = (f[1], cand)
        old = k.tmat
        k.tmat = gtrans(M2[1] @ M1)
        k.box('r:plank_dark', (w - 0.04, h - 0.04, 0.07), s.W(c, y0 + 0.01, -0.1), yaw=s.yaw, bevel=0.01)
        k.tmat = old


def build_walls(k, tops, patches, damaged, door_mode, brk_for, burnt=False):
    for name, s in SIDES.items():
        top = tops.get(name)
        ops = []
        for c, y0, w, h, kind in OPEN[name]:
            if top is not None and top(c) < y0 + h + 0.12:
                continue       # lost in the collapse
            if burnt and y0 + h > 0.9:
                continue
            ops.append((c, y0, w, h, kind))
        o4 = [(c, y0, w, h) for c, y0, w, h, _ in ops]
        k.wall(wall_key(name, patches, burnt), s.a, s.b, WH, s.out, cell=0.25, openings=o4, top_fn=top, yticks=(0.5,), cap=0.3, cap_key='r:char' if burnt else 'r:clay')
        inner = Side((s.a[0] - s.out[0] * 0.3, s.a[1] - s.out[1] * 0.3), (s.b[0] - s.out[0] * 0.3, s.b[1] - s.out[1] * 0.3), (-s.out[0], -s.out[1]))
        k.wall((lambda x, y: 'r:char') if burnt else (lambda x, y: 't:plaster'), inner.a, inner.b, WH, inner.out, cell=1.2, openings=o4, top_fn=top)
        for (c, y0, w, h, kind) in ops:
            k.reveal('t:plaster', s.a, (s.u[0], s.u[1], s.L), (c, y0, w, h), 0.3, s.out)
            if burnt:
                continue
            if kind == 'window':
                window(k, s, c, y0, w, h, brk_for(name, c), name)
            else:
                door(k, s, c, y0, w, h, door_mode, k.rng)
    k.box('r:soil' if burnt else 'r:plank_dark', (WX - 0.6, 0.05, WZ - 0.6), (0, 0.02, 0), bevel=0.0, cell=1.5)


# ------------------------------------------------------------------ rigid-body drop
class Chunk:
    def __init__(self, kind, key, size, pos, rot, vol_mass=800.0):
        self.kind, self.key, self.size, self.pos, self.rot = kind, key, size, pos, rot
        self.mass = max(0.2, size[0] * size[1] * size[2] * vol_mass)
        self.M = None
        self.rad = 0.5 * math.sqrt(sum(v * v for v in size)) * 0.85


def simulate(statics, chunks, frames=190):
    """statics: AABBs (x0, x1, y0, y1, z0, z1) game space. Drops chunks (already positioned and rotated) onto them."""
    scn = bpy.context.scene
    if scn.rigidbody_world:
        bpy.ops.rigidbody.world_remove()
    bpy.ops.rigidbody.world_add()
    rbw = scn.rigidbody_world
    rbw.point_cache.frame_start, rbw.point_cache.frame_end = 1, frames + 4
    rbw.substeps_per_frame, rbw.solver_iterations = 24, 50
    scn.frame_start, scn.frame_end = 1, frames + 4
    coll = bpy.data.collections.new('Sim')
    scn.collection.children.link(coll)
    rbw.collection = coll
    made = []

    def proxy(name, size, centre, euler=(0, 0, 0), passive=False, mass=1.0):
        w, h, d = size   # game axes -> Blender local x, z, y
        me = bpy.data.meshes.new(name)
        vs = [(sx * w / 2, sy * d / 2, sz * h / 2) for sx in (-1, 1) for sy in (-1, 1) for sz in (-1, 1)]
        me.from_pydata(vs, [], [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)])
        ob = bpy.data.objects.new(name, me)
        coll.objects.link(ob)
        ob.location = lib.pt(*centre)
        ob.rotation_euler = euler
        bpy.context.view_layer.objects.active = ob
        for o in bpy.context.selected_objects:
            o.select_set(False)
        ob.select_set(True)
        bpy.context.view_layer.update()
        bpy.ops.rigidbody.object_add(type='PASSIVE' if passive else 'ACTIVE')
        rb = ob.rigid_body
        rb.collision_shape = 'BOX'
        rb.use_margin = True
        rb.collision_margin = 0.004
        rb.friction = 0.85
        rb.restitution = 0.02
        if not passive:
            rb.mass = mass
            rb.linear_damping = 0.18
            rb.angular_damping = 0.5
        made.append(ob)
        return ob

    proxy('ground', (60, 1, 60), (0, -0.5, 0), passive=True)
    for i, (x0, x1, y0, y1, z0, z1) in enumerate(statics):
        proxy('s%d' % i, (x1 - x0, y1 - y0, z1 - z0), ((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), passive=True)
    obs = []
    for i, c in enumerate(chunks):
        obs.append(proxy('c%d' % i, c.size, c.pos, tuple(math.radians(a) for a in c.rot), mass=c.mass))
    for f in range(1, frames + 1):
        scn.frame_set(f)
    dg = bpy.context.evaluated_depsgraph_get()
    for c, ob in zip(chunks, obs):
        c.M = ob.evaluated_get(dg).matrix_world.copy()
    scn.frame_set(1)
    bpy.ops.rigidbody.world_remove()
    for ob in made:
        bpy.data.objects.remove(ob, do_unlink=True)
    bpy.data.collections.remove(coll)
    kept = [c for c in chunks if c.M is not None and -0.12 < c.M.translation.z < 3.0 and abs(c.M.translation.x) < 8.5 and abs(c.M.translation.y) < 8.5]
    return kept


class Dropper:
    """Seeded spawner: positions chunks without initial overlaps, then drops them."""

    def __init__(self, rng, statics):
        self.rng, self.statics, self.chunks = rng, statics, []

    def free(self, pos, rad):
        x, y, z = pos
        for (x0, x1, y0, y1, z0, z1) in self.statics:
            if x0 - rad < x < x1 + rad and y0 - rad < y < y1 + rad and z0 - rad < z < z1 + rad:
                return False
        for c in self.chunks:
            if (Vector(c.pos) - Vector(pos)).length < c.rad + rad:
                return False
        return True

    def add(self, kind, key, size, region, tries=80, rot=None, mass=800.0):
        """region(): returns a game-space spawn position."""
        rng = self.rng
        for _ in range(tries):
            pos = region()
            r = rot or (rng.uniform(0, 360), rng.uniform(0, 360), rng.uniform(0, 360))
            c = Chunk(kind, key, size, pos, r, mass)
            if self.free(pos, c.rad):
                self.chunks.append(c)
                return c
        return None


def spill_region(rng, pt, direction, lateral, dmin=0.6, dspan=1.8, ymin=0.5, ymax=2.6):
    d = Vector(direction).normalized()
    perp = Vector((-d.z, 0, d.x))

    def fn():
        dist = dmin + (rng.random() ** 1.5) * dspan
        lat = rng.uniform(-lateral, lateral)
        p = Vector(pt) + d * dist + perp * lat
        return (p.x, rng.uniform(ymin, ymax), p.z)
    return fn


def inside_region(rng, ymin=0.3, ymax=1.7, mx=0.55, avoid_stove=True):
    def fn():
        for _ in range(30):
            x, z = rng.uniform(-HX + mx, HX - mx), rng.uniform(-HZ + mx, HZ - mx)
            if avoid_stove and STOVE[0] - 1.1 < x < STOVE[0] + 1.1 and STOVE[1] - 0.95 < z < STOVE[1] + 0.95:
                continue
            return (x, rng.uniform(ymin, ymax), z)
        return (2.0, 1.0, 1.0)
    return fn


def wall_statics(tops, thick=0.3):
    out = []
    for name, s in SIDES.items():
        top = tops.get(name)
        n = int(s.L / 0.5 + 0.999)
        for i in range(n):
            a, b = i * s.L / n, (i + 1) * s.L / n
            h = max(0.12, min(top(a), top(b), top((a + b) / 2)) if top else WH)
            pa, pb = s.W(a, 0, -thick), s.W(b, 0, 0)
            out.append((min(pa[0], pb[0]), max(pa[0], pb[0]), 0.0, h, min(pa[2], pb[2]), max(pa[2], pb[2])))
    return out


def fill_chunk_geometry(k, chunks, with_bricks=False):
    for c in chunks:
        k.tmat = gtrans(c.M)
        w, h, d = c.size
        if c.kind == 'box':
            lump = c.key in ('r:clay', 't:plaster') and min(w, h, d) > 0.07
            k.box(c.key, (w, h, d), (0, -h / 2, 0), bevel=(min(0.025, h * 0.25, w * 0.2, d * 0.2) if min(w, h, d) > 0.1 else 0.0),
                  taper=k.r(0.5, 0.92) if lump else 1.0, tilt=k.r(-0.5, 0.5) * w * 0.3 if lump else 0.0)
        elif c.kind == 'beam':
            k.beam(c.key, (-w / 2, 0, 0), (w / 2, 0, 0), d, h, 0.012)
        elif c.kind == 'blob':
            k.blob(c.key, (0, 0, 0), (w / 2, h / 2, d / 2), seg=6, rings=3, jitter=0.25)
    k.tmat = None


# ------------------------------------------------------------------ the two states
CLAY_KEYS = ['r:clay', 'r:clay', 'r:clay', 'r:clay', 't:plaster']


def chunk_clay(rng, big=False):
    s = rng.uniform(0.2, 0.46) if big else rng.uniform(0.12, 0.3)
    return (s * rng.uniform(0.8, 1.4), s * rng.uniform(0.5, 0.9), s * rng.uniform(0.7, 1.2))


def build_damaged(variant):
    A = variant == 'A'
    seed = 11 if A else 23
    k = yk.Kit(seed=seed)
    rng = random.Random(seed * 7)
    if A:
        tops = {'RIGHT': profile([(0, WH), (0.8, WH), (1.3, 1.5), (1.9, 0.7), (2.8, 0.45), (3.5, 0.95), (4.2, 0.55), (4.8, 0.4)], 3),
                'BACK': profile([(0, 0.4), (0.9, 0.62), (1.6, 1.25), (2.3, WH), (6.6, WH)], 4)}
        holes = [(2.1, -0.8, 1.9), (1.2, -1.8, 0.9), (-2.0, 1.1, 0.9)]
        door_mode = 'hang'
        spill = [((HX, 0, -0.9), (1.0, 0, -0.35), 1.8), ((HX, 0, 0.7), (1.0, 0, 0.0), 1.5), ((HX - 0.3, 0, -HZ), (0.6, 0, -1.0), 1.3)]
        patch_seed = 3
    else:
        tops = {'BACK': profile([(0, WH), (1.0, WH), (1.6, 1.3), (2.4, 0.6), (3.4, 0.45), (4.5, 0.85), (5.4, 0.5), (6.6, 0.35)], 6),
                'LEFT': profile([(0, 0.35), (0.7, 0.6), (1.4, 1.3), (2.1, WH), (4.8, WH)], 7)}
        holes = [(-1.1, -0.9, 1.5), (-1.6, 0.9, 1.2), (2.1, 0.6, 0.6)]
        door_mode = 'gone'
        spill = [((0.0, 0, -HZ), (-0.2, 0, -1.0), 2.2), ((-HX, 0, -HZ + 0.4), (-1.0, 0, -0.7), 1.2), ((2.0, 0, -HZ), (0.2, 0, -1.0), 1.5)]
        patch_seed = 9
    k.rng.seed(patch_seed)
    patches = make_patches(k, tops, 2)

    def brk(name, c):
        r = random.Random(int(c * 100) + sum(map(ord, name)) % 97 + seed)
        b = {}
        if r.random() < 0.55:
            b['noglass'] = True
        if r.random() < 0.4:
            b['sash'] = True
        if r.random() < 0.45:
            b['jamb'] = r.choice((-1, 1))
        if r.random() < 0.6:
            b['shutter'] = r.choice((-1, 1))
        return b

    build_walls(k, tops, patches, True, door_mode, brk)

    # stove and chimney: standing, sooted
    cx, cz = STOVE
    k.box('r:stove', (1.4, 1.2, 1.15), (cx, 0.0, cz), bevel=0.06, cell=0.5)
    k.box('t:plaster', (0.62, 3.75, 0.62), (cx, 1.2, cz), bevel=0.035, taper=0.88, tile=2.0, cell=0.8, tilt=0.05)
    k.box('r:brick', (0.66, 0.32, 0.66), (cx + 0.05, 4.83, cz), bevel=0.02)
    k.soot_pts += [(cx, 4.9, cz, 1.0, 0.5), (cx, 1.0, cz, 1.0, 0.3)]

    # thatched roof: charred, sagging, with a big hole over the collapsed side
    y0r = 2.0
    k.thatch_hip((0, 0), WX, WZ, y0r, 2.0, 3.2, over=0.4, thick=0.36, sag=0.32, holes=holes, seed=seed)
    for sx in (-1, 1):
        for z in (-1.6, -0.55, 0.55, 1.6):
            if any(math.hypot(sx * 1.6 - h[0], z * 0.4 - h[1]) < h[2] + 0.2 for h in holes) and k.r() < 0.5:
                continue
            k.beam('r:beam', (sx * (HX + 0.2), y0r - 0.05, z * 1.3), (sx * 0.8, y0r + 1.25, z * 0.3), 0.1, 0.1, 0.0)
    k.beam('r:beam', (-1.6, y0r + 1.3, 0), (1.6, y0r + 1.3, 0), 0.14, 0.12, 0.01)
    for h in holes:
        for dy in (0.3, 1.0, 2.0):
            k.soot_pts.append((h[0], y0r + dy, h[1], 2.6 + h[2], 1.0))
    k.soot_pts.append((HX if A else 0.0, 1.0, -0.9 if A else -HZ, 3.0, 0.7))

    # soot around every opening that is left, scorch at the foot of the collapse
    def decal(key, side, s_along, y, w, h, d=0.012):
        k.quad(key, side.W(s_along - w / 2, y, d), side.W(s_along + w / 2, y, d), side.W(s_along + w / 2, y + h, d), side.W(s_along - w / 2, y + h, d), up_hint=(side.out[0], 0, side.out[1]))
    for name, s in SIDES.items():
        for c, y0, w, h, kind in OPEN[name]:
            if name in tops and tops[name](c) < y0 + h + 0.12:
                continue
            decal('d:soot', s, c, y0 + 0.1, 1.7, 1.6)
            p = s.W(c, y0 + h, 0.0)
            k.soot_pts.append((p[0], p[1], p[2], 1.1, 0.8))
    decal('d:stain', FRONT := SIDES['FRONT'], 0.9, 0.5, 1.6, 0.9)
    decal('d:crack', FRONT, 6.0, 0.7, 0.7, 1.3)
    cs = SIDES['RIGHT' if A else 'BACK']
    decal('d:scorch', cs, cs.L * 0.55, 0.1, 3.4, 1.9)

    # --- rubble: rigid-body drop, seeded
    stat = wall_statics(tops) + [(STOVE[0] - 0.7, STOVE[0] + 0.7, 0, 1.2, STOVE[1] - 0.58, STOVE[1] + 0.58),
                                 (STOVE[0] - 0.31, STOVE[0] + 0.31, 1.2, 2.2, STOVE[1] - 0.31, STOVE[1] + 0.31),
                                 (-HX + 0.3, HX - 0.3, 0.0, 0.08, -HZ + 0.3, HZ - 0.3)]
    dr = Dropper(rng, stat)
    for sp in spill:
        reg = spill_region(rng, *sp, dmin=0.45, dspan=1.35)
        for _ in range(11):
            dr.add('box', rng.choice(CLAY_KEYS), chunk_clay(rng, rng.random() < 0.45), reg)
        for _ in range(3):
            dr.add('box', 't:plaster', (rng.uniform(0.35, 0.6), 0.05, rng.uniform(0.25, 0.4)), reg)
        for _ in range(2):
            dr.add('box', 'r:wattle', (rng.uniform(0.7, 1.1), 0.05, rng.uniform(0.35, 0.6)), reg, mass=500)
        for _ in range(3):
            dr.add('blob', 'r:char' if rng.random() < 0.55 else 't:thatch', (rng.uniform(0.5, 0.9), 0.22, rng.uniform(0.4, 0.7)), reg, mass=150)
        for _ in range(2):
            dr.add('beam', 'r:beam', (rng.uniform(1.4, 2.6), 0.11, 0.12), reg, mass=600)
        dr.add('box', 'r:plank', (rng.uniform(0.9, 1.5), 0.035, 0.16), reg, mass=600)
    for _ in range(10):
        dr.add('box', rng.choice(CLAY_KEYS), chunk_clay(rng), inside_region(rng))
    for _ in range(3):
        dr.add('beam', 'r:char', (rng.uniform(1.6, 2.7), 0.12, 0.14), inside_region(rng, 0.8, 1.7, 0.35), mass=600)
    for _ in range(4):
        dr.add('box', 'r:plank_dark', (rng.uniform(0.9, 1.6), 0.035, 0.17), inside_region(rng, 0.6, 1.6), mass=600)
    for _ in range(4):
        dr.add('blob', 'r:char' if rng.random() < 0.5 else 't:thatch', (0.7, 0.24, 0.5), inside_region(rng, 0.5, 1.5), mass=150)
    if door_mode == 'gone':
        s = SIDES['FRONT']
        p = s.W(2.9, 0, 1.1)
        dr.chunks.append(Chunk('box', 'r:plank_dark', (0.88, 0.07, 1.72), (p[0], 0.06, p[2]), (0, 0, 0)))
        dr.chunks[-1].pos = (p[0], 0.06, p[2])
    kept = simulate(stat, dr.chunks)
    print('rubble chunks', len(kept), 'of', len(dr.chunks))
    # the door leaf that fell (gone variant) leans on the step: rotate it a little so it reads as a door
    fill_chunk_geometry(k, kept)
    k.finalize(wobble=0.04)
    return k, [('smoke', (STOVE[0], 5.0, STOVE[1]))]


def build_burnt(variant):
    A = variant == 'A'
    seed = 31 if A else 47
    k = yk.Kit(seed=seed)
    rng = random.Random(seed * 5)
    if A:
        tops = {'FRONT': profile([(0, 0.35), (1.0, 0.9), (1.9, 0.08), (3.4, 0.08), (4.6, 0.4), (5.4, 0.08), (6.6, 0.7)], 1, 0.1, 0.08),
                'RIGHT': profile([(0, 0.9), (1.1, 0.3), (1.8, 0.08), (3.0, 0.08), (3.6, 0.9), (4.8, 1.1)], 2, 0.1, 0.08),
                'BACK': profile([(0, 1.1), (1.0, 1.7), (2.0, 1.2), (2.8, 0.3), (3.6, 0.08), (5.4, 0.08), (6.6, 0.5)], 3, 0.1, 0.08),
                'LEFT': profile([(0, 0.7), (0.9, 0.2), (1.8, 0.08), (3.4, 0.08), (4.0, 0.5), (4.8, 0.25)], 4, 0.1, 0.08)}
        posts = [(HX - 0.15, HZ - 0.15, 1.1), (-HX + 0.15, HZ - 0.15, 0.6), (-HX + 0.15, -HZ + 0.15, 1.5), (HX - 0.15, -HZ + 0.15, 0.0)]
        ch_top, ch_lean = 4.6, 0.09
    else:
        tops = {'FRONT': profile([(0, 0.08), (1.4, 0.5), (2.6, 0.08), (4.2, 0.08), (5.2, 0.95), (6.6, 0.3)], 5, 0.1, 0.08),
                'RIGHT': profile([(0, 0.3), (1.4, 0.08), (2.6, 0.08), (3.6, 0.6), (4.2, 1.25), (4.8, 0.4)], 6, 0.1, 0.08),
                'BACK': profile([(0, 0.2), (1.4, 0.7), (2.0, 0.08), (3.6, 0.08), (5.0, 0.9), (6.6, 1.35)], 7, 0.1, 0.08),
                'LEFT': profile([(0, 1.3), (0.8, 0.8), (1.8, 0.08), (3.4, 0.08), (4.0, 0.3), (4.8, 0.6)], 8, 0.1, 0.08)}
        posts = [(HX - 0.15, HZ - 0.15, 0.0), (-HX + 0.15, HZ - 0.15, 1.3), (-HX + 0.15, -HZ + 0.15, 0.5), (HX - 0.15, -HZ + 0.15, 1.0)]
        ch_top, ch_lean = 4.1, -0.07
    k.rng.seed(seed)
    patches = make_patches(k, tops, 2)
    build_walls(k, tops, patches, False, 'gone', lambda n, c: {}, burnt=True)

    # stove (whitewashed, sooted) and the brick chimney standing
    cx, cz = STOVE
    k.box('r:stove', (1.5, 1.35, 1.25), (cx, 0.0, cz), bevel=0.06, cell=0.5)
    k.box('t:plaster', (0.62, ch_top - 0.75 - 1.35, 0.62), (cx, 1.35, cz), bevel=0.035, taper=0.95, tile=2.0, cell=0.8, tilt=ch_lean * 0.4)
    k.box('r:brick', (0.6, 0.75, 0.6), (cx + ch_lean * 0.4, ch_top - 0.75, cz), bevel=0.02, taper=0.92, tilt=ch_lean * 0.6)
    k.box('r:brick', (0.38, 0.22, 0.3), (cx + ch_lean * 1.4, ch_top, cz + 0.12), bevel=0.02, yaw=15)   # broken crown
    k.soot_pts += [(cx, 1.4, cz, 1.6, 0.55), (cx, 3.0, cz, 1.6, 0.5), (cx, ch_top, cz, 1.4, 0.7), (0.0, 0.4, 0.0, 4.5, 0.65)]

    # corner posts: charred stubs of different height
    statics_posts = []
    for (px, pz, ph) in posts:
        if ph <= 0.05:
            continue
        lean = k.r(-0.07, 0.07)
        k.beam('r:char', (px, 0.0, pz), (px + lean, ph, pz + k.r(-0.05, 0.05)), 0.17, 0.17, 0.02)
        statics_posts.append((px - 0.1, px + 0.1, 0.0, ph, pz - 0.1, pz + 0.1))
        k.soot_pts.append((px, ph * 0.5, pz, 1.0, 0.5))

    # ground: ash over the footprint
    k.quad('d:scorch', (-HX - 0.5, 0.1, -HZ - 0.5), (HX + 0.5, 0.1, -HZ - 0.5), (HX + 0.5, 0.1, HZ + 0.5), (-HX - 0.5, 0.1, HZ + 0.5), up_hint=(0, 1, 0), tile=1.0)

    stat = wall_statics(tops) + statics_posts + [(cx - 0.75, cx + 0.75, 0, 1.35, cz - 0.63, cz + 0.63), (cx - 0.31, cx + 0.31, 1.35, 3.0, cz - 0.31, cz + 0.31),
                                                 (-HX + 0.3, HX - 0.3, 0.0, 0.1, -HZ + 0.3, HZ - 0.3)]
    dr = Dropper(rng, stat)
    for _ in range(11):   # charred beams that came down inside
        dr.add('beam', 'r:char', (rng.uniform(1.5, 3.2), rng.uniform(0.1, 0.15), rng.uniform(0.11, 0.16)), inside_region(rng, 0.7, 2.2, 0.3), mass=600)
    for _ in range(12):   # roof boards
        dr.add('box', 'r:char', (rng.uniform(0.8, 1.7), 0.035, rng.uniform(0.14, 0.2)), inside_region(rng, 0.6, 2.0, 0.3), mass=600)
    for _ in range(16):   # burnt thatch, collapsed flat
        dr.add('blob', 'r:char', (rng.uniform(0.6, 1.2), 0.16, rng.uniform(0.5, 0.9)), inside_region(rng, 0.4, 1.8, 0.3), mass=100)
    for _ in range(18):   # clay and plaster from the walls
        dr.add('box', rng.choice(CLAY_KEYS), chunk_clay(rng, rng.random() < 0.25), inside_region(rng, 0.4, 1.8, 0.3))
    for _ in range(5):
        dr.add('box', 'r:wattle', (rng.uniform(0.7, 1.1), 0.05, rng.uniform(0.35, 0.6)), inside_region(rng, 0.5, 1.6), mass=500)
    # chimney crown bricks and stove debris (the only bricks)
    reg = lambda: (cx + rng.uniform(-1.4, 1.4), rng.uniform(1.6, 2.6), cz + rng.uniform(0.9, 1.5) * rng.choice((-1, 1)))
    for _ in range(11):
        dr.add('box', 'r:brick', (0.22, 0.075, 0.1), reg, mass=1800)
    # a little rubble flung out beyond the walls on two sides
    for name in (('RIGHT', 'BACK') if A else ('FRONT', 'LEFT')):
        s = SIDES[name]
        mid = s.W(s.L * 0.5, 0, 0)
        reg = spill_region(rng, mid, (s.out[0], 0, s.out[1]), s.L * 0.4, 0.5, 1.5, 0.6, 1.8)
        for _ in range(5):
            dr.add('box', rng.choice(CLAY_KEYS), chunk_clay(rng), reg)
        dr.add('beam', 'r:char', (rng.uniform(1.4, 2.2), 0.11, 0.13), reg, mass=600)
        dr.add('blob', 'r:char', (0.7, 0.18, 0.5), reg, mass=100)
    kept = simulate(stat, dr.chunks)
    print('rubble chunks', len(kept), 'of', len(dr.chunks))
    fill_chunk_geometry(k, kept)
    k.finalize(wobble=0.04)
    return k, [('smoke', (cx + ch_lean * 1.4, ch_top + 0.3, cz))]


def main():
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    todo = [a for a in argv if a in ('damagedA', 'damagedB', 'burntA', 'burntB')] or ['damagedA', 'damagedB', 'burntA', 'burntB']
    shots = os.environ.get('YF_SHOTS', os.path.join(os.path.dirname(__file__), '..', '..', '..', 'Screenshots', 'Buildings'))
    os.makedirs(shots, exist_ok=True)
    for t in todo:
        st, v = t[:-1], t[-1]
        k, empties = build_damaged(v) if st == 'damaged' else build_burnt(v)
        name = ('RuinMazanka' if st == 'damaged' else 'BurntMazanka') + v
        k.export(name, folder='Buildings', extra_empties=empties)
        if '--preview' in argv:
            yk.person(-4.8, 3.6)
            yk.preview(os.path.join(shots, name), target=(0, 1.0, 0), views=('rts', 'closeB'))


if __name__ == '__main__':
    main()
