"""Procedural game trees: trunk and branch tubes plus alpha-cutout leaf cards, 3 LODs, snow variants.
Vertex colour (Col): R = ambient occlusion, G = leaf flutter weight (0 on bark), B = trunk sway weight (0 at the ground, 1 at the top), A = 0.
Units are metres, +z up in Blender (exported Y-up like the rest of the pipeline).

  blender -b -P Tools/Blender/trees.py -- preview            renders previews next to a Tiger (Screenshots/ArtPass/trees_*.png)
  blender -b -P Tools/Blender/trees.py -- export Oak Ash ... writes Assets/_Project/Models/Trees/<Name>.fbx (+ textures)
"""
import math
import os
import random
import sys

import bmesh
import bpy
import numpy as np
from mathutils import Vector

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
TEX_DIR = os.path.join(ROOT, 'Assets', '_Project', 'Models', 'Trees', 'Textures')

# species: kind, height, trunk radius, crown params, leaf texture style/colours, card size
SPECIES = {
    'Oak':     dict(kind='broad', h=11, r=0.42, clear=0.30, nb=7, elev=32, blen=0.38, droop=0.10, depth=3, card=1.7, crown=0.40, cz=0.64, fill=10, leaf='oak', col=(0x5a, 0x77, 0x2d), bark=(0x4a, 0x3a, 0x2c)),
    'Ash':     dict(kind='broad', h=14, r=0.30, clear=0.38, nb=8, elev=48, blen=0.30, droop=0.04, depth=3, card=1.6, crown=0.30, cz=0.66, fill=10, leaf='ash', col=(0x6c, 0x8c, 0x38), bark=(0x6a, 0x62, 0x55)),
    'Willow':  dict(kind='broad', h=9, r=0.36, clear=0.28, nb=9, elev=45, blen=0.36, droop=0.75, depth=3, card=1.5, crown=0.42, cz=0.6, fill=0, leaf='willow', col=(0x86, 0x9a, 0x55), bark=(0x58, 0x4a, 0x38)),
    'Poplar':  dict(kind='column', h=18, r=0.30, clear=0.18, nb=22, elev=72, blen=0.14, droop=0.0, depth=2, card=1.7, crown=0.17, cz=0.62, fill=12, leaf='poplar', col=(0x5c, 0x7e, 0x34), bark=(0x62, 0x5a, 0x4a)),
    'Apple':   dict(kind='broad', h=4.6, r=0.17, clear=0.16, nb=9, elev=58, blen=0.40, droop=0.14, depth=3, card=1.3, crown=0.52, cz=0.62, fill=16, leaf='apple', col=(0x63, 0x8c, 0x38), bark=(0x4f, 0x42, 0x38)),
    'Birch':   dict(kind='broad', h=12, r=0.17, clear=0.40, nb=8, elev=52, blen=0.28, droop=0.30, depth=3, card=1.5, crown=0.28, cz=0.68, fill=8, leaf='birch', col=(0x86, 0xa2, 0x40), bark=(0xdc, 0xd8, 0xcc)),
    'Linden':  dict(kind='broad', h=13, r=0.38, clear=0.30, nb=8, elev=42, blen=0.34, droop=0.05, depth=3, card=1.6, crown=0.36, cz=0.64, fill=12, leaf='linden', col=(0x4f, 0x72, 0x2c), bark=(0x4a, 0x40, 0x36)),
    'Spruce':  dict(kind='spruce', h=14, r=0.28, clear=0.10, nb=0, elev=0, blen=0.24, droop=0.0, depth=1, card=1.0, crown=0.24, cz=0.5, fill=0, leaf='spruce', col=(0x1f, 0x3f, 0x37), bark=(0x3a, 0x2c, 0x24)),
    'Pine':    dict(kind='pine', h=15, r=0.26, clear=0.58, nb=6, elev=35, blen=0.20, droop=0.0, depth=2, card=2.6, crown=0.22, cz=0.8, fill=0, leaf='pine', col=(0x3a, 0x5c, 0x30), bark=(0x8a, 0x5a, 0x3a)),
    'Dead':    dict(kind='dead', h=9, r=0.30, clear=0.40, nb=7, elev=45, blen=0.40, droop=0.0, depth=3, card=0, crown=0.4, cz=0.6, fill=0, leaf='oak', col=(0x2a, 0x26, 0x22), bark=(0x2a, 0x26, 0x22)),
    'Stump':   dict(kind='stump', h=1.4, r=0.38, clear=1, nb=0, elev=0, blen=0, droop=0, depth=0, card=0, crown=0.4, cz=0.5, fill=0, leaf='oak', col=(0x30, 0x2a, 0x24), bark=(0x30, 0x2a, 0x24)),
}
DECIDUOUS = ('Oak', 'Ash', 'Willow', 'Poplar', 'Apple', 'Birch', 'Linden')   # these also ship a leafless winter ("Bare") mesh
LOD_DETAIL = (1.0, 0.7, 0.28)   # branch depth / card count scale per LOD (LOD1 is the one the game mostly shows)
SNOW = (0.93, 0.96, 1.0)


# --- textures ---------------------------------------------------------------------------------------------------------------
def _stamp(img, cx, cy, rx, ry, ang, col, rng, lobed=0.0):
    n = img.shape[0]
    r = int(max(rx, ry) * 1.3) + 2
    x0, x1, y0, y1 = max(0, int(cx - r)), min(n, int(cx + r)), max(0, int(cy - r)), min(n, int(cy + r))
    if x1 <= x0 or y1 <= y0:
        return
    ys, xs = np.mgrid[y0:y1, x0:x1].astype(np.float32)
    dx, dy = xs - cx, ys - cy
    ca, sa = math.cos(ang), math.sin(ang)
    u, v = (dx * ca + dy * sa) / rx, (-dx * sa + dy * ca) / ry
    d = u * u + v * v
    if lobed:
        d = d * (1.0 + lobed * np.sin(np.arctan2(v, u) * 5.0 + cx))
    m = d < 1.0
    shade = 0.78 + 0.35 * (0.5 - v * 0.5)   # lighter along one side so cards do not look flat
    c = np.array(col, dtype=np.float32) * shade[..., None] / 255.0
    sub = img[y0:y1, x0:x1]
    sub[m, :3] = c[m]
    sub[m, 3] = 1.0


def leaf_texture(style, col, seed, snow=False):
    n = 512
    rng = random.Random(seed)
    img = np.zeros((n, n, 4), dtype=np.float32)
    img[..., :3] = np.array(col, dtype=np.float32) / 255.0
    variants = [tuple(max(0, min(255, int(c * f))) for c in col) for f in (0.78, 0.92, 1.0, 1.12)]
    spec = dict(oak=(26, 17, 11, 340, 0.35), ash=(34, 8, 5, 420, 0.0), willow=(44, 6, 3, 480, 0.0), poplar=(17, 13, 10, 360, 0.0),
                apple=(20, 14, 9, 260, 0.0), birch=(16, 11, 8, 380, 0.0), linden=(22, 19, 14, 300, 0.0), spruce=(0, 0, 0, 0, 0), pine=(0, 0, 0, 0, 0))[style]
    if style in ('spruce', 'pine'):
        # a feathered spray: a central twig and short needle-clusters either side
        for i in range(120 if style == 'spruce' else 55):
            t = i / 120.0 if style == 'spruce' else i / 55.0
            y = n * (0.06 + 0.88 * t)
            span = n * 0.46 * (math.sin(math.pi * min(1, t * 0.9 + 0.1)) ** 0.7)
            for side in (-1, 1):
                x = n / 2 + side * span * rng.uniform(0.2, 1.0)
                _stamp(img, x, y + rng.uniform(-6, 6), (rng.uniform(46, 72) if style == 'spruce' else rng.uniform(26, 44)), (rng.uniform(10, 15) if style == 'spruce' else rng.uniform(5, 8)), math.atan2(side * 0.35, 1) * side + rng.uniform(-0.25, 0.25), rng.choice(variants), rng)
        _stamp(img, n / 2, n / 2, 10, n * 0.46, math.pi / 2, variants[0], rng)
    else:
        rx, ry, ry2, count, lobed = spec
        for _ in range(count):
            x, y = rng.uniform(0.04, 0.96) * n, rng.uniform(0.04, 0.96) * n
            if (x - n / 2) ** 2 + (y - n / 2) ** 2 > (n * 0.5) ** 2 * rng.uniform(0.8, 1.05):
                continue   # a roundish cluster with a ragged edge
            _stamp(img, x, y, rx * rng.uniform(0.8, 1.2), (ry if style != 'ash' else ry) * rng.uniform(0.8, 1.2), rng.uniform(0, math.tau), rng.choice(variants), rng, lobed)
    if snow:
        sn = np.array(SNOW, dtype=np.float32)
        top = np.clip(np.linspace(1.4, -0.4, n), 0, 1)[:, None]   # image rows near the top (v=1) carry the snow
        noise = np.array([[rng.random() for _ in range(n // 16)] for _ in range(n // 16)], dtype=np.float32)
        noise = np.kron(noise, np.ones((16, 16), dtype=np.float32))
        k = np.clip((top * 0.9 + noise * 0.5 - 0.35) * 3, 0, 1)[..., None]
        img[..., :3] = img[..., :3] * (1 - k) + sn * k
    os.makedirs(TEX_DIR, exist_ok=True)
    name = f'leaf_{style}{"_snow" if snow else ""}.png'
    return _save(img[::-1], name)


def bark_texture(col, birch=False, seed=1, tag=None):
    n = 256
    rng = np.random.default_rng(seed)
    base = np.array(col, dtype=np.float32) / 255.0
    streak = np.kron(rng.random((1, n // 4)), np.ones((n, 4)))
    streak = 0.78 + 0.35 * (0.6 * streak + 0.4 * np.kron(rng.random((n // 8, n // 8)), np.ones((8, 8))))
    img = np.ones((n, n, 4), dtype=np.float32)
    img[..., :3] = base[None, None, :] * streak[..., None]
    if birch:
        for _ in range(26):
            y, x, w = rng.integers(0, n), rng.integers(0, n), rng.integers(10, 60)
            img[y:y + rng.integers(2, 5), x:x + w, :3] = 0.12
    return _save(img, f'bark_{tag or ("birch" if birch else int(sum(col)))}.png')


def _save(arr, name):
    path = os.path.join(TEX_DIR, name)
    im = bpy.data.images.new(name, arr.shape[1], arr.shape[0], alpha=True)
    im.pixels.foreach_set(np.clip(arr, 0, 1).astype(np.float32).ravel())
    im.filepath_raw = path
    im.file_format = 'PNG'
    im.save()
    return path


# --- materials -------------------------------------------------------------------------------------------------------------
def material(name, tex, alpha=False, tint=None):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    out = nt.nodes.new('ShaderNodeOutputMaterial')
    bsdf = nt.nodes.new('ShaderNodeBsdfPrincipled')
    bsdf.inputs['Roughness'].default_value = 0.9
    nt.links.new(bsdf.outputs[0], out.inputs[0])
    if tex:
        t = nt.nodes.new('ShaderNodeTexImage')
        t.image = bpy.data.images.load(tex, check_existing=True)
        t.interpolation = 'Linear'
        nt.links.new(t.outputs['Color'], bsdf.inputs['Base Color'])
        if alpha:
            nt.links.new(t.outputs['Alpha'], bsdf.inputs['Alpha'])
            m.blend_method = 'CLIP' if hasattr(m, 'blend_method') else None
            try:
                m.surface_render_method = 'DITHERED'
            except Exception:
                pass
    elif tint:
        bsdf.inputs['Base Color'].default_value = (*tint, 1)
    return m


# --- geometry --------------------------------------------------------------------------------------------------------------
class Builder:
    def __init__(self, sp, lod, seed, snow, name):
        self.sp, self.lod, self.snow = sp, lod, snow
        self.rng = random.Random(seed)
        self.detail = LOD_DETAIL[lod]
        self.sides = (7, 5, 4)[lod]
        self.bm = bmesh.new()
        self.col = self.bm.loops.layers.color.new('Col')
        self.uv = self.bm.loops.layers.uv.new('UVMap')
        self.leafpts = []   # (position, direction, size, weight)
        self.cards = []
        self.bent = {}

    def _vert(self, p):
        return self.bm.verts.new(p)

    def tube(self, pts, radii, mat):
        """A tapered tube along pts; vertex colour carries sway weight by height."""
        bm, sides = self.bm, self.sides
        rings = []
        H = self.sp['h']
        for i, p in enumerate(pts):
            d = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
            a = Vector((1, 0, 0)) if abs(d.x) < 0.9 else Vector((0, 1, 0))
            u = d.cross(a).normalized()
            v = d.cross(u).normalized()
            ring = [self._vert(p + (u * math.cos(k / sides * math.tau) + v * math.sin(k / sides * math.tau)) * radii[i]) for k in range(sides)]
            rings.append((ring, p.z))
        for i in range(len(rings) - 1):
            for k in range(sides):
                a, b = rings[i][0], rings[i + 1][0]
                f = bm.faces.new((a[k], a[(k + 1) % sides], b[(k + 1) % sides], b[k]))
                f.material_index = mat
                for li, loop in enumerate(f.loops):
                    z = rings[i][1] if li < 2 else rings[i + 1][1]
                    sway = max(0.0, min(1.0, z / H)) ** 1.5
                    ao = 0.55 + 0.45 * max(0.0, min(1.0, z / (H * 0.35)))
                    loop[self.col] = (ao, 0.0, sway, 0.0)
                    loop[self.uv].uv = ((k + (0 if li in (0, 3) else 1)) / sides, (z * 0.4) % 1.0)
        return rings[-1][0]

    def branch(self, start, dirv, length, r0, depth, maxdepth, rr):
        sp = self.sp
        steps = max(2, int(3 * self.detail + 1.5))
        pts, radii = [start.copy()], [r0]
        p, d = start.copy(), dirv.normalized()
        for i in range(steps):
            prog = (i + 1) / steps
            d = (d + Vector((rr.uniform(-0.15, 0.15), rr.uniform(-0.15, 0.15), rr.uniform(-0.05, 0.1) - sp['droop'] * 0.35 * prog))).normalized()
            p = p + d * length / steps
            pts.append(p.copy())
            radii.append(max(r0 * (1 - prog * 0.85), 0.015))
        self.tube(pts, radii, 0)
        if depth < maxdepth:
            kids = max(1, int(round((2.6 if depth == 1 else 2.0) * self.detail + 0.4)))
            for _ in range(kids):
                t = rr.uniform(0.45, 0.95)
                i = min(len(pts) - 2, int(t * (len(pts) - 1)))
                base = pts[i] + (pts[i + 1] - pts[i]) * (t * (len(pts) - 1) - i)
                nd = (d + Vector((rr.uniform(-0.9, 0.9), rr.uniform(-0.9, 0.9), rr.uniform(-0.1, 0.5) - sp['droop']))).normalized()
                self.branch(base, nd, length * rr.uniform(0.5, 0.66), radii[i] * 0.55, depth + 1, maxdepth, rr)
        if sp['card'] and (depth >= maxdepth - 1):
            self.leafpts.append((pts[-1], d, 1.0))
            if depth == maxdepth and length > 0.3 and self.detail > 0.4:
                self.leafpts.append((pts[len(pts) // 2], d, 0.7))

    def grow(self):
        sp, rr = self.sp, self.rng
        H, r = sp['h'], sp['r']
        kind = sp['kind']
        maxdepth = max(1, round(sp['depth'] * (1 if self.lod == 0 else 0.7 if self.lod == 1 else 0.4)))
        if self.lod == 2:
            maxdepth = min(maxdepth, 2)
        if kind == 'stump':
            top = Vector((0, 0, H))
            pts = [Vector((0, 0, 0)), Vector((0.03, 0, H * 0.5)), top]
            self.tube(pts, [r * 1.25, r * 1.0, r * 0.85], 0)
            return
        if kind in ('spruce',):
            self.spruce()
            return
        trunk_top = H * (0.95 if kind in ('column', 'pine', 'dead') else sp['clear'] + 0.18)
        n = 5
        pts = [Vector((math.sin(i * 1.3 + 1) * 0.05 * H / 10 * i, math.cos(i * 0.9) * 0.05 * H / 10 * i, trunk_top * i / (n - 1))) for i in range(n)]
        radii = [r * (1.25 if i == 0 else 1.0 - 0.7 * i / (n - 1)) for i in range(n)]
        self.tube(pts, radii, 0)
        nb = max(3, int(sp['nb'] * (0.55 + 0.45 * self.detail)))
        for k in range(nb):
            if kind == 'column':
                z0 = H * (sp['clear'] + 0.8 * (k / nb))
                crown = 1.0 - ((z0 / H) - 0.1) * 0.5
            else:
                z0 = H * (sp['clear'] + (sp['clear'] if kind != 'pine' else 0.0) * 0 + rr.uniform(0.0, 0.2 if kind != 'pine' else 0.4))
                crown = 1.0
            z0 = min(z0, trunk_top * 0.98)
            az = k * 2.39996 + rr.uniform(-0.2, 0.2)
            el = math.radians(sp['elev'] + rr.uniform(-8, 8))
            d = Vector((math.cos(az) * math.cos(el), math.sin(az) * math.cos(el), math.sin(el)))
            bl = H * sp['blen'] * rr.uniform(0.85, 1.15) * crown
            idx = min(len(pts) - 1, int(z0 / trunk_top * (n - 1)))
            base = Vector((pts[idx].x, pts[idx].y, z0))
            self.branch(base, d, bl, radii[idx] * 0.5 + 0.02, 1, maxdepth, rr)
        if sp['card']:
            self.leafpts.append((pts[-1] + Vector((0, 0, 0.3)), Vector((0, 0, 1)), 1.0))
            if kind in ('broad', 'column') and self.detail > 0.4:
                self.leafpts.append((pts[-1] * 0.8 + Vector((0, 0, 0.2)), Vector((0, 0, 1)), 0.9))

    def spruce(self):
        """A dense dark cone of stacked tiers: each tier a ring of broad drooping branch cards."""
        sp, rr = self.sp, self.rng
        H, r = sp['h'], sp['r']
        self.tube([Vector((0, 0, H * i / 4)) for i in range(5)], [r * (1.2 if i == 0 else 1 - 0.9 * i / 4) for i in range(5)], 0)
        tiers = (13, 9, 6)[self.lod]
        per = (9, 7, 5)[self.lod]
        Rmax = H * sp['crown']
        for w in range(tiers):
            t = w / (tiers - 1)
            z = H * (sp['clear'] + (0.985 - sp['clear']) * t)
            R = Rmax * (1 - t) ** 0.92 + 0.35
            for k in range(per):
                az = (k + (0.5 if w % 2 else 0.0)) / per * math.tau + rr.uniform(-0.12, 0.12)
                self.leafpts.append((z, az, R * rr.uniform(0.9, 1.1), per, t))

    # leaf cards -------------------------------------------------------------------------------------------------------------
    def add_cards(self):
        sp, rr = self.sp, self.rng
        if not sp['card']:
            return
        kind = sp['kind']
        H = sp['h']
        self.center = Vector((0, 0, H * sp['cz']))
        self.crown_r = max(0.6, H * sp['crown'])
        if kind == 'spruce':
            for z, az, R, per, t in self.leafpts:
                self.tier_card(z, az, R, per)
            return
        per = 3 if self.lod == 0 else 3 if self.lod == 1 else 1
        scale = sp['card'] * 1.25 * (1.0, 1.15, 1.7)[self.lod]
        nfill = int(sp['fill'] * (1.0, 0.85, 0.4)[self.lod])
        for _ in range(nfill):
            a = rr.uniform(0, math.tau)
            rad = self.crown_r * rr.uniform(0.0, 0.7)
            q = self.center + Vector((math.cos(a) * rad, math.sin(a) * rad, rr.uniform(-0.5, 0.5) * self.crown_r * (1.4 if kind == 'column' else 0.85)))
            self.quad(q, Vector((rr.uniform(-1, 1), rr.uniform(-1, 1), rr.uniform(0.1, 1))).normalized(), scale * 1.1)
        for pos, d, w in self.leafpts:
            for _ in range(per):
                size = scale * rr.uniform(0.8, 1.15) * (0.7 + 0.3 * w)
                up = Vector((rr.uniform(-1, 1), rr.uniform(-1, 1), rr.uniform(-0.2, 1.0))).normalized()
                tall = 1.0
                if sp['leaf'] == 'willow':
                    up = Vector((rr.uniform(-0.2, 0.2), rr.uniform(-0.2, 0.2), -1)).normalized()
                    size *= 1.1
                    tall = 1.5
                if kind == 'pine':
                    up = Vector((rr.uniform(-0.15, 0.15), rr.uniform(-0.15, 0.15), 1)).normalized()
                self.quad(pos + Vector((rr.uniform(-.3, .3), rr.uniform(-.3, .3), rr.uniform(-.2, .3))) * size * 0.5, up, size, tall=tall, flat=(kind == 'pine'))

    def tier_card(self, z, az, R, per):
        """A trapezoid card lying along a branch: narrow at the trunk, wide at the drooping tip."""
        dirv = Vector((math.cos(az), math.sin(az), 0))
        side = Vector((-dirv.y, dirv.x, 0))
        drop = 0.42 * R + 0.35
        wi = 0.30 * math.tau * 0.5 / per * 0.9
        wo = max(0.5, math.tau * R / per * 1.45)
        r_in = 0.12
        c = [dirv * r_in - side * wi * 0.5 + Vector((0, 0, z)), dirv * r_in + side * wi * 0.5 + Vector((0, 0, z)),
             dirv * R + side * wo * 0.5 + Vector((0, 0, z - drop)), dirv * R - side * wo * 0.5 + Vector((0, 0, z - drop))]
        # texture: stem runs up the middle, tip at v=1
        self._card(c[::-1], Vector((0, 0, z)), ((0, 1), (1, 1), (1, 0), (0, 0)), tier=True)   # wound so the front face looks up and out

    def quad(self, p, up, size, tall=1.0, flat=False):
        rr = self.rng
        n = up
        a = Vector((1, 0, 0)) if abs(n.x) < 0.9 else Vector((0, 1, 0))
        u = n.cross(a).normalized() * size * 0.5
        v = n.cross(u).normalized() * size * 0.5 * tall
        if flat:
            ang = rr.uniform(0, 6.28)
            u = Vector((math.cos(ang), math.sin(ang), 0)) * size * 0.5
            v = Vector((-u.y, u.x, 0))
        self._card([p - u - v, p + u - v, p + u + v, p - u + v], p, ((0, 0), (1, 0), (1, 1), (0, 1)))

    def _card(self, corners, pos, uvs, tier=False):
        bm = self.bm
        vs = [self._vert(c) for c in corners]
        try:
            f = bm.faces.new(vs)
        except ValueError:
            return
        f.material_index = 1
        H = self.sp['h']
        if tier:
            out = 0.75
            ao = 0.5 + 0.5 * min(1.0, (corners[2].xy.length) / max(0.5, H * self.sp['crown']))
        else:
            out = (pos - self.center).length / self.crown_r
            ao = max(0.4, min(1.0, 0.42 + 0.62 * out))
        sway = max(0.0, min(1.0, pos.z / H)) ** 1.5
        for loop, uv in zip(f.loops, uvs):
            loop[self.col] = (ao, 1.0, sway, 0.0)
            loop[self.uv].uv = uv
        # bent normals: shade the crown as one soft volume. Cards take the direction away from the crown centre (tiers: away from the
        # trunk, tilted up) instead of their own face direction.
        for v in vs:
            if tier:
                rad = Vector((v.co.x, v.co.y, 0))
                n = (rad.normalized() * 0.75 + Vector((0, 0, 0.65))) if rad.length > 0.05 else Vector((0, 0, 1))
            else:
                n = v.co - self.center
                n = (n.normalized() * 0.85 + Vector((0, 0, 0.35))) if n.length > 0.01 else Vector((0, 0, 1))
            self.bent[v] = n.normalized()

    def finish(self, name):
        bm = self.bm
        if self.sp['card']:
            self.add_cards()
        bm.normal_update()
        bm.verts.index_update()
        normals = [self.bent.get(v, v.normal.copy()) for v in bm.verts]
        mesh = bpy.data.meshes.new(name)
        bm.to_mesh(mesh)
        bm.free()
        try:
            mesh.normals_split_custom_set_from_vertices(normals)
        except Exception as e:   # older Blender: leave the face normals
            print('bent normals failed', e)
        obj = bpy.data.objects.new(name, mesh)
        bpy.context.scene.collection.objects.link(obj)
        return obj


def build_tree(species, lod=0, seed=1, name=None, bare=False, scale=1.0):
    sp = dict(SPECIES[species])
    if bare:
        sp['card'] = 0
    sp['h'] *= scale
    sp['r'] *= scale
    b = Builder(sp, lod, seed, False, name or f'{species}_LOD{lod}')
    b.bent = {}
    b.center = Vector((0, 0, sp['h'] * sp['cz']))
    b.crown_r = max(0.6, sp['h'] * sp['crown'])
    b.grow()
    obj = b.finish(name or f'{species}_LOD{lod}')
    bark = bark_texture(sp['bark'], species == 'Birch', tag=species)
    obj.data.materials.append(material(f'Bark_{species}', bark))
    if sp['card']:
        obj.data.materials.append(material(f'Leaf_{species}', leaf_texture(sp['leaf'], sp['col'], 7), alpha=True))
    else:
        obj.data.materials.append(material('NoLeaf', None, tint=(0.3, 0.3, 0.3)))
    return obj


def tri_count(obj):
    obj.data.calc_loop_triangles()
    return len(obj.data.loop_triangles)


def snowify(obj):
    """Preview only: the same up-facing + noise snow mask the game shader applies, so the previews match what Moscow will look like."""
    for m in obj.data.materials:
        if not m or not m.use_nodes:
            continue
        nt = m.node_tree
        bsdf = nt.nodes.get('Principled BSDF')
        if not bsdf:
            continue
        src = bsdf.inputs['Base Color'].links[0].from_socket if bsdf.inputs['Base Color'].links else None
        geo = nt.nodes.new('ShaderNodeNewGeometry')
        sep = nt.nodes.new('ShaderNodeSeparateXYZ')
        nt.links.new(geo.outputs['Normal'], sep.inputs[0])
        noise = nt.nodes.new('ShaderNodeTexNoise')
        noise.inputs['Scale'].default_value = 2.3
        add = nt.nodes.new('ShaderNodeMath'); add.operation = 'ADD'
        nt.links.new(sep.outputs['Z'], add.inputs[0])
        sub = nt.nodes.new('ShaderNodeMath'); sub.operation = 'SUBTRACT'
        nt.links.new(noise.outputs['Fac'], sub.inputs[0]); sub.inputs[1].default_value = 0.5
        mul = nt.nodes.new('ShaderNodeMath'); mul.operation = 'MULTIPLY'
        nt.links.new(sub.outputs[0], mul.inputs[0]); mul.inputs[1].default_value = 0.55
        nt.links.new(mul.outputs[0], add.inputs[1])
        ramp = nt.nodes.new('ShaderNodeMapRange')
        ramp.inputs['From Min'].default_value = 0.3; ramp.inputs['From Max'].default_value = 0.65
        nt.links.new(add.outputs[0], ramp.inputs['Value'])
        mix = nt.nodes.new('ShaderNodeMix'); mix.data_type = 'RGBA'
        mix.inputs['B'].default_value = (0.86, 0.9, 0.97, 1)
        nt.links.new(ramp.outputs['Result'], mix.inputs['Factor'])
        if src:
            nt.links.new(src, mix.inputs['A'])
        else:
            mix.inputs['A'].default_value = bsdf.inputs['Base Color'].default_value
        nt.links.new(mix.outputs['Result'], bsdf.inputs['Base Color'])


# --- billboards --------------------------------------------------------------------------------------------------------------
def render_billboard(species, bare=False):
    """Front and side orthographic renders (flat ambient light) side by side in one transparent PNG, for the far LOD."""
    sys.path.append(os.path.dirname(__file__))
    from lib import use_gpu
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    o = build_tree(species, 0, 11, bare=bare)
    corners = [o.matrix_world @ Vector(c) for c in o.bound_box]
    lo = Vector([min(c[i] for c in corners) for i in range(3)])
    hi = Vector([max(c[i] for c in corners) for i in range(3)])
    half_w = max(hi.x - lo.x, hi.y - lo.y) / 2 + 0.2
    height = hi.z + 0.1
    world = bpy.data.worlds.new('w'); scene.world = world; world.use_nodes = True
    world.node_tree.nodes['Background'].inputs[0].default_value = (0.85, 0.88, 0.92, 1)
    world.node_tree.nodes['Background'].inputs[1].default_value = 1.0
    sun = bpy.data.lights.new('s', 'SUN'); sun.energy = 1.2
    lamp = bpy.data.objects.new('s', sun); lamp.rotation_euler = (math.radians(55), 0, math.radians(30)); scene.collection.objects.link(lamp)
    scene.render.engine = 'CYCLES'; use_gpu(scene)
    scene.cycles.samples = 24; scene.cycles.use_denoising = False
    scene.render.film_transparent = True
    res_h = 512
    res_w = int(res_h * (2 * half_w) / height)
    scene.render.resolution_x, scene.render.resolution_y = res_w, res_h
    cam = bpy.data.cameras.new('c'); cam.type = 'ORTHO'
    cam.ortho_scale = max(2 * half_w * res_h / res_w, height) if False else height * 1.0
    cam.shift_y = 0.0
    eye = bpy.data.objects.new('c', cam); scene.collection.objects.link(eye); scene.camera = eye
    cam.ortho_scale = height   # vertical extent = full height; width follows from the aspect
    out = []
    for k, ang in enumerate((0, 90)):
        dirv = Vector((math.sin(math.radians(ang)), -math.cos(math.radians(ang)), 0))
        eye.location = Vector((0, 0, height / 2)) + dirv * 60
        eye.rotation_euler = (-dirv).to_track_quat('-Z', 'Y').to_euler()
        # to_track_quat gives a camera looking along -dirv; keep Z up
        path = os.path.join(TEX_DIR, f'_bb_{species}_{k}.png')
        scene.render.filepath = path
        bpy.ops.render.render(write_still=True)
        out.append(path)
    # stitch the two views side by side
    imgs = [bpy.data.images.load(p) for p in out]
    w, h = imgs[0].size
    arr = np.zeros((h, w * 2, 4), dtype=np.float32)
    for k, im in enumerate(imgs):
        px = np.array(im.pixels[:], dtype=np.float32).reshape(h, w, 4)
        arr[:, k * w:(k + 1) * w] = px
    for k in range(2):
        os.remove(out[k])
    name = f'bb_{species}{"_bare" if bare else ""}.png'
    _save(arr[::-1][::-1], name)
    return name, 2 * half_w, height


def billboard_mesh(species, width, height, bare=False, name=None):
    """Two crossed quads that carry the billboard texture (front view on one, side view on the other)."""
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new('UVMap')
    col = bm.loops.layers.color.new('Col')
    hw = width / 2
    for k in range(2):
        if k == 0:
            pts = [Vector((-hw, 0, 0)), Vector((hw, 0, 0)), Vector((hw, 0, height)), Vector((-hw, 0, height))]
        else:
            pts = [Vector((0, hw, 0)), Vector((0, -hw, 0)), Vector((0, -hw, height)), Vector((0, hw, height))]
        f = bm.faces.new([bm.verts.new(p) for p in pts])
        f.material_index = 0
        for loop, (u, v) in zip(f.loops, ((0, 0), (1, 0), (1, 1), (0, 1))):
            loop[uv].uv = (0.5 * k + 0.5 * u, v)
            loop[col] = (1.0, 0.6, (loop.vert.co.z / height) ** 1.5, 0.0)
    mesh = bpy.data.meshes.new('bb')
    bm.to_mesh(mesh); bm.free()
    obj = bpy.data.objects.new(name or f'{species}_LOD3', mesh)
    bpy.context.scene.collection.objects.link(obj)
    return obj


# --- preview ---------------------------------------------------------------------------------------------------------------
def preview(argv):
    sys.path.append(os.path.dirname(__file__))
    from lib import use_gpu
    which = [s for s in argv if not s.startswith('-')]
    snow = '--snow' in argv
    lod = 0 if '--lod0' in argv else 1
    outname = ('trees_snow' if snow else 'trees') + ('_lod0' if lod == 0 else '')
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    order = ['Oak', 'Ash', 'Willow', 'Poplar', 'Apple', 'Birch', 'Linden', 'Spruce', 'Pine', 'Dead', 'Stump']
    if which:
        order = which
    gap = 9.0
    x0 = -gap * (len(order) - 1) / 2
    rr = random.Random(5)
    tris = {}
    for i, s in enumerate(order):
        bare = snow and s in DECIDUOUS
        o = build_tree(s, lod, 3 + i, bare=bare, scale=rr.uniform(0.88, 1.12))
        o.location = (x0 + i * gap, 0, 0)
        if snow:
            snowify(o)
        tris[f'{s}_LOD{lod}'] = tri_count(o)
    print('TRIS', tris)
    import glob
    tiger = glob.glob(os.path.join(ROOT, 'Tools/Blender/source/newc42/tiger.fbx'))
    if tiger:
        before = set(scene.objects)
        bpy.ops.import_scene.fbx(filepath=tiger[0])
        new = [o for o in scene.objects if o not in before]
        top = [o for o in new if o.parent is None]
        pts = [o.matrix_world @ Vector(c) for o in new if o.type == 'MESH' for c in o.bound_box]
        longest = max(max(p[i] for p in pts) - min(p[i] for p in pts) for i in range(2))
        k = 8.4 / longest
        for o in top:
            o.scale *= k
        bpy.context.view_layer.update()
        pts = [o.matrix_world @ Vector(c) for o in new if o.type == 'MESH' for c in o.bound_box]
        floor = min(p.z for p in pts)
        for o in top:
            o.location.z -= floor
            o.location += Vector((x0 + gap * 0.5, -8.0, 0))
            o.rotation_euler.z += math.radians(-25)
    world = bpy.data.worlds.new('w')
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes['Background']
    bg.inputs[0].default_value = (0.62, 0.68, 0.78, 1) if snow else (0.62, 0.7, 0.85, 1)
    bg.inputs[1].default_value = 1.0
    bpy.ops.mesh.primitive_plane_add(size=400, location=(0, 0, -0.02))
    gmat = bpy.data.materials.new('ground')
    gmat.use_nodes = True
    gmat.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (0.78, 0.82, 0.88, 1) if snow else (0.30, 0.34, 0.12, 1)
    bpy.context.object.data.materials.append(gmat)
    sun = bpy.data.lights.new('sun', 'SUN')
    sun.energy = 3.5 if snow else 4.5
    lamp = bpy.data.objects.new('sun', sun)
    lamp.rotation_euler = (math.radians(50), 0, math.radians(-40))
    scene.collection.objects.link(lamp)
    scene.render.engine = 'CYCLES'
    use_gpu(scene)
    scene.cycles.samples = 28
    scene.cycles.use_denoising = True
    scene.render.resolution_x, scene.render.resolution_y = 1920, 1080

    def shot(path, center, dist):
        cam = bpy.data.cameras.new('cam')
        cam.angle = math.radians(32)
        eye = bpy.data.objects.new('cam', cam)
        scene.collection.objects.link(eye)
        scene.camera = eye
        pitch = math.radians(48)
        direction = Vector((0, -math.cos(pitch), math.sin(pitch)))
        eye.location = center + direction * dist
        eye.rotation_euler = (-direction).to_track_quat('-Z', 'Y').to_euler()
        scene.render.filepath = path
        bpy.ops.render.render(write_still=True)
    out = os.path.join(ROOT, 'Screenshots', 'ArtPass')
    os.makedirs(out, exist_ok=True)
    span = gap * len(order)
    shot(os.path.join(out, f'{outname}_row.png'), Vector((0, 0, 3)), span / (2 * math.tan(math.radians(16))) * 1.08)
    if '--row' in argv:
        return
    shot(os.path.join(out, f'{outname}_left.png'), Vector((x0 + gap * 2.5, 0, 4)), 50)
    shot(os.path.join(out, f'{outname}_right.png'), Vector((-x0 - gap * 2.5, 0, 4)), 50)


def export(argv):
    names = [a for a in argv if not a.startswith('-')]
    out = os.path.join(ROOT, 'Assets', '_Project', 'Models', 'Trees')
    os.makedirs(out, exist_ok=True)
    for s in names or list(SPECIES):
        for bare in ((False, True) if s in DECIDUOUS else (False,)):
            nm = f'{s}Bare' if bare else s
            bbname, bw, bh = (None, 0, 0)
            if s not in ('Stump',):
                bbname, bw, bh = render_billboard(s, bare)
            bpy.ops.wm.read_factory_settings(use_empty=True)
            objs = [build_tree(s, lod, 11, name=f'{nm}_LOD{lod}', bare=bare) for lod in range(3)]
            if bbname:
                b = billboard_mesh(s, bw, bh, bare, name=f'{nm}_LOD3')
                b.data.materials.append(material(f'Billboard_{s}', os.path.join(TEX_DIR, bbname), alpha=True))
                objs.append(b)
            bpy.ops.object.select_all(action='SELECT')
            bpy.ops.export_scene.fbx(filepath=os.path.join(out, nm + '.fbx'), use_selection=True, object_types={'MESH'}, apply_scale_options='FBX_SCALE_ALL',
                                     axis_forward='-Z', axis_up='Y', bake_space_transform=True, mesh_smooth_type='FACE', add_leaf_bones=False,
                                     path_mode='COPY', embed_textures=False, colors_type='LINEAR')
            print('MODEL', nm, [tri_count(o) for o in objs])


if __name__ == '__main__':
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    cmd = argv[0] if argv else 'preview'
    (export if cmd == 'export' else preview)(argv[1:])
