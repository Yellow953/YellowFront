"""The autumn battlefield again with scanned CC0 vegetation and materials, rounded and detailed models and real skies.
blender -b --disable-autoexec --python photoreal.py -- <project> <out dir> <percent> <asset dir> cloudy clear"""
import math
import os
import random
import sys

import bpy
from mathutils import Matrix, Vector, noise

argv = sys.argv[sys.argv.index('--') + 1:]
ROOT, OUT, PERCENT, ASSETS, VARIANTS = argv[0], argv[1], argv[2], argv[3], argv[4:]

# the battle itself (layout, ground, smoke, fire, camera) comes from the concept script
source = open(f'{ROOT}/Tools/Blender/concept_looks.py').read()
assert '\nfor n in LOOKS:' in source
sys.argv = ['blender', '--', ROOT, OUT, PERCENT]
base = {'__name__': 'concept'}
exec(compile(source[:source.index('\nfor n in LOOKS:')], 'concept_looks.py', 'exec'), base)
L, link, image, mix, ramp, noise_tex, material = (base[k] for k in ('L', 'link', 'image', 'mix', 'ramp', 'noise_tex', 'material'))
height, road_y = base['height'], base['road_y']

L['cloudy'] = dict(L['autumn'], tint_a=(0.62, 0.6, 0.4), tint_b=(0.8, 0.72, 0.64), sunk=2.0, soft=9, exposure=0.3,
                   hdri='overcast_soil_puresky', hdri_k=1.0)
L['clear'] = dict(L['autumn'], tint_a=(0.85, 0.78, 0.46), tint_b=(1.0, 0.86, 0.7), sunk=3.8, sun=0xffdcb0, el=34, az=55, soft=1.2, exposure=0.15,
                  water=-0.1, hdri='autumn_field_puresky', hdri_k=0.75)


# ---------- ground: scanned forest floor and churned mud ----------
base_terrain = base['terrain']


def terrain(look):
    base_terrain(look)
    nt = bpy.data.materials['ground'].node_tree
    images = [n for n in nt.nodes if n.type == 'TEX_IMAGE']
    for n in images:
        name = n.image.name
        if name.startswith('grass'):
            continue
        key = 'brown_mud_leaves_01'
        n.image = image(f'{ASSETS}/{key}/{"nor" if "_n" in name else "diff"}.jpg', '_n' in name)
    bpy.data.meshes['ground'].uv_layers[0].data.foreach_set('uv', [c * 1.7 for p in bpy.data.meshes['ground'].uv_layers[0].data for c in p.uv])


# ---------- scanned plants and objects ----------
def scanned(name, whole=False):
    """Mesh parts of a downloaded model. whole: keep it as one thing, otherwise every object is a variant."""
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=f'{ASSETS}/{name}/{name}.gltf')
    bpy.context.view_layer.update()
    new = [o for o in bpy.data.objects if o not in before]
    meshes = [o for o in new if o.type == 'MESH']
    lods = [o for o in meshes if 'LOD' in o.name]
    if lods:
        meshes = [o for o in lods if 'LOD0' in o.name]
    parts = []
    for o in meshes:
        world = o.matrix_world.copy()
        if not whole:
            world.translation = Vector((0, 0, 0))
        parts.append((o.data, world))
    for o in new:
        bpy.data.objects.remove(o)
    print('ASSET', name, len(parts), 'parts', sum(len(d.polygons) for d, _ in parts), 'faces')
    return [parts] if whole else [[p] for p in parts]


def drop(variant, x, y, scale=1.0, spin=None, z=None):
    g = link(bpy.data.objects.new('s', None))
    g.location = (x, y, (height(x, y)[0] if z is None else z) - 0.03)
    g.rotation_euler.z = random.uniform(0, 6.3) if spin is None else spin
    g.scale = (scale,) * 3
    for data, world in variant:
        o = link(bpy.data.objects.new('sp', data))
        o.parent = g
        o.matrix_basis = world
    return g


def footprint(x, y):
    """Where buildings stand, so nothing grows through their floors."""
    return any(abs(x - bx) < w and abs(y - by) < d for bx, by, w, d in
               ((-12.5, 9.0, 6.0, 4.8), (8.0, 10.5, 5.8, 4.0), (23.0, 6.0, 5.5, 5.0), (-2.0, 23.0, 5.0, 11.0)))


def scatter(variants, count, scale, mud_limit=0.2, seed=1):
    random.seed(seed)
    placed = tries = 0
    while placed < count and tries < count * 6:
        tries += 1
        x, y = random.uniform(-36, 36), random.uniform(-22, 26)
        h, mud = height(x, y)
        if mud > mud_limit or footprint(x, y) or noise.noise(Vector((x * 0.14, y * 0.14, seed))) < -0.1:
            continue
        drop(random.choice(variants), x, y, scale * random.uniform(0.7, 1.35))
        placed += 1


def tufts(look):
    grass = scanned('grass_medium_01') + scanned('grass_medium_02')
    scatter(grass, 3600, 2.3, 0.3, 5)
    scatter(grass, 1400, 1.7, 0.55, 6)
    scatter(scanned('fern_02'), 110, 1.7, 0.1, 9)
    scatter(scanned('shrub_01', True), 60, 1.6, 0.05, 13)
    scatter(scanned('rock_09', True), 40, 0.7, 0.9, 17)
    random.seed(2)
    stump, log = scanned('tree_stump_01', True)[0], scanned('dead_tree_trunk', True)[0]
    drop(stump, -17, -3, 1.3)
    drop(stump, 26, -9, 1.1)
    drop(log, 21, 13, 1.1)
    barrel, crate = scanned('Barrel_01', True)[0], scanned('wooden_crate_01', True)[0]
    for x, y in ((-7.4, 6.8), (-6.6, 7.6), (16.5, 11.0)):
        drop(barrel, x, y, 1.35)
    for x, y in ((-12.4, -9.2), (-11.4, -10.0), (12.6, 3.6)):
        drop(crate, x, y, 1.5)


def trees(look, spots):
    broad, fir = scanned('tree_small_02', True)[0], scanned('fir_tree_01', True)[0]
    tall = lambda parts: max((m @ Vector(v.co)).z for d, m in parts for v in d.vertices)
    broad_k, fir_k = 9.0 / tall(broad), 10.5 / tall(fir)
    random.seed(21)
    for i, (x, y, s) in enumerate(spots):
        if i % 3 == 2:
            drop(fir, x, y, fir_k * s)
        else:
            drop(broad, x, y, broad_k * s * 1.2)
            drop(broad, x + 0.8, y + 0.5, broad_k * s)
            if i % 2 == 0:
                drop(broad, x + random.uniform(-3, 3), y + random.uniform(1.5, 4), broad_k * s * 0.75)


# ---------- the game's models: rounded edges, real surfaces ----------
base_weather, base_load, base_model = base['weather'], base['load'], base['model']


def box_tex(nt, path, scale, data=False):
    t = nt.nodes.new('ShaderNodeTexImage')
    t.image = image(path, data)
    t.projection = 'BOX'
    t.projection_blend = 0.25
    geo = nt.nodes.new('ShaderNodeNewGeometry')
    s = nt.nodes.new('ShaderNodeVectorMath')
    s.operation = 'SCALE'
    s.inputs['Scale'].default_value = scale
    nt.links.new(geo.outputs['Position'], s.inputs[0])
    nt.links.new(s.outputs[0], t.inputs['Vector'])
    return t.outputs['Color']


def weather(m, look_name, kind):
    base_weather(m, 'autumn', kind)
    nt = m.node_tree
    b = nt.nodes.get('Principled BSDF')
    if b is None:
        return
    colour = b.inputs['Base Color'].links[0].from_socket
    bump = b.inputs['Normal'].links[0].from_node
    geo = nt.nodes.new('ShaderNodeNewGeometry')
    normal = nt.nodes.new('ShaderNodeSeparateXYZ')
    nt.links.new(geo.outputs['Normal'], normal.inputs[0])
    if kind == 'build':
        key = m.get('surface', 'weathered_brown_planks')
        walls = box_tex(nt, f'{ASSETS}/{key}/diff.jpg', 0.45)
        colour = mix(nt, 0.75, colour, mix(nt, 1.0, colour, mix(nt, 1.0, walls, (2.6, 2.6, 2.6, 1), 'MULTIPLY'), 'MULTIPLY'))
        roof_key = m.get('roof', '')
        if roof_key:  # sloped faces become a real roof
            roof = mix(nt, 1.0, box_tex(nt, f'{ASSETS}/{roof_key}/diff.jpg', 0.4), (0.95, 0.9, 0.82, 1), 'MULTIPLY')
            slope = nt.nodes.new('ShaderNodeMath')
            slope.operation = 'MULTIPLY'
            nt.links.new(ramp(nt, normal.outputs['Z'], 0.25, 0.4), slope.inputs[0])
            nt.links.new(ramp(nt, normal.outputs['Z'], 0.97, 0.9), slope.inputs[1])
            colour = mix(nt, slope.outputs[0], colour, roof)
        bump.inputs['Strength'].default_value = 0.9
        bump.inputs['Distance'].default_value = 0.09
        nt.links.new(box_tex(nt, f'{ASSETS}/{key}/diff.jpg', 0.45, True), bump.inputs['Height'])
    elif kind == 'tank':
        grime = box_tex(nt, f'{ASSETS}/rusty_metal_02/diff.jpg', 0.5)
        colour = mix(nt, ramp(nt, noise_tex(nt, 1.8), 0.56, 0.7), colour, grime)  # rust and chipped paint
        dust = nt.nodes.new('ShaderNodeMath')
        dust.operation = 'MULTIPLY'
        nt.links.new(ramp(nt, normal.outputs['Z'], 0.6, 1.0), dust.inputs[0])
        nt.links.new(ramp(nt, noise_tex(nt, 3.5), 0.4, 0.75), dust.inputs[1])
        colour = mix(nt, dust.outputs[0], colour, (0.17, 0.13, 0.08, 1))
        edge = nt.nodes.new('ShaderNodeBevel')  # bare metal along the edges
        edge.inputs['Radius'].default_value = 0.05
        dot = nt.nodes.new('ShaderNodeVectorMath')
        dot.operation = 'DOT_PRODUCT'
        nt.links.new(edge.outputs['Normal'], dot.inputs[0])
        nt.links.new(geo.outputs['Normal'], dot.inputs[1])
        colour = mix(nt, ramp(nt, dot.outputs['Value'], 0.985, 0.9), colour, (0.24, 0.21, 0.18, 1))
        b.inputs['Metallic'].default_value = 0.35
        rough = nt.nodes.new('ShaderNodeMapRange')
        rough.inputs['To Min'].default_value = 0.3
        rough.inputs['To Max'].default_value = 0.75
        nt.links.new(noise_tex(nt, 2.2), rough.inputs['Value'])
        nt.links.new(rough.outputs['Result'], b.inputs['Roughness'])
    else:
        bump.inputs['Strength'].default_value = 0.7  # cloth creases
        nt.links.new(noise_tex(nt, 7), bump.inputs['Height'])
        b.inputs['Roughness'].default_value = 0.95
        colour = mix(nt, 1.0, colour, (0.62, 0.6, 0.55, 1), 'MULTIPLY')
    nt.links.new(colour, b.inputs['Base Color'])


SURFACES = {'Props/Izba': ('weathered_brown_planks', 'thatch_roof_angled'), 'Props/IzbaB': ('brown_planks_03', 'thatch_roof_angled'),
            'Props/RuinHouseA': ('red_brick_03', ''), 'Props/Church': ('plaster_grey_04', 'roof_09'),
            'Props/PlankFence': ('weathered_brown_planks', ''), 'Props/Cart': ('weathered_brown_planks', ''), 'Props/Sandbags': ('plaster_grey_04', '')}


def load(path, look_name, kind, team=None):
    fresh = path not in base['cache']
    if fresh:
        before = set(bpy.data.materials)
        import_fbx = bpy.ops.import_scene.fbx
        # tag the materials with their surfaces before base_load weathers them
        def tagged(m, ln, k):
            m['surface'], m['roof'] = SURFACES.get(path, ('weathered_brown_planks', ''))
            weather(m, ln, k)
        base['weather'] = tagged
    parts = base_load(path, look_name, kind, team)
    if fresh:
        import bmesh
        for _, data, _ in parts:
            bm = bmesh.new()
            bm.from_mesh(data)
            bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.001)
            bm.to_mesh(data)
            bm.free()
            for p in data.polygons:
                p.use_smooth = True
            if hasattr(data, 'set_sharp_from_angle'):
                data.set_sharp_from_angle(angle=math.radians(50))
    return parts


def track(g, width_x, length, top):
    """Separate track shoes around the running gear."""
    shoe = bpy.data.meshes.get('shoe')
    if shoe is None:
        v = [(x, y, z) for x in (-0.33, 0.33) for y in (-0.085, 0.085) for z in (-0.035, 0.035)]
        f = [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]
        steel = material('steel', (0.035, 0.028, 0.022, 1), 0.45)
        steel.node_tree.nodes['Principled BSDF'].inputs['Metallic'].default_value = 0.8
        shoe = base['mesh_from']('shoe', v, f, steel)
    r = top / 2
    straight = length - top
    loop = 2 * straight + 2 * math.pi * r
    n = int(loop / 0.2)
    for side in (-width_x, width_x):
        for i in range(n):
            d = loop * i / n
            if d < straight:
                y, z, a = -straight / 2 + d, 0.02, 0.0
            elif d < straight + math.pi * r:
                t = (d - straight) / r
                y, z, a = straight / 2 + math.sin(t) * r, r - math.cos(t) * r + 0.02, t
            elif d < 2 * straight + math.pi * r:
                y, z, a = straight / 2 - (d - straight - math.pi * r), 2 * r + 0.02, math.pi
            else:
                t = (d - 2 * straight - math.pi * r) / r
                y, z, a = -straight / 2 - math.sin(t) * r, r + math.cos(t) * r + 0.02, math.pi + t
            o = link(bpy.data.objects.new('shoe', shoe))
            o.parent = g
            o.location, o.rotation_euler = (side, y, z), (a, 0, 0)


def model(path, look_name, kind, x, y, heading=(0, -1), scale=1.0, *args, **kwargs):
    g = base_model(path, look_name, kind, x, y, heading, scale, *args, **kwargs)
    for c in g.children:
        bevel = c.modifiers.new('round', 'BEVEL')
        bevel.width = {'tank': 0.035, 'man': 0.05, 'build': 0.025}[kind]
        bevel.segments = 3 if kind == 'man' else 2
        bevel.limit_method = 'ANGLE'
        bevel.angle_limit = math.radians(35)
    if kind == 'tank':
        track(g, 1.33, 6.3, 0.95)
    return g


base.update(terrain=terrain, tufts=tufts, trees=trees, weather=weather, load=load, model=model)

# ---------- render, with a photographed sky ----------
real_render = bpy.ops.render.render


def sky(look):
    nt = bpy.context.scene.world.node_tree
    env = nt.nodes.new('ShaderNodeTexEnvironment')
    env.image = bpy.data.images.load(f'{ASSETS}/{look["hdri"]}/sky.hdr')
    bg = nt.nodes['Background']
    nt.links.new(env.outputs['Color'], bg.inputs['Color'])
    bg.inputs['Strength'].default_value = look['hdri_k']


for name in VARIANTS:
    look = L[name]
    # scene() builds everything then calls render; hook in just before that to swap the sky
    ops_render = bpy.ops.render

    class Hook:
        def render(self, **kw):
            sky(look)
            eye = bpy.context.scene.camera.data
            eye.dof.use_dof = True
            eye.dof.focus_distance = 82
            eye.dof.aperture_fstop = 0.35
            return real_render(**kw)

    class Ops:
        def __getattr__(self, attr):
            return Hook() if attr == 'render' else getattr(bpy.ops, attr)

    class Bpy:
        ops = Ops()

        def __getattr__(self, attr):
            return getattr(bpy, attr)

    base['bpy'] = Bpy()
    base['scene'](name)
    base['bpy'] = bpy
