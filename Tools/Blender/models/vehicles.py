"""Scout cars, KV-1, tank destroyers, anti-tank guns and rocket artillery, in metres (x right, y up, z forward).
Run: blender -b --python Tools/Blender/models/vehicles.py -- <Id> [<Id> ...]"""
import math
import os
import sys

sys.path.append(os.path.join(os.path.dirname(__file__), '..'))
sys.path.append(os.path.dirname(__file__))
import lib  # noqa: E402
from lib import Part, export  # noqa: E402
from parts import antenna, gun, headlight, mg, tracks, axles  # noqa: E402
from vkit import crew, mirror, road_wheel, start, wheel  # noqa: E402


def sdkfz222():
    start('german')
    b = Part('body')
    low = mirror([(0.55, 2.35), (1.0, 1.2), (1.0, -1.5), (0.6, -2.3)])
    mid = mirror([(0.7, 2.25), (1.2, 1.1), (1.2, -1.5), (0.75, -2.35)])
    top = mirror([(0.45, 1.5), (0.82, 0.8), (0.82, -1.25), (0.5, -1.9)])
    b.loft('paint', low, 0.55, mid, 1.15, bevel=0.03)
    b.loft('paint', mid, 1.15, top, 1.75, bevel=0.03)
    for s in (-1, 1):
        for z in (1.55, -1.55):
            wheel(b, s, 1.08, z, 0.52, 0.34)
            b.prism('paint', [(z - 0.66, 0.95), (z - 0.4, 1.2), (z + 0.4, 1.2), (z + 0.66, 0.95), (z + 0.56, 0.93), (z + 0.34, 1.12), (z - 0.34, 1.12), (z - 0.56, 0.93)], 0.46, x=s * 1.12, bevel=0.015)
        b.box('paint', (0.34, 0.3, 0.9), (s * 1.08, 0.82, 0.0), bevel=0.04)
        headlight(b, s * 0.82, 1.3, 1.85, 0.1)
        b.box('dark', (0.26, 0.1, 0.05), (s * 0.36, 1.45, 1.78), bevel=0.0)
        b.box('accent', (0.012, 0.3, 0.7), (s * 1.19, 1.0, -0.65), bevel=0.0)
    b.box('dark', (0.8, 0.03, 0.55), (0, 1.76, -1.45), bevel=0.0)
    b.box('accent', (0.6, 0.012, 0.3), (0, 1.8, -1.4), bevel=0.0)
    antenna(b, -0.7, 1.75, -1.2, 1.5)
    t = Part('turret', origin=(0, 1.75, -0.1))
    lo = mirror([(0.4, 0.8), (0.82, 0.25), (0.72, -0.62), (0.35, -0.8)])
    hi = mirror([(0.3, 0.55), (0.62, 0.18), (0.56, -0.5), (0.28, -0.62)])
    t.loft('paint', [(x, z - 0.1) for x, z in lo], 1.75, [(x, z - 0.1) for x, z in hi], 2.25, bevel=0.02)
    for s in (-1, 1):   # wire-mesh anti-grenade screens, propped open
        for k in range(5):
            t.tube('metal', [(s * 0.6, 2.27, -0.6 + k * 0.28), (s * 0.2, 2.48, -0.6 + k * 0.28)], 0.012, seg=4)
        t.tube('metal', [(s * 0.2, 2.48, -0.6), (s * 0.2, 2.48, 0.52)], 0.018, seg=4)
        t.tube('metal', [(s * 0.6, 2.27, -0.6), (s * 0.6, 2.27, 0.52)], 0.018, seg=4)
    t.box('paint', (0.34, 0.28, 0.22), (0, 1.85, 0.62), bevel=0.05)
    gun(t, 2.0, 0.65, 1.85, 0.035, mat='metal', sleeves=1)
    t.cyl('metal', 0.022, 0.7, (0.2, 1.98, 0.95), axis='z', seg=6)
    t.box('accent', (0.4, 0.012, 0.3), (0, 2.26, -0.55), bevel=0.0)
    export([b, t], 'GermanScout', 'Units', texture=1024, muzzle=(0, 2.0, 1.9))


def ba64():
    start('soviet')
    b = Part('body')
    low = mirror([(0.4, 1.9), (0.62, 0.9), (0.62, -1.2), (0.45, -1.75)])
    mid = mirror([(0.55, 1.8), (0.9, 0.8), (0.9, -1.2), (0.62, -1.8)])
    top = mirror([(0.3, 0.75), (0.55, 0.3), (0.55, -0.95), (0.35, -1.35)])
    b.loft('paint', low, 0.55, mid, 1.1, bevel=0.03)
    b.loft('paint', mid, 1.1, top, 1.72, bevel=0.03)
    for s in (-1, 1):
        for z in (1.25, -1.15):
            wheel(b, s, 0.92, z, 0.47, 0.28)
            b.prism('paint', [(z - 0.6, 0.85), (z - 0.36, 1.08), (z + 0.36, 1.08), (z + 0.6, 0.85), (z + 0.5, 0.84), (z + 0.3, 1.0), (z - 0.3, 1.0), (z - 0.5, 0.84)], 0.38, x=s * 0.95, bevel=0.012)
        headlight(b, s * 0.62, 1.18, 1.62, 0.09)
        b.box('dark', (0.2, 0.09, 0.05), (s * 0.24, 1.42, 1.3), bevel=0.0)
        b.box('accent', (0.012, 0.28, 0.6), (s * 0.91, 0.95, 0.0), bevel=0.0)
    wheel(b, 1, 0.0, -1.95, 0.42, 0.2)
    b.box('accent', (0.6, 0.012, 0.4), (0, 1.73, -0.9), bevel=0.0)
    t = Part('turret', origin=(0, 1.72, 0.0))
    ring = [(0.55 * math.sin(k * math.tau / 8), 0.55 * math.cos(k * math.tau / 8)) for k in range(8)]
    t.loft('paint', ring, 1.72, [(x * 0.82, z * 0.82) for x, z in ring], 2.12, bevel=0.02)
    t.cyl('dark', 0.42, 0.03, (0, 2.13, 0), seg=16)
    t.box('paint', (0.26, 0.22, 0.18), (0, 1.84, 0.48), bevel=0.04)
    t.cyl('metal', 0.04, 0.8, (0, 1.95, 0.95), axis='z', seg=8)
    t.cyl('dark', 0.16, 0.06, (0, 2.08, 0.55), seg=12)   # DT pan magazine
    export([b, t], 'SovietScout', 'Units', texture=1024, muzzle=(0, 1.95, 1.4))


def kv1():
    start('soviet', mud=1.35)
    b = Part('body')
    b.prism('dark', [(3.0, 0.45), (3.3, 0.7), (-3.2, 0.7), (-3.0, 0.45)], 2.0, bevel=0.02)
    b.prism('paint', [(3.35, 0.95), (2.9, 0.5), (-3.0, 0.5), (-3.35, 1.0), (-3.35, 1.45), (-2.4, 1.65), (2.1, 1.65), (2.5, 1.45), (3.35, 1.1)], 2.2, bevel=0.035)
    b.box('paint', (3.2, 0.22, 5.6), (0, 1.3, -0.35), bevel=0.03)   # wide track guards
    b.box('paint', (2.0, 0.34, 0.14), (0, 1.5, 2.3), bevel=0.02)
    b.box('dark', (0.3, 0.12, 0.05), (-0.4, 1.62, 2.38), bevel=0.0)
    b.cyl('dark', 0.13, 0.1, (0.5, 1.6, 2.4), axis='z', seg=10)
    for x in (-0.55, 0.55):
        b.box('dark', (0.85, 0.03, 1.1), (x, 1.66, -2.0), bevel=0.0)
        for i in range(7):
            b.box('paint', (0.83, 0.03, 0.06), (x, 1.69, -2.45 + i * 0.15), bevel=0.0)
        b.cyl('rust', 0.11, 0.3, (x, 1.7, -2.9), axis='z', seg=8)
    b.box('accent', (0.9, 0.012, 0.45), (0, 1.66, -1.2), bevel=0.0)
    road = [2.35, 1.45, 0.55, -0.35, -1.25, -2.15]
    tracks(b, x=1.35, width=0.68, road=road, road_r=0.33, idler=(3.05, 0.55, 0.38), sprocket=(-2.95, 0.68, 0.4), pitch=0.19, road_mat='paint', top_y=1.18)
    for s in (-1, 1):
        for z in road:
            road_wheel(b, s, 1.42, z, 0.4, 0.33, 0.24, holes=6)
        for z, ln in ((1.6, 1.0), (0.2, 1.0), (-1.4, 1.2)):
            b.box('paint', (0.4, 0.28, ln), (s * 1.4, 1.52, z), bevel=0.03)
        b.box('tyre', (0.6, 0.35, 0.04), (s * 1.35, 0.6, 3.45), bevel=0.0)
    t = Part('turret', origin=(0, 1.66, 0.3))
    t.cyl('dark', 1.05, 0.1, (0, 1.7, 0.3), seg=28)
    low = mirror([(0.6, 1.55), (1.15, 0.75), (1.15, -0.7), (0.7, -1.25)])
    top = mirror([(0.5, 1.35), (0.98, 0.65), (0.98, -0.65), (0.6, -1.1)])
    t.loft('paint', low, 1.66, top, 2.55, bevel=0.05)
    t.box('paint', (0.85, 0.6, 0.35), (0, 1.8, 1.5), bevel=0.12)
    t.cyl('paint', 0.22, 0.35, (0, 2.08, 1.72), axis='z', seg=14, bevel=0.03)
    gun(t, 2.08, 1.75, 4.3, 0.08, mat='metal', sleeves=3)
    for x in (-0.45, 0.45):
        t.cyl('paint', 0.32, 0.12, (x, 2.62, -0.25), seg=16, bevel=0.02)
    t.box('dark', (0.18, 0.14, 0.12), (0.0, 2.55, 0.7), bevel=0.01)
    t.box('accent', (0.7, 0.012, 0.5), (0, 2.56, -0.85), bevel=0.0)
    for s in (-1, 1):
        t.box('accent', (0.014, 0.28, 0.6), (s * 1.09, 2.0, 0.0), bevel=0.0)
        t.tube('metal', [(s * 1.14, 2.15, -0.7), (s * 1.24, 2.3, -0.6), (s * 1.24, 2.3, 0.55), (s * 1.14, 2.2, 0.7)], 0.025, seg=5)
    antenna(t, -0.7, 2.55, -0.6, 1.3)
    export([b, t], 'SovietKV1', 'Units', texture=1536, muzzle=(0, 2.08, 4.35))


def stug():
    start('german', mud=1.3)
    b = Part('body')
    b.prism('paint', [(2.7, 0.9), (2.45, 0.44), (-2.55, 0.44), (-2.8, 0.85), (-2.8, 1.3), (2.2, 1.34), (2.75, 1.1)], 2.3, bevel=0.035)
    b.box('paint', (2.9, 0.08, 5.3), (0, 1.24, -0.05), bevel=0.02)   # fenders
    # low fixed casemate
    low = mirror([(1.0, 1.35), (1.4, 0.8), (1.4, -1.1), (1.1, -1.35)])
    top = mirror([(0.9, 1.0), (1.18, 0.65), (1.18, -0.95), (0.95, -1.15)])
    b.loft('paint', low, 1.3, top, 2.05, bevel=0.04)
    b.box('paint', (2.2, 0.06, 1.3), (0, 1.33, -2.05), bevel=0.01)
    for x in (-0.55, 0.55):
        b.box('dark', (0.75, 0.03, 0.9), (x, 1.39, -2.05), bevel=0.0)
        for i in range(6):
            b.box('paint', (0.73, 0.03, 0.05), (x, 1.42, -2.42 + i * 0.15), bevel=0.0)
    # offset gun in a Saukopf mantlet
    GY = 1.72
    b.box('paint', (0.7, 0.5, 0.45), (0.22, GY - 0.25, 1.35), bevel=0.16)
    b.cyl('paint', 0.17, 0.35, (0.22, GY, 1.65), axis='z', seg=12, bevel=0.03)
    gun(b, GY, 1.7, 4.0, 0.065, mat='metal', x=0.22, brake=True, sleeves=2)
    b.cyl('paint', 0.34, 0.2, (-0.62, 2.14, -0.4), seg=16, bevel=0.02)
    mg(b, 0.55, 2.02, -0.1, 0.9, shield=True)
    road = [1.9, 1.25, 0.45, -0.25, -1.05, -1.75]
    tracks(b, x=1.22, width=0.4, road=road, road_r=0.28, idler=(-2.6, 0.55, 0.32), sprocket=(2.5, 0.62, 0.36), pitch=0.15, road_mat='paint', top_y=0.98)
    for s in (-1, 1):
        for i in range(7):   # side skirts
            z1 = 2.3 - i * 0.7
            b.box('paint', (0.035, 0.7 - (0.08 if i % 3 == 2 else 0), 0.66), (s * 1.55, 0.62 + (0.08 if i % 3 == 2 else 0), z1 - 0.33), bevel=0.012)
        b.tube('metal', [(s * 1.54, 1.34, 2.3), (s * 1.54, 1.34, -2.55)], 0.02, seg=5)
        b.box('accent', (0.016, 0.24, 0.6), (s * 1.575, 0.95, -0.2), bevel=0.0)
        b.box('paint', (0.3, 0.24, 0.9), (s * 1.25, 1.32, -1.95), bevel=0.03)
    b.box('accent', (0.7, 0.012, 0.45), (0.05, 2.06, -0.65), bevel=0.0)
    antenna(b, 0.9, 2.05, -0.95, 1.4)
    export([b], 'GermanStuG', 'Units', texture=1536, muzzle=(0.22, GY, 4.05))


def su85():
    start('soviet', mud=1.35)
    b = Part('body')
    TX = 1.27
    b.prism('dark', [(2.5, 0.42), (2.9, 0.62), (-2.8, 0.62), (-2.6, 0.42)], 1.9, bevel=0.02)
    b.prism('paint', [(2.95, 0.88), (2.55, 0.46), (-2.75, 0.46), (-2.97, 0.9), (-2.97, 1.5), (2.2, 1.5)], 2.25, bevel=0.03)
    # one sloped casemate continuing the glacis
    b.prism('paint', [(2.98, 0.95), (1.55, 2.2), (-0.6, 2.2), (-1.25, 1.5), (-1.25, 1.35), (2.6, 0.95)], 2.55, bevel=0.05,
            taper=lambda y: 1.0 - 0.18 * max(0.0, min(1.0, (y - 1.4) / 0.8)))
    GY = 1.7
    b.box('paint', (0.8, 0.58, 0.55), (0.25, GY - 0.3, 1.9), bevel=0.18)
    b.cyl('paint', 0.2, 0.4, (0.25, GY, 2.35), axis='z', seg=12, bevel=0.03)
    gun(b, GY, 2.4, 5.0, 0.085, mat='metal', x=0.25, sleeves=2)
    b.cyl('paint', 0.34, 0.16, (0.62, 2.26, 0.1), seg=16, bevel=0.02)
    b.cyl('paint', 0.27, 0.07, (-0.55, 2.22, -0.1), seg=14, bevel=0.015)
    b.box('dark', (0.4, 0.1, 0.06), (-0.62, 1.86, 1.92), bevel=0.0)
    for i in range(7):
        for x in (-0.55, 0.55):
            b.box('dark', (0.95, 0.03, 0.09), (x, 1.52, -1.55 - i * 0.18), bevel=0.0)
    road = [2.1 - i * 1.0 for i in range(5)]
    tracks(b, x=TX, width=0.5, road=road, road_r=0.4, idler=(2.85, 0.5, 0.36), sprocket=(-2.82, 0.62, 0.36), pitch=0.17, road_mat='paint', top_y=1.1)
    for s in (-1, 1):
        for z in road:
            road_wheel(b, s, TX - 0.04, z, 0.47, 0.4)
        b.prism('paint', [(2.75, 1.14), (2.55, 1.28), (-2.5, 1.28), (-2.75, 1.14)], 0.7, x=s * TX, bevel=0.02)
        for z in (-0.5, -1.55):
            b.cyl('paint', 0.19, 0.95, (s * 1.42, 1.48, z), axis='z', seg=12, bevel=0.02)
        b.box('accent', (0.016, 0.26, 0.7), (s * 1.19, 1.62, 0.2), bevel=0.0)
        b.cyl('rust', 0.1, 0.6, (s * 0.95, 1.35, -3.15), axis='z', seg=8)
    for x in (-0.62, 0.62):
        b.cyl('paint', 0.24, 0.62, (x, 1.1, -3.16), axis='x', seg=14, bevel=0.015)
    b.box('accent', (0.9, 0.012, 0.6), (0, 2.21, -0.2), bevel=0.0)
    export([b], 'SovietSU85', 'Units', texture=1536, muzzle=(0.25, GY, 5.05))


def carriage(b, half, r=0.55, trail=2.2):
    """Two wheels, an axle and split trails: the base of a towed gun."""
    for s in (-1, 1):
        wheel(b, s, half, 0.0, r, 0.22)
        b.tube('paint', [(s * 0.28, r, -0.1), (s * 0.75, 0.3, -1.3), (s * 1.05, 0.12, -trail)], 0.085, seg=8)
        b.box('metal', (0.3, 0.3, 0.08), (s * 1.08, 0.0, -trail - 0.08), bevel=0.01)
    b.cyl('metal', 0.08, half * 2, (0, r, 0.0), axis='x', seg=8)
    b.box('paint', (0.7, 0.3, 0.6), (0, r - 0.05, 0.0), bevel=0.06)


def at_gun(uid, c, low):
    start(c, mud=0.9, ao=0.4)
    b = Part('body')
    carriage(b, 1.0)
    GY = 1.05 if low else 1.2
    for s in (-1, 1):   # two-layer sloped shield with a notch for the barrel
        b.hexa('paint', [(s * 0.14, 0.5, 0.42), (s * 0.95, 0.5, 0.3), (s * 0.95, 0.5, 0.36), (s * 0.14, 0.5, 0.48)],
               [(s * 0.14, GY + 0.5, 0.2), (s * 0.86, GY + 0.34, 0.08), (s * 0.86, GY + 0.34, 0.14), (s * 0.14, GY + 0.5, 0.26)])
        b.box('accent', (0.42, 0.2, 0.012), (s * 0.55, GY - 0.05, 0.4), bevel=0.0)
    b.box('metal', (0.22, 0.24, 1.0), (0, GY - 0.12, -0.3), bevel=0.04)   # breech
    b.cyl('paint', 0.11, 1.0, (0, GY - 0.13, 0.75), axis='z', seg=10, bevel=0.02)   # recoil cylinder
    gun(b, GY, 0.2, 3.1 if low else 3.3, 0.058, mat='paint', brake=True, sleeves=0)
    for i, x in enumerate((-1.45, -1.55, -1.35)):   # ready rounds
        b.cyl('brass', 0.06, 0.6, (x, 0.06 + i * 0.001, -0.9 - i * 0.18), axis='z', seg=8)
    b.box('timber', (0.45, 0.3, 0.8), (1.5, 0.0, -1.0), bevel=0.02)
    crew(b, c, -0.55, -0.85, 8, crouch=0.7)
    crew(b, c, 0.6, -1.15, -12, crouch=0.45)
    export([b], uid, 'Units', texture=1536, muzzle=(0, GY, 3.4 if low else 3.55))


def nebelwerfer():
    start('german', mud=0.9, ao=0.3)
    b = Part('body')
    carriage(b, 0.85, 0.48, 1.8)
    with b.rot((0, 0.95, 0.0), pitch=18):
        for k in range(6):   # six barrels in a hexagon
            a = k * math.tau / 6
            x, y = 0.34 * math.sin(a), 1.2 + 0.34 * math.cos(a)
            b.cyl('paint', 0.15, 1.9, (x, y, 0.15), axis='z', seg=12)
            b.cyl('dark', 0.11, 0.02, (x, y, 1.11), axis='z', seg=12)
            b.cyl('dark', 0.11, 0.02, (x, y, -0.81), axis='z', seg=12)
        for z in (-0.5, 0.75):
            b.lathe('metal', [(-0.04, 0.48), (-0.04, 0.53), (0.04, 0.53), (0.04, 0.48)], (0, 1.2, z), seg=18, axis='y') if False else None
            for k in range(6):
                a, c = k * math.tau / 6, (k + 1) * math.tau / 6
                b.tube('metal', [(0.34 * math.sin(a), 1.2 + 0.34 * math.cos(a), z), (0.34 * math.sin(c), 1.2 + 0.34 * math.cos(c), z)], 0.045, seg=5)
        b.box('metal', (0.14, 0.45, 0.3), (0, 0.6, 0.0), bevel=0.02)
    for s in (-1, 1):
        b.box('accent', (0.3, 0.012, 0.5), (s * 0.85, 1.0, 0.0), bevel=0.0)
    for i in range(3):   # spare rockets on the ground
        b.cyl('warhead', 0.1, 0.8, (1.5 + i * 0.24, 0.1, -0.7), axis='z', seg=10, bevel=0.03)
    crew(b, 'german', -1.15, -1.1, 25, crouch=0.6)
    crew(b, 'german', 0.75, -1.5, -20, crouch=0.2)
    export([b], 'GermanNebelwerfer', 'Units', texture=1536, muzzle=(0, 1.55, 1.2))


def katyusha():
    """BM-13 rails on a ZIS truck."""
    start('soviet', mud=1.15, ao=0.4)
    b = Part('body')
    axles(b, 0.98, (1.95, -1.55), 0.5, 0.34, seg=16, tread=14)
    b.box('dark', (1.7, 0.18, 6.0), (0, 0.66, -0.2), bevel=0.0)
    b.prism('paint', [(1.25, 1.0), (3.0, 1.0), (3.05, 1.45), (2.9, 1.75), (1.25, 1.78)], 1.15, bevel=0.07)
    b.box('metal', (0.9, 0.85, 0.08), (0, 0.98, 3.05), bevel=0.02)
    for i in range(7):
        b.box('dark', (0.04, 0.78, 0.04), (-0.36 + i * 0.12, 1.0, 3.1), bevel=0.0)
    for s in (-1, 1):
        b.prism('paint', [(1.25, 1.1), (1.45, 1.2), (2.45, 1.2), (2.8, 1.0), (2.85, 0.85), (2.65, 0.85), (2.4, 1.0), (1.5, 1.0), (1.25, 0.9)], 0.42, x=s * 0.98, bevel=0.03)
        headlight(b, s * 0.95, 1.38, 2.7, 0.12)
    b.prism('paint', [(-0.15, 0.95), (1.3, 0.95), (1.3, 1.55), (1.18, 2.4), (-0.05, 2.4), (-0.15, 2.3)], 1.9, bevel=0.06)
    for s in (-1, 1):
        b.box('glass', (0.03, 0.5, 1.0), (s * 0.965, 1.75, 0.55), bevel=0.0)
        b.box('accent', (0.012, 0.3, 0.8), (s * 0.975, 1.0, 0.45), bevel=0.0)
    b.box('glass', (1.5, 0.52, 0.04), (0, 1.79, 1.27), bevel=0.0)
    b.box('accent', (1.0, 0.012, 0.8), (0, 2.405, 0.5), bevel=0.0)
    b.box('paint', (2.2, 0.16, 2.9), (0, 1.0, -1.7), bevel=0.02)
    b.box('paint', (1.2, 0.5, 1.2), (0, 1.16, -1.5), bevel=0.04)   # launcher turntable
    with b.rot((0, 2.0, -1.2), pitch=13):
        for y, x in [(2.05, -0.75 + i * 0.5) for i in range(4)] + [(2.55, -0.75 + i * 0.5) for i in range(4)]:
            b.box('metal', (0.09, 0.12, 4.8), (x, y, -0.5), bevel=0.0)
            for z in (-2.2, -0.6):   # rockets on the rails
                off = 0.19 if y > 2.3 else -0.13
                b.cyl('warhead', 0.085, 1.4, (x, y + off, z + 0.6), axis='z', seg=8)
                b.skin('metal', [(z + 1.3, [(x + 0.085 * math.sin(k * math.tau / 8), y + off + 0.085 * math.cos(k * math.tau / 8)) for k in range(8)]),
                                 (z + 1.55, [(x + 0.012 * math.sin(k * math.tau / 8), y + off + 0.012 * math.cos(k * math.tau / 8)) for k in range(8)])])
                for dx, dy in ((0.13, 0), (-0.13, 0), (0, 0.13), (0, -0.13)):
                    b.box('metal', (0.015 if dx == 0 else 0.1, 0.1 if dx == 0 else 0.015, 0.22), (x + dx * 0.85, y + off + dy * 0.85 - (0.05 if dx == 0 else 0), z - 0.05), bevel=0.0)
        for z in (-2.5, -1.0, 0.6, 1.7):
            b.box('paint', (1.7, 0.09, 0.09), (0, 2.0, z), bevel=0.0)
            for x in (-0.82, 0.82):
                b.box('paint', (0.08, 0.6, 0.08), (x, 2.0, z), bevel=0.0)
    b.box('paint', (0.14, 0.9, 0.14), (0, 1.4, -0.4), bevel=0.0)
    for s in (-1, 1):
        b.box('paint', (0.4, 0.05, 1.5), (s * 1.02, 1.0, -1.55), bevel=0.02)
    export([b], 'SovietKatyusha', 'Units', texture=1536, muzzle=(0, 2.9, 1.6))


BUILD = {
    'GermanScout': sdkfz222, 'SovietScout': ba64, 'SovietKV1': kv1, 'GermanStuG': stug, 'SovietSU85': su85,
    'GermanPak40': lambda: at_gun('GermanPak40', 'german', True), 'SovietZiS3': lambda: at_gun('SovietZiS3', 'soviet', False),
    'GermanNebelwerfer': nebelwerfer, 'SovietKatyusha': katyusha,
}

if __name__ == '__main__':
    for uid in (sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else BUILD):
        BUILD[uid]()
