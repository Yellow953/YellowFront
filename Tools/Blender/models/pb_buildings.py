"""All player buildings for both factions. Run: Blender -b --python Tools/Blender/models/pb_buildings.py -- [name ...] [--preview]
Names: GermanBarracks SovietBarracks ... (see BUILD). FBXs go to Tools/Blender/staging (NOT the Unity project) until the previews are approved."""
import math
import os
import random
import sys

sys.path.append(os.path.dirname(__file__))
import pb  # noqa: E402
from pb import *  # noqa: E402,F401,F403
import ruin_mazanka as rm  # noqa: E402
import hq_german_field as hq  # noqa: E402
import yf_kit as yk  # noqa: E402

FOOT = {'GermanHQ': (15, 14), 'SovietHQ': (16, 15), 'GermanBarracks': (16, 13), 'SovietBarracks': (16, 13), 'GermanMotorPool': (20, 16), 'SovietMotorPool': (20, 16),
        'GermanDepot': (14, 12), 'SovietDepot': (14, 12), 'GermanHouse': (9, 8), 'SovietHouse': (9, 8), 'GermanPlant': (15, 13), 'SovietPlant': (15, 13),
        'GermanBunker': (8, 8), 'SovietBunker': (8, 8)}


def compose(k, rng, flags, S, hc, w, d, wh, rise, roof_h, style, final_fn, props_fn, site_fn, frame_fn, wall_key, empties, dmg=True, ruin_key='r:plank'):
    """Assemble the five state groups from the per-building pieces."""
    with k.group('Stage1'):
        site_fn()
    with k.group('Stage2'):
        frame_fn()
    with k.group('Final'):
        final_fn()
    if dmg:
        with k.group('Damaged'):
            kept = damaged(k, hc[0], hc[1], w, d, wh, roof_h, S, random.Random(rng.random()), ruin_key)
            rm.fill_chunk_geometry(k, kept)
    with k.group('Ruin'):
        kept = ruin(k, hc[0], hc[1], w, d, wh, random.Random(rng.random()), wall_key=wall_key)
        rm.fill_chunk_geometry(k, kept)


# ===================================================================== BARRACKS
def german_barracks():
    k = yk.Kit(seed=21)
    rng = random.Random(21)
    fl = Flags()
    hc, w, d, wh, rise = (0.0, -1.7), 12.4, 5.2, 2.5, 1.5
    st = dict(frame='m:paint_olive', shutter='m:paint_grey', leaf='m:paint_olive')
    wall = lambda x, y: 'm:concrete' if y < 0.4 else 'm:timber'
    ops = {'FRONT': [(1.2, 1.0, 1.0, 1.1, 'window'), (2.9, 1.0, 1.0, 1.1, 'window'), (4.5, 1.0, 1.0, 1.1, 'window'), (6.2, 0.0, 1.1, 2.0, 'door'),
                     (7.9, 1.0, 1.0, 1.1, 'window'), (9.5, 1.0, 1.0, 1.1, 'window'), (11.2, 1.0, 1.0, 1.1, 'window')],
           'RIGHT': [(2.6, 1.0, 1.0, 1.1, 'window')], 'LEFT': [(2.6, 0.0, 1.0, 2.0, 'door')],
           'BACK': [(1.5, 1.0, 1.0, 1.1, 'window'), (4.0, 1.0, 1.0, 1.1, 'window'), (6.2, 1.0, 1.0, 1.1, 'window'), (8.4, 1.0, 1.0, 1.1, 'window'), (10.9, 1.0, 1.0, 1.1, 'window')]}
    S = pb.sides_of(hc[0], hc[1], w, d)
    holder = {}

    def final():
        pb.hall(k, hc[0], hc[1], w, d, wh, wall, ops, st)
        holder['roof'] = k.gable(hc, w, d, wh, rise, 0.55, 0.5, 0.22, 't:corrugated', 'm:tarred', 'm:timber', cell=0.9)
        eave_band(k, S, wh, 'team', 0.38)
        rh = holder['roof']
        for x in (-3.4, 3.6):
            stovepipe(k, x, hc[1] - 0.9, rh(x, hc[1] - 0.9) - 0.1, rh(x, hc[1] - 0.9) + 1.3)
        # porch canopy in team canvas over the door, on two posts
        s = S['FRONT']
        for sg in (-1, 1):
            k.beam('r:beam', s.W(6.2 + sg * 1.7, 0, 1.8), s.W(6.2 + sg * 1.7, 2.35, 1.8), 0.13, 0.13, 0.012)
        k.quad('team', s.W(4.4, 2.5, 0.0), s.W(8.0, 2.5, 0.0), s.W(8.0, 2.15, 1.9), s.W(4.4, 2.15, 1.9), up_hint=(0, 1, 1), cell=0.9)
        k.quad('team', s.W(4.4, 2.46, 0.0), s.W(8.0, 2.46, 0.0), s.W(8.0, 2.11, 1.9), s.W(4.4, 2.11, 1.9), up_hint=(0, -1, -1), cell=0.9)
        # yard: two squad tents, flag, crates, a bench
        hq.tent(k, (-6.0, 4.3), 0, 3.8, 2.7, 1.3, 2.25)
        hq.tent(k, (5.5, 4.5), 0, 3.8, 2.7, 1.3, 2.25)
        flagpole(k, 7.3, 4.6, 8.0)
        crate_stack(k, -7.2, -5.6, 3, 5, 0.8)
        drums(k, 7.0, -5.9, 1, 3)
        k.box('r:plank', (1.8, 0.08, 0.4), (-1.6, 0.42, 3.4), bevel=0.01)
        k.box('r:plank', (1.8, 0.08, 0.4), (-1.6, 0.0, 3.4), bevel=0.0) if False else None
    fl.add(k, 7.3, 4.6, 8.0, 2.8, 1.7)

    def final_all():
        final()

    def site_fn():
        pb.site(k, hc[0], hc[1], w, d)
        flagpole(k, 7.3, 4.6, 5.0)

    def frame_fn():
        pb.frame(k, hc[0], hc[1], w, d, wh, rise)
        hq.tent(k, (-6.0, 4.3), 0, up=False)
        flagpole(k, 7.3, 4.6, 6.5)
        crate_stack(k, -7.2, -5.6, 2, 5, 0.8)
    # the Final group builds the roof function: build it first
    holder_roof = {}

    def roof_probe(x, z):
        return wh + rise - (rise / (d / 2)) * abs(z - hc[1])
    compose(k, rng, fl, S, hc, w, d, wh, rise, roof_probe, st, final_all, None, site_fn, frame_fn, 'r:plank', None)
    return k, fl, [('smoke', (-3.4, 5.0, hc[1] - 0.9)), ('spawn', (0.0, 0.0, 6.3)), ('flagTop', (7.3, 8.0, 4.6))], 46.0


def soviet_barracks():
    k = yk.Kit(seed=22)
    rng = random.Random(22)
    fl = Flags()
    hc, w, d, wh, rise = (0.0, -1.7), 12.0, 5.4, 2.3, 1.7
    st = dict(frame='r:frame_white', leaf='r:plank_dark')
    wall = lambda x, y: 'r:log'
    ops = {'FRONT': [(1.3, 0.95, 0.9, 0.9, 'window'), (3.1, 0.95, 0.9, 0.9, 'window'), (4.8, 0.95, 0.9, 0.9, 'window'), (6.0, 0.0, 1.1, 1.95, 'door'),
                     (7.4, 0.95, 0.9, 0.9, 'window'), (9.1, 0.95, 0.9, 0.9, 'window'), (10.8, 0.95, 0.9, 0.9, 'window')],
           'RIGHT': [(2.7, 0.95, 0.9, 0.9, 'window')], 'LEFT': [(2.7, 0.95, 0.9, 0.9, 'window')],
           'BACK': [(2.0, 0.95, 0.9, 0.9, 'window'), (5.0, 0.95, 0.9, 0.9, 'window'), (8.0, 0.95, 0.9, 0.9, 'window'), (10.5, 0.95, 0.9, 0.9, 'window')]}
    S = pb.sides_of(hc[0], hc[1], w, d)

    def final():
        pb.hall(k, hc[0], hc[1], w, d, wh, wall, ops, st, cell=0.5, yticks=(), inner_key='r:plank_dark')
        rh = k.gable(hc, w, d, wh, rise, 0.6, 0.55, 0.24, 't:planks', 'r:plank_dark', 'r:log', cell=0.9, ridge_key='r:log')
        eave_band(k, S, wh, 'team', 0.34)
        # earth berm banked against the back and the ends: the hut is half dug in
        for sx in (-1, 1):
            k.box('t:earth', (0.9, 0.8, d + 0.8), (hc[0] + sx * (w / 2 + 0.35), 0, hc[1]), bevel=0.0, taper=0.55, yaw=0)
        k.box('t:earth', (w + 1.2, 0.8, 0.9), (hc[0], 0, hc[1] - d / 2 - 0.35), bevel=0.0, taper=0.55)
        # brick chimney with a whitewashed shaft, like the village stoves
        for x in (-3.0, 3.2):
            z = hc[1] - 0.8
            k.box('t:plaster', (0.6, 1.9, 0.6), (x, rh(x, z) - 0.5, z), bevel=0.03, taper=0.9, tile=2.0)
            k.box('r:brick', (0.66, 0.3, 0.66), (x, rh(x, z) + 1.35, z), bevel=0.02)
        s = S['FRONT']
        for sg in (-1, 1):
            k.beam('r:beam', s.W(6.0 + sg * 1.7, 0, 1.8), s.W(6.0 + sg * 1.7, 2.3, 1.8), 0.13, 0.13, 0.012)
        k.quad('team', s.W(4.2, 2.45, 0.0), s.W(7.8, 2.45, 0.0), s.W(7.8, 2.1, 1.9), s.W(4.2, 2.1, 1.9), up_hint=(0, 1, 1), cell=0.9)
        k.quad('team', s.W(4.2, 2.41, 0.0), s.W(7.8, 2.41, 0.0), s.W(7.8, 2.06, 1.9), s.W(4.2, 2.06, 1.9), up_hint=(0, -1, -1), cell=0.9)
        hq.tent(k, (-6.0, 4.3), 0, 3.8, 2.7, 1.3, 2.25)
        hq.tent(k, (5.6, 4.5), 0, 3.8, 2.7, 1.3, 2.25)
        flagpole(k, 7.4, 4.8, 8.4)
        k.box('r:log', (3.2, 0.5, 0.6), (-7.0, 0, -6.2), bevel=0.02, cell=0.5)          # woodpile
        for i in range(3):
            k.box('r:log', (3.0, 0.3, 0.5), (-7.0, 0.5 + i * 0.28, -6.2), bevel=0.02)
        crate_stack(k, 6.6, -6.0, 3, 5, 0.8)
    fl.add(k, 7.4, 4.8, 8.4, 3.0, 1.9)

    def site_fn():
        pb.site(k, hc[0], hc[1], w, d, style='log')
        flagpole(k, 7.4, 4.8, 5.0)

    def frame_fn():
        pb.frame(k, hc[0], hc[1], w, d, wh, rise, style='log')
        hq.tent(k, (-6.0, 4.3), 0, up=False)
        flagpole(k, 7.4, 4.8, 6.5)

    def roof_probe(x, z):
        return wh + rise - (rise / (d / 2)) * abs(z - hc[1])
    compose(k, rng, fl, S, hc, w, d, wh, rise, roof_probe, st, final, None, site_fn, frame_fn, 'r:log', None, ruin_key='r:plank')
    return k, fl, [('smoke', (-3.0, 5.2, hc[1] - 0.8)), ('spawn', (0.0, 0.0, 6.3)), ('flagTop', (7.4, 8.4, 4.8))], 46.0


import pb_more as pm  # noqa: E402
import pb_soviet as ps  # noqa: E402
BUILD = {'GermanHQ': pm.german_hq, 'SovietHQ': ps.soviet_hq, 'GermanBarracks': german_barracks, 'SovietBarracks': ps.soviet_barracks,
         'GermanMotorPool': pm.german_motorpool, 'SovietMotorPool': ps.soviet_motorpool, 'GermanDepot': pm.german_depot, 'SovietDepot': ps.soviet_depot,
         'GermanHouse': pm.german_house, 'SovietHouse': pm.soviet_house, 'GermanPlant': pm.german_plant, 'SovietPlant': pm.soviet_plant,
         'GermanBunker': pm.german_bunker, 'SovietBunker': pm.soviet_bunker}


def main():
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    todo = [a for a in argv if not a.startswith('--')] or list(BUILD)
    for name in todo:
        k, fl, empties, dist = BUILD[name]()
        objs = pb.finish_and_export(k, name, fl, empties, preview='--preview' in argv, dist=dist, close=dist / 30.0)
        print('BUILDING', name, {o.name: sum(len(p.vertices) - 2 for p in o.data.polygons) for o in objs})


if __name__ == '__main__':
    main()
