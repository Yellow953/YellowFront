"""German tank: Newc42's CC0 Tiger (../source/newc42), rearranged into the game's nodes and painted like our own
vehicles. Writes over Units/GermanPanzerIV (the prefab id stays, so maps and scenes keep working)."""
import os
import sys

import bpy
from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.append(os.path.join(HERE, '..'))
import lib  # noqa: E402

SRC = os.path.join(HERE, '..', 'source', 'newc42')
SCALE = 0.95  # 8.5 m with the gun -> a little longer than the T-34

lib.reset()
lib.AO_DISTANCE = 0.5
lib.MUD = 1.35
bpy.ops.import_scene.fbx(filepath=os.path.join(SRC, 'tiger.fbx'))
bpy.context.view_layer.update()

meshes = [o for o in bpy.data.objects if o.type == 'MESH']
root_turret = next(o for o in meshes if o.name == 'Turret')
pivot = root_turret.matrix_world.translation.copy()
pivot.x = 0.0


def under_turret(o):
    while o:
        if o == root_turret:
            return True
        o = o.parent
    return False


groups = {'body': [o for o in meshes if not under_turret(o)], 'turret': [o for o in meshes if under_turret(o)]}

# one painted material for each colour of the source's palette texture; its main colour becomes German camouflage
atlas = bpy.data.images.load(os.path.join(SRC, 'colorAtlas.png'))
width, height = atlas.size
pixels = list(atlas.pixels)


def colour_of(mesh, poly):
    uvs = [mesh.uv_layers.active.data[i].uv for i in poly.loop_indices]
    u, v = sum(c.x for c in uvs) / len(uvs), sum(c.y for c in uvs) / len(uvs)
    i = (int(v % 1.0 * height) * width + int(u % 1.0 * width)) * 4
    return tuple(int(round(c * 255)) for c in pixels[i:i + 3])


faces, area = {}, {}
for o in meshes:
    o.data = o.data.copy()
    faces[o] = [colour_of(o.data, p) for p in o.data.polygons]
    for p, c in zip(o.data.polygons, faces[o]):
        area[c] = area.get(c, 0.0) + p.area
main = max(area, key=area.get)


def material_for(c):
    if c == main:
        lib.PAINT['paint'] = (0xa38f5c, 'camo', ((0x5a6136, 0x75492f, 0xa38f5c), 0.85, False))
        return lib.material('paint')
    name = 'c%02x%02x%02x' % c
    lib.PAINT[name] = (c[0] << 16 | c[1] << 8 | c[2], 'noise', None)
    return lib.material(name)


# bake every part's world transform into its mesh, then drop the old hierarchy
for o in meshes:
    world = o.matrix_world.copy()
    o.data.transform(Matrix.Scale(SCALE, 4) @ world)
    if world.determinant() < 0:
        o.data.flip_normals()
for o in meshes:
    o.parent = None
    o.matrix_world = Matrix.Identity(4)
    used = sorted(set(faces[o]))
    o.data.materials.clear()
    for c in used:
        o.data.materials.append(material_for(c))
    for p, c in zip(o.data.polygons, faces[o]):
        p.material_index = used.index(c)
for o in list(bpy.data.objects):
    if o.type != 'MESH':
        bpy.data.objects.remove(o)

pivot *= SCALE


def join(name, parts):
    bpy.ops.object.select_all(action='DESELECT')
    for o in parts:
        o.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.join()
    o = bpy.context.view_layer.objects.active
    for other in bpy.data.objects:  # free the name before taking it
        if other != o and other.name == name:
            other.name = name + '_old'
    o.name = name
    o.data.name = name
    return o


class Ready:
    """A finished object dressed as a lib.Part, so lib.export can paint and write it."""

    def __init__(self, obj, bake_offset):
        self.obj, self.name, self.parent, self.bake_offset = obj, obj.name, None, bake_offset

    def build(self):
        return self.obj


body = join('body', groups['body'])
turret = join('turret', groups['turret'])
turret.data.transform(Matrix.Translation(-pivot))
turret.location = pivot

# shots leave from the tip of the gun: the front is -Y
verts = [turret.matrix_basis @ v.co for v in turret.data.vertices]
front = min(v.y for v in verts)
tip = [v for v in verts if v.y < front + 0.05]
muzzle = sum(tip, Vector()) / len(tip)

lib.export([Ready(body, 0), Ready(turret, 0)], 'GermanPanzerIV', 'Units', texture=1536,
           muzzle=(muzzle.x, muzzle.z, -muzzle.y))
