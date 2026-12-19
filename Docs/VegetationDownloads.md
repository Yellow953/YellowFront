# Vegetation textures to download (CC0)

Names below were checked against the ambientCG and Poly Haven catalogues on 2026-12-19. Download the 2K JPG/PNG sets (Color, NormalGL, Roughness, AO where offered).
Put each one in `Assets/_Project/Models/Trees/Textures/` under the file name in the last column; `Tools/Blender/trees.py` currently writes procedural placeholders with those names, so dropping the real file over the placeholder is all that is needed (then run `TreeImport.Build()`).

## Bark (opaque, tiling)

| Species | Source and name | Link | Save as |
|---|---|---|---|
| Oak | Poly Haven `jolcham_oak_bark_01` | https://polyhaven.com/a/jolcham_oak_bark_01 | `bark_Oak.png` (Color) |
| Ash, Linden, Poplar | Poly Haven `bark_brown_01` / `bark_brown_02` | https://polyhaven.com/a/bark_brown_01 | `bark_Ash.png`, `bark_Linden.png`, `bark_Poplar.png` |
| Willow | Poly Haven `bark_willow` (or `bark_willow_02`) | https://polyhaven.com/a/bark_willow | `bark_Willow.png` |
| Apple / cherry | Poly Haven `sakura_bark` | https://polyhaven.com/a/sakura_bark | `bark_Apple.png` |
| Pine | Poly Haven `pine_bark` (or `knotted_pine_bark`) | https://polyhaven.com/a/pine_bark | `bark_Pine.png` |
| Spruce | Poly Haven `tree_bark_03` | https://polyhaven.com/a/tree_bark_03 | `bark_Spruce.png` |
| Birch | no birch bark in either catalogue. Keep the procedural white bark; or buy/scan later. | | `bark_Birch.png` |
| Dead / burnt | ambientCG `Bark001` darkened in the material (Color x 0.3) | https://ambientcg.com/view?id=Bark001 | `bark_Dead.png` |

## Leaf and needle atlases (alpha)

ambientCG ships these as "Atlas" assets with Opacity maps. Download `LeafSet*` and pick by eye (I could not preview them from here): ones with a single leaf type per atlas are best, because our cards use one atlas cell.

- Broadleaf candidates: `LeafSet013`, `LeafSet014`, `LeafSet017`, `LeafSet022`, `LeafSet023`, `LeafSet024`, `LeafSet025`, `LeafSet026`, `LeafSet027`, `LeafSet028`, `LeafSet029`, `LeafSet030`
- Branch with needles / twigs: `LeafSet005`
- Link pattern: `https://ambientcg.com/view?id=LeafSet030`
- Save the Color+Opacity pair merged into one RGBA PNG as `leaf_<style>.png` (styles: oak, ash, willow, poplar, apple, birch, linden, spruce, pine). Tell me which atlas you picked for which species and I will set the UV cell in the generator.

## Ground, snow, plaster (for the next stages)

- Snow ground: Poly Haven `snow_01`, `snow_02`, `snow_floor`; ambientCG `Snow004`, `Snow005`, `Snow006` (Moscow terrain layers)
- Grass: ambientCG `Grass001`, `Grass004`, `Grass005`
- Village walls: Poly Haven `clay_plaster`, `white_plaster_rough_01`, `damaged_plaster`, `rough_plaster_broken`; thatch: Poly Haven `thatch_roof_angled`
- Crops: neither site has a wheat or sunflower texture. Wheat, rye and sunflowers will be modelled in Blender (Stage 2 crops), not downloaded.

Target folders for the later stages: terrain layers `Assets/_Project/Terrain/Layers/`, building textures `Assets/_Project/Models/Buildings/Textures/`.
