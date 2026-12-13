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


# ---------------------------------------------------------------- photo leaves (CC0, ambientCG) composed into sprays
PHOTO = os.path.join(os.path.dirname(__file__), 'photo')


def leaves(prefix, mean):
    """The cut-out leaves of one species, regraded so their average colour is `mean`."""
    out = []
    for f in sorted(os.listdir(PHOTO)):
        if f.startswith(prefix) and f.endswith('.png'):
            a = np.asarray(Image.open(f'{PHOTO}/{f}').convert('RGBA')).astype(float)
            solid = a[..., 3] > 128
            a[..., :3] *= np.array(mean) / a[..., :3][solid].mean(0)
            out.append(Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), 'RGBA'))
    return out


def stamp(img, leaf_img, x, y, angle, size, light):
    """Paste one leaf of length `size` centred on (x, y), turned and brightened or darkened, with a soft shadow under it."""
    k = size / max(leaf_img.size)
    im = leaf_img.resize((max(1, int(leaf_img.width * k)), max(1, int(leaf_img.height * k))), Image.LANCZOS)
    a = np.asarray(im).astype(float)
    a[..., :3] *= light
    im = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), 'RGBA').rotate(angle, expand=True, resample=Image.BICUBIC)
    at = (int(x - im.width / 2), int(y - im.height / 2))
    shadow = Image.new('RGBA', im.size, (12, 18, 6, 0))
    shadow.putalpha(im.getchannel('A').point(lambda v: int(v * 0.55)))
    img.alpha_composite(shadow, (max(0, at[0] + 8), max(0, at[1] + 12)))
    img.alpha_composite(im, (max(0, at[0]), max(0, at[1])))


def spray(name, set_, mean, count, size, lobes):
    """A leafy branch end: ragged lobes of leaves round a few twigs, darker underneath, lighter on top."""
    img, d = canvas(tuple(int(v * 0.8) for v in mean))
    centres = [(S / 2, S / 2)]
    for i in range(lobes):
        a = i * math.tau / lobes + r.uniform(-0.3, 0.3)
        q = r.uniform(250, 340)
        centres.append((S / 2 + math.cos(a) * q, S / 2 + math.sin(a) * q))
        d.line([(S / 2, S / 2), centres[-1]], fill=(70, 55, 36, 255), width=11)
    kinds = leaves(set_, mean)
    for i in range(count):
        t = i / count  # later leaves lie on top and catch more light
        cx, cy = centres[r.randrange(len(centres))]
        a, q = r.uniform(0, math.tau), 165 * math.sqrt(r.random())
        x, y = cx + math.cos(a) * q, cy + math.sin(a) * q
        x, y = min(S - size, max(size, x)), min(S - size, max(size, y))
        stamp(img, r.choice(kinds), x, y, r.uniform(0, 360), size * r.uniform(0.75, 1.25), 0.55 + 0.7 * t + r.uniform(-0.1, 0.1))
    save(img, name)


spray('LeafCluster', 'oakleaf', (88, 106, 42), 330, 118, 6)
spray('BirchCluster', 'birchleaf', (100, 116, 46), 380, 92, 7)
spray('BushCluster', 'birchleaf', (84, 100, 42), 520, 90, 8)

# pine bough: sprigs raked out from a stem that runs left (trunk) to right (tip)
sprigs = leaves('sprig', (62, 82, 46))
img, d = canvas((48, 64, 36))
d.line([(0, S / 2), (S * 0.9, S / 2)], fill=(58, 42, 28, 255), width=18)
for layer, k in ((0, 0.6), (1, 0.85), (2, 1.12)):
    for i in range(13):
        x = 70 + i * 70 + r.uniform(-20, 20)
        reach = 400 * (1 - (x / S) ** 2) + 90
        for side in (-1, 1):
            sp = r.choice(sprigs)
            if sp.width < sp.height:
                sp = sp.rotate(90, expand=True)
            angle = -side * r.uniform(32, 62)  # PIL turns anticlockwise; sprig tips point left in the photo
            rad = math.radians(abs(angle))
            stamp(img, sp.transpose(Image.FLIP_LEFT_RIGHT), x + math.cos(rad) * reach * 0.4, S / 2 + side * math.sin(rad) * reach * 0.4,
                  angle, reach, k * r.uniform(0.85, 1.15))
save(img, 'PineBough')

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
