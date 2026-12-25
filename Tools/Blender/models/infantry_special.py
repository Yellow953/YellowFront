"""Machine gunners (MG 42 / DP-27) and anti-tank soldiers (Panzerschreck / PTRD-41), built on the infantry figure.
Each FBX holds body / bodyAim and the legs. Run: blender -b --python Tools/Blender/models/infantry_special.py [-- SovietMG ...]"""
import os
import sys

sys.path.append(os.path.join(os.path.dirname(__file__), '..'))
sys.path.append(os.path.dirname(__file__))
import lib  # noqa: E402
from lib import Part, export, reset  # noqa: E402
import infantry  # noqa: E402
from infantry import V, arm, bar, gun_frame, limb  # noqa: E402

UNITS = {'SovietMG': ('soviet', 'mg'), 'GermanMG': ('german', 'mg'), 'SovietAT': ('soviet', 'at'), 'GermanAT': ('german', 'at')}


def weapon(p, c, kind, butt, aim_at):
    """Returns (frame, muzzle, grip distance, fore-end distance)."""
    butt = V(butt)
    at = gun_frame(butt, butt + (V(aim_at) - butt))
    if kind == 'mg' and c == 'german':   # MG 42: boxy perforated jacket, ammunition belt, folded bipod
        bar(p, 'furniture', at(0.0, -0.05), at(0.42, 0.0), 0.09, 0.17, 0.03)
        bar(p, 'gun', at(0.4, 0.02), at(0.95, 0.02), 0.13, 0.15, 0.025)
        bar(p, 'steel', at(0.95, 0.02), at(1.75, 0.02), 0.11, 0.11, 0.02)
        for k in range(6):
            bar(p, 'gun', at(1.03 + k * 0.11, 0.02), at(1.08 + k * 0.11, 0.02), 0.115, 0.05, 0.0)
        bar(p, 'gun', at(1.75, 0.02), at(1.9, 0.02), 0.07, 0.07, 0.0)
        for s in (-1, 1):
            bar(p, 'steel', at(1.68, -0.05, s * 0.05), at(0.98, -0.1, s * 0.07), 0.025, 0.025, 0.0)
        for k in range(9):   # belt hanging from the feed
            bar(p, 'furniture', at(0.66, -0.06 - k * 0.055, -0.1 - k * 0.004), at(0.82, -0.06 - k * 0.055, -0.1 - k * 0.004), 0.03, 0.035, 0.0)
        return at, at(1.92, 0.02), 0.45, 0.9
    if kind == 'mg':   # DP-27: round pan magazine on top, long jacket, flared flash hider
        bar(p, 'furniture', at(0.0, -0.08), at(0.45, -0.01), 0.08, 0.16, 0.03)
        bar(p, 'gun', at(0.42, 0.02), at(0.95, 0.02), 0.09, 0.11, 0.02)
        limb(p, 'gun', [(at(0.78, 0.07), 0.19), (at(0.78, 0.14), 0.19)], seg=16)
        limb(p, 'steel', [(at(0.78, 0.13), 0.06), (at(0.78, 0.165), 0.06)], seg=8)
        limb(p, 'gun', [(at(0.95, 0.02), 0.055), (at(1.6, 0.02), 0.05)], seg=8)
        limb(p, 'steel', [(at(1.6, 0.02), 0.025), (at(1.8, 0.02), 0.025), (at(1.9, 0.02), 0.05)], seg=8)
        for s in (-1, 1):
            bar(p, 'steel', at(1.55, -0.05, s * 0.05), at(0.92, -0.09, s * 0.08), 0.025, 0.025, 0.0)
        return at, at(1.92, 0.02), 0.42, 0.95
    if c == 'german':   # Panzerschreck: fat tube with a blast shield, rides on the shoulder
        limb(p, 'vest', [(at(-0.55), 0.105), (at(1.75), 0.105)], seg=14)
        for d in (-0.55, 0.3, 1.75):
            limb(p, 'gun', [(at(d - 0.04), 0.12), (at(d + 0.04), 0.12)], seg=14)
        bar(p, 'vest', at(1.3, 0.06, -0.32), at(1.3, 0.06, 0.32), 0.04, 0.46, 0.01)
        bar(p, 'gun', at(1.29, 0.19, -0.22), at(1.29, 0.19, -0.1), 0.05, 0.09, 0.0)
        bar(p, 'gun', at(0.45, -0.1), at(0.45, -0.27), 0.05, 0.07)
        bar(p, 'gun', at(1.0, -0.1), at(1.0, -0.24), 0.05, 0.06)
        return at, at(1.8), 0.45, 1.0
    # PTRD-41: a very long single-shot anti-tank rifle with a muzzle brake
    bar(p, 'furniture', at(0.0, -0.08), at(0.35, 0.0), 0.075, 0.15, 0.03)
    bar(p, 'steel', at(0.32, 0.02), at(1.05, 0.02), 0.09, 0.1, 0.02)
    limb(p, 'gun', [(at(1.0, 0.03), 0.038), (at(2.75, 0.03), 0.028)], seg=8)
    bar(p, 'gun', at(2.72, 0.03), at(2.88, 0.03), 0.11, 0.06, 0.012)
    bar(p, 'steel', at(0.5, 0.06, 0.03), at(0.5, 0.0, 0.14), 0.028, 0.028, 0.0)
    for s in (-1, 1):
        bar(p, 'steel', at(1.9, -0.02, s * 0.03), at(1.25, -0.1, s * 0.1), 0.022, 0.022, 0.0)
    return at, at(2.9, 0.03), 0.4, 1.05


def figure(c, kind, name, aiming):
    p = Part(name)
    infantry.torso(p, c)
    (infantry.soviet_kit if c == 'soviet' else infantry.german_kit)(p)
    infantry.head(p, c, tilt=1.0 if aiming else 0.0)
    tube = kind == 'at' and c == 'german'
    if aiming:
        butt = (0.3, 2.2, 0.0) if tube else (0.22, 1.9, 0.1) if kind == 'at' else (0.3, 1.52, -0.05)
        at, muzzle, g, f = weapon(p, c, kind, butt, (butt[0] - 0.05, butt[1] + 0.02, 4.0))
        right_elbow, left_elbow = (0.56, 1.72, 0.12), (-0.24, 1.55, 0.42)
    else:
        butt = (0.36, 2.05, -0.45) if tube else (0.34, 1.45, -0.08)
        aim = (0.2, 2.45, 1.2) if tube else (-0.45, 2.15 if kind == 'at' else 1.75, 0.9)
        at, muzzle, g, f = weapon(p, c, kind, butt, aim)
        right_elbow, left_elbow = (0.54, 1.56, -0.08), (-0.48, 1.52, 0.18)
    arm(p, (0.34, 1.98, -0.01), right_elbow, at(g, -0.12))
    arm(p, (-0.34, 1.98, -0.01), left_elbow, at(f, -0.1))
    for s, elbow in ((1, right_elbow), (-1, left_elbow)):
        top, low = V((s * 0.34, 1.98, -0.01)), V(elbow)
        limb(p, 'accent', [(top.lerp(low, 0.3), 0.128), (top.lerp(low, 0.5), 0.12)])
    if kind == 'mg':   # ammunition box on the back marks him out from above
        p.box('vest', (0.42, 0.34, 0.2), (0, 1.58, -0.42), bevel=0.04)
        limb(p, 'accent', [((-0.2, 1.95, -0.42), 0.05), ((0.2, 1.95, -0.42), 0.05)])
    elif tube:   # spare rockets
        for x in (-0.14, 0.0, 0.14):
            limb(p, 'vest', [((x, 1.3, -0.4), 0.06), ((x, 2.05, -0.38), 0.06), ((x, 2.18, -0.37), 0.02)], seg=8)
    else:
        p.box('vest', (0.3, 0.2, 0.14), (0, 1.52, -0.4), bevel=0.04)
    return p, tuple(muzzle)


def build(uid):
    c, kind = UNITS[uid]
    reset()
    infantry.paint(c)
    body, _ = figure(c, kind, 'body', False)
    aim, muzzle = figure(c, kind, 'bodyAim', True)
    aim.bake_offset = 4.0
    parts = [body, aim]
    for s in (-1, 1):
        parts.extend(infantry.legs(s))
    lib.AO_DISTANCE = 0.22
    export(parts, uid, 'Units', texture=1536, scale=0.65, muzzle=muzzle)


if __name__ == '__main__':
    for uid in (sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else UNITS):
        build(uid)
