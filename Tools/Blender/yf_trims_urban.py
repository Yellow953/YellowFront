"""Berlin textures for the building / street kit: Urban_Trim sheet (details, interior finishes) + tiling stucco, brick, roofs, setts, paving.
python3 Tools/Blender/yf_trims_urban.py      -> Tools/Blender/staging/tex/ (copied into Assets/_Project/Textures/Buildings on import approval)
Same conventions as yf_trims.py: trim sheet 2048 px with U-tiling strips (json = V ranges), maps _A albedo, _N normal, _M (R metal, G cavity, B wear, A smooth);
tiles are 1024 px seamless, albedo + normal."""
import json
import math
import os

import numpy as np

import yf_trims as yt
from yf_trims import Layer, col, fbm, vnoise, grain, hexc, mix, blur, normal_from_height

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, 'staging', 'tex')
os.makedirs(OUT, exist_ok=True)
yt.OUT = OUT
S = 1024


def bc(c, shape):
    return np.broadcast_to(hexc(c), shape + (3,)).copy()


# ------------------------------------------------------------------ strips (width yt.W = 2048)
def wallpaper(h, base, accent, pattern, seed):
    W = yt.W
    n = fbm(h, W, 6, 4, seed)
    rgb = bc(base, (h, W))
    xs = np.arange(W)[None, :]; ys = np.arange(h)[:, None]
    if pattern == 'stripe':
        m = ((xs % 48) < 14).astype(np.float32) * np.ones((h, 1), np.float32)
    elif pattern == 'dots':
        m = ((((xs % 64) - 32) ** 2 + ((ys % 64) - 32) ** 2) < 90).astype(np.float32)
    else:   # lattice
        m = (((xs + ys) % 64 < 6) | ((xs - ys) % 64 < 6)).astype(np.float32)
    rgb = mix(rgb, bc(accent, (h, W)), m * 0.7)
    damp = np.clip((fbm(h, W, 3, 5, seed + 2) - 0.55) * 3, 0, 1)
    rgb = mix(rgb, bc(0x5d5240, (h, W)), damp * 0.55)
    peel = np.clip((fbm(h, W, 9, 4, seed + 3) - 0.68) * 5, 0, 1)
    rgb = mix(rgb, bc(0x8d8470, (h, W)), peel * 0.8)
    rgb = rgb * (0.85 + 0.3 * n[..., None])
    return Layer(rgb, 0.1 * n - 0.15 * peel, 0.05, nstrength=3)


def kitchen_tile(h):
    W = yt.W
    xs = np.arange(W)[None, :]; ys = np.arange(h)[:, None]
    grout = (((xs % 60) < 3) | ((ys % 60) < 3)).astype(np.float32)
    n = fbm(h, W, 8, 4, 701)
    rgb = mix(bc(0xe6e4da, (h, W)), bc(0xb9c3c9, (h, W)), (np.clip(n - 0.45, 0, 1) * 1.5)[..., None][..., 0])
    rgb = mix(rgb, bc(0x6e6a5c, (h, W)), grout * 0.8)
    chip = np.clip((fbm(h, W, 12, 4, 702) - 0.7) * 5, 0, 1)
    rgb = mix(rgb, bc(0x8d8a7d, (h, W)), chip * 0.8)
    return Layer(rgb, -0.4 * grout - 0.2 * chip, 0.55, nstrength=5)


def plaster_int(h):
    W = yt.W
    n = fbm(h, W, 5, 5, 711); g = grain('plaster', h, W)
    rgb = col(0xcfc6ac, 0xa89d83, np.clip(0.6 * n + 0.4 * g + 0.2, 0, 1))
    damp = np.clip((fbm(h, W, 3, 5, 712) - 0.55) * 3, 0, 1)
    rgb = mix(rgb, bc(0x5a5042, (h, W)), damp * 0.5)
    soot = np.clip((fbm(h, W, 4, 5, 713) - 0.5) * 2.2, 0, 1)
    rgb = mix(rgb, bc(0x1c1916, (h, W)), soot * 0.55)
    return Layer(rgb, 0.3 * g + 0.2 * n, 0.08, nstrength=4)


def stucco_trim(h, base=0xd9d0ba, seed=721, sootiness=0.0):
    """Moulding strip (cornice, window surround, string course): lighter than the wall, soft bands along U."""
    W = yt.W
    n = fbm(h, W, 8, 4, seed); g = grain('plaster', h, W)
    rgb = col(base, int(0x8a8272), np.clip(0.4 * n + 0.3 * g + 0.15 + sootiness, 0, 1) * 0.8)
    ys = (np.arange(h)[:, None] + 0.5) / h
    bands = 0.5 + 0.5 * np.sin(ys * math.pi * 6)
    rgb = rgb * (0.88 + 0.16 * bands[..., None])
    return Layer(rgb, 0.35 * bands * np.ones((1, W), np.float32) + 0.2 * g, 0.08, nstrength=6)


def iron(h):
    W = yt.W
    n = fbm(h, W, 6, 5, 731)
    rust = np.clip((fbm(h, W, 5, 5, 732) - 0.58) * 3, 0, 1)
    rgb = mix(col(0x2c2d2e, 0x161718, n), bc(0x5b3a26, (h, W)), rust * 0.5)
    return Layer(rgb, 0.1 * n, 0.3 - 0.15 * rust, metal=0.6 * (1 - rust), nstrength=4)


def zinc(h):
    W = yt.W
    n = fbm(h, W, 6, 5, 741)
    rgb = col(0x8f9498, 0x6b7074, n)
    seam = ((np.arange(W) % 128) < 5)[None, :]
    rgb = np.where(seam[..., None], rgb * 0.6, rgb)
    return Layer(rgb, -0.3 * seam + 0.1 * n, 0.4, metal=0.5, nstrength=5)


def green_wood(h):
    return yt.paint_boards(h, 0x35503f, 751)


def dark_wood(h):
    return yt.paint_boards(h, 0x3a2e26, 752)


def soot_plume(h):
    W = yt.W
    n = fbm(h, W, 6, 5, 761)
    return Layer(col(0x1c1a18, 0x0d0c0b, n), 0.1 * n, 0.2, nstrength=3)


def brick_urban_strip(h):
    return yt.brick_chimney(h)


def rubble_strip(h):
    W = yt.W
    n = fbm(h, W, 12, 5, 771); g = grain('gravel', h, W)
    rgb = col(0x8a7d6b, 0x4d443a, np.clip(0.6 * n + 0.5 * g + 0.2, 0, 1))
    return Layer(rgb, 0.4 * n + 0.3 * g, 0.05, nstrength=7)


def rail(h):
    return iron(h)


URBAN = [
    ('frame_white', 96, lambda h: yt.frame(h, 0xe0dac8, 0xa8a290, 32, False)), ('frame_dark', 80, lambda h: yt.frame(h, 0x3f3a33, 0x22201c, 33, False)),
    ('glass', 64, yt.glass), ('void', 48, soot_plume),
    ('stucco_trim', 96, stucco_trim), ('stucco_trim_soot', 96, lambda h: stucco_trim(h, 0x8b857a, 722, 0.25)),
    ('iron', 64, iron), ('zinc', 64, zinc),
    ('char', 64, yt.char), ('beam', 96, yt.beam), ('plank', 96, lambda h: yt.plank(h, 0x8d7f69, 0x5a4e3c, 7)), ('plank_dark', 96, lambda h: yt.plank(h, 0x5a4e3e, 0x34291f, 8)),
    ('green_wood', 112, green_wood), ('dark_wood', 112, dark_wood),
    ('paper_a', 112, lambda h: wallpaper(h, 0xc9b98a, 0x8b7a52, 'stripe', 781)), ('paper_b', 112, lambda h: wallpaper(h, 0x9aa88e, 0x6a7a5e, 'dots', 782)),
    ('paper_c', 112, lambda h: wallpaper(h, 0xb9877a, 0x7d5148, 'lattice', 783)),
    ('tile_kitchen', 96, kitchen_tile), ('plaster_int', 96, plaster_int), ('brick', 80, brick_urban_strip), ('rubble', 80, rubble_strip),
    ('tarred', 64, yt.tarred), ('concrete', 96, yt.concrete),
]


# ------------------------------------------------------------------ tiles (S x S, seamless)
def tile_stucco(base, dark, seed, soot=0.0, brick=0.0, streak=0.5):
    """Wilhelmine rendered facade, 2.4 m per tile: smooth lime render with fine grain, vertical rain streaks, hairline cracks,
    pockmarks, patches where the render has fallen and the brick shows, optional soot."""
    g = grain('plaster', S, S); n = fbm(S, S, 4, 6, seed)
    rain = vnoise(S, S, 2, 70, seed + 1)
    rgb = col(base, dark, np.clip(0.35 * n + 0.45 * g + 0.25 + streak * 0.35 * (rain - 0.5), 0, 1))
    c = np.abs(fbm(S, S, 5, 3, seed + 3) - 0.5)
    crack = np.clip(1 - c * 240, 0, 1) ** 2 * (fbm(S, S, 3, 3, seed + 4) > 0.58)
    rgb = rgb * (1 - 0.5 * crack[..., None])
    pit = (vnoise(S, S, 150, 150, seed + 5) > 0.975).astype(np.float32)          # bullet / shrapnel pockmarks
    rgb = rgb * (1 - 0.35 * pit[..., None])
    bare = np.clip((fbm(S, S, 3, 5, seed + 6) - 0.74) * 9, 0, 1) * brick
    bsample = brick_fill()
    rgb = mix(rgb, bsample, bare)
    s = np.clip((fbm(S, S, 3, 5, seed + 7) - 0.45) * 2.5, 0, 1) * soot * (0.6 + 0.8 * rain)
    rgb = mix(rgb, bc(0x1c1a18, (S, S)), np.clip(s, 0, 0.9))
    height = 0.25 * g + 0.2 * n - 0.3 * crack - 0.2 * pit - 0.35 * bare
    return Layer(rgb, height, 0.07, nstrength=4)


def brick_fill():
    rows, cols = 18, 8
    rgb = np.zeros((S, S, 3), np.float32); r = np.random.default_rng(17)
    bh, bw = S // rows, S // cols
    rgb[:] = hexc(0xa69f8f)
    for j in range(rows):
        off = (bw // 2) if j % 2 else 0
        for i in range(-1, cols + 1):
            x0 = i * bw + off; y0 = j * bh
            t = r.random()
            c = mix(hexc(0x9b4a37), hexc(0x6a3426), t) if r.random() > 0.12 else hexc(0x4c4a4a)
            xa, xb = max(0, x0 + 3), min(S, x0 + bw - 3)
            if xb > xa:
                rgb[y0 + 3:y0 + bh - 2, xa:xb] = c * (0.92 + 0.16 * r.random())
    return rgb


def tile_brick():
    """Running-bond brick, 1.6 m per tile (bricks 20 x 8 cm), per-brick colour, a few burnt-dark, mortar recessed."""
    rows, cols = 20, 8
    r = np.random.default_rng(801)
    g = grain('brick', S, S)
    rgb = np.zeros((S, S, 3), np.float32); hf = np.zeros((S, S), np.float32)
    bh, bw = S // rows + 1, S // cols
    rgb[:] = hexc(0xaaa391)
    hf[:] = -0.5
    for j in range(rows):
        off = (bw // 2) if j % 2 else 0
        for i in range(-1, cols + 1):
            x0 = i * bw + off; y0 = int(j * S / rows)
            t = r.random()
            c = mix(hexc(0xa14c38), hexc(0x6e3727), t)
            if r.random() < 0.1: c = hexc(0x4e4b4a)
            xa, xb = max(0, x0 + 3), min(S, x0 + bw - 3)
            ya, yb = y0 + 3, min(S, y0 + bh - 2)
            if xb > xa and yb > ya:
                rgb[ya:yb, xa:xb] = c * (0.9 + 0.2 * r.random()); hf[ya:yb, xa:xb] = 0.3
    rgb = rgb * (0.85 + 0.35 * g[..., None])
    n = fbm(S, S, 4, 5, 802)
    rgb = rgb * (0.85 + 0.25 * n[..., None])
    return Layer(rgb, hf + 0.2 * g, 0.08, nstrength=7)


def tile_slate():
    """Grey-blue slate / zinc-grey shingles in offset rows, 1.6 m per tile (courses ~11 cm)."""
    rows, cols = 14, 10
    r = np.random.default_rng(811)
    rgb = np.zeros((S, S, 3), np.float32); hf = np.zeros((S, S), np.float32)
    bh, bw = S // rows, S // cols
    for j in range(rows):
        off = (bw // 2) if j % 2 else 0
        for i in range(-1, cols + 1):
            x0 = i * bw + off; y0 = j * bh
            t = r.random()
            c = mix(hexc(0x5c6268), hexc(0x3c4146), t)
            xa, xb = max(0, x0 + 2), min(S, x0 + bw - 1)
            if xb > xa:
                rgb[y0:y0 + bh - 2, xa:xb] = c * (0.9 + 0.2 * r.random()); hf[y0:y0 + bh - 2, xa:xb] = 0.5 + 0.25 * np.linspace(0, 1, bh - 2)[:, None]
                rgb[y0 + bh - 6:y0 + bh - 2, xa:xb] *= 0.75
    n = fbm(S, S, 5, 5, 812)
    rgb = rgb * (0.85 + 0.3 * n[..., None])
    return Layer(rgb, hf, 0.25, nstrength=6)


def tile_clay_roof():
    """Red-brown clay roof tiles (Biberschwanz), rounded ends, 1.6 m per tile, with sooty and mossy tiles."""
    rows, cols = 16, 14
    r = np.random.default_rng(821)
    rgb = np.zeros((S, S, 3), np.float32); hf = np.zeros((S, S), np.float32)
    bh, bw = S // rows, S // cols
    for j in range(rows):
        off = (bw // 2) if j % 2 else 0
        for i in range(-1, cols + 1):
            x0 = i * bw + off; y0 = j * bh
            t = r.random()
            c = mix(hexc(0xa6563a), hexc(0x6d3b2a), t)
            if r.random() < 0.08: c = hexc(0x45403c)
            xa, xb = max(0, x0 + 2), min(S, x0 + bw - 1)
            if xb > xa:
                rgb[y0:y0 + bh + 6, xa:xb] = np.where(rgb[y0:y0 + bh + 6, xa:xb] == 0, c * (0.9 + 0.2 * r.random()), rgb[y0:y0 + bh + 6, xa:xb]) if False else c * (0.9 + 0.2 * r.random())
                hf[y0:y0 + bh - 2, xa:xb] = 0.5
                rgb[y0 + bh - 5:y0 + bh - 1, xa:xb] *= 0.7
    n = fbm(S, S, 5, 5, 822)
    rgb = rgb * (0.85 + 0.3 * n[..., None])
    return Layer(rgb, hf, 0.12, nstrength=6)


def tile_cobble():
    """Kleinpflaster setts, 2.4 m per tile (stones ~9 cm): offset rows, rounded tops, grey / brown / pinkish stones, dark gaps, sand and dirt."""
    n = 26
    r = np.random.default_rng(831)
    rgb = np.zeros((S, S, 3), np.float32); hf = np.zeros((S, S), np.float32)
    ys, xs = np.mgrid[0:S, 0:S].astype(np.float32)
    cell = S / n
    for j in range(n):
        off = 0.5 if j % 2 else 0.0
        for i in range(-1, n + 1):
            cx = (i + 0.5 + off) * cell + r.uniform(-2, 2); cy = (j + 0.5) * cell + r.uniform(-2, 2)
            x0, x1, y0, y1 = int(cx - cell * 0.5), int(cx + cell * 0.5), int(cy - cell * 0.5), int(cy + cell * 0.5)
            xa, xb, ya, yb = max(0, x0), min(S, x1), max(0, y0), min(S, y1)
            if xb <= xa or yb <= ya: continue
            yy, xx = np.mgrid[ya:yb, xa:xb].astype(np.float32)
            d = np.maximum(np.abs(xx - cx) / (cell * 0.45), np.abs(yy - cy) / (cell * 0.45))
            m = np.clip((1 - d) * 5, 0, 1)
            base = [0x6f6f6c, 0x7a756b, 0x5f605e, 0x82776a, 0x6b6560][int(r.integers(0, 5))]
            c = hexc(base) * (0.85 + 0.3 * r.random())
            region = rgb[ya:yb, xa:xb]
            rgb[ya:yb, xa:xb] = np.where(m[..., None] > 0.3, c * (0.7 + 0.3 * np.clip(1 - d, 0, 1))[..., None], region)
            hf[ya:yb, xa:xb] = np.maximum(hf[ya:yb, xa:xb], m * (0.5 + 0.5 * (1 - d)))
    gap = hf < 0.05
    rgb[gap] = hexc(0x2e2b27)
    dirt = np.clip((fbm(S, S, 4, 5, 832) - 0.5) * 2.5, 0, 1)
    rgb = mix(rgb, bc(0x4a4034, (S, S)), dirt * 0.35)
    return Layer(rgb, hf, 0.05, nstrength=8)


def tile_sidewalk():
    """Granite / concrete paving slabs, 3.2 m per tile (slabs 80 cm): joints, tone variation, cracks, moss in the joints."""
    n = 4
    r = np.random.default_rng(841)
    g = grain('gravel', S, S); f = fbm(S, S, 6, 6, 842)
    rgb = np.zeros((S, S, 3), np.float32); hf = np.zeros((S, S), np.float32)
    cell = S // n
    for j in range(n):
        for i in range(n):
            c = mix(hexc(0xa6a398), hexc(0x85827a), r.random())
            rgb[j * cell:(j + 1) * cell, i * cell:(i + 1) * cell] = c * (0.92 + 0.14 * r.random())
    rgb = rgb * (0.82 + 0.3 * f[..., None]) * (0.9 + 0.25 * g[..., None])
    joint = ((np.arange(S)[None, :] % cell) < 5) | ((np.arange(S)[:, None] % cell) < 5)
    rgb[joint] = hexc(0x3f3b34)
    moss = np.clip((fbm(S, S, 5, 5, 843) - 0.62) * 4, 0, 1) * joint
    rgb = mix(rgb, bc(0x59602f, (S, S)), moss * 0.5)
    c = np.abs(fbm(S, S, 5, 3, 844) - 0.5)
    crack = np.clip(1 - c * 200, 0, 1) ** 2 * (fbm(S, S, 3, 3, 845) > 0.6)
    rgb = rgb * (1 - 0.5 * crack[..., None])
    hf = 0.3 * g + 0.2 * f - 0.6 * joint - 0.3 * crack
    return Layer(rgb, hf, 0.06, nstrength=6)


def tile_asphalt():
    """Broken asphalt with tar patches, 4 m per tile."""
    g = grain('tar', S, S); f = fbm(S, S, 5, 6, 851)
    rgb = col(0x4a4a4a, 0x2b2b2c, np.clip(0.5 * f + 0.5 * g + 0.2, 0, 1))
    stones = (vnoise(S, S, 220, 220, 852) > 0.82).astype(np.float32)
    rgb = mix(rgb, bc(0x77746c, (S, S)), stones * 0.5)
    patch = np.clip((fbm(S, S, 3, 4, 853) - 0.6) * 5, 0, 1)
    rgb = mix(rgb, bc(0x151516, (S, S)), patch * 0.7)
    c = np.abs(fbm(S, S, 4, 3, 854) - 0.5)
    crack = np.clip(1 - c * 150, 0, 1) ** 2 * (fbm(S, S, 3, 3, 855) > 0.55)
    rgb = rgb * (1 - 0.6 * crack[..., None])
    return Layer(rgb, 0.3 * g + 0.2 * stones - 0.5 * crack, 0.15, nstrength=5)


TILES = [
    ('Tile_Stucco_grey', lambda: tile_stucco(0xb4b1a8, 0x8a8780, 901, 0.0, 0.35)),
    ('Tile_Stucco_beige', lambda: tile_stucco(0xd4c6a2, 0xa3946f, 902, 0.0, 0.3)),
    ('Tile_Stucco_ochre', lambda: tile_stucco(0xc79c5a, 0x916a38, 903, 0.0, 0.3)),
    ('Tile_Stucco_soot', lambda: tile_stucco(0x8c8780, 0x4c4843, 904, 0.9, 0.45)),
    ('Tile_Brick', tile_brick), ('Tile_Slate', tile_slate), ('Tile_Clayroof', tile_clay_roof),
    ('Tile_Cobble', tile_cobble), ('Tile_Sidewalk', tile_sidewalk), ('Tile_Asphalt', tile_asphalt),
]


def main():
    yt.W = 2048
    yt.assemble('Urban_Trim', URBAN)
    yt.W = S
    for nm, fn in TILES:
        L = fn()
        yt.save(nm + '_A', L.albedo)
        yt.save(nm + '_N', normal_from_height(L.height, L.nstrength, wrap_y=True))
        print(nm)
    yt.W = 2048


if __name__ == '__main__':
    main()
