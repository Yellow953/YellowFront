using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

using YellowFront.Core;

namespace YellowFront.EditorTools
{
    /// <summary>Turns a MapDef into a scene: sculpted painted terrain, props, navmesh, lighting and post-processing.</summary>
    public sealed class MapBuilder
    {
        public const float Size = 400f;
        const float TerrainHeight = 18f;
        public const float Lift = 3f;      // heightmap baseline: the level play-field is at world y = 0, ravines dip below it
        const string TexDir = "Assets/_Project/Textures/Terrain";
        const string TerrainDir = "Assets/_Project/Terrain";
        const string ModelRoot = "Assets/_Project/Models";

        public static readonly Vector3 PlayerHq = new(0f, 0f, -78f);
        public static readonly Vector3 EnemyHq = new(0f, 0f, 88f);

        public readonly MapDef Def;
        public Terrain Terrain { get; private set; }
        public Transform Solids { get; private set; }
        public Transform Deco { get; private set; }
        public readonly System.Random Rng;

        MapBuilder(MapDef def)
        {
            Def = def;
            Rng = new System.Random(def.id.Length * 1009 + def.id[0]);
        }

        /// <summary>A builder with no terrain or scene, for layout analysis (plan images, land-use numbers).</summary>
        public static MapBuilder ForPlan(MapDef def) => new MapBuilder(def);

        public float R() => (float)Rng.NextDouble();
        public float R(float a, float b) => a + (b - a) * (float)Rng.NextDouble();

        public static MapBuilder Build(MapDef def, int groundLayer)
        {
            System.IO.Directory.CreateDirectory(TerrainDir);
            Weathering.Reset();
            var map = new MapBuilder(def);
            map.MakeTerrain(groundLayer);
            var props = new GameObject("Props").transform;
            map.Solids = new GameObject("Solid").transform; map.Solids.SetParent(props);
            map.Deco = new GameObject("Scenery").transform; map.Deco.SetParent(props);
            def.populate(map);
            if (def.wheat3D) WheatBake.Create(map);
            Weathering.Apply(props, def);

            var surface = map.Terrain.gameObject.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();
            new GameObject("MapGrid").AddComponent<MapGrid>();
            return map;
        }

        // ---------------------------------------------------------------------------------- terrain

        public static float Smooth(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        public float DistToRoad(float x, float z)
        {
            float best = 1e9f;
            var p = new Vector2(x, z);
            foreach (var road in Def.roads)
                for (int i = 0; i + 1 < road.Length; i++)
                {
                    Vector2 a = road[i], b = road[i + 1], ab = b - a;
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                    best = Mathf.Min(best, (p - (a + ab * t)).magnitude);
                }
            return best;
        }

        public float DistToTrails(float x, float z)
        {
            float best = 1e9f;
            var p = new Vector2(x, z);
            foreach (var line in Def.trails)
                for (int i = 0; i + 1 < line.Length; i++)
                {
                    Vector2 a = line[i], b = line[i + 1], ab = b - a;
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                    best = Mathf.Min(best, (p - (a + ab * t)).magnitude);
                }
            return best;
        }

        /// <summary>Signed distance to field fi in metres (negative inside): rotated, rounded corners, a wandering edge. Same function paints the ground and places the edge plants.</summary>
        public float FieldDist(int fi, float x, float z, out float lx, out float lz)
        {
            var f = Def.fields[fi];
            float yaw = Def.fieldYaw != null && fi < Def.fieldYaw.Length ? Def.fieldYaw[fi] * Mathf.Deg2Rad : 0f;
            float c = Mathf.Cos(yaw), sn = Mathf.Sin(yaw), dx = x - f.x, dz = z - f.y;
            lx = dx * c + dz * sn; lz = -dx * sn + dz * c;
            float qx = Mathf.Abs(lx) - f.z / 2f + 4f, qz = Mathf.Abs(lz) - f.w / 2f + 4f;   // rounded box, 4 m corner radius
            float d = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qz, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qz), 0f) - 4f;
            float wander = (Mathf.PerlinNoise(x * 0.07f + fi * 17f, z * 0.07f + 3f) - 0.5f) * 5f + (Mathf.PerlinNoise(x * 0.23f, z * 0.23f + fi) - 0.5f) * 1.2f;
            return d + wander;
        }

        public float FieldDist(int fi, float x, float z) => FieldDist(fi, x, z, out _, out _);


        // ---------------------------------------------------------------------------------- crop plan

        public struct CropSample { public float cover, strip, lx, lz, edgeDist; public int kind, region; }

        /// <summary>
        /// What the ground is at (x, z) under the crop plan: one big field per seed (nearest seed, borders wandering), a narrow weed strip on every border,
        /// and no crop on roads, villages, groves, bases, resource points, balkas or off the playable edge.
        /// </summary>
        public CropSample Crop(float x, float z)
        {
            var c = new CropSample { region = -1 };
            var seeds = Def.cropSeeds;
            if (seeds == null || seeds.Length == 0) return c;
            float wx = x + (Mathf.PerlinNoise(x * 0.018f + 7f, z * 0.018f) - 0.5f) * 24f + (Mathf.PerlinNoise(x * 0.07f, z * 0.07f + 9f) - 0.5f) * 5f;
            float wz = z + (Mathf.PerlinNoise(x * 0.018f + 31f, z * 0.018f + 17f) - 0.5f) * 24f + (Mathf.PerlinNoise(x * 0.07f + 5f, z * 0.07f) - 0.5f) * 5f;
            float d1 = 1e9f, d2 = 1e9f; int i1 = 0;
            for (int i = 0; i < seeds.Length; i++)
            {
                float d = Mathf.Sqrt((wx - seeds[i].x) * (wx - seeds[i].x) + (wz - seeds[i].y) * (wz - seeds[i].y));
                if (d < d1) { d2 = d1; d1 = d; i1 = i; } else if (d < d2) d2 = d;
            }
            c.region = i1; c.kind = Mathf.RoundToInt(seeds[i1].z);
            float yaw = seeds[i1].w * Mathf.Deg2Rad, cs = Mathf.Cos(yaw), sn = Mathf.Sin(yaw), dx = x - seeds[i1].x, dz = z - seeds[i1].y;
            c.lx = dx * cs + dz * sn; c.lz = -dx * sn + dz * cs;
            c.edgeDist = (d2 - d1) * 0.5f;
            c.strip = 1f - Smooth(0.6f, 1.5f, c.edgeDist);   // ~2.5 m wide

            float e = Smooth(Def.roadWidth + 0.2f, Def.roadWidth + 1.8f, DistToRoad(x, z));
            if (Def.noCrop != null) foreach (var v in Def.noCrop) e *= Smooth(v.z, v.z + 3f, Mathf.Sqrt((x - v.x) * (x - v.x) + (z - v.y) * (z - v.y)));
            e *= Smooth(22f, 27f, Mathf.Min(Dist(x, z, PlayerHq), Dist(x, z, EnemyHq)));
            foreach (var sp in Def.supplies) { float r0 = sp.home ? sp.radius * 0.8f : 5f; e *= Smooth(r0, r0 + 3f, Dist(x, z, sp.pos)); }
            e *= 1f - Smooth(0.02f, 0.2f, Ravine(x, z));
            e *= 1f - Smooth(164f, 172f, Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)));
            c.cover = e * (1f - c.strip);
            c.strip *= Smooth(0.15f, 0.7f, e);   // a weed strip only where there is crop to border
            return c;
        }

        /// <summary>True where the new crop look (instanced wheat, richer ground paint) applies: the test patch, or the whole map once approved.</summary>
        /// <summary>Crater personality: size 0.7-1.4, throw direction, stretch, and some are old and grassed over.</summary>
        public static float CraterSize(int ci) => 0.7f + 0.7f * Mathf.Repeat(ci * 0.6180339f, 1f);
        public static bool CraterOld(int ci) => ci % 4 == 1;
        public static float CraterD(int ci, Vector2 c, float x, float z)
        {
            float yw = (ci * 137 % 360) * Mathf.Deg2Rad, dx = x - c.x, dz = z - c.y, u = dx * Mathf.Sin(yw) + dz * Mathf.Cos(yw), v = dx * Mathf.Cos(yw) - dz * Mathf.Sin(yw);
            float stretch = 1.35f + 0.8f * Mathf.Repeat(ci * 0.37f, 1f), squeeze = 1.05f + 0.35f * Mathf.Repeat(ci * 0.71f, 1f);
            float eu = u > 0f ? u / stretch : u * 1.05f, ev = v * squeeze;
            float lobes = 1f + 0.22f * Mathf.Sin(Mathf.Atan2(ev, eu) * (2 + ci % 3) + ci);
            float d = Mathf.Sqrt(eu * eu + ev * ev) / lobes + (Mathf.PerlinNoise(x * 0.55f + ci, z * 0.55f) - 0.5f) * 2.4f;
            return d / CraterSize(ci);
        }

        public bool NewLook(float x, float z) => Def.wheat3D && (Def.wheatArea.z <= 0f || (Mathf.Abs(x - Def.wheatArea.x) < Def.wheatArea.z && Mathf.Abs(z - Def.wheatArea.y) < Def.wheatArea.z));

        public float Weed(float x, float z) => Def.cropSeeds != null ? Crop(x, z).strip : WeedStrip(x, z);

        public bool InSunflowers(float x, float z)
        {
            if (Def.cropSeeds != null) { var c = Crop(x, z); return c.kind == 3 && c.cover > 0.5f; }
            if (Def.fieldKinds == null) return false;
            for (int i = 0; i < Def.fields.Length && i < Def.fieldKinds.Length; i++)
                if (Def.fieldKinds[i] == 3 && FieldDist(i, x, z) < -1.5f) return true;
            return false;
        }

        /// <summary>0..1: how far into the weed strip between fields (2-4 m wide, outside every field edge) the point is.</summary>
        public float WeedStrip(float x, float z)
        {
            float best = 0f;
            for (int i = 0; i < Def.fields.Length; i++)
            {
                float d = FieldDist(i, x, z);
                best = Mathf.Max(best, Smooth(-0.5f, 0.8f, d) * (1f - Smooth(2.6f, 4.2f, d)));
            }
            return best;
        }

        static float Dist(float x, float z, Vector3 p) => Vector2.Distance(new Vector2(x, z), new Vector2(p.x, p.z));

        /// <summary>Height above the flat play-field at (x, z). Zero around bases, sectors and roads so buildings sit level.</summary>
        public float HeightAt(float x, float z)
        {
            float flat = 1f;
            flat = Mathf.Min(flat, Smooth(28f, 55f, Dist(x, z, PlayerHq)));
            flat = Mathf.Min(flat, Smooth(28f, 55f, Dist(x, z, EnemyHq)));
            foreach (var s in Def.supplies)
                flat = Mathf.Min(flat, Smooth(s.radius + 4f, s.radius + 26f, Dist(x, z, s.pos)));
            flat = Mathf.Min(flat, Smooth(5f, 16f, DistToRoad(x, z)));

            float n = Mathf.PerlinNoise(x * 0.011f + 40f, z * 0.011f + 7f) * 0.75f + Mathf.PerlinNoise(x * 0.035f, z * 0.035f + 90f) * 0.25f;
            float rolling = Mathf.Max(0f, n - 0.35f) * (Def.amplitude / 0.65f) * flat;
            float edge = Smooth(150f, 200f, Mathf.Max(Mathf.Abs(x), Mathf.Abs(z))) * 8.5f * (0.75f + 0.5f * Mathf.PerlinNoise(x * 0.03f, z * 0.03f));
            float hgt = Mathf.Min(rolling, Def.amplitude) + edge;
            foreach (var hl in Def.hills) hgt += hl.w * (1f - Smooth(hl.z * 0.1f, hl.z, Mathf.Sqrt((x - hl.x) * (x - hl.x) + (z - hl.y) * (z - hl.y))));
            if (Def.fieldRoll > 0f && (Def.fields != null || Def.cropSeeds != null))
            {
                float cover = Def.cropSeeds != null ? 1f : 0f;
                if (Def.cropSeeds == null) foreach (var f in Def.fields)
                    cover = Mathf.Max(cover, 1f - Smooth(0f, 10f, Mathf.Max(Mathf.Abs(x - f.x) - f.z / 2f, Mathf.Abs(z - f.y) - f.w / 2f)));
                float swell = (Mathf.PerlinNoise(x * 0.024f + 5f, z * 0.024f + 77f) - 0.5f) * 2f + (Mathf.PerlinNoise(x * 0.07f, z * 0.07f + 12f) - 0.5f) * 0.7f;
                hgt += swell * Def.fieldRoll * cover * Smooth(6f, 14f, DistToRoad(x, z));
            }

            float road = DistToRoad(x, z);
            if (!Def.urban)
            {
                // raised verges either side of a track, with the crown a touch lower
                float bank = (road - (Def.roadWidth + 1.4f)) / 0.9f;
                hgt += 0.2f * Mathf.Exp(-bank * bank) * Smooth(0f, 6f, Mathf.Abs(x) + Mathf.Abs(z)) * (0.6f + 0.4f * Mathf.PerlinNoise(x * 0.15f, z * 0.15f));
                // shell holes
                for (int ci = 0; ci < Def.craters.Length; ci++)
                {
                    var c = Def.craters[ci];
                    if ((c.x - x) * (c.x - x) + (c.y - z) * (c.y - z) > 260f) continue;
                    float dn = CraterD(ci, c, x, z);
                    float vs = (0.65f + 0.7f * Mathf.Repeat(Mathf.Sin(c.x * 12.9898f + c.y * 78.233f) * 43758.5f, 1f)) * (CraterOld(ci) ? 0.5f : 1f) * Mathf.Sqrt(CraterSize(ci));   // each shell hole a different depth
                    hgt += vs * (-0.42f * (1f - Smooth(0.4f, 3.4f, dn))) + vs * 0.17f * Mathf.Exp(-((dn - 4.0f) * (dn - 4.0f)) / 0.9f) * (0.6f + 0.8f * Mathf.PerlinNoise(x * 0.8f, z * 0.8f));
                }
            }
            if (Def.canal != null) hgt -= Canal(x, z, road);
            if (Def.urban)
            {
                // city: the paving stays level, but every shell hole is dished into the ground so the crater rim models (BerlinStreet_Crater*) sit round a real pit
                for (int ci = 0; ci < Def.craters.Length; ci++)
                {
                    var c = Def.craters[ci];
                    if ((c.x - x) * (c.x - x) + (c.y - z) * (c.y - z) > 100f) continue;
                    float dn = CraterD(ci, c, x, z);
                    hgt -= 0.55f * (1f - Smooth(0.5f, 2.8f, dn));
                }
            }
            hgt += Berm(x, z) - Ravine(x, z) * Def.ravineDepth * Smooth(Def.roadWidth + 2f, Def.roadWidth + 12f, road);
            return Mathf.Max(0.05f, Lift + hgt);
        }

        /// <summary>Depth of the city canal at a point: full depth across the water, steep banks, nothing where a street or a bridge plaza crosses.</summary>
        public float Canal(float x, float z, float roadDist)
        {
            if (Def.canal == null) return 0f;
            float best = 1e9f;
            var p = new Vector2(x, z);
            for (int i = 0; i + 1 < Def.canal.Length; i++)
            {
                Vector2 a = Def.canal[i], b = Def.canal[i + 1], ab = b - a;
                if (ab.sqrMagnitude < 1e-4f) continue;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                best = Mathf.Min(best, (p - (a + ab * t)).magnitude);
            }
            float depth = Def.canalDepth * (1f - Smooth(Def.canalHalf, Def.canalHalf + Def.canalBank, best));
            if (depth <= 0f) return 0f;
            float cross = Smooth(Def.roadWidth + 2f, Def.roadWidth + 9f, roadDist);   // a street over the canal is a bridge: level
            foreach (var r in Def.canalCrossings)
            {
                float dx = Mathf.Max(r.xMin - x, 0f, x - r.xMax), dz = Mathf.Max(r.yMin - z, 0f, z - r.yMax);
                cross = Mathf.Min(cross, Smooth(0f, 5f, Mathf.Sqrt(dx * dx + dz * dz)));
            }
            return depth * cross;
        }

        /// <summary>1 along the middle of a balka, falling to 0 at its banks.</summary>
        public float Ravine(float x, float z)
        {
            if (Def.ravines.Length == 0) return 0f;
            float best = 1e9f;
            // the banks meander: the query point is pushed about by slow noise so the bends are smooth, not the corners of a polyline
            var p = new Vector2(x + (Mathf.PerlinNoise(x * 0.028f + 3f, z * 0.028f) - 0.5f) * 10f, z + (Mathf.PerlinNoise(x * 0.028f, z * 0.028f + 8f) - 0.5f) * 10f);
            foreach (var line in Def.ravines)
                for (int i = 0; i + 1 < line.Length; i++)
                {
                    Vector2 a = line[i], b = line[i + 1], ab = b - a;
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                    best = Mathf.Min(best, (p - (a + ab * t)).magnitude);
                }
            float wob = 1f + 0.25f * (Mathf.PerlinNoise(x * 0.05f, z * 0.05f) - 0.5f);
            return 1f - Smooth(Def.ravineWidth * 0.25f, Def.ravineWidth * wob, best);
        }

        /// <summary>Height of the earth ridges that split the field into lanes: a rounded spine, not a slab.</summary>
        public float Berm(float x, float z)
        {
            float h = 0f;
            foreach (var b in Def.berms)
            {
                float along = 1f - Smooth(b.z * 0.7f, b.z, Mathf.Abs(z - b.y));
                float across = 1f - Smooth(b.w * 0.3f, b.w, Mathf.Abs(x - b.x));
                h = Mathf.Max(h, Def.bermHeight * along * across);
            }
            foreach (var f in Def.folds)
            {
                float acc = 0f, bestD = 1e9f, bestAlong = 0f; var p = new Vector2(x, z);
                for (int i = 0; i + 1 < f.pts.Length; i++)
                {
                    Vector2 a = f.pts[i], b = f.pts[i + 1], ab = b - a;
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude), d = (p - (a + ab * t)).magnitude;
                    if (d < bestD) { bestD = d; bestAlong = acc + t * ab.magnitude; }
                    acc += ab.magnitude;
                }
                if (bestD > f.halfWidth) continue;
                float taper = 0.3f + 0.7f * Mathf.Sqrt(Mathf.Max(0f, Mathf.Sin(Mathf.Clamp01(bestAlong / acc) * Mathf.PI)));
                h = Mathf.Max(h, Def.bermHeight * f.height * taper * (1f - Smooth(f.halfWidth * 0.3f, f.halfWidth, bestD)));
            }
            return h;
        }

        /// <summary>The collision and cover of a curved fold: one box per segment, sunk to follow the ridge.</summary>
        public void FoldBlockers(MapDef.Fold f)
        {
            for (int i = 0; i + 1 < f.pts.Length; i++)
            {
                Vector2 a = f.pts[i], b = f.pts[i + 1], mid = (a + b) / 2f;
                float yaw = Mathf.Atan2(b.x - a.x, b.y - a.y) * Mathf.Rad2Deg;
                var root = Blocker("Embankment", mid.x, mid.y, yaw, new Vector3(5f, 2.4f, (b - a).magnitude + 1f), 0f, false);
                root.transform.position -= Vector3.up * (Def.bermHeight * f.height - 0.15f);
                root.AddComponent<Cover>();
            }
        }

        static bool CropLayer(string n) => n is "Wheat" or "WheatLight" or "Rye" or "Sunflower" or "WheatRich" or "WheatGreen" or "WheatLodged" or "Steppe";

        TerrainLayer MakeLayer(string name, float tile)
        {
            string path = $"{TerrainDir}/{name}.terrainlayer";
            var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
            if (layer == null) { layer = new TerrainLayer(); AssetDatabase.CreateAsset(layer, path); }
            var n = (TextureImporter)AssetImporter.GetAtPath($"{TexDir}/{(CropLayer(name) ? "Wheat" : name)}_n.png");
            if (n != null && n.textureType != TextureImporterType.NormalMap) { n.textureType = TextureImporterType.NormalMap; n.SaveAndReimport(); }
            // Rye, WheatLight and Sunflower reuse the wheat texture with their own colour
            string src = name != "Wheat" && CropLayer(name) ? "Wheat" : name;
            layer.diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/{src}.png");
            layer.normalMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/{src}_n.png");
            if (layer.diffuseTexture == null) Debug.LogWarning($"Terrain texture '{name}' missing: run Tools/Terrain/gen_textures.py");
            string maskPath = $"{TexDir}/{src}_m.png";
            var mi = (TextureImporter)AssetImporter.GetAtPath(maskPath);
            if (mi != null && mi.sRGBTexture) { mi.sRGBTexture = false; mi.SaveAndReimport(); }
            layer.maskMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(maskPath);
            layer.tileSize = CropLayer(name) ? new Vector2(3.2f, 3.2f) : new Vector2(tile, tile);
            // packed earth with gravel in it, not a white path: darker and warmer than the source photo
            // with a mask map the terrain shader takes smoothness from its alpha (layer.smoothness is ignored), so cap it here:
            // dry gravel must not mirror the low sun back into the lens
            layer.maskMapRemapMin = CropLayer(name) ? new Vector4(0f, 0.7f, 0f, 0f) : Vector4.zero;   // crop layers: less baked ambient occlusion, so the drill rows stay faint
            layer.maskMapRemapMax = new Vector4(1f, 1f, 1f, name == "LPPuddle" ? 0.7f : name == "RoadGravel" ? 0.14f : name == "LPMud" ? 0.3f : 0.2f);
            layer.diffuseRemapMin = Vector4.zero;
            layer.diffuseRemapMax = name switch
            {
                "RoadGravel" => new Vector4(0.086f, 0.080f, 0.069f, 1f),   // calibrated on screen: road #6B5541
                "LPGrass" when Def.id == "Kursk" => new Vector4(0.82f, 1.05f, 2.3f, 1f),   // meadow ground #6E8A48
                // remaps act on linear colour; the wheat texture averages #CCBE90, so these land on pale straw gold ~#C9B27C, a greener gold, a greyer rye and a yellow-green sunflower crop
                "Wheat" => new Vector4(0.454f, 0.529f, 1.049f, 1f),
                "WheatLight" => new Vector4(0.52f, 0.46f, 0.28f, 1f),
                "Rye" => new Vector4(0.454f, 0.40f, 0.18f, 1f),
                "Sunflower" => new Vector4(0.30f, 0.40f, 0.15f, 1f),   // green-brown under the plants, never pale
                "WheatRich" => new Vector4(0.454f, 0.355f, 0.204f, 1f),   // wheat on screen #C8A85E
                "Steppe" => new Vector4(0.096f, 0.178f, 0.118f, 1f),   // tall summer grass on screen #5F7E3E
                "Stubble" => new Vector4(0.6f, 0.52f, 0.3f, 1f),   // fallow: warm green-brown
                "WheatGreen" => new Vector4(0.34f, 0.36f, 0.16f, 1f),
                "WheatLodged" => new Vector4(0.46f, 0.38f, 0.22f, 1f),
                _ => Vector4.one,
            };
            if (CropLayer(name))
            {
                // the photo texture of wheat has hard drill-row stripes that read as corduroy from the camera: use a 48 px blur of it (same colour, no rows)
                // with no normal or mask map; the faint rows are painted instead, in the splat map
                var soft = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/CropFine.png") ?? AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/WheatSoft.png");   // fine stalk speckle with soft patchy variation: what a far field looks like when the 3D crop is gone
                if (soft != null) { layer.diffuseTexture = soft; layer.normalMapTexture = null; layer.maskMapTexture = null; }
            }
            layer.smoothness = name == "LPPuddle" ? 0.82f : name == "LPMud" ? 0.22f : 0.03f; layer.metallic = 0f; layer.normalScale = Def.urban ? 0.9f : CropLayer(name) ? 0.22f : 0.6f;
            EditorUtility.SetDirty(layer);
            return layer;
        }

        void MakeTerrain(int groundLayer)
        {
            AssetDatabase.Refresh();
            var layers = new TerrainLayer[Def.layers.Length];
            for (int k = 0; k < layers.Length; k++) layers[k] = MakeLayer(Def.layers[k], Def.tiles[k]);

            const int res = 513;
            int amap = 2048;   // 0.2 m per texel: smooth road edges. Splat memory = ceil(layers/4) RGBA8 maps of 16 MB (+mips): 48 MB for Kursk's 9 layers, 32 MB for the 6-layer maps
            var td = new TerrainData { heightmapResolution = res, size = new Vector3(Size, TerrainHeight, Size) };
            var h = new float[res, res];
            for (int j = 0; j < res; j++)
                for (int i = 0; i < res; i++)
                    h[j, i] = HeightAt(-Size / 2 + i * Size / (res - 1), -Size / 2 + j * Size / (res - 1)) / TerrainHeight;
            string dataPath = $"{TerrainDir}/{Def.id}Terrain.asset";
            AssetDatabase.DeleteAsset(dataPath);
            AssetDatabase.CreateAsset(td, dataPath); // created first so the alpha maps are saved with it
            td.SetHeights(0, 0, h);
            td.terrainLayers = layers;
            td.alphamapResolution = amap;

            var a = new float[amap, amap, layers.Length];
            var w = new float[layers.Length];
            for (int j = 0; j < amap; j++)
                for (int i = 0; i < amap; i++)
                {
                    float x = -Size / 2 + (i + 0.5f) * Size / amap, z = -Size / 2 + (j + 0.5f) * Size / amap;
                    System.Array.Clear(w, 0, w.Length);
                    if (Def.urban) { PaintCity(w, x, z); Normalise(w, a, i, j); continue; }
                    if (Def.lowPoly) { PaintMud(w, x, z); Normalise(w, a, i, j); continue; }
                    float dry = Smooth(0.42f, 0.66f, Mathf.PerlinNoise(x * 0.018f + 11f, z * 0.018f + 3f)) * 0.9f
                              + 0.1f * Mathf.PerlinNoise(x * 0.2f, z * 0.2f);
                    w[0] = 1f - dry; w[1] = dry;

                    // bare, trodden earth breaking through everywhere
                    float bare = Mathf.PerlinNoise(x * 0.055f + 31f, z * 0.055f + 57f) * 0.7f + Mathf.PerlinNoise(x * 0.17f, z * 0.17f) * 0.3f;
                    Blend(w, 2, Smooth(0.55f, 0.72f, bare) * 0.8f * Def.patchiness);

                    foreach (var f in Def.fields)
                    {
                        float dx = Mathf.Abs(x - f.x) - f.z / 2f, dz = Mathf.Abs(z - f.y) - f.w / 2f;
                        Blend(w, 3, 1f - Smooth(-1.5f, 2.5f, Mathf.Max(dx, dz)));
                    }

                    float road = DistToRoad(x, z);
                    float wob = Mathf.PerlinNoise(x * 0.3f, z * 0.3f) * 1.4f;
                    Blend(w, 2, 1f - Smooth(Def.roadWidth + wob - 1.2f, Def.roadWidth + wob + 5f, road));
                    if (Def.tyreRuts && road < Def.roadWidth + 1f)
                        Blend(w, 5, (1f - Smooth(0.25f, 0.7f, Mathf.Abs(road - 1.25f))) * (0.2f + 0.2f * Mathf.PerlinNoise(x * 0.09f, z * 0.09f)));

                    float yard = Mathf.Min(Dist(x, z, PlayerHq), Dist(x, z, EnemyHq));
                    Blend(w, 2, (1f - Smooth(16f, 30f, yard + 8f * (Mathf.PerlinNoise(x * 0.12f, z * 0.12f) - 0.5f))) * (0.65f + 0.35f * Mathf.PerlinNoise(x * 0.2f, z * 0.2f)) * (Def.snow > 0f ? 0.4f : 1f));
                    Blend(w, 5, (1f - Smooth(14f, 24f, yard)) * Smooth(0.55f, 0.75f, Mathf.PerlinNoise(x * 0.14f + 3f, z * 0.14f)) * 0.7f);
                    foreach (var s in Def.supplies)
                        Blend(w, 2, (1f - Smooth(s.radius * 0.5f, s.radius * 1.1f, Dist(x, z, s.pos))) * 0.4f);

                    if (Def.canal != null && Def.snow > 0f)   // frozen river: dark earth on the cut banks, dirty snow on the bed
                    {
                        float cd = Canal(x, z, road) / Def.canalDepth;
                        Blend(w, 5, Smooth(0.08f, 0.35f, cd) * (1f - Smooth(0.85f, 0.99f, cd)) * 0.85f);
                        Blend(w, 1, Smooth(0.9f, 0.99f, cd) * 0.8f);
                    }
                    float burn = 0f;
                    foreach (var c in Def.craters)
                        burn = Mathf.Max(burn, 0.75f * (1f - Smooth(0.8f, 4f + Mathf.PerlinNoise(x * 0.7f, z * 0.7f) * 2.4f, Vector2.Distance(new Vector2(x, z), c))));
                    Blend(w, 4, burn);
                    Normalise(w, a, i, j);
                }
            td.SetAlphamaps(0, 0, a);
            if (Def.lowPoly) AddTufts(td, a);
            else if (Def.grass) AddGrass(td, a);
            EditorUtility.SetDirty(td);
            AssetDatabase.SaveAssets();

            var go = Terrain.CreateTerrainGameObject(td);
            go.name = "Terrain";
            go.layer = groundLayer;
            go.transform.position = new Vector3(-Size / 2, -Lift, -Size / 2);
            Terrain = go.GetComponent<Terrain>();
            Terrain.drawInstanced = true;
            Terrain.materialTemplate = HeightBlendMaterial();
            Terrain.heightmapPixelError = 3f;
            Terrain.basemapDistance = 400f;
            Terrain.detailObjectDistance = 140f;
            Terrain.detailObjectDensity = 1f;
        }

        /// <summary>URP Terrain/Lit with height-based blending on: layers meet along the high spots of their mask maps, not in soft blobs.</summary>
        static Material HeightBlendMaterial()
        {
            const string path = "Assets/_Project/Materials/TerrainHeightBlend.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Terrain/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.SetFloat("_EnableHeightBlend", 1f); m.SetFloat("_HeightTransition", 0.22f);
            m.EnableKeyword("_TERRAIN_BLEND_HEIGHT");
            EditorUtility.SetDirty(m);
            return m;
        }

        static void Normalise(float[] w, float[,,] a, int i, int j)
        {
            float sum = 0f;
            foreach (var v in w) sum += v;
            for (int k = 0; k < w.Length; k++) a[j, i, k] = w[k] / sum;
        }

        /// <summary>How much of a garden plot covers (x, z) in a city: patches of lawn kept off the streets.</summary>
        public float Garden(float x, float z)
        {
            float n = Mathf.PerlinNoise(x * 0.045f + 71f, z * 0.045f + 13f) * 0.85f + Mathf.PerlinNoise(x * 0.3f, z * 0.3f) * 0.15f;
            float clear = Smooth(Def.roadWidth + 2.4f, Def.roadWidth + 3f, DistToRoad(x, z))
                          * Smooth(17f, 19f, Mathf.Min(Dist(x, z, PlayerHq), Dist(x, z, EnemyHq)));
            return Smooth(0.56f, 0.6f, n) * clear;
        }

        /// <summary>City ground. Layers: plaza flags, worn earth, street setts, pavement, scorched, lawn.</summary>
        void PaintCity(float[] w, float x, float z)
        {
            w[0] = 1f;
            float worn = Mathf.PerlinNoise(x * 0.04f + 31f, z * 0.04f + 57f) * 0.7f + Mathf.PerlinNoise(x * 0.19f, z * 0.19f) * 0.3f;
            Blend(w, 1, Smooth(0.54f, 0.72f, worn) * 0.85f * Def.patchiness);
            Blend(w, 5, Garden(x, z));

            float road = DistToRoad(x, z);
            Blend(w, 3, 1f - Smooth(Def.roadWidth + 2.1f, Def.roadWidth + 2.5f, road));   // pavement with a crisp kerb
            Blend(w, 2, 1f - Smooth(Def.roadWidth - 0.2f, Def.roadWidth + 0.2f, road));

            if (Def.drifts > 0f)
            {
                float heap = Mathf.PerlinNoise(x * 0.16f + 3f, z * 0.16f + 8f) * 0.65f + Mathf.PerlinNoise(x * 0.6f, z * 0.6f) * 0.35f;
                float edge = 1f - Smooth(0.4f, 2.6f, Mathf.Abs(road - Def.roadWidth - 0.6f));
                Blend(w, 0, Smooth(0.42f, 0.62f, heap) * edge * Def.drifts);
                Blend(w, 1, Smooth(0.5f, 0.75f, Mathf.PerlinNoise(x * 0.11f + 50f, z * 0.11f)) * 0.5f * Def.drifts);
            }

            float burn = 0f;
            foreach (var c in Def.craters)
                burn = Mathf.Max(burn, 0.5f * (1f - Smooth(0.8f, 3.5f + Mathf.PerlinNoise(x * 0.7f, z * 0.7f) * 2.4f, Vector2.Distance(new Vector2(x, z), c))));
            Blend(w, 4, burn);
        }

        /// <summary>Trees and shrubs on the garden plots, clear of buildings and streets.</summary>
        public void Gardens(string[] trees, string[] shrubs, float extent = 155f)
        {
            Physics.SyncTransforms();
            for (float z = -extent; z <= extent; z += 4.6f)
                for (float x = -extent; x <= extent; x += 4.6f)
                {
                    float px = x + R(-1.6f, 1.6f), pz = z + R(-1.6f, 1.6f);
                    if (Garden(px, pz) < 0.9f || !Open(px, pz, Def.roadWidth + 3f)) continue;
                    if (Physics.CheckSphere(Ground(new Vector3(px, 0f, pz)) + Vector3.up * 2f, 1.9f, ~(1 << Terrain.gameObject.layer))) continue;
                    if (NearSupply(px, pz, 8f)) continue;
                    if (R() < 0.45f) Put(trees[Rng.Next(trees.Length)], px, pz, R(0f, 360f), R(0.55f, 0.85f));
                    else Put(shrubs[Rng.Next(shrubs.Length)], px, pz, R(0f, 360f), R(0.5f, 1f));
                }
        }

        public bool NearSupply(float x, float z, float gap)
        {
            foreach (var s in Def.supplies)
                if (Dist(x, z, s.pos) < gap) return true;
            return false;
        }

        /// <summary>Autumn ground. Layers: grass, dark grass, churned mud, field, scorched, standing water.</summary>
        void PaintMud(float[] w, float x, float z)
        {
            float patch = Smooth(0.42f, 0.62f, Mathf.PerlinNoise(x * 0.04f + 11f, z * 0.04f + 3f));
            w[0] = 1f - patch; w[1] = patch;

            // two octaves: a slow wander for organic edges plus a little fine grain (a single 0.42 octave gave a zigzag fringe along the road)
            float ragged = (Mathf.PerlinNoise(x * 0.11f + 2f, z * 0.11f + 8f) - 0.5f) * 0.8f + (Mathf.PerlinNoise(x * 0.31f, z * 0.31f) - 0.5f) * 0.2f;
            bool rich = w.Length > 8;   // 9-layer palette: gravel road, ploughed, stubble
            float cropCover = 0f;
            if (Def.cropSeeds != null)
            {
                var cr = Crop(x, z);
                bool nl = NewLook(x, z);
                float inside = cr.cover;
                if (inside > 0.001f)
                {
                    cropCover = inside;
                    int fi = cr.region, kind = cr.kind;
                    float slow = Mathf.PerlinNoise(x * 0.03f + fi * 9f, z * 0.03f + 41f);
                    if (kind == 2)
                    {
                        Blend(w, 8, inside);
                        Blend(w, 1, inside * (0.35f + 0.4f * Smooth(0.4f, 0.7f, slow)));   // fallow: warm stubble with green grass coming through
                    }
                    else if (kind == 3)     // sunflowers: yellow-green crop in rows, dark soil between
                    {
                        Blend(w, 11, inside);
                        float row = 0.5f + 0.5f * Mathf.Sin(cr.lz * 6.2832f / 1.5f + slow * 2f);
                        Blend(w, 7, inside * Smooth(0.55f, 0.95f, row) * 0.4f);
                    }
                    else if (kind == 5)     // tall steppe grass: green-ochre, dark grass and dry patches
                    {
                        Blend(w, 15, inside * 0.95f);   // silvery grey-green, clearly not straw
                        Blend(w, 13, inside * 0.10f * Smooth(0.3f, 0.8f, Mathf.PerlinNoise(x * 0.012f + 11f, z * 0.012f)));
                    }
                    else if (kind == 6)     // meadow: short green grass
                    {
                        Blend(w, 0, inside); Blend(w, 1, inside * 0.10f * Smooth(0.3f, 0.8f, Mathf.PerlinNoise(x * 0.015f + 9f, z * 0.015f)));
                    }
                    else if (nl)            // the new look: ripe gold with green-brown undertones, greener / thinner and lodged patches, rows barely there (the 3D crop carries them)
                    {
                        Blend(w, 12, inside);   // rye is wheat that is a little greener: no grey crop on the map
                        if (kind == 4) Blend(w, 13, inside * 0.45f);
                        // colour drift inside a field is large and soft (a few percent), never a mottled pattern
                        Blend(w, 13, inside * 0.16f * Smooth(0.3f, 0.8f, Mathf.PerlinNoise(x * 0.012f + fi * 7f, z * 0.012f + 13f)));
                        Blend(w, 14, inside * 0.10f * Smooth(0.35f, 0.85f, Mathf.PerlinNoise(x * 0.014f + 50f, z * 0.014f + 9f)));
                        float row = 0.5f + 0.5f * Mathf.Sin(cr.lz * 6.2832f / 1.6f + slow * 2.5f);
                        Blend(w, 13, inside * 0.04f * Smooth(0.45f, 0.7f, row));
                    }
                    else                    // wheat and rye: one even colour, faint drill stripes, a slow drift towards greener gold
                    {
                        Blend(w, kind == 4 ? 9 : 3, inside);
                        float row = 0.5f + 0.5f * Mathf.Sin(cr.lz * 6.2832f / 1.6f + slow * 2.5f);
                        Blend(w, 10, inside * (0.55f * Smooth(0.45f, 0.7f, row) + 0.2f * Smooth(0.5f, 0.75f, Mathf.PerlinNoise(x * 0.04f + 3f, z * 0.04f + fi * 5f))));
                    }
                    if (!nl) Blend(w, 8, inside * Smooth(0.72f, 0.8f, Mathf.PerlinNoise(x * 0.085f + fi * 31f, z * 0.085f + 8f)) * 0.12f);   // flattened straw
                    // burnt streaks: the fire ran with the wind, wide where it started and narrowing downwind, with a ragged edge and an ash rim
                    foreach (var bn in Def.burns)
                    {
                        if (kind == 5 || kind == 6) break;   // no burnt streaks in the grass fields
                        float dx = x - bn[0], dz = z - bn[1];
                        if (dx * dx + dz * dz > bn[2] * bn[2] * 4.5f) continue;
                        float yw = bn[4] * Mathf.Deg2Rad, u = dx * Mathf.Sin(yw) + dz * Mathf.Cos(yw), v = dx * Mathf.Cos(yw) - dz * Mathf.Sin(yw);
                        float tt = Mathf.Clamp01((u / bn[2] + 1f) * 0.5f), wid = bn[3] * (1.05f - 0.75f * tt);
                        float dd = Mathf.Sqrt((u / bn[2]) * (u / bn[2]) + (v / wid) * (v / wid));
                        dd += (Mathf.PerlinNoise(x * 0.3f + 4f, z * 0.3f) - 0.5f) * 0.5f + (Mathf.PerlinNoise(u * 0.1f + 9f, v * 0.9f) - 0.5f) * 0.6f;
                        Blend(w, 8, inside * 0.7f * (1f - Smooth(0.75f, 1.2f, dd)) * Smooth(0.4f, 0.75f, dd));
                        Blend(w, 4, inside * 0.95f * (1f - Smooth(0.4f, 0.85f, dd)));
                    }
                }
                // tank tracks: two dark rails 1.15 m either side of the line and crushed crop between them: the main detail in a big field
                if (Def.trails.Length > 0 && cropCover > 0.05f)
                {
                    float dT = DistToTrails(x, z);
                    float fade = Smooth(0.05f, 0.5f, cropCover);
                    if (nl)
                    {
                        // two crushed lanes, flattened straw over dark earth, with the crop standing between and beside them
                        float rail = 1f - Smooth(0.2f, 0.52f, Mathf.Abs(dT - 1.15f + ragged * 0.1f));
                        Blend(w, 8, 0.45f * rail * fade); Blend(w, 2, 0.75f * rail * fade);
                    }
                    else
                    {
                        Blend(w, 8, 0.75f * (1f - Smooth(1.0f, 1.7f, dT)) * fade);
                        Blend(w, 2, 0.92f * (1f - Smooth(0.13f, 0.4f, Mathf.Abs(dT - 1.15f + ragged * 0.12f))) * fade);
                    }
                }
            }
            for (int fi = 0; fi < Def.fields.Length; fi++)
            {
                var f = Def.fields[fi];
                int kind = rich && Def.fieldKinds != null && fi < Def.fieldKinds.Length ? Def.fieldKinds[fi] : 0;
                float d = FieldDist(fi, x, z, out float lx, out float lz);
                float inside = 1f - Smooth(-1.4f, 1.4f, d);   // soft edge, no hard rectangle
                if (inside > 0.001f)
                {
                    cropCover = Mathf.Max(cropCover, inside);
                    float slow = Mathf.PerlinNoise(x * 0.03f + fi * 9f, z * 0.03f + 41f);
                    if (kind == 2)          // fallow: dry stubble with steppe grass coming through
                    {
                        Blend(w, 8, inside);
                        Blend(w, 1, inside * (0.35f + 0.4f * Smooth(0.4f, 0.7f, slow)));   // fallow: warm stubble with green grass coming through
                    }
                    else if (kind == 3)     // sunflowers: yellow-green crop in rows with dark soil showing between
                    {
                        Blend(w, 11, inside);
                        float row = 0.5f + 0.5f * Mathf.Sin(lz * 6.2832f / 1.5f + slow * 2f);
                        Blend(w, 7, inside * Smooth(0.55f, 0.95f, row) * 0.5f);
                    }
                    else                    // wheat (layer 3) and rye (layer 9): drill rows along the field's own x axis, slow patches of greener gold
                    {
                        Blend(w, kind == 4 ? 9 : 3, inside);
                        float row = 0.5f + 0.5f * Mathf.Sin(lz * 6.2832f / 1.4f + slow * 2.5f);
                        Blend(w, 10, inside * (0.10f * Smooth(0.35f, 0.75f, row) + 0.55f * Smooth(0.5f, 0.72f, Mathf.PerlinNoise(x * 0.045f + 3f, z * 0.045f + fi * 5f))));
                        if (kind == 4) Blend(w, 3, inside * Smooth(0.45f, 0.7f, Mathf.PerlinNoise(x * 0.05f + 70f, z * 0.05f)) * 0.35f);
                    }
                    // trampled patches: flattened straw, paler and greyer
                    Blend(w, 8, inside * Smooth(0.66f, 0.76f, Mathf.PerlinNoise(x * 0.085f + fi * 31f, z * 0.085f + 8f)) * 0.6f);
                    // burnt patches: black core, ash-pale edge (Kursk's fields burned); two to three per field at fixed spots
                    var hr = new System.Random(1000 + fi);
                    for (int bp = 0; bp < 3; bp++)
                    {
                        if (bp > (kind == 3 ? 0 : 1)) break;
                        float bx = f.x + ((float)hr.NextDouble() - 0.5f) * f.z * 0.6f, bz = f.y + ((float)hr.NextDouble() - 0.5f) * f.w * 0.6f, br = 2.2f + (float)hr.NextDouble() * 2.4f;
                        float bd = Vector2.Distance(new Vector2(x, z), new Vector2(bx, bz)) + (Mathf.PerlinNoise(x * 0.35f + bp, z * 0.35f) - 0.5f) * br * 0.9f;
                        Blend(w, 8, inside * 0.7f * (1f - Smooth(br * 0.7f, br * 1.35f, bd)) * Smooth(br * 0.35f, br * 0.8f, bd));   // ash ring
                        Blend(w, 4, inside * 0.95f * (1f - Smooth(br * 0.35f, br * 0.8f, bd)));
                    }
                }
            }
            // the strip of rank weeds and tall grass between fields
            Blend(w, 1, Weed(x, z) * 0.85f);
            // trampled stubble flanking each tank trail, so the track blends into the crop instead of cutting a fringe
            if (Def.trails.Length > 0 && cropCover > 0.05f && Def.cropSeeds == null)
            {
                float dT = DistToTrails(x, z) + ragged * 1.2f;
                Blend(w, 8, 0.8f * (1f - Smooth(1.3f, 3.4f, dT)) * Smooth(0.05f, 0.5f, cropCover));
            }

            float road = DistToRoad(x, z);
            float yard = Mathf.Min(Dist(x, z, PlayerHq), Dist(x, z, EnemyHq));
            float mud = 1f - Smooth(Def.roadWidth - 0.3f, Def.roadWidth + 1.5f, road + ragged * 2.6f);
            mud = Mathf.Max(mud, 1f - Smooth(13f, 24f, yard + ragged * 14f));
            foreach (var s in Def.supplies)
                mud = Mathf.Max(mud, 0.8f * (1f - Smooth(s.radius * 0.2f, s.radius * 0.8f, Dist(x, z, s.pos) + ragged * 12f)));

            float water = 0f, burn = 0f;
            bool nlk = NewLook(x, z);
            float crushed = 0f;
            for (int ci = 0; ci < Def.craters.Length; ci++)
            {
                var c = Def.craters[ci];
                float d = Vector2.Distance(new Vector2(x, z), c) + ragged * 1.6f;
                if (nlk)
                {
                    // blown out unevenly: stretched the way the earth was thrown, ragged outline, flattened and scorched crop round it
                    if ((c.x - x) * (c.x - x) + (c.y - z) * (c.y - z) > 260f) continue;
                    d = CraterD(ci, c, x, z);
                    float fresh = CraterOld(ci) ? 0.25f : 1f;   // old holes are grassed over: pale dry earth rim, no scorch
                    mud = Mathf.Max(mud, fresh * (1f - Smooth(2.4f, 3.9f, d)));
                    if (CraterOld(ci)) { Blend(w, 1, (1f - Smooth(1.5f, 3.6f, d)) * 0.7f); Blend(w, 0, (1f - Smooth(2.8f, 4.5f, d)) * 0.4f); }
                    if (ci % 3 == 0) water = Mathf.Max(water, fresh * (1f - Smooth(0.7f, 1.3f, d)));
                    burn = Mathf.Max(burn, fresh * 0.55f * (1f - Smooth(3.6f, 6.5f, d)) * Smooth(1.8f, 3f, d));
                    crushed = Mathf.Max(crushed, fresh * (1f - Smooth(3.8f, 8.5f, d)) * Smooth(2.5f, 3.8f, d));
                    continue;
                }
                mud = Mathf.Max(mud, 1f - Smooth(2f, 3.6f, d));
                water = Mathf.Max(water, 1f - Smooth(1f, 1.35f, d));
                burn = Mathf.Max(burn, 0.3f * (1f - Smooth(2.2f, 4.6f, d)) * Smooth(1.3f, 2f, d));
            }
            if (crushed > 0f) { Blend(w, 14, crushed * 0.9f * cropCover); Blend(w, 8, crushed * 0.25f * cropCover); }
            // water lying in the wheel ruts, and in hollows beside the road
            if (road < Def.roadWidth)
                water = Mathf.Max(water, (1f - Smooth(0.2f, 0.42f, Mathf.Abs(road - 1.25f + ragged * 0.35f)))
                                         * Smooth(0.5f, 0.6f, Mathf.PerlinNoise(x * 0.2f + 7f, z * 0.2f + 19f)));
            float hollow = Mathf.PerlinNoise(x * 0.12f + 90f, z * 0.12f + 40f) * 0.8f + Mathf.PerlinNoise(x * 0.5f, z * 0.5f) * 0.2f;
            float near = 1f - Smooth(9f, 16f, road);
            near *= 1f - Smooth(0.05f, 0.6f, cropCover);   // no brown stains on the wheat beside a road
            mud = Mathf.Max(mud, Smooth(0.6f, 0.68f, hollow) * near);
            water = Mathf.Max(water, Smooth(0.7f, 0.725f, hollow) * near);

            if (Def.trails.Length > 0 && Def.cropSeeds == null) mud = Mathf.Max(mud, 0.9f * (1f - Smooth(0.9f, 1.9f, DistToTrails(x, z) + ragged * 0.8f)));
            Blend(w, 2, mud);
            if (rich)
            {
                // a gravelled crown with muddy shoulders and wet wheel ruts
                float core = 1f - Smooth(Def.roadWidth * 0.3f, Def.roadWidth * 0.95f, road + ragged * 1.3f);
                Blend(w, 6, core * 0.85f * (0.7f + 0.3f * Mathf.PerlinNoise(x * 0.5f, z * 0.5f)));
                if (road < Def.roadWidth + 0.5f)
                    Blend(w, 2, (1f - Smooth(0.18f, 0.6f, Mathf.Abs(road - 1.25f + ragged * 0.3f))) * 0.75f);
                // the balka: dark rank grass on the banks, damp mud in the bed
                float rv = Ravine(x, z);
                Blend(w, 1, Smooth(0.05f, 0.5f, rv) * 0.8f);
                Blend(w, 2, Smooth(0.6f, 0.95f, rv) * 0.7f);
            }
            Blend(w, 4, burn);
            Blend(w, 2, water * 0.6f);   // wet ground reads as darker mud; the glossy puddle layer looked like white paint
        }

        /// <summary>Clumps of thin blades standing on the grass, olive and straw.</summary>
        void AddTufts(TerrainData td, float[,,] a)
        {
            const int res = 1024;
            td.SetDetailResolution(res, 32);
            td.SetDetailScatterMode(DetailScatterMode.InstanceCountMode);
            bool rich = a.GetLength(2) > 8;
            var prefabs = new List<GameObject> { Tuft("TuftOlive", new Color32(0x6f, 0x6a, 0x3a, 255), 3), Tuft("TuftStraw", new Color32(0x86, 0x70, 0x34, 255), 8) };
            if (rich) { prefabs.Add(Tuft("TuftWheat", new Color32(0xd8, 0xb0, 0x5c, 255), 14, 1.15f, 26, 0.03f)); prefabs.Add(Tuft("TuftStubble", new Color32(0xb8, 0xa4, 0x68, 255), 21, 0.45f)); prefabs.Add(Tuft("TuftSunStalk", new Color32(0x4a, 0x5e, 0x26, 255), 33, 2.6f, 22, 0.06f)); prefabs.Add(Tuft("TuftSunBloom", new Color32(0xd6, 0xa6, 0x1c, 255), 34, 2.8f, 10, 0.12f)); }
            var protos = new DetailPrototype[prefabs.Count];
            for (int k = 0; k < protos.Length; k++)
                protos[k] = new DetailPrototype
                {
                    prototype = prefabs[k], usePrototypeMesh = true, useInstancing = true, renderMode = DetailRenderMode.VertexLit,
                    minWidth = k == 2 ? 1.4f : 1.1f, maxWidth = k == 2 ? 2.2f : 2f, minHeight = k == 2 ? 0.75f : 0.9f, maxHeight = k == 2 ? 1.1f : 1.7f, noiseSpread = 0.3f,
                    healthyColor = Color.white, dryColor = Color.white,
                };
            td.detailPrototypes = protos;
            var maps = new int[prefabs.Count][,];
            for (int k = 0; k < maps.Length; k++) maps[k] = new int[res, res];
            int amap = a.GetLength(0);
            for (int j = 0; j < res; j++)
                for (int i = 0; i < res; i++)
                {
                    int u = i * amap / res, v = j * amap / res;
                    float grassy = a[v, u, 0] + a[v, u, 1];
                    float x = -Size / 2 + i * Size / res, z = -Size / 2 + j * Size / res;
                    float clump = Smooth(0.38f, 0.68f, Mathf.PerlinNoise(x * 0.11f + 5f, z * 0.11f + 9f));
                    if (grassy > 0.7f && R() < 0.05f + 0.34f * clump) maps[R() < 0.6f ? 0 : 1][j, i] = 1;
                    if (rich)
                    {
                        // the ground carries the crop; 3D plants only where the eye is drawn: field edges, beside tracks, the weed strip between fields
                        float crop = a[v, u, 3] + a[v, u, 9] + a[v, u, 10], sun = a[v, u, 11], stub = a[v, u, 8];
                        float ws = Weed(x, z);
                        if (ws > 0.05f) { if (R() < 0.7f * ws) maps[1][j, i] = 1; else if (R() < 0.22f * ws) maps[0][j, i] = 1; }
                        if (crop + sun + stub > 0.4f)
                        {
                            float edge, dT = Def.trails.Length > 0 ? DistToTrails(x, z) : 99f, nearTrack = 0f;
                            if (Def.cropSeeds != null) edge = 1f - Smooth(0.9f, 4.5f, Crop(x, z).edgeDist);
                            else
                            {
                                float depth = -1e9f;
                                for (int fi = 0; fi < Def.fields.Length; fi++) depth = Mathf.Max(depth, -FieldDist(fi, x, z));
                                edge = 1f - Smooth(1.2f, 7f, depth);
                                nearTrack = Smooth(2.5f, 3.3f, dT) * (1f - Smooth(3.3f, 7f, dT));
                            }
                            bool nlk = NewLook(x, z);
                            if (!nlk && crop > 0.55f && R() < 0.0015f + 0.42f * edge * edge + 0.12f * nearTrack) maps[2][j, i] = 1;
                            if (!nlk && stub > 0.6f && R() < 0.09f) maps[3][j, i] = 1;
                            if (!nlk && stub > 0.6f && R() < 0.1f) maps[1][j, i] = 1;   // tall steppe grass seeding the fallow
                            if (!nlk && sun > 0.4f && dT > 2.4f)   // the new look has instanced sunflowers instead
                            {
                                if (R() < 0.1f + 0.7f * edge) maps[4][j, i] = 1;
                                if (R() < 0.03f + 0.22f * edge) maps[5][j, i] = 1;
                            }
                        }
                        if (a[v, u, 1] > 0.55f && R() < 0.18f * Smooth(0.4f, 0.7f, Mathf.PerlinNoise(x * 0.07f, z * 0.07f))) maps[1][j, i] = 1;   // rank weeds on dark grass
                    }
                }
            for (int k = 0; k < maps.Length; k++) td.SetDetailLayer(0, 0, k, maps[k]);
        }

        static GameObject Tuft(string name, Color colour, int seed, float tall = 1f, int blades = 14, float width = 0.022f)
        {
            string dir = "Assets/_Project/Models/Foliage";
            System.IO.Directory.CreateDirectory(dir);
            var r = new System.Random(seed);
            float Next(float lo, float hi) => lo + (float)r.NextDouble() * (hi - lo);
            var v = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i < blades; i++)
            {
                float a = Next(0f, 6.283f), from = Next(0f, 0.2f), lean = Next(0.04f, 0.26f) * Mathf.Sqrt(tall), h = Next(0.18f, 0.46f) * tall;
                var root = new Vector3(Mathf.Cos(a) * from, 0f, Mathf.Sin(a) * from);
                var side = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)) * width;
                int n = v.Count;
                v.Add(root - side); v.Add(root + side); v.Add(root + new Vector3(Mathf.Cos(a) * lean, h, Mathf.Sin(a) * lean));
                t.AddRange(new[] { n, n + 2, n + 1 });
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(v); mesh.SetTriangles(t, 0);
            var up = new Vector3[v.Count];
            for (int i = 0; i < up.Length; i++) up[i] = Vector3.up;   // lit like the ground they stand on
            mesh.normals = up;
            mesh.RecalculateBounds();
            AssetDatabase.DeleteAsset($"{dir}/{name}.asset");
            AssetDatabase.CreateAsset(mesh, $"{dir}/{name}.asset");

            var mat = AssetDatabase.LoadAssetAtPath<Material>($"{dir}/{name}.mat");
            if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, $"{dir}/{name}.mat"); }
            mat.SetColor("_BaseColor", colour);
            mat.SetFloat("_Smoothness", 0f); mat.SetFloat("_Cull", (float)CullMode.Off);
            mat.SetFloat("_SpecularHighlights", 0f); mat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);

            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = Weathering.For(mat, name);
            go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;   // grass never casts
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{dir}/{name}.prefab");
            Object.DestroyImmediate(go);
            return prefab;
        }

        /// <summary>3D grass tufts as terrain details, thick on grass, none on roads, yards, craters and fields.</summary>
        void AddGrass(TerrainData td, float[,,] a)
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/GrassTuft.png");
            if (tex == null) { Debug.LogWarning("GrassTuft.png missing: run Tools/Terrain/gen_textures.py"); return; }
            const int res = 1024;
            td.SetDetailResolution(res, 32);
            td.SetDetailScatterMode(DetailScatterMode.InstanceCountMode);
            td.detailPrototypes = new[]
            {
                new DetailPrototype
                {
                    prototypeTexture = tex, usePrototypeMesh = false, renderMode = DetailRenderMode.GrassBillboard,
                    minWidth = 0.5f, maxWidth = 0.9f, minHeight = 0.2f, maxHeight = 0.45f, noiseSpread = 0.4f,
                    healthyColor = Def.grassHealthy, dryColor = Def.grassDry,
                },
                new DetailPrototype   // sparse tall straw
                {
                    prototypeTexture = tex, usePrototypeMesh = false, renderMode = DetailRenderMode.GrassBillboard,
                    minWidth = 0.7f, maxWidth = 1.3f, minHeight = 0.45f, maxHeight = 0.85f, noiseSpread = 0.2f,
                    healthyColor = Def.grassDry, dryColor = Def.grassDry * 0.85f,
                },
            };
            var map = new int[res, res];
            var tall = new int[res, res];
            int amap = a.GetLength(0);
            for (int j = 0; j < res; j++)
                for (int i = 0; i < res; i++)
                {
                    int u = i * amap / res, v = j * amap / res;
                    float grassy = Def.urban ? a[v, u, 5] : a[v, u, 0] + a[v, u, 1];
                    float x = -Size / 2 + i * Size / res, z = -Size / 2 + j * Size / res;
                    float clump = Smooth(0.4f, 0.7f, Mathf.PerlinNoise(x * 0.09f + 5f, z * 0.09f + 9f));
                    if (grassy > 0.75f && R() < 0.05f + 0.4f * clump) map[j, i] = 1;
                    else if (!Def.urban && grassy > 0.55f && R() < 0.004f + 0.09f * Smooth(0.55f, 0.75f, Mathf.PerlinNoise(x * 0.05f, z * 0.05f))) tall[j, i] = 1;
                }
            td.SetDetailLayer(0, 0, 0, map);
            td.SetDetailLayer(0, 0, 1, tall);
        }

        static void Blend(float[] w, int layer, float amount)
        {
            amount = Mathf.Clamp01(amount);
            for (int k = 0; k < w.Length; k++) w[k] *= 1f - amount;
            w[layer] += amount;
        }

        // ---------------------------------------------------------------------------------- placing

        static readonly Dictionary<string, GameObject> models = new();

        static GameObject Model(string name)
        {
            var foliage = Foliage.Prefab(name);
            if (foliage != null) return foliage;
            if (models.TryGetValue(name, out var cached) && cached != null) return cached;
            foreach (var folder in new[] { "Props", "Units", "Buildings" })
                foreach (var guid in AssetDatabase.FindAssets($"{name} t:Model", new[] { $"{ModelRoot}/{folder}" }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (System.IO.Path.GetFileNameWithoutExtension(path) == name) return models[name] = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                }
            Debug.LogWarning($"Model '{name}' missing: run Tools/Blender/build_props.sh");
            return null;
        }

        public Vector3 Ground(Vector3 p)
        {
            p.y = Terrain.SampleHeight(p) + Terrain.transform.position.y;
            return p;
        }

        /// <summary>Decoration without collision.</summary>
        public readonly Dictionary<string, int> Placed = new();   // how many of each prop this build placed, for budget reports
        public GameObject Put(string prop, float x, float z, float yaw, float scale = 1f, Transform parent = null)
        {
            var model = Model(prop);
            if (model == null) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(model, parent != null ? parent : Deco);
            Placed[prop] = Placed.TryGetValue(prop, out var pc) ? pc + 1 : 1;
            go.transform.SetPositionAndRotation(Ground(new Vector3(x, 0f, z)), Quaternion.Euler(0f, yaw, 0f));
            go.transform.localScale = Vector3.one * scale;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
            if (SettlesIntoGround(prop)) Settle(go, prop, x, z, yaw);
            // small props do not cast shadows: they cost a shadow-map draw each and the shadow is a few pixels
            foreach (var r in go.GetComponentsInChildren<Renderer>())
                if (r.bounds.size.magnitude < 1.4f) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        static bool SettlesIntoGround(string prop) =>
            prop is "Sandbags" or "Crates" or "Barrels" or "LogPile" or "Barricade" or "Cart" or "SupplyPile" or "Haystack" or "Hedgehog" or "Bench";

        /// <summary>Ground contact: the prop sinks a hand's breadth into the terrain and sits on a scuffed-earth skirt that blends it into the grass.</summary>
        void Settle(GameObject go, string prop, float x, float z, float yaw)
        {
            go.transform.position += Vector3.down * (prop == "Haystack" ? 0.12f : 0.07f);
            var b = new Bounds(go.transform.position, Vector3.zero);
            foreach (var r in go.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
            float span = Mathf.Max(b.size.x, b.size.z);
            if (span < 0.5f) return;
            Decal("Soil", b.center.x, b.center.z, span * 1.55f, R(0f, 360f), R(0.8f, 1f));
        }

        GameObject Blocker(string name, float x, float z, float yaw, Vector3 size, float centreZ, bool blocksSight)
        {
            var root = new GameObject(name);
            root.transform.SetParent(Solids);
            root.transform.SetPositionAndRotation(Ground(new Vector3(x, 0f, z)), Quaternion.Euler(0f, yaw, 0f));
            var box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, size.y * 0.5f, centreZ); box.size = size;
            var mod = root.AddComponent<NavMeshModifier>();
            mod.overrideArea = true; mod.area = 1;
            if (blocksSight) root.AddComponent<VisionBlocker>();
            return root;
        }

        /// <summary>A solid structure: units walk around it; tall ones also block sight.</summary>
        public GameObject Solid(string prop, float x, float z, float yaw, Vector3 size, float centreZ = 0f, bool blocksSight = true)
        {
            var root = Blocker(prop, x, z, yaw, size, centreZ, blocksSight);
            var model = Model(prop);
            if (model != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
                inst.transform.localPosition = Vector3.zero; inst.transform.localRotation = Quaternion.identity;
            }
            if (SettlesIntoGround(prop)) { var seated = root.transform.childCount > 0 ? root.transform.GetChild(0).gameObject : null; if (seated != null) Settle(seated, prop, x, z, yaw); }
            if (prop is "Sandbags" or "Barricade" || prop.StartsWith("BerlinStreet_Barricade")) root.AddComponent<Cover>();
            else if (prop == "Embankment") root.AddComponent<Cover>();
            if (prop.Contains("Ruin") || prop.Contains("House") || prop.Contains("Izba") || prop == "Church" || prop.Contains("Shed") || prop.StartsWith("BerlinTen"))
            {
                // scuffed earth and spilt rubble round the foot so nothing sits on the terrain like a model on a table
                float span = Mathf.Max(size.x, size.z);
                Decal("Soil", x, z, span * 1.7f, R(0f, 360f), R(0.85f, 1.1f));
                if (!prop.StartsWith("BerlinTen")) Decal("Stain", x + R(-1.5f, 1.5f), z + R(-1.5f, 1.5f), span * 1.1f, R(0f, 360f));
 for (int i = 0; i < (prop.Contains("Mazanka") || prop.StartsWith("BerlinTen") ? 0 : 4); i++)
                {
                    float ang = R(0f, Mathf.PI * 2f), rr = Mathf.Max(size.x, size.z) * R(0.5f, 0.7f);
                    Put("Debris", x + Mathf.Cos(ang) * rr, z + Mathf.Sin(ang) * rr, R(0f, 360f), R(0.25f, 0.5f));
                }
            }
            MakeEnterable(root, prop, size);
            return root;
        }

        /// <summary>A structure made of several solid boxes (an L-shaped corner building, a wall with a gap): one model, one blocker per box.
        /// Each box is (centre, size) in the model's local frame (centre.y is the box middle).</summary>
        public GameObject SolidParts(string prop, float x, float z, float yaw, (Vector3 centre, Vector3 size)[] boxes, bool blocksSight = true)
        {
            var root = new GameObject(prop);
            root.transform.SetParent(Solids);
            root.transform.SetPositionAndRotation(Ground(new Vector3(x, 0f, z)), Quaternion.Euler(0f, yaw, 0f));
            var model = Model(prop);
            if (model != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
                inst.transform.localPosition = Vector3.zero; inst.transform.localRotation = Quaternion.identity;
            }
            int n = 0;
            foreach (var (centre, size) in boxes)
            {
                var part = new GameObject("Part" + n++);
                part.transform.SetParent(root.transform, false);
                var box = part.AddComponent<BoxCollider>();
                box.center = centre; box.size = size;
                var mod = part.AddComponent<NavMeshModifier>();
                mod.overrideArea = true; mod.area = 1;
                if (blocksSight) part.AddComponent<VisionBlocker>();
            }
            return root;
        }

        /// <summary>Houses, blocks, ruins and sheds can be garrisoned and shot to pieces, as in Generals.</summary>
        void MakeEnterable(GameObject root, string prop, Vector3 size)
        {
            bool tenement = prop.StartsWith("BerlinTen") && !prop.Contains("Collapsed");
            bool ruin = prop.Contains("Ruin") || (tenement && !prop.Contains("_Intact"));
            if (!ruin && !tenement && !prop.Contains("House") && !prop.Contains("Block") && !prop.Contains("Izba") && !prop.Contains("Shed") && prop != "Church") return;
            float area = size.x * size.z;
            int slots = Mathf.Clamp(Mathf.RoundToInt(area / 14f), 2, 10);
            if (ruin) slots = Mathf.Max(2, slots * 2 / 3);
            float hp = Mathf.Clamp(area * (ruin ? 5f : 9f) + size.y * 25f, 250f, 2200f);
            var g = root.AddComponent<YellowFront.Buildings.Garrison>();
            g.Setup(slots, new Vector2(size.x, size.z), hp, Model("Debris"));
        }

        /// <summary>Grows small props over the surface of an object, e.g. brush and stones on an earth bank.</summary>
        public void Clothe(GameObject target, string[] props, int count, float minScale, float maxScale)
        {
            var temp = new List<MeshCollider>();
            var bounds = new Bounds(target.transform.position, Vector3.zero);
            foreach (var filter in target.GetComponentsInChildren<MeshFilter>())
            {
                var col = filter.gameObject.AddComponent<MeshCollider>();
                col.sharedMesh = filter.sharedMesh;
                temp.Add(col);
                bounds.Encapsulate(filter.GetComponent<Renderer>().bounds);
            }
            Physics.SyncTransforms();
            for (int i = 0, tries = 0; i < count && tries < count * 6; tries++)
            {
                var ray = new Ray(new Vector3(R(bounds.min.x, bounds.max.x), bounds.max.y + 2f, R(bounds.min.z, bounds.max.z)), Vector3.down);
                foreach (var col in temp)
                {
                    if (!col.Raycast(ray, out var hit, 40f)) continue;
                    var go = Put(props[Rng.Next(props.Length)], hit.point.x, hit.point.z, R(0f, 360f), R(minScale, maxScale));
                    if (go != null) go.transform.position = hit.point - Vector3.up * 0.12f;
                    i++;
                    break;
                }
            }
            foreach (var col in temp) Object.DestroyImmediate(col);
        }

        public void Forest(float x, float z, float width, float depth, string[] mix, string undergrowth = "BushA", float density = 1f)
        {
            var root = Blocker("Forest", x, z, 0f, new Vector3(width, 8f, depth), 0f, true).transform;
            int count = Mathf.RoundToInt(width * depth / 17f * density);
            var placed = new List<Vector2>();
            for (int i = 0, tries = 0; i < count && tries < count * 8; tries++)
            {
                var q = new Vector2(R(-0.5f, 0.5f) * (width - 1f), R(-0.5f, 0.5f) * (depth - 1f));
                bool ok = true;
                foreach (var o in placed) if ((o - q).sqrMagnitude < 6f) { ok = false; break; }
                if (!ok) continue;
                placed.Add(q); i++;
                Put(mix[Rng.Next(mix.Length)], x + q.x, z + q.y, R(0f, 360f), R(0.68f, 0.98f), root);
            }
            if (undergrowth != null)
                for (int i = 0; i < (width + depth) * Mathf.Clamp01(density + 0.2f); i++)
                {
                    // a ragged fringe so the wood does not end in a straight line
                    bool side = R() < 0.5f;
                    float u = R(-0.55f, 0.55f), v = (R() < 0.5f ? -0.5f : 0.5f) + R(-0.07f, 0.1f);
                    Put(undergrowth, x + (side ? u : v) * width, z + (side ? v : u) * depth, R(0f, 360f), R(0.6f, 1.1f), root);
                }
        }

        /// <summary>A knocked-out tank or truck, scorched black, usually still smoking.</summary>
        public void Wreck(string unitModel, float x, float z, float yaw, bool burning)
        {
            var root = Blocker("Wreck", x, z, yaw, new Vector3(3.6f, 2.6f, 6.4f), 0f, false);
            var model = Model(unitModel);
            if (model == null) return;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
            inst.transform.localPosition = new Vector3(0f, -0.12f, 0f);
            inst.transform.localRotation = Quaternion.Euler(R(-4f, 4f), 0f, R(-6f, 6f));
            inst.transform.localScale = Vector3.one * 1.2f;
            foreach (var t in inst.GetComponentsInChildren<Transform>())
                if (t.name == "turret") t.localRotation *= Quaternion.Euler(0f, 0f, R(-50f, 50f));
            foreach (var r in inst.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = Burnt(mats[i]);
                r.sharedMaterials = mats;
            }
            if (burning) Fire(x, z, 1.5f);
            Decal("Blast", x, z, R(7f, 9f), R(0f, 360f));
            Decal("Oil", x + R(-1.5f, 1.5f), z + R(-1.5f, 1.5f), R(3f, 4.5f), R(0f, 360f));
            for (int i = 0; i < 2; i++) Put("Debris", x + R(-4f, 4f), z + R(-4f, 4f), R(0f, 360f), R(0.35f, 0.6f));
        }

        static Material Burnt(Material source)
        {
            if (source == null) return null;
            string path = $"Assets/_Project/Materials/Burnt_{source.name}_{(source.mainTexture != null ? source.mainTexture.name : "flat")}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(source); AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", new Color(0.55f, 0.46f, 0.38f));
            EditorUtility.SetDirty(m);
            return m;
        }

        public void Fire(float x, float z, float height = 0.4f)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Resources/Fx/Fire.prefab");
            if (prefab == null) return;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, Deco);
            go.transform.position = Ground(new Vector3(x, 0f, z)) + Vector3.up * height;
        }

        /// <summary>Faint smoke from a burnt ruin's chimney; `local` is the chimney top in the model's own frame.</summary>
        public void RuinSmoke(float x, float z, float yaw, Vector3 local)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Resources/Fx/RuinSmoke.prefab");
            if (prefab == null) return;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, Deco);
            go.transform.position = Ground(new Vector3(x, 0f, z)) + Quaternion.Euler(0f, yaw, 0f) * local;
        }

        /// <summary>A tall, slow smoke column far outside the play area (the skyline of a burning city): the ruin-smoke emitter scaled up.</summary>
        public void SmokeColumn(float x, float z, float scale)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Resources/Fx/RuinSmoke.prefab");
            if (prefab == null) return;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, Deco);
            go.name = "SmokeColumn";
            go.transform.position = Ground(new Vector3(x, 0f, z));
            go.transform.localScale = Vector3.one * scale;
        }

        /// <summary>True where small decoration would not be in the way: off the roads and out of the base yards.</summary>
        public bool Open(float x, float z, float roadGap = 4.5f) =>
            DistToRoad(x, z) > roadGap && Dist(x, z, PlayerHq) > 24f && Dist(x, z, EnemyHq) > 24f && !NearSupply(x, z, 6f);

        /// <summary>Clumps of bushes, stones and tufts of rubble over the whole play area.</summary>
        public void Scatter(string[] props, int clumps, int perClump, float spread, float minScale, float maxScale, float extent = 150f)
        {
            for (int c = 0; c < clumps; c++)
            {
                float cx = R(-extent, extent), cz = R(-extent, extent);
                if (c % 2 == 0) { cx *= 0.45f; cz *= 0.7f; } // denser where the camera spends its time
                int n = 1 + Rng.Next(perClump);
                for (int k = 0; k < n; k++)
                {
                    float x = cx + R(-spread, spread), z = cz + R(-spread, spread);
                    if (!Open(x, z)) continue;
                    Put(props[Rng.Next(props.Length)], x, z, R(0f, 360f), R(minScale, maxScale));
                }
            }
        }

        // ---------------------------------------------------------------------------------- ground decals

        static Material DecalMaterial(string name)
        {
            string path = $"Assets/_Project/Materials/Decal_{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/_Project/Textures/Decals/{name}.png"));
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f); m.SetFloat("_Smoothness", 0f);
            m.SetFloat("_SpecularHighlights", 0f); m.SetFloat("_EnvironmentReflections", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF"); m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent - 100;
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        static Mesh DecalQuad()
        {
            const string path = "Assets/_Project/Meshes/DecalQuad.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null) return mesh;
            mesh = new Mesh
            {
                vertices = new[] { new Vector3(-0.5f, 0, -0.5f), new Vector3(-0.5f, 0, 0.5f), new Vector3(0.5f, 0, 0.5f), new Vector3(0.5f, 0, -0.5f) },
                uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) },
                normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up },
                triangles = new[] { 0, 1, 2, 0, 2, 3 },
            };
            mesh.RecalculateTangents();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        /// <summary>Projects a decal down onto whatever is below (terrain, rubble, ruts). Size is across; aspect stretches the other axis.</summary>
        public void Decal(string name, float x, float z, float size, float yaw, float aspect = 1f)
        {
            if (Def.snow > 0f && name == "Soil") return;   // the tan scuff skirt reads as sand on snow
            var go = new GameObject(name);
            go.transform.SetParent(Deco, false);
            go.transform.SetPositionAndRotation(Ground(new Vector3(x, 0f, z)) + Vector3.up * 1f, Quaternion.Euler(90f, yaw, 0f));
            var dp = go.AddComponent<DecalProjector>();
            dp.material = DecalSetup.Projector(name);
            dp.size = new Vector3(size, size * aspect, 3f);
            dp.pivot = new Vector3(0f, 0f, 1.5f);
            dp.drawDistance = 150f; dp.fadeScale = 0.9f; dp.startAngleFade = 70f; dp.endAngleFade = 90f;
            dp.fadeFactor = 0.55f + 0.45f * R();
        }

        /// <summary>Wheel / track marks laid along every road, a little off-centre, in the ruts.</summary>
        public void TrackRoads(float spacing = 5f, float strength = 0.8f)
        {
            foreach (var road in Def.roads)
                for (int i = 0; i + 1 < road.Length; i++)
                {
                    Vector2 a = road[i], b = road[i + 1], dir = (b - a).normalized, side = new Vector2(-dir.y, dir.x);
                    float yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
                    for (float t = R(0f, spacing); t < (b - a).magnitude; t += spacing * R(0.8f, 1.3f))
                    {
                        var p = a + dir * t + side * R(-0.9f, 0.9f);
                        if (Dist(p.x, p.y, PlayerHq) < 22f || Dist(p.x, p.y, EnemyHq) < 22f) continue;
                        Decal("Track", p.x, p.y, R(2.6f, 3.3f), yaw + R(-3f, 3f), R(2.1f, 2.8f));
                    }
                }
        }

        /// <summary>Pairs of caterpillar tracks pressed through the crops along Def.trails.</summary>
        public void TrackTrails(float spacing = 3.4f)
        {
            foreach (var line in Def.trails)
                for (int i = 0; i + 1 < line.Length; i++)
                {
                    Vector2 a = line[i], b = line[i + 1], dir = (b - a).normalized;
                    float yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
                    for (float t = R(0f, spacing); t < (b - a).magnitude; t += spacing * R(0.85f, 1.2f))
                    {
                        var p = a + dir * t;
                        if (Dist(p.x, p.y, PlayerHq) < 22f || Dist(p.x, p.y, EnemyHq) < 22f) continue;
                        Decal("Track", p.x, p.y, R(2.8f, 3.4f), yaw + R(-2f, 2f), R(1.9f, 2.5f));
                    }
                }
        }

        /// <summary>A rounded earth ridge: shape comes from the heightmap (Def.berms); this adds the blocker and cover the old slab had.</summary>
        public GameObject BermBlocker(float x, float z, Vector3 size)
        {
            var root = Blocker("Embankment", x, z, 0f, size, 0f, false);
            root.transform.position -= Vector3.up * (Def.bermHeight - 0.15f);
            root.AddComponent<Cover>();
            return root;
        }

        /// <summary>Dense hedge of shrubs (with the odd tree) along a line, broken where tracks cross it.</summary>
        public void Hedgerow(Vector2 a, Vector2 b, string[] shrubs, string[] trees, float spacing = 2.4f, float gap = 0.1f)
        {
            Vector2 d = (b - a).normalized;
            float yaw = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;
            for (float t = 0f; t < (b - a).magnitude; t += spacing * R(0.7f, 1.2f))
            {
                var p = a + d * t + new Vector2(-d.y, d.x) * R(-0.5f, 0.5f);
                if (DistToRoad(p.x, p.y) < Def.roadWidth + 3.5f || R() < gap || NearSupply(p.x, p.y, 4f)) continue;
                if (Dist(p.x, p.y, PlayerHq) < 26f || Dist(p.x, p.y, EnemyHq) < 26f) continue;
                if (R() < 0.12f && trees != null) Put(trees[Rng.Next(trees.Length)], p.x, p.y, R(0f, 360f), R(0.55f, 0.8f));
                else Put(shrubs[Rng.Next(shrubs.Length)], p.x, p.y, R(0f, 360f), R(0.6f, 1.05f));
            }
            _ = yaw;
        }

        /// <summary>A line of trees with jitter in spacing, scale and offset: windbreaks, avenues, orchard rows.</summary>
        public void TreeLine(Vector2 a, Vector2 b, string[] trees, float spacing, float jitter = 1.2f, float minScale = 0.7f, float maxScale = 1.05f)
        {
            Vector2 d = (b - a).normalized, n = new Vector2(-d.y, d.x);
            for (float t = 0f; t < (b - a).magnitude; t += spacing * R(0.8f, 1.25f))
            {
                var p = a + d * t + n * R(-jitter, jitter);
                if (DistToRoad(p.x, p.y) < Def.roadWidth + 3f) continue;
                Put(trees[Rng.Next(trees.Length)], p.x, p.y, R(0f, 360f), R(minScale, maxScale));
            }
        }

        /// <summary>Random stamps over the middle of the map, where the camera spends its time.</summary>
        public void Decals(string name, int count, float minSize, float maxSize, float extent = 130f)
        {
            for (int i = 0, tries = 0; i < count && tries < count * 40; tries++)
            {
                float x = R(-extent, extent), z = R(-extent, extent);
                if (Def.cropSeeds != null) { var cr = Crop(x, z); if (cr.cover > 0.2f && (cr.kind == 5 || cr.kind == 6)) continue; }   // stains and scorch stay out of the grass fields
                Decal(name, x, z, R(minSize, maxSize), R(0f, 360f), R(0.7f, 1.2f)); i++;
            }
        }

        /// <summary>The ring of woods round the edge of the map.</summary>
        public void Border(string[] mix, int count)
        {
            for (int i = 0; i < count; i++)
            {
                float edge = R(162f, 197f), along = R(-196f, 196f);
                var p = (i % 4) switch { 0 => new Vector2(along, edge), 1 => new Vector2(along, -edge), 2 => new Vector2(edge, along), _ => new Vector2(-edge, along) };
                Put(mix[Rng.Next(mix.Length)], p.x, p.y, R(0f, 360f), R(0.75f, 1.1f));
            }
        }

        /// <summary>Dug-in positions and stores around a headquarters. forward = +1 for the south base, -1 for the north.</summary>
        public void BaseCamp(Vector3 hq, float forward)
        {
            float face = forward > 0 ? 0f : 180f;
            foreach (var sx in new[] { -1f, 1f })
            {
                Solid("Sandbags", hq.x + sx * 17f, hq.z + forward * 27f, face - sx * forward * -14f, new Vector3(5.6f, 1f, 1.4f), 0f, false);
                if (sx > 0f)   // one supply dump per headquarters, on the rear flank
                {
                    Put("Crates", hq.x + sx * 17f, hq.z - forward * 6f, R(0f, 360f));
                    Put("Barrels", hq.x + sx * 19.5f, hq.z - forward * 4f, R(0f, 360f));
                    Put("Barrels", hq.x + sx * 19f, hq.z - forward * 8f, R(0f, 360f), 0.9f);
                }
                for (int i = 0; i < 3; i++)
                    Put("PlankFence", hq.x + sx * (14f + i * 6f), hq.z - forward * 20f, R(-3f, 3f));
            }
        }

        // ---------------------------------------------------------------------------------- lighting

        /// <summary>Soft patches of shade on a light cookie that the wind carries over the field.</summary>
        static void AddCloudShadows(Light sun, float depth)
        {
            const int n = 256;
            string path = $"{TerrainDir}/CloudCookieSoft{Mathf.RoundToInt(depth * 100)}.asset";
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (tex == null)
            {
                tex = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat };
                var px = new Color32[n * n];
                for (int j = 0; j < n; j++)
                    for (int i = 0; i < n; i++)
                    {
                        // periodic noise: sample on two circles so the texture tiles
                        float u = i * Mathf.PI * 2f / n, v = j * Mathf.PI * 2f / n;
                        float c = Mathf.PerlinNoise(Mathf.Cos(u) * 0.8f + 5f + Mathf.Sin(v) * 0.45f, Mathf.Sin(u) * 0.8f + 9f + Mathf.Cos(v) * 0.8f) * 0.85f
                                  + Mathf.PerlinNoise(Mathf.Cos(u * 2f) * 0.6f + Mathf.Sin(v) * 0.9f + 20f, Mathf.Sin(u * 2f) * 0.6f + Mathf.Cos(v) * 0.9f) * 0.15f;
                        byte b = (byte)(255f * (1f - depth * Smooth(0.30f, 0.80f, c)));
                        px[j * n + i] = new Color32(b, b, b, b);
                    }
                tex.SetPixels32(px);
                tex.Apply();
                AssetDatabase.CreateAsset(tex, path);
            }
            sun.cookie = tex;
            var data = sun.GetComponent<UniversalAdditionalLightData>();
            if (data == null) data = sun.gameObject.AddComponent<UniversalAdditionalLightData>();
            data.lightCookieSize = new Vector2(380f, 380f);
            if (sun.GetComponent<CloudDrift>() == null) sun.gameObject.AddComponent<CloudDrift>();
        }

        public static void SetupLighting(MapDef def, Camera cam)
        {
            // The sun is the scene's directional light. (FindAnyObjectByType<Light>() once returned a muzzle-flash/fire
            // point light from an FX instance, turned it into a second "sun" and its FlashLight script made the whole map blink.)
            Light sun = RenderSettings.sun;
            if (sun == null) foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional && l.GetComponent<FlashLight>() == null) { sun = l; break; }
            if (sun != null)
            {
                RenderSettings.sun = sun;
                sun.type = LightType.Directional;
                sun.transform.rotation = Quaternion.Euler(def.sunAngles);
                sun.color = def.sunColor;
                sun.intensity = def.sunIntensity;
                sun.shadows = LightShadows.Soft;
                sun.shadowStrength = def.shadowStrength;
                var ld = sun.GetComponent<UniversalAdditionalLightData>() ?? sun.gameObject.AddComponent<UniversalAdditionalLightData>();
                ld.usePipelineSettings = false;     // own bias: low depth bias (no peter-panning), normal bias against acne
                sun.shadowBias = 0.05f; sun.shadowNormalBias = 0.7f;
            }

            if (sun != null && def.clouds > 0f) AddCloudShadows(sun, def.clouds);

            var sky = new Material(Shader.Find("Skybox/Procedural"));
            sky.SetFloat("_SunSize", 0.045f); sky.SetFloat("_AtmosphereThickness", 1.15f);
            sky.SetColor("_SkyTint", new Color(0.55f, 0.62f, 0.78f)); sky.SetColor("_GroundColor", def.fogColor * 0.65f);
            sky.SetFloat("_Exposure", 1.15f);
            string skyPath = $"Assets/_Project/Materials/{def.id}Sky.mat";
            AssetDatabase.DeleteAsset(skyPath);
            AssetDatabase.CreateAsset(sky, skyPath);
            RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = def.skyAmbient;
            RenderSettings.ambientEquatorColor = def.equatorAmbient;
            RenderSettings.ambientGroundColor = def.groundAmbient;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = def.fogColor;
            RenderSettings.fogStartDistance = def.fogStart; RenderSettings.fogEndDistance = def.fogEnd;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;

            cam.clearFlags = CameraClearFlags.Skybox;
            cam.farClipPlane = 900f;
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = AntialiasingQuality.High;

            string profilePath = $"{TerrainDir}/{def.id}PostFX.asset";
            AssetDatabase.DeleteAsset(profilePath);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, profilePath);
            T Add<T>() where T : VolumeComponent
            {
                var c = profile.Add<T>();
                AssetDatabase.AddObjectToAsset(c, profile);
                return c;
            }
            Add<Tonemapping>().mode.Override(TonemappingMode.ACES);
            var bloom = Add<Bloom>(); bloom.threshold.Override(def.bloomThreshold); bloom.intensity.Override(def.bloomIntensity); bloom.scatter.Override(0.6f);
            var smh = Add<ShadowsMidtonesHighlights>();
            smh.shadows.Override(new Vector4(def.shadowTint.r, def.shadowTint.g, def.shadowTint.b, 0f));
            smh.highlights.Override(new Vector4(def.highlightTint.r, def.highlightTint.g, def.highlightTint.b, 0f));
            smh.shadowsStart.Override(0f); smh.shadowsEnd.Override(0.3f); smh.highlightsStart.Override(0.55f); smh.highlightsEnd.Override(1f);
            var grain = Add<FilmGrain>(); grain.type.Override(FilmGrainLookup.Thin1); grain.intensity.Override(def.grain); grain.response.Override(0.8f);
            var grade = Add<ColorAdjustments>();
            grade.postExposure.Override(def.exposure); grade.hueShift.Override(def.greenShift); grade.contrast.Override(def.contrast); grade.saturation.Override(def.saturation);
            var wb = Add<WhiteBalance>(); wb.temperature.Override(def.temperature);
            var vig = Add<Vignette>(); vig.intensity.Override(def.vignette); vig.smoothness.Override(0.45f);
            EditorUtility.SetDirty(profile);
            var vol = new GameObject("PostFX").AddComponent<Volume>();
            vol.isGlobal = true; vol.sharedProfile = profile;

            // better shadows for every quality level
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                if (QualitySettings.GetRenderPipelineAssetAt(i) is UniversalRenderPipelineAsset urp)
                {
                    urp.shadowDistance = 190f;
                    urp.shadowCascadeCount = 4;
                    urp.mainLightShadowmapResolution = 4096;
                    urp.supportsHDR = true;
                    urp.msaaSampleCount = 4;
                    EditorUtility.SetDirty(urp);
                }
            }
        }
    }
}
