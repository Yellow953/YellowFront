#!/usr/bin/env python3
"""Draws Berlin_plan.png and Moscow_plan.png (top-down dressing plans, 400 m map, 4 px/m) and writes the
layouts as JSON (Tools/Plans/berlin_layout.json, moscow_layout.json) so the Unity dressing can read the same data.
Run: python3 -I Tools/Plans/make_plans.py"""
import json, math, random, os
from PIL import Image, ImageDraw, ImageFont

OUT = os.path.join(os.path.dirname(__file__), "..", "..", "Screenshots", "ArtPass")
HERE = os.path.dirname(__file__)
os.makedirs(OUT, exist_ok=True)
S = 4          # px per metre
W = 1600       # map raster
LEG = 440
F = lambda n: ImageFont.truetype("/System/Library/Fonts/Helvetica.ttc", n)

PLAYER_HQ, ENEMY_HQ = (0, -78), (0, 88)
SUPPLIES = [("Home S", -34, -58, 12, True), ("Home N", 34, 68, 12, True), ("West", -66, 13, 14, False),
            ("East", 66, -9, 14, False), ("Centre", -12, 5, 16, False)]
PLAY = 165


def px(x, z):
    return ((x + 200) * S, (200 - z) * S)


def dist_seg(p, a, b):
    ax, az = a; bx, bz = b; dx, dz = bx - ax, bz - az
    t = max(0, min(1, ((p[0] - ax) * dx + (p[1] - az) * dz) / (dx * dx + dz * dz + 1e-9)))
    return math.hypot(p[0] - (ax + t * dx), p[1] - (az + t * dz))


def dist_line(p, pts):
    return min(dist_seg(p, pts[i], pts[i + 1]) for i in range(len(pts) - 1))


def smooth(pts, n=8):
    """Catmull-Rom through pts, for rivers and village streets."""
    out = []
    P = [pts[0]] + list(pts) + [pts[-1]]
    for i in range(1, len(P) - 2):
        for k in range(n):
            t = k / n
            f = lambda a, b, c, d: 0.5 * ((2 * b) + (-a + c) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (-a + 3 * b - 3 * c + d) * t ** 3)
            out.append((f(P[i - 1][0], P[i][0], P[i + 1][0], P[i + 2][0]), f(P[i - 1][1], P[i][1], P[i + 1][1], P[i + 2][1])))
    out.append(pts[-1])
    return out


def line(d, pts, w_m, col, cap=True):
    q = [px(*p) for p in pts]
    d.line(q, fill=col, width=max(1, int(w_m * S)), joint="curve")
    if cap:
        r = w_m * S / 2
        for x, y in (q[0], q[-1]):
            d.ellipse([x - r, y - r, x + r, y + r], fill=col)


def rect(d, cx, cz, w, h, yaw, fill, outline=None):
    a = math.radians(yaw); c, s = math.cos(a), math.sin(a)
    pts = [(cx + dx * c - dz * s, cz + dx * s + dz * c) for dx, dz in [(-w / 2, -h / 2), (w / 2, -h / 2), (w / 2, h / 2), (-w / 2, h / 2)]]
    d.polygon([px(*p) for p in pts], fill=fill, outline=outline)


def circ(d, x, z, r, fill=None, outline=None, width=1):
    X, Y = px(x, z); R = r * S
    d.ellipse([X - R, Y - R, X + R, Y + R], fill=fill, outline=outline, width=width)


def text(d, x, z, s, size=15, col=(20, 20, 20), anchor="mm", bg=None):
    X, Y = px(x, z)
    if bg:
        bb = d.textbbox((X, Y), s, font=F(size), anchor=anchor)
        d.rectangle([bb[0] - 3, bb[1] - 1, bb[2] + 3, bb[3] + 1], fill=bg)
    d.text((X, Y), s, font=F(size), fill=col, anchor=anchor)


def dashed_rect(d, half, col):
    a, b = px(-half, half), px(half, -half)
    for (x0, y0, x1, y1) in [(a[0], a[1], b[0], a[1]), (b[0], a[1], b[0], b[1]), (b[0], b[1], a[0], b[1]), (a[0], b[1], a[0], a[1])]:
        n = int(math.hypot(x1 - x0, y1 - y0) / 14)
        for i in range(0, n, 2):
            d.line([(x0 + (x1 - x0) * i / n, y0 + (y1 - y0) * i / n), (x0 + (x1 - x0) * (i + 1) / n, y0 + (y1 - y0) * (i + 1) / n)], fill=col, width=2)


def in_poly(p, poly):
    c = False
    for i in range(len(poly)):
        a, b = poly[i], poly[(i + 1) % len(poly)]
        if (a[1] > p[1]) != (b[1] > p[1]) and p[0] < (b[0] - a[0]) * (p[1] - a[1]) / (b[1] - a[1]) + a[0]: c = not c
    return c


def route_table(blocked, label):
    """Dijkstra on a 2 m grid (8 neighbours); blocked(x, z) -> bool. Returns walking distance (m) from each HQ to each supply centre."""
    import heapq
    N = 200
    free = [[not blocked(-200 + (i + .5) * 2, -200 + (j + .5) * 2) for i in range(N)] for j in range(N)]
    cell = lambda x, z: (int((x + 200) // 2), int((z + 200) // 2))

    def nearest_free(x, z):
        i0, j0 = cell(x, z)
        for r in range(0, 12):
            for di in range(-r, r + 1):
                for dj in range(-r, r + 1):
                    i, j = i0 + di, j0 + dj
                    if 0 <= i < N and 0 <= j < N and free[j][i]: return i, j
        return i0, j0

    def dijk(start):
        dist = {start: 0.0}; h = [(0.0, start)]
        while h:
            dd, (i, j) = heapq.heappop(h)
            if dd > dist.get((i, j), 1e9): continue
            for di, dj in ((1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1)):
                a, b = i + di, j + dj
                if 0 <= a < N and 0 <= b < N and free[b][a] and (di == 0 or dj == 0 or (free[j][a] and free[b][i])):
                    nd = dd + (2.0 if di == 0 or dj == 0 else 2.828)
                    if nd < dist.get((a, b), 1e9): dist[(a, b)] = nd; heapq.heappush(h, (nd, (a, b)))
        return dist
    res = {}
    for who, hq in (("player", PLAYER_HQ), ("enemy", ENEMY_HQ)):
        dist = dijk(nearest_free(*hq))
        res[who] = {}
        for name, x, z, r, home in SUPPLIES:
            res[who][name] = round(dist.get(nearest_free(x, z), float("nan")))
    print(label, res)
    return res


def route_lines(res):
    out = ["# Walking distance HQ -> supply (m)", "              player   enemy"]
    for name, *_ in SUPPLIES:
        out.append("%-9s %7s %7s" % (name, res["player"][name], res["enemy"][name]))
    return out


def common(d, base_col, text_col):
    dashed_rect(d, PLAY, text_col)
    for name, x, z, r, home in SUPPLIES:
        circ(d, x, z, r, fill=None, outline=(230, 190, 40), width=3)
        text(d, x, z, name + (" supply" if home else " supply"), 14, (90, 60, 0), bg=(255, 240, 190))
    for (x, z), lab, col in [(PLAYER_HQ, "PLAYER HQ (spawn)", (40, 90, 200)), (ENEMY_HQ, "ENEMY HQ (spawn)", (200, 50, 40))]:
        circ(d, x, z, 38, outline=col, width=4)
        text(d, x, z, lab, 17, col, bg=(255, 255, 255))


def panel(img, title, subtitle, items, stats):
    d = ImageDraw.Draw(img)
    x0 = W + 18; y = 20
    d.text((x0, y), title, font=F(34), fill=(20, 20, 20)); y += 44
    d.text((x0, y), subtitle, font=F(15), fill=(80, 80, 80)); y += 34
    for kind, col, label in items:
        if kind == "box":
            d.rectangle([x0, y, x0 + 26, y + 18], fill=col, outline=(40, 40, 40))
        elif kind == "line":
            d.line([x0, y + 9, x0 + 26, y + 9], fill=col, width=5)
        elif kind == "dot":
            d.ellipse([x0 + 4, y - 1, x0 + 22, y + 17], fill=col, outline=(40, 40, 40))
        elif kind == "ring":
            d.ellipse([x0 + 3, y - 2, x0 + 23, y + 18], outline=col, width=3)
        d.text((x0 + 38, y + 9), label, font=F(14), fill=(30, 30, 30), anchor="lm"); y += 25
    y += 12
    for s in stats:
        d.text((x0, y), s, font=F(15 if not s.startswith("#") else 17), fill=(30, 30, 30)); y += 22 if not s.startswith("#") else 26


# ------------------------------------------------------------------ BERLIN
def berlin():
    rnd = random.Random(1945)
    im = Image.new("RGB", (W + LEG, W), (232, 232, 232))
    d = ImageDraw.Draw(im)
    d.rectangle([0, 0, W, W], fill=(176, 160, 134))                     # rubble-dusted ground
    L = {}

    # --- streets (existing lane structure kept) + new breaks of the grid
    streets = [[(0, -190), (0, 190)], [(-44, -72), (-44, 2), (-44, 60)], [(44, -60), (44, 2), (44, 82)],
               [(-190, 2), (190, 2)], [(-190, -42), (190, -42)], smooth([(-190, 46), (-70, 46), (-46, 52), (-38, 58), (-10, 58), (-2, 52), (8, 46), (190, 46)], 6), [(-45, -72), (0, -72)], [(0, 82), (45, 82)]]
    diagonal = [(-150, -112), (-96, -52), (-56, -26), (-34, -14), (-22, -8)]      # new diagonal avenue ending in the square (Charlottenburger Chaussee)
    diag2 = [(150, 100), (96, 70), (60, 48), (30, 36), (6, 26)]               # short second diagonal in the north-east
    square = (-12, 5, 19)   # kept as the plaza centre / radius for the dressing
    canal = smooth([(-200, -12), (-120, -12), (-80, -12), (-60, -10), (-44, -6), (-28, 1), (-12, 5), (6, 6), (26, 9), (44, 13), (70, 14), (120, 14), (200, 14)], 6)
    bridges = [(-44, -6, 9, 18), (-12, 5, 36, 16), (44, 13, 9, 18)]   # x, z, width, length; the middle one is the bridge plaza
    tiergarten = [(-170, -4), (-96, 0), (-90, 36), (-98, 78), (-100, 126), (-170, 132)]
    reichstag = (-25, 42, 24, 15)
    gate = (0, 40)
    L.update(streets=streets, diagonals=[diagonal, diag2], square=square, canal=canal, bridges=bridges, tiergarten=tiergarten, reichstag=reichstag, gate=gate)

    d.polygon([px(*p) for p in tiergarten], fill=(138, 156, 106))
    for s in streets + [diagonal, diag2]:
        line(d, s, 16 if s in (streets[0], diagonal) else 13, (150, 140, 124))     # pavements
        line(d, s, 7.4, (104, 100, 96))                                           # carriageway
    rect(d, -12, 5, 38, 34, 0, (150, 140, 124), (104, 100, 96))
    rect(d, -12, 5, 33, 29, 0, (124, 120, 108))
    line(d, canal, 11, (92, 118, 140), cap=False)
    line(d, canal, 11.5, (92, 118, 140), cap=False)
    for bx, bz, bw, bl in bridges:
        rect(d, bx, bz, bw + 6, bl, 0, (150, 140, 124)); rect(d, bx, bz, bw, bl, 0, (124, 120, 108) if bw > 20 else (104, 100, 96))
    # tram tracks (z=-42 east-west, x=0 avenue south of the canal) and wire poles
    trams = [[(-190, -43.2), (190, -43.2)], [(-1.6, -190), (-1.6, 80)]]
    poles = []
    for t in trams:
        line(d, t, 0.9, (40, 40, 40), cap=False)
        a, b = t[0], t[1]; n = int(math.hypot(b[0] - a[0], b[1] - a[1]) / 24)
        for i in range(n + 1):
            p = (a[0] + (b[0] - a[0]) * i / n, a[1] + (b[1] - a[1]) * i / n)
            if max(abs(p[0]), abs(p[1])) <= PLAY + 10 and (abs(p[1] - 5) > 20 or abs(p[0] + 12) > 22 or abs(p[0]) > 30):
                poles.append(p); circ(d, p[0], p[1], 1.0, fill=(20, 20, 20))
    L.update(trams=trams, wirePoles=poles)

    # --- rubble mountains used as lane shapers (partly block side streets)
    rubble = [(-86, 2, 9), (-24, -42, 7), (24, -42, 6), (84, -42, 8), (-120, 46, 8), (96, 46, 9), (88, 2, 7), (44, 62, 6), (-44, -58, 6), (60, -42, 6)]
    for x, z, r in rubble:
        circ(d, x, z, r, fill=(120, 96, 78), outline=(84, 62, 48), width=2)
        for _ in range(7):
            circ(d, x + rnd.uniform(-r, r) * .6, z + rnd.uniform(-r, r) * .6, 1.2, fill=(150, 124, 100))
    L["rubbleMountains"] = rubble

    # --- building blocks on the existing column/row grid
    cols = [-140, -122, -104, -86, -66, -29, -15, 15, 29, 66, 86, 104, 122, 140]
    rows = [-134, -112, -94, -57, -27, -13, 17, 31, 61, 76, 104, 126]
    cand = []
    for z in rows:
        for x in cols:
            w, h = rnd.choice([(14, 10), (12, 10), (18, 10), (13, 10), (15, 10)])
            p = (x, z)
            if dist_line(p, canal) < 13: continue
            if any(dist_line(p, s) < 11 for s in streets + [diagonal, diag2]): continue
            if abs(x + 12) < 36 and abs(z - 5) < 32: continue
            if math.hypot(x - PLAYER_HQ[0], z - PLAYER_HQ[1]) < 46 or math.hypot(x - ENEMY_HQ[0], z - ENEMY_HQ[1]) < 46: continue
            if any(math.hypot(x - sx, z - sz) < sr + 12 for _, sx, sz, sr, _ in SUPPLIES): continue
            if any(math.hypot(x - rx, z - rz) < rr + 8 for rx, rz, rr in rubble): continue
            if abs(x - reichstag[0]) < 26 and abs(z - reichstag[1]) < 16: continue
            if abs(x - gate[0]) < 20 and abs(z - gate[1]) < 14: continue
            if Image.new("L", (1, 1)) and False: pass
            cand.append((x + rnd.uniform(-1.5, 1.5), z + rnd.uniform(-1.5, 1.5), w, h, rnd.choice([0, 0, 180])))
    # Tiergarten swallows buildings
    def in_poly(p, poly):
        c = False
        for i in range(len(poly)):
            a, b = poly[i], poly[(i + 1) % len(poly)]
            if (a[1] > p[1]) != (b[1] > p[1]) and p[0] < (b[0] - a[0]) * (p[1] - a[1]) / (b[1] - a[1]) + a[0]: c = not c
        return c
    cand = [c for c in cand if not in_poly((c[0], c[1]), tiergarten)]
    lane_x = [-44, 0, 44]
    near_lane = lambda c: min(abs(c[0] - lx) for lx in lane_x) < 24 and abs(c[1]) < 130
    n = len(cand)
    n_int, n_dam = round(n * .10), round(n * .20)
    # intact: far from the lanes (sightline rule), furthest rows first, away from the canal
    far = sorted([c for c in cand if not near_lane(c)], key=lambda c: -(abs(c[1]) + rnd.uniform(0, 40)))
    state = {}
    for c in far[:n_int]: state[id(c)] = "intact"
    rest = [c for c in cand if id(c) not in state]
    rest.sort(key=lambda c: (near_lane(c), rnd.random()))               # lane-adjacent ones last -> they stay ruined
    for c in rest[:n_dam]: state[id(c)] = "damaged"
    for c in cand:
        if id(c) not in state: state[id(c)] = "shell" if rnd.random() < .55 else "collapsed"
    cols_s = {"intact": (84, 128, 84), "damaged": (226, 196, 70), "shell": (214, 120, 52), "collapsed": (140, 62, 48)}
    blds = []
    for c in cand:
        st = state[id(c)]
        rect(d, c[0], c[1], c[2], c[3], c[4], cols_s[st], (50, 40, 30))
        blds.append(dict(x=round(c[0], 1), z=round(c[1], 1), w=c[2], d=c[3], yaw=c[4], state=st))
    L["buildings"] = blds

    # --- landmarks
    rect(d, reichstag[0], reichstag[1], reichstag[2], reichstag[3], 0, (232, 228, 212), (30, 30, 30))
    text(d, reichstag[0], reichstag[1], "REICHSTAG", 15, (20, 20, 20))
    for dx in (-5.5, 5.5): rect(d, gate[0] + dx, gate[1], 2.2, 5, 0, (232, 228, 212), (30, 30, 30))
    rect(d, gate[0], gate[1], 14, 3.4, 0, (232, 228, 212), (30, 30, 30))
    text(d, 22, 40, "BRANDENBURG GATE", 14, (20, 20, 20), anchor="lm", bg=(255, 255, 255))
    flak = (170, 135)
    rect(d, flak[0], flak[1], 38, 38, 0, (90, 90, 96), (20, 20, 20)); text(d, flak[0], flak[1], "FLAK\nTOWER", 14, (240, 240, 240))
    L["flakTower"] = flak
    text(d, -36, 15, "BRIDGE PLAZA", 13, (20, 20, 20), bg=(255, 255, 255))
    text(d, -150, -22, "LANDWEHR CANAL (impassable)", 15, (255, 255, 255), bg=(60, 90, 120))
    text(d, -130, 100, "TIERGARTEN EDGE\nshattered trees, stumps", 15, (30, 50, 20), bg=(220, 232, 200))

    # --- barricades, U-Bahn, wrecks, craters
    bar = [(0, -42, "tram"), (-44, -42, "rubble"), (44, -42, "at"), (-44, 46, "tram"), (0, 47, "rubble"), (44, 46, "at"),
           (-44, -18, "rubble"), (-44, 4, "rubble"), (-12, -16, "tram"), (-12, 26, "tram"), (44, 2, "at"), (44, 24, "at"),
           (-44, -66, "at"), (44, -52, "rubble"), (0, 70, "tram"), (0, -66, "at")]
    for x, z, k in bar:
        col = {"tram": (190, 40, 40), "rubble": (110, 80, 60), "at": (50, 50, 50)}[k]
        rect(d, x, z, 9, 2.6, 0 if k != "at" else 0, col, (0, 0, 0))
    L["barricades"] = [dict(x=x, z=z, kind=k) for x, z, k in bar]
    ub = [(-27, -49), (17, -35), (-62, 26), (62, 52), (14, 62)]
    for x, z in ub:
        rect(d, x, z, 5, 4, 0, (30, 110, 70), (0, 0, 0)); text(d, x + 4, z, "U", 14, (20, 70, 40), anchor="lm")
    L["ubahn"] = ub
    wr = [(-9, -30, "tank"), (9, 32, "tank"), (-36, -42, "tank"), (36, 52, "truck"), (38, -34, "truck"), (56, 2, "tank"), (-44, 30, "tram"), (30, -8, "tram"), (44, -26, "tram")]
    for x, z, k in wr: circ(d, x, z, 3, fill=(30, 30, 30), outline=(200, 80, 20), width=2)
    L["wrecks"] = wr
    cr = [(-18, -26), (14, -52), (26, 18), (-30, 34), (8, -12), (-12, 50), (52, -18), (-56, 20), (20, 60), (-22, -60), (34, -34), (-52, -30), (0, -30), (-8, 22), (12, 34), (-34, -8), (54, 30), (-14, -44), (4, 66), (-40, 56), (38, 4), (-3, 4)]
    for x, z in cr: circ(d, x, z, 3, fill=(70, 56, 44), outline=(40, 30, 24), width=1)
    L["craters"] = cr
    # shattered trees / stumps in the Tiergarten and tree-lined street stumps
    stumps = []
    for _ in range(90):
        p = (rnd.uniform(-168, -92), rnd.uniform(-2, 130))
        if in_poly(p, tiergarten): stumps.append(p); circ(d, p[0], p[1], 1.3, fill=(70, 50, 30))
    for _ in range(26):
        p = (rnd.uniform(-9, 9), rnd.uniform(-170, 170))
        if abs(p[0]) > 6.5 and dist_line(p, canal) > 9: stumps.append(p); circ(d, p[0], p[1], 1.1, fill=(70, 50, 30))
    L["stumps"] = stumps
    # fires / smoke columns (outside the play area)
    smoke = [(-230, 120), (-250, -70), (230, 40), (250, -150), (-120, 245), (110, 250), (-150, -240), (170, -235)]
    L["smokeColumns"] = smoke

    common(d, None, (60, 60, 60))
    # lane labels
    for lx, nm in [(-44, "WEST LANE"), (0, "CENTRE LANE"), (44, "EAST LANE")]:
        text(d, lx, -108, nm, 14, (60, 60, 60), bg=(240, 236, 225))
    L["lanes"] = [dict(x=lx) for lx in lane_x]

    def b_blocked(x, z):
        if abs(x) > 195 or abs(z) > 195: return True
        if dist_line((x, z), canal) < 5.5 and not any(abs(x - bx) <= bw / 2 and abs(z - bz) <= bl / 2 for bx, bz, bw, bl in bridges): return True
        for b in blds:
            hw, hd = (b["w"] / 2 + 1, b["d"] / 2 + 1)
            if abs(x - b["x"]) < hw and abs(z - b["z"]) < hd: return True
        if abs(x - reichstag[0]) < reichstag[2] / 2 + 1 and abs(z - reichstag[1]) < reichstag[3] / 2 + 1: return True
        if abs(x - flak[0]) < 20 and abs(z - flak[1]) < 20: return True
        if any(abs(x - gate[0] - dx) < 1.5 and abs(z - gate[1]) < 3 for dx in (-5.5, 5.5)): return True
        return any(math.hypot(x - rx, z - rz) < rr * .85 for rx, rz, rr in rubble)
    routes = route_table(b_blocked, "berlin"); L["routes"] = routes
    cnt = {k: sum(1 for b in blds if b["state"] == k) for k in cols_s}
    tot = len(blds)
    ruined = cnt["shell"] + cnt["collapsed"]
    panel(im, "BERLIN  -  plan", "April 1945 | 400 m map | dashed = play area | N up",
          [("box", cols_s["intact"], "building: intact"), ("box", cols_s["damaged"], "building: damaged (roof burnt, holes)"),
           ("box", cols_s["shell"], "building: shell (facade only)"), ("box", cols_s["collapsed"], "building: collapsed (rubble + wall stub)"),
           ("dot", (120, 96, 78), "rubble mountain (lane shaper)"), ("box", (190, 40, 40), "barricade: tram car"), ("box", (110, 80, 60), "barricade: rubble"),
           ("box", (50, 50, 50), "barricade: anti-tank obstacles"), ("box", (30, 110, 70), "U-Bahn entrance"), ("line", (40, 40, 40), "tram track + wire poles"),
           ("dot", (30, 30, 30), "burnt wreck"), ("dot", (70, 56, 44), "crater"), ("dot", (70, 50, 30), "shattered tree / stump"),
           ("box", (92, 118, 140), "Landwehr Canal (3 bridges, centre = plaza)"), ("ring", (230, 190, 40), "supply / resource point")],
          ["# Buildings: %d blocks" % tot,
           "intact   %2d  (%d%%)" % (cnt["intact"], round(100 * cnt["intact"] / tot)),
           "damaged  %2d  (%d%%)" % (cnt["damaged"], round(100 * cnt["damaged"] / tot)),
           "shell    %2d  (%d%%)" % (cnt["shell"], round(100 * cnt["shell"] / tot)),
           "collapsed %2d (%d%%)" % (cnt["collapsed"], round(100 * cnt["collapsed"] / tot)),
           "ruined + shell + collapsed = %d%%" % round(100 * ruined / tot), "",
           "# Layout changes vs today", "diagonal avenue SW + NE diagonal to plaza",
           "canal re-routed: 3 lane bridges, centre = plaza", "rubble mountains narrow 10 side streets",
           "13 barricades at intersections + bridgeheads", "no intact block within 24 m of a lane",
           "Reichstag N of plaza, clear of ring + lanes", "flak tower on the NE map edge", "",
           "# Unchanged", "HQ spawns, 5 supply points, 3 lanes,", "street grid endpoints, base yards", ""] + route_lines(routes))
    im.save(os.path.join(OUT, "Berlin_plan.png"))
    json.dump(L, open(os.path.join(HERE, "berlin_layout.json"), "w"), indent=1)
    return cnt, tot


# ------------------------------------------------------------------ MOSCOW
def moscow():
    rnd = random.Random(1941)
    im = Image.new("RGB", (W + LEG, W), (232, 232, 232))
    d = ImageDraw.Draw(im)
    d.rectangle([0, 0, W, W], fill=(232, 238, 244))                      # snow
    L = {}
    # gentle terrain: faint rolling shading
    for _ in range(40):
        circ(d, rnd.uniform(-190, 190), rnd.uniform(-190, 190), rnd.uniform(14, 34), fill=(222, 230, 240))

    river = smooth([(-200, -26), (-120, -30), (-60, -33), (0, -30), (50, -36), (110, -38), (200, -33)], 6)
    rx = lambda x: min(river, key=lambda q: abs(q[0] - x))[1]
    crossings = [dict(kind="ford / ice ramp", x=-48, z=round(rx(-48), 1)), dict(kind="wooden bridge", x=-3, z=round(rx(-3), 1)), dict(kind="collapsed bridge", x=46, z=round(rx(46), 1))]
    L["riverCrossings"] = crossings
    rail = [(-200, 46), (-120, 44), (-60, 42), (20, 41), (100, 43), (200, 46)]   # embankment: 8 m south of the enemy yard edge (yard ring r38 -> z 50)
    L.update(river=river, railway=rail)
    # forests: birch (pale) and spruce (dark) belts and groves
    spruce = [[(-200, -200), (-150, -190), (-110, -140), (-130, -90), (-200, -80)],        # SW edge
              [(200, -200), (140, -190), (90, -150), (70, -105), (110, -100), (200, -90)], # SE
              [(-200, 100), (-140, 92), (-90, 112), (-70, 150), (-110, 200), (-200, 200)], # NW belt
              [(60, 130), (110, 120), (160, 150), (150, 200), (60, 200)]]                  # N edge, east
    birch = [[(-60, 120), (-30, 124), (-20, 150), (-60, 156)], [(170, 40), (200, 36), (200, 110), (170, 100)], [(-12, -58), (6, -56), (8, -44), (-10, -42)],
             [(26, 4), (42, 6), (40, 18), (24, 16)], [(-130, -60), (-106, -64), (-100, -40), (-128, -36)]]
    for poly in spruce: d.polygon([px(*p) for p in poly], fill=(58, 82, 70))
    for poly in birch: d.polygon([px(*p) for p in poly], fill=(176, 190, 168), outline=(120, 140, 120))
    L.update(spruce=spruce, birch=birch)
    line(d, river, 17, (166, 188, 206), cap=False)                       # frozen river, walkable
    line(d, river, 12, (186, 204, 218), cap=False)

    # tracks (packed snow, same lanes as before)
    tracks = [[(0, -78), (-6, -50), (-3, -30), (4, 10), (-3, 50), (0, 88)], [(-44, -72), (-48, -30), (-42, 20), (-44, 60)], [(44, -60), (46, -30), (42, 20), (44, 82)],
              [(-190, 2), (-100, -2), (-44, 6), (0, 4), (44, 6), (100, 0), (190, 4)], [(-190, -62), (-100, -60), (0, -62), (100, -60), (190, -64)],
              [(-45, -72), (0, -72)], [(0, 82), (45, 82)]]
    for t in tracks:
        line(d, smooth(t, 6) if len(t) > 2 else t, 5.4, (206, 210, 214)); line(d, smooth(t, 6) if len(t) > 2 else t, 2.6, (150, 140, 128))
    L["tracks"] = tracks
    # steep snowy banks: hatching along both edges, open only at the 3 crossings (one per lane, mirroring the railway's 3 level crossings)
    for sgn in (-1, 1):
        for i in range(0, len(river) - 1):
            a = river[i]
            if any(abs(a[0] - c["x"]) < 7 for c in crossings): continue
            if int(a[0]) % 3: continue
            circ(d, a[0], a[1] + sgn * 10.5, 1.1, fill=(250, 252, 255), outline=(120, 140, 160))
    for c in crossings:
        x, z = c["x"], c["z"]
        if c["kind"] == "wooden bridge": rect(d, x, z, 7, 26, 0, (120, 86, 56), (60, 40, 20))
        elif c["kind"] == "collapsed bridge":
            rect(d, x, z + 8, 7, 9, 0, (120, 86, 56), (60, 40, 20)); rect(d, x, z - 8, 7, 9, 0, (120, 86, 56), (60, 40, 20)); rect(d, x + 1, z, 6, 3, 25, (70, 50, 40), (20, 10, 0))
        else:
            rect(d, x, z, 9, 26, 0, (238, 244, 250), (120, 140, 160))
        text(d, x + 11, z + 15, c["kind"], 12, (60, 60, 60), bg=(236, 242, 248), anchor="lm")
    L["woodenBridge"] = (-3, rx(-3))

    # railway embankment, halt, level crossings
    line(d, rail, 8, (172, 160, 146), cap=False); line(d, rail, 1.4, (50, 50, 50), cap=False)
    halt = (-26, 41)
    rect(d, halt[0], halt[1] + 6, 26, 3, 0, (150, 120, 90), (40, 30, 20)); rect(d, halt[0] - 4, halt[1] - 7, 9, 6, 0, (170, 100, 70), (40, 30, 20))
    text(d, halt[0], halt[1] + 14, "halt", 13, (60, 40, 20), bg=(236, 242, 248))
    L["halt"] = halt
    xings = [(-44, 42.4), (-3, 41.2), (44, 41.6)]   # one level crossing per lane, no other way over the embankment
    for t in xings:
        rect(d, t[0], t[1], 8, 8, 0, (235, 235, 150), (60, 60, 20))
    L["levelCrossings"] = xings

    # village (west): street through the West supply, 18 izbas, wooden church, wells, banyas
    vstreet = smooth([(-132, -14), (-112, -2), (-92, 8), (-76, 24), (-72, 36)], 10)
    line(d, vstreet, 5, (206, 210, 214)); line(d, vstreet, 2.4, (150, 140, 128)); L["villageStreet"] = vstreet
    izbas = []
    for i in range(0, len(vstreet) - 1):
        a, b = vstreet[i], vstreet[i + 1]
        dx, dz = b[0] - a[0], b[1] - a[1]; ln = math.hypot(dx, dz) or 1
        for s in (-1, 1):
            if rnd.random() < .15 or len(izbas) >= 11: continue
            off = rnd.uniform(8.5, 11.5) * s
            x = a[0] + (-dz / ln) * off + rnd.uniform(-2, 2); z = a[1] + (dx / ln) * off + rnd.uniform(-2, 2)
            if math.hypot(x + 66, z - 13) < 21 or math.hypot(x - (-84), z - 30) < 12: continue
            if any(math.hypot(x - h["x"], z - h["z"]) < 10 for h in izbas): continue
            st = rnd.choices(["intact", "damaged", "burnt"], [.4, .35, .25])[0]
            izbas.append(dict(x=round(x, 1), z=round(z, 1), w=rnd.choice([7, 9, 12]), d=6.5, yaw=round(math.degrees(math.atan2(dz, dx)), 0), state=st))
    ic = {"intact": (150, 100, 56), "damaged": (170, 120, 50), "burnt": (50, 40, 36)}
    for h in izbas: rect(d, h["x"], h["z"], h["w"], h["d"], h["yaw"], ic[h["state"]], (30, 20, 10))
    L["izbas"] = izbas
    church = (-84, 30); circ(d, church[0], church[1], 6, fill=(150, 100, 56), outline=(30, 20, 10), width=2); circ(d, church[0], church[1], 2.4, fill=(200, 190, 90), outline=(60, 50, 10), width=1)
    text(d, church[0], church[1] + 11, "wooden church", 13, (60, 40, 20), bg=(236, 242, 248))
    L["church"] = church
    wells = [(-90, 2), (-66, 36)]; banyas = [(-100, -8), (-84, 52), (-58, 22)]
    for x, z in wells: circ(d, x, z, 1.6, fill=(80, 80, 110), outline=(0, 0, 0))
    for x, z in banyas: rect(d, x, z, 4, 4, 20, (110, 80, 60), (0, 0, 0))
    L.update(wells=wells, banyas=banyas)
    text(d, -118, 24, "VILLAGE\nlog izbas", 15, (80, 50, 20), bg=(236, 242, 248))

    # city edge (east): factory with chimney, 2-3 storey brick/plaster buildings
    factory = (104, 14, 34, 14)
    rect(d, *factory[:4], 0, (140, 78, 60), (30, 20, 16)); circ(d, 124, 24, 2.4, fill=(70, 50, 46), outline=(0, 0, 0))
    text(d, 104, 14, "BRICK FACTORY", 13, (255, 240, 230)); text(d, 128, 24, "chimney", 12, (60, 40, 30), anchor="lm")
    edge = [(92, -10, 14, 10, 0, "damaged"), (122, -6, 16, 10, 0, "damaged"), (134, 36, 14, 10, 90, "shell"), (98, 40, 14, 10, 0, "damaged"), (150, 6, 14, 10, 0, "intact"),
            (150, 60, 16, 10, 0, "damaged"), (130, -28, 14, 10, 0, "shell")]
    for x, z, w, h, yaw, st in edge:
        rect(d, x, z, w, h, yaw, {"damaged": (190, 120, 96), "shell": (120, 70, 60), "intact": (200, 150, 120)}[st], (30, 20, 16))
    L["factory"] = factory; L["cityEdge"] = edge
    text(d, 148, -45, "CITY EDGE\nbrick / plaster", 15, (90, 40, 30), bg=(236, 242, 248))

    # defences (Soviet lines north of the river, German start line south): trenches with snow parapets, bunkers, hedgehogs, wire
    trench = smooth([(-48, 24), (-34, 28), (-18, 22), (0, 26), (16, 20), (34, 26), (52, 20), (70, 26)], 6)
    trench2 = smooth([(-70, -48), (-50, -52), (-30, -46), (-14, -52)], 6)
    line(d, trench, 3.6, (250, 252, 255)); line(d, trench, 1.4, (60, 46, 38))
    line(d, trench2, 3.6, (250, 252, 255)); line(d, trench2, 1.4, (60, 46, 38))
    wire = [[(-44, 33), (-20, 33), (30, 32), (80, 33)]]
    for w in wire: line(d, w, 0.8, (60, 60, 60), cap=False)
    bunkers = [(-40, 26), (-6, 24), (30, 24), (62, 24), (-34, -48)]
    for x, z in bunkers: rect(d, x, z, 6, 5, 0, (96, 70, 46), (20, 10, 0))
    hedge = []
    for cx, cz in [(-44, -22), (0, -22), (44, -22), (-44, 14), (0, 14), (44, 14), (0, 62)]:
        for i in range(-2, 3):
            p = (cx + i * 3.6, cz + rnd.uniform(-.8, .8)); hedge.append(p); circ(d, p[0], p[1], 1.2, fill=(40, 40, 40))
    guns = [(-24, 6), (22, 12), (-62, -8), (58, 6)]
    for x, z in guns: circ(d, x, z, 2.4, fill=(70, 80, 60), outline=(0, 0, 0))
    wr = [(-9, -32), (8, 38), (38, -38), (-38, 40), (-58, -42)]
    for x, z in wr: circ(d, x, z, 3, fill=(30, 30, 30), outline=(200, 80, 20), width=2)
    L.update(trench=[trench, trench2], wire=wire, bunkers=bunkers, hedgehogs=hedge, abandonedGuns=guns, wrecks=wr)
    # dark earth: tank tracks and craters cut through the snow
    for pts in [[(-30, -20), (-10, 0), (10, 8), (30, 20)], [(60, 10), (30, 6), (10, 12)], [(-80, 40), (-50, 12), (-30, -4)]]:
        line(d, smooth(pts, 6), 1.8, (96, 84, 72), cap=False)
    cr = [(-18, -26), (14, -52), (26, 18), (-30, 34), (8, -12), (-12, 50), (52, -18), (-56, 20), (20, 60), (-22, -60), (34, -34), (-52, -30)]
    for x, z in cr: circ(d, x, z, 3, fill=(80, 68, 58), outline=(50, 40, 34))
    L["craters"] = cr
    # fences, drifts
    for a, b in [((-96, 44), (-56, 54)), ((-114, 10), (-100, 40)), ((-70, -12), (-52, -4))]:
        line(d, [a, b], 0.6, (90, 60, 40), cap=False)

    common(d, None, (70, 70, 70))
    for lx, nm in [(-44, "WEST LANE"), (0, "CENTRE LANE"), (44, "EAST LANE")]:
        text(d, lx, -110, nm, 14, (60, 60, 60), bg=(240, 244, 248))
    L["lanes"] = [dict(x=lx) for lx in (-44, 0, 44)]

    def m_blocked(x, z):
        if abs(x) > 195 or abs(z) > 195: return True
        if dist_line((x, z), river) < 9.5 and not any(abs(x - c["x"]) <= 5 for c in crossings): return True
        if dist_line((x, z), rail) < 5 and not any(abs(x - cx) <= 4 and abs(z - cz) <= 6 for cx, cz in xings): return True
        for h in izbas:
            if abs(x - h["x"]) < h["w"] / 2 + 1.5 and abs(z - h["z"]) < h["w"] / 2 + 1.5: return True
        if abs(x - factory[0]) < factory[2] / 2 + 1 and abs(z - factory[1]) < factory[3] / 2 + 1: return True
        if any(abs(x - e[0]) < e[2] / 2 + 1 and abs(z - e[1]) < e[3] / 2 + 1 for e in edge): return True
        if math.hypot(x - church[0], z - church[1]) < 7: return True
        if any(abs(x - bx) < 4 and abs(z - bz) < 3.5 for bx, bz in bunkers): return True
        return any(in_poly((x, z), poly) for poly in spruce)
    routes = route_table(m_blocked, "moscow"); L["routes"] = routes
    cnt = {s: sum(1 for h in izbas if h["state"] == s) for s in ic}
    panel(im, "MOSCOW  -  plan", "Dec 1941, outskirts | 400 m map | dashed = play area | N up",
          [("box", (232, 238, 244), "snow field (gentle rolls, tracks in dark earth)"), ("box", (186, 204, 218), "frozen river, steep banks, 3 crossings"),
           ("box", (58, 82, 70), "spruce forest edge"), ("box", (176, 190, 168), "birch grove"), ("line", (172, 160, 146), "railway embankment, 3 level crossings"),
           ("box", ic["intact"], "izba: intact"), ("box", ic["damaged"], "izba: damaged"), ("box", ic["burnt"], "izba: burnt"),
           ("box", (140, 78, 60), "brick factory + chimney (city edge)"), ("box", (190, 120, 96), "2-3 storey brick/plaster, damaged"),
           ("line", (60, 46, 38), "trench with snow parapet"), ("box", (96, 70, 46), "log bunker"), ("dot", (40, 40, 40), "anti-tank hedgehog"),
           ("line", (60, 60, 60), "barbed wire"), ("dot", (70, 80, 60), "abandoned AT gun"), ("dot", (30, 30, 30), "burnt wreck"), ("ring", (230, 190, 40), "supply / resource point")],
          ["# Content", "%d izbas: %d intact, %d damaged, %d burnt" % (len(izbas), cnt["intact"], cnt["damaged"], cnt["burnt"]),
           "1 wooden church, 2 wells, 3 banyas", "1 factory + 7 city-edge buildings", "2 trench lines, 5 bunkers, 35 hedgehogs", "",
           "# Removed from today's Moscow", "St Basil's, Berlin tenements (flat roofs,", "water tanks), advertising columns,", "city-square layout", "",
           "# Unchanged", "HQ spawns, 5 supply points, 3 lanes", "(tracks follow the same lane lines),", "base yards", "", "# Barriers: railway 3 level crossings,", "river 3 crossings (bridge, ford, collapsed)", ""] + route_lines(routes))
    im.save(os.path.join(OUT, "Moscow_plan.png"))
    json.dump(L, open(os.path.join(HERE, "moscow_layout.json"), "w"), indent=1)


if __name__ == "__main__":
    print(berlin()); moscow()
