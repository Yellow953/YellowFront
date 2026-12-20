"""Building kit: modular pieces, trim-sheet / tiling UVs, vertex-colour AO + wear, export, preview renders.

Game coordinates everywhere (x right, y up, z forward, metres), converted with lib.pt() when meshes are made.
Textures come from yf_trims.py (Assets/_Project/Textures/Buildings). Vertex colours follow Docs/ArtBible.md:
R = ambient occlusion, G = edge wear / dirt, B = 0 (snow/wind, unused on buildings), A = team mask.

Mapping keys: 't:plaster'  tiling texture (UVs from world position, strands run down slopes)
              'r:plank'    rural trim-sheet strip     'm:sandbag'  military trim-sheet strip
              'd:soot'     decal cell                 'team'       TeamColor material (flags, stripes, canvas trim)
"""
import json
import math
import os
import random
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

sys.path.append(os.path.dirname(__file__))
import lib  # noqa: E402

ROOT = os.path.normpath(os.path.join(os.path.dirname(__file__), '..', '..'))
TEX = os.path.join(ROOT, 'Assets', '_Project', 'Textures', 'Buildings')
STAGE_TEX = os.path.join(ROOT, 'Tools', 'Blender', 'staging', 'tex')   # Berlin (urban) textures live here until the user approves the previews
STRIPS = {'r': json.load(open(os.path.join(TEX, 'Rural_Trim.json'))), 'm': json.load(open(os.path.join(TEX, 'Military_Trim.json')))}
if os.path.exists(os.path.join(STAGE_TEX, 'Urban_Trim.json')):
    STRIPS['u'] = json.load(open(os.path.join(STAGE_TEX, 'Urban_Trim.json')))
# metres of strip length per full 2048 px of sheet width: sets how large the pattern reads
STRIP_U = {'plank': 4.0, 'plank_dark': 4.0, 'log': 4.0, 'beam': 4.0, 'frame_blue': 3.0, 'frame_white': 3.0, 'shingle': 3.0, 'thatch_edge': 3.0,
           'wattle': 8.0, 'clay': 3.0, 'stove': 3.0, 'brick': 3.0, 'glass': 2.0, 'band_blue': 3.0, 'tin': 2.0, 'leaf': 2.0, 'char': 3.0, 'soil': 2.0,
           'paint_grey': 4.0, 'paint_olive': 4.0, 'canvas_olive': 4.0, 'canvas_sand': 4.0, 'corrugated': 2.0, 'sandbag': 3.0, 'sandbag_dirty': 3.0, 'sandbag_earth': 3.0, 'concrete': 4.0,
           'steel': 4.0, 'steel_rust': 4.0, 'frame_dark': 3.0, 'void': 4.0, 'stucco_trim': 3.0, 'stucco_trim_soot': 3.0, 'iron': 3.0, 'zinc': 3.0, 'green_wood': 4.0, 'dark_wood': 4.0, 'paper_a': 3.0, 'paper_b': 3.0, 'paper_c': 3.0, 'tile_kitchen': 2.0, 'plaster_int': 3.0, 'rubble': 3.0, 'plank_dark': 4.0, 'timber': 4.0, 'tarred': 4.0, 'crates': 4.0, 'camo': 4.0, 'camo_net': 6.0, 'marking': 4.0}
TILE_M = {'stucco_grey': 2.4, 'stucco_beige': 2.4, 'stucco_ochre': 2.4, 'stucco_soot': 2.4, 'brick': 1.6, 'slate': 1.6, 'clayroof': 1.6, 'cobble': 2.4, 'sidewalk': 3.2, 'asphalt': 4.0, 'plaster': 2.0, 'thatch': 2.0, 'earth': 2.0, 'canvas': 1.6, 'planks': 1.6, 'corrugated': 1.2, 'shingle': 1.6}
TILE_MAT = {'stucco_grey': 'YF_StuccoGrey', 'stucco_beige': 'YF_StuccoBeige', 'stucco_ochre': 'YF_StuccoOchre', 'stucco_soot': 'YF_StuccoSoot', 'brick': 'YF_Brick', 'slate': 'YF_Slate', 'clayroof': 'YF_ClayRoof', 'cobble': 'YF_Cobble', 'sidewalk': 'YF_Sidewalk', 'asphalt': 'YF_Asphalt', 'plaster': 'YF_Plaster', 'thatch': 'YF_Thatch', 'earth': 'YF_Earth', 'canvas': 'YF_Canvas', 'planks': 'YF_Planks', 'corrugated': 'YF_Corrugated', 'shingle': 'YF_Shingle'}
DECAL_CELL = {'soot': 0, 'stain': 1, 'crack': 2, 'scorch': 3}

_keys = []


def key_id(k):
    if k not in _keys:
        _keys.append(k)
    return _keys.index(k)


def mat_name(k):
    kind, _, name = k.partition(':')
    if k == 'team':
        return 'TeamColor'
    if kind == 't':
        return TILE_MAT[name]
    if kind == 'r':
        return 'YF_RuralTrim'
    if kind == 'm':
        return 'YF_MilTrim'
    if kind == 'u':
        return 'YF_UrbanTrim'
    if kind == 'd':
        return 'YF_Decals'
    raise KeyError(k)


def new_bm():
    bm = bmesh.new()
    bm.faces.layers.int.new('key')
    bm.faces.layers.float.new('tile')
    bm.faces.layers.int.new('team')
    bm.faces.layers.int.new('grp')
    bm.faces.layers.float.new('soot')   # extra darkening (fire), 0..1
    bm.faces.layers.int.new('smooth')   # 0 flat, 1 smooth, 2 smooth with creases over 50 degrees (logs)
    bm.faces.layers.float.new('uoff')   # per-object texture offsets (sandbags): -1 = hash of the face position
    bm.faces.layers.float.new('voff')
    return bm


def yaw_of(ux, uz):
    return math.degrees(math.atan2(-uz, ux))


class Side:
    """A wall run in plan from a to b, facing `out`; W(s, y, d) is the world point s along, y up, d outward.
    Local box axes: x along the wall, z outward (use yaw=side.yaw)."""
    def __init__(self, a, b, out):
        self.a, self.b, self.out = a, b, out
        L = math.hypot(b[0] - a[0], b[1] - a[1])
        self.u = ((b[0] - a[0]) / L, (b[1] - a[1]) / L)
        self.L = L
        self.yaw = yaw_of(*self.u)

    def W(self, s, y, d=0.0):
        return (self.a[0] + self.u[0] * s + self.out[0] * d, y, self.a[1] + self.u[1] * s + self.out[1] * d)


class Kit:
    def __init__(self, seed=1):
        lib.reset()
        self.bm = new_bm()
        self.rng = random.Random(seed)
        self.seed = seed
        self.groups = ['Main']
        self.grp = 0
        self.tmat = None     # optional game-space point transform applied to every primitive committed while set (rigid-body results, hanging doors)
        self.soot_pts = []   # (x, y, z, radius, strength) game coords: fire darkening in the vertex AO
        self.sm = 0   # smooth flag stamped on committed faces (see new_bm 'smooth')
        self.uvo = (-1.0, 0.0)   # (u, v) texture offset stamped on faces committed while set (one value per sandbag)
        self.cloth_weights = {}      # group name -> fn(blender co) -> wave weight 0..1, written to G and B (flags: the shader waves them)

    # ------------------------------------------------------------ groups
    class _G:
        def __init__(s, kit, name):
            s.kit, s.name = kit, name

        def __enter__(s):
            s.prev = s.kit.grp
            if s.name not in s.kit.groups:
                s.kit.groups.append(s.name)
            s.kit.grp = s.kit.groups.index(s.name)

        def __exit__(s, *a):
            s.kit.grp = s.prev

    def group(self, name):
        return Kit._G(self, name)

    def r(self, a=0.0, b=1.0):
        return self.rng.uniform(a, b)

    # ------------------------------------------------------------ commit
    def _commit(self, verts, faces, key, tile=None, bevel=0.0, closed=True, up_hint=None, bevel_angle=35, team=0, tmat=None):
        """verts: game-space (x, y, z) tuples; faces: index tuples. Flips winding outward (closed convex) or toward up_hint."""
        if tmat is None:
            tmat = self.tmat
        if tmat is not None and up_hint is not None and getattr(tmat, 'hint', None):
            up_hint = tmat.hint(Vector(up_hint))      # a rotating transform carries its hint rotation (wing roofs of the corner buildings)
        tmp = new_bm()
        bverts = [tmp.verts.new(lib.pt(*v) if tmat is None else lib.pt(*tmat(v))) for v in verts]
        if closed:
            c = sum((v.co for v in bverts), Vector()) / len(bverts)
        for f in faces:
            vs = [bverts[i] for i in f]
            if len(set(vs)) < 3:
                continue
            n = (vs[1].co - vs[0].co).cross(vs[2].co - vs[0].co)
            ctr = sum((v.co for v in vs), Vector()) / len(vs)
            ref = (ctr - c) if closed else (Vector(up_hint) if up_hint is not None else Vector((0, 0, 1)))
            if n.dot(ref) < 0:
                vs = vs[::-1]
            try:
                tmp.faces.new(vs)
            except ValueError:
                pass
        if bevel:
            bmesh.ops.remove_doubles(tmp, verts=tmp.verts[:], dist=1e-5)
            edges = [e for e in tmp.edges if len(e.link_faces) == 2 and e.calc_face_angle(0) > math.radians(bevel_angle)]
            if edges:
                bmesh.ops.bevel(tmp, geom=edges, offset=bevel, segments=1, affect='EDGES', profile=0.5, clamp_overlap=True)
        kl, tl, ml, gl = (tmp.faces.layers.int['key'], tmp.faces.layers.float['tile'], tmp.faces.layers.int['team'], tmp.faces.layers.int['grp'])
        kid = key_id(key)
        kind, _, name = key.partition(':')
        tm = tile if tile else (TILE_M.get(name, 2.0) if kind == 't' else STRIP_U.get(name, 4.0))
        ul, vl = tmp.faces.layers.float['uoff'], tmp.faces.layers.float['voff']
        sml = tmp.faces.layers.int['smooth']
        smv = self.sm or (1 if kind == 'm' and name.startswith('sandbag') else 0)
        for f in tmp.faces:
            f[sml] = smv
            f[kl] = kid
            f[ul], f[vl] = self.uvo
            f[tl] = tm
            f[ml] = 1 if key == 'team' else team
            f[gl] = self.grp
        me = bpy.data.meshes.new('t')
        tmp.to_mesh(me)
        tmp.free()
        self.bm.from_mesh(me)
        bpy.data.meshes.remove(me)

    # ------------------------------------------------------------ primitives
    @staticmethod
    def _xf(yaw, at, pts):
        c, s = math.cos(math.radians(yaw)), math.sin(math.radians(yaw))
        return [(at[0] + x * c + z * s, at[1] + y, at[2] - x * s + z * c) for x, y, z in pts]

    def fabric(self, size, at, yaw=0.0, folds=None, hang=True, seed=0, droop=0.05):
        """A team-colour canvas/tarp panel instead of a flat board: w x h on the local +z face of the box that would have been, pinned at the top,
        vertical folds that deepen toward the hem, a sagging, scalloped bottom edge. Both sides."""
        w, h, d = size
        w = min(w, 2.6)
        nf = folds or max(3, round(w / 0.45))
        nu, nv = max(8, round(w / 0.22)), max(3, round(h / 0.15))
        rr = random.Random(seed + int(at[0] * 10) + int(at[2] * 7))
        ph = rr.uniform(0, 3)
        verts, faces = [], []
        for j in range(nv + 1):
            for i in range(nu + 1):
                a, b = i / nu, j / nv
                amp = 0.035 + 0.08 * b
                z = d / 2 + 0.02 + amp * math.sin(a * math.pi * nf + ph) + droop * math.sin(a * math.pi) * b
                hem = (0.06 * math.sin(a * math.pi * nf * 0.5 + ph)) * b if hang else 0.0
                verts.append(((a - 0.5) * w, h * (1 - b) + hem, z))
        for j in range(nv):
            for i in range(nu):
                q = j * (nu + 1) + i
                faces.append((q, q + 1, q + nu + 2, q + nu + 1))
        pts = self._xf(yaw, at, verts)
        nz = self._xf(yaw, (0, 0, 0), [(0, 0, 1)])[0]
        self._commit(pts, faces, 'team', None, 0.0, closed=False, up_hint=lib.pt(*nz), team=1)
        self._commit(pts, [f[::-1] for f in faces], 'team', None, 0.0, closed=False, up_hint=lib.pt(*(-nz[0], -nz[1], -nz[2])), team=1)

    def box(self, key, size, at, yaw=0.0, bevel=0.03, cell=0.0, tile=None, taper=1.0, tilt=0.0, team=0):
        """size (w, h, d); at = (x, y of the BOTTOM, z) centre. taper scales the top outline. tilt shears the top in x (metres)."""
        w, h, d = size
        if key == 'team' and d <= 0.15 and max(w, h) > 0.5 and not (h <= 0.32 and w <= 3.2):
            self.fabric(size, at, yaw)   # no flat team boards: fabric with folds (thin painted stripes stay flat)
            return
        nu = max(1, round(w / cell)) if cell else 1
        nv = max(1, round(h / cell)) if cell else 1
        nw = max(1, round(d / cell)) if cell else 1
        hw, hd = w / 2, d / 2
        def corner(sx, sy, sz):
            t = taper if sy else 1.0
            return (sx * hw * t + (tilt if sy else 0.0), sy * h, sz * hd * t)
        verts, faces = [], []
        def grid(c00, c10, c11, c01, n1, n2):
            base = len(verts)
            for j in range(n2 + 1):
                for i in range(n1 + 1):
                    a, b = i / n1, j / n2
                    verts.append(tuple(c00[k] * (1 - a) * (1 - b) + c10[k] * a * (1 - b) + c11[k] * a * b + c01[k] * (1 - a) * b for k in range(3)))
            for j in range(n2):
                for i in range(n1):
                    p = base + j * (n1 + 1) + i
                    faces.append((p, p + 1, p + n1 + 2, p + n1 + 1))
        c = corner
        grid(c(-1, 0, -1), c(1, 0, -1), c(1, 1, -1), c(-1, 1, -1), nu, nv)   # -z
        grid(c(-1, 0, 1), c(1, 0, 1), c(1, 1, 1), c(-1, 1, 1), nu, nv)       # +z
        grid(c(-1, 0, -1), c(-1, 0, 1), c(-1, 1, 1), c(-1, 1, -1), nw, nv)   # -x
        grid(c(1, 0, -1), c(1, 0, 1), c(1, 1, 1), c(1, 1, -1), nw, nv)       # +x
        grid(c(-1, 1, -1), c(1, 1, -1), c(1, 1, 1), c(-1, 1, 1), nu, nw)     # top
        grid(c(-1, 0, -1), c(1, 0, -1), c(1, 0, 1), c(-1, 0, 1), nu, nw)     # bottom
        self._commit(self._xf(yaw, at, verts), faces, key, tile, bevel, team=team)

    def beam(self, key, p0, p1, w=0.12, h=0.12, bevel=0.015, tile=None, roll=0.0):
        """Square bar between two game-space points (rafters, posts, rails, fallen timbers)."""
        a, b = Vector(p0), Vector(p1)
        ax = b - a
        L = ax.length
        if L < 1e-4:
            return
        ax.normalize()
        up = Vector((0, 1, 0)) if abs(ax.y) < 0.95 else Vector((1, 0, 0))
        side = ax.cross(up).normalized()
        up = side.cross(ax).normalized()
        if roll:
            m = Matrix.Rotation(math.radians(roll), 3, ax)
            side, up = m @ side, m @ up
        corners = [(-1, -1), (1, -1), (1, 1), (-1, 1)]
        verts = [tuple(a + side * sx * w / 2 + up * sy * h / 2) for sx, sy in corners] + [tuple(b + side * sx * w / 2 + up * sy * h / 2) for sx, sy in corners]
        faces = [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]
        self._commit(verts, faces, key, tile, bevel)

    def cyl(self, key, r, h, at, seg=10, r2=None, bevel=0.0, tile=None, cap=True, yaw=0.0, axis='y', smooth=None):
        """Cylinder/cone. axis 'y': `at` is the bottom centre; 'x' or 'z': `at` is the centre of the axis."""
        r2 = r if r2 is None else r2
        verts = [(math.cos(i * math.tau / seg) * r, 0, math.sin(i * math.tau / seg) * r) for i in range(seg)] + \
                [(math.cos(i * math.tau / seg) * r2, h, math.sin(i * math.tau / seg) * r2) for i in range(seg)]
        if axis == 'x':
            verts = [(y - h / 2, x, z) for x, y, z in verts]
        elif axis == 'z':
            verts = [(x, z, y - h / 2) for x, y, z in verts]
        faces = [(i, (i + 1) % seg, seg + (i + 1) % seg, seg + i) for i in range(seg)]
        if cap:
            faces += [tuple(range(seg)), tuple(range(seg, 2 * seg))]
        if smooth is None:
            smooth = key in ('r:log', 'r:beam') and seg >= 10
        if key == 'r:log':
            seg = seg  # logs are meant to be 10-12 sided
        prev, self.sm = self.sm, (2 if smooth else self.sm)
        try:
            self._commit(self._xf(yaw, at, verts), faces, key, tile, bevel)
        finally:
            self.sm = prev

    def wire(self, key, p0, p1, sag=0.0, r=0.012, n=6):
        """A drooping wire or rope as n straight square-section bars."""
        pts = []
        for i in range(n + 1):
            t = i / n
            pts.append((p0[0] + (p1[0] - p0[0]) * t, p0[1] + (p1[1] - p0[1]) * t - sag * 4 * t * (1 - t), p0[2] + (p1[2] - p0[2]) * t))
        for a, b in zip(pts, pts[1:]):
            self.beam(key, a, b, r * 2, r * 2, 0.0)

    def cloth(self, key, origin, u, v, nu, nv, wave=0.0, phase=0.0, team=0, up_hint=(0, 0, 1)):
        """Flat cloth from origin spanned by vectors u, v (game space), subdivided, with a standing wave across u (a flag in the wind)."""
        verts, faces = [], []
        un = Vector(u).normalized()
        nrm = Vector(u).cross(Vector(v)).normalized()
        for j in range(nv + 1):
            for i in range(nu + 1):
                a, b = i / nu, j / nv
                w = math.sin(a * 5.5 + phase) * wave * a
                verts.append(tuple(Vector(origin) + Vector(u) * a + Vector(v) * b + nrm * w))
        for j in range(nv):
            for i in range(nu):
                q = j * (nu + 1) + i
                faces.append((q, q + 1, q + nu + 2, q + nu + 1))
        self._commit(verts, faces, key, None, 0.0, closed=False, up_hint=up_hint, team=team)
        self._commit(verts, [f[::-1] for f in faces], key, None, 0.0, closed=False, up_hint=tuple(-c for c in up_hint), team=team)

    def gable(self, centre, length, depth, y0, rise, over_side, over_end, thick, top, under, end_key, cell=0.9, ridge_key='m:steel'):
        """Gabled roof, ridge along x, wall top at y0, `rise` above y0 at the ridge. Both slopes follow one plane through the wall tops.
        top/under: keys for the upper and lower surface; end_key: the triangular gable walls (plaster) under the end overhang."""
        cx, cz = centre
        hl, hd = length / 2, depth / 2
        slope = rise / hd
        hz = hd + over_side
        hx = hl + over_end
        ye = y0 - slope * over_side
        for sg in (-1, 1):
            a = (cx - hx, ye, cz + sg * hz)
            b = (cx + hx, ye, cz + sg * hz)
            c = (cx + hx, y0 + rise, cz)
            d = (cx - hx, y0 + rise, cz)
            self.quad(top, a, b, c, d, up_hint=(0, 1, sg), cell=cell)
            lo = lambda p: (p[0], p[1] - thick, p[2])
            self.quad(under, lo(a), lo(b), lo(c), lo(d), up_hint=(0, -1, -sg), cell=cell * 1.6)
            self.quad(top, lo(a), lo(b), b, a, up_hint=(0, 0, sg), cell=cell)       # eave skirt
        for sx in (-1, 1):                                                           # end skirts follow the slope edge
            for sg in (-1, 1):
                a = (cx + sx * hx, ye, cz + sg * hz)
                c = (cx + sx * hx, y0 + rise, cz)
                self._commit([a, c, (c[0], c[1] - thick, c[2]), (a[0], a[1] - thick, a[2])], [(0, 1, 2, 3)], top, None, 0.0, closed=False, up_hint=(sx, 0, 0))
            # gable wall triangle at the wall plane
            self._commit([(cx + sx * hl, y0 - 0.02, cz - hd), (cx + sx * hl, y0 - 0.02, cz + hd), (cx + sx * hl, y0 + rise, cz)], [(0, 1, 2)], end_key, 2.0, 0.0, closed=False, up_hint=(sx, 0, 0))
        self.box(ridge_key, (length + 2 * over_end + 0.2, 0.14, 0.32), (cx, y0 + rise - 0.02, cz), bevel=0.03)
        return lambda x, z: y0 + rise - slope * abs(z - cz)

    def quad(self, key, p0, p1, p2, p3, up_hint=None, tile=None, cell=0.0, team=0, closed=False):
        """One flat (or twisted) surface; winding follows up_hint (a game-space vector the normal should face)."""
        if key == 'team' and not closed:
            return self._team_quad(p0, p1, p2, p3, up_hint)
        hint = None if up_hint is None else lib.pt(*up_hint)
        if cell:
            n1 = max(1, round((Vector(p1) - Vector(p0)).length / cell))
            n2 = max(1, round((Vector(p3) - Vector(p0)).length / cell))
        else:
            n1 = n2 = 1
        verts, faces = [], []
        for j in range(n2 + 1):
            for i in range(n1 + 1):
                a, b = i / n1, j / n2
                verts.append(tuple(p0[k] * (1 - a) * (1 - b) + p1[k] * a * (1 - b) + p2[k] * a * b + p3[k] * (1 - a) * b for k in range(3)))
        for j in range(n2):
            for i in range(n1):
                p = j * (n1 + 1) + i
                faces.append((p, p + 1, p + n1 + 2, p + n1 + 1))
        self._commit(verts, faces, key, tile, 0.0, closed=False, up_hint=hint, team=team)

    def _team_quad(self, p0, p1, p2, p3, up_hint):
        """A sloped team awning / banner as canvas: scaled down to a panel, folds across the width, sag in the middle, scalloped hem."""
        c = [sum(p[i] for p in (p0, p1, p2, p3)) / 4 for i in range(3)]
        sc = 0.85
        P = [tuple(c[i] + (p[i] - c[i]) * sc for i in range(3)) for p in (p0, p1, p2, p3)]
        wl = (Vector(P[1]) - Vector(P[0])).length
        nu, nv = max(8, round(wl / 0.22)), 4
        nrm = (Vector(P[1]) - Vector(P[0])).cross(Vector(P[3]) - Vector(P[0])).normalized()
        if up_hint is not None and nrm.dot(Vector(up_hint)) < 0:
            nrm = -nrm
        nf = max(3, round(wl / 0.5))
        verts, faces = [], []
        for j in range(nv + 1):
            for i in range(nu + 1):
                a, b = i / nu, j / nv
                base = [P[0][k] * (1 - a) * (1 - b) + P[1][k] * a * (1 - b) + P[2][k] * a * b + P[3][k] * (1 - a) * b for k in range(3)]
                off = (0.04 + 0.07 * b) * math.sin(a * math.pi * nf + 1.3) + 0.06 * math.sin(a * math.pi) * b
                verts.append(tuple(base[k] + nrm[k] * off for k in range(3)))
        for j in range(nv):
            for i in range(nu):
                q = j * (nu + 1) + i
                faces.append((q, q + 1, q + nu + 2, q + nu + 1))
        hint = tuple(nrm)
        self._commit(verts, faces, 'team', None, 0.0, closed=False, up_hint=lib.pt(*hint), team=1)
        self._commit(verts, [f[::-1] for f in faces], 'team', None, 0.0, closed=False, up_hint=lib.pt(*(-nrm)), team=1)

    def blob(self, key, centre, radii, seg=7, rings=4, jitter=0.25, tile=None, bevel=0.0):
        """Low-poly irregular lump (rubble, sacks, bushes, cabbages)."""
        cx, cy, cz = centre
        verts, faces = [], []
        for j in range(rings + 1):
            phi = math.pi * j / rings
            for i in range(seg):
                th = math.tau * i / seg
                k = 1 + self.r(-jitter, jitter) if 0 < j < rings else 1.0
                verts.append((cx + math.sin(phi) * math.cos(th) * radii[0] * k, cy + math.cos(phi) * radii[1] * k, cz + math.sin(phi) * math.sin(th) * radii[2] * k))
        for j in range(rings):
            for i in range(seg):
                a = j * seg + i
                b = j * seg + (i + 1) % seg
                faces.append((a, b, b + seg, a + seg))
        self._commit(verts, faces, key, tile, bevel)


    # ------------------------------------------------------------ sandbags
    SANDBAG_KEYS = ('m:sandbag', 'm:sandbag_dirty', 'm:sandbag_earth')

    def bag(self, at, yaw=0.0, size=(0.62, 0.36, 0.19), variant=0, ring=6, tilt=0.0, key='m:sandbag', ears=True):
        """One pillow-shaped burlap bag lying on `at` (centre of its underside, game space): long axis = local x. Tied, pinched ends,
        flat bottom, 4 shape variants. ring=6 -> 36 tris (ring 5 -> 30, ring 4 -> 24)."""
        L, Wd, H = size
        vr = random.Random(self.rng.random())
        e = (2.6, 2.2, 3.0, 2.4)[variant % 4]
        neck = (0.78, 0.84, 0.70, 0.74)[variant % 4]
        ear = (0.46, 0.34, 0.55, 0.30)[variant % 4]
        phase = (math.pi / ring, 0.0, math.pi / ring * 0.5, math.pi / ring * 1.4)[variant % 4]
        ts = [-1.0, -0.70, 0.0, 0.70, 1.0]
        prof = [0.0, neck, 1.0, neck, 0.0]
        verts = []
        for si, (t, pr) in enumerate(zip(ts, prof)):
            x = t * L / 2
            if pr == 0.0:
                verts.append((x, H * ear if ears else H * 0.5, 0.0))
                continue
            for i in range(ring):
                ph = phase + math.tau * i / ring
                cz, sy = math.cos(ph), math.sin(ph)
                cz = math.copysign(abs(cz) ** (2.0 / e), cz)
                sy = math.copysign(abs(sy) ** (2.0 / e), sy)
                j = 1.0 + vr.uniform(-0.05, 0.05)
                y = H * (0.5 + 0.5 * sy * pr * j) if sy >= 0 else H * (0.5 + 0.5 * sy * pr * 0.55)
                # slight sag toward the ends: the filling sits low in the middle
                y += H * 0.12 * (abs(t) - 0.35) * (1 if abs(t) > 0.35 else 0)
                verts.append((x + vr.uniform(-0.01, 0.01), max(y, 0.0), cz * Wd / 2 * pr * j))
        faces = []
        def R(si, i):
            return 1 + (si - 1) * ring + (i % ring)
        last = 1 + 3 * ring
        for i in range(ring):
            faces.append((0, R(1, i + 1), R(1, i)))
            for si in (1, 2):
                faces.append((R(si, i), R(si, i + 1), R(si + 1, i + 1), R(si + 1, i)))
            faces.append((last, R(3, i), R(3, i + 1)))
        c, s_ = math.cos(math.radians(tilt)), math.sin(math.radians(tilt))
        verts = [(x * c - y * s_, x * s_ + y * c, z) for x, y, z in verts]   # lean about the width axis
        self.uvo = (vr.random() * 3.0, vr.random())
        try:
            self._commit(self._xf(yaw, at, verts), faces, key, None, 0.0)
        finally:
            self.uvo = (-1.0, 0.0)

    def _row_curve(self, pts, closed=False):
        pts = [tuple(p) for p in pts]
        if closed:
            pts = pts + [pts[0]]
        cum = [0.0]
        for a, b in zip(pts, pts[1:]):
            cum.append(cum[-1] + math.hypot(b[0] - a[0], b[1] - a[1]))
        return pts, cum

    def sandbag_path(self, pts, courses=4, closed=False, out=1, bag=(0.64, 0.34, 0.2), inner='bulge', ring=5, top_round=True, burst=0.04,
                     slump=0.05, tints=(0.55, 0.28, 0.17), base_y=-0.01, core=True, corner_deg=38, seed=None, lod=0, gaps=()):
        """A sandbag wall along the plan polyline `pts` ((x, z) points). Staggered courses, a real bag row on the `out` side (out = +1 -> the
        local +z / left of travel, -1 the other), `inner` = 'bags' | 'bulge' (cheap scalloped loft) | 'none' on the other face. Straight runs meet at
        corners with alternating overlap (running bond); smooth polylines (arcs) are treated as one curve. A hidden earth core fills the middle.
        lod 2: a single scalloped block per course (far view). Returns the wall height."""
        rng = random.Random(seed if seed is not None else self.rng.random())
        pts = [tuple(p) for p in pts]
        n = len(pts)
        # split into runs at sharp corners
        def turn(i):
            a, b, c = pts[(i - 1) % n], pts[i], pts[(i + 1) % n]
            u1 = (b[0] - a[0], b[1] - a[1]); u2 = (c[0] - b[0], c[1] - b[1])
            l1, l2 = math.hypot(*u1), math.hypot(*u2)
            if l1 < 1e-6 or l2 < 1e-6:
                return 0.0
            return math.degrees(math.acos(max(-1, min(1, (u1[0] * u2[0] + u1[1] * u2[1]) / (l1 * l2)))))
        cut = [i for i in range(n) if (closed or 0 < i < n - 1) and turn(i) > corner_deg]
        runs = []
        if closed:
            if not cut:
                runs.append((pts + [pts[0]], False, False))
            else:
                order = cut[cut.index(cut[0]):] + cut[:cut.index(cut[0])]
                for a_i, b_i in zip(order, order[1:] + order[:1]):
                    seq = [pts[a_i]]
                    j = a_i
                    while True:
                        j = (j + 1) % n
                        seq.append(pts[j])
                        if j == b_i:
                            break
                    runs.append((seq, True, True))
        else:
            idx = [0] + cut + [n - 1]
            for a_i, b_i in zip(idx, idx[1:]):
                runs.append((pts[a_i:b_i + 1], a_i != 0, b_i != n - 1))
        bl, bw, bh = bag
        pitch_h = bh * 0.92
        total_h = 0.0
        for ri, (rp, c0, c1) in enumerate(runs):
            rp, cum = self._row_curve(rp)
            Ltot = cum[-1]
            if Ltot < 0.2:
                continue
            def at_s(sv):
                sv = max(0.0, min(Ltot, sv))
                for i in range(len(cum) - 1):
                    if sv <= cum[i + 1] + 1e-9:
                        t = (sv - cum[i]) / max(cum[i + 1] - cum[i], 1e-6)
                        a, b = rp[i], rp[i + 1]
                        ux, uz = (b[0] - a[0]) / max(cum[i + 1] - cum[i], 1e-6), (b[1] - a[1]) / max(cum[i + 1] - cum[i], 1e-6)
                        return (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t), (ux, uz)
                return rp[-1], (1, 0)
            y = base_y
            for c in range(courses):
                top = c == courses - 1
                hc = bh * (0.9 + 0.2 * c / max(1, courses - 1))
                par = (c + ri) % 2
                s0 = -bw * 0.95 if (c0 and par == 0) else (bw * 0.95 if c0 else 0.0)
                s1 = Ltot + bw * 0.95 if (c1 and par == 1) else (Ltot - bw * 0.95 if c1 else Ltot)
                free = not c0 and not c1
                if not c0 and Ltot > 2 * bw:   # free end: a header bag across the wall closes it
                    (hx, hz), (hux, huz) = at_s(0.0)
                    hsz = (bw * 2 * 0.96, bw * 0.9, hc * 1.18)
                    self.bag((hx + hux * bw * 0.45, y, hz + huz * bw * 0.45), math.degrees(math.atan2(-hux, -huz)) + rng.uniform(-5, 5), hsz, rng.randrange(4), ring, 0.0, rng.choice(self.SANDBAG_KEYS))
                    s0 = bw * 0.95
                if not c1 and Ltot > 2 * bw:
                    (hx, hz), (hux, huz) = at_s(Ltot)
                    hsz = (bw * 2 * 0.96, bw * 0.9, hc * 1.18)
                    self.bag((hx - hux * bw * 0.45, y, hz - huz * bw * 0.45), math.degrees(math.atan2(-hux, -huz)) + rng.uniform(-5, 5), hsz, rng.randrange(4), ring, 0.0, rng.choice(self.SANDBAG_KEYS))
                    s1 = Ltot - bw * 0.95
                span = s1 - s0
                if span < 0.15:
                    y += hc * 0.8
                    continue
                m = max(1, round(span / (bl * 0.92)))
                cuts = [s0 + span * i / m for i in range(m + 1)]
                if free and c % 2 == 1 and m > 1:   # running bond: shift the joints half a bag on odd courses (half bags at the ends)
                    cuts = [s0] + [s0 + span * (i + 0.5) / m for i in range(m)] + [s1]
                for rowi, (side, kind) in enumerate(((out, 'bags'), (-out, inner))):
                    if kind in ('none', 'earth'):
                        continue
                    off = side * bw / 2 * 0.98
                    for ci in range(len(cuts) - 1):
                        sa, sb = cuts[ci], cuts[ci + 1]
                        if any(g[0] < (sa + sb) / 2 < g[1] for g in gaps):
                            continue
                        sm = (sa + sb) / 2
                        (px, pz), (ux, uz) = at_s(sm)
                        nx, nz = -uz, ux
                        L_ = (sb - sa) * rng.uniform(1.0, 1.1)
                        if kind == 'bags' and lod < 2:
                            wr = rng.random()
                            if wr < burst and c >= 1:
                                # burst bag: spilled earth mound
                                self.blob('m:sandbag_earth', (px + nx * off, y + 0.04, pz + nz * off), (L_ * 0.45, 0.07, bw * 0.55), seg=6, rings=2, jitter=0.18)
                                continue
                            tint = rng.choices(self.SANDBAG_KEYS, weights=tints if c > 0 else (0.3, 0.4, 0.3))[0]
                            sl = rng.uniform(5, 12) * rng.choice((-1, 1)) if rng.random() < slump and not top else 0.0
                            var = rng.randrange(4) if not top else rng.choice((1, 3))
                            yaw = math.degrees(math.atan2(-uz, ux)) + rng.uniform(-6, 6)
                            sz = (L_, bw * rng.uniform(0.95, 1.08), hc * 1.22 * rng.uniform(0.94, 1.1) * (1.1 if top and top_round else 1.0))
                            jx = rng.uniform(-0.02, 0.02)
                            self.bag((px + nx * (off + jx), y, pz + nz * (off + jx)), yaw, sz, var, ring, sl, tint)
                        elif kind in ('bulge', 'bags'):
                            self._bulge(rng, at_s, sa, sb, side * bw * 0.9, y, hc * 1.05, 0.15 if lod < 2 else 0.06, side, tints)
                y += hc * 0.8
        total_h = y
        if inner == 'earth':   # packed earth banked against the inward face instead of a second row of bags
            for ri, (rp, c0, c1) in enumerate(runs):
                rp2, cum = self._row_curve(rp)
                for i in range(len(rp2) - 1):
                    a, b = rp2[i], rp2[i + 1]
                    L2 = cum[i + 1] - cum[i]
                    if L2 < 0.15:
                        continue
                    ux, uz = (b[0] - a[0]) / L2, (b[1] - a[1]) / L2
                    nx, nz = -out * (-uz), -out * ux      # inward
                    ext = 0.35
                    def Q(s_, off, yy):
                        return (a[0] + ux * s_ + nx * off, yy, a[1] + uz * s_ + nz * off)
                    s0_, s1_ = (-ext if (i == 0 and c0) else 0.0), L2 + (ext if (i == len(rp2) - 2 and c1) else 0.0)
                    self.quad('t:earth', Q(s0_, bw * 0.45, total_h * 0.92), Q(s1_, bw * 0.45, total_h * 0.92), Q(s1_, bw * 0.45 + 1.1, 0.02), Q(s0_, bw * 0.45 + 1.1, 0.02), up_hint=(0, 1, 0), cell=0.9)
        if core:
            for ri, (rp, c0, c1) in enumerate(runs):
                rp2, cum = self._row_curve(rp)
                for i in range(len(rp2) - 1):
                    a, b = rp2[i], rp2[i + 1]
                    L2 = cum[i + 1] - cum[i]
                    if L2 < 0.2:
                        continue
                    yawc = math.degrees(math.atan2(-(b[1] - a[1]), b[0] - a[0]))
                    self.box('m:sandbag_earth', (L2 - 0.1, total_h - max(base_y, 0.0) - 0.12, bw * 1.5), ((a[0] + b[0]) / 2, max(base_y, 0.0) + 0.04, (a[1] + b[1]) / 2), yaw=yawc, bevel=0.0)
        return total_h

    def _bulge(self, rng, at_s, sa, sb, off, y, hc, bulge, side, tints):
        """One bag-sized scalloped panel (12 tris): the cheap face of a sandbag wall (hidden-side rows, far LOD)."""
        cols = 4
        tint = rng.choices(self.SANDBAG_KEYS, weights=tints)[0]
        rows = [(0.0, 0.3), (0.5, 1.0), (1.0, 0.35)]
        verts = []
        for r_, (fy, bf) in enumerate(rows):
            for i in range(cols):
                sv = sa + (sb - sa) * i / (cols - 1)
                (px, pz), (ux, uz) = at_s(sv)
                nx, nz = -uz, ux
                u = i / (cols - 1)
                dd = off + side * bulge * bf * math.sin(math.pi * u) ** 0.8 * rng.uniform(0.8, 1.15)
                verts.append((px + nx * dd, y + hc * fy, pz + nz * dd))
        faces = []
        for r_ in range(len(rows) - 1):
            for i in range(cols - 1):
                p = r_ * cols + i
                faces.append((p, p + 1, p + cols + 1, p + cols))
        (px, pz), (ux, uz) = at_s((sa + sb) / 2)
        hint = (side * -uz, 0.0, side * ux)
        self.uvo = (rng.random() * 3.0, rng.random())
        try:
            self._commit(verts, faces, tint, None, 0.0, closed=False, up_hint=hint)
        finally:
            self.uvo = (-1.0, 0.0)

    def sandbag_arc(self, centre, r, a0, a1, step=0.7, **kw):
        """Sandbag wall along an arc (degrees, 0 = +x, counter-clockwise seen from above with z up the screen)."""
        n = max(2, int(abs(a1 - a0) * math.pi / 180 * r / step))
        pts = [(centre[0] + r * math.cos(math.radians(a0 + (a1 - a0) * i / n)), centre[1] + r * math.sin(math.radians(a0 + (a1 - a0) * i / n))) for i in range(n + 1)]
        return self.sandbag_path(pts, corner_deg=60, **kw)

    def sandbag_stack(self, centre, n=(3, 2), yaw=0.0, y0=0.0, **kw):
        """Loose pile of bags (supply dump): rows x columns of lying bags, a few on top."""
        rows, cols = n
        c, s = math.cos(math.radians(yaw)), math.sin(math.radians(yaw))
        for j in range(rows):
            cnt = cols + (1 if j % 2 else 0)
            for i in range(cnt):
                x = (i - (cnt - 1) / 2) * 0.58
                self.bag((centre[0] + x * c, y0 + j * 0.17, centre[1] - x * s), yaw + self.r(-7, 7), (0.6, 0.34, 0.18), self.rng.randrange(4), 6, self.r(-3, 3),
                         self.rng.choice(self.SANDBAG_KEYS))

    # ------------------------------------------------------------ walls
    def wall(self, key_fn, a, b, height, out, cell=0.6, openings=(), top_fn=None, base=0.0, yticks=(), bevel_ends=True, tile=None, thick=0.0, cap=0.0, cap_key='t:plaster'):
        """A wall panel from plan point a to b (x, z), facing `out`. key_fn(x_along, y) -> key per cell (so a blue band or a patch
        can be a different strip). openings: (centre_along, y0, w, h) are left open. top_fn(x_along) -> top height (ragged ruins).
        Returns the along-length frame so callers can fit frames to the openings."""
        ax, az = b[0] - a[0], b[1] - a[1]
        L = math.hypot(ax, az)
        ux, uz = ax / L, az / L
        xs = {0.0, L}
        n = max(1, round(L / cell))
        xs |= {L * i / n for i in range(n + 1)}
        ys = {base, height}
        m = max(1, round((height - base) / cell))
        ys |= {base + (height - base) * i / m for i in range(m + 1)}
        ys |= set(yticks)
        for (c, y0, w, h) in openings:
            xs |= {c - w / 2, c + w / 2}
            ys |= {y0, y0 + h}
        xs = sorted(xs)
        ys = sorted(ys)
        def inside_open(cx, cy):
            return any(abs(cx - c) < w / 2 - 1e-6 and y0 < cy < y0 + h - 1e-6 for (c, y0, w, h) in openings)
        groups = {}
        for i in range(len(xs) - 1):
            for j in range(len(ys) - 1):
                cx, cy = (xs[i] + xs[i + 1]) / 2, (ys[j] + ys[j + 1]) / 2
                if inside_open(cx, cy):
                    continue
                top = top_fn(cx) if top_fn else height
                if cy > top:
                    continue
                groups.setdefault(key_fn(cx, cy), []).append((i, j))
        for key, cells in groups.items():
            verts, faces, idx = [], [], {}
            def vid(i, j):
                if (i, j) not in idx:
                    x, y = xs[i], ys[j]
                    if top_fn:
                        y = min(y, max(top_fn(x), 0.05)) if j == len(ys) - 1 or True else y
                    idx[(i, j)] = len(verts)
                    verts.append((a[0] + ux * x, y, a[1] + uz * x))
                return idx[(i, j)]
            for (i, j) in cells:
                faces.append((vid(i, j), vid(i + 1, j), vid(i + 1, j + 1), vid(i, j + 1)))
            self._commit(verts, faces, key, tile, 0.0, closed=False, up_hint=(out[0], 0.0, out[1]))
        if cap:   # wall-top thickness along every column's highest kept cell
            tops = {}
            for cells in groups.values():
                for (i, j) in cells:
                    tops[i] = max(tops.get(i, -1), j)
            for i, j in tops.items():
                def Y(x):
                    return min(ys[j + 1], max(top_fn(x), 0.05)) if top_fn else ys[j + 1]
                p0 = (a[0] + ux * xs[i], Y(xs[i]), a[1] + uz * xs[i])
                p1 = (a[0] + ux * xs[i + 1], Y(xs[i + 1]), a[1] + uz * xs[i + 1])
                q0 = (p0[0] - out[0] * cap, p0[1], p0[2] - out[1] * cap)
                q1 = (p1[0] - out[0] * cap, p1[1], p1[2] - out[1] * cap)
                self._commit([p0, p1, q1, q0], [(0, 1, 2, 3)], cap_key, None, 0.0, closed=False, up_hint=(0, 1, 0))
        return (ux, uz, L)

    def reveal(self, key, a, ux_uz, opening, depth, out):
        """Inner faces of an opening in a wall (the thickness of the wall seen through the hole)."""
        ux, uz, _ = ux_uz
        c, y0, w, h = opening
        def P(x, y, d):
            return (a[0] + ux * x - out[0] * d, y, a[1] + uz * x - out[1] * d)
        for p0, p1, hint in (((c - w / 2, y0), (c - w / 2, y0 + h), (ux, 0, uz)), ((c + w / 2, y0), (c + w / 2, y0 + h), (-ux, 0, -uz)),
                             ((c - w / 2, y0), (c + w / 2, y0), (0, 1, 0)), ((c - w / 2, y0 + h), (c + w / 2, y0 + h), (0, -1, 0))):
            self._commit([P(p0[0], p0[1], 0), P(p1[0], p1[1], 0), P(p1[0], p1[1], depth), P(p0[0], p0[1], depth)], [(0, 1, 2, 3)], key, None, 0.0, closed=False, up_hint=hint)

    # ------------------------------------------------------------ roofs
    def thatch_hip(self, centre, w, d, y0, h, ridge, over=0.4, thick=0.34, sag=0.1, cell=0.45, holes=(), seed=3, rim='r:thatch_edge', top='t:thatch', soffit='t:thatch'):
        """Hipped thatch roof on an (w x d) plan with overhang `over`: soft-min of the four planes so hips and ridge are rounded,
        a mid-slope droop, noisy lumps, ragged eaves and a rim of cut straw. holes: (x, z, radius) in plan (local to centre)."""
        cx, cz = centre
        hw, hd = w / 2 + over, d / 2 + over
        rl = ridge / 2
        kx = h / max(hw - rl, 0.3)
        kz = h / hd
        rnd = random.Random(seed)
        nx, nz = max(4, round(2 * hw / cell)), max(4, round(2 * hd / cell))
        ph = [[rnd.random() for _ in range(nz + 1)] for _ in range(nx + 1)]
        def smin(a, b, k=0.35):
            hh = max(k - abs(a - b), 0.0) / k
            return min(a, b) - hh * hh * k * 0.25
        def H(x, z):
            ex = hw - abs(x)
            ez = hd - abs(z)
            if ex < 0 or ez < 0:
                return 0.0
            y = smin(smin(kx * max(ex, 0) , kz * max(ez, 0)), h)
            y = smin(y, h, 0.5)
            mid = math.sin(min(ez / hd, 1) * math.pi) * math.sin(min(ex / hw, 1) * math.pi)
            return max(y - sag * mid + 0.05 * math.sin(x * 1.7 + seed) * math.sin(z * 1.3 + seed * 2), 0.0)
        pts = {}
        def P(i, j):
            if (i, j) not in pts:
                x = -hw + 2 * hw * i / nx
                z = -hd + 2 * hd * j / nz
                edge = i in (0, nx) or j in (0, nz)
                y = H(x, z)
                if edge:
                    y = max(0.0, 0.0 + rnd.uniform(-0.06, 0.05))
                pts[(i, j)] = (x, y, z)
            return pts[(i, j)]
        def in_hole(i, j):
            x = -hw + 2 * hw * (i + 0.5) / nx
            z = -hd + 2 * hd * (j + 0.5) / nz
            return any(math.hypot(x - hx, z - hz) < r * (0.8 + 0.35 * ph[i][j]) for hx, hz, r in holes)
        top_v, top_f, vid = [], [], {}
        def V(i, j):
            if (i, j) not in vid:
                x, y, z = P(i, j)
                vid[(i, j)] = len(top_v)
                top_v.append((cx + x, y0 + y + (thick if 0 < i < nx and 0 < j < nz else thick * (0.85 + 0.3 * ph[i][j])), cz + z))
            return vid[(i, j)]
        solid = {}
        for i in range(nx):
            for j in range(nz):
                solid[(i, j)] = not in_hole(i, j)
        for (i, j), s in solid.items():
            if s:
                top_f.append((V(i, j), V(i + 1, j), V(i + 1, j + 1), V(i, j + 1)))
        self._commit(top_v, top_f, top, None, 0.0, closed=False, up_hint=(0, 1, 0))
        # underside (soffit): the same grid, lowered by the thickness, facing down, only on solid cells
        un_v, un_f, uid = [], [], {}
        def U(i, j):
            if (i, j) not in uid:
                x, y, z = P(i, j)
                uid[(i, j)] = len(un_v)
                un_v.append((cx + x, y0 + y * 0.97, cz + z))
            return uid[(i, j)]
        for (i, j), s in solid.items():
            if s:
                un_f.append((U(i, j), U(i + 1, j), U(i + 1, j + 1), U(i, j + 1)))
        self._commit(un_v, un_f, soffit, None, 0.0, closed=False, up_hint=(0, -1, 0))
        # rim: skirts along the outer eave and round every hole, in cut-straw strip
        sk_v, sk_f = [], []
        def skirt(p, q, hint):
            base = len(sk_v)
            sk_v.extend([(cx + p[0], y0 + p[1] * 0.97, cz + p[2]), (cx + q[0], y0 + q[1] * 0.97, cz + q[2]),
                         (cx + q[0], y0 + q[1] + thick, cz + q[2]), (cx + p[0], y0 + p[1] + thick, cz + p[2])])
            sk_f.append((base, base + 1, base + 2, base + 3))
            sk_h.append(hint)
        sk_h = []
        for (i, j), s in solid.items():
            if not s:
                continue
            for di, dj, a, b, hint in ((0, -1, (i, j), (i + 1, j), (0, 0, -1)), (0, 1, (i, j + 1), (i + 1, j + 1), (0, 0, 1)),
                                       (-1, 0, (i, j), (i, j + 1), (-1, 0, 0)), (1, 0, (i + 1, j), (i + 1, j + 1), (1, 0, 0))):
                ni, nj = i + di, j + dj
                if 0 <= ni < nx and 0 <= nj < nz and solid[(ni, nj)]:
                    continue
                skirt(P(*a), P(*b), hint)
        for f, hint in zip(sk_f, sk_h):
            self._commit([sk_v[k] for k in f], [(0, 1, 2, 3)], rim, None, 0.0, closed=False, up_hint=hint)
        return H

    # ------------------------------------------------------------ finish
    def finalize(self, wobble=0.0, ao_rays=10, ao_dist=2.2):
        bm = self.bm
        bm.verts.ensure_lookup_table()
        bm.faces.ensure_lookup_table()
        if wobble:
            s = self.seed
            for v in bm.verts:
                x, y, z = v.co
                hf = min(max((z - 0.15) / 2.0, 0.0), 1.0)
                if hf <= 0:
                    continue
                v.co.x += wobble * hf * (math.sin(y * 0.55 + z * 0.9 + s) * 0.6 + math.sin(x * 0.8 - y * 1.3 + s * 2) * 0.4)
                v.co.y += wobble * hf * (math.sin(x * 0.6 + z * 0.8 + s * 3) * 0.6 + math.sin(y * 0.9 + x * 1.1) * 0.4)
        bm.normal_update()
        self._uv(bm)
        self._colours(bm, ao_rays, ao_dist)

    def _uv(self, bm):
        uvl = bm.loops.layers.uv.new('UVMap')
        kl, tl = bm.faces.layers.int['key'], bm.faces.layers.float['tile']
        uol, vol = bm.faces.layers.float['uoff'], bm.faces.layers.float['voff']
        up = Vector((0, 0, 1))
        for f in bm.faces:
            key = _keys[f[kl]]
            kind, _, name = key.partition(':')
            n = f.normal
            tile = f[tl]
            loops = f.loops
            P = [l.vert.co for l in loops]
            if key == 'team':
                for l in loops:
                    l[uvl].uv = (0.5, 0.5)
            elif kind == 't':
                if abs(n.z) > 0.92:
                    ua, va = Vector((1, 0, 0)), Vector((0, 1, 0))
                else:
                    va = (up - n * up.dot(n)).normalized()
                    ua = va.cross(n)
                for l in loops:
                    p = l.vert.co
                    l[uvl].uv = (p.dot(ua) / tile, p.dot(va) / tile)
            elif kind == 'm' and (name.startswith('sandbag') or name == 'camo_net'):
                # burlap weave at true scale: world-space U, V stepped inside the strip (never leaves it); one offset per bag
                v0, v1 = STRIPS['m']['camo' if name == 'camo_net' else name]
                span = (v1 - v0) * tile
                if abs(n.z) > 0.7:
                    a, b = Vector((1, 0, 0)), Vector((0, 1, 0))
                else:
                    a = n.cross(up)
                    a = a.normalized() if a.length > 1e-6 else Vector((1, 0, 0))
                    b = up
                uo, vo = f[uol], f[vol]
                if uo < 0:
                    uo, vo = ((hash((round(f.calc_center_median().x, 1), round(f.calc_center_median().y, 1))) % 997) / 997.0 * 3.7), 0.0
                ts = [p.dot(b) / span + vo for p in P]
                lo, hi = min(ts), max(ts)
                base = lo - math.floor(lo)
                if base + (hi - lo) > 1.0:
                    base = max(0.0, 1.0 - (hi - lo))
                for l, t in zip(loops, ts):
                    tv = min(1.0, max(0.0, base + (t - lo)))
                    l[uvl].uv = (l.vert.co.dot(a) / tile + uo, v0 + (v1 - v0) * (0.02 + 0.96 * tv))
            elif kind in ('r', 'm', 'u'):
                v0, v1 = STRIPS[kind][name]
                edges = [(P[(i + 1) % len(P)] - P[i]) for i in range(len(P))]
                a = max(edges, key=lambda e: e.length)
                if a.length < 1e-6:
                    a = Vector((1, 0, 0))
                a = a.normalized()
                b = n.cross(a)
                ts = [p.dot(b) for p in P]
                lo, hi = min(ts), max(ts)
                off = (hash((round(f.calc_center_median().x, 1), round(f.calc_center_median().y, 1), round(f.calc_center_median().z, 1))) % 997) / 997.0 * 3.7
                for l, t in zip(loops, ts):
                    tv = 0.5 if hi - lo < 1e-5 else (t - lo) / (hi - lo)
                    l[uvl].uv = (l.vert.co.dot(a) / tile + off, v0 + (v1 - v0) * tv)
            else:   # decal: map the face's own extent onto its cell
                cell = DECAL_CELL[name]
                cx0, cy0 = (cell % 2) * 0.5, 1.0 - (cell // 2 + 1) * 0.5
                edges = [(P[(i + 1) % len(P)] - P[i]) for i in range(len(P))]
                a = max(edges, key=lambda e: e.length).normalized()
                b = n.cross(a)
                us = [p.dot(a) for p in P]
                ts = [p.dot(b) for p in P]
                for l, u, t in zip(loops, us, ts):
                    l[uvl].uv = (cx0 + 0.5 * (u - min(us)) / max(max(us) - min(us), 1e-5), cy0 + 0.5 * (t - min(ts)) / max(max(ts) - min(ts), 1e-5))

    def _colours(self, bm, rays, dist):
        col = bm.loops.layers.float_color.new('Col')
        ml, sl, gl = bm.faces.layers.int['team'], bm.faces.layers.float['soot'], bm.faces.layers.int['grp']
        tree = BVHTree.FromBMesh(bm)
        rnd = random.Random(7)
        soot = [(Vector(lib.pt(x, y, z)), r, s) for x, y, z, r, s in self.soot_pts]
        ao, wear = {}, {}
        for v in bm.verts:
            n = v.normal if v.normal.length > 0.1 else Vector((0, 0, 1))
            if not v.link_faces:
                continue
            org = v.co + n * 0.03
            t1 = n.orthogonal().normalized()
            t2 = n.cross(t1)
            hit = 0.0
            for k in range(rays):
                r1, r2 = rnd.random(), rnd.random()
                rr = math.sqrt(r1)
                d = (t1 * math.cos(math.tau * r2) * rr + t2 * math.sin(math.tau * r2) * rr + n * math.sqrt(max(0.0, 1 - r1))).normalized()
                loc, nrm, idx, dd = tree.ray_cast(org, d, dist)
                if loc is not None:
                    hit += 1.0 - dd / dist * 0.6
            a = 1.0 - 0.85 * hit / rays
            a *= 0.55 + 0.45 * min(max(v.co.z / 0.6, 0.0), 1.0)   # ground contact
            for sp, rad, st in soot:
                dd = (v.co - sp).length
                if dd < rad:
                    a *= 1.0 - st * (1 - dd / rad) ** 0.7
            ao[v.index] = max(a, 0.05)
            # wear: convex edges catch the light and lose paint
            w = 0.0
            for e in v.link_edges:
                if len(e.link_faces) == 2:
                    ang = e.calc_face_angle(0)
                    if e.is_convex:
                        w = max(w, min(ang / 1.3, 1.0))
            w = min(1.0, w * 0.9 + 0.12 * (math.sin(v.co.x * 2.1 + v.co.y * 1.7) * math.sin(v.co.z * 3.1) * 0.5 + 0.5))
            wear[v.index] = w
        for f in bm.faces:
            team = 1.0 if f[ml] else 0.0
            fn = self.cloth_weights.get(self.groups[f[gl]])
            for l in f.loops:
                r, g, b = ao.get(l.vert.index, 1.0), wear.get(l.vert.index, 0.0), 0.0
                if team:
                    r = 1.0          # cloth is double-sided: its faces would occlude each other
                if fn:
                    r, g, b = 1.0, fn(l.vert.co), fn(l.vert.co)
                l[col] = (r, g, b, team)

    # ------------------------------------------------------------ output
    def stats(self):
        return sum(len(f.verts) - 2 for f in self.bm.faces)

    def _materials(self, textured=False):
        mats = {}
        def tex(path, nonc=False):
            st = os.path.join(STAGE_TEX, path)
            img = bpy.data.images.load(st if os.path.exists(st) else os.path.join(TEX, path), check_existing=True)
            img.colorspace_settings.name = 'Non-Color' if nonc else 'sRGB'
            return img
        def make(name, albedo, normal=None, mask=None, alpha=False, flat=None):
            m = bpy.data.materials.new(name)
            m.use_nodes = True
            nt = m.node_tree
            b = nt.nodes['Principled BSDF']
            if flat or not textured:
                flat = flat or (0.5, 0.5, 0.5, 1)
                b.inputs['Base Color'].default_value = flat
                b.inputs['Roughness'].default_value = 0.7
                m.diffuse_color = flat
                return m
            t = nt.nodes.new('ShaderNodeTexImage')
            t.image = tex(albedo)
            vc = nt.nodes.new('ShaderNodeVertexColor')
            vc.layer_name = 'Col'
            sep = nt.nodes.new('ShaderNodeSeparateColor')
            nt.links.new(vc.outputs['Color'], sep.inputs['Color'])
            mul = nt.nodes.new('ShaderNodeMath')
            mul.operation = 'MULTIPLY_ADD'
            mul.inputs[1].default_value = 0.65
            mul.inputs[2].default_value = 0.35
            nt.links.new(sep.outputs['Red'], mul.inputs[0])
            mix = nt.nodes.new('ShaderNodeMix')
            mix.data_type = 'RGBA'
            mix.blend_type = 'MULTIPLY'
            mix.inputs['Factor'].default_value = 1.0
            nt.links.new(t.outputs['Color'], mix.inputs['A'])
            gray = nt.nodes.new('ShaderNodeCombineColor')
            nt.links.new(mul.outputs['Value'], gray.inputs[0])
            nt.links.new(mul.outputs['Value'], gray.inputs[1])
            nt.links.new(mul.outputs['Value'], gray.inputs[2])
            nt.links.new(gray.outputs['Color'], mix.inputs['B'])
            nt.links.new(mix.outputs['Result'], b.inputs['Base Color'])
            if normal:
                n = nt.nodes.new('ShaderNodeNormalMap')
                nt.links.new(nt.nodes.new('ShaderNodeTexImage').outputs['Color'], n.inputs['Color']) if False else None
                nt2 = nt.nodes.new('ShaderNodeTexImage')
                nt2.image = tex(normal, True)
                nt.links.new(nt2.outputs['Color'], n.inputs['Color'])
                nt.links.new(n.outputs['Normal'], b.inputs['Normal'])
            if mask:
                mt = nt.nodes.new('ShaderNodeTexImage')
                mt.image = tex(mask, True)
                ms = nt.nodes.new('ShaderNodeSeparateColor')
                nt.links.new(mt.outputs['Color'], ms.inputs['Color'])
                nt.links.new(ms.outputs['Red'], b.inputs['Metallic'])
                inv = nt.nodes.new('ShaderNodeMath')
                inv.operation = 'SUBTRACT'
                inv.inputs[0].default_value = 1.0
                nt.links.new(mt.outputs['Alpha'], inv.inputs[1])
                nt.links.new(inv.outputs['Value'], b.inputs['Roughness'])
            if alpha:
                clip = nt.nodes.new('ShaderNodeMath')
                clip.operation = 'GREATER_THAN'
                clip.inputs[1].default_value = 0.5
                nt.links.new(t.outputs['Alpha'], clip.inputs[0])
                nt.links.new(clip.outputs['Value'], b.inputs['Alpha'])
                m.blend_method = 'BLEND' if hasattr(m, 'blend_method') else None
            return m
        team = os.environ.get('YF_TEAM', '4d5257')   # the real German team colour
        tc = tuple((int(team[i:i + 2], 16) / 255) ** 2.2 for i in (0, 2, 4)) + (1,)
        mats['TeamColor'] = make('TeamColor', None, flat=tc)
        mats['YF_RuralTrim'] = make('YF_RuralTrim', 'Rural_Trim_A.png', 'Rural_Trim_N.png', 'Rural_Trim_M.png')
        mats['YF_MilTrim'] = make('YF_MilTrim', 'Military_Trim_A.png', 'Military_Trim_N.png', 'Military_Trim_M.png')
        for k, nm in TILE_MAT.items():
            mats[nm] = make(nm, f'Tile_{k.capitalize()}_A.png', f'Tile_{k.capitalize()}_N.png')
        if os.path.exists(os.path.join(STAGE_TEX, 'Urban_Trim_A.png')):
            mats['YF_UrbanTrim'] = make('YF_UrbanTrim', 'Urban_Trim_A.png', 'Urban_Trim_N.png', 'Urban_Trim_M.png')
        mats['YF_Decals'] = make('YF_Decals', 'Bld_Decals.png', alpha=True)
        return mats

    def objects(self, split_groups=True):
        """One Blender object per group (Main, Garden, Stage...), each with only the materials it uses."""
        mats = self._materials(False)
        out = []
        kl, gl = self.bm.faces.layers.int['key'], self.bm.faces.layers.int['grp']
        for gi, gname in enumerate(self.groups):
            bm = self.bm.copy()
            gl2 = bm.faces.layers.int['grp']
            kill = [f for f in bm.faces if f[gl2] != gi]
            if kill:
                bmesh.ops.delete(bm, geom=kill, context='FACES')
            bm.verts.ensure_lookup_table()
            if not bm.faces:
                bm.free()
                continue
            if os.environ.get('YF_FLIPX'):      # Unity's FBX import mirrors x: bake the mirror in so asymmetric buildings keep their handedness
                for v in bm.verts:
                    v.co.x = -v.co.x
                bmesh.ops.reverse_faces(bm, faces=bm.faces[:])
            me = bpy.data.meshes.new(gname)
            kl2 = bm.faces.layers.int['key']
            used = sorted({mat_name(_keys[f[kl2]]) for f in bm.faces})
            for f in bm.faces:
                f.material_index = used.index(mat_name(_keys[f[kl2]]))
                sv = f[bm.faces.layers.int['smooth']]
                f.smooth = sv > 0
            if any(f.smooth for f in bm.faces):
                for e in bm.edges:   # logs: smooth round the barrel, crisp at the cut ends
                    fs = e.link_faces
                    if len(fs) == 2 and fs[0].smooth and fs[1].smooth and bm.faces.layers.int['smooth'] and fs[0][bm.faces.layers.int['smooth']] == 2 and e.calc_face_angle(0) > math.radians(50):
                        e.smooth = False
                    if len(fs) == 2 and (not fs[0].smooth or not fs[1].smooth):
                        e.smooth = False
            bm.to_mesh(me)
            bm.free()
            for nm in used:
                me.materials.append(mats[nm])
            ob = bpy.data.objects.new(gname, me)
            bpy.context.scene.collection.objects.link(ob)
            out.append(ob)
        return out

    def _lods(self, objs, name, ratios):
        """Name the single mesh Name_LOD0 and add decimated copies Name_LOD1.. (Unity builds a LODGroup from the suffixes)."""
        base = objs[0]
        base.name = name + '_LOD0'
        base.data.name = name + '_LOD0'
        out = [base]
        for i, r in enumerate(ratios, 1):
            o = base.copy()
            o.data = base.data.copy()
            o.name = o.data.name = f'{name}_LOD{i}'
            bpy.context.scene.collection.objects.link(o)
            m = o.modifiers.new('dec', 'DECIMATE')
            m.ratio = r
            m.use_collapse_triangulate = True
            bpy.context.view_layer.objects.active = o
            bpy.ops.object.select_all(action='DESELECT')
            o.select_set(True)
            bpy.ops.object.modifier_apply(modifier='dec')
            out.append(o)
        return out

    def export(self, name, folder='Buildings', extra_empties=(), lods=()):
        objs = self.objects()
        if lods:
            objs = self._lods(objs, name, lods)
        rootdir = os.environ.get('YF_EXPORT_DIR') or os.path.join(ROOT, 'Assets', '_Project', 'Models', folder)   # Berlin kit: staging until the previews are approved
        os.makedirs(rootdir, exist_ok=True)
        for nm, loc in extra_empties:
            e = bpy.data.objects.new(nm, None)
            e.location = lib.pt(*loc)
            bpy.context.scene.collection.objects.link(e)
        bpy.ops.object.select_all(action='SELECT')
        bpy.ops.export_scene.fbx(filepath=os.path.join(rootdir, name + '.fbx'), use_selection=True, object_types={'MESH', 'EMPTY'},
                                 apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', bake_space_transform=True,
                                 mesh_smooth_type='FACE', add_leaf_bones=False, path_mode='COPY', embed_textures=False)
        tris = {o.name: sum(len(p.vertices) - 2 for p in o.data.polygons) for o in objs}
        print(f'MODEL {folder}/{name}.fbx: {sum(tris.values())} triangles {tris}')
        for o in objs[1:] if lods else []:      # previews show LOD0 only
            bpy.data.objects.remove(o, do_unlink=True)
        return objs[:1] if lods else objs


# ---------------------------------------------------------------- preview
def preview(out, target=(0, 1.5, 0), views=('rts',), size=(1280, 720), samples=48, extra=None, ground=(0.15, 0.115, 0.045), dist=34.0, close=1.0):
    """Renders at the game's RTS camera (pitch 48 deg, vertical FOV 32) under the Kursk sun (40 deg up, from 225 deg yaw), or a close-up.
    views: 'rts', 'closeA' (3/4 view near ground), 'closeB'. One PNG per view: <out>_<view>.png"""
    scene = bpy.context.scene
    for ob in list(scene.objects):   # a second call replaces the first call's rig
        if ob.name.split('.')[0] in ('sun', 'cam', 'PreviewGround'):
            bpy.data.objects.remove(ob)
    tex = Kit._materials(None, True) if not any(m.name.startswith('YF_RuralTrim') and m.use_nodes and len(m.node_tree.nodes) > 3 for m in bpy.data.materials) else {m.name: m for m in bpy.data.materials if m.use_nodes and len(m.node_tree.nodes) > 3}   # the export used flat stand-ins; the render needs the real textures
    for ob in scene.objects:
        if ob.type == 'MESH':
            for i, sl in enumerate(ob.material_slots):
                if sl.material and sl.material.name.split('.')[0] in tex:
                    sl.material = tex[sl.material.name.split('.')[0]]
    scene.render.engine = 'CYCLES'
    lib.use_gpu(scene)
    scene.cycles.samples = samples
    scene.cycles.use_denoising = True
    scene.render.resolution_x, scene.render.resolution_y = size
    scene.view_settings.view_transform = 'Standard'
    scene.view_settings.look = 'None'
    w = bpy.data.worlds.new('w')
    scene.world = w
    w.use_nodes = True
    nt = w.node_tree
    for n in list(nt.nodes):
        nt.nodes.remove(n)
    bg = nt.nodes.new('ShaderNodeBackground')
    bg.inputs['Color'].default_value = (0.62, 0.66, 0.72, 1)   # overcast-ish fill: keeps shadows cool, sun warm
    bg.inputs['Strength'].default_value = 0.55
    ob = nt.nodes.new('ShaderNodeOutputWorld')
    nt.links.new(bg.outputs['Background'], ob.inputs['Surface'])
    # Unity (40 deg down, yaw 225): travels (-0.542, -0.643, -0.542); Blender = (x, -z, y)
    d = Vector((-0.542, 0.542, -0.643))
    sun = bpy.data.lights.new('sun', 'SUN')
    sun.energy = 3.6
    sun.color = (1.0, 0.92, 0.78)
    sun.angle = math.radians(1.2)
    lo = bpy.data.objects.new('sun', sun)
    lo.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()
    scene.collection.objects.link(lo)
    bpy.ops.mesh.primitive_plane_add(size=300, location=(0, 0, 0))
    g = bpy.context.object
    g.name = 'PreviewGround'
    gm = bpy.data.materials.new('ground')
    gm.use_nodes = True
    gm.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (*ground, 1)
    gm.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value = 1.0
    g.data.materials.append(gm)
    cam = bpy.data.cameras.new('cam')
    cam.sensor_fit = 'VERTICAL'
    cam.sensor_height = 24
    cam.lens = 24 / (2 * math.tan(math.radians(32) / 2))
    co = bpy.data.objects.new('cam', cam)
    scene.collection.objects.link(co)
    scene.camera = co
    t = Vector(lib.pt(*target))
    for view in views:
        if view in ('rts', 'rtsF'):
            # camera looks along +z (game forward = Blender -y) pitched down 48 deg; orbit camera sits 74 m up in the game, here we frame from `dist` m
            pitch = math.radians(48)
            sgn = 1 if view == 'rts' else -1   # 'rts' = the game camera (south of the map, looking +z); 'rtsF' looks from the front of a +z-facing building
            loc = t + Vector((0, sgn * dist * math.cos(pitch), dist * math.sin(pitch)))
        elif view == 'closeA':
            loc = t + Vector((7.5, 7.5, 3.2)) * close
            cam.lens = 24 / (2 * math.tan(math.radians(40) / 2))
        else:
            loc = t + Vector((-6.0, -8.5, 3.0)) * close
            cam.lens = 24 / (2 * math.tan(math.radians(40) / 2))
        co.location = loc
        co.rotation_euler = (t - loc).to_track_quat('-Z', 'Y').to_euler()
        scene.render.filepath = f'{out}_{view}.png'
        bpy.ops.render.render(write_still=True)
        cam.lens = 24 / (2 * math.tan(math.radians(32) / 2))


def person(x, z, h=1.78):
    """A plain 1.78 m stand-in figure for scale in previews."""
    bpy.ops.mesh.primitive_cylinder_add(radius=0.22, depth=h * 0.8, location=lib.pt(x, h * 0.4, z))
    bpy.ops.mesh.primitive_uv_sphere_add(radius=0.13, location=lib.pt(x, h * 0.9, z))
    for o in bpy.context.selected_objects + [bpy.context.object]:
        m = bpy.data.materials.new('fig')
        m.use_nodes = True
        m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (0.05, 0.05, 0.045, 1)
        o.data.materials.append(m)
