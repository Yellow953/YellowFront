"""Shared helpers for the YellowFront Blender model scripts (Tools/Blender/models/*.py), ported from the generals project.

All coordinates are GAME coordinates: x = right, y = up, z = forward (world units).
Models are painted (colour, panel seams, grime, ambient occlusion baked into one texture); the 'accent' material is exported as 'TeamColor' and recoloured per team by Unity.
"""
import contextlib
import json
import math
import os
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

MIN_BEVEL = 0.15
PREVIEW = {
    'paint': (0.15, 0.14, 0.06), 'dark': (0.045, 0.042, 0.022), 'accent': (0.9, 0.55, 0.01),
    'glass': (0.03, 0.045, 0.055), 'tyre': (0.016, 0.016, 0.017), 'metal': (0.07, 0.072, 0.07),
    'lamp': (0.65, 0.7, 0.72), 'amber': (0.75, 0.25, 0.01),
    'camo': (0.1, 0.07, 0.03), 'sand': (0.34, 0.28, 0.15), 'wood': (0.25, 0.14, 0.05), 'jet': (0.21, 0.24, 0.27),
    'jetdark': (0.09, 0.11, 0.13), 'hull': (0.2, 0.23, 0.25), 'deck': (0.065, 0.07, 0.075), 'antifoul': (0.15, 0.025, 0.018),
    'sub': (0.019, 0.023, 0.027), 'brick': (0.33, 0.09, 0.05), 'asphalt': (0.03, 0.033, 0.036), 'marking': (0.8, 0.77, 0.65),
    # buildings
    'blue': (0.03, 0.07, 0.3),
    'grass': (0.1, 0.19, 0.045), 'leaf': (0.045, 0.12, 0.03),
    'concrete': (0.42, 0.40, 0.35), 'wall': (0.55, 0.53, 0.47), 'roof': (0.20, 0.23, 0.26), 'trim': (0.07, 0.09, 0.12),
    'red': (0.38, 0.03, 0.02), 'white': (0.68, 0.67, 0.62), 'glow': (1.0, 0.65, 0.02),
}


# ---- painted models ------------------------------------------------------------
# A painted model bakes its real colours (panels, seams, streaks, edge light) into the texture and exports
# as one `painted` material. TINTED materials stay separate and grey so the game can still colour them.
TINTED = ('accent',)
AO_DISTANCE = 0.9  # how far corners are shaded; small models lower it
# name -> (sRGB colour, pattern, (panel width, panel height))
PAINT = {
    'armor': (0xaaa48f, 'panel', (1.9, 1.25)), 'armor2': (0x8d8875, 'panel', (1.2, 0.9)),
    'plate': (0xbdb69d, 'panel', (0.55, 0.42)), 'roofd': (0x6e6c61, 'panel', (0.7, 0.7)),
    'trim': (0xe4e0d0, 'noise', None), 'pad': (0xbdb6a2, 'slab', (1.7, 1.7)), 'lane': (0x55544e, 'noise', None), 'steel': (0x5d6064, 'noise', None),
    'void': (0x24231f, 'noise', None), 'door': (0x77746a, 'slats', (0.2, 0.2)), 'louvre': (0x4b4a45, 'slats', (0.14, 0.14)),
    'kerb': (0xd8d3c2, 'hazard', (0.5, 0.5)), 'warn': (0xd2a21c, 'noise', None), 'glass': (0x34536a, 'noise', None),
}


# Paint names that carry the grain of a CC0 photo (Tools/Blender/textures): name -> (file, tile in metres, strength)
PHOTO = {
    'brick': ('brick', 2.4, 0.8), 'stone': ('stonewall', 3.5, 0.45), 'rubble': ('gravel', 2.0, 0.6),
    'roof': ('rooftile', 3.2, 1.0), 'redroof': ('rooftile', 3.2, 1.0), 'tar': ('tar', 3.0, 0.7),
    'timber': ('planks', 1.6, 0.7), 'wood': ('planks', 1.6, 0.7),
    **{n: ('plaster', 4.0, 1.6) for n in ('plaster', 'ochre', 'cream', 'sage', 'rose', 'grey', 'sienna')},
}
_photo_means = {}


def _photo(file):
    image = bpy.data.images.load(os.path.join(os.path.dirname(__file__), 'textures', file + '.jpg'), check_existing=True)
    image.colorspace_settings.name = 'Non-Color'
    if file not in _photo_means:
        px = image.pixels[:]
        _photo_means[file] = sum(px[0::4 * 61]) / len(px[0::4 * 61]) * 0.3 + sum(px[1::4 * 61]) / len(px[1::4 * 61]) * 0.59 \
            + sum(px[2::4 * 61]) / len(px[2::4 * 61]) * 0.11
    return image, _photo_means[file]


def _srgb(name):
    if name in PAINT:
        v = PAINT[name][0]
        return tuple((v >> s & 255) / 255 for s in (16, 8, 0))
    return tuple(c ** (1 / 2.2) for c in _palette().get(name, PREVIEW[name]))


# ---- moving parts ---------------------------------------------------------------
# Building pieces the game animates (roll-up door, fans, radar heads, crane). Shared helpers drop pieces into
# them from anywhere; export() includes whatever was used.
MOVING = {}


def moving(prefix, origin, limit=1):
    """A new animated part pivoting at `origin`, or None once `limit` of this kind exist."""
    names = [prefix] if limit == 1 else [f'{prefix}{i}' for i in range(limit)]
    for name in names:
        if name not in MOVING:
            MOVING[name] = Part(name, origin=origin)
            return MOVING[name]
    return None


# Field wear for vehicles: set after reset() to the height (metres) the mud reaches; 0 leaves a model clean.
MUD = 0.0


def reset():
    global MUD
    MUD = 0.0
    MOVING.clear()
    bpy.ops.wm.read_factory_settings(use_empty=True)


def pt(x, y, z):  # game -> Blender (the glTF exporter turns it back)
    return Vector((x, -z, y))


def use_gpu(scene):
    """Cycles on the GPU where there is one (Metal on a Mac); silently stays on the CPU otherwise."""
    try:
        prefs = bpy.context.preferences.addons['cycles'].preferences
        prefs.compute_device_type = 'METAL'
        prefs.get_devices()
        for d in prefs.devices:
            d.use = True
        scene.cycles.device = 'GPU'
    except Exception:
        pass


def _palette():
    """Preview sheets pass the country's colours (sRGB hex) so models look as they do in the game."""
    out = {}
    for k, v in json.loads(os.environ.get('YF_PALETTE') or '{}').items():
        name = 'paint' if k == 'body' else k
        out[name] = tuple((int(v[i:i + 2], 16) / 255) ** 2.2 for i in (0, 2, 4))
    return out


def material(name):
    m = bpy.data.materials.get(name)
    if not m:
        m = bpy.data.materials.new(name)
        colour = tuple(c ** 2.2 for c in _srgb(name)) if name in PAINT else _palette().get(name, PREVIEW[name])
        m.diffuse_color = (*colour, 1)
        m.use_nodes = True
        bsdf = m.node_tree.nodes['Principled BSDF']
        bsdf.inputs['Base Color'].default_value = (*colour, 1)
        bsdf.inputs['Roughness'].default_value = 0.8
    return m


class Part:
    """One game node: everything added to it is exported as a single object."""

    def __init__(self, name, origin=(0, 0, 0), place=None):
        """origin = pivot; place = where that pivot ends up (turret pivots must be at z = 0: recoil moves z)."""
        self.name, self.origin, self.place, self.pieces = name, origin, place or origin, []
        self.parent = None    # name of the part this one hangs from in the game (a shin from a thigh)
        self.bake_offset = 0  # moved this far sideways while baking, so alternative poses do not shade each other

    def _add(self, bm, mat, bevel=0.0):
        # a bevel triples a piece's triangles and cannot be seen on thin parts
        if bevel and min(max(v.co[i] for v in bm.verts) - min(v.co[i] for v in bm.verts) for i in range(3)) < MIN_BEVEL:
            bevel = 0.0
        if bevel:
            bmesh.ops.bevel(bm, geom=bm.edges[:], offset=bevel, segments=1, affect='EDGES', profile=0.5, clamp_overlap=True)
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
        me = bpy.data.meshes.new('piece')
        bm.to_mesh(me)
        bm.free()
        me.materials.append(material(mat))
        ob = bpy.data.objects.new('piece', me)
        bpy.context.scene.collection.objects.link(ob)
        self.pieces.append(ob)

    def prism(self, mat, profile, width, x=0.0, bevel=0.05, taper=None):
        """Side profile [(z, y), ...] extruded across `width`. taper(y) -> width factor (sloped sides)."""
        bm = bmesh.new()
        sides = []
        for s in (-1, 1):
            sides.append([bm.verts.new(pt(x + s * width / 2 * (taper(y) if taper else 1), y, z)) for z, y in profile])
        a, b = sides
        bm.faces.new(a)
        bm.faces.new(b)
        for i in range(len(profile)):
            j = (i + 1) % len(profile)
            bm.faces.new((a[i], a[j], b[j], b[i]))
        self._add(bm, mat, bevel)

    def loft(self, mat, bottom, y0, top, y1, bevel=0.04):
        """Join two plan outlines [(x, z), ...] with the same point count (sloped armour)."""
        bm = bmesh.new()
        a = [bm.verts.new(pt(x, y0, z)) for x, z in bottom]
        b = [bm.verts.new(pt(x, y1, z)) for x, z in top]
        bm.faces.new(a)
        bm.faces.new(b)
        for i in range(len(a)):
            j = (i + 1) % len(a)
            bm.faces.new((a[i], a[j], b[j], b[i]))
        self._add(bm, mat, bevel)

    def box(self, mat, size, at, bevel=0.04):
        """size (w, h, d); at (x, y of the BOTTOM, z), the same convention as box() in the game."""
        w, h, d = size
        x, y, z = at
        self.prism(mat, [(z - d / 2, y), (z + d / 2, y), (z + d / 2, y + h), (z - d / 2, y + h)], w, x, bevel)

    def cyl(self, mat, radius, length, at, axis='y', seg=12, bevel=0.0):
        """Cylinder centred on `at`, lying along game axis x, y or z."""
        if radius < 0.1:
            seg = min(seg, 6)
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=radius, radius2=radius, depth=length)
        rot = {'y': Matrix.Identity(4), 'x': Matrix.Rotation(math.pi / 2, 4, 'Y'), 'z': Matrix.Rotation(math.pi / 2, 4, 'X')}[axis]
        bmesh.ops.transform(bm, matrix=Matrix.Translation(pt(*at)) @ rot, verts=bm.verts)
        self._add(bm, mat, bevel)

    def skin(self, mat, sections, bevel=0.0, smooth=False, soft=False):
        """Loft through cross-sections [(z, [(x, y), ...]), ...] with equal point counts: fuselages, ship hulls."""
        bm = bmesh.new()
        rings = [[bm.verts.new(pt(x, y, z)) for x, y in ring] for z, ring in sections]
        n = len(rings[0])
        for r0, r1 in zip(rings, rings[1:]):
            for i in range(n):
                j = (i + 1) % n
                bm.faces.new((r0[i], r0[j], r1[j], r1[i]))
        bm.faces.new(rings[0])
        bm.faces.new(rings[-1])
        self._add(bm, mat, bevel)
        if soft:   # soft goods (sandbags): smooth normals
            for pg in self.pieces[-1].data.polygons:
                pg.use_smooth = True

    def hexa(self, mat, bottom, top, bevel=0.0):
        """Any six-sided solid from two quads of (x, y, z): wings, fins, sloped plates."""
        bm = bmesh.new()
        a = [bm.verts.new(pt(*p)) for p in bottom]
        b = [bm.verts.new(pt(*p)) for p in top]
        bm.faces.new(a)
        bm.faces.new(b)
        for i in range(4):
            j = (i + 1) % 4
            bm.faces.new((a[i], a[j], b[j], b[i]))
        self._add(bm, mat, bevel)

    @contextlib.contextmanager
    def rot(self, pivot, pitch=0.0, yaw=0.0, roll=0.0):
        """Rotate everything added inside the block about a game-space point (degrees).
        pitch > 0 raises the front, yaw > 0 turns the front to the right, roll > 0 tips the top to the right."""
        mark = len(self.pieces)
        yield
        o = pt(*pivot)
        m = (Matrix.Translation(o) @ Matrix.Rotation(math.radians(yaw), 4, 'Z') @ Matrix.Rotation(math.radians(-pitch), 4, 'X')
             @ Matrix.Rotation(math.radians(roll), 4, 'Y') @ Matrix.Translation(-o))
        for ob in self.pieces[mark:]:
            ob.data.transform(m)

    def tube(self, mat, points, radius, seg=6, closed=False):
        """Round bar through game-space points (brackets, handles, rails, lifting eyes)."""
        pts = [pt(*p) for p in points]
        n = len(pts)
        bm = bmesh.new()
        rings, side = [], None
        for i, p in enumerate(pts):
            a = pts[i - 1] if (i or closed) else p
            b = pts[(i + 1) % n] if (i < n - 1 or closed) else p
            t = (b - a).normalized()
            if side is None:
                side = t.orthogonal().normalized()
            side = (side - t * side.dot(t)).normalized()
            up = t.cross(side)
            rings.append([bm.verts.new(p + (side * math.cos(k * math.tau / seg) + up * math.sin(k * math.tau / seg)) * radius)
                          for k in range(seg)])
        for i in range(n if closed else n - 1):
            r0, r1 = rings[i], rings[(i + 1) % n]
            for k in range(seg):
                bm.faces.new((r0[k], r0[(k + 1) % seg], r1[(k + 1) % seg], r1[k]))
        if not closed:
            bm.faces.new(rings[0])
            bm.faces.new(rings[-1])
        self._add(bm, mat)

    def lathe(self, mat, profile, at, seg=24, axis='x'):
        """Closed profile [(offset along the axis, radius), ...] spun around an axle parallel to x or y."""
        bm = bmesh.new()
        rings = []
        for k in range(seg):
            a = k * math.tau / seg
            c, sn = math.cos(a), math.sin(a)
            rings.append([bm.verts.new(pt(at[0] + u, at[1] + r * c, at[2] + r * sn) if axis == 'x'
                                       else pt(at[0] + r * c, at[1] + u, at[2] + r * sn)) for u, r in profile])
        for k in range(seg):
            r0, r1 = rings[k], rings[(k + 1) % seg]
            for i in range(len(profile)):
                j = (i + 1) % len(profile)
                bm.faces.new((r0[i], r0[j], r1[j], r1[i]))
        self._add(bm, mat)

    def build(self):
        bpy.ops.object.select_all(action='DESELECT')
        for ob in self.pieces:
            ob.select_set(True)
        main = self.pieces[0]
        bpy.context.view_layer.objects.active = main
        bpy.ops.object.join()
        main.name = main.data.name = self.name
        o = pt(*self.origin)
        main.data.transform(Matrix.Translation(-o))
        main.location = pt(*self.place)
        return main


def _weathering(image, clean=False):
    """One shader for the bake: ambient occlusion x grime x road dust, with brighter worn edges."""
    m = bpy.data.materials.new('bake')
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    new = nt.nodes.new

    def math_(op, a, b=None, clamp=False):
        n = new('ShaderNodeMath')
        n.operation, n.use_clamp = op, clamp
        for i, v in enumerate((a, b)):
            if v is None:
                continue
            if isinstance(v, (int, float)):
                n.inputs[i].default_value = v
            else:
                nt.links.new(v, n.inputs[i])
        return n.outputs[0]

    geo = new('ShaderNodeNewGeometry')
    ao = new('ShaderNodeAmbientOcclusion')
    ao.inputs['Distance'].default_value = 0.7 if clean else 0.45
    ao.samples = 16
    shade = math_('ADD', math_('MULTIPLY', math_('POWER', ao.outputs['AO'], 1.3), 0.62 if clean else 0.78), 0.38 if clean else 0.22)

    def noise(scale, detail=6):
        n = new('ShaderNodeTexNoise')
        n.inputs['Scale'].default_value = scale
        n.inputs['Detail'].default_value = detail
        nt.links.new(geo.outputs['Position'], n.inputs['Vector'])
        return n.outputs['Fac']

    # blotchy paint, fine speckle
    grime = math_('ADD', 0.91 if clean else 0.62, math_('MULTIPLY', noise(2.2), 0.18 if clean else 0.56))
    grime = math_('MULTIPLY', grime, math_('ADD', 0.96 if clean else 0.86, math_('MULTIPLY', noise(18), 0.08 if clean else 0.28)))
    # dust and mud thrown up from the ground (Blender z = height)
    sep = new('ShaderNodeSeparateXYZ')
    nt.links.new(geo.outputs['Position'], sep.inputs[0])
    low = math_('SUBTRACT', 1.0, math_('MULTIPLY', sep.outputs['Z'], 0.85), clamp=True)
    mud = math_('SUBTRACT', 1.0, math_('MULTIPLY', math_('MULTIPLY', low, noise(6)), 0.08 if clean else 0.5))
    # edges: where a rounded normal differs from the face normal the paint is rubbed
    bev = new('ShaderNodeBevel')
    bev.inputs['Radius'].default_value = 0.025
    bev.samples = 8
    dot = new('ShaderNodeVectorMath')
    dot.operation = 'DOT_PRODUCT'
    nt.links.new(bev.outputs[0], dot.inputs[0])
    nt.links.new(geo.outputs['True Normal'], dot.inputs[1])
    edge = math_('MULTIPLY', math_('SUBTRACT', 1.0, dot.outputs['Value']), 3.0, clamp=True)

    value = math_('MULTIPLY', math_('MULTIPLY', shade, grime), mud)
    value = math_('ADD', math_('MULTIPLY', value, 0.98 if clean else 0.9), math_('MULTIPLY', edge, math_('MULTIPLY', noise(9), 0.25 if clean else 0.55)), clamp=True)
    emit = new('ShaderNodeEmission')
    out = new('ShaderNodeOutputMaterial')
    nt.links.new(value, emit.inputs['Color'])
    nt.links.new(emit.outputs[0], out.inputs['Surface'])
    tex = new('ShaderNodeTexImage')
    tex.image = image
    nt.nodes.active = tex
    return m


def _painter(image, name):
    """Bake shader of one material of a painted model. Everything is computed in sRGB values."""
    m = bpy.data.materials.new('paint_' + name)
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    new = nt.nodes.new

    def put(sock, v):
        if isinstance(v, bpy.types.NodeSocket):
            nt.links.new(v, sock)
        else:
            sock.default_value = v

    def op(kind, a, b=0.0, clamp=False):
        n = new('ShaderNodeMath')
        n.operation, n.use_clamp = kind, clamp
        put(n.inputs[0], a)
        put(n.inputs[1], b)
        return n.outputs[0]

    def mul(*v):
        out = v[0]
        for x in v[1:]:
            out = op('MULTIPLY', out, x)
        return out

    def add(a, b):
        return op('ADD', a, b)

    def lerp(a, b, f):  # a, b numbers or sockets
        return add(a, mul(add(b, mul(a, -1.0)), f))

    def step(v, edge):
        return op('GREATER_THAN', v, edge)

    def ramp(v, lo, hi):
        return op('DIVIDE', add(v, -lo), hi - lo, clamp=True)

    geo = new('ShaderNodeNewGeometry')

    def xyz(src):
        n = new('ShaderNodeSeparateXYZ')
        nt.links.new(src, n.inputs[0])
        return n.outputs

    x, y, z = xyz(geo.outputs['Position'])
    up = xyz(geo.outputs['True Normal'])[2]
    top = step(up, 0.6)  # roofs and floors use plan coordinates, walls (along, height)
    u = lerp(add(x, y), x, top)
    v = lerp(z, y, top)

    def noise(scale, sx=1.0, sy=1.0, sz=1.0):
        n = new('ShaderNodeVectorMath')
        n.operation = 'MULTIPLY'
        nt.links.new(geo.outputs['Position'], n.inputs[0])
        n.inputs[1].default_value = (sx, sy, sz)
        t = new('ShaderNodeTexNoise')
        t.inputs['Scale'].default_value = scale
        t.inputs['Detail'].default_value = 6
        t.inputs['Roughness'].default_value = 0.65
        nt.links.new(n.outputs[0], t.inputs['Vector'])
        return t.outputs['Fac']

    tinted = name in TINTED
    _, pattern, size = PAINT.get(name, (None, 'noise', None))
    tone = lerp(0.95, 1.05, ramp(noise(0.8), 0.35, 0.65))
    tone = mul(tone, lerp(0.975, 1.025, ramp(noise(14), 0.4, 0.62)))
    if name in PHOTO:
        file, tile, strength = PHOTO[name]
        image_, mean = _photo(file)
        at = new('ShaderNodeCombineXYZ')
        put(at.inputs[0], op('DIVIDE', u, tile))
        put(at.inputs[1], op('DIVIDE', v, tile))
        grain = new('ShaderNodeTexImage')
        grain.image = image_
        nt.links.new(at.outputs[0], grain.inputs['Vector'])
        sep = new('ShaderNodeSeparateColor')
        nt.links.new(grain.outputs['Color'], sep.inputs[0])
        lum = add(add(mul(sep.outputs[0], 0.3), mul(sep.outputs[1], 0.59)), mul(sep.outputs[2], 0.11))
        tone = mul(tone, lerp(1.0, op('DIVIDE', lum, mean), strength))
    elif pattern in ('panel', 'slab'):
        w, h = size
        row = op('FLOOR', op('DIVIDE', v, h))
        uu = add(op('DIVIDE', u, w), mul(row, 0.5 if pattern == 'panel' else 0.0))
        col = op('FLOOR', uu)
        fu, fv = add(uu, mul(col, -1.0)), add(op('DIVIDE', v, h), mul(row, -1.0))
        rnd = new('ShaderNodeTexWhiteNoise')
        rnd.noise_dimensions = '2D'
        join = new('ShaderNodeCombineXYZ')
        put(join.inputs[0], col)
        put(join.inputs[1], row)
        nt.links.new(join.outputs[0], rnd.inputs['Vector'])
        tone = mul(tone, lerp(0.95, 1.05, rnd.outputs['Value']))
        seam = op('MAXIMUM', op('LESS_THAN', mul(fu, w), 0.04), op('LESS_THAN', mul(fv, h), 0.04))
        light = op('MAXIMUM', op('LESS_THAN', mul(add(fu, -0.04 / w), w), 0.04), op('LESS_THAN', mul(add(1.0, mul(fv, -1.0)), h), 0.04))
        tone = mul(tone, lerp(1.0, 1.22, light))
        tone = lerp(tone, 0.66 if pattern == 'slab' else 0.68, seam)
    elif pattern == 'slats':
        f = op('FRACT', op('DIVIDE', z, size[0]))
        tone = mul(tone, lerp(0.55, 1.2, f))
    colour = [1.0, 1.0, 1.0] if tinted else list(_srgb(name))
    if pattern == 'camo':
        # size = (three patch colours, patch scale, square digital pattern)
        patches, scale, square = size
        where = geo.outputs['Position']
        if square:
            snap = new('ShaderNodeVectorMath')
            snap.operation = 'SNAP'
            nt.links.new(where, snap.inputs[0])
            snap.inputs[1].default_value = (0.055,) * 3
            where = snap.outputs[0]
        for i, patch in enumerate(patches):
            move = new('ShaderNodeVectorMath')
            move.operation = 'ADD'
            nt.links.new(where, move.inputs[0])
            move.inputs[1].default_value = (7.3 * (i + 1), 3.1 * (i + 1), 5.7 * (i + 1))
            t = new('ShaderNodeTexNoise')
            t.inputs['Scale'].default_value = scale
            t.inputs['Detail'].default_value = 2
            nt.links.new(move.outputs[0], t.inputs['Vector'])
            mask = step(t.outputs['Fac'], 0.56)
            colour = [lerp(c, (patch >> shift & 255) / 255, mask) for c, shift in zip(colour, (16, 8, 0))]
    if pattern == 'hazard':
        stripe = step(op('FRACT', op('DIVIDE', add(add(x, y), z), size[0])), 0.5)
        colour = [lerp(c, r, stripe) for c, r in zip(colour, (0.68, 0.16, 0.1))]

    # light painted in: occlusion in corners, brighter tops, darker wall bases
    ao = new('ShaderNodeAmbientOcclusion')
    ao.inputs['Distance'].default_value = AO_DISTANCE
    ao.samples = 24
    shade = lerp(0.46, 1.08, op('POWER', ao.outputs['AO'], 1.2))
    shade = mul(shade, add(0.96, mul(up, 0.1)))
    shade = mul(shade, add(0.94, mul(ramp(z, 0.5, 5.0), 0.1)))  # soft light from above
    wall = op('LESS_THAN', op('ABSOLUTE', up), 0.6)
    low = op('SUBTRACT', 1.0, mul(add(z, -0.5), 0.9), clamp=True)
    shade = mul(shade, lerp(1.0, 0.84, mul(low, wall)))
    # rain streaks on walls, broad grime and oil on flat ground
    streak = mul(ramp(noise(1.0, 4.0, 4.0, 0.22), 0.5, 0.74), wall)
    grime = ramp(noise(0.55), 0.47, 0.72)
    dirt = op('MINIMUM', add(mul(streak, 0.45), mul(grime, 0.28)), 1.0)
    if tinted:
        dirt = mul(dirt, 0.4)
    colour = [lerp(c, mul(c, k), dirt) for c, k in zip(colour, (0.62, 0.55, 0.42))]
    if MUD and not tinted:
        # caked mud low down with a ragged edge, a film of road dust on flat tops, dark runs down the sides, chipped edges
        caked = mul(op('SUBTRACT', 1.0, op('DIVIDE', add(z, mul(add(noise(3.2), -0.5), 1.3)), MUD), clamp=True), 1.7)
        caked = op('MINIMUM', caked, 0.92)
        colour = [lerp(c, m_, caked) for c, m_ in zip(colour, (0.34, 0.27, 0.18))]
        dust = mul(step(up, 0.7), ramp(noise(1.7), 0.4, 0.68), 0.42)
        colour = [lerp(c, m_, dust) for c, m_ in zip(colour, (0.56, 0.48, 0.33))]
        runs = mul(ramp(noise(1.0, 7.0, 7.0, 0.5), 0.55, 0.72), wall, 0.45)
        colour = [lerp(c, m_, runs) for c, m_ in zip(colour, (0.2, 0.14, 0.09))]
    if pattern == 'slab':
        oil = mul(ramp(noise(1.3), 0.63, 0.72), top)
        colour = [lerp(c, 0.3, mul(oil, 0.45)) for c in colour]
    # worn, light-catching edges
    bev = new('ShaderNodeBevel')
    bev.inputs['Radius'].default_value = 0.045
    bev.samples = 8
    dot = new('ShaderNodeVectorMath')
    dot.operation = 'DOT_PRODUCT'
    nt.links.new(bev.outputs[0], dot.inputs[0])
    nt.links.new(geo.outputs['True Normal'], dot.inputs[1])
    edge = mul(op('SUBTRACT', 1.0, dot.outputs['Value']), 4.0)
    edge = mul(op('MINIMUM', edge, 1.0), ramp(ao.outputs['AO'], 0.55, 0.85), 0.24)

    if MUD and not tinted:
        chips = mul(step(op('SUBTRACT', 1.0, dot.outputs['Value']), 0.06), step(noise(11), 0.56))
        colour = [lerp(c, m_, mul(chips, 0.85)) for c, m_ in zip(colour, (0.17, 0.11, 0.08))]
    rgb = new('ShaderNodeCombineColor')
    for i, c in enumerate(colour):
        value = add(mul(c, tone, shade), edge)
        put(rgb.inputs[i], op('MAXIMUM', op('MINIMUM', value, 1.0), 0.11))  # 0 means "not baked" to _bake_ok
    emit = new('ShaderNodeEmission')
    out = new('ShaderNodeOutputMaterial')
    nt.links.new(rgb.outputs[0], emit.inputs['Color'])
    nt.links.new(emit.outputs[0], out.inputs['Surface'])
    tex = new('ShaderNodeTexImage')
    tex.image = image
    nt.nodes.active = tex
    return m


def _bake_ok(image, objs):
    """The GPU can run out of memory and leave all or part of the texture black without an error.
    A good bake paints at least the area its UV islands cover (more, with the margin around them)."""
    area = 0.0
    for o in objs:
        uv = o.data.uv_layers.active.data
        for poly in o.data.polygons:
            pts = [uv[i].uv for i in poly.loop_indices]
            area += abs(sum(a.x * b.y - b.x * a.y for a, b in zip(pts, pts[1:] + pts[:1]))) / 2
    values = image.pixels[:][0::4 * 7]
    return sum(v > 0.1 for v in values) / len(values) >= area


def _unwrap_and_bake(objs, size, clean, painted):
    scene = bpy.context.scene
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.002)
    bpy.ops.object.mode_set(mode='OBJECT')

    image = bpy.data.images.new('weathering', size, size)
    image.colorspace_settings.name = 'Non-Color'  # the game multiplies the raw value with its paint colour
    originals = [[s.material for s in o.material_slots] for o in objs]
    used = {m for mats in originals for m in mats}
    if painted:
        bake_mats = {m: _painter(image, m.name) for m in used}
    else:
        bake_mats = dict.fromkeys(used, _weathering(image, clean))
    for o in objs:
        for s in o.material_slots:
            s.material = bake_mats[s.material]
    scene.render.engine = 'CYCLES'
    use_gpu(scene)
    scene.cycles.samples = 16
    scene.render.bake.margin = 4
    bpy.ops.object.bake(type='EMIT')
    if not _bake_ok(image, objs):
        print('BAKE came out black, redoing it on the CPU')
        scene.cycles.device = 'CPU'
        bpy.ops.object.bake(type='EMIT')
        if not _bake_ok(image, objs):
            raise RuntimeError('bake failed: the texture is partly black')
    image.pack()
    if painted:
        one = bpy.data.materials.new('painted')
        one.use_nodes = True
        used = {one} | {m for m in used if m.name in TINTED}
        originals = [[m if m.name in TINTED else one for m in mats] for mats in originals]
    for o, mats in zip(objs, originals):
        for s, m in zip(o.material_slots, mats):
            s.material = m
    return image, used


def export(parts, name, folder='Units', texture=1024, scale=1.0, muzzle=None, clean=False, painted=True):
    """Bakes the model and writes Assets/_Project/Models/<folder>/<name>.fbx plus <name>_painted.png next to it.
    muzzle: where shots leave the gun (game coordinates, turret facing forward) - exported as an empty."""
    everything = list(parts) + [m for m in MOVING.values() if m.pieces]
    objs = [p.build() for p in everything]
    for p, o in zip(everything, objs):
        o.data.transform(Matrix.Scale(scale, 4))
        o.location *= scale
        o.location.x += p.bake_offset
    image, used = _unwrap_and_bake(objs, texture, clean, painted)
    for p, o in zip(everything, objs):
        o.location.x -= p.bake_offset
    named = {p.name: o for p, o in zip(everything, objs)}
    for p, o in zip(everything, objs):
        if p.parent:
            local = o.location - named[p.parent].location
            o.parent = named[p.parent]
            o.location = local

    root = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..', 'Assets', '_Project', 'Models', folder))
    os.makedirs(root, exist_ok=True)
    png = os.path.join(root, name + '_painted.png')
    image.filepath_raw = png
    image.file_format = 'PNG'
    image.save()
    tex_img = bpy.data.images.load(png)
    tex_img.colorspace_settings.name = 'sRGB'  # the baked values are already display (sRGB) values

    for m in used:
        nt = m.node_tree
        bsdf = nt.nodes['Principled BSDF']
        bsdf.inputs['Roughness'].default_value = 0.85
        if m.name == 'painted':
            tex = nt.nodes.new('ShaderNodeTexImage')
            tex.image = tex_img
            nt.links.new(tex.outputs['Color'], bsdf.inputs['Base Color'])
        elif m.name in TINTED:
            bsdf.inputs['Base Color'].default_value = (0.75, 0.1, 0.08, 1)
            m.diffuse_color = (0.75, 0.1, 0.08, 1)
    for m in bpy.data.materials:
        if m.name == 'accent':
            m.name = 'TeamColor'

    if muzzle:
        empty = bpy.data.objects.new('muzzle', None)
        empty.location = pt(*muzzle) * scale
        bpy.context.scene.collection.objects.link(empty)
    bpy.ops.object.select_all(action='SELECT')
    fbx = os.path.join(root, name + '.fbx')
    bpy.ops.export_scene.fbx(filepath=fbx, use_selection=True, object_types={'MESH', 'EMPTY'},
                             apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
                             bake_space_transform=True, mesh_smooth_type='FACE', add_leaf_bones=False,
                             path_mode='COPY', embed_textures=False)
    tris = sum(len(p.vertices) - 2 for o in objs for p in o.data.polygons)
    print(f'MODEL {folder}/{name}.fbx: {tris} triangles')
