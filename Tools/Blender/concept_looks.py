"""One battlefield in several realistic looks, built from the game's own models and photo textures.
blender -b --python real.py -- <project> <out dir> <percent> autumn summer winter night photo"""
import math
import random
import sys

import bpy
from mathutils import Matrix, Vector, noise

args = sys.argv[sys.argv.index('--') + 1:]
ROOT, OUT, PERCENT, LOOKS = args[0], args[1], int(args[2]), args[3:]
MODELS = ROOT + '/Assets/_Project/Models/'
PHOTO = ROOT + '/Tools/Terrain/photo/'

L = {
    'autumn': dict(a='grass', b='mud', tint_a=(0.55, 0.50, 0.30), tint_b=(0.55, 0.45, 0.36), tuft=(0x6f6a3a, 0x97834a), leaves=(1.0, 0.72, 0.32), leafn=0.55,
                   sky=0x9aa6b4, skyk=1.0, sun=0xf2ece0, sunk=2.6, el=48, az=40, soft=18, water=-0.07, exposure=0.8, haze=0.006),
    'summer': dict(a='drygrass', b='dirt', tint_a=(0.92, 0.82, 0.48), tint_b=(0.95, 0.76, 0.55), tuft=(0x8f8a3c, 0xcbae5c), leaves=(0.75, 0.9, 0.4), leafn=1.0,
                   sky=0x7fa4d8, skyk=0.75, sun=0xffc27a, sunk=5.2, el=22, az=62, soft=1.5, water=None, exposure=0.15, haze=0.004),
    'winter': dict(a='snow', b='mud', tint_a=(1.1, 1.13, 1.18), tint_b=(2.0, 2.0, 2.05), tuft=(0x8a7d5c, 0xb7a885), leaves=(0.7, 0.62, 0.45), leafn=0.0,
                   sky=0xa9bcd8, skyk=0.85, sun=0xffe2c0, sunk=2.6, el=19, az=-55, soft=2, water=None, exposure=-0.1, haze=0.005),
    'night': dict(a='grass', b='mud', tint_a=(0.4, 0.42, 0.3), tint_b=(0.45, 0.38, 0.32), tuft=(0x545a34, 0x6c6840), leaves=(0.6, 0.65, 0.4), leafn=0.75,
                  sky=0x1c2c52, skyk=0.55, sun=0x8fa8e8, sunk=0.55, el=42, az=-35, soft=3, water=-0.075, exposure=0.9, haze=0.008),
}
L['photo'] = dict(L['autumn'], tint_a=(0.7, 0.68, 0.45), leafn=0.8, sunk=3.6, el=36, az=55, soft=3, water=-0.085, sky=0xc0c6cc, skyk=0.8, exposure=0.55)


def rgb(h):
    def lin(c):
        c /= 255
        return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4
    return (lin(h >> 16 & 255), lin(h >> 8 & 255), lin(h & 255), 1)


def link(o):
    bpy.context.scene.collection.objects.link(o)
    return o


def image(path, data=False):
    img = bpy.data.images.load(path, check_existing=True)
    if data:
        img.colorspace_settings.name = 'Non-Color'
    return img


def material(name, colour, rough=0.9, emit=0.0):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = m.node_tree.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value = colour
    b.inputs['Roughness'].default_value = rough
    if emit:
        b.inputs['Emission Color'].default_value = colour
        b.inputs['Emission Strength'].default_value = emit
    return m


def mix(nt, fac, a, b, blend='MIX'):
    n = nt.nodes.new('ShaderNodeMix')
    n.data_type = 'RGBA'
    n.blend_type = blend
    for socket, value in ((n.inputs[0], fac), (n.inputs[6], a), (n.inputs[7], b)):
        if isinstance(value, bpy.types.NodeSocket):
            nt.links.new(value, socket)
        else:
            socket.default_value = value
    return n.outputs[2]


def ramp(nt, src, lo, hi):
    n = nt.nodes.new('ShaderNodeMapRange')
    n.inputs['From Min'].default_value = lo
    n.inputs['From Max'].default_value = hi
    nt.links.new(src, n.inputs['Value'])
    return n.outputs['Result']


def noise_tex(nt, scale):
    geo = nt.nodes.new('ShaderNodeNewGeometry')
    n = nt.nodes.new('ShaderNodeTexNoise')
    n.inputs['Scale'].default_value = scale
    n.inputs['Detail'].default_value = 8
    n.inputs['Roughness'].default_value = 0.7
    nt.links.new(geo.outputs['Position'], n.inputs['Vector'])
    return n.outputs['Fac']


# ---------- terrain ----------
def road_y(x):
    return -3.0 + 2.2 * math.sin(x * 0.11) - x * 0.12


CRATERS = [(4.5, 2.0, 2.6), (-14, -11, 1.8), (17, 5, 2.0), (-2, -13, 1.2), (21, -12, 1.6), (-21, 4, 1.4)]


def height(x, y):
    h = 0.22 * noise.noise(Vector((x * 0.09, y * 0.09, 0))) + 0.07 * noise.noise(Vector((x * 0.5, y * 0.5, 3)))
    d = y - road_y(x)
    mud = max(0.0, min(1.0, (3.6 - abs(d)) / 1.4 + noise.noise(Vector((x * 0.45, y * 0.45, 7))) * 0.7))
    if abs(d) < 3.6:
        h *= 0.35
        for off in (-1.25, 1.25):  # ruts
            h -= 0.2 * math.exp(-((d - off) / 0.34) ** 2) * (1 + 0.6 * noise.noise(Vector((x * 0.6, off, 0))))
        h += 0.05 * noise.noise(Vector((x * 2.6, y * 2.6, 9)))
    for cx, cy, r in CRATERS:
        q = math.hypot(x - cx, y - cy) / r
        if q < 1.8:
            h += -0.55 * math.exp(-(q * 1.6) ** 2) + 0.2 * math.exp(-((q - 1.1) / 0.3) ** 2)
            mud = max(mud, min(1.0, 2.4 - q * 1.6 + noise.noise(Vector((x, y, 2)))))
    return h, mud


def terrain(look):
    nx, ny, w, d = 420, 320, 96.0, 72.0
    verts, faces, muds = [], [], []
    for j in range(ny + 1):
        for i in range(nx + 1):
            x, y = -w / 2 + w * i / nx, -d / 2 + d * j / ny
            h, mud = height(x, y)
            verts.append((x, y, h))
            muds.append(mud)
    for j in range(ny):
        for i in range(nx):
            a = j * (nx + 1) + i
            faces.append((a, a + 1, a + nx + 2, a + nx + 1))
    me = bpy.data.meshes.new('ground')
    me.from_pydata(verts, [], faces)
    uv = me.uv_layers.new(name='UVMap')
    for loop in me.loops:
        uv.data[loop.index].uv = (verts[loop.vertex_index][0] / 7, verts[loop.vertex_index][1] / 7)
    attr = me.attributes.new('mud', 'FLOAT', 'POINT')
    attr.data.foreach_set('value', muds)
    for p in me.polygons:
        p.use_smooth = True
    m = material('ground', (1, 1, 1, 1))
    nt = m.node_tree
    bsdf = nt.nodes['Principled BSDF']
    col, nrm = [], []
    for key, tint in ((look['a'], look['tint_a']), (look['b'], look['tint_b'])):
        c = nt.nodes.new('ShaderNodeTexImage')
        c.image = image(f'{PHOTO}{key}.jpg')
        col.append(mix(nt, 1.0, c.outputs['Color'], tint + (1,), 'MULTIPLY'))
        n = nt.nodes.new('ShaderNodeTexImage')
        n.image = image(f'{PHOTO}{key}_n.jpg', True)
        nrm.append(n.outputs['Color'])
    fac = nt.nodes.new('ShaderNodeAttribute')
    fac.attribute_name = 'mud'
    second = col[1]
    if look['a'] == 'snow':  # trampled slush: the snow shows through the churned earth
        second = mix(nt, ramp(nt, noise_tex(nt, 0.7), 0.4, 0.62), col[1], mix(nt, 1.0, col[0], (0.5, 0.48, 0.47, 1), 'MULTIPLY'))
    base = mix(nt, fac.outputs['Fac'], col[0], second)
    base = mix(nt, ramp(nt, noise_tex(nt, 0.12), 0.35, 0.7), base, (0.45, 0.42, 0.4, 1), 'MULTIPLY')  # large patches
    nt.links.new(base, bsdf.inputs['Base Color'])
    normal = nt.nodes.new('ShaderNodeNormalMap')
    normal.inputs['Strength'].default_value = 1.1
    nt.links.new(mix(nt, fac.outputs['Fac'], nrm[0], nrm[1]), normal.inputs['Color'])
    nt.links.new(normal.outputs['Normal'], bsdf.inputs['Normal'])
    rough = nt.nodes.new('ShaderNodeMapRange')
    rough.inputs['To Min'].default_value = 0.95
    rough.inputs['To Max'].default_value = 0.6 if look['water'] is not None else 0.9
    nt.links.new(fac.outputs['Fac'], rough.inputs['Value'])
    nt.links.new(rough.outputs['Result'], bsdf.inputs['Roughness'])
    me.materials.append(m)
    link(bpy.data.objects.new('ground', me))
    if look['water'] is not None:  # standing water fills the ruts and craters
        wm = bpy.data.meshes.new('water')
        z = look['water']
        wm.from_pydata([(-48, -36, z), (48, -36, z), (48, 36, z), (-48, 36, z)], [], [(0, 1, 2, 3)])
        water = material('water', (0.045, 0.035, 0.024, 1), 0.04)
        wm.materials.append(water)
        link(bpy.data.objects.new('water', wm))


# ---------- vegetation ----------
def mesh_from(name, verts, faces, m, uvs=None):
    me = bpy.data.meshes.new(name)
    me.from_pydata(verts, [], faces)
    if uvs:
        layer = me.uv_layers.new(name='UVMap')
        for loop in me.loops:
            layer.data[loop.index].uv = uvs[loop.vertex_index]
    me.materials.append(m)
    return me


def place(me, pos, rot=(0, 0, 0), scale=1.0, name='i'):
    o = bpy.data.objects.new(name, me)
    o.location, o.rotation_euler, o.scale = pos, rot, (scale,) * 3
    return link(o)


def tufts(look):
    random.seed(5)
    meshes = []
    for k in range(6):
        v, f = [], []
        for _ in range(16):
            a, r, hh = random.uniform(0, 6.3), random.uniform(0, 0.22), random.uniform(0.18, 0.5)
            bx, by = math.cos(a) * r, math.sin(a) * r
            lean = random.uniform(0.05, 0.3)
            n = len(v)
            v += [(bx - 0.018, by, 0), (bx + 0.018, by, 0), (bx + math.cos(a) * lean, by + math.sin(a) * lean, hh)]
            f.append((n, n + 1, n + 2))
        meshes.append(mesh_from('tuft', v, f, material('tuft', rgb(look['tuft'][k % 2]), 1.0)))
    count = 3200 if look['a'] != 'snow' else 550
    placed = 0
    while placed < count:
        x, y = random.uniform(-36, 36), random.uniform(-22, 26)
        h, mud = height(x, y)
        if mud > 0.25 or noise.noise(Vector((x * 0.16, y * 0.16, 11))) < -0.12:
            continue
        place(random.choice(meshes), (x, y, h - 0.02), (0, 0, random.uniform(0, 6.3)), random.uniform(0.6, 1.3))
        placed += 1


def leaf_material(path, tint):
    m = material('leaf', (1, 1, 1, 1), 0.75)
    nt = m.node_tree
    b = nt.nodes['Principled BSDF']
    t = nt.nodes.new('ShaderNodeTexImage')
    t.image = image(path)
    nt.links.new(mix(nt, 1.0, t.outputs['Color'], tint + (1,), 'MULTIPLY'), b.inputs['Base Color'])
    nt.links.new(t.outputs['Alpha'], b.inputs['Alpha'])
    return m


def cluster(m, n, spread, size):
    v, f, uv = [], [], []
    for _ in range(n):
        while True:
            p = Vector((random.uniform(-1, 1), random.uniform(-1, 1), random.uniform(-1, 1)))
            if p.length <= 1:
                break
        p *= spread
        rot = Matrix.Rotation(random.uniform(0, 6.3), 3, 'Z') @ Matrix.Rotation(random.uniform(-1.0, 1.0), 3, 'X')
        s = size * random.uniform(0.7, 1.25)
        k = len(v)
        for cu, cv in ((0, 0), (1, 0), (1, 1), (0, 1)):
            v.append(tuple(p + rot @ Vector(((cu - 0.5) * s, (cv - 0.5) * s, 0))))
            uv.append((cu, cv))
        f.append((k, k + 1, k + 2, k + 3))
    return mesh_from('cluster', v, f, m, uv)


def limb(v, f, a, b, ra, rb, sides=7):
    a, b = Vector(a), Vector(b)
    q = (b - a).to_track_quat('Z', 'Y')
    k = len(v)
    for p, r in ((a, ra), (b, rb)):
        v += [tuple(p + q @ Vector((math.cos(i / sides * math.tau) * r, math.sin(i / sides * math.tau) * r, 0))) for i in range(sides)]
    f += [(k + i, k + (i + 1) % sides, k + sides + (i + 1) % sides, k + sides + i) for i in range(sides)]


def trees(look, spots):
    bark = material('bark', rgb(0x3f342a), 1.0)
    leaves = [leaf_material(f'{PHOTO}{n}.png', look['leaves']) for n in ('oakleaf0', 'oakleaf2', 'birchleaf1')]
    random.seed(21)
    kinds = []
    for k in range(4):
        v, f, tips = [], [], []
        limb(v, f, (0, 0, 0), (0.1, 0, 3.2), 0.3, 0.18, 9)
        limb(v, f, (0.1, 0, 3.2), (-0.1, 0.1, 6.2), 0.18, 0.05)
        for i in range(13):
            z = 2.4 + i * 0.3
            a = i * 2.4 + k
            ln = random.uniform(1.4, 2.6) * (1 - (z - 2.4) / 7)
            mid = (math.cos(a) * ln * 0.6, math.sin(a) * ln * 0.6, z + ln * 0.35)
            end = (math.cos(a + 0.3) * ln, math.sin(a + 0.3) * ln, z + ln * 0.75)
            limb(v, f, (0, 0, z), mid, 0.1, 0.055, 6)
            limb(v, f, mid, end, 0.055, 0.015, 5)
            for _ in range(3):
                t = (end[0] + random.uniform(-0.6, 0.6), end[1] + random.uniform(-0.6, 0.6), end[2] + random.uniform(-0.3, 0.7))
                limb(v, f, mid, t, 0.025, 0.006, 4)
                tips.append(t)
        wood = mesh_from('wood', v, f, bark)
        crown = cluster(leaves[k % 3], int(34 * look['leafn']), 0.85, 0.5) if look['leafn'] else None
        kinds.append((wood, crown, tips))
    for x, y, s in spots:
        wood, crown, tips = random.choice(kinds)
        h = height(x, y)[0] - 0.1
        spin = random.uniform(0, 6.3)
        place(wood, (x, y, h), (0, 0, spin), s)
        if crown:
            for t in tips:
                if random.random() < 0.85:
                    p = Matrix.Rotation(spin, 3, 'Z') @ Vector(t) * s
                    place(crown, (x + p.x, y + p.y, h + p.z), (0, 0, random.uniform(0, 6.3)), s * random.uniform(0.8, 1.2))


# ---------- the game's models ----------
cache = {}


def weather(m, look_name, kind):
    """Grime, snow and whitewash laid over a model's painted texture."""
    nt = m.node_tree
    b = nt.nodes.get('Principled BSDF')
    if b is None:
        return
    sock = b.inputs['Base Color']
    src = sock.links[0].from_socket if sock.is_linked else None
    base = src if src else tuple(sock.default_value)
    blotch = noise_tex(nt, 1.3)
    base = mix(nt, ramp(nt, blotch, 0.3, 0.75), base, (0.55, 0.5, 0.45, 1), 'MULTIPLY')
    geo = nt.nodes.new('ShaderNodeNewGeometry')
    xyz = nt.nodes.new('ShaderNodeSeparateXYZ')
    nt.links.new(geo.outputs['Position'], xyz.inputs[0])
    low = ramp(nt, xyz.outputs['Z'], 1.3, 0.1)
    patch = nt.nodes.new('ShaderNodeMath')
    patch.operation = 'MULTIPLY'
    nt.links.new(low, patch.inputs[0])
    nt.links.new(ramp(nt, noise_tex(nt, 2.6), 0.3, 0.62), patch.inputs[1])
    base = mix(nt, patch.outputs[0], base, (0.075, 0.05, 0.03, 1))
    if look_name == 'winter':
        if kind in ('tank', 'man'):
            base = mix(nt, ramp(nt, noise_tex(nt, 1.6), 0.5, 0.68), base, (0.4, 0.42, 0.45, 1))  # worn whitewash
        normal = nt.nodes.new('ShaderNodeSeparateXYZ')
        nt.links.new(geo.outputs['Normal'], normal.inputs[0])
        base = mix(nt, ramp(nt, normal.outputs['Z'], 0.35 if kind == 'build' else 0.93, 0.75 if kind == 'build' else 1.0), base, (0.8, 0.83, 0.88, 1))
    nt.links.new(base, sock)
    bump = nt.nodes.new('ShaderNodeBump')
    bump.inputs['Strength'].default_value = 0.35
    bump.inputs['Distance'].default_value = 0.05
    nt.links.new(noise_tex(nt, 14), bump.inputs['Height'])
    nt.links.new(bump.outputs['Normal'], b.inputs['Normal'])
    b.inputs['Roughness'].default_value = 0.6 if kind == 'tank' else 0.85


def load(path, look_name, kind, team=None):
    if path not in cache:
        before = set(bpy.data.objects)
        bpy.ops.import_scene.fbx(filepath=MODELS + path + '.fbx')
        bpy.context.view_layer.update()
        new = [o for o in bpy.data.objects if o not in before]
        parts = [(o.name.split('.')[0], o.data, o.matrix_world.copy()) for o in new if o.type == 'MESH']
        for m in {s for _, me, _ in parts for s in me.materials}:
            if m.name.startswith('TeamColor') and team:
                b = m.node_tree.nodes.get('Principled BSDF')
                if b:
                    b.inputs['Base Color'].default_value = rgb(team)
            weather(m, look_name, kind)
        for o in new:
            bpy.data.objects.remove(o)
        cache[path] = parts
    return cache[path]


def model(path, look_name, kind, x, y, heading=(0, -1), scale=1.0, skip=(), turret=0.0, team=None, z=None, tilt=0.0):
    g = link(bpy.data.objects.new('g', None))
    g.location = (x, y, height(x, y)[0] if z is None else z)
    g.rotation_euler = (tilt, 0, math.atan2(heading[0], -heading[1]))
    g.scale = (scale,) * 3
    for name, me, world in load(path, look_name, kind, team):
        if name in skip:
            continue
        c = link(bpy.data.objects.new(name, me))
        c.parent = g
        mw = world
        if name == 'turret' and turret:
            pivot = Matrix.Translation(world.translation)
            mw = pivot @ Matrix.Rotation(turret, 4, 'Z') @ pivot.inverted() @ world
        c.matrix_basis = mw
    return g


# ---------- smoke and fire ----------
def smoke(pos, radius, density, colour, seed):
    import bmesh
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=2, radius=1)
    me = bpy.data.meshes.new('puff')
    bm.to_mesh(me)
    bm.free()
    m = bpy.data.materials.new('smoke')
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.remove(nt.nodes['Principled BSDF'])
    vol = nt.nodes.new('ShaderNodeVolumePrincipled')
    vol.inputs['Color'].default_value = colour
    tc = nt.nodes.new('ShaderNodeTexCoord')
    n = nt.nodes.new('ShaderNodeTexNoise')
    n.inputs['Scale'].default_value = 2.2
    n.inputs['Detail'].default_value = 6
    off = nt.nodes.new('ShaderNodeVectorMath')
    off.inputs[1].default_value = (seed * 3.1, seed * 1.7, 0)
    nt.links.new(tc.outputs['Object'], off.inputs[0])
    nt.links.new(off.outputs[0], n.inputs['Vector'])
    length = nt.nodes.new('ShaderNodeVectorMath')
    length.operation = 'LENGTH'
    nt.links.new(tc.outputs['Object'], length.inputs[0])
    edge = nt.nodes.new('ShaderNodeMath')
    edge.operation = 'MULTIPLY'
    nt.links.new(ramp(nt, length.outputs['Value'], 1.0, 0.45), edge.inputs[0])
    nt.links.new(ramp(nt, n.outputs['Fac'], 0.46, 0.66), edge.inputs[1])
    dens = nt.nodes.new('ShaderNodeMath')
    dens.operation = 'MULTIPLY'
    dens.inputs[1].default_value = density
    nt.links.new(edge.outputs[0], dens.inputs[0])
    nt.links.new(dens.outputs[0], vol.inputs['Density'])
    nt.links.new(vol.outputs[0], nt.nodes['Material Output'].inputs['Volume'])
    me.materials.append(m)
    place(me, pos, (0, 0, seed), radius)


def column(x, y, z, n, colour, density=2.6):
    random.seed(int(x * 13 + y))
    for i in range(n):
        smoke((x + i * 0.75 + random.uniform(-0.4, 0.4), y + i * 0.2, z + i * 1.25), 1.0 + i * 0.32, density / (1 + i * 0.22), colour, i + int(x))


def fire(x, y, z, size, power):
    random.seed(int(x * 7 + z * 3))
    hot, warm = material('hot', (1.0, 0.55, 0.09, 1), 1.0, 14), material('warm', (1.0, 0.16, 0.01, 1), 1.0, 7)
    for i in range(int(46 * size)):
        bx, by = x + random.gauss(0, 0.5 * size), y + random.gauss(0, 0.4 * size)
        h, r = random.uniform(0.4, 1.6) * size, random.uniform(0.07, 0.2) * size
        v = [(bx - r, by, z), (bx + r, by, z), (bx, by - r, z), (bx, by + r, z), (bx + random.uniform(-0.3, 0.3), by + random.uniform(-0.3, 0.3), z + h)]
        link(bpy.data.objects.new('flame', mesh_from('flame', v, [(0, 2, 4), (2, 1, 4), (1, 3, 4), (3, 0, 4)], hot if i % 3 == 0 else warm)))
    lamp = bpy.data.lights.new('fire', 'POINT')
    lamp.color = (1.0, 0.42, 0.12)
    lamp.energy = power
    lamp.shadow_soft_size = 0.6 * size
    o = link(bpy.data.objects.new('fire', lamp))
    o.location = (x, y - 0.6, z + 1.2 * size)


# ---------- the battle ----------
def scene(name):
    look = L[name]
    skin = 'autumn' if name == 'photo' else name
    bpy.ops.wm.read_factory_settings(use_empty=True)
    cache.clear()
    sc = bpy.context.scene
    terrain(look)
    tufts(look)
    model('Props/IzbaB', skin, 'build', -12.5, 9.0, (0.2, -1), 1.0)
    model('Props/RuinHouseA', skin, 'build', 8.0, 10.5, (-0.15, -1), 1.05)
    model('Props/Izba', skin, 'build', 23.0, 6.0, (-0.7, -0.7), 0.95)
    model('Props/Church', skin, 'build', -2.0, 24.0, (0.25, -1), 1.0)
    for x, y, hx in ((-19.5, 4.5, 0.05), (-13.0, 4.2, -0.02), (15.5, 9.0, 0.4)):
        model('Props/PlankFence', skin, 'build', x, y, (hx, -1), 1.0)
    model('Props/Sandbags', skin, 'build', -8.0, -9.6, (0.15, -1), 1.1)
    model('Props/Sandbags', skin, 'build', 9.5, 3.4, (-0.3, -1), 1.1)
    model('Props/Cart', skin, 'build', -5.5, 6.0, (1, -0.4), 1.2, tilt=0.12)
    trees(look, [(-24, 10, 1.25), (-21, 15, 1.05), (-27, 1, 1.1), (-7, 14, 1.0), (2.5, 17, 1.15), (16, 16, 1.2), (27, 12, 1.05), (30, -2, 1.1), (-25, -12, 1.2),
                 (-19, -17, 0.95), (25, -15, 1.0), (13, 20, 1.1), (-14, 21, 1.2), (31, 20, 1.3), (-32, 18, 1.3), (-33, -6, 1.2), (20, -19, 0.9)])

    east = (1, -0.12)
    model('Units/GermanPanzerIV', skin, 'tank', -10.5, road_y(-10.5), east, 1.2, turret=-0.25, team=0x5b5f55)
    model('Units/GermanPanzerIV', skin, 'tank', -22.0, road_y(-22.0) + 0.3, (1, -0.3), 1.2, team=0x5b5f55)
    model('Units/SovietT34', skin, 'tank', 14.5, road_y(14.5), (-0.9, 0.5), 1.2, turret=0.6, team=0x6e2a22)
    hide = ('bodyB', 'bodyBAim')
    random.seed(8)
    for i, (x, y) in enumerate(((-7.0, -8.0), (-5.2, -8.9), (-9.0, -8.6), (-3.0, -7.4), (-12.5, -9.5), (-1.2, -9.8), (-6.0, -11.2), (-10.2, -11.6), (-2.4, 1.4), (-4.6, 2.2))):
        model('Units/GermanGrenadier', skin, 'man', x, y, (1, 0.4 + random.uniform(-0.25, 0.25)), 1.5, hide + (('body',) if i % 2 else ('bodyAim',)), team=0x4a4f46)
    for i, (x, y) in enumerate(((8.0, 2.0), (9.8, 1.8), (11.4, 2.4), (12.0, 6.4), (19.0, -3.0), (20.8, -1.6), (18.2, -5.0))):
        model('Units/SovietRifleman', skin, 'man', x, y, (-1, -0.45 + random.uniform(-0.25, 0.25)), 1.5, hide + (('body',) if i % 3 else ('bodyAim',)), team=0x6e2a22)

    dark = (0.05, 0.048, 0.045, 1)
    pale = (0.42, 0.4, 0.37, 1)
    column(15.2, road_y(15.2), 2.2, 9, dark, 6.0)
    column(8.6, 10.4, 1.8, 9, dark if name != 'winter' else (0.12, 0.11, 0.1, 1), 4.5)
    fire(15.6, road_y(15.6) - 0.1, 2.0, 0.6, 500 if name == 'night' else 120)
    fire(9.0, 11.0, 1.0, 1.25 if name == 'night' else 0.8, 2600 if name == 'night' else 200)
    fire(6.2, 9.6, 0.4, 0.55, 500 if name == 'night' else 60)
    for i in range(5):  # a fresh shell burst
        random.seed(40 + i)
        smoke((4.5 + random.uniform(-1.2, 1.2), 2.0 + random.uniform(-1, 1), 0.7 + i * 0.55), 1.0 + i * 0.22, 3.5 - i * 0.4, pale, 30 + i)
    if name == 'night':
        flash = material('flash', (1.0, 0.75, 0.3, 1), 1.0, 60)
        for x, y, z, dx, dy in ((-3.6, -8.2, 2.0, 1, 0.45), (-10.9, -9.4, 2.0, 1, 0.3), (6.6, 1.2, 2.0, -1, -0.45), (-5.6, road_y(-5.6) - 0.1, 2.5, 1, -0.12)):
            d = Vector((dx, dy, 0)).normalized()
            v, f = [], []
            limb(v, f, (x, y, z), tuple(Vector((x, y, z)) + d * 1.2), 0.16, 0.01, 6)
            limb(v, f, tuple(Vector((x, y, z)) + d * 3.5), tuple(Vector((x, y, z)) + d * 7.5), 0.035, 0.035, 5)
            link(bpy.data.objects.new('shot', mesh_from('shot', v, f, flash)))
            lamp = bpy.data.lights.new('flash', 'POINT')
            lamp.color, lamp.energy = (1.0, 0.72, 0.35), 260
            link(bpy.data.objects.new('flash', lamp)).location = (x + d.x, y + d.y, z + 0.4)

    world = bpy.data.worlds.new('w')
    sc.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes['Background']
    bg.inputs[0].default_value = rgb(look['sky'])
    bg.inputs[1].default_value = look['skyk']
    sun = bpy.data.lights.new('sun', 'SUN')
    sun.color, sun.energy, sun.angle = rgb(look['sun'])[:3], look['sunk'], math.radians(look['soft'])
    link(bpy.data.objects.new('sun', sun)).rotation_euler = (math.radians(90 - look['el']), 0, math.radians(look['az']))

    cam = bpy.data.cameras.new('cam')
    cam.lens = 70
    eye = link(bpy.data.objects.new('cam', cam))
    sc.camera = eye
    target, far = Vector((0.0, 2.0, 1.0)), 82
    eye.location = target + Vector((0, -math.cos(math.radians(45)), math.sin(math.radians(45)))) * far
    eye.rotation_euler = (target - eye.location).to_track_quat('-Z', 'Y').to_euler()

    sc.render.engine = 'CYCLES'
    prefs = bpy.context.preferences.addons['cycles'].preferences
    prefs.compute_device_type = 'METAL'
    prefs.get_devices()
    for d in prefs.devices:
        d.use = True
    sc.cycles.device = 'GPU'
    sc.cycles.samples = 64
    sc.cycles.use_denoising = True
    sc.cycles.transparent_max_bounces = 24
    sc.cycles.volume_bounces = 1
    sc.view_settings.view_transform = 'AgX'
    sc.view_settings.look = 'AgX - Medium High Contrast'
    sc.view_settings.exposure = look['exposure']
    sc.render.resolution_x, sc.render.resolution_y = 1600, 960
    sc.render.resolution_percentage = PERCENT
    sc.render.image_settings.file_format = 'PNG'
    sc.render.filepath = f'{OUT}/{name}.png'
    bpy.ops.render.render(write_still=True)
    print('RENDERED', name)


for n in LOOKS:
    scene(n)
