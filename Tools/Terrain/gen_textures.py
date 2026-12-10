"""Tileable terrain textures for the Kursk steppe (albedo + normal), made with FFT noise.
Run: python3 Tools/Terrain/gen_textures.py"""
import os
import numpy as np
from PIL import Image

N = 1024
OUT = os.path.join(os.path.dirname(__file__), '..', '..', 'Assets', '_Project', 'Textures', 'Terrain')
os.makedirs(OUT, exist_ok=True)
rng = np.random.default_rng(7)


def fbm(beta=2.0, aniso=(1.0, 1.0), seed=None):
    """Tileable noise in 0..1 with a 1/f^beta spectrum."""
    r = np.random.default_rng(seed)
    fx = np.fft.fftfreq(N)[:, None] * aniso[0]
    fy = np.fft.fftfreq(N)[None, :] * aniso[1]
    f = np.sqrt(fx ** 2 + fy ** 2)
    f[0, 0] = 1.0
    spec = (r.normal(size=(N, N)) + 1j * r.normal(size=(N, N))) / f ** (beta / 2)
    spec[0, 0] = 0
    a = np.real(np.fft.ifft2(spec))
    a -= a.min()
    return a / a.max()


def ramp(t, stops):
    t = np.clip(t, 0, 1)
    xs = [s[0] for s in stops]
    out = np.zeros(t.shape + (3,))
    for c in range(3):
        out[..., c] = np.interp(t, xs, [s[1][c] for s in stops])
    return out


def hexc(h):
    return tuple(((h >> s) & 255) / 255 for s in (16, 8, 0))


def normal_from(h, strength=3.0):
    gx = np.roll(h, -1, 1) - np.roll(h, 1, 1)
    gy = np.roll(h, -1, 0) - np.roll(h, 1, 0)
    nx, ny, nz = -gx * strength * N / 64, -gy * strength * N / 64, np.ones_like(h)
    ln = np.sqrt(nx ** 2 + ny ** 2 + nz ** 2)
    return np.stack([(nx / ln) * 0.5 + 0.5, (ny / ln) * 0.5 + 0.5, (nz / ln) * 0.5 + 0.5], -1)


def save(name, rgb, h):
    Image.fromarray((np.clip(rgb, 0, 1) * 255).astype(np.uint8)).save(f'{OUT}/{name}.png')
    Image.fromarray((normal_from(h) * 255).astype(np.uint8)).save(f'{OUT}/{name}_n.png')


def grass(name, dark, mid, light, dry, dryamt, seed):
    base = fbm(2.6, seed=seed)
    patch = fbm(3.2, seed=seed + 1)
    blades = fbm(0.6, aniso=(0.25, 1.0), seed=seed + 2)  # fine vertical streaks like blades
    fine = fbm(1.0, seed=seed + 3)
    t = 0.55 * base + 0.25 * blades + 0.2 * fine
    col = ramp(t, [(0.0, hexc(dark)), (0.5, hexc(mid)), (1.0, hexc(light))])
    d = np.clip((patch - (1 - dryamt)) * 5, 0, 1)[..., None]
    col = col * (1 - d) + np.array(hexc(dry)) * (0.8 + 0.4 * fine[..., None]) * d
    col *= (0.88 + 0.24 * fine[..., None])
    save(name, col, 0.5 * blades + 0.5 * fine)


grass('Grass', 0x2b3a1a, 0x475a29, 0x66753a, 0x7d7640, 0.35, 10)
grass('DryGrass', 0x4f532a, 0x76773c, 0x9a9654, 0xa08e52, 0.5, 20)

# bare earth with pebbles
b = fbm(2.2, seed=30); s = fbm(0.8, seed=31)
peb = (fbm(0.2, seed=32) > 0.86).astype(float)
col = ramp(0.6 * b + 0.4 * s, [(0, hexc(0x2f241a)), (0.5, hexc(0x5b4631)), (1, hexc(0x8a6f4e))])
col = col * (1 - 0.35 * peb[..., None]) + np.array(hexc(0xa49a88)) * 0.35 * peb[..., None]
save('Dirt', col, 0.6 * s + 0.4 * peb)

# ripe wheat: rows + heads
rows = 0.5 + 0.5 * np.sin(np.arange(N)[None, :] * 2 * np.pi / (N / 32))
b = fbm(2.0, seed=40); s = fbm(0.7, aniso=(0.3, 1.0), seed=41)
t = 0.5 * b + 0.3 * s + 0.2 * rows
col = ramp(t, [(0, hexc(0x8a6a28)), (0.5, hexc(0xc29a45)), (1, hexc(0xe0c070))])
col *= (0.82 + 0.3 * rows[..., None])
save('Wheat', col, 0.5 * rows + 0.5 * s)

# scorched / churned earth
b = fbm(2.4, seed=50); s = fbm(0.9, seed=51)
col = ramp(0.6 * b + 0.4 * s, [(0, hexc(0x14120f)), (0.5, hexc(0x2e2924)), (1, hexc(0x5a4c3b))])
save('Scorched', col, 0.5 * b + 0.5 * s)

# mud (wet churned track)
b = fbm(2.6, seed=60); s = fbm(1.0, seed=61)
col = ramp(0.55 * b + 0.45 * s, [(0, hexc(0x1d1710)), (0.5, hexc(0x3b2e1f)), (1, hexc(0x5d4a33))])
save('Mud', col, 0.7 * s + 0.3 * b)
print('textures written to', os.path.abspath(OUT))
