"""Gunmetal panels and buttons for the command bar, sliced nine ways by UIKit.
Run: python3 Tools/Terrain/gen_ui.py"""
import os

import numpy as np
from PIL import Image, ImageDraw

OUT = os.path.join(os.path.dirname(__file__), '..', '..', 'Assets', '_Project', 'Resources', 'UI')
os.makedirs(OUT, exist_ok=True)
rng = np.random.default_rng(5)


def metal(w, h, base):
    """Brushed, slightly pitted metal."""
    brush = np.repeat(rng.random((h, w // 16 + 1)), 16, axis=1)[:, :w]
    fine = rng.random((h, w))
    v = 1 + (brush - 0.5) * 0.035 + (fine - 0.5) * 0.12
    return Image.fromarray(np.clip(np.array(base)[None, None, :] * v[..., None], 0, 255).astype(np.uint8), 'RGB').convert('RGBA')


def bevel(d, box, light, dark, width):
    x0, y0, x1, y1 = box
    for i in range(width):
        d.line([(x0 + i, y1 - i), (x0 + i, y0 + i), (x1 - i, y0 + i)], fill=light)
        d.line([(x0 + i, y1 - i), (x1 - i, y1 - i), (x1 - i, y0 + i)], fill=dark)


def rivet(d, x, y):
    d.ellipse([x - 4, y - 3, x + 4, y + 5], fill=(14, 13, 10, 255))
    d.ellipse([x - 4, y - 4, x + 4, y + 4], fill=(122, 108, 74, 255))
    d.ellipse([x - 2, y - 3, x + 1, y], fill=(214, 196, 144, 255))


img = metal(128, 128, (52, 53, 47))
d = ImageDraw.Draw(img)
bevel(d, (0, 0, 127, 127), (150, 130, 84, 255), (60, 50, 30, 255), 3)   # brass outer trim
bevel(d, (3, 3, 124, 124), (20, 19, 15, 255), (92, 90, 78, 255), 3)     # sunk inner step
for x in (13, 114):
    for y in (13, 114):
        rivet(d, x, y)
img.save(f'{OUT}/Panel.png')

img = metal(64, 64, (190, 190, 176))  # light: the button's state colour tints it
d = ImageDraw.Draw(img)
bevel(d, (0, 0, 63, 63), (255, 244, 205, 255), (70, 62, 44, 255), 3)
bevel(d, (3, 3, 60, 60), (60, 58, 48, 255), (225, 220, 195, 255), 1)
img.save(f'{OUT}/Button.png')
print('ui textures written')
