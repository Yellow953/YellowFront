"""German field HQ: a requisitioned farmhouse command post inside a sandbag ring, with radio mast, command tent, staff car, crates and drums,
and a flag pole with a team-colour flag. Footprint 15 x 14 m (x by z), gate and front on +z.
Groups (alternatives, driven by construction progress in the game): Stage1 (site), Stage2 (frame and scaffold), Final (complete).
Always separate nodes: Flag (cloth, waved by the shader) and Antenna (mast + wires, swayed by the shader).
Run: Blender -b --python Tools/Blender/models/hq_german_field.py -- [--preview] [--stages]
"""
import math
import os
import sys

sys.path.append(os.path.join(os.path.dirname(__file__), '..'))
import bpy  # noqa: E402
import lib  # noqa: E402
import yf_kit as yk  # noqa: E402
from yf_kit import Side  # noqa: E402

RX, RZ = 7.0, 6.5                     # centreline of the sandbag ring
HC = (-1.6, -3.2)                     # farmhouse centre (x, z)
HW, HD, HH = 8.8, 4.9, 2.6            # farmhouse plan (x along ridge, z) and wall height
HX, HZ = HW / 2, HD / 2
RISE = 2.0


def cell_hash(x, y, k=0):
    return ((int(x * 13.7) * 73856093) ^ (int(y * 17.3) * 19349663) ^ (k * 83492791)) % 1000 / 1000.0


def house_sides():
    cx, cz = HC
    return {
        'FRONT': Side((cx - HX, cz + HZ), (cx + HX, cz + HZ), (0, 1)),
        'RIGHT': Side((cx + HX, cz + HZ), (cx + HX, cz - HZ), (1, 0)),
        'BACK': Side((cx + HX, cz - HZ), (cx - HX, cz - HZ), (0, -1)),
        'LEFT': Side((cx - HX, cz - HZ), (cx - HX, cz + HZ), (-1, 0)),
    }


OPEN = {
    'FRONT': [(1.6, 0.0, 1.0, 2.0, 'door'), (4.2, 0.95, 1.0, 1.2, 'window'), (6.8, 0.95, 1.0, 1.2, 'window'), (7.3 + 0.9, 0.95, 0.0, 0.0, 'none')],
    'RIGHT': [(1.5, 0.95, 1.0, 1.2, 'window'), (3.5, 0.95, 1.0, 1.2, 'window')],
    'BACK': [(2.0, 0.95, 1.0, 1.2, 'window'), (4.4, 0.95, 1.0, 1.2, 'window'), (6.8, 0.95, 1.0, 1.2, 'window')],
    'LEFT': [(1.4, 0.95, 1.0, 1.2, 'window'), (3.5, 0.95, 1.0, 1.2, 'window')],
}
OPEN['FRONT'] = [o for o in OPEN['FRONT'] if o[4] != 'none']
# the front gets a second window pair left of the door
OPEN['FRONT'] = [(1.5, 0.0, 1.0, 2.0, 'door'), (3.4, 0.95, 1.0, 1.2, 'window'), (5.3, 0.95, 1.0, 1.2, 'window'), (7.3, 0.95, 1.0, 1.2, 'window')]


def wall_key(x, y):
    if y < 0.45:
        return 'm:concrete'
    if y < 1.4 and cell_hash(x, y, 2) < 0.13:
        return 'r:brick'
    return 't:plaster'


def farmhouse(k, stage):
    sides = house_sides()
    full = stage == 3
    wall_h = HH if full else (1.2 if stage == 2 else 0.0)
    if stage == 1:
        return
    for name, s in sides.items():
        ops = [(c, y0, w, h) for c, y0, w, h, _ in OPEN[name]]
        if stage == 2:   # only the front and right walls are bricked up so far, to the sills; the rest is the timber frame
            ops = [o for o in ops if o[1] + o[3] <= wall_h + 0.01 or o[1] < 0.2]
        if stage == 2 and name in ('BACK', 'LEFT'):
            continue
        k.wall(wall_key, s.a, s.b, wall_h, s.out, cell=0.7, openings=ops, yticks=(0.45,))
        inner = Side((s.a[0] - s.out[0] * 0.35, s.a[1] - s.out[1] * 0.35), (s.b[0] - s.out[0] * 0.35, s.b[1] - s.out[1] * 0.35), (-s.out[0], -s.out[1]))
        k.wall(lambda x, y: 't:plaster', inner.a, inner.b, wall_h, inner.out, cell=1.4, openings=ops)
        if not full:
            continue
        for (c, y0, w, h, kind) in OPEN[name]:
            k.reveal('t:plaster', s.a, (s.u[0], s.u[1], s.L), (c, y0, w, h), 0.35, s.out)
            fw = 0.1
            if kind == 'window':
                g0, g1 = s.W(c - w / 2, y0, -0.25), s.W(c + w / 2, y0, -0.25)
                k.quad('r:glass', g0, g1, (g1[0], y0 + h, g1[2]), (g0[0], y0 + h, g0[2]), up_hint=(s.out[0], 0, s.out[1]))
                k.box('r:frame_white', (0.035, h, 0.035), s.W(c, y0, -0.23), yaw=s.yaw, bevel=0.0)
                k.box('r:frame_white', (w, 0.035, 0.035), s.W(c, y0 + h * 0.55, -0.23), yaw=s.yaw, bevel=0.0)
                k.box('r:frame_white', (w + 2 * fw, fw, 0.1), s.W(c, y0 + h, 0.0), yaw=s.yaw, bevel=0.012)
                k.box('r:frame_white', (fw, h, 0.1), s.W(c - w / 2 - fw / 2, y0, 0.0), yaw=s.yaw, bevel=0.012)
                k.box('r:frame_white', (fw, h, 0.1), s.W(c + w / 2 + fw / 2, y0, 0.0), yaw=s.yaw, bevel=0.012)
                k.box('r:frame_white', (w + 0.3, 0.07, 0.17), s.W(c, y0 - 0.07, 0.05), yaw=s.yaw, bevel=0.012)
                for sg in (-1, 1):   # field-grey shutters, folded back
                    k.box('m:paint_grey', (0.42, h + 0.02, 0.045), s.W(c + sg * (w / 2 + fw + 0.23), y0 - 0.01, 0.06), yaw=s.yaw, bevel=0.01)
            else:
                k.box('r:plank_dark', (w - 0.02, h - 0.02, 0.08), s.W(c, y0 + 0.01, -0.12), yaw=s.yaw, bevel=0.01)
                k.box('r:frame_white', (w + 0.3, 0.14, 0.12), s.W(c, y0 + h, 0.0), yaw=s.yaw, bevel=0.012)
                k.box('r:frame_white', (0.14, h, 0.12), s.W(c - w / 2 - 0.07, y0, 0.0), yaw=s.yaw, bevel=0.012)
                k.box('r:frame_white', (0.14, h, 0.12), s.W(c + w / 2 + 0.07, y0, 0.0), yaw=s.yaw, bevel=0.012)
    cx, cz = HC
    if full:
        for name, s in sides.items():   # wall top cap
            k.box('r:clay', (s.L, 0.1, 0.4), s.W(s.L / 2, HH - 0.42, -0.18), yaw=s.yaw, bevel=0.02)   # below the roof skin
        k.box('r:plank_dark', (HW - 0.6, 0.06, HD - 0.6), (cx, 0.02, cz), bevel=0.0, cell=1.6)
        k.gable(HC, HW, HD, HH, RISE, 0.45, 0.4, 0.28, 't:corrugated', 'r:plank_dark', 't:plaster', cell=0.9)
        # brick chimney through the ridge, stove pipe out of the gable window
        k.box('r:brick', (0.9, 2.2, 0.9), (cx - 2.6, HH + RISE - 1.0, cz), bevel=0.03, taper=0.9)
        k.box('m:concrete', (1.05, 0.14, 1.05), (cx - 2.6, HH + RISE + 1.2, cz), bevel=0.02)
        k.cyl('m:steel', 0.09, 0.9, (cx + HX + 0.55, 2.4, cz + 0.6), seg=8)
        # veranda on the front: platform, two steps, posts and a rail
        s = sides['FRONT']
        k.box('r:plank', (3.4, 0.28, 1.5), s.W(1.5, 0.0, 0.75), yaw=s.yaw, bevel=0.02, cell=1.0)
        k.box('r:plank', (1.6, 0.14, 0.5), s.W(1.5, 0.0, 1.75), yaw=s.yaw, bevel=0.02)
        for px in (-0.1, 3.1):
            k.beam('r:beam', s.W(px, 0.28, 1.4), s.W(px, 2.2, 1.4), 0.12, 0.12, 0.012)
        k.beam('r:beam', s.W(-0.1, 2.15, 1.4), s.W(3.1, 2.15, 1.4), 0.12, 0.12, 0.012)
        k.beam('r:beam', s.W(-0.1, 0.9, 1.4), s.W(3.1, 0.9, 1.4), 0.07, 0.07, 0.008)
        # camouflage-painted splotches on the plaster (flat decals, olive)
        for (sn, a, yy, ww, hh) in (('FRONT', 4.0, 1.0, 1.8, 1.1), ('RIGHT', 2.4, 1.4, 1.7, 0.9), ('FRONT', 7.9, 0.5, 1.2, 1.4)):
            ss = sides[sn]
            k.quad('d:scorch', ss.W(a - ww / 2, yy, 0.012), ss.W(a + ww / 2, yy, 0.012), ss.W(a + ww / 2, yy + hh, 0.012), ss.W(a - ww / 2, yy + hh, 0.012),
                   up_hint=(ss.out[0], 0, ss.out[1]))
    else:
        # stage 2: the timber frame of the walls that are not yet bricked, the roof trusses and the scaffold
        for name in ('BACK', 'LEFT'):
            s = sides[name]
            n = max(2, round(s.L / 1.4))
            for i in range(n + 1):
                k.beam('r:beam', s.W(s.L * i / n, 0.0, 0), s.W(s.L * i / n, HH, 0), 0.14, 0.14, 0.012)
            k.beam('r:beam', s.W(0, HH, 0), s.W(s.L, HH, 0), 0.16, 0.14, 0.012)
            k.beam('r:beam', s.W(0, 1.2, 0), s.W(s.L, 1.2, 0), 0.1, 0.1, 0.01)
        for i in range(5):   # trusses
            x = cx - HX + HW * i / 4
            k.beam('r:beam', (x, HH, cz - HZ), (x, HH + RISE, cz), 0.12, 0.12, 0.01)
            k.beam('r:beam', (x, HH, cz + HZ), (x, HH + RISE, cz), 0.12, 0.12, 0.01)
            k.beam('r:beam', (x, HH, cz - HZ), (x, HH, cz + HZ), 0.12, 0.12, 0.01)
        k.beam('r:beam', (cx - HX, HH + RISE, cz), (cx + HX, HH + RISE, cz), 0.14, 0.14, 0.01)
        for z in (-1.5, 0.0, 1.5):   # purlins and a first row of corrugated sheets
            k.beam('r:beam', (cx - HX, HH + RISE * (1 - abs(z) / HZ) - 0.08, cz + z * HZ / 1.5), (cx + HX, HH + RISE * (1 - abs(z) / HZ) - 0.08, cz + z * HZ / 1.5), 0.08, 0.08, 0.0)
        k.quad('t:corrugated', (cx - HX - 0.3, HH - 0.2, cz + HZ + 0.45), (cx - HX + 3.0, HH - 0.2, cz + HZ + 0.45), (cx - HX + 3.0, HH + RISE, cz), (cx - HX - 0.3, HH + RISE, cz), up_hint=(0, 1, 1), cell=0.9)
        # scaffold along the front: poles, ledgers and planks
        s = sides['FRONT']
        for i in range(5):
            x = 0.3 + i * 2.1
            k.beam('r:beam', s.W(x, 0, 0.9), s.W(x, 4.3, 0.9), 0.09, 0.09, 0.0)
            k.beam('r:beam', s.W(x, 1.6, 0.0), s.W(x, 1.6, 0.9), 0.07, 0.07, 0.0)
            k.beam('r:beam', s.W(x, 3.1, 0.0), s.W(x, 3.1, 0.9), 0.07, 0.07, 0.0)
        for yy in (1.6, 3.1):
            k.beam('r:beam', s.W(0.3, yy, 0.9), s.W(8.7, yy, 0.9), 0.08, 0.08, 0.0)
            k.box('r:plank', (8.0, 0.05, 0.85), s.W(4.5, yy, 0.45), yaw=s.yaw, bevel=0.01, cell=1.3)
        k.beam('r:beam', s.W(0.3, 0, 0.9), s.W(4.5, 3.1, 0.9), 0.06, 0.06, 0.0)   # diagonal brace
        k.box('m:concrete', (HW + 0.4, 0.2, HD + 0.4), (cx, 0.0, cz), bevel=0.03, cell=2.0)   # the foundation slab


def sandbag_run(k, p0, p1, h=0.95, th=0.9, gap=None, nest_at=()):
    dx, dz = p1[0] - p0[0], p1[1] - p0[1]
    L = math.hypot(dx, dz)
    yaw = math.degrees(math.atan2(-dz, dx))
    n = max(1, round(L / 2.6))
    for i in range(n):
        t0, t1 = i / n, (i + 1) / n
        a = (p0[0] + dx * t0, p0[1] + dz * t0)
        b = (p0[0] + dx * t1, p0[1] + dz * t1)
        mid = ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2)
        seg = L / n
        k.box('m:sandbag', (seg + 0.06, h + k.r(-0.03, 0.05), th + k.r(-0.05, 0.05)), (mid[0], 0, mid[1]), yaw=yaw + k.r(-2, 2), bevel=0.08, cell=1.3, tile=8.0)


def sandbag_ring(k, coverage):
    """coverage: sides present: subset of 'FBLR'. Front has a 3.6 m gate."""
    if 'B' in coverage:
        sandbag_run(k, (-RX, -RZ), (RX, -RZ))
    if 'L' in coverage:
        sandbag_run(k, (-RX, -RZ), (-RX, RZ))
    if 'R' in coverage:
        sandbag_run(k, (RX, -RZ), (RX, RZ))
    if 'F' in coverage:
        sandbag_run(k, (-RX, RZ), (-1.9, RZ))
        sandbag_run(k, (1.9, RZ), (RX, RZ))
        for gx in (-2.15, 2.15):   # gate posts
            k.beam('r:beam', (gx, 0, RZ), (gx, 3.0, RZ), 0.2, 0.2, 0.02)
        k.beam('r:beam', (-2.15, 2.8, RZ), (2.15, 2.8, RZ), 0.16, 0.16, 0.015)
        # team-colour pennants on the gate posts
        for gx, sg in ((-2.15, -1), (2.15, 1)):
            k.cloth('team', (gx + sg * 0.1, 2.75, RZ), (sg * 0.7, -0.1, 0.0), (0, -0.55, 0), 4, 2, wave=0.05, up_hint=(0, 0, 1))
    # corner nests: a taller block with an MG slit
    for (x, z, ya) in ((-RX, -RZ, 45), (RX, -RZ, -45), (-RX, RZ, -45), (RX, RZ, 45)):
        if ('L' in coverage or 'B' in coverage) and x < 0 and z < 0 or ('R' in coverage or 'B' in coverage) and x > 0 and z < 0 \
                or ('L' in coverage or 'F' in coverage) and x < 0 and z > 0 or ('R' in coverage or 'F' in coverage) and x > 0 and z > 0:
            k.box('m:sandbag', (1.5, 0.45, 1.5), (x, 0.7, z), yaw=ya, bevel=0.08, cell=1.0, tile=8.0)
            k.box('m:sandbag', (1.2, 0.3, 1.2), (x, 1.15, z), yaw=ya + 8, bevel=0.07, tile=8.0)


def tent(k, centre, yaw, L=4.7, W=3.1, wall=1.55, ridge=2.75, up=True):
    cx, cz = centre
    hw, hl = W / 2, L / 2
    sag = 0.07
    def P(x, y, z):
        return k._xf(yaw, (cx, 0, cz), [(x, y, z)])[0]
    if not up:   # folded bundle on pallet
        k.box('m:canvas_olive', (1.6, 0.5, 0.8), (cx, 0.12, cz), yaw=yaw, bevel=0.15)
        k.box('r:plank', (1.8, 0.12, 1.0), (cx, 0.0, cz), yaw=yaw, bevel=0.01)
        return
    for sg in (-1, 1):
        # roof slopes with a canvas sag, wall strips
        k.quad('m:canvas_olive', P(sg * hw, wall, -hl), P(sg * hw, wall, hl), P(0, ridge, hl), P(0, ridge, -hl), up_hint=(sg, 1, 0), cell=0.9)
        k.quad('m:canvas_olive', P(sg * hw, wall, hl), P(sg * hw, wall, -hl), P(sg * hw, 0.0, -hl), P(sg * hw, 0.0, hl), up_hint=(sg, 0, 0), cell=0.9)
        k.quad('m:canvas_olive', P(sg * hw, wall, hl), P(sg * hw, wall, -hl), P(0, ridge, -hl), P(0, ridge, hl), up_hint=(-sg, -1, 0), cell=2.0)   # inner face
        # team-colour valance along the eave
        k.box('team', (0.04, 0.22, L + 0.04), (cx + 0, 0, cz), yaw=yaw, bevel=0.0) if False else None
        a, b = P(sg * hw * 1.012, wall - 0.22, -hl), P(sg * hw * 1.012, wall - 0.22, hl)
        k.quad('team', a, b, (b[0], b[1] + 0.22, b[2]), (a[0], a[1] + 0.22, a[2]), up_hint=(sg, 0, 0), team=1)
    # back end closed, front end with a door slot
    k.quad('m:canvas_olive', P(-hw, 0, -hl), P(hw, 0, -hl), P(hw, wall, -hl), P(-hw, wall, -hl), up_hint=(0, 0, -1), cell=0.9)
    k._commit([P(-hw, wall, -hl), P(hw, wall, -hl), P(0, ridge, -hl)], [(0, 1, 2)], 'm:canvas_olive', None, 0.0, closed=False, up_hint=(0, 0, -1) if False else (math.sin(math.radians(yaw)) * -1, 0, -math.cos(math.radians(yaw))))
    for sg in (-1, 1):   # front: two canvas panels either side of a 1.3 m door, flaps rolled up
        k.quad('m:canvas_olive', P(sg * hw, 0, hl), P(sg * 0.65, 0, hl), P(sg * 0.65, wall, hl), P(sg * hw, wall, hl), up_hint=(0, 0, 1), cell=0.9)
    k._commit([P(-hw, wall, hl), P(hw, wall, hl), P(0, ridge, hl)], [(0, 1, 2)], 'm:canvas_olive', None, 0.0, closed=False, up_hint=(math.sin(math.radians(yaw)), 0, math.cos(math.radians(yaw))))
    # ridge pole and two end poles, guy ropes and pegs
    k.beam('r:beam', P(0, ridge + 0.03, -hl - 0.3), P(0, ridge + 0.03, hl + 0.3), 0.1, 0.1, 0.01)
    for sz in (-1, 1):
        k.beam('r:beam', P(0, 0, sz * (hl + 0.25)), P(0, ridge + 0.03, sz * (hl + 0.25)), 0.09, 0.09, 0.008)
    for sg in (-1, 1):
        for sz in (-1, 0, 1):
            a = P(sg * hw, wall - 0.1, sz * hl * 0.9)
            b = P(sg * (hw + 1.0), 0.0, sz * hl * 0.9)
            k.beam('m:tarred', a, b, 0.03, 0.03, 0.0)
            k.beam('r:beam', (b[0], 0.0, b[2]), (b[0], 0.22, b[2]), 0.05, 0.05, 0.0)
    # inside: a camp table with a map board
    k.box('r:plank', (1.2, 0.06, 0.7), P(0, 0.72, -0.2) if False else (P(0, 0, -0.2)[0], 0.72, P(0, 0, -0.2)[2]), yaw=yaw, bevel=0.01)
    k.box('r:plank', (1.3, 0.04, 2.0), (P(0, 0, 0)[0], 0.02, P(0, 0, 0)[2]), yaw=yaw, bevel=0.0)


def mast(k, x, z, height=9.5):
    """Four-legged lattice mast with a dipole cage on top; guy wires run to anchors."""
    levels = 9
    def leg(i, t):   # corner i at height fraction t
        r = 0.55 - 0.3 * t
        sx, sz = ((-1, -1), (1, -1), (1, 1), (-1, 1))[i]
        return (x + sx * r, t * height, z + sz * r)
    for i in range(4):
        for l in range(levels):
            k.beam('m:steel', leg(i, l / levels), leg(i, (l + 1) / levels), 0.06, 0.06, 0.0)
    for l in range(levels + 1):
        t = l / levels
        for i in range(4):
            k.beam('m:steel', leg(i, t), leg((i + 1) % 4, t), 0.035, 0.035, 0.0)
        if l < levels:
            for i in range(4):
                k.beam('m:steel', leg(i, t), leg((i + 1) % 4, t + 1 / levels), 0.03, 0.03, 0.0)
    top = x, height, z
    k.cyl('m:steel', 0.03, 2.2, (x, height, z), seg=5)
    k.cyl('m:steel', 0.02, 1.9, (x, height + 0.3, z), seg=5, axis='x')
    k.cyl('m:steel', 0.02, 1.9, (x, height + 1.1, z), seg=5, axis='z')
    k.box('m:paint_olive', (0.4, 0.3, 0.3), (x, 5.2, z + 0.62), bevel=0.02)   # junction box on a leg
    for ax, az in ((-1.6, -3.0), (3.2, -2.4), (-1.6, 1.3), (3.0, 1.3)):
        k.wire('m:tarred', (x, height * 0.68, z), (x + ax, 0.0, z + az), sag=0.05, r=0.008, n=5)
        k.cyl('m:steel', 0.05, 0.5, (x + ax, 0.0, z + az), seg=5)


def car(k, at, yaw):
    """Open staff car, 4.0 m long (z), field grey, spare wheel on the bonnet."""
    cx, cz = at
    def B(key, size, off, bevel=0.04, **kw):
        p = k._xf(yaw, (cx, 0, cz), [off])[0]
        k.box(key, size, (p[0], off[1], p[2]), yaw=yaw, bevel=bevel, **kw)
    B('m:paint_grey', (1.65, 0.55, 3.9), (0, 0.42, 0), 0.06, taper=0.97)         # tub
    B('m:paint_grey', (1.5, 0.18, 1.25), (0, 0.97, 1.35), 0.05, taper=0.8)       # bonnet top
    B('m:paint_grey', (1.8, 0.1, 0.9), (0, 0.55, 1.6), 0.04)
    B('m:paint_grey', (0.08, 0.5, 1.3), (-0.7, 0.98, -0.1), 0.01) if False else None
    B('m:steel', (1.45, 0.06, 0.06), (0, 1.0, 0.7), 0.0)                         # windscreen frame
    B('m:steel', (0.06, 0.5, 0.06), (-0.68, 0.98, 0.7), 0.0)
    B('m:steel', (0.06, 0.5, 0.06), (0.68, 0.98, 0.7), 0.0)
    B('r:glass', (1.3, 0.42, 0.03), (0, 1.0, 0.72), 0.0)
    for sx in (-0.4, 0.4):
        B('m:paint_olive', (0.55, 0.14, 0.5), (sx, 0.97, -0.2), 0.03)            # seats
        B('m:paint_olive', (0.55, 0.45, 0.12), (sx, 0.97, -0.55), 0.03)
    B('m:paint_olive', (1.45, 0.14, 0.5), (0, 0.97, -1.2), 0.03)
    B('m:paint_olive', (1.45, 0.5, 0.12), (0, 0.97, -1.5), 0.03)
    for sx in (-0.86, 0.86):
        for z in (1.25, -1.2):
            p = k._xf(yaw, (cx, 0, cz), [(sx, 0, z)])[0]
            k.cyl('m:tarred', 0.34, 0.24, (p[0], 0.34, p[2]), seg=10, axis='x', yaw=yaw)
            k.cyl('m:steel', 0.15, 0.27, (p[0], 0.34, p[2]), seg=8, axis='x', yaw=yaw)
    p = k._xf(yaw, (cx, 0, cz), [(0, 0, 1.45)])[0]
    k.cyl('m:tarred', 0.32, 0.2, (p[0], 1.18, p[2]), seg=10, axis='y' if False else 'z', yaw=yaw) if False else None
    B('m:tarred', (0.7, 0.7, 0.22), (0, 0.98, 1.0), 0.07)                        # spare wheel stand-in on the bonnet
    B('m:steel', (0.4, 0.2, 0.1), (0, 0.45, 2.0), 0.02)                          # grille
    B('team', (0.04, 0.26, 0.26), (-0.86, 0.75, 0.25), 0.0)                      # team-colour door panel
    B('team', (0.04, 0.26, 0.26), (0.86, 0.75, 0.25), 0.0)
    B('m:marking', (0.34, 0.1, 0.04), (0.0, 0.5, -2.0), 0.0)                     # plate


def crates_and_drums(k, stage):
    def crate(x, z, y, s, yaw):
        k.box('m:crates', (s, s * 0.8, s * 1.3), (x, y, z), yaw=yaw, bevel=0.025, cell=0.7, tile=4.0)
    crate(4.6, 3.0, 0, 0.95, 10)
    crate(5.7, 3.3, 0, 0.8, -8)
    crate(5.0, 3.3, 0.76, 0.7, 25)
    crate(4.3, 4.3, 0, 0.8, 0)
    if stage >= 2:
        for (x, z) in ((-6.0, 0.6), (-5.4, 1.2), (-6.1, 1.5)):
            k.cyl('m:paint_olive', 0.3, 0.88, (x, 0, z), seg=10, bevel=0.0)
            for yy in (0.2, 0.62):
                k.cyl('m:steel', 0.315, 0.05, (x, yy, z), seg=10)
        # tarpaulin-covered stack by the house
        k.box('m:canvas_sand', (1.9, 0.9, 1.2), (6.0, 0.0, -0.2), bevel=0.2, cell=0.8, yaw=-6)
        k.box('m:canvas_sand', (1.5, 0.6, 0.9), (5.8, 0.82, -0.2), bevel=0.15, yaw=-10)


def flagpole(k, x, z, h=8.2):
    k.cyl('m:steel', 0.07, h, (x, 0, z), seg=8, r2=0.04)
    k.cyl('m:paint_olive', 0.2, 0.3, (x, 0.0, z), seg=8)
    k.blob('m:concrete', (x, 0.0, z), (0.6, 0.18, 0.6), seg=7, rings=3, jitter=0.1)
    k.cyl('m:steel', 0.1, 0.12, (x, h, z), seg=6)
    return h


def stage_one(k):
    cx, cz = HC
    # cleared plot with a footing ring, corner stakes and string lines
    k.box('r:soil', (HW + 1.6, 0.05, HD + 1.6), (cx, 0.0, cz), bevel=0.0, cell=2.0)
    for (a, b, sx, sz) in ((HW, 0.4, 0, 1), (HW, 0.4, 0, -1), (0.4, HD, 1, 0), (0.4, HD, -1, 0)):
        k.box('m:concrete', (a, 0.25, b), (cx + sx * HX, 0.0, cz + sz * HZ), bevel=0.04, cell=1.5)
    for sx in (-1, 1):
        for sz in (-1, 1):
            px, pz = cx + sx * (HX + 0.9), cz + sz * (HZ + 0.9)
            k.beam('r:beam', (px, 0, pz), (px, 0.9, pz), 0.06, 0.06, 0.0)
    k.beam('m:tarred', (cx - HX - 0.9, 0.7, cz + HZ + 0.9), (cx + HX + 0.9, 0.7, cz + HZ + 0.9), 0.015, 0.015, 0.0)
    k.beam('m:tarred', (cx - HX - 0.9, 0.7, cz - HZ - 0.9), (cx + HX + 0.9, 0.7, cz - HZ - 0.9), 0.015, 0.015, 0.0)
    # stacked timber and loose sandbags, a folded tent, crates, a hand cart's worth of bricks
    for i in range(5):
        k.box('r:plank', (3.2, 0.1, 0.35), (-6.1, i * 0.11, 1.2 + 0.0), yaw=4 + i, bevel=0.01)
    for i in range(3):
        k.box('r:beam', (3.0, 0.14, 0.14), (-6.0, 0.55 + i * 0.15, 1.9), yaw=90, bevel=0.01) if False else None
    for i in range(10):
        k.box('m:sandbag', (0.5, 0.18, 0.28), (5.4 + (i % 4) * 0.52, (i // 4) * 0.19, 3.3 + k.r(-0.1, 0.1)), yaw=k.r(-8, 8), bevel=0.05, tile=8.0)
    tent(k, (5.0, -3.2), 0, up=False)
    crates_and_drums(k, 1)
    for x, z in ((3.7, 4.2), (4.3, 4.8)):
        k.box('r:brick', (1.0, 0.5, 0.6), (x, 0.0, z), bevel=0.02, cell=0.5, yaw=12)
    sandbag_ring(k, 'BL')
    flagpole(k, 3.3, 5.0, 6.0)


def stage_two(k):
    farmhouse(k, 2)
    tent(k, (5.0, -3.2), 0)
    crates_and_drums(k, 2)
    sandbag_ring(k, 'BLR')
    flagpole(k, 3.3, 5.0, 7.0)
    car(k, (-3.4, 3.2), 25)


def stage_three(k):
    farmhouse(k, 3)
    tent(k, (5.0, -3.2), 0)
    crates_and_drums(k, 3)
    sandbag_ring(k, 'FBLR')
    flagpole(k, 3.3, 5.0, 8.2)
    car(k, (-3.4, 3.2), 25)


def build():
    k = yk.Kit(seed=11)
    with k.group('Stage1'):
        stage_one(k)
    with k.group('Stage2'):
        stage_two(k)
    with k.group('Final'):
        stage_three(k)
    with k.group('Antenna'):
        mast(k, -5.5, 4.8)
        cx, cz = HC
        k.wire('m:tarred', (-5.5, 9.0, 4.8), (cx - HX + 0.6, HH + RISE, cz + 0.4), sag=0.5, r=0.01, n=8)
        k.wire('m:tarred', (-5.5, 8.0, 4.8), (-3.5, 2.6, 1.7), sag=0.35, r=0.008, n=6)
    with k.group('Flag'):
        h = 8.2
        k.cloth('team', (3.3 + 0.04, h - 0.08, 5.0), (2.3, 0, 0), (0, -1.45, 0), 14, 5, wave=0.14, phase=0.0, up_hint=(0, 0, 1))
        k.box('m:steel', (0.05, 1.6, 0.05), (3.33, h - 1.6, 5.0), bevel=0.0)
    k.soot_pts = []
    k.cloth_weights['Flag'] = lambda co: min(max((co.x - 3.34) / 2.3, 0.0), 1.0)
    k.finalize(wobble=0.03)
    return k


def main():
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    k = build()
    objs = k.export('GermanHQField', folder='Buildings',
                    extra_empties=[('smoke', (-4.2, 6.9, -3.2)), ('spawn', (0.0, 0.0, 7.4)), ('flagTop', (3.3, 8.2, 5.0))])
    shots = os.environ.get('YF_SHOTS', os.path.join(os.path.dirname(__file__), '..', '..', '..', 'Screenshots', 'Buildings'))
    os.makedirs(shots, exist_ok=True)
    print('GROUP TRIS', {o.name: sum(len(p.vertices) - 2 for p in o.data.polygons) for o in objs})
    if '--preview' in argv:
        for o in objs:
            o.hide_render = o.name in ('Stage1', 'Stage2')
        yk.person(7.9, 1.0)
        yk.preview(os.path.join(shots, 'GermanHQField'), target=(0, 1.6, 0), views=('rtsF', 'closeB'), dist=44.0)
    if '--stages' in argv:
        for o in objs:
            o.hide_render = o.name not in ('Stage1', 'Flag')
        yk.preview(os.path.join(shots, 'GermanHQField_s1'), target=(0, 1.6, 0), views=('closeB',))
        for o in objs:
            o.hide_render = o.name not in ('Stage2', 'Flag')
        yk.preview(os.path.join(shots, 'GermanHQField_s2'), target=(0, 1.6, 0), views=('closeB',))


if __name__ == '__main__':
    main()
