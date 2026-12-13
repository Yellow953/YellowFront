"""Ground and leaf textures for the low-poly autumn look (the "B" concept picture).
Run: python3 Tools/Terrain/gen_lowpoly.py"""
import os
import shutil

import numpy as np
from PIL import Image

HERE = os.path.dirname(__file__)
PHOTO = os.path.join(HERE, 'photo')
ASSETS = os.path.join(HERE, '..', '..', 'Assets', '_Project', 'Textures')
rng = np.random.default_rng(11)


def load(name):
    return np.asarray(Image.open(f'{PHOTO}/{name}.jpg').convert('RGB').resize((1024, 1024)), np.float32)


def save(name, rgb, normal, strength=1.0):
    Image.fromarray(np.clip(rgb, 0, 255).astype(np.uint8)).save(f'{ASSETS}/Terrain/{name}.png')
    flat = np.array([128, 128, 255], np.float32)
    n = flat + (normal - flat) * strength if normal is not None else np.broadcast_to(flat, rgb.shape)
    Image.fromarray(np.clip(n, 0, 255).astype(np.uint8)).save(f'{ASSETS}/Terrain/{name}_n.png')


grass, mud = load('grass'), load('mud')
save('LPGrass', grass * [0.80, 0.78, 0.60], load('grass_n'))
save('LPGrassDark', grass * [0.58, 0.58, 0.47], load('grass_n'))
save('LPMud', mud * [0.74, 0.71, 0.64], load('mud_n'), 1.2)
water = np.array([94, 88, 78], np.float32) + (rng.random((256, 256, 1)) - 0.5) * 6
save('LPPuddle', np.asarray(Image.fromarray(np.clip(water, 0, 255).astype(np.uint8)).resize((1024, 1024)), np.float32), None)
for src, dst in (('oakleaf0', 'LPOak'), ('oakleaf2', 'LPOakPale'), ('birchleaf1', 'LPBirch')):
    shutil.copy(f'{PHOTO}/{src}.png', f'{ASSETS}/Foliage/{dst}.png')
print('low-poly textures written')
