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
- Fuel/Ammo: supply layer, added after the core loop works (depots, supply trucks, resupply near HQ)
- Upkeep and limits: no unlimited armies

## Later features (after the prototype)
General's powers/abilities, veterancy, garrisoning, destructible terrain, air units, campaign, more factions.

## Prototype milestones
1. [x] RTS camera, terrain, box-select, move commands
2. [x] Combat: targeting, damage, armour types, a few unit types per side (placeholder art, stats in Assets/_Project/Data/Units)
3. [ ] Economy: sectors, income, building placement, production queues
4. [ ] Basic AI: builds, produces, attacks in waves
5. [ ] Win/lose, minimal HUD, one small map

## Code layout (Assets/_Project)
Scripts/{Core,Units,Economy,AI,UI}, Data (ScriptableObjects), Prefabs, Models, Materials, Scenes
