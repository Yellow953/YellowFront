"""Shared helpers for the second wave of vehicles, guns and aircraft: paint per nation, road wheels, gun crews."""
import math
import os
import sys

from mathutils import Matrix

sys.path.append(os.path.join(os.path.dirname(__file__), '..'))
sys.path.append(os.path.dirname(__file__))
import lib  # noqa: E402
from lib import Part, pt, reset  # noqa: E402
import infantry  # noqa: E402

GREEN = 0x4d5a33   # Soviet 4BO, as on the T-34


def start(c, mud=1.2, ao=0.5):
    """A fresh scene with the nation's vehicle paint."""
    reset()
    lib.AO_DISTANCE = ao
    lib.MUD = mud
    infantry.paint(c)   # crew uniforms
    paint = (0xa38f5c, 'camo', ((0x5a6136, 0x75492f, 0xa38f5c), 0.85, False)) if c == 'german' else (GREEN, 'noise', None)
    lib.PAINT.update({
        'paint': paint, 'dark': (0x1c1c1a, 'noise', None), 'metal': (0x53504a, 'noise', None), 'tyre': (0x1b1a19, 'noise', None),
        'glass': (0x2a3a40, 'noise', None), 'rust': (0x6a3f26, 'noise', None), 'lamp': (0xb0b09a, 'noise', None),
        'cable': (0x3a3731, 'noise', None), 'timber': (0x6a4b2a, 'slats', (0.12, 0.12)), 'brass': (0x8d7a44, 'noise', None),
        'warhead': (0x3d4329, 'noise', None),
    })


def mirror(pts):
    return pts + [(-x, z) for x, z in reversed(pts)]


def road_wheel(p, s, x, z, y, r, w=0.2, holes=6):
    """A large dished road wheel (Christie / KV style) on side s at distance x from the middle."""
    cx = s * x
    prof = [(-w / 2, r - 0.07), (-w / 2, r - 0.01), (-w / 2 + 0.02, r), (w / 2 - 0.02, r), (w / 2, r - 0.01), (w / 2, r - 0.07)]
    for off in (-0.09, 0.09):
        p.lathe('tyre', prof, (cx + off, y, z), seg=18)
    p.cyl('paint', r - 0.06, 0.06, (cx, y, z), axis='x', seg=18)
    p.cyl('metal', r * 0.3, 0.2, (cx + s * 0.02, y, z), axis='x', seg=10)
    for k in range(holes):
        a = k * math.tau / holes
        p.cyl('dark', r * 0.11, 0.07, (cx + s * 0.02, y + r * 0.58 * math.cos(a), z + r * 0.58 * math.sin(a)), axis='x', seg=8)


def wheel(p, s, x, z, r, w=0.3):
    """Road wheel with tread blocks and a painted hub, for cars, trucks and gun carriages."""
    cx = s * x
    p.lathe('tyre', [(-w / 2, r * 0.6), (-w / 2, r * 0.86), (-w * 0.36, r * 0.95), (w * 0.36, r * 0.95), (w / 2, r * 0.86), (w / 2, r * 0.6)], (cx, r, z), seg=18)
    for k in range(16):
        a = k * math.tau / 16
        with p.rot((cx, r, z), pitch=math.degrees(a)):
            p.box('tyre', (w * 0.9, r * 0.09, r * 0.2), (cx, r + r * 0.9, z), bevel=0.0)
    p.cyl('paint', r * 0.6, w * 0.7, (cx, r, z), axis='x', seg=14)
    p.cyl('metal', r * 0.22, w * 0.9, (cx + s * 0.02, r, z), axis='x', seg=8)
    for k in range(5):
        a = k * math.tau / 5
        p.cyl('dark', r * 0.08, w * 0.74, (cx, r + r * 0.4 * math.cos(a), z + r * 0.4 * math.sin(a)), axis='x', seg=6)


CREW_SCALE = 0.92   # vehicles are drawn at 1.25x and infantry at 2x: crewmen are built large so they match the soldiers


def crew(p, c, x, z, yaw=0.0, crouch=0.0):
    """A static crewman standing (or crouching 0..1) at (x, z), facing yaw degrees. Built into part p."""
    t = Part('crew')
    infantry.torso(t, c)
    (infantry.soviet_kit if c == 'soviet' else infantry.german_kit)(t)
    infantry.head(t, c, tilt=0.6)
    infantry.arm(t, (0.34, 1.98, -0.01), (0.46, 1.6, 0.2), (0.16, 1.55, 0.55))
    infantry.arm(t, (-0.34, 1.98, -0.01), (-0.46, 1.6, 0.2), (-0.16, 1.55, 0.55))
    infantry.limb(t, 'accent', [((0.37, 1.87, 0.02), 0.128), ((0.41, 1.77, 0.08), 0.12)])
    infantry.limb(t, 'accent', [((-0.37, 1.87, 0.02), 0.128), ((-0.41, 1.77, 0.08), 0.12)])
    drop = 0.55 * crouch
    for ob in t.pieces:
        ob.data.transform(Matrix.Translation((0, 0, -drop)))
    for s in (-1, 1):
        hip = (s * 0.135, 1.27 - drop, 0.0)
        knee = (s * 0.17, 0.72 - drop * 0.45, 0.025 + 0.45 * crouch * (1 if s < 0 else 0.2))
        ankle = (s * 0.19, 0.14, -0.01 - 0.3 * crouch * (1 if s > 0 else 0))
        infantry.limb(t, 'trousers', [(hip, 0.15), (knee, 0.11)], seg=10)
        infantry.limb(t, 'boot', [(knee, 0.11), (ankle, 0.085), ((ankle[0], 0.05, ankle[2] + 0.16), 0.07)], seg=10)
    m = Matrix.Translation(pt(x, 0, z)) @ Matrix.Rotation(math.radians(yaw), 4, 'Z') @ Matrix.Scale(CREW_SCALE, 4)
    for ob in t.pieces:
        ob.data.transform(m)
        p.pieces.append(ob)
