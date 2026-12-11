"""WW2 infantry. Soviet: SSh-40 helmet, khaki gymnastyorka, greatcoat roll, Mosin-Nagant / PPSh-41.
German: M35 Stahlhelm, field grey, Y-straps, jackboots, Kar 98k / MP 40. Built 2.7 units tall and exported at 0.65 = 1.75 m.

One FBX per side holds everything the game switches between:
  body / bodyAim     rifleman, weapon carried / shouldered
  bodyB / bodyBAim   submachine gunner, same two stances
  legL / legR        thighs (pivot at the hip), each with a shin kneeL / kneeR (pivot at the knee)
Run: blender -b --python Tools/Blender/models/infantry.py [-- soviet|german]"""
import math
import os
import sys

import bmesh
from mathutils import Vector

sys.path.append(os.path.join(os.path.dirname(__file__), '..'))
import lib  # noqa: E402
from lib import Part, export, pt, reset  # noqa: E402

COLOURS = {
    'soviet': dict(cloth=0x8a7c4a, cloth2=0x756a40, trousers=0x75693f, helmet=0x4f5c34, boot=0x33261a, kit=0x5e5334,
                   canvas=0x9a8c60, strap=0x4a3722),
    'german': dict(cloth=0x68705f, cloth2=0x565e50, trousers=0x5f6358, helmet=0x454b48, boot=0x191715, kit=0x453f30,
                   canvas=0x8d8664, strap=0x231f1a),
}


def paint(c):
    k = COLOURS[c]
    names = dict(camo='cloth', cloth2='cloth2', trousers='trousers', helmet='helmet', boot='boot', vest='kit', canvas='canvas', strap='strap')
    lib.PAINT.update({m: (k[v], 'noise', None) for m, v in names.items()})
    lib.PAINT.update({m: (v, 'noise', None) for m, v in dict(
        skin=0xc08a66, hair=0x4a3524, gun=0x2c2e31, steel=0x64676b, furniture=0x70431f, wood=0x8a5a30).items()})


V = Vector


def _finish(p, bm, mat, smooth=True, bevel=0.0):
    p._add(bm, mat, bevel)
    if smooth:
        for f in p.pieces[-1].data.polygons:
            f.use_smooth = len(f.vertices) <= 4  # end caps stay flat


def sweep(p, mat, rings, seg=10, smooth=True):
    """A soft form through rings [(centre, half width, half depth), ...] set square to the path: torso, limbs, rolls."""
    pts = [V(r[0]) for r in rings]
    bm = bmesh.new()
    loops = []
    for i, (c, rx, rz) in enumerate(rings):
        t = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
        ref = V((1, 0, 0)) if abs(t.x) < 0.9 else V((0, 0, 1))
        u = (ref - t * ref.dot(t)).normalized()
        w = u.cross(t).normalized()
        loops.append([bm.verts.new(pt(*(pts[i] + u * rx * math.cos(a) + w * rz * math.sin(a))))
                      for a in (k * math.tau / seg for k in range(seg))])
    for a, b in zip(loops, loops[1:]):
        for k in range(seg):
            j = (k + 1) % seg
            bm.faces.new((a[k], a[j], b[j], b[k]))
    bm.faces.new(loops[0])
    bm.faces.new(loops[-1])
    _finish(p, bm, mat, smooth)


def limb(p, mat, path, seg=9):
    """path = [(point, radius), ...]"""
    sweep(p, mat, [(c, r, r) for c, r in path], seg)


def blob(p, mat, at, rx, ry, rz, sub=2):
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=1.0)
    for v in bm.verts:
        v.co.x *= rx
        v.co.y *= rz
        v.co.z *= ry
        v.co += pt(*at)
    _finish(p, bm, mat)


def bar(p, mat, a, b, w, h, bevel=0.015, up=(0, 1, 0)):
    """A rectangular bar from a to b (any direction): gun parts, straps, handles."""
    a, b = V(a), V(b)
    t = (b - a).normalized()
    side = t.cross(V(up)).normalized()
    top = side.cross(t).normalized()
    bm = bmesh.new()
    ends = [[bm.verts.new(pt(*(c + side * sx * w / 2 + top * sy * h / 2))) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
            for c in (a, b)]
    bm.faces.new(ends[0])
    bm.faces.new(ends[1])
    for i in range(4):
        j = (i + 1) % 4
        bm.faces.new((ends[0][i], ends[0][j], ends[1][j], ends[1][i]))
    _finish(p, bm, mat, False, bevel)


def helmet(p, c, at):
    """A dome whose rim drops over the neck and ears (deeply on the German pattern)."""
    cx, cy, cz = at
    german = c == 'german'
    seg = 18
    profile = [(0.215, 0.0), (0.212, 0.075), (0.19, 0.14), (0.135, 0.19), (0.065, 0.215), (0.0, 0.224)]  # (radius, height)
    bm = bmesh.new()
    loops = []
    for ring, (r, h) in enumerate([(0.262 if german else 0.235, -0.045 if german else -0.02)] + profile):
        loop = []
        for k in range(seg):
            a = k * math.tau / seg  # 0 = front
            back = max(0.0, -math.cos(a))
            side = abs(math.sin(a))
            drop = (0.085 * back + 0.06 * side if german else 0.035 * back + 0.02 * side) * max(0.0, 1 - ring * 0.45)
            loop.append(bm.verts.new(pt(cx + r * math.sin(a), cy + h - drop, cz + r * 1.08 * math.cos(a))))
        loops.append(loop)
    for a, b in zip(loops, loops[1:]):
        for k in range(seg):
            j = (k + 1) % seg
            bm.faces.new((a[k], a[j], b[j], b[k]))
    bm.faces.new(loops[0])
    bmesh.ops.remove_doubles(bm, verts=loops[-1], dist=0.01)
    _finish(p, bm, 'helmet')


def head(p, c, tilt=0.0):
    x, y, z = tilt * 0.08, 2.36 - tilt * 0.03, 0.02 + tilt * 0.05
    limb(p, 'skin', [((0, 2.1, 0.0), 0.095), ((x * 0.5, 2.26, 0.015), 0.085)])
    blob(p, 'skin', (x, y, z), 0.14, 0.17, 0.155)
    blob(p, 'skin', (x, y - 0.085, z + 0.045), 0.095, 0.07, 0.095, sub=1)  # jaw
    blob(p, 'skin', (x, y - 0.015, z + 0.155), 0.028, 0.045, 0.03, sub=1)  # nose
    for s in (-1, 1):
        blob(p, 'hair', (x + s * 0.055, y + 0.025, z + 0.14), 0.027, 0.016, 0.014, sub=1)  # eyes in shadow
    blob(p, 'hair', (x, y + 0.01, z - 0.045), 0.142, 0.14, 0.13)
    helmet(p, c, (x, y + 0.055, z - 0.005))
    for s in (-1, 1):
        bar(p, 'strap', (x + s * 0.15, y + 0.03, z), (x + s * 0.05, y - 0.16, z + 0.07), 0.025, 0.012, 0.0)


def torso(p, c):
    sweep(p, 'camo', [((0, 1.05, 0), 0.272, 0.2), ((0, 1.22, 0), 0.245, 0.178), ((0, 1.44, 0), 0.215, 0.152),
                      ((0, 1.64, 0.01), 0.265, 0.185), ((0, 1.86, 0.01), 0.315, 0.2), ((0, 2.02, -0.01), 0.325, 0.175),
                      ((0, 2.1, -0.01), 0.21, 0.13), ((0, 2.14, 0), 0.1, 0.095)], seg=14)
    sweep(p, 'strap', [((0, 1.40, 0), 0.236, 0.172), ((0, 1.49, 0), 0.232, 0.17)], seg=14, smooth=False)  # belt
    p.box('steel', (0.095, 0.085, 0.03), (0, 1.402, 0.172), bevel=0.01)
    for s in (-1, 1):
        p.box('cloth2', (0.13, 0.13, 0.035), (s * 0.14, 1.72, 0.18), bevel=0.01)   # breast pockets and flaps
        p.box('cloth2', (0.145, 0.045, 0.05), (s * 0.14, 1.85, 0.178), bevel=0.01)
        p.box('cloth2', (0.15, 0.13, 0.04), (s * 0.15, 1.17, 0.18), bevel=0.01)    # skirt pockets
        bar(p, 'cloth2', (s * 0.06, 2.13, 0.09), (s * 0.015, 1.98, 0.18), 0.07, 0.025)  # collar
    for k in range(4):
        blob(p, 'steel', (0, 1.58 + k * 0.12, 0.17 + k * 0.012), 0.016, 0.016, 0.012, sub=1)


def soviet_kit(p):
    # skatka: the greatcoat rolled and worn from the left shoulder to the right hip
    roll = [(-0.28, 2.1, 0.0), (-0.2, 1.92, 0.21), (0.03, 1.65, 0.235), (0.25, 1.42, 0.17), (0.32, 1.32, 0.0),
            (0.22, 1.42, -0.18), (-0.02, 1.66, -0.24), (-0.22, 1.94, -0.19), (-0.28, 2.1, 0.0)]
    limb(p, 'cloth2', [(c, 0.072) for c in roll], seg=8)
    for s in (-1, 1):
        p.box('vest', (0.13, 0.15, 0.09), (s * 0.15, 1.34, 0.19), bevel=0.025)  # ammunition pouches
    blob(p, 'canvas', (0.25, 1.24, -0.19), 0.1, 0.14, 0.075)  # canteen
    sweep(p, 'vest', [((0, 1.46, -0.27), 0.17, 0.09), ((0, 1.62, -0.31), 0.2, 0.13), ((0, 1.86, -0.27), 0.16, 0.1), ((0, 1.94, -0.22), 0.08, 0.05)], seg=12)
    bar(p, 'steel', (-0.3, 1.38, -0.12), (-0.34, 1.05, -0.14), 0.09, 0.04)  # spade in its cover


def german_kit(p):
    for s in (-1, 1):  # Y-straps
        for a, b in (((s * 0.2, 2.07, 0.15), (s * 0.14, 1.49, 0.185)), ((s * 0.2, 2.07, -0.15), (s * 0.08, 1.49, -0.18))):
            mid = ((a[0] + b[0]) / 2, 1.82, math.copysign(0.208, a[2]))
            bar(p, 'strap', a, mid, 0.055, 0.025)
            bar(p, 'strap', mid, b, 0.055, 0.025)
        for k in range(3):  # three Mauser pouches a side
            p.box('strap', (0.062, 0.15, 0.075), (s * (0.075 + k * 0.066), 1.36, 0.18 - k * 0.018), bevel=0.012)
    limb(p, 'vest', [((-0.17, 1.28, -0.24), 0.083), ((0.17, 1.34, -0.24), 0.083)], seg=12)  # gas mask canister
    blob(p, 'canvas', (-0.27, 1.26, -0.12), 0.09, 0.14, 0.11)  # bread bag
    blob(p, 'vest', (0.27, 1.23, -0.16), 0.085, 0.12, 0.07)    # canteen
    p.box('vest', (0.34, 0.3, 0.14), (0, 1.58, -0.27), bevel=0.05)  # rolled shelter quarter and mess kit
    limb(p, 'canvas', [((-0.22, 1.93, -0.26), 0.07), ((0.22, 1.93, -0.26), 0.07)], seg=10)
    bar(p, 'steel', (0.3, 1.36, -0.1), (0.34, 1.03, -0.12), 0.1, 0.04)  # entrenching tool
    for s in (-1, 1):
        bar(p, 'wood', (s * 0.2, 1.3, 0.2), (s * 0.24, 1.56, 0.22), 0.045, 0.045)  # stick grenade in the belt
        blob(p, 'steel', (s * 0.245, 1.61, 0.222), 0.05, 0.07, 0.05, sub=1)
        if s > 0:
            break


def arm(p, shoulder, elbow, hand):
    s, e, h = V(shoulder), V(elbow), V(hand)
    wrist = h.lerp(e, 0.18)
    limb(p, 'camo', [(s.lerp(e, -0.12), 0.085), (s, 0.128), (s.lerp(e, 0.45), 0.108), (e, 0.095)])
    limb(p, 'camo', [(e.lerp(s, 0.1), 0.095), (e, 0.1), (e.lerp(wrist, 0.5), 0.092), (wrist, 0.066)])
    limb(p, 'cloth2', [(wrist.lerp(e, 0.12), 0.073), (wrist, 0.072)])  # cuff
    blob(p, 'skin', h, 0.062, 0.062, 0.07, sub=1)


def gun_frame(butt, muzzle):
    butt, muzzle = V(butt), V(muzzle)
    t = (muzzle - butt).normalized()
    side = t.cross(V((0, 1, 0))).normalized()
    up = side.cross(t).normalized()
    return lambda along, lift=0.0, out=0.0: butt + t * along + up * lift + side * out


def rifle(p, c, butt, aim_at):
    """A bolt-action rifle from the butt plate toward aim_at. Returns (frame, muzzle point)."""
    length = 1.9 if c == 'soviet' else 1.7
    butt = V(butt)
    at = gun_frame(butt, butt + (V(aim_at) - butt))
    bar(p, 'furniture', at(0.0, -0.08), at(0.42, -0.01), 0.075, 0.15, 0.03)  # butt stock
    bar(p, 'furniture', at(0.4, -0.02), at(length * 0.74), 0.08, 0.1, 0.025)  # stock and forend
    bar(p, 'steel', at(0.46, 0.055), at(0.82, 0.055), 0.065, 0.075)  # receiver
    bar(p, 'gun', at(0.8, 0.04), at(length, 0.04), 0.042, 0.042, 0.0)  # barrel
    for k in (0.62, 0.73):
        bar(p, 'gun', at(length * k, 0.012), at(length * k + 0.04, 0.012), 0.098, 0.125, 0.0)  # barrel bands
    bar(p, 'steel', at(0.56, 0.06, 0.03), at(0.56, 0.01, 0.12), 0.026, 0.026, 0.0)  # bolt handle
    bar(p, 'gun', at(length - 0.06, 0.06), at(length - 0.05, 0.105), 0.02, 0.03, 0.0)  # front sight
    if c == 'soviet':
        bar(p, 'steel', at(length - 0.02, 0.05), at(length + 0.4, 0.05), 0.022, 0.022, 0.0)  # socket bayonet
        return at, at(length + 0.05, 0.04)
    return at, at(length + 0.03, 0.04)


def smg(p, c, butt, aim_at):
    butt = V(butt)
    at = gun_frame(butt, butt + (V(aim_at) - butt))
    if c == 'soviet':  # PPSh-41: wooden stock, drum magazine, shrouded barrel
        bar(p, 'furniture', at(0.0, -0.07), at(0.45, 0.0), 0.08, 0.14, 0.03)
        bar(p, 'furniture', at(0.4, -0.03), at(0.66, -0.01), 0.085, 0.09, 0.02)
        bar(p, 'gun', at(0.42, 0.045), at(1.18, 0.045), 0.085, 0.085, 0.025)
        limb(p, 'gun', [(at(0.7, -0.13, -0.065), 0.135), (at(0.7, -0.13, 0.065), 0.135)], seg=14)
        for k in range(5):
            bar(p, 'steel', at(0.8 + k * 0.075, 0.09), at(0.83 + k * 0.075, 0.09), 0.05, 0.012, 0.0)
        return at, at(1.2, 0.045)
    # MP 40: folding stock, tubular receiver, long straight magazine
    for lift in (-0.1, 0.0):
        bar(p, 'steel', at(0.02, lift), at(0.44, 0.0), 0.028, 0.028, 0.0)
    bar(p, 'steel', at(0.0, -0.12), at(0.02, 0.04), 0.07, 0.03, 0.0)
    bar(p, 'gun', at(0.42, 0.01), at(0.96, 0.01), 0.085, 0.095, 0.025)
    bar(p, 'gun', at(0.5, -0.04), at(0.46, -0.19), 0.055, 0.075)   # grip
    bar(p, 'gun', at(0.8, -0.03), at(0.8, -0.33), 0.055, 0.075)    # magazine
    bar(p, 'steel', at(0.94, 0.025), at(1.18, 0.025), 0.04, 0.04, 0.0)
    return at, at(1.2, 0.025)


def figure(c, name, weapon, aiming):
    """One upper body in one stance. Returns (part, muzzle point)."""
    p = Part(name)
    torso(p, c)
    (soviet_kit if c == 'soviet' else german_kit)(p)
    head(p, c, tilt=1.0 if aiming else 0.0)
    gun = rifle if weapon == 'rifle' else smg
    if aiming:
        butt = (0.2, 1.95, 0.12)
        at, muzzle = gun(p, c, butt, (0.12, 2.0, 3.0))
        grip, fore = at(0.4, -0.08), at(1.0 if weapon == 'rifle' else 0.74, -0.075)
        right_elbow, left_elbow = (0.56, 1.76, 0.1), (-0.18, 1.62, 0.5)
    else:
        butt = (0.34, 1.5, -0.04)
        at, muzzle = gun(p, c, butt, (-0.55, 1.97 if weapon == 'rifle' else 1.7, 1.05))
        grip, fore = at(0.42, -0.08), at(0.98 if weapon == 'rifle' else 0.7, -0.075)
        right_elbow, left_elbow = (0.5, 1.56, -0.12), (-0.46, 1.52, 0.18)
    arm(p, (0.34, 1.98, -0.01), right_elbow, grip)
    arm(p, (-0.34, 1.98, -0.01), left_elbow, fore)
    # team colour: a band on each upper sleeve, enough to read from above
    for s, elbow in ((1, right_elbow), (-1, left_elbow)):
        top, low = V((s * 0.34, 1.98, -0.01)), V(elbow)
        limb(p, 'accent', [(top.lerp(low, 0.3), 0.128), (top.lerp(low, 0.5), 0.12)])
    return p, tuple(muzzle)


def legs(s):
    side = 'L' if s < 0 else 'R'
    hip, knee, ankle = (s * 0.135, 1.27, 0.0), (s * 0.17, 0.72, 0.025), (s * 0.19, 0.14, -0.01)
    thigh = Part('leg' + side, origin=hip)
    limb(thigh, 'trousers', [((s * 0.13, 1.34, 0), 0.13), (hip, 0.15), ((s * 0.155, 1.0, 0.015), 0.135), (knee, 0.105),
                             ((s * 0.172, 0.67, 0.025), 0.08)], seg=10)
    shin = Part('knee' + side, origin=knee)
    shin.parent = 'leg' + side
    limb(shin, 'trousers', [((s * 0.168, 0.77, 0.022), 0.095), (knee, 0.112), ((s * 0.175, 0.62, 0.02), 0.11)], seg=10)
    limb(shin, 'boot', [((s * 0.175, 0.63, 0.018), 0.114), ((s * 0.18, 0.48, 0.0), 0.108), (ankle, 0.082), ((ankle[0], 0.07, -0.01), 0.08)], seg=10)
    sweep(shin, 'boot', [((ankle[0], 0.085, -0.1), 0.088, 0.075), ((ankle[0], 0.09, 0.07), 0.1, 0.08),
                         ((ankle[0], 0.065, 0.2), 0.095, 0.055), ((ankle[0], 0.05, 0.25), 0.055, 0.035)], seg=10)
    bar(shin, 'gun', (ankle[0], 0.012, -0.13), (ankle[0], 0.012, 0.24), 0.18, 0.025, 0.0)  # sole
    return thigh, shin


def build(c):
    reset()
    paint(c)
    parts = []
    muzzle = None
    for i, (name, weapon, aiming) in enumerate((('body', 'rifle', False), ('bodyAim', 'rifle', True),
                                                ('bodyB', 'smg', False), ('bodyBAim', 'smg', True))):
        part, m = figure(c, name, weapon, aiming)
        part.bake_offset = i * 4.0
        parts.append(part)
        if name == 'bodyAim':
            muzzle = m
    for s in (-1, 1):
        parts.extend(legs(s))
    lib.AO_DISTANCE = 0.22
    export(parts, 'SovietRifleman' if c == 'soviet' else 'GermanGrenadier', 'Units', texture=2048, scale=0.65, muzzle=muzzle)


if __name__ == '__main__':
    which = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else ['soviet', 'german']
    for c in which:
        build(c)
