# YellowFront - Game Design

Generals-style RTS set on the Eastern Front (USSR vs Germany). Unity 6000.6.12f1, URP.

## Decisions
- Genre: base building, economy, mass armies (Generals-style), more realistic economy
- Visuals: realistic 3D (models made in Blender), top-down RTS camera
- Scale: hundreds of units on screen -> GameObjects + pooling, GPU instancing, LODs (no DOTS)
- Multiplayer: single-player skirmish vs AI first. Keep simulation separate from visuals, fixed-tick logic, so multiplayer stays possible
- Target: serious indie release, small team
- Production: base structures (barracks, factories) with production queues

## Economy: supplies and manpower (Generals-style, no capture points)
- Supplies: supply trucks carry crates from finite piles (one near each base, three contested) to a Supply Depot. 30 per load. The HQ also trickles 1/s, so a team that loses its depot can recover.
- Processing Plant: +25% per truck load and 2.5 supplies/s, at most two. Keeps some income once the piles are gone.
- Manpower: the HQ gives 0.6/s, each House 0.7/s (at most 8). Infantry cost manpower; vehicles and buildings cost supplies.
- Dozers: the HQ trains them. A building only goes up while a dozer is working on it; dozers also repair.
- Start: 800 supplies, 200 manpower, one dozer (scaled by the skirmish settings).

## Buildings and costs
| Building | Cost | Build | Gives |
|---|---|---|---|
| House | 150 | 10 s | manpower |
| Supply Depot | 300 | 15 s | trains trucks (first one free), unload point |
| Barracks | 200 | 20 s | infantry (30 MP) |
| War Factory | 500 | 30 s | tanks (60 MP + 350 / 380) |
| Processing Plant | 400 | 25 s | income bonus |

Dozer 200 + 20 MP, truck 120 + 10 MP.

## Later features (after the prototype)
General's powers/abilities, veterancy, garrisoning, destructible terrain, air units, campaign, more factions.

## Prototype milestones
1. [x] RTS camera, terrain, box-select, move commands
2. [x] Combat: targeting, damage, armour types, a few unit types per side (placeholder art, stats in Assets/_Project/Data/Units)
3. [x] Economy: supply hauling, dozer construction, production queues (HUD in code, uGUI + TMP)
4. [x] Basic AI: builds, produces, attacks in waves (AIPlayer; same rules as the player)
5. [x] Win/lose, minimal HUD, one small map (HQ destroyed = defeat; pause, restart, main menu)

## Code layout (Assets/_Project)
Scripts/{Core,Units,Economy,AI,UI}, Data (ScriptableObjects), Prefabs, Models, Materials, Scenes

## Art pipeline
Blender models go in Assets/_Project/Models/{Units,Buildings}/<PrefabId>.fbx and replace the placeholder on the next scene build. One material named `TeamColor` is recoloured per team. Rules and ids: Assets/_Project/Models/README.md. All units and buildings have detailed painted Blender models (Tools/Blender, ported from the generals project: baked AO/grime/panel textures, 2k to 17k triangles) of real WW2 equipment. Tanks have a separate turret node that aims on its own (UnitCombat), infantry legs swing while walking (WalkAnimator).

## Map and terrain
Three battlefields, picked in the main menu. Each is a `MapDef` in Scripts/Editor/Maps, built into Scenes/Skirmish_<id>.unity by **YellowFront > Build All Battlefields**:
- **Kursk (July 1943)**: steppe with wheat, woods, shelled village, windmill, wrecks.
- **Moscow (December 1941)**: snow, falling flakes, tenements, ruins, St Basil's, snow forests.
- **Berlin (April 1945)**: rubble, ash, shelled blocks, fires, Brandenburg Gate.

The player is Germany (HQ: Reichstag), the AI is the Soviets (HQ: Kremlin). Obstacles are not walkable and block line of sight. Infantry beside sandbags, barricades or earth banks take half damage from rifle fire.

## Veterancy and commander abilities
Units earn a rank at 2 and 6 kills (more damage, less damage taken, a heal, gold chevrons). Keys 1-3 or the buttons above the construction panel: **Artillery** (300 supplies), **Recon** (100 supplies, reveals an area for 15 s), **Reserves** (110 manpower, 5 infantry at HQ). Each has a cooldown. The AI uses artillery and reserves too (not on Easy).

## Sound
Effects, wind and distant gunfire are synthesised at runtime (Core/Sfx.cs, Core/Ambience.cs). Real clips override effects: put Resources/Sfx/<SfxKind>.wav|ogg. No music or voice lines yet.

## AI difficulty
Main menu cycles Easy / Normal / Hard (saved in PlayerPrefs, read by AIPlayer.ApplyDifficulty). Easy: slow start, -30% income, large waves that grow slowly, no abilities. Normal: +20% income. Hard: +60% income, early and fast-growing waves. A wave also goes out after a long lull even if it is not full. Balance is only tested AI against AI and against an idle player, never against a human.

## Player build
Builds/YellowFront.app (macOS). `-battlefield Kursk` skips the menu; add `-screenshot <path>` to save a picture and quit (smoke test).

## Prototype notes
- Buildings are placed by a selected dozer anywhere on explored ground, clear of other buildings, piles and terrain. An unfinished one can be cancelled for a full refund. Production queues (max 6), click a queued item to cancel + refund.
- Combat targets `Targetable` (units and buildings). Armour types: Infantry, LightArmor, HeavyArmor, Structure. Units are preferred over buildings when auto-targeting.
- Player commands: drag/click select, right-click move/attack, A then left-click = attack-move, right-click ground with a building selected = rally point.
- AI (team 1): keeps a dozer working (depot, houses, barracks, war factory, a depot by the next pile when stocks run low, plant), keeps trucks hauling and queues busy with a manpower reserve for tanks, defends the HQ, and attacks in growing waves (10, +3 each, max 30).
- Match: a team loses when its HQ is destroyed. Esc or P pauses. Overlay offers Resume / Restart / Main menu. Scenes: MainMenu (build index 0) and Skirmish.
- Fog of war (player only): 2 m grid over the 400x400 map. Own units and buildings reveal a circle (units use their sight range, buildings 35, HQ 45). Unexplored ~black, explored dimmed, visible clear. Enemy units hide when not visible, enemy buildings stay shown once seen, hidden objects cannot be attack-ordered. F3 toggles fog for debugging. Dozers and trucks are left out of a drag-selection that includes combat units.
- AI and fog: the AI only reacts to enemies seen by its own units/buildings, remembers enemy buildings it has found, and until it finds the enemy base it assumes it is opposite its own HQ (mirrored position). It does not scout deliberately yet.
- Known gaps: AI has no difficulty levels, no no line-of-sight blocking (flat map), remembered enemy buildings are not dimmed, no sound, placeholder art and a flat 400x400 map.

## Next: after the prototype
Replace placeholder art with Blender models, veterancy and general's powers, cover, AI difficulty levels, sound, a real map with terrain and obstacles.
- Re-running YellowFront > Build Skirmish Test Scene regenerates all data, prefabs and the scene.
