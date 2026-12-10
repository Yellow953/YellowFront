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
    /// <summary>The Kursk battlefield: sculpted terrain with painted ground layers, props, lighting and post-processing.</summary>
    public static class KurskMap
    {
        public const float Size = 400f;
        const string TexDir = "Assets/_Project/Textures/Terrain";
        const string TerrainDir = "Assets/_Project/Terrain";
        const string PropRoot = "Assets/_Project/Models";

        public static readonly Vector3 PlayerHq = new(0f, 0f, -78f);
        public static readonly Vector3 EnemyHq = new(0f, 0f, 88f);

        public struct SectorDef { public string name; public Vector3 pos; public float radius, mp, mat; public int owner; }
        public static readonly SectorDef[] Sectors =
        {
            new() { name = "German Rail Yard", pos = new Vector3(-45f, 0f, -72f), radius = 16f, mp = 0.4f, mat = 0.3f, owner = 0 },
            new() { name = "Soviet Rail Yard", pos = new Vector3(45f, 0f, 82f), radius = 16f, mp = 0.4f, mat = 0.3f, owner = 1 },
            new() { name = "Teploye Village", pos = new Vector3(-70f, 0f, -2f), radius = 18f, mp = 0.8f, mat = 0.1f, owner = -1 },
            new() { name = "Ponyri Works", pos = new Vector3(70f, 0f, -2f), radius = 18f, mp = 0.1f, mat = 0.8f, owner = -1 },
            new() { name = "Hill 252", pos = new Vector3(0f, 0f, 5f), radius = 20f, mp = 0.4f, mat = 0.4f, owner = -1 },
        };

        static readonly Vector2[][] Roads =
        {
            new[] { new Vector2(0, -78), new Vector2(-7, -45), new Vector2(3, -5), new Vector2(-4, 40), new Vector2(0, 88) },
            new[] { new Vector2(-130, -4), new Vector2(-70, 3), new Vector2(0, -1), new Vector2(60, -5), new Vector2(130, 0) },
            new[] { new Vector2(-45, -72), new Vector2(-24, -64), new Vector2(-7, -45) },
            new[] { new Vector2(45, 82), new Vector2(24, 70), new Vector2(-4, 40) },
        };

        // (centre x, centre z, width, depth)
        static readonly Vector4[] Wheat =
        {
            new(-105, -62, 60, 50), new(112, 58, 60, 50), new(-112, 62, 50, 50), new(108, -58, 50, 46),
            new(-46, 30, 26, 24), new(48, -30, 26, 24),
        };

        static readonly Vector2[] Craters =
        {
            new(-18, -20), new(-9, -26), new(14, -18), new(22, -28), new(-30, -8), new(31, -12), new(-5, -6), new(9, 3), new(-14, 14), new(18, 18),
            new(-26, 28), new(8, 30), new(26, 38), new(-12, 44), new(-22, -36), new(36, -42), new(-40, 18), new(42, 12), new(0, -12), new(-3, 22),
        };

        // ---------------------------------------------------------------------------------- entry point

        public static Terrain Build(int groundLayer)
        {
            System.IO.Directory.CreateDirectory(TerrainDir);
            var terrain = MakeTerrain(groundLayer);
            var props = new GameObject("Props").transform;
            PlaceStructures(terrain, props);
            PlaceScenery(terrain, props);

            var surface = terrain.gameObject.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();
            new GameObject("MapGrid").AddComponent<MapGrid>();
            return terrain;
        }

        // ---------------------------------------------------------------------------------- terrain

        static float Smooth(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        static float DistToRoad(float x, float z)
        {
            float best = 1e9f;
            var p = new Vector2(x, z);
            foreach (var road in Roads)
                for (int i = 0; i + 1 < road.Length; i++)
                {
                    Vector2 a = road[i], b = road[i + 1], ab = b - a;
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                    best = Mathf.Min(best, (p - (a + ab * t)).magnitude);
                }
            return best;
        }

        const float Amplitude = 2.2f;
        const float TerrainHeight = 16f;

        /// <summary>Height above the flat play-field at (x, z). Zero around bases, sectors and roads so buildings sit level.</summary>
        public static float HeightAt(float x, float z)
        {
            float flat = 1f;
            flat = Mathf.Min(flat, Smooth(28f, 55f, Vector2.Distance(new Vector2(x, z), new Vector2(PlayerHq.x, PlayerHq.z))));
            flat = Mathf.Min(flat, Smooth(28f, 55f, Vector2.Distance(new Vector2(x, z), new Vector2(EnemyHq.x, EnemyHq.z))));
            foreach (var s in Sectors)
                flat = Mathf.Min(flat, Smooth(s.radius + 4f, s.radius + 26f, Vector2.Distance(new Vector2(x, z), new Vector2(s.pos.x, s.pos.z))));
            flat = Mathf.Min(flat, Smooth(5f, 16f, DistToRoad(x, z)));

            float n = Mathf.PerlinNoise(x * 0.011f + 40f, z * 0.011f + 7f) * 0.75f + Mathf.PerlinNoise(x * 0.035f, z * 0.035f + 90f) * 0.25f;
            float rolling = Mathf.Max(0f, n - 0.35f) * (Amplitude / 0.65f) * flat;
            float edge = Smooth(150f, 200f, Mathf.Max(Mathf.Abs(x), Mathf.Abs(z))) * 8.5f * (0.75f + 0.5f * Mathf.PerlinNoise(x * 0.03f, z * 0.03f));
            return Mathf.Min(rolling, Amplitude) + edge;
        }

        static TerrainLayer MakeLayer(string name, float tile)
        {
            string path = $"{TerrainDir}/{name}.terrainlayer";
            var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
            if (layer == null) { layer = new TerrainLayer(); AssetDatabase.CreateAsset(layer, path); }
            var n = (TextureImporter)AssetImporter.GetAtPath($"{TexDir}/{name}_n.png");
            if (n != null && n.textureType != TextureImporterType.NormalMap) { n.textureType = TextureImporterType.NormalMap; n.SaveAndReimport(); }
            layer.diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/{name}.png");
            layer.normalMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/{name}_n.png");
            layer.tileSize = new Vector2(tile, tile);
            layer.smoothness = 0.05f; layer.metallic = 0f; layer.normalScale = 0.8f;
            EditorUtility.SetDirty(layer);
            return layer;
        }

        static Terrain MakeTerrain(int groundLayer)
        {
            AssetDatabase.Refresh();
            var layers = new[]
            {
                MakeLayer("Grass", 9f), MakeLayer("DryGrass", 9f), MakeLayer("Dirt", 6f),
                MakeLayer("Wheat", 7f), MakeLayer("Scorched", 6f), MakeLayer("Mud", 5f),
            };

            const int res = 513, amap = 1024;
            var td = new TerrainData { heightmapResolution = res, size = new Vector3(Size, TerrainHeight, Size) };
            var h = new float[res, res];
            for (int j = 0; j < res; j++)
                for (int i = 0; i < res; i++)
                    h[j, i] = HeightAt(-Size / 2 + i * Size / (res - 1), -Size / 2 + j * Size / (res - 1)) / TerrainHeight;
            AssetDatabase.DeleteAsset($"{TerrainDir}/KurskTerrain.asset");
            AssetDatabase.CreateAsset(td, $"{TerrainDir}/KurskTerrain.asset"); // created first so the alpha maps are saved with it
            td.SetHeights(0, 0, h);
            td.terrainLayers = layers;
            td.alphamapResolution = amap;

            var a = new float[amap, amap, layers.Length];
            for (int j = 0; j < amap; j++)
                for (int i = 0; i < amap; i++)
                {
                    float x = -Size / 2 + (i + 0.5f) * Size / amap, z = -Size / 2 + (j + 0.5f) * Size / amap;
                    var w = new float[layers.Length];
                    float dry = Smooth(0.45f, 0.68f, Mathf.PerlinNoise(x * 0.018f + 11f, z * 0.018f + 3f)) * 0.9f
                              + 0.1f * Mathf.PerlinNoise(x * 0.2f, z * 0.2f);
                    w[0] = 1f - dry; w[1] = dry;

                    float wheat = 0f;
                    foreach (var f in Wheat)
                    {
                        float dx = Mathf.Abs(x - f.x) - f.z / 2f, dz = Mathf.Abs(z - f.y) - f.w / 2f;
                        wheat = Mathf.Max(wheat, 1f - Smooth(-1.5f, 2.5f, Mathf.Max(dx, dz)));
                    }
                    Blend(w, 3, wheat);

                    float road = DistToRoad(x, z);
                    float wob = Mathf.PerlinNoise(x * 0.3f, z * 0.3f) * 1.4f;
                    Blend(w, 2, 1f - Smooth(2.4f + wob, 4.6f + wob, road));
                    Blend(w, 5, (1f - Smooth(0.4f, 1.8f, road)) * 0.65f * Mathf.PerlinNoise(x * 0.12f, z * 0.12f));

                    float yard = Mathf.Min(Vector2.Distance(new Vector2(x, z), new Vector2(PlayerHq.x, PlayerHq.z)),
                                           Vector2.Distance(new Vector2(x, z), new Vector2(EnemyHq.x, EnemyHq.z)));
                    Blend(w, 2, (1f - Smooth(15f, 26f, yard)) * (0.55f + 0.4f * Mathf.PerlinNoise(x * 0.2f, z * 0.2f)));
                    foreach (var s in Sectors)
                        Blend(w, 2, (1f - Smooth(s.radius * 0.5f, s.radius * 0.9f, Vector2.Distance(new Vector2(x, z), new Vector2(s.pos.x, s.pos.z)))) * 0.35f);

                    float burn = 0f;
                    foreach (var c in Craters)
                        burn = Mathf.Max(burn, 1f - Smooth(2.6f, 5.6f + Mathf.PerlinNoise(x * 0.4f, z * 0.4f) * 1.5f, Vector2.Distance(new Vector2(x, z), c)));
                    Blend(w, 4, burn);

                    float sum = 0f;
                    foreach (var v in w) sum += v;
                    for (int k = 0; k < w.Length; k++) a[j, i, k] = w[k] / sum;
                }
            td.SetAlphamaps(0, 0, a);
            EditorUtility.SetDirty(td);
            AssetDatabase.SaveAssets();

            var go = Terrain.CreateTerrainGameObject(td);
            go.name = "Terrain";
            go.layer = groundLayer;
            go.transform.position = new Vector3(-Size / 2, 0f, -Size / 2);
            var terrain = go.GetComponent<Terrain>();
            terrain.drawInstanced = true;
            terrain.heightmapPixelError = 3f;
            terrain.basemapDistance = 400f;
            return terrain;
        }

        static void Blend(float[] w, int layer, float amount)
        {
            amount = Mathf.Clamp01(amount);
            for (int k = 0; k < w.Length; k++) w[k] *= 1f - amount;
            w[layer] += amount;
        }

        // ---------------------------------------------------------------------------------- props

        static GameObject Prop(string name)
        {
            foreach (var guid in AssetDatabase.FindAssets($"{name} t:Model", new[] { $"{PropRoot}/Props" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (System.IO.Path.GetFileNameWithoutExtension(path) == name) return AssetDatabase.LoadAssetAtPath<GameObject>(path);
            }
            return null;
        }

        static GameObject Put(Terrain t, string prop, Vector3 pos, float yaw, float scale, Transform parent, bool snap = true)
        {
            var model = Prop(prop);
            if (model == null) { Debug.LogWarning($"Prop '{prop}' missing: run Tools/Blender/build_props.sh"); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(model, parent);
            if (snap) pos.y = t.SampleHeight(pos) + t.transform.position.y;
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            go.transform.localScale = Vector3.one * scale;
            return go;
        }

        /// <summary>Solid, sight-blocking structure: an invisible box collider on a parent, the model as a child.</summary>
        static GameObject Solid(Terrain t, string prop, Vector3 pos, float yaw, Vector3 boxCenter, Vector3 boxSize, Transform parent)
        {
            var root = new GameObject(prop);
            root.transform.SetParent(parent);
            pos.y = t.SampleHeight(pos);
            root.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            var box = root.AddComponent<BoxCollider>();
            box.center = boxCenter; box.size = boxSize;
            var mod = root.AddComponent<NavMeshModifier>();
            mod.overrideArea = true; mod.area = 1;
            root.AddComponent<VisionBlocker>();
            var model = Prop(prop);
            if (model != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
                inst.transform.localPosition = Vector3.zero; inst.transform.localRotation = Quaternion.identity;
            }
            else Debug.LogWarning($"Prop '{prop}' missing: run Tools/Blender/build_props.sh");
            return root;
        }

        static void PlaceStructures(Terrain t, Transform parent)
        {
            var solid = new GameObject("Solid").transform; solid.SetParent(parent);
            // earth embankments (rail / road banks) splitting the map into a centre lane and flank lanes
            foreach (var sx in new[] { -1f, 1f })
            {
                Solid(t, "Embankment", new Vector3(sx * 40f, 0f, -35f), 0f, new Vector3(0f, 2f, 0f), new Vector3(6f, 4f, 28f), solid);
                Solid(t, "Embankment", new Vector3(sx * 40f, 0f, 45f), 0f, new Vector3(0f, 2f, 0f), new Vector3(6f, 4f, 28f), solid);
            }

            // ruined town around Hill 252 and the flank villages
            foreach (var sx in new[] { -1f, 1f })
            {
                Ruin(t, "RuinHouseA", new Vector3(sx * 24f, 0f, -6f), sx < 0 ? 0f : 180f, 10f, 7f, solid);
                Ruin(t, "RuinHouseA", new Vector3(sx * 24f, 0f, 16f), sx < 0 ? 180f : 0f, 10f, 7f, solid);
                Ruin(t, "RuinHouseB", new Vector3(sx * 12f, 0f, -14f), 0f, 6f, 6f, solid);
                Ruin(t, "RuinHouseB", new Vector3(sx * 12f, 0f, 24f), 180f, 6f, 6f, solid);
                Ruin(t, "RuinHouseA", new Vector3(sx * 82f, 0f, 6f), 0f, 8f, 8f, solid);
                Ruin(t, "RuinHouseA", new Vector3(sx * 60f, 0f, -12f), 0f, 8f, 8f, solid);
                Ruin(t, "RuinHouseB", new Vector3(sx * 78f, 0f, -14f), 0f, 6f, 6f, solid);
                Ruin(t, "RuinHouseB", new Vector3(sx * 62f, 0f, 10f), 0f, 6f, 6f, solid);
            }

            // intact village houses, the church and a windmill
            foreach (var p in new[] { new Vector3(-70f, 0f, -6f), new Vector3(-86f, 0f, -8f), new Vector3(-74f, 0f, 8f) })
                Solid(t, "Izba", p, p.x < -80f ? 90f : 0f, new Vector3(0f, 1.8f, 0f), new Vector3(7.4f, 3.6f, 5.6f), solid);
            Solid(t, "IzbaB", new Vector3(-52f, 0f, 2f), 90f, new Vector3(0f, 1.8f, 0f), new Vector3(6.2f, 3.6f, 5.2f), solid);
            Solid(t, "Church", new Vector3(88f, 0f, -36f), 0f, new Vector3(0f, 3f, 0.8f), new Vector3(8f, 6f, 16f), solid);
            Solid(t, "Windmill", new Vector3(-48f, 0f, 44f), 0f, new Vector3(0f, 3f, 0f), new Vector3(4f, 6f, 4f), solid);

            // forests block movement and sight
            Forest(t, new Vector3(-100f, 0f, -30f), new Vector2(18f, 18f), 1, solid);
            Forest(t, new Vector3(100f, 0f, -30f), new Vector2(18f, 18f), 2, solid);
            Forest(t, new Vector3(-100f, 0f, 40f), new Vector2(18f, 18f), 3, solid);
            Forest(t, new Vector3(100f, 0f, 40f), new Vector2(18f, 18f), 4, solid);
            Forest(t, new Vector3(-22f, 0f, -38f), new Vector2(12f, 14f), 5, solid);
            Forest(t, new Vector3(22f, 0f, -38f), new Vector2(12f, 14f), 6, solid);
            Forest(t, new Vector3(-22f, 0f, 48f), new Vector2(12f, 14f), 7, solid);
            Forest(t, new Vector3(22f, 0f, 48f), new Vector2(12f, 14f), 8, solid);
        }

        static void Ruin(Terrain t, string prop, Vector3 pos, float yaw, float w, float d, Transform parent) =>
            Solid(t, prop, pos, yaw, new Vector3(0f, 2.2f, 0f), new Vector3(w, 4.4f, d), parent);

        static readonly string[] TreeMix = { "PineA", "PineB", "PineC", "PineA", "PineB", "BirchA", "BirchB" };

        static void Forest(Terrain t, Vector3 pos, Vector2 size, int seed, Transform parent)
        {
            var root = new GameObject("Forest");
            root.transform.SetParent(parent);
            pos.y = t.SampleHeight(pos);
            root.transform.position = pos;
            var box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 4f, 0f); box.size = new Vector3(size.x, 8f, size.y);
            var mod = root.AddComponent<NavMeshModifier>(); mod.overrideArea = true; mod.area = 1;
            root.AddComponent<VisionBlocker>();

            var rng = new System.Random(seed * 7919 + 13);
            int count = Mathf.RoundToInt(size.x * size.y / 11f);
            var placed = new List<Vector2>();
            for (int i = 0, tries = 0; i < count && tries < count * 8; tries++)
            {
                var q = new Vector2(((float)rng.NextDouble() - 0.5f) * (size.x - 1f), ((float)rng.NextDouble() - 0.5f) * (size.y - 1f));
                bool ok = true;
                foreach (var o in placed) if ((o - q).sqrMagnitude < 5.2f) { ok = false; break; }
                if (!ok) continue;
                placed.Add(q); i++;
                var wp = pos + new Vector3(q.x, 0f, q.y);
                Put(t, TreeMix[rng.Next(TreeMix.Length)], wp, (float)rng.NextDouble() * 360f, 0.62f + (float)rng.NextDouble() * 0.3f, root.transform);
            }
        }

        static void PlaceScenery(Terrain t, Transform parent)
        {
            var deco = new GameObject("Scenery").transform; deco.SetParent(parent);
            var rng = new System.Random(2026);
            float R() => (float)rng.NextDouble();

            // tank traps and wire across both approaches to Hill 252
            foreach (var z in new[] { -22f, 30f })
                for (int i = -3; i <= 3; i++)
                    Put(t, "Hedgehog", new Vector3(i * 4.4f + R() * 0.6f, 0f, z + R() * 1.5f), R() * 360f, 1f, deco);
            foreach (var z in new[] { -27f, 35f })
                for (int i = 0; i < 4; i++)
                    Put(t, "WireFence", new Vector3(-24f + i * 6.2f, 0f, z), 0f, 1f, deco);

            // telegraph poles along the main road
            for (float z = -70f; z <= 80f; z += 22f) Put(t, "Pole", new Vector3(7f - Mathf.Sin(z * 0.05f) * 3f, 0f, z), 0f, 1f, deco);

            // haystacks at the wheat fields, boulders on the open ground
            foreach (var f in Wheat)
                for (int i = 0; i < 2; i++)
                    Put(t, "Haystack", new Vector3(f.x + (R() - 0.5f) * (f.z + 6f), 0f, f.y + (R() > 0.5f ? 1f : -1f) * (f.w / 2f + 4f)), R() * 360f, 0.9f + R() * 0.4f, deco);
            for (int i = 0; i < 46; i++)
            {
                var p = new Vector3((R() - 0.5f) * 340f, 0f, (R() - 0.5f) * 340f);
                if (HeightAt(p.x, p.z) < 0.4f && Vector3.Distance(p, PlayerHq) < 60f || Vector3.Distance(p, EnemyHq) < 60f) continue;
                Put(t, R() < 0.3f ? "BoulderBig" : "Boulder", p, R() * 360f, 0.8f + R() * 0.6f, deco);
            }

            // tree line around the whole map edge and scattered copses
            for (int i = 0; i < 700; i++)
            {
                float edge = 168f + R() * 30f, along = (R() - 0.5f) * 392f;
                var p = (i % 4) switch { 0 => new Vector3(along, 0f, edge), 1 => new Vector3(along, 0f, -edge), 2 => new Vector3(edge, 0f, along), _ => new Vector3(-edge, 0f, along) };
                Put(t, TreeMix[rng.Next(TreeMix.Length)], p, R() * 360f, 0.6f + R() * 0.35f, deco);
            }
            for (int c = 0; c < 14; c++)
            {
                var centre = new Vector3((R() - 0.5f) * 280f, 0f, (R() - 0.5f) * 250f);
                if (Mathf.Abs(centre.x) < 50f && Mathf.Abs(centre.z) < 60f) continue;
                if (Vector3.Distance(centre, PlayerHq) < 55f || Vector3.Distance(centre, EnemyHq) < 55f) continue;
                if (DistToRoad(centre.x, centre.z) < 12f) continue;
                for (int k = 0; k < 7; k++)
                    Put(t, TreeMix[rng.Next(TreeMix.Length)], centre + new Vector3((R() - 0.5f) * 14f, 0f, (R() - 0.5f) * 14f), R() * 360f, 0.8f + R() * 0.4f, deco);
            }
        }

        // ---------------------------------------------------------------------------------- lighting

        public static void SetupLighting(Camera cam)
        {
            var sun = Object.FindFirstObjectByType<Light>();
            if (sun != null)
            {
                sun.type = LightType.Directional;
                sun.transform.rotation = Quaternion.Euler(46f, 38f, 0f);
                sun.color = new Color(1f, 0.92f, 0.78f);
                sun.intensity = 1.9f;
                sun.shadows = LightShadows.Soft;
                sun.shadowStrength = 0.9f;
                sun.shadowBias = 0.4f; sun.shadowNormalBias = 0.6f;
            }

            var sky = new Material(Shader.Find("Skybox/Procedural"));
            sky.SetFloat("_SunSize", 0.045f); sky.SetFloat("_AtmosphereThickness", 1.15f);
            sky.SetColor("_SkyTint", new Color(0.55f, 0.62f, 0.78f)); sky.SetColor("_GroundColor", new Color(0.42f, 0.42f, 0.38f));
            sky.SetFloat("_Exposure", 1.15f);
            AssetDatabase.DeleteAsset("Assets/_Project/Materials/KurskSky.mat");
            AssetDatabase.CreateAsset(sky, "Assets/_Project/Materials/KurskSky.mat");
            RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.50f, 0.60f, 0.78f);
            RenderSettings.ambientEquatorColor = new Color(0.42f, 0.43f, 0.38f);
            RenderSettings.ambientGroundColor = new Color(0.20f, 0.18f, 0.13f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.66f, 0.71f, 0.76f);
            RenderSettings.fogStartDistance = 90f; RenderSettings.fogEndDistance = 360f;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;

            cam.clearFlags = CameraClearFlags.Skybox;
            cam.farClipPlane = 600f;
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = AntialiasingQuality.High;

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var tone = profile.Add<Tonemapping>(); tone.mode.Override(TonemappingMode.ACES);
            var bloom = profile.Add<Bloom>(); bloom.threshold.Override(1.0f); bloom.intensity.Override(0.25f); bloom.scatter.Override(0.6f);
            var grade = profile.Add<ColorAdjustments>();
            grade.postExposure.Override(0.1f); grade.contrast.Override(14f); grade.saturation.Override(6f);
            var vig = profile.Add<Vignette>(); vig.intensity.Override(0.26f); vig.smoothness.Override(0.45f);
            AssetDatabase.DeleteAsset($"{TerrainDir}/KurskPostFX.asset");
            AssetDatabase.CreateAsset(profile, $"{TerrainDir}/KurskPostFX.asset");
            var vol = new GameObject("PostFX").AddComponent<Volume>();
            vol.isGlobal = true; vol.sharedProfile = profile;

            // better shadows for every quality level
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                if (QualitySettings.GetRenderPipelineAssetAt(i) is UniversalRenderPipelineAsset urp)
                {
                    urp.shadowDistance = 140f;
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
