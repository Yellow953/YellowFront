using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using YellowFront.AI;
using YellowFront.Buildings;
using YellowFront.Core;
using YellowFront.Economy;
using YellowFront.UI;
using YellowFront.Units;

namespace YellowFront.EditorTools
{
    /// <summary>
    /// Generates placeholder unit data + prefabs and the prototype skirmish scene.
    /// Placeholder art only: replace the prefab visuals with Blender models later; UnitData stays.
    /// </summary>
    public static class SkirmishSceneBuilder
    {
        const string ScenePath = "Assets/_Project/Scenes/Skirmish.unity";
        const string MenuScenePath = "Assets/_Project/Scenes/MainMenu.unity";
        const string MatDir = "Assets/_Project/Materials";
        const string DataDir = "Assets/_Project/Data/Units";
        const string PrefabDir = "Assets/_Project/Prefabs/Units";
        const string BuildingDataDir = "Assets/_Project/Data/Buildings";
        const string BuildingPrefabDir = "Assets/_Project/Prefabs/Buildings";
        const string ModelRoot = "Assets/_Project/Models";

        enum Body { Infantry, Tank, Truck }

        [MenuItem("YellowFront/Build Skirmish Test Scene")]
        public static void Build()
        {
            System.IO.Directory.CreateDirectory(MatDir);
            System.IO.Directory.CreateDirectory(DataDir);
            System.IO.Directory.CreateDirectory(PrefabDir);

            BuildMenuScene();
            int groundLayer = EnsureLayer("Ground");
            var matTeam0 = GetMat("TeamUSSR", new Color(0.6f, 0.15f, 0.12f));
            var matTeam1 = GetMat("TeamGermany", new Color(0.3f, 0.32f, 0.34f));
            var unlitTeam0 = GetMat("TeamUSSR_Unlit", new Color(0.85f, 0.2f, 0.15f), unlit: true);
            var unlitTeam1 = GetMat("TeamGermany_Unlit", new Color(0.55f, 0.6f, 0.68f), unlit: true);
            var unlitNeutral = GetMat("Neutral_Unlit", new Color(0.8f, 0.8f, 0.8f), unlit: true);

            // Unit types (placeholder numbers, tuned in the data assets)
            var rifleman = MakeUnit("SovietRifleman", "Rifleman", Faction.USSR, Body.Infantry,
                hp: 60, armor: ArmorType.Infantry, radius: 0.5f, dtype: DamageType.SmallArms, dmg: 6, interval: 1.0f, range: 18, speed: 5, sight: 28, cost: new Cost(30, 0), buildTime: 4f, ammo: 40, ammoCost: 6);
            var t34 = MakeUnit("SovietT34", "T-34", Faction.USSR, Body.Tank,
                hp: 400, armor: ArmorType.HeavyArmor, radius: 1.7f, dtype: DamageType.AntiTank, dmg: 45, interval: 3.0f, range: 30, speed: 7, sight: 38, cost: new Cost(60, 120), buildTime: 12f, ammo: 14, ammoCost: 20, fuel: 800, fuelCost: 20);
            var grenadier = MakeUnit("GermanGrenadier", "Grenadier", Faction.Germany, Body.Infantry,
                hp: 65, armor: ArmorType.Infantry, radius: 0.5f, dtype: DamageType.SmallArms, dmg: 7, interval: 1.1f, range: 18, speed: 5, sight: 28, cost: new Cost(30, 0), buildTime: 4f, ammo: 40, ammoCost: 6);
            var panzer = MakeUnit("GermanPanzerIV", "Panzer IV", Faction.Germany, Body.Tank,
                hp: 450, armor: ArmorType.HeavyArmor, radius: 1.7f, dtype: DamageType.AntiTank, dmg: 50, interval: 3.2f, range: 32, speed: 6.5f, sight: 38, cost: new Cost(60, 130), buildTime: 12.5f, ammo: 14, ammoCost: 20, fuel: 750, fuelCost: 20);

            var sovTruck = MakeUnit("SovietTruck", "Supply Truck", Faction.USSR, Body.Truck,
                hp: 120, armor: ArmorType.LightArmor, radius: 1.2f, dtype: DamageType.SmallArms, dmg: 0, interval: 1f, range: 0, speed: 8, sight: 25,
                cost: new Cost(20, 40), buildTime: 8f, fuel: 1000, fuelCost: 25, supplyRange: 16, supplyRate: 4);
            var gerTruck = MakeUnit("GermanTruck", "Supply Truck", Faction.Germany, Body.Truck,
                hp: 120, armor: ArmorType.LightArmor, radius: 1.2f, dtype: DamageType.SmallArms, dmg: 0, interval: 1f, range: 0, speed: 8, sight: 25,
                cost: new Cost(20, 40), buildTime: 8f, fuel: 1000, fuelCost: 25, supplyRange: 16, supplyRate: 4);

            // Buildings
            var sovHQ = MakeBuilding("SovietHQ", "Headquarters", Faction.USSR, new Vector2(14, 14), 2000, new Cost(0, 0), true, rifleman);
            var sovBarracks = MakeBuilding("SovietBarracks", "Barracks", Faction.USSR, new Vector2(10, 10), 800, new Cost(50, 100), false, rifleman);
            var sovMotor = MakeBuilding("SovietMotorPool", "Motor Pool", Faction.USSR, new Vector2(12, 14), 1000, new Cost(0, 200), false, t34, sovTruck);
            var gerHQ = MakeBuilding("GermanHQ", "Headquarters", Faction.Germany, new Vector2(14, 14), 2000, new Cost(0, 0), true, grenadier);
            var gerBarracks = MakeBuilding("GermanBarracks", "Barracks", Faction.Germany, new Vector2(10, 10), 800, new Cost(50, 100), false, grenadier);
            var gerMotor = MakeBuilding("GermanMotorPool", "Motor Pool", Faction.Germany, new Vector2(12, 14), 1000, new Cost(0, 200), false, panzer, gerTruck);

            var sovDepot = MakeBuilding("SovietDepot", "Supply Depot", Faction.USSR, new Vector2(8, 8), 500, new Cost(0, 60), false);
            var gerDepot = MakeBuilding("GermanDepot", "Supply Depot", Faction.Germany, new Vector2(8, 8), 500, new Cost(0, 60), false);
            sovHQ.buildTime = 0f; gerHQ.buildTime = 0f;
            sovBarracks.buildTime = 20f; gerBarracks.buildTime = 20f;
            sovMotor.buildTime = 30f; gerMotor.buildTime = 30f;
            sovDepot.buildTime = 12f; gerDepot.buildTime = 12f;
            foreach (var bd in new[] { sovHQ, sovBarracks, sovMotor, sovDepot, gerHQ, gerBarracks, gerMotor, gerDepot }) EditorUtility.SetDirty(bd);
            foreach (var hqData in new[] { sovHQ, gerHQ }) { hqData.supplyRange = 32f; hqData.supplyRate = 10f; EditorUtility.SetDirty(hqData); }
            foreach (var depot in new[] { sovDepot, gerDepot }) { depot.supplyRange = 30f; depot.supplyRate = 6f; depot.allowNearOwnedSector = true; EditorUtility.SetDirty(depot); }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // Ground
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.layer = groundLayer;
            ground.transform.localScale = new Vector3(40f, 1f, 40f); // 400 x 400
            ground.GetComponent<MeshRenderer>().sharedMaterial = GetMat("Ground", new Color(0.33f, 0.4f, 0.24f));
            MakeTerrain();
            var surface = ground.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();
            new GameObject("MapGrid").AddComponent<MapGrid>();

            // Camera rig
            var mainCam = Camera.main;
            var rig = new GameObject("CameraRig");
            mainCam.transform.SetParent(rig.transform, false);
            mainCam.transform.localPosition = new Vector3(0f, 40f, -28f);
            mainCam.transform.localRotation = Quaternion.Euler(55f, 0f, 0f);
            rig.AddComponent<RTSCamera>();
            rig.transform.position = new Vector3(0f, 0f, -72f);

            // Match setup: context, economy, placement
            var ctxGo = new GameObject("GameContext");
            var ctx = ctxGo.AddComponent<GameContext>();
            var cso = new SerializedObject(ctx);
            SetObjArray(cso.FindProperty("teamMaterials"), matTeam0, matTeam1);
            SetObjArray(cso.FindProperty("teamUnlit"), unlitTeam0, unlitTeam1);
            cso.FindProperty("neutralUnlit").objectReferenceValue = unlitNeutral;
            cso.FindProperty("ghostValid").objectReferenceValue = GetMat("GhostValid", new Color(0.3f, 1f, 0.3f, 0.35f), unlit: true, transparent: true);
            cso.FindProperty("ghostInvalid").objectReferenceValue = GetMat("GhostInvalid", new Color(1f, 0.25f, 0.2f, 0.35f), unlit: true, transparent: true);
            cso.ApplyModifiedPropertiesWithoutUndo();

            new GameObject("EconomyManager").AddComponent<EconomyManager>();
            new GameObject("SupplyManager").AddComponent<SupplyManager>();

            var placer = new GameObject("BuildPlacer").AddComponent<BuildPlacer>();
            var pso = new SerializedObject(placer);
            pso.FindProperty("cam").objectReferenceValue = mainCam;
            pso.FindProperty("groundMask").intValue = 1 << groundLayer;
            pso.ApplyModifiedPropertiesWithoutUndo();

            // Selection
            var sel = new GameObject("SelectionManager").AddComponent<SelectionManager>();
            var so = new SerializedObject(sel);
            so.FindProperty("cam").objectReferenceValue = mainCam;
            so.FindProperty("groundMask").intValue = 1 << groundLayer;
            so.ApplyModifiedPropertiesWithoutUndo();

            // HUD
            var hud = new GameObject("Hud").AddComponent<Hud>();
            var hso = new SerializedObject(hud);
            SetObjArray(hso.FindProperty("buildMenu"), sovHQ, sovBarracks, sovMotor, sovDepot, gerHQ, gerBarracks, gerMotor, gerDepot);
            hso.FindProperty("selection").objectReferenceValue = sel;
            hso.ApplyModifiedPropertiesWithoutUndo();

            // AI opponent (team 1 = Germany)
            var ai = new GameObject("AIPlayer").AddComponent<AIPlayer>();
            var aso = new SerializedObject(ai);
            aso.FindProperty("barracks").objectReferenceValue = gerBarracks;
            aso.FindProperty("motorPool").objectReferenceValue = gerMotor;
            aso.FindProperty("supplyDepot").objectReferenceValue = gerDepot;
            aso.ApplyModifiedPropertiesWithoutUndo();

            // Fog of war
            var fog = new GameObject("FogOfWar").AddComponent<FogOfWar>();
            var fso = new SerializedObject(fog);
            fso.FindProperty("fogMaterial").objectReferenceValue = GetMat("Fog", Color.white, unlit: true, transparent: true);
            fso.ApplyModifiedPropertiesWithoutUndo();

            // Match flow: win/lose, pause, overlays
            var match = new GameObject("Match");
            match.AddComponent<MatchManager>();
            match.AddComponent<MatchUI>();

            // HQs
            var hqParent = new GameObject("Buildings").transform;
            SpawnBuilding(sovHQ, 0, matTeam0, new Vector3(0f, 0f, -78f), hqParent);
            SpawnBuilding(gerHQ, 1, matTeam1, new Vector3(0f, 0f, 88f), hqParent);

            // Sectors
            var secParent = new GameObject("Sectors").transform;
            MakeSector("Soviet Rail Yard", new Vector3(-45f, 0f, -72f), 16f, 0.4f, 0.3f, 0, secParent, unlitNeutral);
            MakeSector("German Rail Yard", new Vector3(45f, 0f, 82f), 16f, 0.4f, 0.3f, 1, secParent, unlitNeutral);
            MakeSector("West Village", new Vector3(-70f, 0f, -2f), 18f, 0.8f, 0.1f, -1, secParent, unlitNeutral);
            MakeSector("East Factory", new Vector3(70f, 0f, -2f), 18f, 0.1f, 0.8f, -1, secParent, unlitNeutral);
            MakeSector("Crossroads", new Vector3(0f, 0f, 5f), 20f, 0.4f, 0.4f, -1, secParent, unlitNeutral);

            // Starting squads
            SpawnSquad("USSR", 0, matTeam0, new Vector3(0f, 0f, -52f), 1f, rifleman, 8, t34, 2);
            SpawnSquad("Germany", 1, matTeam1, new Vector3(0f, 0f, 62f), -1f, grenadier, 8, panzer, 2);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MenuScenePath, true),
                new EditorBuildSettingsScene(ScenePath, true),
            };
            AssetDatabase.SaveAssets();
            Debug.Log($"Skirmish test scene built: {ScenePath}");
        }


        static void BuildMenuScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.09f, 0.1f, 0.08f);
            camGo.AddComponent<AudioListener>();
            new GameObject("MainMenu").AddComponent<MainMenu>();
            EditorSceneManager.SaveScene(scene, MenuScenePath);
        }


        // ---------- terrain: rock ridges, ruins and forests (hand-placed, symmetric) ----------

        static void MakeTerrain()
        {
            var parent = new GameObject("Terrain").transform;
            var rock = GetMat("Rock", new Color(0.38f, 0.36f, 0.33f));
            var ruin = GetMat("Ruin", new Color(0.5f, 0.47f, 0.42f));
            var ruinTop = GetMat("RuinBroken", new Color(0.32f, 0.3f, 0.28f));
            var trunk = GetMat("Trunk", new Color(0.3f, 0.2f, 0.1f));
            var crown = GetMat("Crown", new Color(0.14f, 0.3f, 0.12f));

            // Rock ridges split the map into a centre lane and two flank lanes
            foreach (var sx in new[] { -1f, 1f })
            {
                MakeBlock("Ridge", new Vector3(sx * 40f, 0f, -35f), new Vector3(6f, 4f, 28f), rock, null, parent);
                MakeBlock("Ridge", new Vector3(sx * 40f, 0f, 45f), new Vector3(6f, 4f, 28f), rock, null, parent);
            }

            // Ruined town around the Crossroads: cover for whoever fights over it
            foreach (var sx in new[] { -1f, 1f })
            {
                MakeBlock("Ruin", new Vector3(sx * 24f, 0f, -6f), new Vector3(10f, 4.5f, 7f), ruin, ruinTop, parent);
                MakeBlock("Ruin", new Vector3(sx * 24f, 0f, 16f), new Vector3(10f, 4.5f, 7f), ruin, ruinTop, parent);
                MakeBlock("Ruin", new Vector3(sx * 12f, 0f, -14f), new Vector3(6f, 4f, 6f), ruin, ruinTop, parent);
                MakeBlock("Ruin", new Vector3(sx * 12f, 0f, 24f), new Vector3(6f, 4f, 6f), ruin, ruinTop, parent);

                // Flank villages / factory yards
                MakeBlock("Ruin", new Vector3(sx * 82f, 0f, 6f), new Vector3(8f, 4.5f, 8f), ruin, ruinTop, parent);
                MakeBlock("Ruin", new Vector3(sx * 60f, 0f, -12f), new Vector3(8f, 4.5f, 8f), ruin, ruinTop, parent);
                MakeBlock("Ruin", new Vector3(sx * 78f, 0f, -14f), new Vector3(6f, 4f, 6f), ruin, ruinTop, parent);
                MakeBlock("Ruin", new Vector3(sx * 62f, 0f, 10f), new Vector3(6f, 4f, 6f), ruin, ruinTop, parent);

                // Dense forests: block movement and sight
                MakeForest(new Vector3(sx * 100f, 0f, -30f), new Vector2(18f, 18f), trunk, crown, parent, 1 + (int)sx);
                MakeForest(new Vector3(sx * 100f, 0f, 40f), new Vector2(18f, 18f), trunk, crown, parent, 5 + (int)sx);
                MakeForest(new Vector3(sx * 22f, 0f, -38f), new Vector2(12f, 14f), trunk, crown, parent, 9 + (int)sx);
                MakeForest(new Vector3(sx * 22f, 0f, 48f), new Vector2(12f, 14f), trunk, crown, parent, 13 + (int)sx);
            }
        }

        static void MakeBlock(string name, Vector3 pos, Vector3 size, Material mat, Material topMat, Transform parent)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent);
            go.transform.position = pos + Vector3.up * size.y * 0.5f;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            MakeObstacle(go);

            if (topMat != null) // broken-wall look: a darker chunk poking out of the top
            {
                var top = GameObject.CreatePrimitive(PrimitiveType.Cube);
                top.name = "Broken";
                Object.DestroyImmediate(top.GetComponent<Collider>());
                top.transform.SetParent(go.transform, false);
                top.transform.localPosition = new Vector3(0.18f, 0.62f, 0.12f);
                top.transform.localScale = new Vector3(0.5f, 0.5f, 0.55f);
                top.GetComponent<MeshRenderer>().sharedMaterial = topMat;
            }
        }

        static void MakeForest(Vector3 pos, Vector2 size, Material trunk, Material crown, Transform parent, int seed)
        {
            var root = new GameObject("Forest");
            root.transform.SetParent(parent);
            root.transform.position = pos;
            var box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 3f, 0f);
            box.size = new Vector3(size.x, 6f, size.y);
            MakeObstacle(root);

            var rng = new System.Random(seed * 7919 + 13);
            int count = Mathf.RoundToInt(size.x * size.y / 14f);
            for (int i = 0; i < count; i++)
            {
                float x = ((float)rng.NextDouble() - 0.5f) * (size.x - 2f);
                float z = ((float)rng.NextDouble() - 0.5f) * (size.y - 2f);
                float h = 4.5f + (float)rng.NextDouble() * 2.5f;

                var tr = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                tr.name = "Trunk";
                Object.DestroyImmediate(tr.GetComponent<Collider>());
                tr.transform.SetParent(root.transform, false);
                tr.transform.localPosition = new Vector3(x, h * 0.25f, z);
                tr.transform.localScale = new Vector3(0.5f, h * 0.25f, 0.5f);
                tr.GetComponent<MeshRenderer>().sharedMaterial = trunk;

                var cr = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                cr.name = "Crown";
                Object.DestroyImmediate(cr.GetComponent<Collider>());
                cr.transform.SetParent(root.transform, false);
                cr.transform.localPosition = new Vector3(x, h * 0.65f, z);
                cr.transform.localScale = new Vector3(3.2f, h * 0.6f, 3.2f);
                cr.GetComponent<MeshRenderer>().sharedMaterial = crown;
            }
        }

        /// <summary>Makes an object solid terrain: not walkable (NavMesh) and blocks line of sight (MapGrid).</summary>
        static void MakeObstacle(GameObject go)
        {
            var mod = go.AddComponent<NavMeshModifier>();
            mod.overrideArea = true;
            mod.area = 1; // Not Walkable
            go.AddComponent<VisionBlocker>();
        }

        static void SpawnSquad(string name, int team, Material teamMat, Vector3 center, float facing,
                               UnitData infantry, int infantryCount, UnitData tank, int tankCount)
        {
            var parent = new GameObject($"Units_{name}").transform;
            for (int i = 0; i < infantryCount; i++)
            {
                var pos = center + new Vector3((i % 4 - 1.5f) * 3f, 0f, (i / 4) * 3f * -facing);
                Spawn(infantry, team, teamMat, pos, facing, parent);
            }
            for (int i = 0; i < tankCount; i++)
            {
                var pos = center + new Vector3((i - (tankCount - 1) / 2f) * 7f, 0f, -9f * facing);
                Spawn(tank, team, teamMat, pos, facing, parent);
            }
        }

        static void Spawn(UnitData data, int team, Material teamMat, Vector3 pos, float facing, Transform parent)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(data.prefab, parent);
            go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(Vector3.forward * facing));
            go.GetComponent<Selectable>().TeamId = team;
            go.GetComponent<Unit>().ApplyTeamMaterial(teamMat);
        }

        // ---------- unit data + prefab generation ----------

        static UnitData MakeUnit(string id, string displayName, Faction faction, Body body, float hp, ArmorType armor, float radius,
                                 DamageType dtype, float dmg, float interval, float range, float speed, float sight, Cost cost, float buildTime,
                                 float ammo = 0f, float ammoCost = 0f, float fuel = 0f, float fuelCost = 0f, float supplyRange = 0f, float supplyRate = 0f)
        {
            string dataPath = $"{DataDir}/{id}.asset";
            var data = AssetDatabase.LoadAssetAtPath<UnitData>(dataPath);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<UnitData>();
                AssetDatabase.CreateAsset(data, dataPath);
            }
            data.displayName = displayName; data.faction = faction;
            data.maxHealth = hp; data.armor = armor; data.radius = radius;
            data.damageType = dtype; data.damage = dmg; data.attackInterval = interval; data.attackRange = range;
            data.moveSpeed = speed; data.sightRange = sight;
            data.cost = cost; data.buildTime = buildTime;
            data.ammoCapacity = ammo; data.ammoSupplyCost = ammoCost; data.fuelCapacity = fuel; data.fuelSupplyCost = fuelCost;
            data.supplyRange = supplyRange; data.supplyRate = supplyRate;

            data.prefab = BuildPrefab(id, data, body);
            EditorUtility.SetDirty(data);
            return data;
        }


        // ---------- Blender / model support ----------

        /// <summary>Finds Models/&lt;folder&gt;/&lt;id&gt;.(fbx|blend|obj...) so artists can replace a placeholder just by dropping a file in.</summary>
        static GameObject FindModel(string folder, string id)
        {
            string dir = $"{ModelRoot}/{folder}";
            System.IO.Directory.CreateDirectory(dir);
            foreach (var guid in AssetDatabase.FindAssets($"{id} t:Model", new[] { dir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (System.IO.Path.GetFileNameWithoutExtension(path) == id)
                    return AssetDatabase.LoadAssetAtPath<GameObject>(path);
            }
            return null;
        }

        /// <summary>Instantiates the model under root, adds a box collider fitted to it, returns its height.</summary>
        static float AttachModel(GameObject root, GameObject model, out Renderer[] renderers)
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
            inst.name = "Model";
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one;

            renderers = inst.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                Debug.LogWarning($"Model '{model.name}' has no renderers.");
                return 2f;
            }
            Bounds b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);

            if (b.min.y < -0.1f || b.min.y > 0.3f)
                Debug.LogWarning($"Model '{model.name}': bottom is at y={b.min.y:0.00}. Put the pivot at the ground, centred under the model.");

            var box = inst.AddComponent<BoxCollider>();
            box.center = b.center;
            box.size = b.size;
            return b.max.y;
        }

        static GameObject BuildPrefab(string id, UnitData data, Body bodyType)
        {
            var root = new GameObject(id);
            var teamRenderers = new System.Collections.Generic.List<Renderer>();
            float height;

            var unitModel = FindModel("Units", id);
            if (unitModel != null)
            {
                height = AttachModel(root, unitModel, out var modelRenderers);
                teamRenderers.AddRange(modelRenderers);
            }
            else if (bodyType == Body.Infantry)
            {
                var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                body.name = "Body";
                body.transform.SetParent(root.transform, false);
                body.transform.localPosition = new Vector3(0f, 1f, 0f);
                teamRenderers.Add(body.GetComponent<MeshRenderer>());
                height = 2f;
            }
            else if (bodyType == Body.Truck)
            {
                var bed = GameObject.CreatePrimitive(PrimitiveType.Cube);
                bed.name = "Bed";
                bed.transform.SetParent(root.transform, false);
                bed.transform.localPosition = new Vector3(0f, 0.9f, -0.6f);
                bed.transform.localScale = new Vector3(1.8f, 1.1f, 3.0f);
                teamRenderers.Add(bed.GetComponent<MeshRenderer>());

                var cab = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cab.name = "Cab";
                Object.DestroyImmediate(cab.GetComponent<Collider>());
                cab.transform.SetParent(root.transform, false);
                cab.transform.localPosition = new Vector3(0f, 1.0f, 1.5f);
                cab.transform.localScale = new Vector3(1.7f, 1.3f, 1.3f);
                teamRenderers.Add(cab.GetComponent<MeshRenderer>());

                var crate = GameObject.CreatePrimitive(PrimitiveType.Cube);
                crate.name = "Supplies";
                Object.DestroyImmediate(crate.GetComponent<Collider>());
                crate.transform.SetParent(root.transform, false);
                crate.transform.localPosition = new Vector3(0f, 1.7f, -0.6f);
                crate.transform.localScale = new Vector3(1.4f, 0.5f, 2.4f);
                crate.GetComponent<MeshRenderer>().sharedMaterial = GetMat("SupplyCrate", new Color(0.8f, 0.7f, 0.25f));
                height = 2.2f;
            }
            else
            {
                var hull = GameObject.CreatePrimitive(PrimitiveType.Cube);
                hull.name = "Hull";
                hull.transform.SetParent(root.transform, false);
                hull.transform.localPosition = new Vector3(0f, 0.7f, 0f);
                hull.transform.localScale = new Vector3(2.6f, 1.0f, 4.2f);
                teamRenderers.Add(hull.GetComponent<MeshRenderer>());

                var turret = GameObject.CreatePrimitive(PrimitiveType.Cube);
                turret.name = "Turret";
                Object.DestroyImmediate(turret.GetComponent<Collider>());
                turret.transform.SetParent(root.transform, false);
                turret.transform.localPosition = new Vector3(0f, 1.5f, -0.2f);
                turret.transform.localScale = new Vector3(1.6f, 0.7f, 1.8f);
                teamRenderers.Add(turret.GetComponent<MeshRenderer>());

                var barrel = GameObject.CreatePrimitive(PrimitiveType.Cube);
                barrel.name = "Barrel";
                Object.DestroyImmediate(barrel.GetComponent<Collider>());
                barrel.transform.SetParent(root.transform, false);
                barrel.transform.localPosition = new Vector3(0f, 1.5f, 2.0f);
                barrel.transform.localScale = new Vector3(0.22f, 0.22f, 2.6f);
                teamRenderers.Add(barrel.GetComponent<MeshRenderer>());
                height = 2.1f;
            }

            root.AddComponent<WalkAnimator>();
            if (unitModel == null)
                foreach (var r in teamRenderers) r.sharedMaterial = GetMat("TeamColor_Placeholder", new Color(0.5f, 0.5f, 0.5f));

            // Selection ring
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "SelectionRing";
            Object.DestroyImmediate(ring.GetComponent<Collider>());
            ring.transform.SetParent(root.transform, false);
            ring.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            float d = data.radius * 2.6f;
            ring.transform.localScale = new Vector3(d, 0.01f, d);
            ring.GetComponent<MeshRenderer>().sharedMaterial = GetMat("SelectionRing", new Color(0.3f, 1f, 0.3f), unlit: true);

            // Health bar (billboard)
            var bar = new GameObject("HealthBar");
            bar.transform.SetParent(root.transform, false);
            bar.transform.localPosition = new Vector3(0f, height + 0.8f, 0f);
            var visual = new GameObject("Visual");
            visual.transform.SetParent(bar.transform, false);
            var back = MakeQuad("Back", visual.transform, GetMat("HealthBarBack", new Color(0.08f, 0.08f, 0.08f), unlit: true));
            back.transform.localScale = new Vector3(2.1f, 0.32f, 1f);
            var fill = MakeQuad("Fill", visual.transform, GetMat("HealthBarFill", new Color(0.2f, 0.85f, 0.2f), unlit: true));
            fill.transform.localScale = new Vector3(2f, 0.22f, 1f);
            var hb = bar.AddComponent<HealthBar>();
            var hso = new SerializedObject(hb);
            hso.FindProperty("visual").objectReferenceValue = visual;
            hso.FindProperty("fill").objectReferenceValue = fill.transform;
            hso.FindProperty("width").floatValue = 2f;
            hso.ApplyModifiedPropertiesWithoutUndo();

            // Logic components
            var agent = root.AddComponent<NavMeshAgent>();
            agent.acceleration = 20f;
            agent.angularSpeed = 360f;
            agent.radius = data.radius;
            agent.height = height;
            root.AddComponent<UnitMover>();
            root.AddComponent<Selectable>();
            root.AddComponent<Health>();
            root.AddComponent<Targetable>();
            var unit = root.AddComponent<Unit>();
            root.AddComponent<UnitSupply>();
            var combat = root.AddComponent<UnitCombat>();

            var rso = new SerializedObject(root.GetComponent<Selectable>());
            rso.FindProperty("selectionIndicator").objectReferenceValue = ring;
            rso.ApplyModifiedPropertiesWithoutUndo();

            var uso = new SerializedObject(unit);
            uso.FindProperty("data").objectReferenceValue = data;
            var arr = uso.FindProperty("teamRenderers");
            arr.arraySize = teamRenderers.Count;
            for (int i = 0; i < teamRenderers.Count; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = teamRenderers[i];
            uso.ApplyModifiedPropertiesWithoutUndo();

            var cso = new SerializedObject(combat);
            cso.FindProperty("tracerMaterial").objectReferenceValue = GetMat("Tracer", new Color(1f, 0.85f, 0.3f), unlit: true);
            cso.ApplyModifiedPropertiesWithoutUndo();

            string path = $"{PrefabDir}/{id}.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }


        static void SetObjArray(SerializedProperty arr, params Object[] objs)
        {
            arr.arraySize = objs.Length;
            for (int i = 0; i < objs.Length; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = objs[i];
        }

        static void SpawnBuilding(BuildingData d, int team, Material teamMat, Vector3 pos, Transform parent)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(d.prefab, parent);
            go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(team == 0 ? Vector3.forward : Vector3.back));
            go.GetComponent<Selectable>().TeamId = team;
            go.GetComponent<Building>().ApplyTeamMaterial(teamMat);
        }

        static void MakeSector(string name, Vector3 pos, float radius, float mp, float mat, int owner, Transform parent, Material neutral)
        {
            var root = new GameObject("Sector_" + name.Replace(" ", ""));
            root.transform.SetParent(parent);
            root.transform.position = pos;

            var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pole.name = "Pole";
            Object.DestroyImmediate(pole.GetComponent<Collider>());
            pole.transform.SetParent(root.transform, false);
            pole.transform.localPosition = new Vector3(0f, 3.5f, 0f);
            pole.transform.localScale = new Vector3(0.25f, 3.5f, 0.25f);
            pole.GetComponent<MeshRenderer>().sharedMaterial = GetMat("Pole", new Color(0.2f, 0.2f, 0.2f));

            var flag = GameObject.CreatePrimitive(PrimitiveType.Cube);
            flag.name = "Flag";
            Object.DestroyImmediate(flag.GetComponent<Collider>());
            flag.transform.SetParent(root.transform, false);
            flag.transform.localPosition = new Vector3(1.2f, 6f, 0f);
            flag.transform.localScale = new Vector3(2.2f, 1.3f, 0.1f);
            flag.GetComponent<MeshRenderer>().sharedMaterial = neutral;

            var s = root.AddComponent<Sector>();
            s.displayName = name; s.radius = radius; s.manpowerPerSecond = mp; s.materielPerSecond = mat; s.startOwner = owner;
            var sso = new SerializedObject(s);
            sso.FindProperty("flag").objectReferenceValue = flag.GetComponent<Renderer>();
            sso.FindProperty("flagTransform").objectReferenceValue = flag.transform;
            sso.ApplyModifiedPropertiesWithoutUndo();
        }

        static BuildingData MakeBuilding(string id, string displayName, Faction faction, Vector2 footprint, float hp, Cost cost, bool isHQ, params UnitData[] produces)
        {
            string dataPath = $"{BuildingDataDir}/{id}.asset";
            System.IO.Directory.CreateDirectory(BuildingDataDir);
            System.IO.Directory.CreateDirectory(BuildingPrefabDir);
            var data = AssetDatabase.LoadAssetAtPath<BuildingData>(dataPath);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<BuildingData>();
                AssetDatabase.CreateAsset(data, dataPath);
            }
            data.displayName = displayName; data.faction = faction; data.footprint = footprint; data.maxHealth = hp;
            data.cost = cost; data.isHQ = isHQ; data.visionRange = isHQ ? 45f : 35f; data.produces = new System.Collections.Generic.List<UnitData>(produces);

            var root = new GameObject(id);
            float height = isHQ ? 4.5f : 3.5f;
            var buildVisual = new GameObject("Visual").transform;
            buildVisual.SetParent(root.transform, false);

            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Body";
            body.transform.SetParent(buildVisual, false);
            body.transform.localPosition = new Vector3(0f, height * 0.5f, 0f);
            body.transform.localScale = new Vector3(footprint.x, height, footprint.y);
            body.GetComponent<MeshRenderer>().sharedMaterial = GetMat("BuildingBody", new Color(0.35f, 0.32f, 0.28f));

            var roof = GameObject.CreatePrimitive(PrimitiveType.Cube);
            roof.name = "Roof";
            Object.DestroyImmediate(roof.GetComponent<Collider>());
            roof.transform.SetParent(buildVisual, false);
            roof.transform.localPosition = new Vector3(0f, height + 0.3f, 0f);
            roof.transform.localScale = new Vector3(footprint.x * 0.8f, 0.6f, footprint.y * 0.8f);

            var banner = GameObject.CreatePrimitive(PrimitiveType.Cube);
            banner.name = "Banner";
            Object.DestroyImmediate(banner.GetComponent<Collider>());
            banner.transform.SetParent(buildVisual, false);
            banner.transform.localPosition = new Vector3(0f, height + 1.8f, 0f);
            banner.transform.localScale = new Vector3(0.3f, 2.4f, 0.3f);

            Renderer[] buildingTeamRenderers = { roof.GetComponent<Renderer>(), banner.GetComponent<Renderer>() };
            var buildingModel = FindModel("Buildings", id);
            if (buildingModel != null)
            {
                Object.DestroyImmediate(body);
                Object.DestroyImmediate(roof);
                Object.DestroyImmediate(banner);
                height = AttachModel(buildVisual.gameObject, buildingModel, out buildingTeamRenderers);
            }
            else
            {
                foreach (var r in buildingTeamRenderers) r.sharedMaterial = GetMat("TeamColor_Placeholder", new Color(0.5f, 0.5f, 0.5f));
            }

            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "SelectionRing";
            Object.DestroyImmediate(ring.GetComponent<Collider>());
            ring.transform.SetParent(root.transform, false);
            ring.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            float d = Mathf.Max(footprint.x, footprint.y) * 1.35f;
            ring.transform.localScale = new Vector3(d, 0.01f, d);
            ring.GetComponent<MeshRenderer>().sharedMaterial = GetMat("SelectionRing", new Color(0.3f, 1f, 0.3f), unlit: true);

            var spawn = new GameObject("SpawnPoint").transform;
            spawn.SetParent(root.transform, false);
            spawn.localPosition = new Vector3(0f, 0f, footprint.y * 0.5f + 3f);

            var bar = new GameObject("HealthBar");
            bar.transform.SetParent(root.transform, false);
            bar.transform.localPosition = new Vector3(0f, height + 4.5f, 0f);
            var visual = new GameObject("Visual");
            visual.transform.SetParent(bar.transform, false);
            var back = MakeQuad("Back", visual.transform, GetMat("HealthBarBack", new Color(0.08f, 0.08f, 0.08f), unlit: true));
            back.transform.localScale = new Vector3(6.2f, 0.7f, 1f);
            var fill = MakeQuad("Fill", visual.transform, GetMat("HealthBarFill", new Color(0.2f, 0.85f, 0.2f), unlit: true));
            fill.transform.localScale = new Vector3(6f, 0.5f, 1f);
            var hb = bar.AddComponent<HealthBar>();
            var hso = new SerializedObject(hb);
            hso.FindProperty("visual").objectReferenceValue = visual;
            hso.FindProperty("fill").objectReferenceValue = fill.transform;
            hso.FindProperty("width").floatValue = 6f;
            hso.ApplyModifiedPropertiesWithoutUndo();

            var obstacle = root.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.center = new Vector3(0f, height * 0.5f, 0f);
            obstacle.size = new Vector3(footprint.x, height, footprint.y);
            obstacle.carving = true;

            root.AddComponent<Selectable>();
            root.AddComponent<Health>();
            root.AddComponent<Targetable>();
            var building = root.AddComponent<Building>();

            var rso = new SerializedObject(root.GetComponent<Selectable>());
            rso.FindProperty("selectionIndicator").objectReferenceValue = ring;
            rso.ApplyModifiedPropertiesWithoutUndo();

            var bso = new SerializedObject(building);
            bso.FindProperty("data").objectReferenceValue = data;
            bso.FindProperty("spawnPoint").objectReferenceValue = spawn;
            bso.FindProperty("visual").objectReferenceValue = buildVisual;
            SetObjArray(bso.FindProperty("teamRenderers"), System.Array.ConvertAll(buildingTeamRenderers, r => (Object)r));
            bso.ApplyModifiedPropertiesWithoutUndo();

            data.prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{BuildingPrefabDir}/{id}.prefab");
            Object.DestroyImmediate(root);
            EditorUtility.SetDirty(data);
            return data;
        }

        static GameObject MakeQuad(string name, Transform parent, Material mat)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = name;
            Object.DestroyImmediate(q.GetComponent<Collider>());
            q.transform.SetParent(parent, false);
            q.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return q;
        }

        static Material GetMat(string name, Color color, bool unlit = false, bool transparent = false)
        {
            string path = $"{MatDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            mat = new Material(Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit")) { color = color };
            mat.SetColor("_BaseColor", color);
            if (transparent)
            {
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetFloat("_ZWrite", 0f);
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            }
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        static int EnsureLayer(string layerName)
        {
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tagManager.FindProperty("layers");
            for (int i = 8; i < layers.arraySize; i++)
                if (layers.GetArrayElementAtIndex(i).stringValue == layerName) return i;
            for (int i = 8; i < layers.arraySize; i++)
            {
                var p = layers.GetArrayElementAtIndex(i);
                if (string.IsNullOrEmpty(p.stringValue))
                {
                    p.stringValue = layerName;
                    tagManager.ApplyModifiedProperties();
                    return i;
                }
            }
            throw new System.Exception("No free layer slot for " + layerName);
        }
    }
}
