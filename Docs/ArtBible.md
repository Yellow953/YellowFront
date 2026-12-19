# YellowFront Art Bible: map environments

Scope: vegetation and neutral/map buildings for Kursk, Moscow, Berlin. Faction HQs and production buildings are out of scope until afterwards.
Camera reference: default pitch 48°, FOV 32, ~74 m up. A Tiger is ~7 m long (≈ 90 px on a 1080p screen). Anything under ~0.5 m is invisible, so detail has to read at 2–10 m.

## Shared rules (all maps)

- Look: stylised realistic, CoH2 mood with Generals readability. Chunky, readable silhouettes. Painted/gradient colour, no photographic noise.
- Textures: CC0 PBR only (ambientCG, Poly Haven), 1K for props, 2K for terrain/large facades. Tiling, trim-sheet style. Source list in each stage's download list.
- Vertex colour (Blender colour attribute "Col"): R = ambient occlusion, G = wear/dirt, B = wind weight (vegetation) or snow mask (Moscow), A = team/neutral mask (unused on neutrals, kept 0).
- LODs: LOD0 full, LOD1 ~50% tris, LOD2 ~15%, then billboard/impostor for trees. No negative scale, ever: mirror in Blender, vary with Y rotation and non-uniform positive scale.
- Colliders: simple boxes/capsules authored per building footprint. NavMesh obstacles carved to the footprint only. Same footprint for intact/damaged/ruined.
- Gameplay stays: spawns, resource points, objectives, lane structure. Anything that moves is reported.
- Budget (to be fixed by the perf check): target ≤ 1500 draw calls and ≤ 900k tris on screen at default zoom.
- Team colour is never baked into neutral assets. Faction buildings keep `TeamColor*` slots.

## KURSK, July 1943 (southern salient, Prokhorovka / Hill 252)

Correction to the brief: the area is black-earth *forest-steppe*, not pure steppe. The fields are huge open strips (collective-farm fields), the trees sit in balkas, along streams and around villages. The villages are strung along roads and stream valleys, with houses set back behind orchards and fences, not on a grid. Many were burnt and left with only the white stove-chimneys standing.

- Palette: black-brown earth (#3a2e24), ripe wheat/rye gold (#c9a24a), dusty olive-green grass (#7a7d3e), whitewash (#e6e0cf), thatch straw (#b59a58 weathering to grey-brown), sky haze warm white. Dust, no mud-only look: July is dry, mud only in ruts and balka beds.
- Buildings:
  - Mazanka hut: 8–10 m × 5–6 m, walls ~2.2 m, clay plaster whitewashed (often with a blue or ochre painted band at the base), steep hip thatched roof with deep eaves (ridge ~4.5 m), 2–3 small windows with painted frames, a chimney of clay or brick, a porch/lean-to. Sizes: small 7×5, medium 9×5.5, large 12×6 (two rooms).
  - Roofs: thatch (most), plank or shingle, a few tin. Burnt state: roof gone, walls scorched, stove and chimney standing.
  - Kolkhoz barn/granary: 18×8 m, timber or brick footing with plank/board walls, gabled roof. Granary on stilts, 6×5 m.
  - Small wooden church: ~8×6 m with a bell turret, or a brick village church with a green dome (typical, often damaged).
  - Well with a sweep (zhuravl): pole ~5 m on a forked post, trough. Wattle fences (pleten), 1.2–1.5 m, woven hazel.
  - Orchard fences, haystacks (conical, 3–4 m), threshing floors, a windmill on the horizon (optional landmark).
  - Railway embankment 2–3 m high with a single track, telegraph poles every ~40 m.
- Vegetation: wheat/rye (gold, wind sway), sunflower, fallow/stubble, black-earth ploughed strips. Oak and ash in balkas, willow along streams and at wells, poplar lines along roads, cherry and apple in orchards (summer leaf), field maple, hawthorn and dog-rose brush, tall steppe grass, burdock/thistle at fence lines. No long planted shelterbelts (not before the 1948 plan).
- Ground: black earth, dry packed-dirt roads with two ruts, dusty verge, grass tussock, wheat/stubble/ploughed fields, damp balka beds, shell craters (dark, dry rim).
- Props: carts, haystacks, wooden troughs, logs, plough, broken wheel, crates, abandoned guns, burnt vehicles.
- Reference keywords: "мазанка", "хата Курская область 1943", "Prokhorovka field 1943", "Курская дуга деревня 1943 фото", "mazanka thatched roof Ukraine", "wattle fence pleten", "shadoof well sweep zhuravl", "kolkhoz granary", "Soviet village 1943 burned chimney", "Kursk salient balka ravine".

## MOSCOW, December 1941 (outskirts)

- Palette: snow blue-white (#dfe6ee, shadows #8fa0b8), dark wet log brown (#4b3a2c), spruce green-black (#26372f), brick red-brown (#7a4a3a), cold overcast grey sky, small orange glow of windows and fires.
- Buildings:
  - Log izba: 7×6 m (small), 9×7 (medium), 12×7 (large, two rooms). Log walls ~2.4 m, gabled roof with steep snow load (plank or shingle), carved window frames (nalichniki), shutters, smoke chimney, a porch (kryltso), woodshed attached.
  - Sheds, banyas, wood stacks, outhouse, well with a roofed frame.
  - Wooden church with a shingled onion/bell roof, or a white-washed brick church with a belfry, 10–14 m tall, a village landmark.
  - Brick factory/depot at the city edge: 2-storey, 30×12 m, sawtooth or gabled roof, tall chimney, loading dock.
  - Defences: log-and-earth bunkers (dugouts, DOT-like with a log roof 3 layers thick), trench lines with zig-zag bends, anti-tank hedgehogs (steel angle or log), tank traps, barbed-wire, sandbag, wooden fences.
- Vegetation: birch (white bark, bare in winter, snow on branches), spruce and pine (snow-laden), alder/willow brush by the river, dead standing trunks, stumps. Snow-covered tall grass tufts. No leaves on deciduous.
- Ground: deep snow (clean white, blue shadows), packed snow road with dark ruts, trampled snow around buildings, frozen river (grey-blue ice, snow patches), frozen black earth in craters.
- Props: sleds, firewood, barrels, supply crates, horse carts, field kitchen, abandoned AT gun, snow drifts against walls.
- Reference keywords: "Moscow 1941 izba", "log house nalichniki carved window", "Battle of Moscow December 1941 photo", "Soviet dugout bunker log 1941", "Moscow outskirts 1941 snow village", "anti-tank hedgehog 1941", "birch spruce forest snow", "wooden church Moscow region".

## BERLIN, April 1945

- Palette: soot grey (#4a4744), ochre plaster (#a98f69), brick (#7d4b3c), rubble grey-tan, burnt black, smoky orange-grey sky, faint green of surviving trees. Everything dusted with pale rubble powder.
- Buildings:
  - Mietskaserne tenement: 4–5 storeys, ~20–22 m facade height (3.5–4 m per floor + attic), 15–25 m wide street front, plaster facade with window cornices, stucco ornament, quoins, a street-level shopfront band, mansard/pitched roof with dormers, a courtyard (Hof) behind with plainer back wings. Modular: floor, window bay (1.2 m wide window, 3.4 m bay), corner piece with bay window/turret, courtyard back, party wall.
  - States: intact (rare), damaged (broken windows, scorched plaster, holes), burnt-out shell (facade standing, roof and floors gone, black window holes), collapsed (partial facade, rubble mountain).
  - Rubble: piles of brick/plaster/beams, 3–4 sizes, with sticking-up beams and rebar.
  - Street: tram cars (old Berlin tram, ~10 m, used as barricades), tram rails and overhead-wire poles, U-Bahn entrance (iron-rail railing and a roofed stair), street lamps (cast-iron), barricades (rubble, paving stones, tram, wood), linden trees reduced to stumps and shattered trunks.
  - Canal: stone-faced walls ~3 m with iron railings, a stone arch or steel bridge (partly blown).
  - Horizon: flak tower (Zoo or Humboldthain type), a large concrete block ~40 m, only as a distant landmark.
  - Landmark: Reichstag (keep existing model), heavily weathered: soot, broken windows, missing dome glass, shell pockmarks.
- Vegetation: shattered linden and chestnut trunks, few survivors with sparse leaves, weeds on rubble (willowherb), ivy on walls, no meadows.
- Ground: cobblestone and Kleinpflaster (setts), asphalt with tram rails, broken pavement, rubble scatter, dust, craters, scorched earth.
- Reference keywords: "Mietskaserne Berlin 1945", "Berlin ruins April 1945 street", "Wilhelminian tenement facade stucco", "Berlin tram barricade 1945", "Reichstag May 1945 photo", "U-Bahn Eingang Berlin Jugendstil", "Flakturm Humboldthain", "Berlin Landwehrkanal 1945", "Berlin Kleinpflaster setts", "Trümmerfrau rubble".

## Style target

One direction for every asset: stylised realistic. Real proportions, 2–3 colour materials per object, painted/hand-feel textures with baked AO in vertex colour, readable at 2–10 m. No flat-colour primitives, no heavy photo textures, no tiny greebles.

## Open questions for you

1. Kursk windmill and church as landmarks: ok to add them even though they are not in the current layout?
2. Berlin canal: add as a new impassable feature, or keep the current layout and only dress it? (Moving it changes lanes.)
3. Moscow frozen river: walkable ice (current) or blocked?
