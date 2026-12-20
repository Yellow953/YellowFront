"""Preview staged prop FBXs: Blender -b --python Tools/Blender/models/prop_preview.py -- Name1 Name2 (reads Tools/Blender/staging/props, writes Screenshots/Buildings/Props)"""
import os, sys
import bpy
sys.path.insert(0, os.path.join(os.path.dirname(__file__), '..'))
import yf_kit as yk  # noqa: E402
ROOT = os.path.normpath(os.path.join(os.path.dirname(__file__), '..', '..', '..'))
out = os.path.join(ROOT, 'Screenshots', 'Buildings', 'Props')
os.makedirs(out, exist_ok=True)
for name in sys.argv[sys.argv.index('--') + 1:]:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=os.path.join(ROOT, 'Tools', 'Blender', 'staging', 'props', name + '.fbx'))
    tris = sum(len(o.data.polygons) for o in bpy.context.scene.objects if o.type == 'MESH')
    print('PROP', name, 'polys', tris)
    yk.preview(os.path.join(out, name), target=(0, 0.4, 0), views=('closeA', 'closeB'), dist=10, close=0.45, samples=32, size=(1000, 560))
