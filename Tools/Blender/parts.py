"""Reusable pieces: wheels, tracks, guns, truck cabs, airframes, ship hulls, building details.
The code is shared; every model still has its own shape."""
import math
import random

# ---- vehicle fittings --------------------------------------------------------


def wheel(p, side, x, z, r, w=0.34, seg=16, tread=14, hub='metal'):
    """Road wheel with chunky tread. side = +1 right, -1 left; x = distance of the wheel centre from the middle."""
    at = (side * x, r, z)
    p.lathe('tyre', [(-w / 2, r * 0.58), (-w / 2, r * 0.84), (-w * 0.38, r * 0.93), (w * 0.38, r * 0.93), (w / 2, r * 0.84), (w / 2, r * 0.58)], at, seg=seg)
    for k in range(tread):
        a = k * math.tau / tread
        d = math.pi / tread * 0.6
        pts = [(z + rr * math.sin(a + o), r + rr * math.cos(a + o)) for o, rr in ((-d, r * 0.91), (d, r * 0.91), (d * 0.8, r), (-d * 0.8, r))]
        p.prism('tyre', pts, w * 0.86, x=side * x, bevel=0.0)
    p.cyl(hub, r * 0.56, w * 0.8, at, axis='x', seg=seg)
    p.cyl('dark', r * 0.24, w * 1.06, at, axis='x', seg=8)
    for k in range(6):
        a = k * math.tau / 6
        p.cyl('dark', r * 0.05, w * 0.92, (side * x, r + r * 0.38 * math.cos(a), z + r * 0.38 * math.sin(a)), axis='x', seg=5)


def axles(p, x, zs, r, w=0.34, **kw):
    for z in zs:
        p.cyl('metal', r * 0.12, x * 2, (0, r, z), axis='x', seg=6)
        p.box('metal', (r * 0.7, r * 0.6, r * 0.7), (0, r * 0.7, z), bevel=r * 0.15)
        for s in (-1, 1):
            wheel(p, s, x, z, r, w, **kw)


def tracks(p, x, width, road, road_r, idler, sprocket, pitch=0.22, road_mat='paint', top_y=None):
    """Tracked running gear on both sides. road = z of the road wheels (front to back);
    idler / sprocket = (z, y, r) at the front and back (either may be which)."""
    road_y = road_r + 0.07

    def disc(s, z, y, r, w):
        at = (s * x, y, z)
        p.lathe('tyre', [(-w / 2, r - 0.07), (-w / 2, r), (w / 2, r), (w / 2, r - 0.07)], at, seg=12)
        p.cyl(road_mat, r - 0.07, w * 0.8, at, axis='x', seg=12)
        p.cyl('dark', r * 0.28, w * 1.04, at, axis='x', seg=8)

    for s in (-1, 1):
        for z in road:
            disc(s, z, road_y, road_r, width * 0.8)
        for z, y, r in (idler, sprocket):
            disc(s, z, y, r - 0.03, width * 0.7)

    def arc(cz, cy, r, a0, a1, n=6):  # 0 = up, positive toward the front
        return [(cz + r * math.sin(a0 + (a1 - a0) * i / n), cy + r * math.cos(a0 + (a1 - a0) * i / n)) for i in range(n + 1)]

    front, back = (idler, sprocket) if idler[0] > sprocket[0] else (sprocket, idler)
    ty = top_y or max(front[1] + front[2], back[1] + back[2]) * 0.92
    rr = road_r + 0.035
    loop = ([(back[0], back[1] + back[2] + 0.035), (back[0] * 0.5, ty), (front[0] * 0.5, ty)]
            + arc(front[0], front[1], front[2] + 0.03, 0.0, math.radians(140))
            + arc(road[0], road_y, rr, math.radians(145), math.pi, 3)
            + arc(road[-1], road_y, rr, math.pi, math.radians(215), 3)
            + arc(back[0], back[1], back[2] + 0.03, math.radians(220), math.tau))
    segs = [(a, b, math.dist(a, b)) for a, b in zip(loop, loop[1:] + loop[:1]) if math.dist(a, b) > 1e-4]
    total = sum(s[2] for s in segs)
    count = int(total / pitch)
    step = total / count
    mid_y = ty / 2
    for i in range(count):
        d = i * step
        for a, b, ln in segs:
            if d <= ln:
                break
            d -= ln
        tz, tyy = (b[0] - a[0]) / ln, (b[1] - a[1]) / ln
        cz, cy = a[0] + tz * d, a[1] + tyy * d
        nz, ny = -tyy, tz
        if ny * (cy - mid_y) + nz * cz * 0.15 < 0:
            nz, ny = -nz, -ny

        def quad(half, n0, n1):
            return [(cz + tz * u + nz * v, cy + tyy * u + ny * v) for u, v in ((-half, n0), (half, n0), (half, n1), (-half, n1))]

        for s in (-1, 1):
            p.prism('metal', quad(step * 0.46, -0.035, 0.025), width, x=s * x, bevel=0.0)
            p.prism('tyre', quad(step * 0.3, 0.02, 0.055), width * 0.84, x=s * x, bevel=0.0)


def gun(p, y, z0, z1, r, mat='paint', x=0.0, evac=None, brake=False, sleeves=3):
    """Barrel from z0 to z1; evac = z of a bore evacuator; brake = slotted muzzle brake."""
    p.cyl(mat, r, z1 - z0, (x, y, (z0 + z1) / 2), axis='z', seg=12)
    p.cyl(mat, r * 1.45, (z1 - z0) * 0.14, (x, y, z0 + (z1 - z0) * 0.07), axis='z', seg=12, bevel=r * 0.2)
    for i in range(1, sleeves + 1):
        p.cyl('dark', r * 1.12, 0.05, (x, y, z0 + (z1 - z0) * i / (sleeves + 1)), axis='z', seg=10)
    if evac is not None:
        p.cyl(mat, r * 1.75, r * 5, (x, y, evac), axis='z', seg=12, bevel=r * 0.5)
    if brake:
        p.box(mat, (r * 3.6, r * 2.4, r * 3.4), (x, y - r * 1.2, z1 - r * 1.2), bevel=r * 0.4)
        for s in (-1, 1):
            p.box('tyre', (0.02, r * 1.4, r * 1.2), (x + s * r * 1.8, y - r * 0.7, z1 - r * 1.2), bevel=0.0)
    p.cyl('tyre', r * 0.55, 0.03, (x, y, z1 + (r * 0.55 if brake else 0.005)), axis='z', seg=10)


def mg(p, x, y, z, length=1.0, shield=False):
    """Pintle machine gun pointing forward, its base at height y."""
    p.cyl('metal', 0.04, 0.24, (x, y + 0.12, z), seg=6)
    p.box('metal', (0.12, 0.14, 0.45), (x, y + 0.22, z), bevel=0.0)
    p.cyl('tyre', 0.028, length * 0.7, (x, y + 0.31, z + 0.2 + length * 0.35), axis='z', seg=6)
    p.box('dark', (0.14, 0.16, 0.2), (x + 0.15, y + 0.18, z), bevel=0.0)
    if shield:
        for s in (-1, 1):
            p.box('paint', (0.28, 0.34, 0.04), (x + s * 0.24, y + 0.14, z + 0.22), bevel=0.0)


def antenna(p, x, y, z, h=1.6, lean=0.18):
    p.cyl('dark', 0.05, 0.14, (x, y + 0.07, z), seg=6)
    p.tube('tyre', [(x, y + 0.12, z), (x, y + h * 0.6, z - lean * 0.4), (x, y + h, z - lean)], 0.012, seg=4)


def headlight(p, x, y, z, r=0.09, facing=1):
    p.cyl('dark', r * 1.35, 0.07, (x, y, z), axis='z', seg=10)
    p.cyl('lamp', r, 0.04, (x, y, z + 0.04 * facing), axis='z', seg=10)


def louvres(p, x, y, z, w, d, n, mat='paint'):
    """Flat grille on a deck: dark bed with slats across."""
    p.box('tyre', (w, 0.02, d), (x, y, z), bevel=0.0)
    for i in range(n):
        p.box(mat, (w * 0.98, 0.035, d / n * 0.45), (x, y + 0.005, z - d / 2 + d / n * (i + 0.5)), bevel=0.0)


def smoke_pots(p, side, x, y, z, n=3, rows=2):
    p.box('paint', (0.1, 0.18 * rows, 0.17 * n), (side * x, y - 0.05, z), bevel=0.0)
    for i in range(n):
        for j in range(rows):
            zz, yy = z + (i - (n - 1) / 2) * 0.16, y + j * 0.15
            p.tube('dark', [(side * x, yy, zz), (side * (x + 0.18), yy + 0.1, zz + 0.04)], 0.055, seg=6)


def stowage(p, x, y, z, w, h, d, mat='paint'):
    p.box(mat, (w, h, d), (x, y, z), bevel=0.05)
    p.box('metal', (w * 1.02, 0.03, 0.05), (x, y + h * 0.55, z + d * 0.25), bevel=0.0)


def cab(p, x_half, z0, z1, y0, y1, rake=0.15, mat='paint', glass_from=0.5, doors=True):
    """Truck cab between z0 (back) and z1 (front): windscreen, side windows, doors, mirrors."""
    belt = y0 + (y1 - y0) * glass_from
    w = x_half * 2
    p.prism(mat, [(z0, y0), (z1, y0), (z1, belt), (z1 - rake, y1), (z0, y1)], w, bevel=0.07)
    face = lambda y: z1 - rake * (y - belt) / (y1 - belt)
    g0, g1 = belt + 0.07, y1 - 0.14
    for s in (-1, 1):
        cx = s * x_half * 0.5
        p.prism('dark', [(face(g0) - 0.01, g0 - 0.03), (face(g0) + 0.012, g0 - 0.03), (face(g1) + 0.012, g1 + 0.03), (face(g1) - 0.01, g1 + 0.03)], x_half * 0.9, x=cx, bevel=0.0)
        p.prism('glass', [(face(g0), g0), (face(g0) + 0.022, g0), (face(g1) + 0.022, g1), (face(g1), g1)], x_half * 0.8, x=cx, bevel=0.0)
        zc = z1 - rake - (z1 - rake - z0) * 0.45
        wd = min(1.0, (z1 - z0) * 0.55)
        p.box('dark', (0.02, g1 - g0 + 0.06, wd + 0.06), (s * (x_half + 0.004), g0 - 0.03, zc), bevel=0.0)
        p.box('glass', (0.02, g1 - g0, wd), (s * (x_half + 0.012), g0, zc), bevel=0.0)
        if doors:
            for dz in (-wd / 2 - 0.08, wd / 2 + 0.08):
                p.box('dark', (0.02, y1 - y0 - 0.2, 0.025), (s * (x_half + 0.004), y0 + 0.08, zc + dz), bevel=0.0)
            p.box('metal', (0.05, 0.05, 0.18), (s * (x_half + 0.03), belt - 0.14, zc - wd * 0.3), bevel=0.0)
        p.tube('dark', [(s * x_half, belt + 0.1, z1 - 0.1), (s * (x_half + 0.28), belt + 0.2, z1 + 0.02)], 0.018, seg=4)
        p.box('dark', (0.12, 0.36, 0.07), (s * (x_half + 0.3), belt + 0.08, z1 + 0.02), bevel=0.0)


def chassis(p, x, z0, z1, y, mud=True):
    """Two frame rails with cross members and a fuel tank."""
    for s in (-1, 1):
        p.box('dark', (0.14, 0.24, z1 - z0), (s * x, y - 0.24, (z0 + z1) / 2), bevel=0.0)
    n = max(2, int((z1 - z0) / 1.4))
    for i in range(n + 1):
        p.box('dark', (x * 2, 0.1, 0.12), (0, y - 0.2, z0 + (z1 - z0) * i / n), bevel=0.0)
    p.cyl('metal', 0.3, 1.0, (x + 0.42, y - 0.28, (z0 + z1) / 2), axis='z', seg=12, bevel=0.04)


def bumper(p, y, z, w, mat='metal'):
    p.box(mat, (w, 0.24, 0.18), (0, y, z), bevel=0.03)
    for s in (-1, 1):
        p.tube('metal', [(s * w * 0.3, y + 0.18, z + 0.08), (s * w * 0.3, y + 0.14, z + 0.17), (s * w * 0.3, y + 0.04, z + 0.12)], 0.03, seg=5)


def sides(p, mat, size, x, y, z):
    """The same box on both sides (accent markings, skirts)."""
    for s in (-1, 1):
        p.box(mat, size, (s * x, y, z), bevel=0.0)


# ---- aircraft ----------------------------------------------------------------


def oval(w, h, y, n=12, flat=1.0):
    """Cross-section for skin(): half-width w, half-height h, centred at height y; flat < 1 squares it."""
    out = []
    for i in range(n):
        a = i * math.tau / n
        c, s = math.cos(a), math.sin(a)
        out.append((w * math.copysign(abs(c) ** flat, c), y + h * math.copysign(abs(s) ** flat, s)))
    return out


def fuselage(p, mat, stations, n=12, flat=1.0, x=0.0):
    """stations = [(z, half_w, half_h, y), ...] back to front."""
    p.skin(mat, [(z, [(x + px, py) for px, py in oval(w, h, y, n, flat)]) for z, w, h, y in stations])


def wing(p, mat, root, tip, t=0.12, side=None):
    """root / tip = (x, y, z_leading, z_trailing). Mirrored to both sides unless side is given."""
    for s in ((side,) if side else (-1, 1)):
        (x0, y0, l0, t0), (x1, y1, l1, t1) = root, tip
        bottom = [(s * x0, y0 - t / 2, l0), (s * x1, y1 - t * 0.25, l1), (s * x1, y1 - t * 0.25, t1), (s * x0, y0 - t / 2, t0)]
        top = [(s * x0, y0 + t / 2, l0), (s * x1, y1 + t * 0.25, l1), (s * x1, y1 + t * 0.25, t1), (s * x0, y0 + t / 2, t0)]
        p.hexa(mat, bottom, top)


def fin(p, mat, x, y, root, tip, height, cant=0.0, t=0.1):
    """Vertical tail: root / tip = (z_leading, z_trailing); cant leans the top outward (units of x)."""
    (l0, t0), (l1, t1) = root, tip
    bottom = [(x - t / 2, y, l0), (x + t / 2, y, l0), (x + t / 2, y, t0), (x - t / 2, y, t0)]
    top = [(x + cant - t / 4, y + height, l1), (x + cant + t / 4, y + height, l1), (x + cant + t / 4, y + height, t1), (x + cant - t / 4, y + height, t1)]
    p.hexa(mat, bottom, top)


def gear(p, x, z, top, bottom, r, twin=False):
    p.tube('metal', [(x, top, z), (x, bottom + r, z)], r * 0.22, seg=6)
    for dx in ((-r * 0.5, r * 0.5) if twin else (0,)):
        p.cyl('tyre', r, r * 0.6, (x + dx, bottom + r, z), axis='x', seg=10)


def missile(p, x, y, z, length, r, mat='marking'):
    p.cyl(mat, r, length * 0.8, (x, y, z), axis='z', seg=8)
    p.skin(mat, [(z + length * 0.4, oval(r, r, y, 8, 1)), (z + length * 0.56, oval(r * 0.15, r * 0.15, y, 8, 1))] if x == 0 else
           [(z + length * 0.4, [(x + a, b) for a, b in oval(r, r, y, 8)]), (z + length * 0.56, [(x + a, b) for a, b in oval(r * 0.15, r * 0.15, y, 8)])])
    for dz in (-length * 0.36, length * 0.2):
        p.box(mat, (r * 5, 0.02, length * 0.07), (x, y - 0.01, z + dz), bevel=0.0)
        p.box(mat, (0.02, r * 5, length * 0.07), (x, y - r * 2.5, z + dz), bevel=0.0)


def nozzle(p, x, y, z, r, length=0.5):
    p.cyl('metal', r, length, (x, y, z), axis='z', seg=14)
    p.cyl('tyre', r * 0.75, 0.02, (x, y, z - length / 2 - 0.005), axis='z', seg=14)


# ---- ships -------------------------------------------------------------------


def ship_hull(p, stations, keel=-0.9, waterline=-0.25, mat='hull'):
    """stations = [(z, half_beam_at_deck, deck_y), ...] stern to bow. Red below the waterline."""
    upper, lower = [], []
    for z, b, d in stations:
        wb = b * 0.9
        upper.append((z, [(-wb, waterline), (wb, waterline), (b, d), (-b, d)]))
        lower.append((z, [(-wb * 0.5, keel), (wb * 0.5, keel), (wb, waterline), (-wb, waterline)]))
    p.skin(mat, upper)
    p.skin('antifoul', lower)
    for (z0, b0, d0), (z1, b1, d1) in zip(stations, stations[1:]):  # deck plating
        p.hexa('deck', [(-b0 * 0.94, d0, z0), (b0 * 0.94, d0, z0), (b1 * 0.94, d1, z1), (-b1 * 0.94, d1, z1)],
               [(-b0 * 0.94, d0 + 0.04, z0), (b0 * 0.94, d0 + 0.04, z0), (b1 * 0.94, d1 + 0.04, z1), (-b1 * 0.94, d1 + 0.04, z1)])


def rails(p, stations, step=1):
    for s in (-1, 1):
        pts = [(s * b * 0.97, d + 0.3, z) for z, b, d in stations]
        p.tube('hull', pts, 0.018, seg=4)
        for x, y, z in pts[::step]:
            p.box('hull', (0.03, 0.3, 0.03), (x, y - 0.3, z), bevel=0.0)


def block(p, x, y, z, w, h, d, slope=0.1, mat='hull', windows=0):
    """Superstructure block with inward-sloping sides; windows = number of bridge panes on the front."""
    p.loft(mat, [(x - w / 2, z - d / 2), (x + w / 2, z - d / 2), (x + w / 2, z + d / 2), (x - w / 2, z + d / 2)], y,
           [(x - w / 2 + slope, z - d / 2 + slope), (x + w / 2 - slope, z - d / 2 + slope), (x + w / 2 - slope, z + d / 2 - slope), (x - w / 2 + slope, z + d / 2 - slope)], y + h, bevel=0.0)
    if windows:
        pw = (w - 2 * slope) / windows
        for i in range(windows):
            p.box('glass', (pw * 0.75, h * 0.22, 0.04), (x - w / 2 + slope + pw * (i + 0.5), y + h * 0.62, z + d / 2 - slope * 0.7), bevel=0.0)


def mast(p, x, y, z, h, yards=2):
    p.tube('hull', [(x, y, z), (x, y + h, z)], 0.07, seg=6)
    for s in (-1, 1):
        p.tube('hull', [(x + s * 0.4, y, z - 0.35), (x, y + h * 0.6, z)], 0.035, seg=4)
    for i in range(yards):
        yy = y + h * (0.55 + 0.35 * i / max(1, yards - 1))
        p.box('hull', (1.6 - i * 0.5, 0.05, 0.08), (x, yy, z), bevel=0.0)
        for s in (-1, 1):
            p.box('white', (0.1, 0.16, 0.1), (x + s * (0.75 - i * 0.25), yy + 0.05, z), bevel=0.0)
    p.cyl('white', 0.12, 0.16, (x, y + h + 0.06, z), seg=8)


def vls(p, x, y, z, cols, rows, size=0.28):
    """Vertical launch cells set into the deck."""
    p.box('hull', (cols * size + 0.12, 0.06, rows * size + 0.12), (x, y, z), bevel=0.0)
    for i in range(cols):
        for j in range(rows):
            p.box('deck', (size * 0.78, 0.03, size * 0.78), (x + (i - (cols - 1) / 2) * size, y + 0.06, z + (j - (rows - 1) / 2) * size), bevel=0.0)


# ---- buildings ---------------------------------------------------------------

G = 0.0  # ground level inside a building model (Unity: models stand on y = 0)


def slab(p, w, d, mat='concrete'):
    p.box(mat, (w, 0.08, d), (0, G - 0.04, 0), bevel=0.0)
    for k in (-1, 1):  # kerb
        p.box('white', (w, 0.1, 0.14), (0, G - 0.02, k * (d / 2 - 0.07)), bevel=0.0)
        p.box('white', (0.14, 0.1, d - 0.28), (k * (w / 2 - 0.07), G - 0.02, 0), bevel=0.0)


def windows(p, face, x, y, z, n, gap, w=0.55, h=0.65, frame='trim'):
    """Row of n windows. face: '+z', '-z', '+x', '-x' = which way the wall looks."""
    s = 1 if face[0] == '+' else -1
    along_x = face[1] == 'z'
    for i in range(n):
        o = (i - (n - 1) / 2) * gap
        for mat, ww, hh, out, dy in ((frame, w + 0.12, h + 0.12, 0.02, -0.06), ('glass', w, h, 0.05, 0), (frame, 0.04, h, 0.07, 0), ('concrete', w + 0.2, 0.07, 0.07, -0.12)):
            if along_x:
                p.box(mat, (ww, hh, 0.04), (x + o, y + dy, z + s * out), bevel=0.0)
            else:
                p.box(mat, (0.04, hh, ww), (x + s * out, y + dy, z + o), bevel=0.0)


def door(p, x, z, w=0.8, h=1.4, y=G, canopy=True):
    p.box('trim', (w + 0.16, h + 0.1, 0.06), (x, y, z + 0.02), bevel=0.0)
    p.box('metal', (w, h, 0.06), (x, y, z + 0.05), bevel=0.0)
    p.box('dark', (0.05, 0.16, 0.04), (x + w * 0.32, y + h * 0.45, z + 0.1), bevel=0.0)
    if canopy:
        p.box('roof', (w + 0.6, 0.08, 0.5), (x, y + h + 0.18, z + 0.28), bevel=0.0)


def roll_door(p, x, z, w, h, y=G):
    p.box('trim', (w + 0.28, h + 0.18, 0.08), (x, y, z + 0.02), bevel=0.0)
    n = int(h / 0.16)
    for i in range(n):
        p.box('metal', (w, h / n * 0.86, 0.05), (x, y + i * h / n, z + 0.07), bevel=0.0)
    for s in (-1, 1):
        p.box('amber', (0.12, h, 0.06), (x + s * (w / 2 + 0.07), y, z + 0.07), bevel=0.0)


def walls(p, x, z, w, d, h, mat='wall', y=G, plinth=True, cornice=True):
    p.box(mat, (w, h, d), (x, y, z), bevel=0.03)
    if plinth:
        p.box('trim', (w + 0.07, 0.28, d + 0.07), (x, y, z), bevel=0.0)
    if cornice:
        p.box('concrete', (w + 0.1, 0.12, d + 0.1), (x, y + h - 0.08, z), bevel=0.0)


def flat_roof(p, x, y, z, w, d, parapet=0.22, mat='roof'):
    p.box(mat, (w, 0.08, d), (x, y, z), bevel=0.0)
    for s in (-1, 1):
        p.box('concrete', (w + 0.08, parapet, 0.1), (x, y, z + s * d / 2), bevel=0.0)
        p.box('concrete', (0.1, parapet, d + 0.08), (x + s * w / 2, y, z), bevel=0.0)


def gable_roof(p, x, y, z, w, d, h, mat='roof', along='z', over=0.15):
    """Pitched roof with the ridge along z (or x): gable ends, overhanging slopes, ridge cap and seams."""
    if along == 'x':
        with p.rot((x, y, z), yaw=90):
            gable_roof(p, x, y, z, d, w, h, mat, 'z', over)
        return
    end = 'wall' if mat == 'roof' else mat
    p.prism(end, [(z - d / 2, y), (z + d / 2, y), (z + d / 2, y + 0.02), (z - d / 2, y + 0.02)], w, x, bevel=0.0)
    p.skin(end, [(z - d / 2, [(x - w / 2, y), (x + w / 2, y), (x, y + h)]), (z + d / 2, [(x - w / 2, y), (x + w / 2, y), (x, y + h)])])
    t = 0.09
    z0, z1 = z - d / 2 - over, z + d / 2 + over
    for s in (-1, 1):
        ex, ey = x + s * (w / 2 + over), y - over * h / (w / 2)
        low = [(ex, ey, z0), (x, y + h, z0), (x, y + h, z1), (ex, ey, z1)]
        p.hexa(mat, low, [(px, py + t, pz) for px, py, pz in low])
        p.tube('trim', [(ex, ey + t / 2, z0), (ex, ey + t / 2, z1)], 0.05, seg=4)  # gutter
        for zz in (z0, z1):  # bargeboards
            p.tube('trim', [(ex, ey + t, zz), (x, y + h + t, zz)], 0.045, seg=4)
        n = int((z1 - z0) / 0.55)
        if mat == 'roof' and w > 1.2:
            for i in range(1, n):
                zz = z0 + (z1 - z0) * i / n
                p.tube(mat, [(ex, ey + t, zz), (x, y + h + t, zz)], 0.03, seg=3)
    p.box('trim', (0.2, 0.09, z1 - z0), (x, y + h + t - 0.03, z), bevel=0.0)


def hip_roof(p, x, y, z, w, d, h, top=0.4, mat='roof', over=0.2):
    w2, d2 = w / 2 + over, d / 2 + over
    p.loft(mat, [(x - w2, z - d2), (x + w2, z - d2), (x + w2, z + d2), (x - w2, z + d2)], y,
           [(x - w2 * top, z - d2 * top), (x + w2 * top, z - d2 * top), (x + w2 * top, z + d2 * top), (x - w2 * top, z + d2 * top)], y + h, bevel=0.0)


def ac_unit(p, x, y, z, w=0.7):
    p.box('metal', (w, 0.36, w * 0.75), (x, y, z), bevel=0.0)
    p.cyl('tyre', w * 0.24, 0.04, (x, y + 0.38, z), seg=10)


def fence(p, w, d, front=False, h=0.85, y=G):
    ex, ez = w / 2, d / 2
    runs = [((-ex, -ez), (ex, -ez)), ((-ex, -ez), (-ex, ez)), ((ex, -ez), (ex, ez))]
    if front:
        runs.append(((-ex, ez), (ex, ez)))
    for a, c in runs:
        ln = math.dist(a, c)
        n = max(1, int(ln / 1.1))
        for i in range(n + 1):
            p.box('metal', (0.06, h, 0.06), (a[0] + (c[0] - a[0]) * i / n, y, a[1] + (c[1] - a[1]) * i / n), bevel=0.0)
        for yy in (h * 0.15, h):
            p.tube('metal', [(a[0], y + yy, a[1]), (c[0], y + yy, c[1])], 0.022, seg=4)
        t = 0.0
        while t < ln - 0.55:  # diagonal wire
            for u, v in ((t, t + 0.55), (t + 0.55, t)):
                p.tube('metal', [(a[0] + (c[0] - a[0]) * u / ln, y + h * 0.15, a[1] + (c[1] - a[1]) * u / ln),
                                 (a[0] + (c[0] - a[0]) * v / ln, y + h, a[1] + (c[1] - a[1]) * v / ln)], 0.01, seg=3)
            t += 0.45


def bag(p, x, y, z, yaw=0.0, size=(0.62, 0.34, 0.19), mat='sand', variant=0, roll=0.0, seed=0):
    """One burlap sandbag lying with the middle of its underside at (x, y, z): a pillow lofted from 5 sections, flat bottom, pinched tied ends
    (~40 tris). Long axis = local z; yaw turns it. 4 shape variants."""
    L, Wd, H = size
    vr = random.Random(seed * 7 + variant)
    e = (2.6, 2.2, 3.0, 2.4)[variant % 4]
    neck = (0.78, 0.84, 0.70, 0.74)[variant % 4]
    ear = (0.46, 0.34, 0.55, 0.30)[variant % 4]
    ph0 = (math.pi / 6, 0.0, math.pi / 12, math.pi / 4)[variant % 4]
    secs = []
    for t, pr in ((-1.0, 0.16), (-0.7, neck), (0.0, 1.0), (0.7, neck), (1.0, 0.16)):
        ring = []
        for i in range(6):
            ph = ph0 + math.tau * i / 6
            c, sn = math.cos(ph), math.sin(ph)
            c = math.copysign(abs(c) ** (2.0 / e), c)
            sn = math.copysign(abs(sn) ** (2.0 / e), sn)
            j = 1 + vr.uniform(-0.05, 0.05)
            yy = H * (0.5 + 0.5 * sn * pr * j) if sn >= 0 else H * (0.5 + 0.5 * sn * pr * 0.55)
            if pr < 0.2:
                yy = H * ear + sn * 0.012
            yy += H * 0.12 * (abs(t) - 0.35) if abs(t) > 0.35 else 0.0
            ring.append((x + c * Wd / 2 * pr * j, y + max(yy, 0.0)))
        secs.append((z + t * L / 2, ring))
    with p.rot((x, y, z), yaw=yaw, roll=roll):
        p.skin(mat, secs, soft=True)


def sandbags(p, pts, rows=2, y=G, closed=False):
    """Wall of sandbags along a polyline of (x, z): staggered courses of real bags (rows = courses)."""
    path = pts + pts[:1] if closed else pts
    rr = random.Random(len(pts) * 13 + rows)
    for r in range(rows):
        for (x0, z0), (x1, z1) in zip(path, path[1:]):
            ln = math.dist((x0, z0), (x1, z1))
            n = max(1, round(ln / 0.58))
            yaw = math.degrees(math.atan2(x1 - x0, z1 - z0)) + 90
            for i in range(n):
                t = (i + 0.5 + (r % 2) * 0.5) / n
                if t > 1.0:
                    continue
                bx, bz = x0 + (x1 - x0) * t, z0 + (z1 - z0) * t
                bag(p, bx, y + r * 0.165, bz, yaw + rr.uniform(-6, 6), (ln / n * 1.04, 0.34, 0.2 * (0.9 + 0.2 * r / max(1, rows - 1))), rr.choice(('sand', 'sack')), rr.randrange(4), rr.uniform(-3, 3), rr.randrange(99))


def crate(p, x, z, s=0.5, y=G, mat='wood'):
    p.box(mat, (s, s * 0.8, s), (x, y, z), bevel=0.0)
    p.box('dark', (s * 1.03, 0.05, s * 1.03), (x, y + s * 0.38, z), bevel=0.0)


def drum(p, x, z, y=G, mat='paint', r=0.22, h=0.6):
    p.cyl(mat, r, h, (x, y + h / 2, z), seg=10)
    for f in (0.28, 0.72):
        p.cyl('dark', r * 1.05, 0.04, (x, y + h * f, z), seg=10)


def lamp_post(p, x, z, h=2.2, y=G):
    p.tube('metal', [(x, y, z), (x, y + h, z)], 0.045, seg=5)
    p.box('lamp', (0.26, 0.12, 0.26), (x, y + h, z), bevel=0.0)


def dish(p, x, y, z, r, pitch=45, yaw=0, mat='white'):
    """Parabolic antenna on a short stalk, facing up and forward."""
    p.tube('metal', [(x, y - r * 0.7, z), (x, y, z)], r * 0.09, seg=6)
    with p.rot((x, y, z), pitch=-(90 - pitch), yaw=yaw):
        prof = [(0.0, 0.02), (r * 0.08, r * 0.55), (r * 0.28, r), (r * 0.33, r * 0.98), (r * 0.14, r * 0.5), (r * 0.06, 0.02)]
        p.lathe(mat, [(y + h, rr) for h, rr in prof], (x, 0, z), seg=18, axis='y')
        p.tube('metal', [(x, y + r * 0.06, z), (x, y + r * 0.75, z)], r * 0.03, seg=4)
        p.box('dark', (r * 0.14, r * 0.14, r * 0.14), (x, y + r * 0.7, z), bevel=0.0)


def lattice(p, x, z, y0, y1, w0, w1, levels=5, mat='metal', r=0.05):
    """Square steel tower, tapering from half-width w0 to w1."""
    corners = ((-1, -1), (1, -1), (1, 1), (-1, 1))

    def at(i, k):
        t = i / levels
        w = w0 + (w1 - w0) * t
        sx, sz = corners[k % 4]
        return (x + sx * w, y0 + (y1 - y0) * t, z + sz * w)

    for k in range(4):
        p.tube(mat, [at(i, k) for i in range(levels + 1)], r, seg=4)
        for i in range(levels):
            p.tube(mat, [at(i, k), at(i + 1, k + 1)], r * 0.55, seg=3)
            p.tube(mat, [at(i + 1, k), at(i + 1, k + 1)], r * 0.55, seg=3)
