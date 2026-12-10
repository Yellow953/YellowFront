# Models - Blender to Unity

Drop a model at the path below and run **YellowFront > Build Skirmish Test Scene**.
The matching placeholder is replaced automatically. Anything without a model keeps its placeholder.
(Re-running the builder regenerates the Skirmish scene, so do not hand-edit that scene yet.)

## Where files go (file name = prefab id)

| Folder | File names (.fbx recommended, .blend works if Blender is installed) |
|---|---|
| `Units/` | `SovietRifleman`, `SovietT34`, `SovietTruck`, `GermanGrenadier`, `GermanPanzerIV`, `GermanTruck` |
| `Buildings/` | `SovietHQ`, `SovietBarracks`, `SovietMotorPool`, `SovietDepot`, `GermanHQ`, `GermanBarracks`, `GermanMotorPool`, `GermanDepot` |

All 14 models currently in these folders are **generated placeholders** (low-poly, ~200 to 750 triangles) made by `Tools/Blender/generate_models.py`. Re-run it to regenerate them:
`/Applications/Blender.app/Contents/MacOS/Blender -b --python Tools/Blender/generate_models.py` (add `-- SovietT34 GermanHQ` to build only some). To use your own art, just overwrite the .fbx with the same name (and stop re-running the script for that model).

## Blender rules

- **Scale:** 1 Blender unit = 1 metre. Rifleman ~1.8 m tall, tank ~3.2 m wide x 7 m long with gun, Barracks ~10 x 10 m.
- **Pivot:** at ground level, centred under the model. The builder warns if the bottom is not near y = 0.
- **Facing:** the front of the model points along Unity's +Z. With Blender's default FBX export (Forward = -Z, Up = Y, Apply Transform on) a model whose front faces Blender's -Y ends up facing +Z. Check in Play mode: the barrel / front should point where the unit faces. If it is backwards, rotate it in Blender and re-export.
- **Team colour:** name one material exactly `TeamColor` (or `TeamColor.001` etc.). That slot is recoloured per team at runtime. Every other material keeps your textures.
- **Budget (hundreds of units on screen):** infantry <= 1500 tris, tank / truck <= 5000, building <= 8000. Few materials per model (1 to 3). 1024px textures are plenty.
- **Do not include** cameras, lights or animations for now. Animation (walk cycles, turret rotation) is a later step.
- **Collider / selection:** generated automatically as a box around the model, no need to model one.

## Pipeline notes

- First import of anything under `Models/` is configured by `Scripts/Editor/ModelImportSettings.cs`: no cameras/lights/blend shapes, not readable, mesh optimised. Changes you make in the Inspector afterwards are kept.
- Unit stats stay in `Data/Units/*.asset` and `Data/Buildings/*.asset`. Swapping the art never changes balance.
- Building models should fit the logical footprint set in `BuildingData` (Barracks 10x10, Motor Pool 12x14, HQ 14x14, Depot 8x8), because placement and overlap checks use the footprint, not the mesh.
