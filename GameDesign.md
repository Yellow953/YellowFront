# YellowFront - Game Design

Generals-style RTS set on the Eastern Front (USSR vs Germany). Unity 6000.6.12f1, URP.

## Decisions
- Genre: base building, economy, mass armies (Generals-style), more realistic economy
- Visuals: realistic 3D (models made in Blender), top-down RTS camera
- Scale: hundreds of units on screen -> GameObjects + pooling, GPU instancing, LODs (no DOTS)
- Multiplayer: single-player skirmish vs AI first. Keep simulation separate from visuals, fixed-tick logic, so multiplayer stays possible
- Target: serious indie release, small team
- Production: base structures (barracks, factories) with production queues

## Economy: territory + supply
- Map divided into sectors; holding a sector gives income
- Manpower: infantry and crews (from sectors/cities)
- Materiel: vehicles, tanks, buildings, upgrades (from industrial sites)
- Supply (stockpile): fed by a base trickle and owned sectors. Units carry ammo (spent per shot) and fuel (spent per metre, vehicles only). They refill automatically from the stockpile when within range of a supply point: HQ, Supply Depot, Supply Truck. No ammo = cannot fire. No fuel = cannot move.
- Upkeep and limits: no unlimited armies

## Later features (after the prototype)
General's powers/abilities, veterancy, garrisoning, destructible terrain, air units, campaign, more factions.

## Prototype milestones
1. [x] RTS camera, terrain, box-select, move commands
2. [x] Combat: targeting, damage, armour types, a few unit types per side (placeholder art, stats in Assets/_Project/Data/Units)
3. [x] Economy: sectors, income, building placement, production queues (HUD in code, uGUI + TMP)
4. [x] Basic AI: builds, produces, attacks in waves (AIPlayer; same rules as the player)
5. [x] Win/lose, minimal HUD, one small map (HQ destroyed = defeat; pause, restart, main menu)

## Code layout (Assets/_Project)
Scripts/{Core,Units,Economy,AI,UI}, Data (ScriptableObjects), Prefabs, Models, Materials, Scenes

## Art pipeline
Blender models go in Assets/_Project/Models/{Units,Buildings}/<PrefabId>.fbx and replace the placeholder on the next scene build. One material named `TeamColor` is recoloured per team. Rules and ids: Assets/_Project/Models/README.md. All 14 units and buildings have detailed painted Blender models (Tools/Blender, ported from the generals project: baked AO/grime/panel textures, 2k to 17k triangles) of real WW2 equipment. Tanks have a separate turret node that aims on its own (UnitCombat), infantry legs swing while walking (WalkAnimator).

## Map and terrain
Hand-placed symmetric terrain: two rock ridges per side, ruined buildings around the Crossroads and flank villages, four forests per side. Obstacles are not walkable (NavMesh) and block line of sight (MapGrid, 2 m cells). Fog vision uses ray fans that stop at blockers; units only acquire and fire at targets they have line of sight to (they move to get a shot); AI vision respects terrain; buildings cannot be placed on terrain. Known gaps: no height/elevation, no soft cover, no destructible terrain.

## Sound
Placeholder effects are synthesised at runtime by Core/Sfx.cs (rifle, cannon, small/big explosions, UI click, build done, win/lose). Real clips override them: put Resources/Sfx/<SfxKind>.wav|ogg (e.g. Resources/Sfx/Rifle.wav). World sounds are 3D, pooled (24 voices) and rate-limited. No music, no ambience, no unit voice lines yet.

## AI difficulty
Main menu button cycles Easy / Normal / Hard (saved in PlayerPrefs, read by AIPlayer.ApplyDifficulty). Easy: starts at 2:00, one of each building, -30% income, waves of 18 growing slowly. Normal: the original tuning, same economy as the player. Hard: starts at 0:25, thinks every 1 s, up to 3 Barracks, +20% income, waves of 8 growing by 4. Against a passive player the AI kills the HQ at roughly 6:45 / 5:35 / 4:20 game time (Easy / Normal / Hard). Untested against a human.

## Prototype notes
- Economy: Manpower + Materiel. Base trickle 0.5/0.25 per s, plus owned sectors. Start 300 MP / 200 MAT.
- Sectors: captured by being the only team with units inside the radius (8 s). Contested = frozen.
- Buildings: HQ (start only), Barracks, Motor Pool. Placed within 55 m of your HQ, no overlap. Production queues (max 6), click a queued item to cancel + refund. Right-click ground sets the rally point.
- Combat targets `Targetable` (units and buildings). Armour types: Infantry, LightArmor, HeavyArmor, Structure. Units are preferred over buildings when auto-targeting.
- Player commands: drag/click select, right-click move/attack, A then left-click = attack-move, right-click ground with a building selected = rally point.
- AI (team 1): builds Barracks then Motor Pool (max 2 each), keeps queues busy with a Manpower reserve for tanks, sends 3-infantry squads to capture sectors (max 2 at once), defends the HQ, and attacks the player HQ in growing waves (10, +3 each, max 30). First wave after ~45 s of setup time.
- Match: a team loses when its HQ is destroyed. Esc or P pauses. Overlay offers Resume / Restart / Main menu. Scenes: MainMenu (build index 0) and Skirmish.
- Fog of war (player only): 2 m grid over the 400x400 map. Own units/buildings and owned sectors reveal a circle (units use their sight range, buildings 35, HQ 45). Unexplored ~black, explored dimmed, visible clear. Enemy units hide when not visible, enemy buildings stay shown once seen, hidden objects cannot be attack-ordered. F3 toggles fog for debugging. Sector flags are always visible to both sides.
- AI and fog: the AI only reacts to enemies seen by its own units/buildings, remembers enemy buildings it has found, and until it finds the enemy base it assumes it is opposite its own HQ (mirrored position). It does not scout deliberately yet.
- Supply details: start 150, base +0.5/s, sectors +0.3/s. Full refills cost: rifleman 6, tank 20 ammo + 20 fuel. HQ source 32 m / 10 per s, Depot 30 m / 6 per s (buildable near HQ or near an owned sector), Truck 16 m / 4 per s (built at the Motor Pool). Out-of-ammo units hold position and do not chase. HUD shows Supply plus a warning and per-unit Ammo/Fuel.
- AI supply: builds a depot after Barracks and Motor Pool, then forward depots at owned sectors (max 3), keeps ~1 truck per 10 combat units (trucks bypass the savings reserve), waits for a truck before the first wave, and pulls out-of-ammo units back to the nearest supply point.
- Construction: new buildings take time after placement (Barracks 20 s, Motor Pool 30 s, Depot 12 s; the starting HQ is instant). While building: health rises from 20% to full, the model grows from a low base, no production, no supply, and the HUD shows progress. Same rules for the AI.
- Known gaps: AI has no difficulty levels, no no line-of-sight blocking (flat map), remembered enemy buildings are not dimmed, no sound, placeholder art and a flat 400x400 map.

## Next: after the prototype
Replace placeholder art with Blender models, veterancy and general's powers, cover, AI difficulty levels, sound, a real map with terrain and obstacles.
- Re-running YellowFront > Build Skirmish Test Scene regenerates all data, prefabs and the scene.
