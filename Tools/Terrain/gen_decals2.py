"""Art-pass decal textures: shell crater, tyre/track marks, mud splash, oil. RGBA 512 (alpha = coverage).
Run: python3 Tools/Terrain/gen_decals2.py"""
import os
import numpy as np
from PIL import Image

OUT = os.path.join(os.path.dirname(__file__), '..', '..', 'Assets', '_Project', 'Textures', 'Decals')
N = 512
rng = np.random.default_rng(5)


def noise(beta, seed):
    r = np.random.default_rng(seed)
    fx = np.fft.fftfreq(N)[:, None]; fy = np.fft.fftfreq(N)[None, :]
    f = np.sqrt(fx ** 2 + fy ** 2); f[0, 0] = 1
    s = (r.normal(size=(N, N)) + 1j * r.normal(size=(N, N))) / f ** (beta / 2); s[0, 0] = 0
    a = np.real(np.fft.ifft2(s)); a -= a.min(); return a / a.max()


def sm(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)


def save(name, rgb, a):
    img = np.dstack([np.clip(rgb, 0, 1), np.clip(a, 0, 1)])
    Image.fromarray((img * 255).astype(np.uint8), 'RGBA').save(f'{OUT}/{name}.png')


y, x = np.mgrid[0:N, 0:N] / N * 2 - 1
r = np.sqrt(x ** 2 + y ** 2)
n1, n2 = noise(2.2, 1), noise(1.0, 2)
rr = r + (n1 - 0.5) * 0.28

# shell crater: churned dark bowl, raised pale rim, scorch halo, flung soil
bowl = 1 - sm(0.28, 0.46, rr)
rim = sm(0.30, 0.42, rr) * (1 - sm(0.46, 0.62, rr))
halo = (1 - sm(0.45, 0.98, rr + (n2 - 0.5) * 0.25)) * (0.55 + 0.45 * n2)
col = np.zeros((N, N, 3)) + np.array([0.09, 0.075, 0.06])
col = col * (1 - rim[..., None]) + np.array([0.30, 0.24, 0.17]) * (0.8 + 0.4 * n2[..., None]) * rim[..., None]
col = col * (1 - bowl[..., None] * 0.5) + np.array([0.04, 0.035, 0.03]) * bowl[..., None] * 0.5
fling = (noise(0.5, 3) > 0.78) * (1 - sm(0.5, 0.98, rr))
a = np.maximum.reduce([bowl * 0.95, rim * 0.9, halo * 0.75, fling * 0.7])
save('Crater', col, a * (1 - sm(0.9, 1.0, r)))

# scorch (blast mark, no bowl)
a = halo * (1 - sm(0.9, 1.0, r))
save('Blast', np.zeros((N, N, 3)) + np.array([0.04, 0.035, 0.03]), a * 0.85)

# tyre / track marks: two treads running along y, broken by noise; tiles lengthways
ty = np.arange(N)[:, None] / N
tread = lambda cx, w: 1 - sm(w * 0.7, w, np.abs(x - cx))
cleat = 0.65 + 0.35 * (np.sin(ty * 2 * np.pi * 36) > 0)
marks = np.maximum(tread(-0.42, 0.17), tread(0.42, 0.17)) * cleat
marks *= 0.55 + 0.45 * noise(1.5, 4)
col = np.zeros((N, N, 3)) + np.array([0.075, 0.06, 0.045])
save('Track', col, marks * 0.85)

# mud splash: spattered flecks around a centre
sp = noise(0.4, 6)
a = (sp > 0.62 - 0.35 * (1 - sm(0.05, 0.9, r))) * (1 - sm(0.55, 1.0, r + (n1 - 0.5) * 0.3))
save('MudSplash', np.zeros((N, N, 3)) + np.array([0.13, 0.10, 0.07]), a * 0.9)

# oil stain: dark glossy-looking blotch
oil = (1 - sm(0.2, 0.7, r + (n1 - 0.5) * 0.5)) * (0.65 + 0.35 * n2)
save('Oil', np.zeros((N, N, 3)) + np.array([0.035, 0.03, 0.03]), oil * 0.8)
print('decals written')
