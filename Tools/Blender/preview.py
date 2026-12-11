"""Renders an exported FBX to a PNG, framed to fit.
blender -b -P Tools/Blender/preview.py -- Assets/_Project/Models/Units/SovietT34.fbx out.png [view]
view: front (default, front-right above), top (RTS camera angle), side."""
import math
import os
import sys

import bpy
from mathutils import Vector

sys.path.append(os.path.dirname(__file__))
from lib import use_gpu  # noqa: E402

args = sys.argv[sys.argv.index('--') + 1:]
fbx, out = args[0], args[1]
view = args[2] if len(args) > 2 else 'front'
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=fbx)
scene = bpy.context.scene
for o in list(scene.objects):  # YF_HIDE="bodyAim,bodyB" leaves alternative poses out of the picture
    if o.name in os.environ.get('YF_HIDE', '').split(','):
        bpy.data.objects.remove(o)
corners = [o.matrix_world @ Vector(c) for o in scene.objects if o.type == 'MESH' for c in o.bound_box]
lo = Vector([min(c[i] for c in corners) for i in range(3)])
hi = Vector([max(c[i] for c in corners) for i in range(3)])
mid = (lo + hi) / 2
size = (hi - lo)
print('SIZE', [round(v, 2) for v in size], 'min', [round(v, 2) for v in lo])

world = bpy.data.worlds.new('w')
scene.world = world
world.use_nodes = True
bg = world.node_tree.nodes['Background']
bg.inputs[0].default_value = (0.55, 0.62, 0.75, 1)
bg.inputs[1].default_value = 0.9
bpy.ops.mesh.primitive_plane_add(size=400, location=(0, 0, lo.z))
ground = bpy.data.materials.new('ground')
ground.use_nodes = True
ground.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (0.16, 0.2, 0.08, 1)
bpy.context.object.data.materials.append(ground)
sun = bpy.data.lights.new('sun', 'SUN')
sun.energy = 4.5
lamp = bpy.data.objects.new('sun', sun)
lamp.rotation_euler = (math.radians(50), 0, math.radians(35))
scene.collection.objects.link(lamp)

cam = bpy.data.cameras.new('cam')
cam.lens = 60
eye = bpy.data.objects.new('cam', cam)
scene.collection.objects.link(eye)
scene.camera = eye
# the FBX import turns Unity +Z (forward) into Blender -Y after the axis conversion: front is -Y here
direction = {'front': Vector((0.7, -0.8, 0.5)), 'top': Vector((0.0, -0.55, 0.85)), 'side': Vector((1.0, -0.05, 0.25))}[view].normalized()
radius = max((c - mid).length for c in corners)
eye.location = mid + direction * radius * 3.9
eye.rotation_euler = (mid - eye.location).to_track_quat('-Z', 'Y').to_euler()
scene.render.engine = 'CYCLES'
use_gpu(scene)
scene.cycles.samples = 24
scene.cycles.use_denoising = True
scene.render.resolution_x, scene.render.resolution_y = 1000, 700
scene.render.filepath = out
bpy.ops.render.render(write_still=True)
