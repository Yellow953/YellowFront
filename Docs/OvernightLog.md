# Overnight log (branch art/overnight)

Decisions and results are appended per stage. Self-review replaces approvals.

## Start
- Branch art/overnight created from main at 10abf77 (Berlin stage 2-3 golden patch).
- Working tree already contained uncommitted prefab/icon/scene changes from earlier art passes; they ride along on this branch and are committed with the first stage that touches them.

## A1 Kursk regression after FBX mirror fix
- The mirror fix (YF_FLIPX) is applied only in the Berlin Blender scripts; no Kursk/Units/Props FBX changed (git diff confirms only Berlin* models differ). Kursk rebuilt: NavCheck 78 routes, 0 problems; screenshots look as before. No fixes needed.

## A2 Craters carve terrain
- Berlin terrain was flat 3.00 m under the craters (urban branch skipped the shell-hole carve). Added an urban branch in MapBuilder.Height: 0.55 m dish per crater. Verified: centre height 2.47 at the three patch craters. Berlin NavCheck 28 routes, 0 problems.

## A3 Stage 4: team silhouettes (CoH-style)
- First tried hardware ZTest Greater and then a depth-texture compare in a RenderObjects pass: both tinted whole units in the open (depth buffer did not agree with the units' own surfaces in this URP/Metal setup, in edit and play mode). Dropped.
- Final design: units move their mesh GameObjects to layer 10/11 (TeamP1/TeamP2) only while a ray from the camera to the unit is blocked by a VisionBlocker/Building collider (TeamSilhouette.cs, 8 Hz per unit, one RaycastNonAlloc). Two RenderObjects features (High/Medium/Low renderers) draw those layers with a flat ZTest Always team-colour material (blue P1, red P2, alpha 0.55). Setup is idempotent: YellowFront > Art > Setup Team Silhouettes (SilhouetteSetup.cs). Note: QualityPresets.cs rebuilds renderer assets from scratch, so re-run the silhouette setup after it.
- Verified in play mode: a tank behind a building shows as a blue ghost, visible units unchanged, 12 of 74 units ghosted at base spawn (far HQ units behind blocks).
- Known limit: a unit half hidden is fully ghosted (flat shape over the visible half too). Selection rings and health bars (Unlit) are not ghosted.

## A4 Stage 5: Berlin dressed from the approved plan
- Plan data: Tools/Plans/berlin_layout.json converted to Assets/_Project/Scripts/Editor/Maps/BerlinPlan.cs (streets incl. the jog round the Reichstag, canal, Tiergarten polygon, landmarks, barricades, rubble mountains, U-Bahn, wrecks, wire poles, craters, stumps, smoke).
- BerlinCity.cs generates the perimeter frontage: corner buildings at every junction quadrant with room for two 12.4 m arms, tenements A/B/C between them (no equal layout twice in a row, random tone/ground floor), lost lots with rubble + scarred/blank firewalls, sidewalks, lamps. States 10 % intact / 20 % damaged / 45 % shell / 25 % collapsed (=70 % ruined). Result: about 42 corners, 140 tenements, 15 firewalls.
- Decision: the old flat-roofed BerlinBlock/Ruin/House models (water tanks on roofs) are no longer used in Berlin at all (no City.Fill/Infill).
- Decision: canal is a real terrain trench (MapBuilder.Canal: 3.4 m deep, 4 m half width, 2.6 m steep banks, level under streets and the 36x16 plaza crossing) with a water strip mesh, stone kerb along the bank tops. NavMesh treats the banks as blocked; the three crossings (lane x=-44, plaza incl. avenue x=0, lane x=44) stay open. NavCheck: 28 routes, 0 problems. The golden patch's north-west corner (fW,-6) was dropped because the canal runs through it.
- Not done: the two diagonal boulevards of the plan (they would cut through the approved grid; the plan drew them as sight lines only) and the curved Moscow-style bank detail.
- New Blender pieces: Reichstag (portico, towers, ribbed dome), FlakTower; both exported to Assets/_Project/Models/Buildings.
- Decal budget: BerlinTen* no longer gets the Stain decal, only one Soil decal.
- Self-review against the checklist: reads as ruined city, continuous street walls with gaps and firewalls visible, lanes passable, no floating objects seen in the 10 review shots; the base yards are open plazas (the HQ clear radius), and some far-flung frontage rows are empty where HQ/supply/canal exclusions apply. Water looked black on first pass; colour lifted.
