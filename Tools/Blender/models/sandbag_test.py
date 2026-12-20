"""Sandbag generator test: Blender -b --python Tools/Blender/models/sandbag_test.py -- OUTDIR"""
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(__file__), '..'))
import yf_kit as yk  # noqa: E402

out = sys.argv[sys.argv.index('--') + 1]
k = yk.Kit(seed=5)
h = k.sandbag_path([(-8, 0), (-2, 0), (-2, 5)], courses=5, out=-1, inner='bags', ring=6)      # straight + corner, both rows real
k.sandbag_path([(1, 0), (7, 0), (7, 5)], courses=4, out=-1, inner='bulge', ring=5)           # hybrid (the HQ ring recipe)
k.sandbag_arc((0, 9), 4.0, 200, 340, courses=4, out=-1, inner='bulge', ring=5)
k.sandbag_stack((-6, 7), (3, 3), yaw=15)
k.bag((4.5, 0, 6.5), 0, (0.9, 0.5, 0.28), 0)
k.bag((5.6, 0, 6.5), 20, (0.9, 0.5, 0.28), 1)
k.bag((4.5, 0, 7.5), 0, (0.9, 0.5, 0.28), 2)
k.bag((5.6, 0, 7.5), -15, (0.9, 0.5, 0.28), 3)
k.finalize()
print('TRIS', k.stats(), 'wall h', h)
k.export('SandbagTest', out)
yk.preview(os.path.join(out, 'sb'), target=(0, 0.5, 4), views=('rts', 'closeA', 'closeB'), dist=22.0, close=1.3, samples=32)
