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
    'Oak':     dict(kind='broad', h=11, r=0.42, clear=0.30, nb=7, elev=32, blen=0.46, droop=0.10, depth=3, card=2.1, leaf='oak', col=(0x5a, 0x77, 0x2d), bark=(0x4a, 0x3a, 0x2c)),
    'Ash':     dict(kind='broad', h=14, r=0.30, clear=0.38, nb=8, elev=45, blen=0.42, droop=0.04, depth=3, card=1.9, leaf='ash', col=(0x6c, 0x8c, 0x38), bark=(0x6a, 0x62, 0x55)),
    'Willow':  dict(kind='broad', h=9, r=0.36, clear=0.28, nb=9, elev=45, blen=0.42, droop=0.75, depth=3, card=1.5, leaf='willow', col=(0x86, 0x9a, 0x55), bark=(0x58, 0x4a, 0x38)),
    'Poplar':  dict(kind='column', h=18, r=0.30, clear=0.18, nb=22, elev=72, blen=0.16, droop=0.0, depth=2, card=1.7, leaf='poplar', col=(0x5c, 0x7e, 0x34), bark=(0x62, 0x5a, 0x4a)),
    'Apple':   dict(kind='broad', h=4.6, r=0.17, clear=0.30, nb=6, elev=45, blen=0.55, droop=0.12, depth=3, card=1.1, leaf='apple', col=(0x63, 0x8c, 0x38), bark=(0x4f, 0x42, 0x38)),
    'Birch':   dict(kind='broad', h=12, r=0.17, clear=0.40, nb=8, elev=50, blen=0.34, droop=0.30, depth=3, card=1.5, leaf='birch', col=(0x86, 0xa2, 0x40), bark=(0xdc, 0xd8, 0xcc)),
    'Linden':  dict(kind='broad', h=13, r=0.38, clear=0.30, nb=8, elev=40, blen=0.48, droop=0.05, depth=3, card=1.9, leaf='linden', col=(0x4f, 0x72, 0x2c), bark=(0x4a, 0x40, 0x36)),
    'Spruce':  dict(kind='spruce', h=14, r=0.28, clear=0.12, nb=0, elev=0, blen=0.30, droop=0.0, depth=1, card=1.0, leaf='spruce', col=(0x2a, 0x50, 0x38), bark=(0x4a, 0x38, 0x2c)),
    'Pine':    dict(kind='pine', h=15, r=0.26, clear=0.58, nb=6, elev=35, blen=0.20, droop=0.0, depth=2, card=2.6, leaf='pine', col=(0x3a, 0x5c, 0x30), bark=(0x8a, 0x5a, 0x3a)),
    'Dead':    dict(kind='dead', h=9, r=0.30, clear=0.40, nb=7, elev=45, blen=0.40, droop=0.0, depth=3, card=0, leaf='oak', col=(0x2a, 0x26, 0x22), bark=(0x2a, 0x26, 0x22)),
    'Stump':   dict(kind='stump', h=1.4, r=0.38, clear=1, nb=0, elev=0, blen=0, droop=0, depth=0, card=0, leaf='oak', col=(0x30, 0x2a, 0x24), bark=(0x30, 0x2a, 0x24)),
}
LOD_DETAIL = (1.0, 0.55, 0.22)   # branch depth / card count scale per LOD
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
        for i in range(70 if style == 'spruce' else 55):
            t = i / 70.0 if style == 'spruce' else i / 55.0
            y = n * (0.06 + 0.88 * t)
            span = n * 0.46 * (math.sin(math.pi * min(1, t * 0.9 + 0.1)) ** 0.7)
            for side in (-1, 1):
                x = n / 2 + side * span * rng.uniform(0.2, 1.0)
                _stamp(img, x, y + rng.uniform(-6, 6), rng.uniform(26, 44), rng.uniform(5, 8), math.atan2(side * 0.35, 1) * side + rng.uniform(-0.25, 0.25), rng.choice(variants), rng)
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


def bark_texture(col, birch=False, seed=1):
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
    return _save(img, f'bark_{"birch" if birch else int(sum(col))}.png')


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
        sp, rr = self.sp, self.rng
        H, r = sp['h'], sp['r']
        self.tube([Vector((0, 0, H * i / 4)) for i in range(5)], [r * (1.2 if i == 0 else 1 - 0.9 * i / 4) for i in range(5)], 0)
        whorls = max(6, int(14 * (0.45 + 0.55 * self.detail)))
        for w in range(whorls):
            t = (w + 0.5) / whorls
            z = H * (sp['clear'] + (0.98 - sp['clear']) * t)
            L = H * sp['blen'] * (1 - t) ** 0.85 + 0.25
            per = 5 if self.lod < 2 else 4
            for k in range(per):
                az = (w * 0.7 + k / per) * math.tau + rr.uniform(-0.2, 0.2)
                d = Vector((math.cos(az), math.sin(az), -0.28 - 0.2 * (1 - t)))
                self.leafpts.append((Vector((0, 0, z)) + d * L * 0.5, d * L, 'spray'))

    # leaf cards -------------------------------------------------------------------------------------------------------------
    def add_cards(self):
        sp, rr, bm = self.sp, self.rng, self.bm
        if not sp['card'] or not self.leafpts:
            return
        kind = sp['kind']
        center = Vector((0, 0, sp['h'] * (0.62 if kind != 'pine' else 0.8)))
        crown_r = max(0.5, sp['h'] * (0.45 if kind != 'column' else 0.2))
        per = 3 if self.lod == 0 else 2 if self.lod == 1 else 1
        scale = sp['card'] * 1.25 * (1.0 if self.lod == 0 else 1.3 if self.lod == 1 else 1.8)
        if kind in ('broad', 'column') and sp['leaf'] != 'willow':
            for _ in range(10 if self.lod == 0 else 6 if self.lod == 1 else 4):
                a = rr.uniform(0, math.tau)
                rad = crown_r * rr.uniform(0.0, 0.55)
                q = center + Vector((math.cos(a) * rad, math.sin(a) * rad, rr.uniform(-0.3, 0.35) * sp['h'] * (0.6 if kind == 'column' else 0.35)))
                self.quad(q, Vector((rr.uniform(-1, 1), rr.uniform(-1, 1), rr.uniform(0.1, 1))).normalized(), scale * 1.1, center, crown_r)
        for pos, d, w in self.leafpts:
            if w == 'spray':
                self.spray(pos, d, scale)
                continue
            for _ in range(per):
                size = scale * rr.uniform(0.8, 1.15) * (0.7 + 0.3 * w)
                up = Vector((rr.uniform(-1, 1), rr.uniform(-1, 1), rr.uniform(-0.2, 1.0))).normalized()
                if sp['leaf'] == 'willow':
                    up = Vector((rr.uniform(-0.2, 0.2), rr.uniform(-0.2, 0.2), -1)).normalized()
                    size *= 1.1
                if kind == 'pine':
                    up = Vector((rr.uniform(-0.15, 0.15), rr.uniform(-0.15, 0.15), 1)).normalized()
                self.quad(pos + Vector((rr.uniform(-.3, .3), rr.uniform(-.3, .3), rr.uniform(-.2, .3))) * size * 0.5, up, size, center, crown_r,
                          tall=1.5 if sp['leaf'] in ('willow',) else 1.0, flat=(kind == 'pine'))

    def spray(self, pos, d, scale):
        """A feather-shaped needle spray lying along a spruce branch (two crossed cards, one drooping)."""
        L = d.length
        axis = d.normalized()
        side = axis.cross(Vector((0, 0, 1))).normalized()
        for tilt in (0.0, 1.0) if self.lod == 0 else (0.0,):
            nrm = Vector((0, 0, 1)) if tilt == 0 else side
            w = max(0.5, L * 0.55)
            a = axis * (L * 0.5)
            b = side * w * 0.5 if tilt == 0 else Vector((0, 0, w * 0.5))
            self._card([pos - a - b, pos - a + b, pos + a + b, pos + a - b], pos, nrm)

    def quad(self, p, up, size, center, crown_r, tall=1.0, flat=False):
        rr = self.rng
        n = up
        a = Vector((1, 0, 0)) if abs(n.x) < 0.9 else Vector((0, 1, 0))
        u = n.cross(a).normalized() * size * 0.5
        v = n.cross(u).normalized() * size * 0.5 * tall
        if flat:
            u = Vector((size * 0.5, 0, 0)).rotated(Vector((0, 0, 1)).to_track_quat('Z', 'Y'), ) if False else Vector((math.cos(rr.uniform(0, 3)), math.sin(rr.uniform(0, 3)), 0)) * size * 0.5
            v = Vector((-u.y, u.x, 0))
        self._card([p - u - v, p + u - v, p + u + v, p - u + v], p, n, center, crown_r)

    def _card(self, corners, pos, normal, center=None, crown_r=1.0):
        bm = self.bm
        vs = [self._vert(c) for c in corners]
        try:
            f = bm.faces.new(vs)
        except ValueError:
            return
        f.material_index = 1
        H = self.sp['h']
        out = (pos - (center if center else Vector((0, 0, H * 0.5)))).length / crown_r if center else 0.5
        ao = max(0.45, min(1.0, 0.45 + 0.7 * out))
        sway = max(0.0, min(1.0, pos.z / H)) ** 1.5
        uvs = ((0, 0), (1, 0), (1, 1), (0, 1))
        sub = self.rng.choice([(0, 0), (0.5, 0), (0, 0.5), (0.5, 0.5)]) if False else (0, 0)
        for loop, uv in zip(f.loops, uvs):
            loop[self.col] = (ao, 1.0, sway, 0.0)
            loop[self.uv].uv = uv
        self.cards.append(f)

    def finish(self, name):
        sp = self.sp
        bm = self.bm
        if sp['card']:
            self.add_cards()
        mesh = bpy.data.meshes.new(name)
        # snow: bark faces facing up take the snow material (index 2)
        if self.snow:
            for f in bm.faces:
                if f.material_index == 0 and f.normal.z > 0.35:
                    f.material_index = 2
        bm.normal_update()
        bm.to_mesh(mesh)
        bm.free()
        obj = bpy.data.objects.new(name, mesh)
        bpy.context.scene.collection.objects.link(obj)
        return obj


def build_tree(species, lod=0, seed=1, snow=False, name=None, deciduous_bare=None):
    sp = dict(SPECIES[species])
    bare = snow and sp['kind'] in ('broad', 'column') if deciduous_bare is None else deciduous_bare
    if bare:
        sp['card'] = 0
    b = Builder(sp, lod, seed, snow, name or f'{species}_LOD{lod}')
    b.grow()
    obj = b.finish(name or f'{species}_LOD{lod}')
    bark = bark_texture(sp['bark'], species == 'Birch')
    obj.data.materials.append(material(f'Bark_{species}', bark))
    if sp['card']:
        obj.data.materials.append(material(f'Leaf_{species}{"_snow" if snow else ""}', leaf_texture(sp['leaf'], sp['col'], 7, snow and sp['kind'] in ('spruce', 'pine')), alpha=True))
    else:
        obj.data.materials.append(material('NoLeaf', None, tint=(0.3, 0.3, 0.3)))
    obj.data.materials.append(material('Snow', None, tint=SNOW))
    return obj


def tri_count(obj):
    obj.data.calc_loop_triangles()
    return len(obj.data.loop_triangles)


# --- preview ---------------------------------------------------------------------------------------------------------------
def preview(argv):
    sys.path.append(os.path.dirname(__file__))
    from lib import use_gpu
    which = [s for s in argv if not s.startswith('-')]
    snow = '--snow' in argv
    outname = 'trees_snow' if snow else 'trees'
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    order = ['Oak', 'Ash', 'Willow', 'Poplar', 'Apple', 'Birch', 'Linden', 'Spruce', 'Pine', 'Dead', 'Stump']
    if which:
        order = which
    gap = 6.5
    x0 = -gap * (len(order) - 1) / 2
    tris = {}
    for i, s in enumerate(order):
        o = build_tree(s, 0, 3 + i, snow)
        o.location = (x0 + i * gap, 0, 0)
        tris[s] = tri_count(o)
        for lod in (1, 2):
            t = build_tree(s, lod, 3 + i, snow)
            tris[f'{s}_LOD{lod}'] = tri_count(t)
            bpy.data.objects.remove(t)
    print('TRIS', tris)
    # the Tiger, by the first tree, for scale
    import glob
    tiger = glob.glob(os.path.join(ROOT, 'Tools/Blender/source/newc42/tiger.fbx'))
    if tiger:
        before = set(scene.objects)
        bpy.ops.import_scene.fbx(filepath=tiger[0])
        new = [o for o in scene.objects if o not in before]
        top = [o for o in new if o.parent is None]
        pts = [o.matrix_world @ Vector(c) for o in new if o.type == 'MESH' for c in o.bound_box]
        longest = max(max(p[i] for p in pts) - min(p[i] for p in pts) for i in range(2))
        k = 8.4 / longest   # a Tiger I is ~8.4 m over the gun
        for o in top:
            o.scale *= k
        bpy.context.view_layer.update()
        pts = [o.matrix_world @ Vector(c) for o in new if o.type == 'MESH' for c in o.bound_box]
        floor = min(p.z for p in pts)
        for o in top:
            o.location.z -= floor
        for o in top:
            o.location += Vector((x0 + gap * 0.5, -7.0, 0))
            o.rotation_euler.z += math.radians(-25)
        print('TIGER', tiger[0])
    world = bpy.data.worlds.new('w')
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes['Background']
    snowy = snow
    bg.inputs[0].default_value = (0.62, 0.68, 0.78, 1) if snowy else (0.62, 0.7, 0.85, 1)
    bg.inputs[1].default_value = 1.0
    bpy.ops.mesh.primitive_plane_add(size=400, location=(0, 0, -0.02))
    gmat = bpy.data.materials.new('ground')
    gmat.use_nodes = True
    gmat.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (0.78, 0.82, 0.88, 1) if snowy else (0.30, 0.34, 0.12, 1)
    bpy.context.object.data.materials.append(gmat)
    sun = bpy.data.lights.new('sun', 'SUN')
    sun.energy = 3.5 if snowy else 4.5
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
        cam.angle = math.radians(32)   # game FOV (vertical in game; horizontal here, close enough for a size comparison)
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
    mid = Vector((0, 0, 4))
    span = gap * len(order)
    shot(os.path.join(out, f'{outname}_row.png'), Vector((0, 0, 3)), span / (2 * math.tan(math.radians(16))) * 1.12)
    if '--row' in argv:
        return
    shot(os.path.join(out, f'{outname}_left.png'), Vector((x0 + gap * 2.5, 0, 4)), 48)
    shot(os.path.join(out, f'{outname}_right.png'), Vector((-x0 - gap * 2.5, 0, 4)), 48)


def export(argv):
    names = [a for a in argv if not a.startswith('-')]
    out = os.path.join(ROOT, 'Assets', '_Project', 'Models', 'Trees')
    os.makedirs(out, exist_ok=True)
    for s in names or list(SPECIES):
        for snow in (False, True):
            bpy.ops.wm.read_factory_settings(use_empty=True)
            objs = [build_tree(s, lod, 11, snow, name=f'{s}{"Snow" if snow else ""}_LOD{lod}') for lod in range(3)]
            bpy.ops.object.select_all(action='SELECT')
            nm = f'{s}{"Snow" if snow else ""}'
            bpy.ops.export_scene.fbx(filepath=os.path.join(out, nm + '.fbx'), use_selection=True, object_types={'MESH'}, apply_scale_options='FBX_SCALE_ALL',
                                     axis_forward='-Z', axis_up='Y', bake_space_transform=True, mesh_smooth_type='FACE', add_leaf_bones=False,
                                     path_mode='COPY', embed_textures=False)
            print('MODEL', nm, [tri_count(o) for o in objs])


if __name__ == '__main__':
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    cmd = argv[0] if argv else 'preview'
    (export if cmd == 'export' else preview)(argv[1:])
