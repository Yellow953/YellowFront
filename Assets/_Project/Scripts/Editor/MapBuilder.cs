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
        const float TerrainHeight = 16f;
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

        public float R() => (float)Rng.NextDouble();
        public float R(float a, float b) => a + (b - a) * (float)Rng.NextDouble();

        public static MapBuilder Build(MapDef def, int groundLayer)
        {
            System.IO.Directory.CreateDirectory(TerrainDir);
            var map = new MapBuilder(def);
            map.MakeTerrain(groundLayer);
            var props = new GameObject("Props").transform;
            map.Solids = new GameObject("Solid").transform; map.Solids.SetParent(props);
            map.Deco = new GameObject("Scenery").transform; map.Deco.SetParent(props);
            def.populate(map);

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

        static float Dist(float x, float z, Vector3 p) => Vector2.Distance(new Vector2(x, z), new Vector2(p.x, p.z));

        /// <summary>Height above the flat play-field at (x, z). Zero around bases, sectors and roads so buildings sit level.</summary>
        public float HeightAt(float x, float z)
        {
            float flat = 1f;
            flat = Mathf.Min(flat, Smooth(28f, 55f, Dist(x, z, PlayerHq)));
            flat = Mathf.Min(flat, Smooth(28f, 55f, Dist(x, z, EnemyHq)));
            foreach (var s in Def.sectors)
                flat = Mathf.Min(flat, Smooth(s.radius + 4f, s.radius + 26f, Dist(x, z, s.pos)));
            flat = Mathf.Min(flat, Smooth(5f, 16f, DistToRoad(x, z)));

            float n = Mathf.PerlinNoise(x * 0.011f + 40f, z * 0.011f + 7f) * 0.75f + Mathf.PerlinNoise(x * 0.035f, z * 0.035f + 90f) * 0.25f;
            float rolling = Mathf.Max(0f, n - 0.35f) * (Def.amplitude / 0.65f) * flat;
            float edge = Smooth(150f, 200f, Mathf.Max(Mathf.Abs(x), Mathf.Abs(z))) * 8.5f * (0.75f + 0.5f * Mathf.PerlinNoise(x * 0.03f, z * 0.03f));
            return Mathf.Min(rolling, Def.amplitude) + edge;
        }

        TerrainLayer MakeLayer(string name, float tile)
        {
            string path = $"{TerrainDir}/{name}.terrainlayer";
            var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
            if (layer == null) { layer = new TerrainLayer(); AssetDatabase.CreateAsset(layer, path); }
            var n = (TextureImporter)AssetImporter.GetAtPath($"{TexDir}/{name}_n.png");
            if (n != null && n.textureType != TextureImporterType.NormalMap) { n.textureType = TextureImporterType.NormalMap; n.SaveAndReimport(); }
            layer.diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/{name}.png");
            layer.normalMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/{name}_n.png");
            if (layer.diffuseTexture == null) Debug.LogWarning($"Terrain texture '{name}' missing: run Tools/Terrain/gen_textures.py");
            layer.tileSize = new Vector2(tile, tile);
            layer.smoothness = 0.03f; layer.metallic = 0f; layer.normalScale = 0.9f;
            EditorUtility.SetDirty(layer);
            return layer;
        }

        void MakeTerrain(int groundLayer)
        {
            AssetDatabase.Refresh();
            var layers = new TerrainLayer[Def.layers.Length];
            for (int k = 0; k < layers.Length; k++) layers[k] = MakeLayer(Def.layers[k], Def.tiles[k]);

            const int res = 513, amap = 1024;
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
                    Blend(w, 2, 1f - Smooth(Def.roadWidth + wob - 0.4f, Def.roadWidth + wob + 2.2f, road));
                    if (Def.tyreRuts && road < Def.roadWidth + 1f)
                        Blend(w, 5, (1f - Smooth(0.25f, 0.7f, Mathf.Abs(road - 1.25f))) * (0.45f + 0.4f * Mathf.PerlinNoise(x * 0.09f, z * 0.09f)));

                    float yard = Mathf.Min(Dist(x, z, PlayerHq), Dist(x, z, EnemyHq));
                    Blend(w, 2, (1f - Smooth(16f, 30f, yard + 8f * (Mathf.PerlinNoise(x * 0.12f, z * 0.12f) - 0.5f))) * (0.65f + 0.35f * Mathf.PerlinNoise(x * 0.2f, z * 0.2f)));
                    Blend(w, 5, (1f - Smooth(14f, 24f, yard)) * Smooth(0.55f, 0.75f, Mathf.PerlinNoise(x * 0.14f + 3f, z * 0.14f)) * 0.7f);
                    foreach (var s in Def.sectors)
                        Blend(w, 2, (1f - Smooth(s.radius * 0.5f, s.radius * 1.1f, Dist(x, z, s.pos))) * 0.4f);

                    float burn = 0f;
                    foreach (var c in Def.craters)
                        burn = Mathf.Max(burn, 0.75f * (1f - Smooth(0.8f, 4f + Mathf.PerlinNoise(x * 0.7f, z * 0.7f) * 2.4f, Vector2.Distance(new Vector2(x, z), c))));
                    Blend(w, 4, burn);

                    float sum = 0f;
                    foreach (var v in w) sum += v;
                    for (int k = 0; k < w.Length; k++) a[j, i, k] = w[k] / sum;
                }
            td.SetAlphamaps(0, 0, a);
            if (Def.grass) AddGrass(td, a);
            EditorUtility.SetDirty(td);
            AssetDatabase.SaveAssets();

            var go = Terrain.CreateTerrainGameObject(td);
            go.name = "Terrain";
            go.layer = groundLayer;
            go.transform.position = new Vector3(-Size / 2, 0f, -Size / 2);
            Terrain = go.GetComponent<Terrain>();
            Terrain.drawInstanced = true;
            Terrain.heightmapPixelError = 3f;
            Terrain.basemapDistance = 400f;
            Terrain.detailObjectDistance = 140f;
            Terrain.detailObjectDensity = 1f;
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
                    minWidth = 0.55f, maxWidth = 1.05f, minHeight = 0.3f, maxHeight = 0.65f, noiseSpread = 0.4f,
                    healthyColor = Def.grassHealthy, dryColor = Def.grassDry,
                },
            };
            var map = new int[res, res];
            int amap = a.GetLength(0);
            for (int j = 0; j < res; j++)
                for (int i = 0; i < res; i++)
                {
                    int u = i * amap / res, v = j * amap / res;
                    float grassy = a[v, u, 0] + a[v, u, 1];
                    float x = -Size / 2 + i * Size / res, z = -Size / 2 + j * Size / res;
                    float clump = Smooth(0.4f, 0.7f, Mathf.PerlinNoise(x * 0.09f + 5f, z * 0.09f + 9f));
                    if (grassy > 0.75f && R() < 0.12f + 0.7f * clump) map[j, i] = 1;
                }
            td.SetDetailLayer(0, 0, 0, map);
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
            foreach (var folder in new[] { "Props", "Units" })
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
        public GameObject Put(string prop, float x, float z, float yaw, float scale = 1f, Transform parent = null)
        {
            var model = Model(prop);
            if (model == null) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(model, parent != null ? parent : Deco);
            go.transform.SetPositionAndRotation(Ground(new Vector3(x, 0f, z)), Quaternion.Euler(0f, yaw, 0f));
            go.transform.localScale = Vector3.one * scale;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
            return go;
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
            if (prop is "Sandbags" or "Barricade" or "Embankment") root.AddComponent<Cover>();
            return root;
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

        public void Forest(float x, float z, float width, float depth, string[] mix, string undergrowth = "BushA")
        {
            var root = Blocker("Forest", x, z, 0f, new Vector3(width, 8f, depth), 0f, true).transform;
            int count = Mathf.RoundToInt(width * depth / 17f);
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
                for (int i = 0; i < width + depth; i++)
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
            for (int i = 0; i < 2; i++) Put("Debris", x + R(-4f, 4f), z + R(-4f, 4f), R(0f, 360f), R(0.35f, 0.6f));
        }

        static Material Burnt(Material source)
        {
            if (source == null) return null;
            string path = $"Assets/_Project/Materials/Burnt_{source.name}_{(source.mainTexture != null ? source.mainTexture.name : "flat")}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            m = new Material(source);
            m.SetColor("_BaseColor", new Color(0.2f, 0.17f, 0.15f));
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        public void Fire(float x, float z, float height = 0.4f)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Resources/Fx/Fire.prefab");
            if (prefab == null) return;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, Deco);
            go.transform.position = Ground(new Vector3(x, 0f, z)) + Vector3.up * height;
        }

        /// <summary>True where small decoration would not be in the way: off the roads and out of the base yards.</summary>
        public bool Open(float x, float z, float roadGap = 4.5f) =>
            DistToRoad(x, z) > roadGap && Dist(x, z, PlayerHq) > 24f && Dist(x, z, EnemyHq) > 24f;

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
                Solid("Sandbags", hq.x + sx * 28f, hq.z + forward * 13f, face + sx * forward * 55f, new Vector3(5.6f, 1f, 1.4f), 0f, false);
                Put("Crates", hq.x + sx * 15.5f, hq.z + forward * 6f, R(0f, 360f));
                Put("Barrels", hq.x + sx * 16.5f, hq.z - forward * 2f, R(0f, 360f));
                Put("LogPile", hq.x + sx * 17f, hq.z - forward * 11f, 90f + R(-15f, 15f));
                Put("Crates", hq.x + sx * 19f, hq.z + forward * 27f - forward * 3f, R(0f, 360f), 0.8f);
                for (int i = 0; i < 5; i++)
                    Put("PlankFence", hq.x + sx * (14f + i * 6f), hq.z - forward * 20f, R(-3f, 3f));
            }
        }

        // ---------------------------------------------------------------------------------- lighting

        public static void SetupLighting(MapDef def, Camera cam)
        {
            var sun = Object.FindAnyObjectByType<Light>();
            if (sun != null)
            {
                sun.type = LightType.Directional;
                sun.transform.rotation = Quaternion.Euler(def.sunAngles);
                sun.color = def.sunColor;
                sun.intensity = def.sunIntensity;
                sun.shadows = LightShadows.Soft;
                sun.shadowStrength = def.shadowStrength;
                sun.shadowBias = 0.4f; sun.shadowNormalBias = 0.6f;
            }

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
            cam.farClipPlane = 600f;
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
            var bloom = Add<Bloom>(); bloom.threshold.Override(1.0f); bloom.intensity.Override(0.45f); bloom.scatter.Override(0.65f);
            var grade = Add<ColorAdjustments>();
            grade.postExposure.Override(def.exposure); grade.contrast.Override(def.contrast); grade.saturation.Override(def.saturation);
            var wb = Add<WhiteBalance>(); wb.temperature.Override(def.temperature);
            var vig = Add<Vignette>(); vig.intensity.Override(0.22f); vig.smoothness.Override(0.45f);
            EditorUtility.SetDirty(profile);
            var vol = new GameObject("PostFX").AddComponent<Volume>();
            vol.isGlobal = true; vol.sharedProfile = profile;

            // better shadows for every quality level
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                if (QualitySettings.GetRenderPipelineAssetAt(i) is UniversalRenderPipelineAsset urp)
                {
                    urp.shadowDistance = 150f;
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
