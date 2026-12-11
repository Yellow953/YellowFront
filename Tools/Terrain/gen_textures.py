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
    t = 0.5 + (base - 0.5) * 0.65 + (blades - 0.5) * 0.12 + (fine - 0.5) * 0.1
    col = ramp(t, [(0.0, hexc(dark)), (0.5, hexc(mid)), (1.0, hexc(light))])
    d = np.clip((patch - (1 - dryamt)) * 5, 0, 1)[..., None]
    col = col * (1 - d) + np.array(hexc(dry)) * (0.8 + 0.4 * fine[..., None]) * d
    col *= (0.96 + 0.08 * fine[..., None])
    save(name, col, 0.5 * blades + 0.5 * fine)


grass('Grass', 0x3d4528, 0x4a532f, 0x576038, 0x5e5e38, 0.2, 10)
grass('DryGrass', 0x515432, 0x60613a, 0x707044, 0x72683f, 0.25, 20)

# bare earth with pebbles
b = fbm(2.2, seed=30); s = fbm(0.8, seed=31)
peb = (fbm(0.2, seed=32) > 0.86).astype(float)
col = ramp(0.5 + (b - 0.5) * 0.8 + (s - 0.5) * 0.2, [(0, hexc(0x43392b)), (0.5, hexc(0x5a4e3b)), (1, hexc(0x72634b))])
col = col * (1 - 0.1 * peb[..., None]) + np.array(hexc(0x8d8371)) * 0.1 * peb[..., None]
save('Dirt', col, 0.6 * s + 0.4 * peb)

# ripe wheat: rows + heads
rows = 0.5 + 0.5 * np.sin(np.arange(N)[None, :] * 2 * np.pi / (N / 32))
b = fbm(2.0, seed=40); s = fbm(0.7, aniso=(0.3, 1.0), seed=41)
t = 0.5 * b + 0.3 * s + 0.2 * rows
col = ramp(t, [(0, hexc(0x7d6a36)), (0.5, hexc(0x9c8547)), (1, hexc(0xb59d5c))])
col *= (0.9 + 0.16 * rows[..., None])
save('Wheat', col, 0.5 * rows + 0.5 * s)

# scorched / churned earth
b = fbm(2.4, seed=50); s = fbm(0.9, seed=51)
col = ramp(0.6 * b + 0.4 * s, [(0, hexc(0x14120f)), (0.5, hexc(0x2e2924)), (1, hexc(0x5a4c3b))])
save('Scorched', col, 0.5 * b + 0.5 * s)

# mud (wet churned track)
b = fbm(2.6, seed=60); s = fbm(1.0, seed=61)
col = ramp(0.55 * b + 0.45 * s, [(0, hexc(0x362d20)), (0.5, hexc(0x463a29)), (1, hexc(0x584a35))])
save('Mud', col, 0.7 * s + 0.3 * b)
# grass tuft billboard (alpha cut-out)
from PIL import ImageDraw
tuft = Image.new('RGBA', (256, 256), (86, 104, 46, 0))
d = ImageDraw.Draw(tuft)
for i in range(46):
    x0 = 128 + rng.uniform(-70, 70)
    tip = (x0 + rng.uniform(-60, 60), 256 - rng.uniform(90, 250))
    w = rng.uniform(5, 10)
    k = rng.uniform(0.8, 1.25)
    d.polygon([(x0 - w / 2, 256), (x0 + w / 2, 256), tip], fill=(int(84 * k), int(96 * k), int(52 * k), 255))
tuft.save(f'{OUT}/GrassTuft.png')

# ---------------------------------------------------------------- winter (Moscow)
b = fbm(2.8, seed=70); s = fbm(1.1, seed=71)
save('Snow', ramp(0.65 * b + 0.35 * s, [(0, hexc(0xaab4c2)), (0.5, hexc(0xc9d0d8)), (1, hexc(0xe6e9ee))]), 0.6 * b + 0.4 * s)
b = fbm(2.4, seed=72); s = fbm(0.9, seed=73)
save('SnowDirty', ramp(0.55 * b + 0.45 * s, [(0, hexc(0x6a645a)), (0.45, hexc(0x9c9a97)), (1, hexc(0xd6d9de))]), 0.5 * b + 0.5 * s)
b = fbm(2.2, seed=74); s = fbm(0.7, seed=75)
save('Slush', ramp(0.6 * b + 0.4 * s, [(0, hexc(0x2c2824)), (0.5, hexc(0x57524b)), (1, hexc(0x8f8e8c))]), 0.4 * b + 0.6 * s)


# ---------------------------------------------------------------- city ground
def setts(name, cell, gap, stops, seed, offset=True):
    r = np.random.default_rng(seed)
    yy, xx = np.mgrid[0:N, 0:N]
    row = yy // cell
    xs = (xx + (row % 2) * (cell // 2 if offset else 0)) % N
    col = xs // cell
    shade = r.random((N // cell + 1, N // cell + 1))[row, col]
    u, v = (xs % cell) / cell - 0.5, (yy % cell) / cell - 0.5
    stone = np.clip((0.5 - gap - np.maximum(np.abs(u), np.abs(v))) * 14, 0, 1)
    grit = fbm(0.8, seed=seed + 1)
    t = 0.2 + 0.5 * shade * stone + 0.3 * grit
    rgb = ramp(t, stops) * (0.55 + 0.45 * stone)[..., None]
    save(name, rgb, stone * (0.8 + 0.2 * shade) + 0.2 * grit)


setts('Cobble', 64, 0.07, [(0, hexc(0x2a2825)), (0.5, hexc(0x58544d)), (1, hexc(0x8d867a))], 80)
setts('Pavement', 256, 0.015, [(0, hexc(0x45433e)), (0.5, hexc(0x6c6961)), (1, hexc(0x928d82))], 82, offset=False)
b = fbm(2.0, seed=90); s = fbm(0.35, seed=91)
save('Asphalt', ramp(0.45 * b + 0.55 * s, [(0, hexc(0x1b1b1b)), (0.5, hexc(0x35342f)), (1, hexc(0x57544c))]), s)


def rubble(name, stops, seed, count):
    from PIL import ImageDraw
    r = np.random.default_rng(seed)
    base = ramp(fbm(2.0, seed=seed), stops)
    img = Image.fromarray((base * 255).astype(np.uint8))
    height = Image.new('L', (N, N), 60)
    d, h = ImageDraw.Draw(img), ImageDraw.Draw(height)
    colours = [(112, 84, 68), (108, 100, 88), (92, 86, 78), (126, 118, 104), (82, 76, 68)]
    for i in range(count):
        x, y, size = r.uniform(0, N), r.uniform(0, N), r.uniform(5, 24)
        ang = r.uniform(0, 6.28)
        pts = [(x + np.cos(ang + k * 6.28 / 4 + r.uniform(-.5, .5)) * size * r.uniform(.5, 1.2),
                y + np.sin(ang + k * 6.28 / 4 + r.uniform(-.5, .5)) * size * r.uniform(.4, 1.0)) for k in range(4)]
        c = colours[r.integers(len(colours))]
        k = r.uniform(0.7, 1.15)
        d.polygon([(px + 2, py + 2) for px, py in pts], fill=(52, 46, 39))
        d.polygon(pts, fill=tuple(int(v * k) for v in c))
        h.polygon(pts, fill=int(150 + 90 * r.random()))
    save(name, np.asarray(img) / 255.0, np.asarray(height) / 255.0)


rubble('Rubble', [(0, hexc(0x2f2a25)), (0.5, hexc(0x4d463d)), (1, hexc(0x6f665a))], 95, 900)
rubble('Dust', [(0, hexc(0x4a4036)), (0.5, hexc(0x6a5d4e)), (1, hexc(0x8b7c68))], 96, 160)

print('textures written to', os.path.abspath(OUT))
