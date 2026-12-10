"""Foliage cut-outs (pine bough, leaf cluster, bush), bark and a soft smoke puff.
Run: python3 Tools/Terrain/gen_foliage.py"""
import math
import os
import random

import numpy as np
from PIL import Image, ImageDraw

OUT = os.path.join(os.path.dirname(__file__), '..', '..', 'Assets', '_Project', 'Textures', 'Foliage')
os.makedirs(OUT, exist_ok=True)
S = 1024  # drawn large, saved at 512 for clean edges
r = random.Random(11)


def canvas(rgb):
    img = Image.new('RGBA', (S, S), rgb + (0,))  # transparent pixels keep the leaf colour: no dark fringes
    return img, ImageDraw.Draw(img)


def shade(c, k):
    return tuple(max(0, min(255, int(v * k))) for v in c) + (255,)


def save(img, name):
    img.resize((512, 512), Image.LANCZOS).save(f'{OUT}/{name}.png')


def leaf(d, x, y, a, ln, w, col):
    ca, sa = math.cos(a), math.sin(a)
    pts = [(0, 0), (ln * 0.35, w), (ln, 0), (ln * 0.35, -w)]
    d.polygon([(x + px * ca - py * sa, y + px * sa + py * ca) for px, py in pts], fill=col)


# pine bough: runs left (trunk) to right (tip), needles raked towards the tip
img, d = canvas((52, 66, 36))
for layer, k in ((0, 0.62), (1, 0.85), (2, 1.08)):
    for i in range(46):
        x = 20 + i * 21 + r.uniform(-14, 14)
        spread = 330 * (1 - (x / S) ** 1.7) + 50
        for side in (-1, 1):
            if r.random() < 0.18:
                continue
            ang = side * r.uniform(0.55, 1.05)
            ln = spread * r.uniform(0.5, 1.0)
            bx, by = x, S / 2 + r.uniform(-18, 18)
            for j in range(16):
                t = j / 16
                px, py = bx + math.cos(ang) * ln * t, by + math.sin(ang) * ln * t
                for s2 in (-1, 1):
                    leaf(d, px, py, ang + s2 * r.uniform(0.5, 1.0), r.uniform(28, 52), 4.5, shade((58, 78, 42), k * r.uniform(0.8, 1.2)))
d.line([(0, S / 2), (S * 0.88, S / 2)], fill=(52, 38, 26, 255), width=14)
save(img, 'PineBough')


def cluster(name, base, n, size, radius):
    img, d = canvas(base)
    for i in range(14):  # twigs
        a = r.uniform(0, math.tau)
        d.line([(S / 2, S / 2), (S / 2 + math.cos(a) * radius * 0.8, S / 2 + math.sin(a) * radius * 0.8)], fill=(66, 52, 34, 255), width=6)
    for i in range(n):
        a, q = r.uniform(0, math.tau), radius * math.sqrt(r.random())
        x, y = S / 2 + math.cos(a) * q, S / 2 + math.sin(a) * q
        k = 0.62 + 0.55 * (i / n) + r.uniform(-0.12, 0.12) + (0.14 if y < S / 2 else -0.08)
        leaf(d, x, y, r.uniform(0, math.tau), size * r.uniform(0.7, 1.3), size * 0.3, shade(base, k))
    save(img, name)


cluster('LeafCluster', (94, 108, 50), 620, 74, 440)
cluster('BushCluster', (86, 96, 44), 900, 54, 450)

# winter: snow-laden pine bough and bare twigs
img = Image.open(f'{OUT}/PineBough.png').convert('RGBA').resize((S, S))
d = ImageDraw.Draw(img)
alpha = np.asarray(img)[:, :, 3]
for i in range(2600):
    x, y = r.randrange(S), int(r.gauss(S / 2, S * 0.17))
    if 0 <= y < S and alpha[y, x] > 128 and y < S / 2 + 60:
        k = r.uniform(0.86, 1.0)
        d.ellipse([x - r.uniform(7, 20), y - r.uniform(4, 10), x + r.uniform(7, 20), y + r.uniform(4, 10)],
                  fill=(int(222 * k), int(228 * k), int(236 * k), 255))
save(img, 'PineBoughSnow')

img, d = canvas((96, 82, 70))


def twig(x, y, a, ln, w, depth):
    ex, ey = x + math.cos(a) * ln, y + math.sin(a) * ln
    d.line([(x, y), (ex, ey)], fill=shade((82, 66, 54), r.uniform(0.8, 1.15)), width=max(3, int(w)))
    if w > 6:
        d.line([(x, y - w * 0.4), (ex, ey - w * 0.4)], fill=(214, 220, 228, 255), width=max(2, int(w * 0.35)))
    if depth:
        for i in range(3):
            twig(x + (ex - x) * (0.35 + 0.3 * i), y + (ey - y) * (0.35 + 0.3 * i), a + r.uniform(-1.0, 1.0), ln * r.uniform(0.45, 0.7), w * 0.58, depth - 1)


for k in range(7):
    twig(S / 2, S / 2, k * math.tau / 7 + r.uniform(-0.3, 0.3), r.uniform(300, 440), 15, 3)
save(img, 'Twigs')

# bark: vertical furrows
rng = np.random.default_rng(3)
streak = np.repeat(rng.random((16, 256)), 32, axis=0)
fine = rng.random((512, 256))
t = 0.75 * streak[:512] + 0.25 * fine
col = np.stack([48 + 52 * t, 38 + 40 * t, 28 + 28 * t], -1)
Image.fromarray(col.astype(np.uint8)).save(f'{OUT}/Bark.png')
birch = np.stack([185 + 40 * fine, 180 + 40 * fine, 166 + 40 * fine], -1)
for i in range(90):
    y, x = rng.integers(0, 500), rng.integers(0, 230)
    birch[y:y + rng.integers(3, 9), x:x + rng.integers(14, 60)] *= 0.3
Image.fromarray(birch.astype(np.uint8)).save(f'{OUT}/BirchBark.png')

# smoke / dust puff: soft lumpy disc
n = 256
yy, xx = np.mgrid[0:n, 0:n] / (n - 1) * 2 - 1
f = np.fft.fftfreq(n)
mag = np.sqrt(f[:, None] ** 2 + f[None, :] ** 2)
mag[0, 0] = 1
noise = np.real(np.fft.ifft2((rng.normal(size=(n, n)) + 1j * rng.normal(size=(n, n))) / mag ** 1.7))
noise = (noise - noise.min()) / np.ptp(noise)
a = np.clip(1 - np.sqrt(xx ** 2 + yy ** 2), 0, 1) ** 0.8 * np.clip(0.35 + 1.2 * noise, 0, 1)
puff = np.dstack([np.full((n, n), 255)] * 3 + [a * 255])
Image.fromarray(puff.astype(np.uint8), 'RGBA').save(f'{OUT}/Puff.png')
print('foliage textures written')
