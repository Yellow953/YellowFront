"""Procedural PBR trim sheets and tiling textures for the building kit (numpy + PIL, no Blender needed).

python3 -I Tools/Blender/yf_trims.py            -> Assets/_Project/Textures/Buildings/
Each trim sheet is 2048x2048: full-width horizontal strips that tile along U. A strip's V range is exported in
<sheet>.json so yf_kit.py can map faces onto it. Maps per sheet: _A albedo, _N normal (OpenGL, +Y up),
_M mask: R metallic, G cavity/AO, B edge wear, A smoothness.
Tiling textures (1024, seamless both ways): albedo + normal, used for the big surfaces (walls, thatch, canvas...).
Grain of the CC0 ambientCG photos in Tools/Blender/textures is mixed in where it helps (plaster, planks, brick).
"""
import json
import math
import os

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.normpath(os.path.join(HERE, '..', '..', 'Assets', '_Project', 'Textures', 'Buildings'))
PHOTO = os.path.join(HERE, 'textures')
W = 2048
RNG = np.random.default_rng(1943)


def hexc(h):
    return np.array([(h >> 16) & 255, (h >> 8) & 255, h & 255], np.float32) / 255.0


# ---------------------------------------------------------------- noise
def vnoise(h, w, fy, fx, seed):
    """Value noise that wraps in both directions; fy, fx = lattice cells."""
    r = np.random.default_rng(seed)
    g = r.random((fy, fx)).astype(np.float32)
    ys = np.arange(h) * fy / h
    xs = np.arange(w) * fx / w
    y0 = np.floor(ys).astype(int); x0 = np.floor(xs).astype(int)
    ty = ys - y0; tx = xs - x0
    ty = ty * ty * (3 - 2 * ty); tx = tx * tx * (3 - 2 * tx)
    y1 = (y0 + 1) % fy; x1 = (x0 + 1) % fx
    a = g[y0][:, x0] * (1 - tx) + g[y0][:, x1] * tx
    b = g[y1][:, x0] * (1 - tx) + g[y1][:, x1] * tx
    return a * (1 - ty)[:, None] + b * ty[:, None]


def fbm(h, w, base=4, octaves=5, seed=0, stretch=1.0):
    out = np.zeros((h, w), np.float32); amp = 1.0; tot = 0.0
    for o in range(octaves):
        f = base * 2 ** o
        out += amp * vnoise(h, w, max(1, int(f * stretch)), f, seed * 31 + o)
        tot += amp; amp *= 0.5
    return out / tot


def photo(name, h, w, mode='L'):
    im = Image.open(os.path.join(PHOTO, name + '.jpg')).convert('RGB' if mode == 'RGB' else 'L').resize((w, h), Image.BILINEAR)
    return np.asarray(im, np.float32) / 255.0


def grain(name, h, w):
    """Photo luminance as zero-mean detail in roughly -0.5..0.5."""
    g = photo(name, h, w)
    g = g - g.mean()
    return g / (np.abs(g).max() + 1e-5) * 0.5


def blur(a, r):
    if r <= 0:
        return a
    im = Image.fromarray(np.clip(a * 255, 0, 255).astype(np.uint8))
    return np.asarray(im.filter(ImageFilter.GaussianBlur(r)), np.float32) / 255.0


def mix(a, b, t):
    t = np.asarray(t)
    a = np.asarray(a)
    if t.ndim == a.ndim - 1:
        t = t[..., None]
    return a * (1 - t) + b * t


def normal_from_height(hf, strength, wrap_y=False):
    gx = (np.roll(hf, -1, 1) - np.roll(hf, 1, 1)) * 0.5
    if wrap_y:
        gy = (np.roll(hf, -1, 0) - np.roll(hf, 1, 0)) * 0.5
    else:
        gy = np.gradient(hf, axis=0)
    n = np.stack([-gx * strength, gy * strength, np.ones_like(hf)], -1)   # +Y up (OpenGL), image rows run downward
    n /= np.linalg.norm(n, axis=-1, keepdims=True)
    return n * 0.5 + 0.5


class Layer:
    """One strip or tile: albedo (h,w,3), height (h,w), smoothness, metallic."""
    def __init__(self, albedo, height, smooth=0.25, metal=0.0, nstrength=8.0, wear=None):
        self.albedo = np.clip(albedo, 0, 1).astype(np.float32)
        self.height = height.astype(np.float32)
        self.smooth = np.broadcast_to(np.asarray(smooth, np.float32), height.shape).copy()
        self.metal = np.broadcast_to(np.asarray(metal, np.float32), height.shape).copy()
        self.nstrength = nstrength
        self.wear = wear


def col(a, b, t):
    return mix(np.broadcast_to(hexc(a), t.shape + (3,)), np.broadcast_to(hexc(b), t.shape + (3,)), t)


# ---------------------------------------------------------------- rural strips
def plank(h, base=0xa79a82, dark=0x6d6354, seed=1, paint=None, nboards=None):
    n = fbm(h, W, 6, 5, seed, stretch=0.25)
    g = grain('planks', h, W)
    streak = vnoise(h, W, 3, 96, seed + 5)
    rgb = col(base, dark, np.clip(0.45 * n + 0.35 * streak + 0.4 * g, 0, 1))
    height = 0.35 * n + 0.25 * g + 0.2 * streak
    # board gaps (horizontal joints every ~0.2 m of the strip) and nails
    nb = nboards or max(2, h // 64)
    for k in range(nb):
        y = int((k + 0.5) * h / nb) if k else 0
        height[max(0, y - 2):y + 2, :] -= 0.5
        rgb[max(0, y - 2):y + 2, :] *= 0.45
    if paint is not None:
        rgb = mix(rgb, hexc(paint), 0.78 * (0.75 + 0.25 * fbm(h, W, 5, 3, seed + 9)))
    return Layer(rgb, height, 0.2 + 0.1 * n, nstrength=6)


def log_strip(h):
    n = fbm(h, W, 8, 4, 11, stretch=0.2)
    v = (np.arange(h) + 0.5) / h
    round_ = np.sqrt(np.clip(1 - (2 * v - 1) ** 2, 0, 1))[:, None] * np.ones((1, W), np.float32)
    rgb = col(0x7b6246, 0x4e3a28, np.clip(0.55 * n + 0.3 * (1 - round_), 0, 1))
    split = vnoise(h, W, 2, 40, 12)
    height = round_ * 0.9 + 0.2 * n - 0.15 * (split > 0.8)
    return Layer(rgb * (0.55 + 0.45 * round_[..., None]), height, 0.15, nstrength=7)


def beam(h):
    n = fbm(h, W, 5, 5, 21, stretch=0.2)
    rgb = col(0x8a7456, 0x4f402f, n)
    height = 0.4 * n
    return Layer(rgb, height, 0.15, nstrength=5)


def frame(h, paint, edge=0x2d4a6a, seed=31, carved=True):
    """Painted window frame with a carved scallop repeat (U tiles every 256 px)."""
    n = fbm(h, W, 6, 4, seed)
    rgb = mix(np.broadcast_to(hexc(paint), (h, W, 3)), np.broadcast_to(hexc(0x3c3a34), (h, W, 3)), 0.55 * np.clip(n - 0.55, 0, 1) * 2)
    rgb = rgb * (0.85 + 0.3 * grain('planks', h, W)[..., None])
    height = 0.1 * n + np.zeros((h, W), np.float32)
    if carved:
        xs = (np.arange(W) % 256) / 256.0
        scallop = np.abs(np.sin(xs * math.pi))                      # 0..1 hump per 256 px
        ys = (np.arange(h)[:, None] + 0.5) / h
        cut = (ys > 0.62 + 0.28 * (1 - scallop)[None, :]) & (ys < 0.9)
        height -= 0.35 * cut
        rgb[cut] *= 0.55
        rgb[(ys[:, 0] < 0.12)[:, None].repeat(W, 1)] = hexc(edge) * 0.95
    return Layer(rgb, height, 0.3, nstrength=6)


def shingle(h):
    rows = 6
    rh = h / rows
    rgb = np.zeros((h, W, 3), np.float32); height = np.zeros((h, W), np.float32)
    nz = fbm(h, W, 12, 3, 41)
    rgb[:] = hexc(0x2e2822)
    for r in range(rows):
        y0 = int(r * rh)
        off = (r % 2) * 40
        for x in range(-40, W + 40, 80):
            tone = 0.5 + 0.5 * RNG.random()
            c = mix(hexc(0x77695a), hexc(0x4a4036), tone)
            x0 = x + off
            for xx in range(max(0, x0 + 1), min(W, x0 + 80)):
                rgb[y0:int((r + 1) * rh), xx] = c
                height[y0:int((r + 1) * rh), xx] = np.linspace(0.0, 0.7, int((r + 1) * rh) - y0)
    height[:, :] -= 0.0
    rgb *= (0.8 + 0.4 * nz[..., None])
    return Layer(rgb, height + 0.1 * nz, 0.15, nstrength=7)


def thatch_edge(h):
    """Cut straw ends: dense short vertical stalks with a ragged lower fringe."""
    img = Image.new('RGB', (W, h), (90, 72, 40)); d = ImageDraw.Draw(img)
    hm = Image.new('L', (W, h), 40); dh = ImageDraw.Draw(hm)
    for _ in range(9000):
        x = RNG.integers(0, W); y0 = RNG.integers(-8, h - 6); ln = RNG.integers(14, 70)
        t = RNG.random()
        c = tuple(int(v * 255) for v in mix(hexc(0xc9aa62), hexc(0x7d6b45), t))
        for dx in (-W, 0, W):
            d.line([(x + dx, y0), (x + dx + RNG.integers(-2, 3), y0 + ln)], fill=c, width=int(RNG.integers(1, 3)))
            dh.line([(x + dx, y0), (x + dx, y0 + ln)], fill=int(80 + 120 * t), width=1)
    rgb = np.asarray(img, np.float32) / 255.0; height = np.asarray(hm, np.float32) / 255.0
    ys = (np.arange(h)[:, None] + 0.5) / h
    rgb *= 0.55 + 0.6 * ys[..., None] ** 0.5 * 0.0 + 0.45 * (1 - (ys[..., None] > 0.9) * 0.5)
    return Layer(rgb, height, 0.12, nstrength=7)


def wattle(h):
    rods, stakes = 4, W // 128
    hf = np.zeros((h, W), np.float32)
    rgb = np.zeros((h, W, 3), np.float32); rgb[:] = hexc(0x3a2f22)
    xs = np.arange(W)[None, :]; ys = np.arange(h)[:, None]
    n = fbm(h, W, 9, 4, 51)
    for s in range(stakes):                       # vertical stakes
        x0 = s * 128 + 64
        m = np.abs(xs - x0) < 9
        hf = np.where(m, 0.55 + 0.1 * n, hf)
        rgb = np.where(m[..., None], col(0x86694a, 0x5d4630, n), rgb)
    for r in range(rods):                         # horizontal rods weave over and under the stakes
        yc = (r + 0.5) * h / rods
        for s in range(stakes):
            x0 = s * 128
            front = (s + r) % 2 == 0
            xr = np.arange(x0, x0 + 128)
            wave = np.sin((xr - x0) / 128 * math.tau) * (4 if front else -4)
            for xi, wv in zip(xr, wave):
                y1, y2 = int(yc - 11 + wv * 0.3), int(yc + 11 + wv * 0.3)
                y1, y2 = max(0, y1), min(h, y2)
                if y2 <= y1:
                    continue
                prof = np.sin(np.linspace(0, math.pi, y2 - y1)) * (0.95 if front else 0.35)
                cur = hf[y1:y2, xi % W]
                better = prof > cur
                hf[y1:y2, xi % W] = np.where(better, prof, cur)
                tone = col(0x9a7b57, 0x6e5238, n[y1:y2, xi % W])
                rgb[y1:y2, xi % W] = np.where(better[:, None], tone * (0.6 + 0.4 * prof[:, None]), rgb[y1:y2, xi % W])
    return Layer(rgb, hf, 0.1, nstrength=9)


def clay(h):
    n = fbm(h, W, 7, 5, 61); g = grain('plaster', h, W)
    rgb = col(0xa88f68, 0x7e6847, np.clip(n + 0.5 * g, 0, 1))
    return Layer(rgb, 0.3 * n + 0.3 * g, 0.08, nstrength=6)


def stove_white(h):
    n = fbm(h, W, 6, 5, 71); g = grain('plaster', h, W)
    rgb = col(0xece6d4, 0xbfb7a0, np.clip(0.5 * n + 0.5 * g + 0.2, 0, 1))
    soot = np.clip((fbm(h, W, 4, 3, 72) - 0.55) * 3, 0, 1)
    rgb = mix(rgb, np.broadcast_to(hexc(0x2e2a25), rgb.shape), soot * 0.7)
    return Layer(rgb, 0.2 * n + 0.2 * g, 0.12, nstrength=5)


def brick_chimney(h):
    g = grain('brick', h, W); n = fbm(h, W, 6, 4, 81)
    rgb = col(0x9a4a35, 0x6d3426, np.clip(n + g * 0.7, 0, 1))
    mortar = np.zeros((h, W), np.float32)
    bh = 28
    for y in range(0, h, bh):
        mortar[y:y + 3, :] = 1
        off = 0 if (y // bh) % 2 == 0 else 28
        for x in range(off, W, 56):
            mortar[y:y + bh, x:x + 3] = 1
    rgb = mix(rgb, np.broadcast_to(hexc(0xb3ab98), rgb.shape), mortar * 0.85)
    return Layer(rgb, 0.4 * g - 0.5 * mortar, 0.1, nstrength=8)


def glass(h):
    v = (np.arange(h)[:, None] + 0.5) / h * np.ones((1, W), np.float32)
    n = fbm(h, W, 5, 3, 91)
    rgb = col(0x1a252c, 0x3e5360, np.clip(0.4 * n + 0.6 * (1 - v), 0, 1))
    return Layer(rgb, np.zeros((h, W), np.float32), 0.85, nstrength=1)


def band(h, color):
    n = fbm(h, W, 8, 4, 101); g = grain('plaster', h, W)
    rgb = mix(np.broadcast_to(hexc(color), (h, W, 3)), np.broadcast_to(hexc(0xd8d2c0), (h, W, 3)), np.clip((n - 0.6) * 2.2, 0, 1))
    rgb = rgb * (0.9 + 0.25 * g[..., None])
    return Layer(rgb, 0.25 * g, 0.12, nstrength=5)


def tin(h, seed=111, sheets=3):
    xs = (np.arange(W) % 64) / 64.0
    wave = (0.5 - 0.5 * np.cos(xs * math.tau))[None, :] * np.ones((h, 1), np.float32)
    rust = np.clip((fbm(h, W, 5, 5, seed) - 0.6) * 3.2, 0, 1)
    sheet = (np.arange(W) * sheets // W)                       # which corrugated sheet each column belongs to
    tone = (0.82 + 0.3 * np.random.default_rng(seed).random(sheets))[sheet][None, :, None]
    base = col(0x7d8083, 0x59595a, wave) * tone
    rgb = mix(base, np.broadcast_to(hexc(0x6a4a34), base.shape), rust * 0.55)
    rgb = rgb * (0.7 + 0.4 * wave[..., None])
    seam = ((np.arange(W) % (W // sheets)) < 10)[None, :]
    rgb = np.where(seam[..., None], rgb * 0.55, rgb)
    return Layer(rgb, wave * 0.8 - seam * 0.4, 0.35 - 0.2 * rust, metal=0.6 * (1 - rust), nstrength=7)


def leaf(h):
    n = fbm(h, W, 24, 4, 501); m = fbm(h, W, 9, 3, 502)
    rgb = col(0x3f5a22, 0x6f8a3a, n)
    rgb = mix(rgb, np.broadcast_to(hexc(0x8aa04e), rgb.shape), np.clip((m - 0.6) * 3, 0, 1) * 0.6)
    return Layer(rgb, 0.4 * n, 0.2, nstrength=4)


def char(h):
    n = fbm(h, W, 10, 5, 511)
    cr = np.clip(1 - np.abs(fbm(h, W, 14, 3, 512) - 0.5) * 18, 0, 1)
    rgb = col(0x241f1b, 0x0e0c0b, n) + cr[..., None] * hexc(0x6d2d10) * 0.35
    return Layer(rgb, 0.5 * n - 0.4 * cr, 0.3, nstrength=7)


def soil(h):
    n = fbm(h, W, 18, 5, 521); g = grain('gravel', h, W)
    return Layer(col(0x4a3a2a, 0x2a2018, np.clip(n + 0.4 * g, 0, 1)), 0.5 * n + 0.4 * g, 0.05, nstrength=6)


# ---------------------------------------------------------------- military strips
def canvas(h, color=0x6b6a45, seed=121):
    xs = np.arange(W)[None, :]; ys = np.arange(h)[:, None]
    weave = 0.5 + 0.25 * np.sin(xs * 2 * math.pi / 5) * np.sin(ys * 2 * math.pi / 5)
    n = fbm(h, W, 6, 5, seed)
    rgb = np.broadcast_to(hexc(color), (h, W, 3)) * (0.7 + 0.5 * n[..., None]) * (0.85 + 0.3 * weave[..., None])
    # seams every 0.9 m
    for x in range(0, W, 220):
        rgb[:, x:x + 3] *= 0.6
    return Layer(rgb, weave * 0.3 + n * 0.2, 0.12, nstrength=3)


def burlap(h, tint=0xa8996c, dirt=0.35, seed=131):
    """Hessian weave, no painted bag pattern: over/under warp and weft threads, slubs, a stitched seam, soil and stains."""
    r = np.random.default_rng(seed)
    yy, xx = np.mgrid[0:h, 0:W].astype(np.float32)
    p = 15.0                                                  # thread pitch in px: coarse, so it never aliases at RTS distance
    warp = 0.5 + 0.5 * np.sin(xx / p * math.tau)
    weft = 0.5 + 0.5 * np.sin(yy / p * math.tau)
    cell = ((np.floor(xx / p * 2) + np.floor(yy / p * 2)) % 2)   # which thread rides over
    hf = np.where(cell > 0, warp, weft) * 0.55 + 0.25 * np.minimum(warp, weft)
    slub = vnoise(h, W, max(2, h // 5), W // 3, seed + 1)       # uneven thread thickness
    hf = hf * (0.75 + 0.5 * slub)
    n = fbm(h, W, 5, 5, seed + 2)
    blot = fbm(h, W, 3, 4, seed + 3)
    base = mix(np.broadcast_to(hexc(tint), (h, W, 3)), np.broadcast_to(hexc(tint) * 0.62, (h, W, 3)), np.clip(0.55 * n + 0.3 * slub, 0, 1))
    rgb = base * (0.9 + 0.06 * hf[..., None] + 0.16 * (slub[..., None] - 0.5))   # the weave itself lives in the normal map
    soil = np.clip((blot - 0.45) * 3.0, 0, 1) * dirt                 # earth rubbed into the cloth
    rgb = mix(rgb, np.broadcast_to(hexc(0x4d4331), rgb.shape), soil * 0.7)
    stain = np.clip((fbm(h, W, 2, 3, seed + 4) - 0.62) * 4, 0, 1) * 0.35
    rgb = rgb * (1 - stain[..., None] * 0.5)
    # stitched seam: dashed line with small diagonal stitches
    y0 = int(h * 0.5)
    for x in range(0, W, 30):
        xe = x + 18
        rgb[y0 - 1:y0 + 1, x:xe] = hexc(0x2e2a1f) * 0.9
        hf[y0 - 1:y0 + 1, x:xe] -= 0.25
        yy2 = np.arange(y0 - 4, y0 + 4); xx2 = np.clip(x + 4 + (yy2 - y0) // 2, 0, W - 1)
        rgb[yy2, xx2] = hexc(0x2e2a1f)
    return Layer(rgb, hf * 0.8 + 0.2 * n - 0.25 * soil, 0.06, nstrength=4.0)


def sandbag(h):
    return burlap(h, 0xb09d6c, 0.3, 131)


def sandbag_dirty(h):
    return burlap(h, 0x8f8157, 0.7, 137)


def sandbag_earth(h):
    return burlap(h, 0x6c6044, 0.55, 143)


def concrete(h):
    n = fbm(h, W, 8, 6, 141); g = grain('gravel', h, W)
    rgb = col(0x9b988d, 0x6f6c63, np.clip(0.6 * n + 0.5 * g + 0.2, 0, 1))
    pits = (vnoise(h, W, h // 6 + 1, W // 6, 142) > 0.93)
    rgb = np.where(pits[..., None], rgb * 0.55, rgb)
    return Layer(rgb, 0.4 * n + 0.3 * g - 0.3 * pits, 0.12, nstrength=6)


def steel(h, rust=0.25, seed=151):
    n = fbm(h, W, 6, 5, seed, stretch=0.4)
    r = np.clip((fbm(h, W, 4, 5, seed + 1) - 0.5) * 2.5, 0, 1) * rust * 3
    base = col(0x5a5f62, 0x3a3e40, n)
    rgb = mix(base, np.broadcast_to(hexc(0x6b3d24), base.shape), np.clip(r, 0, 1))
    rivet = np.zeros((h, W), np.float32)
    for x in range(20, W, 90):
        rivet[h // 2 - 2:h // 2 + 3, x - 2:x + 3] = 1
    rgb = rgb * (1 - 0.3 * rivet[..., None])
    return Layer(rgb, 0.15 * n + 0.5 * rivet, 0.3 - 0.15 * r, metal=0.7 * (1 - r), nstrength=6)


def camo(h):
    a = fbm(h, W, 5, 5, 161); b = fbm(h, W, 8, 4, 162)
    rgb = col(0x4b4d2b, 0x2b2f1c, a)
    rgb = mix(rgb, np.broadcast_to(hexc(0x6d5b34), rgb.shape), np.clip((b - 0.58) * 3, 0, 1) * 0.8)
    mesh = ((np.arange(W)[None, :] // 10 + np.arange(h)[:, None] // 10) % 2).astype(np.float32)
    return Layer(rgb * (0.85 + 0.2 * mesh[..., None]), 0.3 * a + 0.2 * mesh, 0.05, nstrength=4)


def paint_boards(h, color, seed):
    n = fbm(h, W, 6, 5, seed, stretch=0.25)
    g = grain('planks', h, W)
    rgb = np.broadcast_to(hexc(color), (h, W, 3)) * (0.75 + 0.45 * n[..., None]) * (0.9 + 0.3 * g[..., None])
    chip = np.clip((fbm(h, W, 14, 4, seed + 3) - 0.66) * 4, 0, 1)
    rgb = mix(rgb, np.broadcast_to(hexc(0x5a4a38), rgb.shape), chip * 0.8)
    height = 0.2 * n + 0.2 * g - 0.15 * chip
    nb = max(2, h // 48)
    for k in range(1, nb):
        y = int(k * h / nb)
        height[y - 1:y + 2] -= 0.5; rgb[y - 1:y + 2] *= 0.45
    return Layer(rgb, height, 0.22 + 0.1 * (1 - chip), nstrength=6)


def marking(h):
    n = fbm(h, W, 6, 4, 171)
    rgb = col(0xd9d4c2, 0xa39f90, n)
    return Layer(rgb, 0.1 * n, 0.2, nstrength=2)


def crates(h):
    return plank(h, base=0x9a8660, dark=0x5c4a30, seed=181, nboards=max(2, h // 40))


def tarred(h):
    n = fbm(h, W, 5, 5, 191); g = grain('tar', h, W)
    return Layer(col(0x2c2a27, 0x131211, np.clip(n + 0.4 * g, 0, 1)), 0.2 * n + 0.2 * g, 0.2, nstrength=4)


# ---------------------------------------------------------------- tiling textures
S = 1024


def tile_plaster():
    """Whitewashed clay plaster, 2 m per tile: lime wash over clay, thin cracks, patches of bare clay."""
    g = grain('plaster', S, S); n = fbm(S, S, 4, 6, 201)
    wash = col(0xe9e3d1, 0xcfc7b0, np.clip(0.55 * n + 0.6 * g + 0.15, 0, 1))
    bare = np.clip((fbm(S, S, 3, 5, 202) - 0.64) * 5, 0, 1)
    rgb = mix(wash, np.broadcast_to(mix(hexc(0xa88f68), hexc(0x8a7350), 0.5), wash.shape), bare * 0.85)
    # hairline cracks: thresholded ridges of low-frequency noise
    c = np.abs(fbm(S, S, 5, 3, 203) - 0.5)
    crack = np.clip(1 - c * 260, 0, 1) ** 2 * (fbm(S, S, 3, 3, 204) > 0.6)
    rgb = rgb * (1 - 0.45 * crack[..., None])
    height = 0.4 * g + 0.25 * n - 0.4 * bare * 0.4 - 0.3 * crack
    return Layer(rgb, height, 0.1, nstrength=5)


def tile_thatch():
    """Straw courses, 2 m per tile; strands run down the roof slope (V)."""
    img = Image.new('RGB', (S, S), (86, 70, 42)); d = ImageDraw.Draw(img)
    hm = Image.new('L', (S, S), 60); dh = ImageDraw.Draw(hm)
    for _ in range(26000):
        x = int(RNG.integers(0, S)); y0 = int(RNG.integers(-60, S)); ln = int(RNG.integers(60, 200))
        t = RNG.random() ** 1.5
        c = tuple(int(v * 255) for v in mix(hexc(0xcdb06a), hexc(0x6e5c3a), t))
        sway = int(RNG.integers(-6, 7))
        for dx in (-S, 0, S):
            for dy in (-S, 0, S):
                d.line([(x + dx, y0 + dy), (x + dx + sway, y0 + dy + ln)], fill=c, width=int(RNG.integers(1, 3)))
                dh.line([(x + dx, y0 + dy), (x + dx + sway, y0 + dy + ln)], fill=int(70 + 150 * (1 - t)), width=1)
    rgb = np.asarray(img, np.float32) / 255.0; hf = np.asarray(hm, np.float32) / 255.0
    warp = (fbm(S, S, 3, 3, 213) - 0.5) * 70 + (fbm(S, S, 12, 2, 214) - 0.5) * 20
    ys = (((np.arange(S)[:, None] + warp) % 160) / 160.0)
    course = np.clip(1 - ys, 0, 1) ** 0.8
    hf = hf * 0.7 + 0.5 * course
    rgb = rgb * (0.78 + 0.3 * course[..., None]) * (0.8 + 0.4 * fbm(S, S, 3, 4, 211)[..., None]) * np.array([0.93, 0.92, 0.98], np.float32)
    moss = np.clip((fbm(S, S, 3, 5, 212) - 0.62) * 4, 0, 1)
    rgb = mix(rgb, np.broadcast_to(hexc(0x4d5530), rgb.shape) * 0.9, moss * 0.55)
    return Layer(rgb, hf, 0.1, nstrength=9)


def tile_earth():
    """Dark earth with dry grass tufts, for earth-roofed dugouts and bases."""
    n = fbm(S, S, 4, 6, 221); g = grain('gravel', S, S)
    rgb = col(0x4d3b2a, 0x2c2218, np.clip(0.7 * n + 0.5 * g, 0, 1))
    grass = np.clip((fbm(S, S, 9, 5, 222) - 0.5) * 3, 0, 1)
    rgb = mix(rgb, np.broadcast_to(hexc(0x7a7a3e), rgb.shape) * (0.7 + 0.5 * n[..., None]), grass * 0.8)
    return Layer(rgb, 0.4 * g + 0.3 * n + 0.2 * grass, 0.05, nstrength=6)


def tile_canvas():
    c = canvas(S, 0x6d6c48, 231)
    return c


def tile_planks():
    return paint_boards(S, 0x72705a, 241)


def tile_shingle():
    """Weathered wooden shingles/boards for Soviet roofs: staggered courses with clear board lines, silver-grey and brown boards, newer patches,
    moss in the lower corners of the boards and where water collects. 1.6 m per tile; courses run across U, down-slope is V."""
    r = np.random.default_rng(271)
    rows = 8
    ch = S // rows
    rgb = np.zeros((S, S, 3), np.float32); hf = np.zeros((S, S), np.float32)
    n = fbm(S, S, 5, 5, 272); moss_n = fbm(S, S, 4, 5, 273); streak = vnoise(S, S, 4, 90, 274)
    for ro in range(rows):
        x = -int(r.integers(0, 90))
        y0, y1 = ro * ch, (ro + 1) * ch
        while x < S:
            wd = int(r.integers(70, 140))
            xa, xb = max(0, x), min(S, x + wd)
            if xb > xa:
                tone = r.random()
                fresh = r.random() < 0.06
                base = mix(hexc(0x8a8478), hexc(0x4f3f2e), tone)               # silver-grey .. dark brown
                if fresh:
                    base = hexc(0x86694a)
                yy = np.arange(y0, y1)[:, None]; xx = np.arange(xa, xb)[None, :]
                grain_ = 0.75 + 0.5 * streak[y0:y1, xa:xb]
                # each board is darker at its lower (water) edge and lifts slightly at the butt
                v = (yy - y0) / ch
                shade = 0.8 + 0.3 * (1 - v) ** 1.5
                rgb[y0:y1, xa:xb] = base * (grain_ * shade)[..., None] * (0.85 + 0.3 * n[y0:y1, xa:xb])[..., None]
                hf[y0:y1, xa:xb] = 0.55 + 0.35 * (1 - v) - 0.05 * tone
                # dark gap lines left and below
                rgb[y0:y1, xa:min(xb, xa + 3)] *= 0.35; hf[y0:y1, xa:min(xb, xa + 3)] -= 0.4
            x += wd
        rgb[y1 - 5:y1, :] *= 0.4; hf[y1 - 5:y1, :] -= 0.35
    moss = np.clip((moss_n - 0.5) * 3.2, 0, 1)
    moss *= 0.5 + 0.5 * ((np.arange(S)[:, None] % ch) / ch)                      # more toward the bottom of each course
    rgb = mix(rgb, np.broadcast_to(hexc(0x4d5a2d), rgb.shape) * (0.8 + 0.5 * n[..., None]), moss * 0.8)
    # tarred-felt repair patches: ragged edge, wrinkles, rows of nails
    for _ in range(3):
        px, py = int(r.integers(0, S - 260)), int(r.integers(0, S - 220))
        h_, w_ = 150, 230
        yy, xx = np.mgrid[0:h_, 0:w_].astype(np.float32)
        edge = np.minimum(np.minimum(xx, w_ - xx), np.minimum(yy, h_ - yy)) + (fbm(h_, w_, 4, 3, 275 + px) - 0.5) * 36
        m = edge > 6
        wr = 0.8 + 0.35 * np.sin(xx * 0.09 + yy * 0.05) * fbm(h_, w_, 3, 3, 276 + py)
        sub = rgb[py:py + h_, px:px + w_]
        rgb[py:py + h_, px:px + w_] = np.where(m[..., None], hexc(0x34312b) * wr[..., None], sub)
        hf[py:py + h_, px:px + w_] = np.where(m, 0.45 + 0.1 * wr, hf[py:py + h_, px:px + w_])
        for nx in range(14, w_ - 10, 28):
            rgb[py + 12:py + 15, px + nx:px + nx + 3] = hexc(0x15130f)
    return Layer(rgb, hf, 0.08, nstrength=7)


def tile_corrugated():
    return tin(S, 251, sheets=2)


# ---------------------------------------------------------------- sheet assembly
RURAL = [
    ('plank', 160, lambda h: plank(h, seed=1)), ('plank_dark', 96, lambda h: plank(h, 0x6a5e4b, 0x453c2f, 2)),
    ('log', 192, log_strip), ('beam', 96, beam),
    ('frame_blue', 128, lambda h: frame(h, 0x3d6a96, 0x20456b)), ('frame_white', 80, lambda h: frame(h, 0xdad4c3, 0xa09a88, 32, False)),
    ('shingle', 160, shingle), ('thatch_edge', 128, thatch_edge), ('wattle', 192, wattle), ('clay', 96, clay),
    ('stove', 96, stove_white), ('brick', 80, brick_chimney), ('glass', 64, glass), ('band_blue', 64, lambda h: band(h, 0x4776a3)),
    ('tin', 64, tin), ('leaf', 64, leaf), ('char', 64, char), ('soil', 64, soil),
]
MILITARY = [
    ('paint_grey', 160, lambda h: paint_boards(h, 0x77796c, 301)), ('paint_olive', 160, lambda h: paint_boards(h, 0x5d6040, 302)),
    ('canvas_olive', 160, lambda h: canvas(h, 0x686a45, 303)), ('canvas_sand', 128, lambda h: canvas(h, 0x9a8c63, 304)),
    ('corrugated', 160, tin), ('sandbag', 112, sandbag), ('sandbag_dirty', 112, sandbag_dirty), ('sandbag_earth', 112, sandbag_earth), ('concrete', 112, concrete), ('steel', 112, steel),
    ('steel_rust', 96, lambda h: steel(h, 0.9, 311)), ('timber', 144, lambda h: plank(h, 0x8d7b5c, 0x56462f, 312)),
    ('tarred', 96, tarred), ('crates', 128, crates), ('camo', 128, camo), ('marking', 64, marking), ('glass', 64, glass),
]


def assemble(name, strips):
    total = sum(h for _, h, _ in strips)
    assert total <= W, (name, total)
    pad = (W - total) // len(strips)
    A = np.zeros((W, W, 3), np.float32); Hh = np.zeros((W, W), np.float32)
    Sm = np.zeros((W, W), np.float32); Me = np.zeros((W, W), np.float32)
    ranges = {}
    y = 0
    for i, (sn, h, fn) in enumerate(strips):
        h2 = h + (pad if i < len(strips) - 1 else W - total - pad * (len(strips) - 1))
        L = fn(h2)
        A[y:y + h2] = L.albedo; Hh[y:y + h2] = L.height; Sm[y:y + h2] = L.smooth; Me[y:y + h2] = L.metal
        # slight inset so bilinear / mip filtering never bleeds into the neighbouring strip
        inset = 4
        ranges[sn] = [round((y + inset) / W, 5), round((y + h2 - inset) / W, 5)]
        y += h2
    # image rows run top to bottom; texture V runs bottom to top
    v = {k: [round(1 - b, 5), round(1 - a, 5)] for k, (a, b) in ranges.items()}
    blurred = blur(Hh, 6)
    cav = np.clip(0.5 + (Hh - blurred) * 3.5, 0, 1)
    wear = np.clip(0.5 + (Hh - blur(Hh, 2)) * 5.0, 0, 1)
    nm = normal_from_height(Hh, 6.0)
    save(name + '_A', A); save(name + '_N', nm)
    save(name + '_M', np.stack([Me, cav, wear, Sm], -1))
    with open(os.path.join(OUT, name + '.json'), 'w') as f:
        json.dump(v, f, indent=1)
    print(name, 'strips', len(strips), 'rows used', total, '/', W)


def save(name, arr):
    arr = (np.clip(arr, 0, 1) * 255 + 0.5).astype(np.uint8)
    Image.fromarray(arr).save(os.path.join(OUT, name + '.png'))


def tiles():
    global W
    W = S   # tiles are square: the strip helpers read the module width
    for nm, fn in (('Tile_Plaster', tile_plaster), ('Tile_Thatch', tile_thatch), ('Tile_Earth', tile_earth),
                   ('Tile_Canvas', tile_canvas), ('Tile_Planks', tile_planks), ('Tile_Corrugated', tile_corrugated), ('Tile_Shingle', tile_shingle)):
        L = fn()
        save(nm + '_A', L.albedo)
        save(nm + '_N', normal_from_height(L.height, L.nstrength, wrap_y=True))
        print(nm)
    W = 2048


def decals():
    """Four 512 px decals in one 1024 sheet; alpha is a hard, organically ragged edge so it can be alpha-clipped."""
    sheet = np.zeros((1024, 1024, 4), np.float32)
    def put(i, rgb, mask):
        y, x = (i // 2) * 512, (i % 2) * 512
        sheet[y:y + 512, x:x + 512, :3] = rgb; sheet[y:y + 512, x:x + 512, 3] = mask
    yy, xx = np.mgrid[0:512, 0:512].astype(np.float32) / 512
    # 0 soot streak above an opening (tall, tapering)
    n = fbm(512, 512, 6, 5, 401)
    m = np.clip(1 - np.abs(xx - 0.5) * (2.0 + 4 * yy), 0, 1) * (1 - yy) ** 0.6
    put(0, np.broadcast_to(hexc(0x1f1b17), (512, 512, 3)), (m * (0.55 + n) > 0.45).astype(np.float32))
    # 1 damp stain at the foot of a wall
    n = fbm(512, 512, 5, 5, 402)
    m = np.clip(1.15 - yy * 1.3 - np.abs(n - 0.5) * 0.8, 0, 1) * (1 - np.abs(xx - 0.5) * 1.2)
    put(1, np.broadcast_to(hexc(0x9c8f72), (512, 512, 3)) * (0.75 + 0.4 * n[..., None]), (m > 0.5).astype(np.float32))
    # 2 crack
    c = np.abs(fbm(512, 512, 4, 4, 403) - 0.5)
    m = np.clip(1 - c * 55, 0, 1) * (np.abs(xx - 0.5) < 0.45) * (yy < 0.92)
    put(2, np.broadcast_to(hexc(0x241f1a), (512, 512, 3)), (m > 0.55).astype(np.float32))
    # 3 scorch blotch (fire damage)
    n = fbm(512, 512, 5, 5, 404)
    d = np.sqrt((xx - 0.5) ** 2 + (yy - 0.55) ** 2)
    m = np.clip(0.5 - d, 0, 1) * 2 * (0.5 + n)
    put(3, np.broadcast_to(hexc(0x15120f), (512, 512, 3)) * (0.8 + 0.6 * n[..., None]), (m > 0.48).astype(np.float32))
    save('Bld_Decals', sheet)
    print('decals')


if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True)
    W = 2048
    assemble('Rural_Trim', RURAL)
    assemble('Military_Trim', MILITARY)
    tiles()
    decals()
