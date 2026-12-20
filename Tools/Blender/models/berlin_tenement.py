"""Berlin Wilhelmine tenement (Mietskaserne) from the kit: stucco facade, shopfront ground floor, cornice, window surrounds, balconies,
mansard (slate, dormers) or steep hip (clay tile) roofs, chimney stacks. NO flat roofs, no water tanks.
Four states from the same modules, same footprint (W x 10 m, front = +z):
  Intact     closed box, glass in the windows
  Damaged    roof burnt open (charred rafters), windows blown, soot above them, shell holes in the facade, one corner broken off, rubble spilling out
  Shell      facade standing in a ragged profile with nothing behind: wallpapered side walls, chimney breasts, hanging floor stubs, charred beams
  Collapsed  rubble mountain (rigid-body drop) with a wall stub and a chimney breast
Layouts: A (5 bays, 5 storeys, mansard), B (4 bays, 4 storeys, steep hip), C (6 bays, 5 storeys, mansard).
Run: Blender -b --python Tools/Blender/models/berlin_tenement.py -- [A_intact B_shell ...] [--preview]
Exports to Tools/Blender/staging/berlin (not Assets) until the previews are approved.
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

STAGE = os.path.normpath(os.path.join(os.path.dirname(__file__), '..', 'staging', 'berlin'))
os.makedirs(STAGE, exist_ok=True)
os.environ.setdefault('YF_EXPORT_DIR', STAGE)
os.environ.setdefault('YF_FLIPX', '1')

T = 0.45                 # wall thickness (stucco over brick)
H0, HF = 3.9, 3.2        # ground storey, upper storeys
BAY = 3.2
D = 10.0
LAYOUTS = {
    'A': dict(bays=5, floors=5, roof='mansard', tone='beige'),
    'B': dict(bays=4, floors=4, roof='hip', tone='grey'),
    'C': dict(bays=6, floors=5, roof='mansard', tone='ochre'),
}
TONES = {'A': ['beige', 'grey', 'soot', 'ochre'], 'B': ['grey', 'beige', 'ochre', 'soot'], 'C': ['ochre', 'beige', 'soot', 'grey']}


def hsh(a, b, k=0):
    return ((int(a * 13.7) * 73856093) ^ (int(b * 17.3) * 19349663) ^ (k * 83492791)) % 1000 / 1000.0


def gtrans(M):
    def fn(v):
        q = M @ lib.pt(*v)
        return (q.x, q.z, -q.y)
    return fn


def swing(pivot, axis, deg):
    p = lib.pt(*pivot)
    a = lib.pt(*axis).normalized()
    return Matrix.Translation(p) @ Matrix.Rotation(math.radians(deg), 4, a) @ Matrix.Translation(-p)


def profile(pts, seed, jag=0.35, floor=0.3):
    """Piecewise-linear wall-top height along the wall with deterministic jaggedness."""
    def fn(x):
        for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
            if x0 <= x <= x1:
                t = (x - x0) / max(1e-6, x1 - x0)
                h = y0 + (y1 - y0) * t
                return max(floor, h + (hsh(round(x * 2.5), seed) - 0.5) * 2 * jag)
        return max(floor, pts[-1][1])
    return fn


# ------------------------------------------------------------------ roof surfaces
def surf(k, quad, key, hint, hole=None, cell=0.9, tile=None):
    """Bilinear grid over four game-space corners; cells whose centre satisfies hole(centre) are left out (burnt roof)."""
    p0, p1, p2, p3 = quad
    n1 = max(1, round((Vector(p1) - Vector(p0)).length / cell))
    n2 = max(1, round((Vector(p3) - Vector(p0)).length / cell))

    def P(a, b):
        return tuple(p0[i] * (1 - a) * (1 - b) + p1[i] * a * (1 - b) + p2[i] * a * b + p3[i] * (1 - a) * b for i in range(3))
    verts, faces, idx = [], [], {}

    def vid(i, j):
        if (i, j) not in idx:
            idx[(i, j)] = len(verts)
            verts.append(P(i / n1, j / n2))
        return idx[(i, j)]
    for j in range(n2):
        for i in range(n1):
            if hole and hole(P((i + 0.5) / n1, (j + 0.5) / n2)):
                continue
            faces.append((vid(i, j), vid(i + 1, j), vid(i + 1, j + 1), vid(i, j + 1)))
    if faces:
        k._commit(verts, faces, key, tile, 0.0, closed=False, up_hint=lib.pt(*hint))


def tri(k, a, b, c, key, hint, tile=None):
    k._commit([a, b, c], [(0, 1, 2)], key, tile, 0.0, closed=False, up_hint=lib.pt(*hint))


class Roof:
    """Mansard (steep slate lower slope + shallow deck) or steep hip (clay). Holds the geometry other parts need (dormer placement, chimneys, rafters)."""

    def __init__(self, W, y0, kind):
        self.W, self.y0, self.kind = W, y0, kind
        self.ex, self.ez = W / 2 + 0.35, D / 2 + 0.35
        if kind == 'mansard':
            self.y1 = y0 + 2.8
            self.bx, self.bz = self.ex - 1.9, self.ez - 1.9
            self.y2 = self.y1 + 1.3
            self.rl = max(0.5, self.bx - self.bz)
        else:
            self.y1 = y0 + 4.7
            self.bx, self.bz = self.ex - self.ez, 0.0
            self.y2 = self.y1
            self.rl = self.bx
            self.bx = self.rl

    def zslope(self, y):
        """Front slope plane z at height y (lower slope / hip)."""
        t = (y - self.y0) / (self.y1 - self.y0)
        return self.ez - t * (self.ez - self.bz)

    def build(self, k, hole=None, missing=lambda p: False, soffit=True):
        ex, ez, y0, y1, y2 = self.ex, self.ez, self.y0, self.y1, self.y2
        h = (lambda p: (hole(p) if hole else False) or missing(p))
        if self.kind == 'mansard':
            bx, bz = self.bx, self.bz
            # lower slopes (slate): front, back, right, left
            surf(k, [(-ex, y0, ez), (ex, y0, ez), (bx, y1, bz), (-bx, y1, bz)], 't:slate', (0, 0.6, 0.8), h)
            surf(k, [(ex, y0, -ez), (-ex, y0, -ez), (-bx, y1, -bz), (bx, y1, -bz)], 't:slate', (0, 0.6, -0.8), h)
            surf(k, [(ex, y0, ez), (ex, y0, -ez), (bx, y1, -bz), (bx, y1, bz)], 't:slate', (0.8, 0.6, 0), h)
            surf(k, [(-ex, y0, -ez), (-ex, y0, ez), (-bx, y1, bz), (-bx, y1, -bz)], 't:slate', (-0.8, 0.6, 0), h)
            # deck (shallow hip)
            rl = self.rl
            surf(k, [(-bx, y1, bz), (bx, y1, bz), (rl, y2, 0), (-rl, y2, 0)], 't:slate', (0, 1, 0.3), h, cell=1.2)
            surf(k, [(bx, y1, -bz), (-bx, y1, -bz), (-rl, y2, 0), (rl, y2, 0)], 't:slate', (0, 1, -0.3), h, cell=1.2)
            if not h((bx, y1, 0)):
                tri(k, (bx, y1, bz), (bx, y1, -bz), (rl, y2, 0), 't:slate', (0.3, 1, 0))
            if not h((-bx, y1, 0)):
                tri(k, (-bx, y1, -bz), (-bx, y1, bz), (-rl, y2, 0), 't:slate', (-0.3, 1, 0))
            k.box('u:zinc', (2 * rl + 0.3, 0.16, 0.3), (0, y2 - 0.05, 0), bevel=0.03)            # ridge
            # zinc break line between slopes
            for sg in (-1, 1):
                k.box('u:zinc', (2 * bx + 0.2, 0.12, 0.22), (0, y1 - 0.06, sg * bz), bevel=0.02)
        else:
            rl = self.rl
            surf(k, [(-ex, y0, ez), (ex, y0, ez), (rl, y1, 0), (-rl, y1, 0)], 't:clayroof', (0, 0.8, 0.6), h, cell=1.0)
            surf(k, [(ex, y0, -ez), (-ex, y0, -ez), (-rl, y1, 0), (rl, y1, 0)], 't:clayroof', (0, 0.8, -0.6), h, cell=1.0)
            tri_ok = lambda x: not h((x, (y0 + y1) / 2, 0))
            surf(k, [(ex, y0, ez), (ex, y0, -ez), (rl, y1, 0), (rl, y1, 0.001)], 't:clayroof', (0.6, 0.8, 0), h, cell=1.0)
            surf(k, [(-ex, y0, -ez), (-ex, y0, ez), (-rl, y1, 0.001), (-rl, y1, 0)], 't:clayroof', (-0.6, 0.8, 0), h, cell=1.0)
            k.box('u:zinc', (2 * rl + 0.4, 0.2, 0.34), (0, y1 - 0.08, 0), bevel=0.03)
            for sg in (-1, 1):   # hip ridges
                for sz in (-1, 1):
                    k.beam('u:zinc', (sg * ex, y0, sz * ez), (sg * rl, y1, 0), 0.2, 0.1, 0.01)
        # soffit under the eaves
        for sg in ((-1, 1) if soffit else ()):
            k.box('u:stucco_trim', (self.W + 0.8, 0.12, 0.6), (0, y0 - 0.14, sg * (D / 2 + 0.3)), bevel=0.01)
            k.box('u:stucco_trim', (0.6, 0.12, D + 0.8), (sg * (self.W / 2 + 0.3), y0 - 0.14, 0), bevel=0.01)

    def rafters(self, k, centres, rng):
        """Charred rafters across burnt-out areas: (x, z, radius)."""
        for (cx, cz, r) in centres:
            for sg in (-1, 1):
                if (sg * cz) < -r:
                    continue
                for x in [cx - r + 0.4 + i * 0.7 for i in range(int(2 * r / 0.7))]:
                    if abs(x) > self.ex - 0.2:
                        continue
                    if rng.random() < 0.22:
                        continue
                    a = (x, self.y0 - 0.05, sg * self.ez)
                    b = (x, self.y1, sg * self.bz)
                    f = rng.uniform(0.35, 1.0)
                    bb = tuple(a[i] + (b[i] - a[i]) * f for i in range(3))
                    k.beam('u:char', a, bb, 0.1, 0.18, 0.01)
                    if f > 0.9 and self.kind == 'mansard':
                        k.beam('u:char', b, (x, self.y2, 0), 0.1, 0.16, 0.01)


def dormer(k, cx, z_front, y_base, roof, soot=False, broken=False, rng=None):
    """Gabled dormer on the lower slope, facing +z (sign handled by caller through mirror = False only for the front)."""
    w, h = 1.5, 1.75
    zf = z_front
    zb = roof.zslope(y_base + h) - 0.05
    # cheeks and body (zinc), front wall with opening
    for sx in (-1, 1):
        k.quad('u:zinc', (cx + sx * w / 2, y_base, zf), (cx + sx * w / 2, y_base, zb), (cx + sx * w / 2, y_base + h, zb), (cx + sx * w / 2, y_base + h, zf), up_hint=(sx, 0, 0))
    front = Side((cx - w / 2, zf), (cx + w / 2, zf), (0, 1))
    k.wall(lambda x, y: 'u:zinc', front.a, front.b, h, front.out, cell=0.4, openings=[(w / 2, 0.45, 0.78, 1.0)], top_fn=None)
    if not broken:
        g0, g1 = front.W(w / 2 - 0.39, 0.45 + y_base, -0.12), front.W(w / 2 + 0.39, 0.45 + y_base, -0.12)
        k.quad('u:glass', (g0[0], g0[1], g0[2]), (g1[0], g1[1], g1[2]), (g1[0], g1[1] + 1.0, g1[2]), (g0[0], g0[1] + 1.0, g0[2]), up_hint=(0, 0, 1))
    k.box('u:frame_white', (0.98, 0.1, 0.07), (cx, y_base + 1.45, zf + 0.02), bevel=0.01)
    k.box('u:frame_white', (0.1, 1.1, 0.07), (cx - 0.44, y_base + 0.4, zf + 0.02), bevel=0.01)
    k.box('u:frame_white', (0.1, 1.1, 0.07), (cx + 0.44, y_base + 0.4, zf + 0.02), bevel=0.01)
    # gable roof (front triangle + two slopes)
    ridge = y_base + h + 0.8
    k._commit([(cx - w / 2 - 0.1, y_base + h, zf), (cx + w / 2 + 0.1, y_base + h, zf), (cx, ridge, zf)], [(0, 1, 2)], 'u:zinc', None, 0.0, closed=False, up_hint=lib.pt(0, 0, 1))
    for sx in (-1, 1):
        k.quad('u:zinc', (cx + sx * (w / 2 + 0.1), y_base + h, zf + 0.12), (cx, ridge, zf + 0.12), (cx, ridge, zb), (cx + sx * (w / 2 + 0.1), y_base + h, zb), up_hint=(sx * 0.5, 1, 0))
    k.box('u:stucco_trim', (w + 0.3, 0.14, 0.14), (cx, y_base + h, zf + 0.07), bevel=0.01)


def chimney(k, x, z, y_base, h, rng, w=0.9, d=0.7):
    k.box('u:brick', (w, h, d), (x, y_base, z), bevel=0.03)
    k.box('u:concrete', (w + 0.16, 0.14, d + 0.16), (x, y_base + h, z), bevel=0.02)
    for sx in (-1, 1):
        k.box('u:iron', (0.2, 0.32, 0.2), (x + sx * w * 0.22, y_base + h + 0.14, z), bevel=0.01)   # chimney pots


# ------------------------------------------------------------------ facade parts
def window(k, s, c, y0, w, h, kind, state, burnt, intact_glass, rng, deco=True, pediment=False, floor=1):
    """Opening decoration: reveal, glazing (intact), frame, surround (lintel, sill, side pilaster strips)."""
    k.reveal('u:stucco_trim', s.a, (s.u[0], s.u[1], s.L), (c, y0, w, h), T, s.out)
    if intact_glass and kind != 'void':
        g0, g1 = s.W(c - w / 2, y0, -0.3), s.W(c + w / 2, y0, -0.3)
        k.quad('u:glass', g0, g1, (g1[0], y0 + h, g1[2]), (g0[0], y0 + h, g0[2]), up_hint=(s.out[0], 0, s.out[1]))
        k.box('u:frame_white', (0.05, h, 0.05), s.W(c, y0, -0.26), yaw=s.yaw, bevel=0.0)
        k.box('u:frame_white', (w, 0.05, 0.05), s.W(c, y0 + h * 0.68, -0.26), yaw=s.yaw, bevel=0.0)
        k.box('u:frame_white', (w + 0.12, 0.07, 0.08), s.W(c, y0 + 0.0, -0.22), yaw=s.yaw, bevel=0.0)
    elif kind != 'void' and not burnt:
        # blown window: frame splinters remain
        if rng.random() < 0.7:
            k.box('u:frame_white', (0.05, h * rng.uniform(0.5, 1.0), 0.05), s.W(c + rng.uniform(-0.2, 0.2), y0, -0.26), yaw=s.yaw, bevel=0.0)
        if rng.random() < 0.5:
            k.box('u:char', (w * rng.uniform(0.4, 0.9), 0.05, 0.05), s.W(c, y0 + h * 0.68, -0.26), yaw=s.yaw, bevel=0.0)
    if not deco:
        return
    fw = 0.22
    top = y0 + h
    # surround: side strips, lintel (with a pediment on the first floor), sill
    k.box('u:stucco_trim', (fw, h + 0.04, 0.14), s.W(c - w / 2 - fw / 2 + 0.02, y0, 0.07), yaw=s.yaw, bevel=0.0)
    k.box('u:stucco_trim', (fw, h + 0.04, 0.14), s.W(c + w / 2 + fw / 2 - 0.02, y0, 0.07), yaw=s.yaw, bevel=0.0)
    k.box('u:stucco_trim', (w + 2 * fw + 0.1, 0.24, 0.2), s.W(c, top, 0.1), yaw=s.yaw, bevel=0.0)
    if pediment:
        k.box('u:stucco_trim', (w + 2 * fw + 0.3, 0.38, 0.2), s.W(c, top + 0.24, 0.1), yaw=s.yaw, bevel=0.0, taper=0.25)
    k.box('u:stucco_trim', (w + 2 * fw + 0.2, 0.12, 0.26), s.W(c, y0 - 0.12, 0.13), yaw=s.yaw, bevel=0.0)


def balcony(k, s, c, yf, w, rng, damaged=False):
    """Cantilever slab on corbels with an iron railing on three sides."""
    dep = 0.95
    k.box('u:stucco_trim', (w + 0.5, 0.18, dep), s.W(c, yf - 0.18, dep / 2 - 0.05), yaw=s.yaw, bevel=0.0)
    for sx in (-0.55, 0.55):
        k.box('u:stucco_trim', (0.26, 0.5, 0.5), s.W(c + sx * w * 0.5 * 1.7, yf - 0.68, 0.3), yaw=s.yaw, bevel=0.0, taper=0.5)
    hy = yf + 0.95
    pts = [(-w / 2 - 0.2, 0.0), (-w / 2 - 0.2, dep - 0.1), (w / 2 + 0.2, dep - 0.1), (w / 2 + 0.2, 0.0)]
    for (a, b) in zip(pts, pts[1:]):
        pa, pb = s.W(c + a[0], yf, a[1] - 0.05), s.W(c + b[0], yf, b[1] - 0.05)
        k.beam('u:iron', (pa[0], hy, pa[2]), (pb[0], hy, pb[2]), 0.06, 0.06, 0.0)
        k.beam('u:iron', (pa[0], yf + 0.08, pa[2]), (pb[0], yf + 0.08, pb[2]), 0.05, 0.05, 0.0)
        L = math.hypot(pb[0] - pa[0], pb[2] - pa[2])
        n = max(2, int(L / 0.24))
        for i in range(1, n):
            t = i / n
            q = (pa[0] + (pb[0] - pa[0]) * t, pa[2] + (pb[2] - pa[2]) * t)
            if damaged and rng.random() < 0.2:
                continue
            k.beam('u:iron', (q[0], yf + 0.08, q[1]), (q[0], hy, q[1]), 0.022, 0.022, 0.0)
    for (a, b) in pts:
        p = s.W(c + a, yf, b - 0.05)
        k.beam('u:iron', (p[0], yf, p[2]), (p[0], hy + 0.1, p[2]), 0.07, 0.07, 0.0)


# ------------------------------------------------------------------ rigid-body rubble
class Chunk:
    def __init__(self, kind, key, size, pos, rot, mass):
        self.kind, self.key, self.size, self.pos, self.rot = kind, key, size, pos, rot
        self.mass = max(0.2, size[0] * size[1] * size[2] * mass)
        self.M = None
        self.rad = 0.5 * math.sqrt(sum(v * v for v in size)) * 0.85


def simulate(statics, chunks, frames=170, bounds=(9.5, 8.0)):
    """Drops chunks onto static AABBs (x0, x1, y0, y1, z0, z1 in game space); returns the settled ones."""
    scn = bpy.context.scene
    if scn.rigidbody_world:
        bpy.ops.rigidbody.world_remove()
    bpy.ops.rigidbody.world_add()
    rbw = scn.rigidbody_world
    rbw.point_cache.frame_start, rbw.point_cache.frame_end = 1, frames + 4
    rbw.substeps_per_frame, rbw.solver_iterations = 20, 40
    scn.frame_start, scn.frame_end = 1, frames + 4
    coll = bpy.data.collections.new('Sim')
    scn.collection.children.link(coll)
    rbw.collection = coll
    made = []

    def proxy(name, size, centre, euler=(0, 0, 0), passive=False, mass=1.0):
        w, h, d = size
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
        rb.friction = 0.9
        rb.restitution = 0.02
        if not passive:
            rb.mass = mass
            rb.linear_damping = 0.2
            rb.angular_damping = 0.55
        made.append(ob)
        return ob

    proxy('ground', (80, 1, 80), (0, -0.5, 0), passive=True)
    for i, (x0, x1, y0, y1, z0, z1) in enumerate(statics):
        proxy('s%d' % i, (x1 - x0, y1 - y0, z1 - z0), ((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), passive=True)
    obs = [proxy('c%d' % i, c.size, c.pos, tuple(math.radians(a) for a in c.rot), mass=c.mass) for i, c in enumerate(chunks)]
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
    bx, bz = bounds
    return [c for c in chunks if c.M is not None and -0.12 < c.M.translation.z < 14 and abs(c.M.translation.x) < bx + 4 and abs(c.M.translation.y) < bz + 3]


class Dropper:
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

    def add(self, kind, key, size, region, tries=60, mass=800.0):
        for _ in range(tries):
            pos = region()
            rot = (self.rng.uniform(0, 360), self.rng.uniform(0, 360), self.rng.uniform(0, 360))
            c = Chunk(kind, key, size, pos, rot, mass)
            if self.free(pos, c.rad):
                self.chunks.append(c)
                return c
        return None


RUBBLE_BEVEL = False


def rubble_geometry(k, chunks):
    for c in chunks:
        k.tmat = gtrans(c.M)
        w, h, d = c.size
        if c.kind == 'box':
            lump = c.key in ('t:stucco_grey', 't:stucco_beige', 't:stucco_ochre', 't:stucco_soot', 'u:rubble', 't:brick') and min(w, h, d) > 0.07
            k.box(c.key, (w, h, d), (0, -h / 2, 0), bevel=(min(0.03, h * 0.25, w * 0.2, d * 0.2) if (min(w, h, d) > 0.1 and RUBBLE_BEVEL) else 0.0),
                  taper=k.r(0.5, 0.92) if lump else 1.0, tilt=k.r(-0.4, 0.4) * w * 0.25 if lump else 0.0)
        elif c.kind == 'beam':
            k.beam(c.key, (-w / 2, 0, 0), (w / 2, 0, 0), d, h, 0.012)
        elif c.kind == 'blob':
            k.blob(c.key, (0, 0, 0), (w / 2, h / 2, d / 2), seg=6, rings=3, jitter=0.25)
    k.tmat = None


def rubble_set(rng, tone, region_fn, n_brick=40, n_stucco=26, n_tile=10, n_beam=8, n_furn=5, n_slab=3):
    keys = ['t:stucco_' + tone] * 3 + ['t:stucco_soot']
    out = []
    for _ in range(n_brick):
        out.append(('box', 't:brick', (rng.uniform(0.5, 1.0), rng.uniform(0.3, 0.55), rng.uniform(0.35, 0.6)), 900.0))
    for _ in range(n_stucco):
        out.append(('box', rng.choice(keys), (rng.uniform(0.5, 1.1), rng.uniform(0.12, 0.3), rng.uniform(0.4, 0.8)), 700.0))
    for _ in range(n_tile):
        out.append(('blob', rng.choice(['t:slate', 't:clayroof']), (rng.uniform(0.7, 1.2), 0.2, rng.uniform(0.5, 0.9)), 150.0))
    for _ in range(n_beam):
        out.append(('beam', rng.choice(['u:char', 'u:beam', 'u:char']), (rng.uniform(1.8, 3.6), 0.16, 0.2), 600.0))
    for _ in range(n_furn):
        out.append(('box', rng.choice(['u:dark_wood', 'u:plank_dark', 'u:iron', 'u:tile_kitchen']), (rng.uniform(0.7, 1.6), rng.uniform(0.35, 0.9), rng.uniform(0.4, 0.8)), 250.0))
    for _ in range(n_slab):
        out.append(('box', 'u:plank_dark', (rng.uniform(1.4, 2.4), 0.12, rng.uniform(0.7, 1.2)), 600.0))
    return out


# ------------------------------------------------------------------ the building
def build(layout, state, tone=None, seed=1, gf=0):
    cfg = LAYOUTS[layout]
    nb, floors = cfg['bays'], cfg['floors']
    W = nb * BAY
    tone = tone or 'beige'      # geometry is keyed beige; the other facade colours are material swaps in Unity (YF_StuccoBeige -> Grey/Ochre/Soot)
    rng = random.Random(hash((layout, state, tone, seed)) & 0xffffff)
    k = yk.Kit(seed=seed + ord(layout) + {'intact': 0, 'damaged': 10, 'shell': 20, 'collapsed': 30}[state])
    Hc = H0 + (floors - 1) * HF
    fy = [0.0] + [H0 + i * HF for i in range(floors - 1)]            # floor level of storey i
    ruined = state != 'intact'
    stucco = 't:stucco_' + tone
    HX, HZ = W / 2, D / 2

    FRONT = Side((-HX, HZ), (HX, HZ), (0, 1))
    RIGHT = Side((HX, HZ), (HX, -HZ), (1, 0))
    BACK = Side((HX, -HZ), (-HX, -HZ), (0, -1))
    LEFT = Side((-HX, -HZ), (-HX, HZ), (-1, 0))
    SIDES = {'FRONT': FRONT, 'RIGHT': RIGHT, 'BACK': BACK, 'LEFT': LEFT}

    # ---- openings: (centre, y0, w, h, kind)
    OPS = {n: [] for n in SIDES}
    bal_bays = {2: [1, nb - 2]}
    if nb % 2 == 1:
        bal_bays[1] = [nb // 2]
    for i in range(nb):
        c = BAY * (i + 0.5)
        gate_i = nb // 2
        door_i = {0: nb // 2, 1: (nb // 2 - 2) if nb // 2 - 2 >= 0 else nb - 1, 2: (nb // 2 + 1) % nb}[gf]
        if gf == 1 and i == gate_i:
            OPS['FRONT'].append((c, 0.0, 2.6, 3.3, 'gate'))
        elif i == door_i:
            OPS['FRONT'].append((c, 0.0, 1.7, 2.9, 'door'))
        else:
            OPS['FRONT'].append((c, 0.55, BAY - 0.75, 2.9, 'shutter' if gf == 2 else 'shop'))
        for f in range(1, floors):
            y0 = fy[f] + 0.85
            h = 2.3 if f == 1 else 2.1
            if f in bal_bays and i in bal_bays[f]:
                OPS['FRONT'].append((c, fy[f] + 0.04, 1.3, 2.3, 'balcony'))
            else:
                OPS['FRONT'].append((c, y0, 1.25, h, 'win'))
        # back (courtyard side): plainer, smaller
        cb = W - c
        if i == 0:
            OPS['BACK'].append((cb, 0.0, 1.1, 2.3, 'door'))
        else:
            OPS['BACK'].append((cb, 0.9, 0.9, 1.4, 'win'))
        for f in range(1, floors):
            OPS['BACK'].append((cb, fy[f] + 0.9, 1.1, 1.7, 'win'))

    # ---- state parameters
    burnt_win = {}
    tops = {}
    holes = []          # (side, c, y0, w, h) extra wall openings: shell hits
    roof_holes = []     # (x, z, r) burnt out areas of the roof
    corner_cut = None
    if ruined:
        burnt_win = {(c, y0): rng.random() < (0.55 if state == 'damaged' else 0.65) for (c, y0, w, h, kd) in OPS['FRONT']}
    if state == 'damaged':
        # shell hits in the facade: two jagged double-rects
        hc1, hc2 = BAY * (1.5 if nb > 4 else 1.0) + 0.4, W - BAY * 1.6
        holes += [('FRONT', hc1, fy[2] + 0.2, 1.9, 1.8), ('FRONT', hc1 + 0.7, fy[2] + 1.3, 1.1, 1.6), ('FRONT', hc2, fy[3] + 0.3, 1.6, 1.5), ('FRONT', hc2 - 0.5, fy[3] - 0.5, 1.0, 1.2)]
        # right-hand corner broken off from the 4th floor up (front end of the right wall slopes down)
        cx0 = W - BAY * 1.3
        tops['FRONT'] = (lambda x: Hc if x < cx0 else max(fy[floors - 2] + 0.2, Hc - (x - cx0) / (W - cx0) * (Hc - fy[floors - 2]) * 1.0 - 0.6 * hsh(round(x * 2.5), 3)))
        tops['RIGHT'] = (lambda x: max(fy[floors - 2] + 0.2, fy[floors - 2] + 0.2 + (x / D) * (Hc - fy[floors - 2] - 0.2) * 0.0 + (Hc - fy[floors - 2]) * (1 - min(1.0, x / (D * 0.55))) * 0.0 + (Hc - fy[floors - 2]) * max(0.0, (x - D * 0.45) / (D * 0.55)))) if False else None
        tops = {k_: v for k_, v in tops.items() if v}
        roof_holes = [(-W * 0.12, 0.0, 4.6), (W * 0.32, 0.0, 3.0)]
    elif state == 'shell':
        top_front = profile([(0, Hc), (W * 0.18, Hc - 0.3), (W * 0.3, fy[floors - 2] + 1.2), (W * 0.46, Hc - 1.0), (W * 0.58, fy[3] + 1.0), (W * 0.74, Hc), (W * 0.88, fy[floors - 2] + 0.6), (W, fy[floors - 2] - 1.4)], 11, 0.5)
        tops['FRONT'] = top_front
        tops['RIGHT'] = profile([(0, fy[floors - 2] - 1.4), (D * 0.35, fy[3] - 0.4), (D * 0.7, fy[2] + 0.9), (D, fy[2] - 0.6)], 12, 0.6)
        tops['BACK'] = profile([(0, fy[2] + 0.9), (W * 0.2, fy[3] + 1.5), (W * 0.45, fy[2] - 0.2), (W * 0.7, fy[3] - 0.4), (W, fy[2] + 1.2)], 13, 0.6)
        tops['LEFT'] = profile([(0, fy[2] + 1.2), (D * 0.4, fy[3] + 1.6), (D * 0.75, Hc - 1.8), (D, Hc - 0.4)], 14, 0.5)
    elif state == 'collapsed':
        tops['FRONT'] = profile([(0, 7.4), (2.0, 6.2), (3.6, 3.4), (4.8, 1.4)], 21, 0.4)
        tops['LEFT'] = profile([(0, 1.2), (3.0, 2.6), (D - 0.5, 5.6), (D, 6.4)], 22, 0.4)
        tops['BACK'] = profile([(0, 0.7), (W * 0.3, 1.3), (W * 0.6, 0.6), (W, 1.4)], 23, 0.3)
        tops['RIGHT'] = profile([(0, 1.2), (D * 0.5, 0.6), (D, 0.8)], 24, 0.25)
    ragged = state in ('shell', 'collapsed', 'damaged')

    def wall_key(sname):
        sw = {'FRONT': FRONT, 'RIGHT': RIGHT, 'BACK': BACK, 'LEFT': LEFT}[sname]

        def fn(x, y):
            if y < 0.55 and sname == 'FRONT':
                return 'u:concrete'
            if y < H0 - 0.05 and sname == 'FRONT':
                return 't:stucco_grey' if tone != 'soot' else 't:stucco_soot'
            return stucco
        return fn

    def interior_key(sname):
        def fn(x, y):
            if y < H0 - 0.05:
                return 'u:plaster_int'
            f = max(1, min(floors - 1, 1 + int((y - H0) // HF)))
            if f == 1 and 2.0 < x < 4.4 and sname in ('LEFT', 'RIGHT') and (y - H0) < 2.2:
                return 'u:tile_kitchen'
            return ('u:paper_a', 'u:paper_b', 'u:paper_c')[(f + (1 if sname in ('LEFT', 'BACK') else 0)) % 3]
        return fn

    all_open = {n: list(OPS[n]) for n in SIDES}
    extra = {n: [] for n in SIDES}
    for (sn, c, y0, w, h) in holes:
        extra[sn].append((c, y0, w, h))

    # ---- walls
    for sname, s in SIDES.items():
        ops = [(c, y0, w, h) for c, y0, w, h, kd in all_open[sname]]
        top = tops.get(sname)
        if state == 'collapsed':
            ops = [o for o in ops if top and o[1] + o[3] < top(o[0]) - 0.3] if top else []
        k.wall(wall_key(sname), s.a, s.b, Hc, s.out, cell=1.4, openings=ops + extra[sname], top_fn=top, yticks=(0.55, H0), cap=T if (ragged and top) else 0.0, cap_key='t:brick')
        if ruined:
            inner = Side((s.a[0] - s.out[0] * T, s.a[1] - s.out[1] * T), (s.b[0] - s.out[0] * T, s.b[1] - s.out[1] * T), (-s.out[0], -s.out[1]))
            k.wall(interior_key(sname), inner.a, inner.b, Hc, inner.out, cell=1.8, openings=ops + extra[sname], top_fn=top, tile=2.0)
        for (c, y0, w, h, kd) in all_open[sname]:
            if (c, y0, w, h) not in ops:
                continue
            if top and y0 + h > top(c) + 0.2:
                continue
            if sname == 'FRONT':
                if kd in ('shop', 'door', 'gate', 'shutter'):
                    shopfront(k, s, c, y0, w, h, kd, state, rng)
                else:
                    bw = burnt_win.get((c, y0), False)
                    window(k, s, c, y0, w, h, kd, state, bw, intact_glass=not ruined, rng=rng, pediment=(kd == 'win' and y0 < fy[2] and state == 'intact'))
                    if ruined and bw and y0 + h < (top(c) if top else Hc) - 0.5:
                        k.quad('d:soot', s.W(c - 1.0, y0 + h + 0.05, 0.03), s.W(c + 1.0, y0 + h + 0.05, 0.03), s.W(c + 0.75, y0 + h + 2.7, 0.03), s.W(c - 0.75, y0 + h + 2.7, 0.03), up_hint=(0, 0, 1))
            else:
                window(k, s, c, y0, w, h, kd, state, False, intact_glass=not ruined, rng=rng, deco=(sname in ('FRONT',) and kd != 'stair'))
        for (c, y0, w, h) in extra[sname]:
            k.reveal('t:brick', s.a, (s.u[0], s.u[1], s.L), (c, y0, w, h), T, s.out)

    # ---- facade ornament (only where the facade stands)
    ftop = tops.get('FRONT')
    for sg in (-1, 1):   # corner quoins
        qx = sg * (W / 2 - 0.3)
        hq = Hc if not ftop else min(Hc, ftop(W / 2 + qx))
        k.box('u:stucco_trim', (0.6, max(0.3, hq - 0.3), 0.26), (qx, 0.3, HZ), bevel=0.012)
    if state in ('intact', 'damaged'):
        k.box('u:stucco_trim', (W + 0.2, 0.36, 0.3), (0, H0 - 0.22, HZ + 0.03), bevel=0.012)
        for f in range(2, floors):
            k.box('u:stucco_trim', (W + 0.1, 0.18, 0.18), (0, fy[f] - 0.14, HZ + 0.0), bevel=0.01)
        # balconies
        for f, bays in bal_bays.items():
            for i in bays:
                c = BAY * (i + 0.5)
                if ftop and (ftop(c) < fy[f] + 2.4):
                    continue
                balcony(k, FRONT, c, fy[f], 2.1, rng, damaged=(state == 'damaged'))
    if state == 'shell':
        k.box('u:stucco_trim', (W + 0.2, 0.36, 0.3), (0, H0 - 0.22, HZ + 0.03), bevel=0.012)
    # cornice, ring around the building at the wall top (intact / damaged)
    if state in ('intact', 'damaged'):
        for sg in (-1, 1):
            k.box('u:stucco_trim', (W + 1.2, 0.5, 0.9), (0, Hc - 0.25, sg * (HZ + 0.15)), bevel=0.02)
            k.box('u:stucco_trim', (W + 0.9, 0.28, 0.5), (0, Hc + 0.25, sg * (HZ + 0.05)), bevel=0.02)
            k.box('u:stucco_trim', (0.9, 0.5, D + 1.2), (sg * (HZ * 0 + W / 2 + 0.15), Hc - 0.25, 0), bevel=0.02)
            k.box('u:stucco_trim', (0.5, 0.28, D + 0.9), (sg * (W / 2 + 0.05), Hc + 0.25, 0), bevel=0.02)
        # underside of the cornice: soot-dark
    # plinth
    k.box('u:concrete', (W + 0.2, 0.22, D + 0.2), (0, 0, 0), bevel=0.02) if False else None

    # ---- roof, dormers, chimneys
    if state in ('intact', 'damaged'):
        roof = Roof(W, Hc + 0.5, cfg['roof'])
        hole = None
        if roof_holes:
            hole = lambda p: any(math.hypot(p[0] - cx, (abs(p[2]) - 0.0) * 0.55 + 0.0) < r * 1.05 for cx, cz, r in roof_holes) and (hsh(round(p[0] * 2), round(p[2] * 2), 5) > 0.1)
        missing = None
        if state == 'damaged':
            missing = lambda p: p[0] > W / 2 - BAY * 1.0 and p[2] > 0 and p[1] > Hc + 1.0
        roof.build(k, hole, missing or (lambda p: False))
        # soffit etc is in build. dormers on the front/back lower slopes
        if cfg['roof'] == 'mansard':
            for i in range(nb):
                if nb % 2 == 1 and i % 2 == 0 or nb % 2 == 0 and i % 2 == 1:
                    c = -W / 2 + BAY * (i + 0.5)
                    if state == 'damaged' and (hole and hole((c, roof.y0 + 1.5, 4.0))):
                        continue
                    if state == 'damaged' and c > W / 2 - BAY * 1.2:
                        continue
                    yb = roof.y0 + 0.5
                    dormer(k, c, roof.zslope(yb) - 0.0, yb, roof, broken=(state == 'damaged'), rng=rng)
                    k.tmat = lambda v: (-v[0], v[1], -v[2])
                    dormer(k, -c, roof.zslope(yb) - 0.0, yb, roof, broken=(state == 'damaged'), rng=rng)
                    k.tmat = None
        else:
            for i in range(1, nb, 2):
                c = -W / 2 + BAY * (i + 0.5)
                if state == 'damaged' and c > W / 2 - BAY * 1.2:
                    continue
                yb = roof.y0 + 0.4
                dormer(k, c, roof.zslope(yb + 1.0) + 0.55, yb, roof, broken=(state == 'damaged'), rng=rng)
                k.tmat = lambda v: (-v[0], v[1], -v[2])
                dormer(k, -c, roof.zslope(yb + 1.0) + 0.55, yb, roof, broken=(state == 'damaged'), rng=rng)
                k.tmat = None
        # chimneys on the ridge line
        for cx in ([-W * 0.3, 0.0, W * 0.3] if W > 14 else [-W * 0.25, W * 0.25]):
            if state == 'damaged' and cx > W / 2 - BAY * 1.4:
                continue
            base = (roof.y2 - 0.9) if cfg['roof'] == 'mansard' else (roof.y1 - 1.0)
            chimney(k, cx, 0.0, base, 2.8, rng)
        if state == 'damaged':
            roof.rafters(k, [(cx, 0.0, r) for cx, cz, r in roof_holes], rng)

    # ---- interior of the ruined states
    if state == 'damaged':
        fl_missing = lambda f: f >= 2
        for f in range(1, floors):
            # slabs: leave out the broken corner (right-hand end of floors 2..)
            x1 = W / 2 - T - (BAY * 1.3 if f >= 2 else 0.0)
            k.box('u:plank_dark', (x1 + W / 2 - T, 0.26, D - 2 * T), ((x1 - W / 2 + T) / 2, fy[f] - 0.26, 0), bevel=0.01)
        # top floor ceiling joists charred
        for x in [-W / 2 + 1 + i * 1.0 for i in range(int(W - 2))]:
            if x < W / 2 - BAY * 1.2:
                k.beam('u:char', (x, Hc - 0.1, -HZ + T), (x, Hc - 0.1, HZ - T), 0.12, 0.2, 0.01)
        k.soot_pts += [(c, y0 + h, HZ, 2.4, 0.55) for (c, y0, w, h, kd) in OPS['FRONT'] if burnt_win.get((c, y0))]
        k.soot_pts = [(c - W / 2, y, z, r, st) for (c, y, z, r, st) in k.soot_pts]
    if state == 'shell':
        shell_interior(k, W, fy, floors, Hc, tops, rng)
    if state == 'collapsed':
        collapsed_interior(k, W, fy, Hc, tops, rng, tone)

    # ---- rubble spill
    if state in ('damaged', 'shell'):
        statics = wall_boxes(W, tops, Hc, state, fy) + [(-W / 2 + T, W / 2 - T, 0.0, 0.1, -HZ + T, HZ - T)]

        def spill():
            side = rng.random()
            if side < 0.5:      # in front of the facade
                return (rng.uniform(-W / 2 + 1.0, W / 2 - 1.0), rng.uniform(1.0, 6.0), HZ + 0.4 + rng.random() ** 1.5 * (2.6 if state == 'damaged' else 3.2))
            if side < 0.78:     # inside (shell: the whole floor area)
                return (rng.uniform(-W / 2 + 1.0, W / 2 - 1.0), rng.uniform(1.0, 6.5), rng.uniform(-HZ + 1.0, HZ - 1.0))
            return (rng.choice([-1, 1]) * (W / 2 + 0.6 + rng.random() * 1.8), rng.uniform(1.0, 5.0), rng.uniform(-HZ, HZ))
        dr = Dropper(rng, statics)
        nscale = 1.3 if state == 'shell' else 0.9
        for kind, key, size, mass in rubble_set(rng, tone, spill, int(34 * nscale * W / 14), int(22 * nscale * W / 14), int(8 * nscale), int(7 * nscale), int(5 * nscale), int(3 * nscale)):
            dr.add(kind, key, size, spill, mass=mass)
        kept = simulate(statics, dr.chunks, bounds=(W / 2 + 4, 9))
        print('rubble chunks', len(kept), 'of', len(dr.chunks))
        rubble_geometry(k, kept)

    k.finalize(wobble=0.0)
    return k, W, Hc


def shopfront(k, s, c, y0, w, h, kd, state, rng):
    k.reveal('u:concrete' if kd == 'gate' else 'u:green_wood', s.a, (s.u[0], s.u[1], s.L), (c, y0, w, h), T, s.out)
    glass = state == 'intact'
    if kd == 'gate':      # carriage passage: dark tunnel mouth, stone surround, one leaf standing open
        g0, g1 = s.W(c - w / 2, y0, -2.2), s.W(c + w / 2, y0, -2.2)
        k.quad('u:void', g0, g1, (g1[0], y0 + h, g1[2]), (g0[0], y0 + h, g0[2]), up_hint=(s.out[0], 0, s.out[1]))
        for sx in (-1, 1):
            k.box('u:concrete', (0.3, h + 0.2, 0.26), s.W(c + sx * (w / 2 + 0.12), y0, 0.08), yaw=s.yaw, bevel=0.0)
        k.box('u:concrete', (w + 0.8, 0.4, 0.3), s.W(c, y0 + h, 0.1), yaw=s.yaw, bevel=0.0)
        if glass:
            k.box('u:dark_wood', (0.08, h - 0.4, 1.3), s.W(c - w / 2 + 0.05, y0, -0.7), yaw=s.yaw, bevel=0.0)
        k.box('u:concrete', (w + 0.4, 0.1, 0.5), s.W(c, 0.0, 0.25), yaw=s.yaw, bevel=0.0)
    elif kd == 'shutter':  # roller shutters
        if glass:
            k.box('u:zinc', (w - 0.1, h - 0.2, 0.06), s.W(c, y0, -0.24), yaw=s.yaw, bevel=0.0)
        for sx in (-1, 1):
            k.box('u:iron', (0.14, h, 0.16), s.W(c + sx * (w / 2 - 0.07), y0, 0.04), yaw=s.yaw, bevel=0.0)
        k.box('u:iron', (w, 0.34, 0.26), s.W(c, y0 + h - 0.1, 0.08), yaw=s.yaw, bevel=0.0)
        k.box('u:concrete', (w + 0.1, 0.1, 0.3), s.W(c, y0 - 0.04, 0.1), yaw=s.yaw, bevel=0.0)
    elif kd == 'shop':
        if glass:
            g0, g1 = s.W(c - w / 2, y0, -0.32), s.W(c + w / 2, y0, -0.32)
            k.quad('u:glass', g0, g1, (g1[0], y0 + h, g1[2]), (g0[0], y0 + h, g0[2]), up_hint=(s.out[0], 0, s.out[1]))
        for sx in (-1, 1):
            k.box('u:green_wood', (0.16, h, 0.18), s.W(c + sx * (w / 2 - 0.08), y0, 0.04), yaw=s.yaw, bevel=0.0)
        k.box('u:green_wood', (w, 0.18, 0.2), s.W(c, y0 + h - 0.18, 0.04), yaw=s.yaw, bevel=0.0)
        k.box('u:green_wood', (w, 0.12, 0.2), s.W(c, y0 + 0.9, 0.04), yaw=s.yaw, bevel=0.0) if glass else None
        k.box('u:green_wood', (w + 0.1, 0.1, 0.3), s.W(c, y0 - 0.04, 0.1), yaw=s.yaw, bevel=0.0)
    else:
        # entrance door with a fanlight and two steps
        if glass:
            k.box('u:dark_wood', (w - 0.2, h - 0.7, 0.08), s.W(c, y0, -0.26), yaw=s.yaw, bevel=0.0)
            g0, g1 = s.W(c - w / 2 + 0.1, y0 + h - 0.65, -0.3), s.W(c + w / 2 - 0.1, y0 + h - 0.65, -0.3)
            k.quad('u:glass', g0, g1, (g1[0], y0 + h - 0.05, g1[2]), (g0[0], y0 + h - 0.05, g0[2]), up_hint=(s.out[0], 0, s.out[1]))
        for sx in (-1, 1):
            k.box('u:stucco_trim', (0.22, h + 0.1, 0.18), s.W(c + sx * (w / 2 + 0.05), y0, 0.04), yaw=s.yaw, bevel=0.0)
        k.box('u:stucco_trim', (w + 0.6, 0.26, 0.24), s.W(c, y0 + h, 0.05), yaw=s.yaw, bevel=0.0)
        k.box('u:concrete', (w + 0.8, 0.14, 0.7), s.W(c, 0.0, 0.35), yaw=s.yaw, bevel=0.0)
        k.box('u:concrete', (w + 0.4, 0.14, 0.4), s.W(c, 0.14, 0.2), yaw=s.yaw, bevel=0.0)
    if kd == 'shop' and state != 'collapsed' and c < 0:
        pass


def wall_boxes(W, tops, Hc, state, fy):
    """AABB statics of the standing walls for the rigid-body drop."""
    HX, HZ = W / 2, D / 2
    out = []
    for sname, (x0, z0, x1, z1) in {'FRONT': (-HX, HZ - T, HX, HZ), 'BACK': (-HX, -HZ, HX, -HZ + T), 'RIGHT': (HX - T, -HZ, HX, HZ), 'LEFT': (-HX, -HZ, -HX + T, HZ)}.items():
        top = tops.get(sname)
        L = W if sname in ('FRONT', 'BACK') else D
        n = int(L / 0.6)
        for i in range(n):
            a, b = i * L / n, (i + 1) * L / n
            if top:
                if sname == 'BACK':
                    a2, b2 = L - b, L - a
                elif sname == 'RIGHT':
                    a2, b2 = a, b
                elif sname == 'LEFT':
                    a2, b2 = a, b
                else:
                    a2, b2 = a, b
                hh = max(0.2, min(top(a2), top(b2), top((a2 + b2) / 2)))
            else:
                hh = Hc
            if sname in ('FRONT', 'BACK'):
                out.append((x0 + a, x0 + b, 0, hh, z0, z1))
            else:
                za = z0 + a if sname == 'LEFT' else z1 - b
                out.append((x0, x1, 0, hh, za, za + (b - a)))
    return out


def shell_interior(k, W, fy, floors, Hc, tops, rng):
    """Standing side walls carry wallpaper, chimney breasts, charred beam stubs and a few hanging floor remnants."""
    HX, HZ = W / 2, D / 2
    # chimney breasts against both side walls (tall brick stacks with a plaster face), cut to the wall height
    for sg in (-1, 1):
        for zc, hh in ((-2.4, 7.6), (2.6, 11.5)):
            x = sg * (HX - T - 0.3)
            k.box('u:brick', (0.6, hh + 4 * hsh(zc, sg, 3), 1.15), (x, 0.0, zc), bevel=0.02)
            k.box('u:plaster_int', (0.04, hh * 0.4, 1.0), (x - sg * 0.32, 0.8, zc), bevel=0.0)
    # beam stubs where floors were: out of both side walls and the back wall
    for f in range(1, floors):
        for sg in (-1, 1):
            xs = sg * (HX - T)
            wall_top = tops['RIGHT' if sg > 0 else 'LEFT']
            for zz in (-3.6, -1.2, 1.2, 3.6):
                if wall_top((HZ - zz) if sg > 0 else (zz + HZ)) < fy[f] + 0.5:
                    continue
                L = rng.uniform(0.5, 2.4) if rng.random() < 0.8 else rng.uniform(2.5, 3.6)
                tilt = rng.uniform(-18, 6) * (rng.random() < 0.6)
                a = (xs, fy[f] - 0.3, zz)
                b = (xs - sg * L, fy[f] - 0.3 + math.tan(math.radians(tilt)) * L, zz)
                k.beam('u:char', a, b, 0.2, 0.28, 0.01)
        # hanging floor remnants hinged on the walls
        if f in (1, 2, 3) and rng.random() < 0.9:
            sg = rng.choice([-1, 1])
            wall_top = tops['RIGHT' if sg > 0 else 'LEFT']
            zc = rng.uniform(-2.5, 2.5)
            if wall_top((HZ - zc) if sg > 0 else (zc + HZ)) < fy[f] + 0.6:
                continue
            ln, wd = rng.uniform(1.8, 2.8), rng.uniform(2.4, 3.8)
            x0 = sg * (HX - T)
            piv = (x0, fy[f], zc)
            k.tmat = gtrans(swing(piv, (0, 0, 1), -sg * rng.uniform(25, 55)))
            k.box('u:plank_dark', (ln, 0.24, wd), (x0 - sg * ln / 2, fy[f] - 0.24, zc), bevel=0.012)
            k.tmat = None


def heap_height(W, x, z):
    """Rubble mountain height at plan point (x, z): superellipse falloff, heavier toward the back and the left wall stub, lumpy."""
    zc = 0.8
    r = ((abs(x) / (W / 2 + 0.6)) ** 2.6 + (abs(z - zc) / (D / 2 + 2.6)) ** 2.6) ** (1 / 2.6)
    if r >= 1.0:
        return 0.0
    base = (1 - r) ** 0.75
    lump = 0.5 + 0.5 * math.sin(x * 0.9 + z * 0.4) * math.sin(z * 1.1 - x * 0.3) + 0.25 * math.sin(x * 2.3 + z * 1.7)
    back = 0.7 + 0.5 * min(1.0, max(0.0, (4.0 - z) / 8.0))
    return max(0.0, (4.3 * base * back + 0.45 * lump * base))


def polar_mound(k, cx, cz, a, b, p, hfun, off=(0.0, 0.0), nr=7, na=40, key='u:rubble'):
    """Heap surface as a polar mesh over the superellipse |x-cx|/a, |z-cz|/b (exponent p): a smooth outline that meets the ground at height 0,
    instead of a square grid whose edge cells show as flat plates. hfun(x, z) is in the heap's local frame; off shifts it into the model frame."""
    verts = [(off[0] + cx, hfun(cx, cz) + 0.02, off[1] + cz)]
    for j in range(1, nr + 1):
        t = j / nr
        for i in range(na):
            th = math.tau * i / na
            rho = 1.0 / ((abs(math.cos(th)) / a) ** p + (abs(math.sin(th)) / b) ** p) ** (1.0 / p)
            x, z = cx + math.cos(th) * rho * t, cz + math.sin(th) * rho * t
            verts.append((off[0] + x, hfun(x, z) + 0.02 if j < nr else 0.0, off[1] + z))
    faces = [(0, 1 + i, 1 + (i + 1) % na) for i in range(na)]
    for j in range(1, nr):
        for i in range(na):
            a0, a1 = 1 + (j - 1) * na + i, 1 + (j - 1) * na + (i + 1) % na
            faces.append((a0, a1, a1 + na, a0 + na))
    k._commit(verts, faces, key, 2.4, 0.0, closed=False, up_hint=lib.pt(0, 1, 0))


def collapsed_interior(k, W, fy, Hc, tops, rng, tone):
    """A heightfield rubble mountain + the dropped chunks on top, a wall stub and a chimney breast."""
    HX, HZ = W / 2, D / 2
    n = 1.0
    xs = [-HX - 0.6 + i * n for i in range(int((W + 1.2) / n) + 2)]
    zs = [-HZ - 0.6 + j * n for j in range(int((D + 4.0) / n) + 2)]
    polar_mound(k, 0.0, 0.8, W / 2 + 0.6, D / 2 + 2.6, 2.6, lambda x, z: heap_height(W, x, z))
    k.box('u:brick', (0.6, 5.2, 1.15), (-HX + T + 0.3, 0.0, 2.6), bevel=0.02)
    # colliders: one column per 1 m cell following the heap, plus the wall stubs
    statics = list(wall_boxes(W, tops, Hc, 'collapsed', fy))
    for x in xs[:-1]:
        for z in zs[:-1]:
            hh = max(heap_height(W, x + 0.5, z + 0.5), heap_height(W, x, z)) * 0.97
            if hh > 0.1:
                statics.append((x, x + 1.0, 0.0, hh, z, z + 1.0))

    def reg():
        r = rng.random()
        if r < 0.62:
            return (rng.uniform(-W / 2 + 1.0, W / 2 - 1.0), rng.uniform(5.0, 10.0), rng.uniform(-HZ + 0.8, HZ - 0.8))
        return (rng.uniform(-W / 2 + 1.0, W / 2 - 1.0), rng.uniform(2.5, 7.0), rng.uniform(HZ - 0.5, HZ + 3.0))
    dr = Dropper(rng, statics)
    for kind, key, size, mass in rubble_set(rng, tone, reg, int(110 * W / 14), int(60 * W / 14), 26, 20, 11, 8):
        dr.add(kind, key, size, reg, mass=mass)
    kept = simulate(statics, dr.chunks, frames=210, bounds=(W / 2 + 4, 9))
    print('rubble chunks', len(kept), 'of', len(dr.chunks))
    rubble_geometry(k, kept)


# ------------------------------------------------------------------ main
def main():
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    names = [a for a in argv if not a.startswith('--')] or [f'{l}_{s}' for l in LAYOUTS for s in ('intact', 'damaged', 'shell', 'collapsed')]
    shots = os.environ.get('YF_SHOTS', os.path.join(os.path.dirname(__file__), '..', '..', '..', 'Screenshots', 'Berlin'))
    os.makedirs(shots, exist_ok=True)
    for nm in names:
        parts = nm.split('_')
        layout, state = parts[:2]
        gf = next((int(p[1:]) for p in parts[2:] if p[0] == 'g' and p[1:].isdigit()), 0)
        tone = next((p for p in parts[2:] if p in ('grey', 'beige', 'ochre', 'soot')), None)
        if state == 'collapsed':
            gf = 0
        k, W, Hc = build(layout, state, tone, gf=gf)
        name = f'BerlinTen{layout}_{state.capitalize()}' + ('' if state == 'collapsed' else f'_g{gf}') + (f'_{tone}' if tone else '')
        k.export(name, folder='Buildings', lods=(0.4, 0.15))
        print('TRIS', name, k.stats())
        if '--preview' in argv:
            yk.person(W / 2 + 1.5, 6.0)
            yk.preview(os.path.join(shots, name), target=(0, Hc * 0.4, 0), views=('rtsF', 'closeB'), dist=70.0, close=1.9)


if __name__ == '__main__':
    main()
