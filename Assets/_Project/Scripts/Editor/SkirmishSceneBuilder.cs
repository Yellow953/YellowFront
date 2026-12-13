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
        static string ScenePath(MapDef m) => $"Assets/_Project/Scenes/Skirmish_{m.id}.unity";
        public static MapDef[] Maps => new[] { Kursk.Def, Moscow.Def, Berlin.Def };
        const string MenuScenePath = "Assets/_Project/Scenes/MainMenu.unity";
        const string MatDir = "Assets/_Project/Materials";
        const string DataDir = "Assets/_Project/Data/Units";
        const string PrefabDir = "Assets/_Project/Prefabs/Units";
        const string BuildingDataDir = "Assets/_Project/Data/Buildings";
        const string BuildingPrefabDir = "Assets/_Project/Prefabs/Buildings";
        const string ModelRoot = "Assets/_Project/Models";

        enum Body { Infantry, Tank, Truck }

        [MenuItem("YellowFront/Build All Battlefields")]
        public static void Build() => Build(null);

        /// <summary>Regenerates data and prefabs, then the scene of one map (or of every map when id is null).</summary>
        public static void Build(string id)
        {
            System.IO.Directory.CreateDirectory(MatDir);
            System.IO.Directory.CreateDirectory(DataDir);
            System.IO.Directory.CreateDirectory(PrefabDir);

            int groundLayer = EnsureLayer("Ground");
            var matTeam0 = GetMat("TeamGermany", new Color(0.3f, 0.32f, 0.34f));   // team 0 = the player = Germany
            var matTeam1 = GetMat("TeamUSSR", new Color(0.6f, 0.15f, 0.12f));
            var unlitTeam0 = GetMat("TeamGermany_Unlit", new Color(0.55f, 0.6f, 0.68f), unlit: true);
            var unlitTeam1 = GetMat("TeamUSSR_Unlit", new Color(0.85f, 0.2f, 0.15f), unlit: true);
            var unlitNeutral = GetMat("Neutral_Unlit", new Color(0.8f, 0.8f, 0.8f), unlit: true);

            // Unit types (placeholder numbers, tuned in the data assets)
            var rifleman = MakeUnit("SovietRifleman", "Rifleman", Faction.USSR, Body.Infantry,
                hp: 60, armor: ArmorType.Infantry, radius: 0.5f, dtype: DamageType.SmallArms, dmg: 6, interval: 1.0f, range: 18, speed: 5, sight: 28, cost: new Cost(30, 0), buildTime: 4f, ammo: 40, ammoCost: 6);
            var t34 = MakeUnit("SovietT34", "T-34", Faction.USSR, Body.Tank,
                hp: 400, armor: ArmorType.HeavyArmor, radius: 1.7f, dtype: DamageType.AntiTank, dmg: 45, interval: 3.0f, range: 30, speed: 7, sight: 38, cost: new Cost(60, 120), buildTime: 12f, fuel: 800, fuelCost: 20);
            var grenadier = MakeUnit("GermanGrenadier", "Grenadier", Faction.Germany, Body.Infantry,
                hp: 65, armor: ArmorType.Infantry, radius: 0.5f, dtype: DamageType.SmallArms, dmg: 7, interval: 1.1f, range: 18, speed: 5, sight: 28, cost: new Cost(30, 0), buildTime: 4f, ammo: 40, ammoCost: 6);
            var panzer = MakeUnit("GermanPanzerIV", "Panzer IV", Faction.Germany, Body.Tank,
                hp: 450, armor: ArmorType.HeavyArmor, radius: 1.7f, dtype: DamageType.AntiTank, dmg: 50, interval: 3.2f, range: 32, speed: 6.5f, sight: 38, cost: new Cost(60, 130), buildTime: 12.5f, fuel: 750, fuelCost: 20);

            var sovTruck = MakeUnit("SovietTruck", "Supply Truck", Faction.USSR, Body.Truck,
                hp: 120, armor: ArmorType.LightArmor, radius: 1.2f, dtype: DamageType.SmallArms, dmg: 0, interval: 1f, range: 0, speed: 8, sight: 25,
                cost: new Cost(20, 40), buildTime: 8f, fuel: 1000, fuelCost: 25, supplyRange: 16, supplyRate: 4);
            var gerTruck = MakeUnit("GermanTruck", "Supply Truck", Faction.Germany, Body.Truck,
                hp: 120, armor: ArmorType.LightArmor, radius: 1.2f, dtype: DamageType.SmallArms, dmg: 0, interval: 1f, range: 0, speed: 8, sight: 25,
                cost: new Cost(20, 40), buildTime: 8f, fuel: 1000, fuelCost: 25, supplyRange: 16, supplyRate: 4);

            // Buildings
            var sovHQ = MakeBuilding("SovietHQ", "Kremlin", Faction.USSR, new Vector2(22, 20), 2000, new Cost(0, 0), true, rifleman);
            var sovBarracks = MakeBuilding("SovietBarracks", "Barracks", Faction.USSR, new Vector2(10, 10), 800, new Cost(50, 100), false, rifleman);
            var sovMotor = MakeBuilding("SovietMotorPool", "Motor Pool", Faction.USSR, new Vector2(12, 14), 1000, new Cost(0, 200), false, t34, sovTruck);
            var gerHQ = MakeBuilding("GermanHQ", "Reichstag", Faction.Germany, new Vector2(22, 20), 2000, new Cost(0, 0), true, grenadier);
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

            IconBaker.Bake(new[] { rifleman, grenadier, t34, panzer, sovTruck, gerTruck },
                           new[] { sovHQ, sovBarracks, sovMotor, sovDepot, gerHQ, gerBarracks, gerMotor, gerDepot });

            // Opening a new scene unloads assets nothing references yet, which would null these variables.
            var keep = new Object[]
            {
                matTeam0, matTeam1, unlitTeam0, unlitTeam1, unlitNeutral, rifleman, grenadier, t34, panzer, sovTruck, gerTruck,
                sovHQ, sovBarracks, sovMotor, sovDepot, gerHQ, gerBarracks, gerMotor, gerDepot,
            };
            foreach (var o in keep) o.hideFlags |= HideFlags.DontUnloadUnusedAsset;

            Foliage.Build();
            FxBuilder.Build();
            foreach (var map in Maps)
            {
                if (id != null && map.id != id) continue;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // Kursk: sculpted terrain, props, navmesh
            MapBuilder.Build(map, groundLayer);

            // Camera rig
            var mainCam = Camera.main;
            var rig = new GameObject("CameraRig");
            mainCam.transform.SetParent(rig.transform, false);
            mainCam.transform.localPosition = new Vector3(0f, 40f, -33.5f);
            mainCam.transform.localRotation = Quaternion.Euler(50f, 0f, 0f);
            mainCam.fieldOfView = 45f;
            var rts = new SerializedObject(rig.AddComponent<RTSCamera>());
            rts.FindProperty("pitch").floatValue = 50f;
            rts.ApplyModifiedPropertiesWithoutUndo();
            MapBuilder.SetupLighting(map, mainCam);
            rig.transform.position = new Vector3(0f, 0f, -48f);   // far enough forward that the HQ does not fill the screen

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

            // AI opponent (team 1 = Soviet Union)
            var ai = new GameObject("AIPlayer").AddComponent<AIPlayer>();
            var aso = new SerializedObject(ai);
            aso.FindProperty("barracks").objectReferenceValue = sovBarracks;
            aso.FindProperty("motorPool").objectReferenceValue = sovMotor;
            aso.FindProperty("supplyDepot").objectReferenceValue = sovDepot;
            aso.ApplyModifiedPropertiesWithoutUndo();

            // Commander abilities, weather and ambient sound
            var abilities = new GameObject("Abilities").AddComponent<Abilities>();
            var abso = new SerializedObject(abilities);
            abso.FindProperty("cam").objectReferenceValue = mainCam;
            abso.FindProperty("groundMask").intValue = 1 << groundLayer;
            SetObjArray(abso.FindProperty("reinforcements"), grenadier, rifleman);
            abso.ApplyModifiedPropertiesWithoutUndo();
            new GameObject("Ambience").AddComponent<Ambience>();
            if (map.weather != null)
            {
                var weather = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Resources/Fx/{map.weather}.prefab");
                if (weather != null) PrefabUtility.InstantiatePrefab(weather, rig.transform);
            }

            // Fog of war
            var fog = new GameObject("FogOfWar").AddComponent<FogOfWar>();
            var fso = new SerializedObject(fog);
            fso.FindProperty("fogMaterial").objectReferenceValue = GetMat("Fog", Color.white, unlit: true, transparent: true);
            fso.ApplyModifiedPropertiesWithoutUndo();

            // Match flow: win/lose, pause, overlays
            var match = new GameObject("Match");
            match.AddComponent<MatchManager>();
            match.AddComponent<MatchUI>();

            // the two nations; MatchSetup puts whichever the player picked in the south when the match starts
            var setup = new GameObject("MatchSetup").AddComponent<MatchSetup>();
            var mso = new SerializedObject(setup);
            var nations = mso.FindProperty("nations");
            nations.arraySize = 2;
            SetNation(nations.GetArrayElementAtIndex(0), Faction.Germany, gerHQ, gerBarracks, gerMotor, gerDepot, grenadier, panzer, matTeam0, unlitTeam0);
            SetNation(nations.GetArrayElementAtIndex(1), Faction.USSR, sovHQ, sovBarracks, sovMotor, sovDepot, rifleman, t34, matTeam1, unlitTeam1);
            mso.FindProperty("context").objectReferenceValue = ctx;
            mso.FindProperty("ai").objectReferenceValue = ai;
            mso.FindProperty("abilities").objectReferenceValue = abilities;
            mso.FindProperty("playerHq").vector3Value = MapBuilder.PlayerHq;
            mso.FindProperty("enemyHq").vector3Value = MapBuilder.EnemyHq;
            mso.FindProperty("playerArmy").vector3Value = new Vector3(0f, 0f, -52f);
            mso.FindProperty("enemyArmy").vector3Value = new Vector3(0f, 0f, 62f);
            mso.ApplyModifiedPropertiesWithoutUndo();

            // Sectors
            var secParent = new GameObject("Sectors").transform;
            foreach (var s in map.sectors) MakeSector(s.name, s.pos, s.radius, s.mp, s.mat, s.owner, secParent, unlitNeutral);

            EditorSceneManager.SaveScene(scene, ScenePath(map));
            }

            BuildMenuScene();
            foreach (var o in keep) o.hideFlags &= ~HideFlags.DontUnloadUnusedAsset;

            var list = new System.Collections.Generic.List<EditorBuildSettingsScene> { new(MenuScenePath, true) };
            foreach (var map in Maps) list.Add(new EditorBuildSettingsScene(ScenePath(map), true));
            EditorBuildSettings.scenes = list.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("Battlefields built.");
        }

        static void SetNation(SerializedProperty p, Faction faction, BuildingData hq, BuildingData barracks, BuildingData motorPool,
                              BuildingData depot, UnitData infantry, UnitData tank, Material paint, Material unlit)
        {
            p.FindPropertyRelative("faction").enumValueIndex = (int)faction;
            p.FindPropertyRelative("hq").objectReferenceValue = hq;
            p.FindPropertyRelative("barracks").objectReferenceValue = barracks;
            p.FindPropertyRelative("motorPool").objectReferenceValue = motorPool;
            p.FindPropertyRelative("supplyDepot").objectReferenceValue = depot;
            p.FindPropertyRelative("infantry").objectReferenceValue = infantry;
            p.FindPropertyRelative("tank").objectReferenceValue = tank;
            p.FindPropertyRelative("paint").objectReferenceValue = paint;
            p.FindPropertyRelative("unlit").objectReferenceValue = unlit;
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
        static float AttachModel(GameObject root, GameObject model, out Renderer[] renderers, float scale = 1f)
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
            inst.name = "Model";
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one * scale;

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
            box.center = b.center / scale; // the collider is in the model's local space
            box.size = b.size / scale;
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
                // units are drawn larger than life (as in Generals) so they read from the RTS camera
                float visualScale = bodyType == Body.Infantry ? 2.0f : 1.25f;
                height = AttachModel(root, unitModel, out var modelRenderers, visualScale);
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
            if (bodyType == Body.Infantry && unitModel != null)
            {
                root.AddComponent<SoldierPose>();
                // only the rifle carried at rest shows in the prefab (and its portrait); SoldierPose switches at run time
                foreach (var t in root.GetComponentsInChildren<Transform>())
                    if (t.name is "bodyAim" or "bodyB" or "bodyBAim") t.gameObject.SetActive(false);
            }
            if (unitModel == null)
                foreach (var r in teamRenderers) r.sharedMaterial = GetMat("TeamColor_Placeholder", new Color(0.5f, 0.5f, 0.5f));

            GameObject ring;
            var hullBox = bodyType != Body.Infantry && unitModel != null ? root.GetComponentInChildren<BoxCollider>() : null;
            if (hullBox != null)
            {
                // an oval around the whole vehicle: a circle sized by the movement radius hides under it
                var b = hullBox.bounds;
                ring = MakeSelectionRing(root.transform, b.extents.x * 1.35f, 0.18f, b.extents.z);
                ring.transform.localPosition += new Vector3(0f, 0f, b.center.z);
            }
            else ring = MakeSelectionRing(root.transform, data.radius * 1.35f, 0.14f);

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

            var ring = MakeSelectionRing(root.transform, Mathf.Max(footprint.x, footprint.y) * 0.68f, 0.28f);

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

        /// <summary>A thin flat circle outline under a selected unit or building.</summary>
        /// <param name="length">Half-length front to back, for an oval ring; 0 makes a circle.</param>
        static GameObject MakeSelectionRing(Transform parent, float radius, float width, float length = 0f)
        {
            if (length <= 0f) length = radius;
            System.IO.Directory.CreateDirectory("Assets/_Project/Meshes");
            string path = $"Assets/_Project/Meshes/Ring_{Mathf.RoundToInt(radius * 100)}x{Mathf.RoundToInt(length * 100)}_{Mathf.RoundToInt(width * 100)}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                const int seg = 64;
                var v = new Vector3[seg * 2];
                var t = new int[seg * 6];
                for (int i = 0; i < seg; i++)
                {
                    float a = i * Mathf.PI * 2f / seg;
                    var dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                    v[i * 2] = new Vector3(dir.x * (radius - width), 0f, dir.z * (length - width));
                    v[i * 2 + 1] = new Vector3(dir.x * radius, 0f, dir.z * length);
                    int n = (i + 1) % seg;
                    new[] { i * 2, i * 2 + 1, n * 2 + 1, i * 2, n * 2 + 1, n * 2 }.CopyTo(t, i * 6);
                }
                mesh = new Mesh { vertices = v, triangles = t };
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                AssetDatabase.CreateAsset(mesh, path);
            }
            var go = new GameObject("SelectionRing", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 0.12f, 0f);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = GetMat("SelectionRing", new Color(0.3f, 1f, 0.3f), unlit: true);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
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
