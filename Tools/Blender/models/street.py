"""Street furniture that fills the pavements and squares of the city maps, and a few village pieces.
Run: blender -b --python Tools/Blender/models/street.py [-- Name ...]"""
import math
import os
import random
import sys

sys.path.append(os.path.dirname(__file__))
sys.path.append(os.path.join(os.path.dirname(__file__), '..'))
import lib  # noqa: E402
from lib import export  # noqa: E402
import props  # noqa: E402


def setup():
    p = props.setup(0.7)
    lib.PAINT.update({
        'stone': (0xb3a88f, 'noise', None), 'iron': (0x2f3130, 'noise', None), 'water': (0x3f6670, 'noise', None),
        'awning': (0x9a3528, 'noise', None), 'canvas': (0xd6caa8, 'noise', None), 'green': (0x3f6650, 'noise', None),
        'car': (0x39475a, 'noise', None), 'car2': (0x5e2a24, 'noise', None), 'poster': (0xc9a24a, 'camo', ((0x9a3528, 0x35607a, 0xe0dccd), 3.0, False)),
        'fruit': (0xb8762c, 'camo', ((0x8c3b25, 0x7d8a32, 0xc9a43c), 9.0, False)),
    })
    return p


def stall(name, cloth):
    p = setup()
    r = random.Random(len(name) + len(cloth))
    for x in (-1.3, 1.3):
        for z in (-0.8, 0.8):
            p.box('timber', (0.12, 2.3 if z < 0 else 1.9, 0.12), (x, 0, z), bevel=0.0)
    p.box('wood', (2.8, 0.14, 1.6), (0, 0.9, 0), bevel=0.02)
    p.box('timber', (2.7, 0.8, 0.1), (0, 0.1, 0.72), bevel=0.0)
    for i in range(7):  # striped canopy
        x = -1.5 + 0.428 * i + 0.214
        with p.rot((x, 2.15, 0), pitch=12):
            p.box(cloth if i % 2 == 0 else 'canvas', (0.428, 0.08, 2.3), (x, 2.15, 0.1), bevel=0.0)
    for i in range(6):
        p.box('wood', (0.4, 0.2, 0.55), (-1.1 + i * 0.44, 1.04, r.uniform(-0.3, 0.3)), bevel=0.03)
        p.box('fruit', (0.34, 0.12, 0.48), (-1.1 + i * 0.44, 1.22, 0), bevel=0.05)
    for x in (-1.9, 1.85):
        p.box('wood', (0.6, 0.55, 0.6), (x, 0, 0.4), bevel=0.04)
    export([p], name, 'Props', texture=1024)


def fountain(name):
    p = setup()
    p.cyl('stone', 2.7, 0.3, (0, 0.15, 0), seg=20, bevel=0.05)
    for k in range(16):  # the rim of the basin
        a = k * math.tau / 16
        with p.rot((math.sin(a) * 2.45, 0, math.cos(a) * 2.45), yaw=math.degrees(a)):
            p.box('stone', (1.0, 0.6, 0.38), (math.sin(a) * 2.45, 0.28, math.cos(a) * 2.45), bevel=0.06)
    p.cyl('water', 2.3, 0.1, (0, 0.55, 0), seg=20)
    p.cyl('stone', 0.32, 1.9, (0, 1.4, 0), seg=10)
    p.cyl('stone', 1.15, 0.28, (0, 2.3, 0), seg=14, bevel=0.08)
    p.cyl('water', 1.0, 0.06, (0, 2.47, 0), seg=14)
    p.cyl('copper', 0.14, 0.9, (0, 2.9, 0), seg=8)
    p.box('copper', (0.4, 0.4, 0.4), (0, 3.2, 0), bevel=0.14)
    export([p], name, 'Props', texture=1024)


def column(name):
    """A Berlin advertising column."""
    p = setup()
    p.cyl('green', 0.85, 0.5, (0, 0.25, 0), seg=14, bevel=0.04)
    p.cyl('poster', 0.72, 2.6, (0, 1.8, 0), seg=14)
    p.cyl('green', 0.95, 0.2, (0, 3.2, 0), seg=14, bevel=0.04)
    p.cyl('green', 0.62, 0.35, (0, 3.47, 0), seg=14, bevel=0.14)
    p.cyl('green', 0.08, 0.5, (0, 3.9, 0), seg=6)
    export([p], name, 'Props', texture=512)


def bench(name):
    p = setup()
    for x in (-0.95, 0.95):
        p.box('iron', (0.1, 0.55, 0.6), (x, 0, 0), bevel=0.02)
        p.box('iron', (0.09, 0.65, 0.09), (x, 0.5, -0.3), bevel=0.0)
    for k in range(3):
        p.box('wood', (2.2, 0.07, 0.17), (0, 0.55, -0.2 + k * 0.2), bevel=0.01)
        p.box('wood', (2.2, 0.15, 0.06), (0, 0.72 + k * 0.18, -0.34), bevel=0.01)
    export([p], name, 'Props', texture=256)


def car(name, paint):
    """A 1930s civilian saloon."""
    p = setup()
    p.prism(paint, [(-2.1, 0.45), (-2.15, 0.95), (-1.5, 1.2), (0.7, 1.22), (1.0, 1.15), (2.05, 1.0), (2.2, 0.55), (1.9, 0.4)], 1.7, bevel=0.14)
    p.prism(paint, [(-1.45, 1.15), (-1.15, 1.95), (-0.9, 2.08), (0.35, 2.06), (0.8, 1.2)], 1.55, bevel=0.14)
    p.prism('glass', [(-1.2, 1.3), (-1.0, 1.85), (-0.3, 1.85), (-0.3, 1.3)], 1.59, bevel=0.0)
    p.prism('glass', [(-0.15, 1.3), (-0.15, 1.85), (0.3, 1.85), (0.62, 1.3)], 1.59, bevel=0.0)
    p.box('iron', (0.9, 0.55, 0.12), (0, 0.55, 2.2), bevel=0.04)
    for x in (-0.88, 0.88):
        for z in (-1.4, 1.4):
            p.cyl('dark', 0.45, 0.3, (x, 0.45, z), axis='x', seg=14, bevel=0.04)
            p.cyl('steel', 0.18, 0.33, (x, 0.45, z), axis='x', seg=8)
            p.prism(paint, [(z - 0.65, 0.55), (z - 0.45, 0.98), (z + 0.45, 0.98), (z + 0.65, 0.55)], 0.42, x * 0.99, bevel=0.05)
        p.box('white', (0.22, 0.22, 0.14), (x * 0.72, 0.9, 2.12), bevel=0.05)
    export([p], name, 'Props', texture=1024)


def cart(name):
    p = setup()
    p.box('wood', (1.7, 0.14, 2.6), (0, 0.85, 0), bevel=0.02)
    for x in (-0.82, 0.82):
        for k in range(2):
            p.box('timber', (0.1, 0.16, 2.6), (x, 1.05 + k * 0.24, 0), bevel=0.01)
        p.cyl('timber', 0.62, 0.14, (x * 1.2, 0.62, -0.4), axis='x', seg=14)
        p.cyl('iron', 0.14, 0.2, (x * 1.22, 0.62, -0.4), axis='x', seg=8)
        p.tube('timber', [(x * 0.6, 0.92, 1.3), (x * 0.45, 0.45, 2.9)], 0.07, seg=5)
    r = random.Random(4)
    for i in range(7):
        p.box(r.choice(('sand', 'canvas', 'wood')), (r.uniform(0.4, 0.8), r.uniform(0.3, 0.6), r.uniform(0.4, 0.8)),
              (r.uniform(-0.45, 0.45), 0.98, r.uniform(-0.9, 0.9)), bevel=0.12)
    export([p], name, 'Props', texture=512)


def wall(name):
    """A garden wall with capped piers and an iron railing."""
    p = setup()
    p.box('brick', (6.0, 0.9, 0.36), (0, 0, 0), bevel=0.02)
    p.box('stone', (6.0, 0.12, 0.48), (0, 0.9, 0), bevel=0.02)
    for x in (-3.0, 0.0, 3.0):
        p.box('brick', (0.55, 1.55, 0.55), (x, 0, 0), bevel=0.03)
        p.box('stone', (0.72, 0.16, 0.72), (x, 1.55, 0), bevel=0.04)
    for i in range(28):
        x = -2.7 + i * 0.2
        if abs(x) > 0.35:
            p.box('iron', (0.05, 0.55, 0.05), (x, 1.02, 0), bevel=0.0)
    for x in (-1.5, 1.5):
        p.box('iron', (2.45, 0.06, 0.07), (x, 1.45, 0), bevel=0.0)
    export([p], name, 'Props', texture=512)


BUILD = {
    'StallRed': lambda: stall('StallRed', 'awning'), 'StallGreen': lambda: stall('StallGreen', 'green'),
    'Fountain': lambda: fountain('Fountain'), 'AdColumn': lambda: column('AdColumn'), 'Bench': lambda: bench('Bench'),
    'CarBlue': lambda: car('CarBlue', 'car'), 'CarRed': lambda: car('CarRed', 'car2'), 'Cart': lambda: cart('Cart'),
    'GardenWall': lambda: wall('GardenWall'),
}

if __name__ == '__main__':
    for n in (sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else list(BUILD)):
        BUILD[n]()
