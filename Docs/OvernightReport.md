# Overnight report (branch `art/overnight`)

Everything below is committed on `art/overnight`; `main` was not touched. Decisions are logged in `Docs/OvernightLog.md`.

## What was done

**Part A, Berlin**
1. **A1 Kursk regression** after the FBX mirror fix: rebuilt, buildings face the rally side, no Kursk FBX changed, route check 78 routes / 0 problems.
2. **A2 crater carve in Berlin**: the urban height branch now dishes the terrain under every crater (centre about 0.5 m lower); verified by sampling.
3. **A3 team silhouettes** for units and vehicles behind buildings: a CPU line-of-sight check (8 Hz) moves hidden units onto two layers that two renderer features draw in flat team colour (blue P1 / red P2) over everything. The GPU depth-test versions tinted units in the open, so they were dropped. `YellowFront > Art > Setup Team Silhouettes` re-creates the setup after `QualityPresets` rewrites the renderer assets.
4. **A4 Berlin stage 5, whole-map dressing** from the approved plan (`BerlinPlan.cs`, `BerlinCity.cs`):
   - corner buildings at every junction, tenement rows A/B/C along the streets (10 % intact / 20 % damaged / 45 % shell / 25 % collapsed), lost lots with rubble, scarred or blank firewalls, sidewalks, lamps;
   - about 42 corners, 140 tenements, 15 firewalls;
   - perimeter street walls, rubble mountains, barricades, tram tracks and wire poles, U-Bahn entrances, wrecks, craters, Tiergarten stumps and trees;
   - Reichstag (new model, faces south), damaged Brandenburg Gate (rubble, scorch, fire), flak tower on the horizon, smoke columns;
   - canal: a real terrain trench with steep banks, level at the three crossings and the plaza, water strip, stone kerbs along the banks.

**Part B, Moscow** (new kit, same method as Berlin)
- `Tools/Blender/models/moscow_kit.py`, 34 pieces, LOD 100 / 40 / 15 %:
  - log izbas A and B with notched corners, carved painted window frames, steep plank roofs, each in intact / damaged / burnt states with rubble;
  - banya, well, woodpile, log fence, wooden church with onion dome;
  - brick buildings A and B (intact / damaged / shell), brick works with a 30 m chimney (intact / damaged);
  - log bunker, snow trench, barbed wire, hedgehog, timber bridge and collapsed bridge, railway track and level crossing.
- LOD0 triangles: izbas 2.4–5.6k, church 5.7k, brick buildings 9.4–12.5k, factory 9.3–10.7k.
- Whole map from `moscow_layout.json`:
  - 10 izbas facing a curving village street, wells, banyas, church at the end of the street;
  - frozen river with steep banks and three crossings (ice ford, timber bridge, collapsed bridge);
  - railway at z about 42 with three level crossings, telegraph poles, halt hut;
  - trenches, wire, five log bunkers, hedgehog lines, wrecks, craters;
  - brick works and city-edge brick buildings;
  - spruce edges and birch groves.
- Removed all Berlin assets and St Basil from Moscow.
- Light: cold, bright overcast grade, light snowfall. Snow on every upward face now comes from a new `MapSnow` component (the shader global was never being set by anything). Dark earth on tracks, base yards and river banks.

**Part C, wrap-up:** route checks, fps, console, screenshots (below).

## Route checks (0 problems on all three)
| Map | Routes | Problems |
|---|---|---|
| Kursk | 78 | 0 |
| Berlin | 28 | 0 |
| Moscow | 28 | 0 |

Console: 0 errors, 0 warnings while playing each map (play mode, fresh console).

## fps (dev build, 1080p, windowed, Apple M2, PerfProbe average over 12 s with a panning camera)
Caveat: the Editor was open (idle) during these runs because I drive Unity through it, so numbers are a bit pessimistic compared with the Editor-closed protocol. Kursk is the control: High 45.7 vs the old 44 baseline, Medium 74.3 vs 70.

| Map | High | Medium | draw calls (High) | tris (High) |
|---|---|---|---|---|
| Kursk | 45.7 | 74.3 | 478 | 1.43 M |
| Berlin | 52.0 | 67.7 | 3048 | 1.58 M |
| Moscow | 75.4 | 92.4 | 1218 | 0.88 M |

Note: the first Moscow High run read 82.3; the spread between runs is about 5 fps.

## Screenshots
`Screenshots/Overnight/<Map>_<shot>.png`, 1080p, rendered in play mode with fog of war switched off:
`base_south`, `base_north` (default zoom, h 74), `wide` (max height) and three landmarks per map (Kursk: village, church, windmill; Berlin: Gate, Reichstag, canal plaza; Moscow: village, river bridge, brick works). Silhouettes show as blue ghosts where units stand behind buildings, as designed.

## What failed or was skipped
- Editor-closed fps protocol: skipped (see caveat).
- Moscow "abandoned guns" in the plan: no gun model, replaced with barricade stand-ins.
- The two diagonal sight-line boulevards of the Berlin plan: not cut through the grid.
- Berlin's old chimney/smoke loop and hand-placed set pieces were removed in favour of the plan-driven dressing.
- Moscow trenches are decorative (not walkable-blocking) so lanes stay open; they give no cover.

## Known issues, most important first
1. **Berlin base yards are bare**: 34 m cleared around each HQ leaves a big empty cobbled plaza with sparse trees. Needs a ring of damaged tenements or a tree/rubble belt.
2. **Moscow snow tone**: very white and flat at the RTS camera; wrecks turn completely white and ground contrast is low. Probably wants snow 0.45–0.5 plus darker terrain albedo variation.
3. **Moscow roads** are wide, soft, dirty bands that read as a grid; tracks would look better narrower with sharper edges and more drift.
4. **Moscow river ice** reads grey-beige rather than blue and the crossings are causeways of fill, not true bridges over water.
5. **Berlin draw calls (about 3000)**: no batching of the many small street-kit pieces; fine on M2 but a risk on weaker GPUs (Medium still 68 fps).
6. Berlin Reichstag windows render black; izba LOD2 tris could drop further; trench model reads as snow banks rather than a cut.
7. The silhouette check is a per-unit raycast at 8 Hz: cheap now, worth profiling with 200+ units.
8. `Kursk*Terrain.asset` / `KurskPostFX.asset` remain uncommitted local changes by design.

## Suggested next steps
1. Berlin base-yard dressing pass (known issue 1).
2. Moscow grade pass with the user's eyes: snow amount, terrain albedo, road width.
3. Replace the Moscow causeways with real bridges over visible ice (let the river terrain stay dished under the bridge, put a walkable deck collider on it).
4. Draw-call pass on Berlin (static batching or merged street kit).
5. Hand-finish landmarks: Reichstag windows, Gate damage, church interior detail.
