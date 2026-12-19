"""Art-pass terrain additions: ploughed-field, stubble and gravel-road layers (2048, procedural / graded CC0 photo),
plus a mask map (R metallic, G occlusion, B height, A smoothness) for every Kursk layer so the terrain can height-blend.
Run: python3 Tools/Terrain/gen_pass2.py"""
import os
import numpy as np
from PIL import Image

HERE = os.path.dirname(__file__)
OUT = os.path.join(HERE, '..', '..', 'Assets', '_Project', 'Textures', 'Terrain')
PHOTO = os.path.join(HERE, 'photo')
N = 2048


def fbm(beta, N=N, aniso=(1.0, 1.0), seed=0):
    r = np.random.default_rng(seed)
    fx = np.fft.fftfreq(N)[:, None] * aniso[0]
    fy = np.fft.fftfreq(N)[None, :] * aniso[1]
    f = np.sqrt(fx ** 2 + fy ** 2); f[0, 0] = 1.0
    spec = (r.normal(size=(N, N)) + 1j * r.normal(size=(N, N))) / f ** (beta / 2); spec[0, 0] = 0
    a = np.real(np.fft.ifft2(spec)); a -= a.min()
    return a / a.max()


def ramp(t, stops):
    t = np.clip(t, 0, 1); out = np.zeros(t.shape + (3,))
    for c in range(3):
        out[..., c] = np.interp(t, [s[0] for s in stops], [s[1][c] for s in stops])
    return out


def hexc(h): return tuple(((h >> s) & 255) / 255 for s in (16, 8, 0))


def normal_from(h, strength=3.0):
    n = h.shape[0]
    gx = np.roll(h, -1, 1) - np.roll(h, 1, 1); gy = np.roll(h, -1, 0) - np.roll(h, 1, 0)
    nx, ny, nz = -gx * strength * n / 64, -gy * strength * n / 64, np.ones_like(h)
    ln = np.sqrt(nx ** 2 + ny ** 2 + nz ** 2)
    return np.stack([(nx / ln) * 0.5 + 0.5, (ny / ln) * 0.5 + 0.5, (nz / ln) * 0.5 + 0.5], -1)


def u8(a): return (np.clip(a, 0, 1) * 255).astype(np.uint8)


def save(name, rgb, height, smooth, ao=None, nstrength=3.0):
    Image.fromarray(u8(rgb)).save(f'{OUT}/{name}.png')
    Image.fromarray(u8(normal_from(height, nstrength))).save(f'{OUT}/{name}_n.png')
    save_mask(name, height, smooth, ao)


def save_mask(name, height, smooth, ao=None):
    h = (height - height.min()) / max(1e-6, height.max() - height.min())
    m = np.zeros(h.shape + (4,))
    m[..., 1] = 1.0 if ao is None else ao
    m[..., 2] = h
    m[..., 3] = smooth if np.ndim(smooth) else np.full(h.shape, smooth)
    Image.fromarray(u8(m)).save(f'{OUT}/{name}_m.png')


# ploughed field: furrows run along x, with clods
fy = np.arange(N)[:, None] / N
furrow = 0.5 + 0.5 * np.sin(fy * 2 * np.pi * 48 + fbm(2.5, seed=1)[:, :1] * 1.5)
clod = fbm(1.2, seed=2); big = fbm(3.0, seed=3)
h = furrow * 0.7 + (clod - 0.5) * 0.35
col = ramp(0.35 + 0.45 * furrow + (clod - 0.5) * 0.25 + (big - 0.5) * 0.25,
           [(0, hexc(0x2c2118)), (0.5, hexc(0x4b3a29)), (1, hexc(0x6a5640))])
save('Ploughed', col, h, 0.10 + 0.1 * (1 - furrow), ao=0.55 + 0.45 * furrow, nstrength=5.0)

# wheat stubble: straw stalks on dark soil
blade = fbm(0.5, aniso=(0.12, 1.0), seed=4); soil = fbm(2.4, seed=5); tone = fbm(3.0, seed=6)
stalks = np.clip((blade - 0.5) * 4 + 0.5, 0, 1)
col = ramp(0.25 + 0.5 * stalks + (tone - 0.5) * 0.3, [(0, hexc(0x3b2f20)), (0.5, hexc(0x8a7646)), (1, hexc(0xb59f62))])
save('Stubble', col, stalks * 0.6 + soil * 0.4, 0.05, ao=0.7 + 0.3 * stalks, nstrength=2.5)

# gravel track: graded CC0 gravel photo with a dusty brown cast
g = np.asarray(Image.open(f'{PHOTO}/gravel.jpg').convert('RGB').resize((N, N), Image.LANCZOS), np.float32) / 255
gn = np.asarray(Image.open(f'{PHOTO}/gravel_n.jpg').convert('RGB').resize((N, N), Image.LANCZOS), np.float32) / 255
lum = g.mean(-1, keepdims=True)
col = (lum * np.array([1.06, 0.96, 0.80]) * 0.95 + g * 0.1)
Image.fromarray(u8(col)).save(f'{OUT}/RoadGravel.png'); Image.fromarray(u8(gn)).save(f'{OUT}/RoadGravel_n.png')
save_mask('RoadGravel', lum[..., 0], 0.14)

# mask maps for the existing Kursk layers (height from graded luminance, per-layer gloss)
layers = {'LPGrass': 0.06, 'LPGrassDark': 0.06, 'LPMud': 0.38, 'Wheat': 0.06, 'Scorched': 0.10, 'LPPuddle': 0.96, 'Dirt': 0.08}
for name, gloss in layers.items():
    a = np.asarray(Image.open(f'{OUT}/{name}.png').convert('RGB'), np.float32) / 255
    l = a.mean(-1)
    hi = l - np.asarray(Image.fromarray(u8(l)).resize((64, 64), Image.BILINEAR).resize(l.shape[::-1], Image.BILINEAR), np.float32) / 255 * 0.8
    height = np.clip(0.5 + hi * 2.2, 0, 1)
    if name == 'LPPuddle': height = np.full_like(l, 0.05)     # water sits low
    if name == 'LPMud': height = height * 0.55                # mud pools in the hollows between layers
    sm = gloss if name != 'LPMud' else gloss * (0.6 + 0.8 * (1 - height))   # wetter in the low spots
    save_mask(name, height, sm, ao=np.clip(0.75 + 0.25 * height, 0, 1))
print('pass-2 terrain textures written')
