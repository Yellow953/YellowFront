"""WW2 infantry: Soviet rifleman (Mosin-Nagant, SSh-40 helmet, greatcoat roll) and German grenadier (Kar 98k, Stahlhelm,
Y-straps, bread bag, stick grenades). Built 2.7 units tall (their rig) and exported at 0.65 = 1.75 m.
Legs are separate parts (legL / legR) pivoting at the hip so Unity can swing them.
Run: blender -b --python Tools/Blender/models/infantry.py [-- soviet|german]"""
import math
import os
import sys

import bmesh
from mathutils import Matrix

sys.path.append(os.path.join(os.path.dirname(__file__), '..'))
import lib  # noqa: E402
from lib import Part, export, pt, reset  # noqa: E402

COLOURS = {
    'soviet': dict(cloth=0x6d6a3d, cloth2=0x5c5a33, helmet=0x4c5638, boot=0x231c15, kit=0x6b6444, canvas=0x8b8460, strap=0x3a2f20),
    'german': dict(cloth=0x626a58, cloth2=0x545b4c, helmet=0x4b504d, boot=0x1e1a17, kit=0x4f4a3a, canvas=0x8a8467, strap=0x2d2a25),
}


def paint(c):
    k = COLOURS[c]
    lib.PAINT.update({
        'camo': (k['cloth'], 'noise', None), 'cloth2': (k['cloth2'], 'noise', None), 'helmet': (k['helmet'], 'noise', None),
        'boot': (k['boot'], 'noise', None), 'vest': (k['kit'], 'noise', None), 'canvas': (k['canvas'], 'noise', None),
        'strap': (k['strap'], 'noise', None), 'skin': (0xc4906c, 'noise', None), 'gun': (0x2f3135, 'noise', None),
        'steel': (0x5d6064, 'noise', None), 'furniture': (0x6b4423, 'noise', None), 'glove': (0x3b362c, 'noise', None),
        'visor': (0x22303a, 'noise', None), 'wood': (0x8a5a30, 'noise', None),
    })


def limb(p, mat, a, b, r0, r1, seg=9):
    va, vb = pt(*a), pt(*b)
    d = vb - va
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=r0, radius2=r1, depth=d.length)
    m = Matrix.Translation((va + vb) / 2) @ d.to_track_quat('Z', 'Y').to_matrix().to_4x4()
    bmesh.ops.transform(bm, matrix=m, verts=bm.verts)
    p._add(bm, mat)


def ball(p, mat, at, r, sx=1.0, sy=1.0, sz=1.0, cut=None):
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=2, radius=r)
    for v in bm.verts:
        v.co.x *= sx
        v.co.y *= sz
        v.co.z *= sy
        v.co += pt(*at)
        if cut is not None and v.co.z < cut:
            v.co.z = cut
    p._add(bm, mat)


def oct_(w, d, z=0.0):
    x, y, k = w / 2, d / 2, 0.32
    return [(-x, z - y * (1 - k)), (-x * (1 - k), z - y), (x * (1 - k), z - y), (x, z - y * (1 - k)),
            (x, z + y * (1 - k)), (x * (1 - k), z + y), (-x * (1 - k), z + y), (-x, z + y * (1 - k))]


def leg(s):
    p = Part('legL' if s < 0 else 'legR', origin=(s * 0.19, 1.3, 0))
    x = s * 0.2
    limb(p, 'camo', (s * 0.18, 1.34, 0), (x, 0.76, 0.03), 0.185, 0.135)
    ball(p, 'camo', (x, 0.76, 0.03), 0.135)
    limb(p, 'camo', (x, 0.76, 0.03), (x * 1.04, 0.34, -0.02), 0.14, 0.105)
    p.cyl('boot', 0.125, 0.22, (x * 1.04, 0.3, -0.02), seg=10)  # boot shaft
    p.box('boot', (0.25, 0.17, 0.46), (x * 1.04, 0.0, 0.08), bevel=0.06)
    p.box('gun', (0.26, 0.04, 0.47), (x * 1.04, 0.0, 0.08), bevel=0.0)  # sole
    return p


def arm(p, shoulder, elbow, hand):
    ball(p, 'camo', shoulder, 0.155)
    limb(p, 'camo', shoulder, elbow, 0.13, 0.105)
    ball(p, 'camo', elbow, 0.105)
    limb(p, 'camo', elbow, hand, 0.105, 0.075)
    ball(p, 'skin', hand, 0.085)


def torso(p, c):
    p.loft('camo', oct_(0.46, 0.34), 1.2, oct_(0.46, 0.32), 1.46, bevel=0.03)
    p.loft('strap', oct_(0.5, 0.37), 1.4, oct_(0.5, 0.37), 1.5, bevel=0.0)  # belt
    p.box('steel', (0.1, 0.1, 0.03), (0, 1.4, 0.19), bevel=0.0)  # buckle
    p.loft('camo', oct_(0.46, 0.32), 1.46, oct_(0.66, 0.38), 1.95, bevel=0.03)
    p.loft('camo', oct_(0.66, 0.38), 1.95, oct_(0.46, 0.28), 2.12, bevel=0.03)
    p.box('cloth2', (0.14, 0.04, 0.26), (0.18, 1.82, 0.19), bevel=0.0)  # breast pocket
    p.box('cloth2', (0.14, 0.04, 0.26), (-0.18, 1.82, 0.19), bevel=0.0)
    for s in (-1, 1):
        p.box('strap', (0.1, 0.12, 0.34), (s * 0.2, 1.98, 0.0), bevel=0.02)  # shoulder strap
    p.cyl('skin', 0.1, 0.16, (0, 2.16, 0.01), seg=9)
    ball(p, 'skin', (0, 2.34, 0.02), 0.185, sx=0.92, sy=1.05)
    p.box('skin', (0.05, 0.08, 0.06), (0, 2.28, 0.19), bevel=0.02)


def soviet_kit(p):
    # SSh-40 helmet: smooth dome, short brim
    ball(p, 'helmet', (0, 2.42, 0.0), 0.235, 1.02, 0.92, 1.08, cut=2.37)
    p.cyl('helmet', 0.245, 0.04, (0, 2.385, 0.0), seg=14)
    p.box('steel', (0.04, 0.04, 0.05), (0, 2.52, 0.0), bevel=0.0)
    for s in (-1, 1):
        p.tube('strap', [(s * 0.2, 2.38, 0.02), (s * 0.12, 2.2, 0.1)], 0.012)
    # rolled greatcoat over the shoulder (skatka), ammo pouches, canteen, sack
    p.tube('cloth2', [(-0.3, 2.04, 0.12), (-0.22, 1.7, 0.24), (0.1, 1.5, 0.26), (0.3, 1.36, 0.12), (0.32, 1.28, -0.1)], 0.085, seg=8)
    for k in (-1, 1):
        p.box('vest', (0.15, 0.2, 0.1), (k * 0.17, 1.46, 0.26), bevel=0.02)
        p.box('strap', (0.12, 0.03, 0.07), (k * 0.17, 1.64, 0.27), bevel=0.0)
    p.cyl('canvas', 0.09, 0.26, (0.32, 1.22, -0.16), seg=10)  # canteen
    p.box('vest', (0.4, 0.5, 0.24), (0, 1.55, -0.33), bevel=0.07)  # sidor (rucksack)
    p.box('strap', (0.4, 0.04, 0.26), (0, 1.9, -0.33), bevel=0.0)
    p.cyl('canvas', 0.085, 0.42, (0, 1.58, -0.52), axis='x', seg=9)  # mess tin
    p.box('vest', (0.1, 0.2, 0.18), (-0.32, 1.45, -0.05), bevel=0.02)  # bayonet scabbard pouch
    p.cyl('furniture', 0.0, 0.0, (0, 0, 0), seg=3) if False else None


def german_kit(p):
    # Stahlhelm M35: deeper dome, flared rim over the neck and ears
    ball(p, 'helmet', (0, 2.42, 0.0), 0.245, 1.05, 0.92, 1.12, cut=2.35)
    p.cyl('helmet', 0.27, 0.05, (0, 2.36, 0.0), seg=14)
    p.box('helmet', (0.34, 0.12, 0.1), (0, 2.28, -0.23), bevel=0.03)  # neck guard
    for s in (-1, 1):
        p.box('helmet', (0.06, 0.14, 0.26), (s * 0.235, 2.28, -0.03), bevel=0.03)
        p.tube('strap', [(s * 0.2, 2.36, 0.02), (s * 0.12, 2.2, 0.1)], 0.012)
    # Y-straps and six ammunition pouches
    for s in (-1, 1):
        p.tube('strap', [(s * 0.2, 2.04, 0.19), (s * 0.12, 1.7, 0.21), (s * 0.04, 1.5, 0.2)], 0.03, seg=5)
        p.tube('strap', [(s * 0.2, 2.04, -0.19), (s * 0.12, 1.7, -0.21), (s * 0.1, 1.5, -0.2)], 0.03, seg=5)
    for k in (-1, 0, 1):
        p.box('strap', (0.12, 0.19, 0.08), (k * 0.14 - 0.08 * (1 if k else 0), 1.46, 0.27), bevel=0.02)
        p.box('strap', (0.12, 0.19, 0.08), (k * 0.14 + 0.08 * (1 if k else 0), 1.46, 0.27), bevel=0.02) if k else None
    # bread bag, canteen, gas-mask canister, entrenching spade, stick grenades in the belt
    p.box('canvas', (0.12, 0.26, 0.3), (-0.32, 1.28, -0.12), bevel=0.04)
    p.cyl('vest', 0.09, 0.22, (0.33, 1.2, -0.12), seg=10)
    p.cyl('steel', 0.1, 0.58, (0.0, 1.45, -0.27), axis='y', seg=10)  # gas mask canister
    p.cyl('steel', 0.103, 0.04, (0.0, 1.78, -0.27), axis='y', seg=10)
    p.box('canvas', (0.36, 0.36, 0.2), (0, 1.58, -0.43), bevel=0.06)  # A-frame / rolled tent shelter
    p.cyl('vest', 0.085, 0.4, (0, 1.96, -0.43), axis='x', seg=9)
    p.box('steel', (0.12, 0.3, 0.025), (0.26, 1.0, -0.2), bevel=0.0)  # spade
    for s in (-1, 1):
        p.cyl('wood', 0.025, 0.28, (s * 0.12, 1.55, 0.3), seg=6)       # M24 handle
        p.cyl('steel', 0.055, 0.1, (s * 0.12, 1.72, 0.3), seg=8)       # M24 head
    p.cyl('steel', 0.0, 0.0, (0, 0, 0), seg=3) if False else None


def rifle(p, c):
    """Held ready across the chest, muzzle forward-left."""
    x, y = 0.13, 1.7
    long_ = 2.05 if c == 'soviet' else 1.72  # Mosin-Nagant is long, Kar 98k shorter
    with p.rot((x, y, 0.3), yaw=-12, pitch=-3):
        p.box('furniture', (0.085, 0.14, long_ * 0.62), (x, y - 0.07, 0.3 + long_ * 0.12), bevel=0.03)  # stock + forend
        p.box('furniture', (0.09, 0.2, 0.3), (x, y - 0.12, -0.12), bevel=0.05)  # butt
        p.box('steel', (0.06, 0.1, 0.4), (x, y + 0.03, 0.52), bevel=0.01)  # receiver
        p.cyl('gun', 0.026, long_ * 0.6, (x, y + 0.02, 0.5 + long_ * 0.3), axis='z', seg=8)  # barrel
        p.tube('steel', [(x + 0.04, y + 0.02, 0.45), (x + 0.1, y - 0.03, 0.45), (x + 0.1, y - 0.1, 0.5)], 0.015, seg=4)  # bolt handle
        p.cyl('steel', 0.03, 0.1, (x, y + 0.02, 0.5 + long_ * 0.6), axis='z', seg=8)  # muzzle
        if c == 'soviet':  # socket bayonet
            p.cyl('steel', 0.012, 0.5, (x, y + 0.02, 0.5 + long_ * 0.6 + 0.3), axis='z', seg=4)
        p.box('furniture', (0.07, 0.04, 0.8), (x, y + 0.05, 0.5 + long_ * 0.38), bevel=0.0)  # upper handguard
    return (x - 0.2, y + 0.0, 0.3 + long_ * 0.95)


def build(c):
    reset()
    paint(c)
    p = Part('body')
    torso(p, c)
    (soviet_kit if c == 'soviet' else german_kit)(p)
    muzzle = rifle(p, c)
    arm(p, (0.4, 2.0, 0.0), (0.5, 1.6, 0.02), (0.2, 1.6, 0.22))
    arm(p, (-0.4, 2.0, 0.0), (-0.38, 1.6, 0.34), (0.04, 1.65, 0.66))
    # team colour: an armband and a shoulder tab on each side, readable from above (and the pack panel)
    p.box('accent', (0.07, 0.14, 0.2), (0.545, 1.74, 0.0), bevel=0.0)  # right-arm band
    p.box('accent', (0.38, 0.05, 0.14), (0, 1.9 if c == 'soviet' else 2.05, -0.33 if c == 'soviet' else -0.43), bevel=0.0)
    for s in (-1, 1):
        p.box('accent', (0.1, 0.03, 0.16), (s * 0.2, 2.09, 0.0), bevel=0.0)
    lib.AO_DISTANCE = 0.22
    export([p, leg(-1), leg(1)], 'SovietRifleman' if c == 'soviet' else 'GermanGrenadier', 'Units',
           texture=1024, scale=0.65, muzzle=muzzle)


if __name__ == '__main__':
    which = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else ['soviet', 'german']
    for c in which:
        build(c)
