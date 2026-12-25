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

        enum Body { Infantry, Tank, Truck, Dozer, Plane }

        /// <summary>Saturated per-slot team colours (flags, stripes, canvas panels, pennants), independent of faction.</summary>
        public static readonly Color[] SlotColors =
        {
            new Color(0.10f, 0.32f, 0.88f), new Color(0.86f, 0.12f, 0.10f), new Color(0.14f, 0.68f, 0.20f), new Color(0.98f, 0.62f, 0.08f),
            new Color(0.62f, 0.2f, 0.78f), new Color(0.1f, 0.72f, 0.78f), new Color(0.9f, 0.9f, 0.9f), new Color(0.9f, 0.35f, 0.65f),
        };

        [MenuItem("YellowFront/Build All Battlefields")]
        public static void Build() => Build(null);

        /// <summary>Regenerates data and prefabs, then the scene of one map (or of every map when id is null).</summary>
        public static void Build(string id)
        {
            System.IO.Directory.CreateDirectory(MatDir);
            System.IO.Directory.CreateDirectory(DataDir);
            System.IO.Directory.CreateDirectory(PrefabDir);

            int groundLayer = EnsureLayer("Ground");
            Weathering.Reset();
            // team colour belongs to the player SLOT, not the faction: P1 blue, P2 red (P3 green, P4 yellow-orange follow in SlotColors)
            var matTeam0 = Weathering.ForTeam(GetMat("TeamSlot1", SlotColors[0]));
            var matTeam1 = Weathering.ForTeam(GetMat("TeamSlot2", SlotColors[1]));
            var unlitTeam0 = GetMat("TeamSlot1_Unlit", Color.Lerp(SlotColors[0], Color.white, 0.2f), unlit: true);
            var unlitTeam1 = GetMat("TeamSlot2_Unlit", Color.Lerp(SlotColors[1], Color.white, 0.2f), unlit: true);
            var unlitNeutral = GetMat("Neutral_Unlit", new Color(0.8f, 0.8f, 0.8f), unlit: true);

            // Unit types (placeholder numbers, tuned in the data assets)
            var rifleman = MakeUnit("SovietRifleman", "Rifleman", Faction.USSR, Body.Infantry,
                hp: 60, armor: ArmorType.Infantry, radius: 0.5f, dtype: DamageType.SmallArms, dmg: 6, interval: 1.0f, range: 18, speed: 5, sight: 28, cost: new Cost(30), buildTime: 4f);
            var t34 = MakeUnit("SovietT34", "T-34", Faction.USSR, Body.Tank,
                hp: 400, armor: ArmorType.HeavyArmor, radius: 1.7f, dtype: DamageType.AntiTank, dmg: 45, interval: 3.0f, range: 30, speed: 7, sight: 38, cost: new Cost(410), buildTime: 12f);
            var grenadier = MakeUnit("GermanGrenadier", "Grenadier", Faction.Germany, Body.Infantry,
                hp: 65, armor: ArmorType.Infantry, radius: 0.5f, dtype: DamageType.SmallArms, dmg: 7, interval: 1.1f, range: 18, speed: 5, sight: 28, cost: new Cost(30), buildTime: 4f);
            var panzer = MakeUnit("GermanPanzerIV", "Tiger", Faction.Germany, Body.Tank,
                hp: 450, armor: ArmorType.HeavyArmor, radius: 1.7f, dtype: DamageType.AntiTank, dmg: 50, interval: 3.2f, range: 32, speed: 6.5f, sight: 38, cost: new Cost(440), buildTime: 12.5f);

            var sovTruck = MakeUnit("SovietTruck", "Supply Truck", Faction.USSR, Body.Truck,
                hp: 150, armor: ArmorType.LightArmor, radius: 1.2f, dtype: DamageType.SmallArms, dmg: 0, interval: 1f, range: 0, speed: 8, sight: 25,
                cost: new Cost(130), buildTime: 8f, cargo: 30);
            var gerTruck = MakeUnit("GermanTruck", "Supply Truck", Faction.Germany, Body.Truck,
                hp: 150, armor: ArmorType.LightArmor, radius: 1.2f, dtype: DamageType.SmallArms, dmg: 0, interval: 1f, range: 0, speed: 8, sight: 25,
                cost: new Cost(130), buildTime: 8f, cargo: 30);
            var sovDozer = MakeUnit("SovietDozer", "Dozer", Faction.USSR, Body.Dozer,
                hp: 220, armor: ArmorType.LightArmor, radius: 1.4f, dtype: DamageType.SmallArms, dmg: 0, interval: 1f, range: 0, speed: 6, sight: 28,
                cost: new Cost(220), buildTime: 8f, builder: true);
            var gerDozer = MakeUnit("GermanDozer", "Dozer", Faction.Germany, Body.Dozer,
                hp: 220, armor: ArmorType.LightArmor, radius: 1.4f, dtype: DamageType.SmallArms, dmg: 0, interval: 1f, range: 0, speed: 6, sight: 28,
                cost: new Cost(220), buildTime: 8f, builder: true);

            // second wave: support infantry, more armour, guns, rockets and aircraft
            var sovMG = MakeUnit("SovietMG", "Machine Gunner", Faction.USSR, Body.Infantry,
                hp: 60, armor: ArmorType.Infantry, radius: 0.5f, dtype: DamageType.SmallArms, dmg: 4.5f, interval: 0.35f, range: 22, speed: 4.5f, sight: 30, cost: new Cost(60), buildTime: 6f,
                extra: d => { d.canHitAir = true; d.setupTime = 0.7f; d.description = "DP-27. Cuts down infantry; can fire at planes."; });
            var gerMG = MakeUnit("GermanMG", "Machine Gunner", Faction.Germany, Body.Infantry,
                hp: 65, armor: ArmorType.Infantry, radius: 0.5f, dtype: DamageType.SmallArms, dmg: 4.5f, interval: 0.3f, range: 22, speed: 4.5f, sight: 30, cost: new Cost(65), buildTime: 6f,
                extra: d => { d.canHitAir = true; d.setupTime = 0.7f; d.description = "MG 42. Cuts down infantry; can fire at planes."; });
            var sovAT = MakeUnit("SovietAT", "PTRD Rifleman", Faction.USSR, Body.Infantry,
                hp: 60, armor: ArmorType.Infantry, radius: 0.5f, dtype: DamageType.AntiTank, dmg: 20, interval: 3.2f, range: 22, speed: 4.5f, sight: 30, cost: new Cost(70), buildTime: 7f,
                extra: d => d.description = "Anti-tank rifle. Weak against infantry.");
            var gerAT = MakeUnit("GermanAT", "Panzerschreck", Faction.Germany, Body.Infantry,
                hp: 60, armor: ArmorType.Infantry, radius: 0.5f, dtype: DamageType.AntiTank, dmg: 34, interval: 5f, range: 19, speed: 4.5f, sight: 30, cost: new Cost(75), buildTime: 7f,
                extra: d => d.description = "Rocket launcher. Hits armour hard at short range.");

            var sovScout = MakeUnit("SovietScout", "BA-64", Faction.USSR, Body.Tank,
                hp: 170, armor: ArmorType.LightArmor, radius: 1.2f, dtype: DamageType.SmallArms, dmg: 7, interval: 0.4f, range: 22, speed: 12.5f, sight: 50, cost: new Cost(170), buildTime: 8f,
                extra: d => { d.canHitAir = true; d.description = "Fast scout car with long sight; can fire at planes."; });
            var gerScout = MakeUnit("GermanScout", "Sd.Kfz. 222", Faction.Germany, Body.Tank,
                hp: 190, armor: ArmorType.LightArmor, radius: 1.3f, dtype: DamageType.SmallArms, dmg: 9, interval: 0.45f, range: 23, speed: 11.5f, sight: 50, cost: new Cost(190), buildTime: 8.5f,
                extra: d => { d.canHitAir = true; d.description = "Fast scout car with long sight; its autocannon can fire at planes."; });

            var kv1 = MakeUnit("SovietKV1", "KV-1", Faction.USSR, Body.Tank,
                hp: 620, armor: ArmorType.HeavyArmor, radius: 1.9f, dtype: DamageType.AntiTank, dmg: 46, interval: 3.6f, range: 29, speed: 4.8f, sight: 36, cost: new Cost(540), buildTime: 16f,
                extra: d => d.description = "Very heavy armour, slow.");
            var pz4 = MakeUnit("GermanPz4", "Panzer IV", Faction.Germany, Body.Tank,
                hp: 340, armor: ArmorType.HeavyArmor, radius: 1.6f, dtype: DamageType.AntiTank, dmg: 40, interval: 3.0f, range: 30, speed: 7.5f, sight: 38, cost: new Cost(330), buildTime: 10f,
                extra: d => d.description = "Cheaper, faster medium tank.");

            var su85 = MakeUnit("SovietSU85", "SU-85", Faction.USSR, Body.Tank,
                hp: 330, armor: ArmorType.HeavyArmor, radius: 1.7f, dtype: DamageType.AntiTank, dmg: 62, interval: 3.8f, range: 35, speed: 6.5f, sight: 36, cost: new Cost(370), buildTime: 11f,
                extra: d => { d.turnSpeed = 70f; d.heavyGun = true; d.description = "Tank destroyer. No turret: the hull turns to aim."; });
            var stug = MakeUnit("GermanStuG", "StuG III", Faction.Germany, Body.Tank,
                hp: 330, armor: ArmorType.HeavyArmor, radius: 1.6f, dtype: DamageType.AntiTank, dmg: 55, interval: 3.4f, range: 34, speed: 6.5f, sight: 36, cost: new Cost(350), buildTime: 10.5f,
                extra: d => { d.turnSpeed = 70f; d.heavyGun = true; d.description = "Tank destroyer. No turret: the hull turns to aim."; });

            var zis3 = MakeUnit("SovietZiS3", "ZiS-3 Gun", Faction.USSR, Body.Tank,
                hp: 150, armor: ArmorType.LightArmor, radius: 1.3f, dtype: DamageType.AntiTank, dmg: 55, interval: 2.8f, range: 37, speed: 2.8f, sight: 38, cost: new Cost(220), buildTime: 8f,
                extra: d => { d.turnSpeed = 45f; d.heavyGun = true; d.setupTime = 1.8f; d.description = "Towed gun: cheap, long reach, fragile, needs a moment to set up."; });
            var pak40 = MakeUnit("GermanPak40", "PaK 40 Gun", Faction.Germany, Body.Tank,
                hp: 150, armor: ArmorType.LightArmor, radius: 1.3f, dtype: DamageType.AntiTank, dmg: 66, interval: 3.4f, range: 38, speed: 2.6f, sight: 38, cost: new Cost(240), buildTime: 8.5f,
                extra: d => { d.turnSpeed = 45f; d.heavyGun = true; d.setupTime = 2f; d.description = "Towed gun: cheap, long reach, fragile, needs a moment to set up."; });

            var katyusha = MakeUnit("SovietKatyusha", "Katyusha", Faction.USSR, Body.Tank,
                hp: 160, armor: ArmorType.LightArmor, radius: 1.4f, dtype: DamageType.Explosive, dmg: 22, interval: 14f, range: 58, speed: 7.5f, sight: 30, cost: new Cost(480), buildTime: 14f,
                extra: d => { d.salvo = 12; d.splashRadius = 5f; d.minRange = 18f; d.heavyGun = true; d.turnSpeed = 50f; d.setupTime = 2.5f; d.description = "Rocket salvo over a wide area. Cannot fire up close; needs someone to spot."; });
            var nebel = MakeUnit("GermanNebelwerfer", "Nebelwerfer", Faction.Germany, Body.Tank,
                hp: 130, armor: ArmorType.LightArmor, radius: 1.3f, dtype: DamageType.Explosive, dmg: 34, interval: 12f, range: 55, speed: 2.8f, sight: 30, cost: new Cost(400), buildTime: 12f,
                extra: d => { d.salvo = 6; d.splashRadius = 4.5f; d.minRange = 18f; d.heavyGun = true; d.turnSpeed = 40f; d.setupTime = 2.5f; d.description = "Six rockets on an area. Cannot fire up close; needs someone to spot."; });

            var yak = MakeUnit("SovietYak3", "Yak-3", Faction.USSR, Body.Plane,
                hp: 170, armor: ArmorType.LightArmor, radius: 1.5f, dtype: DamageType.SmallArms, dmg: 38, interval: 0.55f, range: 24, speed: 27, sight: 45, cost: new Cost(450), buildTime: 14f,
                extra: d => { d.isAircraft = true; d.canHitAir = true; d.ammo = 14; d.turnSpeed = 135f; d.description = "Fighter. Shoots down planes and strafes infantry. Scrambles by itself near its airfield."; });
            var bf109 = MakeUnit("GermanBf109", "Bf 109", Faction.Germany, Body.Plane,
                hp: 180, armor: ArmorType.LightArmor, radius: 1.5f, dtype: DamageType.SmallArms, dmg: 40, interval: 0.55f, range: 24, speed: 29, sight: 45, cost: new Cost(470), buildTime: 14.5f,
                extra: d => { d.isAircraft = true; d.canHitAir = true; d.ammo = 14; d.turnSpeed = 125f; d.description = "Fighter. Shoots down planes and strafes infantry. Scrambles by itself near its airfield."; });
            var il2 = MakeUnit("SovietIl2", "Il-2 Sturmovik", Faction.USSR, Body.Plane,
                hp: 280, armor: ArmorType.LightArmor, radius: 1.8f, dtype: DamageType.Explosive, dmg: 45, interval: 1.6f, range: 24, speed: 20, sight: 40, cost: new Cost(580), buildTime: 16f,
                extra: d => { d.isAircraft = true; d.ammo = 3; d.salvo = 4; d.splashRadius = 4f; d.turnSpeed = 95f; d.description = "Armoured ground attack: rocket passes. Cannot fight planes."; });
            var stuka = MakeUnit("GermanStuka", "Ju 87 Stuka", Faction.Germany, Body.Plane,
                hp: 220, armor: ArmorType.LightArmor, radius: 1.8f, dtype: DamageType.Explosive, dmg: 150, interval: 2f, range: 14, speed: 20, sight: 40, cost: new Cost(550), buildTime: 15f,
                extra: d => { d.isAircraft = true; d.ammo = 2; d.splashRadius = 6.5f; d.turnSpeed = 95f; d.description = "Dive bomber: two heavy bombs. Cannot fight planes."; });

            // third wave: anti-aircraft and tube artillery
            var zsu = MakeUnit("SovietFlak", "ZSU-37", Faction.USSR, Body.Tank,
                hp: 230, armor: ArmorType.LightArmor, radius: 1.5f, dtype: DamageType.Flak, dmg: 15, interval: 0.4f, range: 24, speed: 8f, sight: 42, cost: new Cost(320), buildTime: 10f,
                extra: d => { d.canHitAir = true; d.antiAir = true; d.airRange = 42f; d.description = "Anti-aircraft gun on tracks. Also chews up infantry and trucks."; });
            var wirbel = MakeUnit("GermanFlak", "Wirbelwind", Faction.Germany, Body.Tank,
                hp: 260, armor: ArmorType.LightArmor, radius: 1.6f, dtype: DamageType.Flak, dmg: 9, interval: 0.22f, range: 24, speed: 7.5f, sight: 42, cost: new Cost(340), buildTime: 10.5f,
                extra: d => { d.canHitAir = true; d.antiAir = true; d.airRange = 42f; d.description = "Four 20 mm cannon against aircraft. Also chews up infantry and trucks."; });
            var m30 = MakeUnit("SovietHowitzer", "M-30 Howitzer", Faction.USSR, Body.Tank,
                hp: 180, armor: ArmorType.LightArmor, radius: 1.5f, dtype: DamageType.Explosive, dmg: 100, interval: 7.5f, range: 70, speed: 2.6f, sight: 30, cost: new Cost(480), buildTime: 13f,
                extra: d => { d.splashRadius = 6.5f; d.minRange = 22f; d.heavyGun = true; d.turnSpeed = 35f; d.setupTime = 3f; d.description = "Long-range shellfire. Cannot fire up close; needs someone to spot."; });
            var lefh = MakeUnit("GermanHowitzer", "leFH 18 Howitzer", Faction.Germany, Body.Tank,
                hp: 170, armor: ArmorType.LightArmor, radius: 1.5f, dtype: DamageType.Explosive, dmg: 90, interval: 6.5f, range: 72, speed: 2.6f, sight: 30, cost: new Cost(470), buildTime: 12.5f,
                extra: d => { d.splashRadius = 6f; d.minRange = 22f; d.heavyGun = true; d.turnSpeed = 35f; d.setupTime = 3f; d.description = "Long-range shellfire. Cannot fire up close; needs someone to spot."; });

            // Buildings
            var sovHQ = MakeBuilding("SovietHQ", "Kremlin", Faction.USSR, new Vector2(16, 15), 2000, new Cost(0), true, sovDozer);
            var sovBarracks = MakeBuilding("SovietBarracks", "Barracks", Faction.USSR, new Vector2(16, 13), 800, new Cost(200), false, rifleman, sovMG, sovAT);
            var sovMotor = MakeBuilding("SovietMotorPool", "War Factory", Faction.USSR, new Vector2(20, 16), 1000, new Cost(500), false, t34, kv1, sovScout, su85, zis3, katyusha, zsu, m30);
            var sovDepot = MakeBuilding("SovietDepot", "Supply Depot", Faction.USSR, new Vector2(14, 12), 700, new Cost(300), false, sovTruck);
            var sovHouse = MakeBuilding("SovietHouse", "House", Faction.USSR, new Vector2(9, 8), 350, new Cost(150), false);
            var sovPlant = MakeBuilding("SovietPlant", "Processing Plant", Faction.USSR, new Vector2(15, 13), 800, new Cost(400), false);
            var gerHQ = MakeBuilding("GermanHQ", "Reichstag", Faction.Germany, new Vector2(15, 14), 2000, new Cost(0), true, gerDozer);
            var gerBarracks = MakeBuilding("GermanBarracks", "Barracks", Faction.Germany, new Vector2(16, 13), 800, new Cost(200), false, grenadier, gerMG, gerAT);
            var gerMotor = MakeBuilding("GermanMotorPool", "War Factory", Faction.Germany, new Vector2(20, 16), 1000, new Cost(500), false, panzer, pz4, gerScout, stug, pak40, nebel, wirbel, lefh);
            var gerDepot = MakeBuilding("GermanDepot", "Supply Depot", Faction.Germany, new Vector2(14, 12), 700, new Cost(300), false, gerTruck);
            var gerHouse = MakeBuilding("GermanHouse", "House", Faction.Germany, new Vector2(9, 8), 350, new Cost(150), false);
            var gerPlant = MakeBuilding("GermanPlant", "Processing Plant", Faction.Germany, new Vector2(15, 13), 800, new Cost(400), false);
            var sovAirfield = MakeBuilding("SovietAirfield", "Airfield", Faction.USSR, new Vector2(Airfield.Width, Airfield.Depth), 1400, new Cost(700), false, yak, il2);
            var gerAirfield = MakeBuilding("GermanAirfield", "Airfield", Faction.Germany, new Vector2(Airfield.Width, Airfield.Depth), 1400, new Cost(700), false, bf109, stuka);
            foreach (var bd in new[] { sovAirfield, gerAirfield }) { bd.buildTime = 40f; bd.maxCount = 2; bd.aircraftSlots = 4; }
            var sovBunker = MakeBunker("SovietBunker", Faction.USSR);
            var gerBunker = MakeBunker("GermanBunker", Faction.Germany);
            foreach (var bd in new[] { sovBarracks, gerBarracks }) { bd.repairRadius = 10f; bd.healsInfantry = true; }
            foreach (var bd in new[] { sovMotor, gerMotor }) { bd.repairRadius = 10f; bd.repairsVehicles = true; }

            // static defences: their guns are UnitData too, but never spawned
            var sovMGNest = MakeDefence("SovietMGNest", "MG Nest", Faction.USSR, 900, new Cost(200),
                MakeWeapon("SovietMGNestGun", Faction.USSR, DamageType.SmallArms, 8f, 0.18f, 28f, d => { d.canHitAir = true; d.description = "Maxim machine gun: cuts down infantry."; }));
            var gerMGNest = MakeDefence("GermanMGNest", "MG Nest", Faction.Germany, 900, new Cost(200),
                MakeWeapon("GermanMGNestGun", Faction.Germany, DamageType.SmallArms, 8f, 0.17f, 28f, d => { d.canHitAir = true; d.description = "MG 42: cuts down infantry."; }));
            var sovATNest = MakeDefence("SovietATGun", "AT Gun Position", Faction.USSR, 900, new Cost(350),
                MakeWeapon("SovietATNestGun", Faction.USSR, DamageType.AntiTank, 70f, 3f, 40f, d => d.description = "Dug-in gun: stops tanks."));
            var gerATNest = MakeDefence("GermanATGun", "AT Gun Position", Faction.Germany, 900, new Cost(350),
                MakeWeapon("GermanATNestGun", Faction.Germany, DamageType.AntiTank, 75f, 3.2f, 40f, d => d.description = "Dug-in gun: stops tanks."));
            var sovFlakNest = MakeDefence("SovietFlakGun", "Flak Position", Faction.USSR, 800, new Cost(350),
                MakeWeapon("SovietFlakNestGun", Faction.USSR, DamageType.Flak, 18f, 0.34f, 28f, d => { d.canHitAir = true; d.antiAir = true; d.airRange = 48f; d.description = "Shoots down aircraft."; }));
            var gerFlakNest = MakeDefence("GermanFlakGun", "Flak Position", Faction.Germany, 800, new Cost(350),
                MakeWeapon("GermanFlakNestGun", Faction.Germany, DamageType.Flak, 14f, 0.26f, 28f, d => { d.canHitAir = true; d.antiAir = true; d.airRange = 48f; d.description = "Shoots down aircraft."; }));
            foreach (var hqData in new[] { sovHQ, gerHQ }) { hqData.buildTime = 0f; hqData.dollarsPerSecond = 1.6f; }
            foreach (var bd in new[] { sovBarracks, gerBarracks }) bd.buildTime = 20f;
            foreach (var bd in new[] { sovMotor, gerMotor }) bd.buildTime = 30f;
            foreach (var bd in new[] { sovDepot, gerDepot }) { bd.buildTime = 15f; bd.isDropOff = true; }
            sovDepot.freeUnit = sovTruck; gerDepot.freeUnit = gerTruck;
            foreach (var bd in new[] { sovHouse, gerHouse }) { bd.buildTime = 10f; bd.dollarsPerSecond = 0.7f; bd.maxCount = 8; }
            foreach (var bd in new[] { sovPlant, gerPlant }) { bd.buildTime = 25f; bd.dollarsPerSecond = 2.5f; bd.deliveryBonus = 0.25f; bd.maxCount = 2; }

            var units = new[] { rifleman, grenadier, t34, panzer, sovTruck, gerTruck, sovDozer, gerDozer,
                                sovMG, gerMG, sovAT, gerAT, sovScout, gerScout, kv1, pz4, su85, stug, zis3, pak40, katyusha, nebel, yak, bf109, il2, stuka,
                                zsu, wirbel, m30, lefh };
            var buildings = new[] { sovHQ, sovHouse, sovDepot, sovBarracks, sovMotor, sovPlant, sovAirfield, sovBunker, sovMGNest, sovATNest, sovFlakNest, gerHQ, gerHouse, gerDepot, gerBarracks, gerMotor, gerPlant, gerAirfield, gerBunker, gerMGNest, gerATNest, gerFlakNest };
            foreach (var bd in buildings) EditorUtility.SetDirty(bd);

            IconBaker.Bake(units, buildings);
            var pilePrefabs = new[] { BuildPilePrefab(0), BuildPilePrefab(1), BuildPilePrefab(2) };

            // Opening a new scene unloads assets nothing references yet, which would null these variables.
            var keep = new System.Collections.Generic.List<Object> { matTeam0, matTeam1, unlitTeam0, unlitTeam1, unlitNeutral, pilePrefabs[0], pilePrefabs[1], pilePrefabs[2] };
            keep.AddRange(units);
            keep.AddRange(buildings);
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
            mainCam.transform.localPosition = new Vector3(0f, 74f, -68f);     // default zoom: ~48 deg
            mainCam.transform.localRotation = Quaternion.Euler(48f, 0f, 0f);
            mainCam.fieldOfView = 32f;
            var rts = new SerializedObject(rig.AddComponent<RTSCamera>());
            rts.FindProperty("pitch").floatValue = 48f;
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
            SetObjArray(hso.FindProperty("buildMenu"), System.Array.ConvertAll(buildings, b => (Object)b));
            hso.FindProperty("selection").objectReferenceValue = sel;
            hso.ApplyModifiedPropertiesWithoutUndo();

            // AI opponent (team 1 = Soviet Union)
            var ai = new GameObject("AIPlayer").AddComponent<AIPlayer>();
            var aso = new SerializedObject(ai);
            aso.FindProperty("barracks").objectReferenceValue = sovBarracks;
            aso.FindProperty("motorPool").objectReferenceValue = sovMotor;
            aso.FindProperty("supplyDepot").objectReferenceValue = sovDepot;
            aso.FindProperty("house").objectReferenceValue = sovHouse;
            aso.FindProperty("plant").objectReferenceValue = sovPlant;
            aso.FindProperty("airfield").objectReferenceValue = sovAirfield;
            aso.FindProperty("mgNest").objectReferenceValue = sovMGNest;
            aso.FindProperty("atGun").objectReferenceValue = sovATNest;
            aso.FindProperty("flakGun").objectReferenceValue = sovFlakNest;
            aso.ApplyModifiedPropertiesWithoutUndo();

            // Commander abilities, weather and ambient sound
            var abilities = new GameObject("Abilities").AddComponent<Abilities>();
            var abso = new SerializedObject(abilities);
            abso.FindProperty("cam").objectReferenceValue = mainCam;
            abso.FindProperty("groundMask").intValue = 1 << groundLayer;
            SetObjArray(abso.FindProperty("reinforcements"), grenadier, rifleman);
            abso.ApplyModifiedPropertiesWithoutUndo();
            new GameObject("Ambience").AddComponent<Ambience>();
            new GameObject("MapSnow").AddComponent<MapSnow>().amount = map.snow;
            if (map.weather != null)
            {
                var weather = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Resources/Fx/{map.weather}.prefab");
                if (weather != null) PrefabUtility.InstantiatePrefab(weather, rig.transform);
            }

            // Fog of war
            var fog = new GameObject("FogOfWar").AddComponent<FogOfWar>();
            var fso = new SerializedObject(fog);
            fso.FindProperty("fogMaterial").objectReferenceValue = GetMat("Fog", Color.white, unlit: true, transparent: true);
            fso.FindProperty("exploredAlpha").floatValue = 0.45f; fso.FindProperty("unexploredAlpha").floatValue = 0.74f;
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
            SetNation(nations.GetArrayElementAtIndex(0), Faction.Germany, gerHQ, gerBarracks, gerMotor, gerDepot, gerHouse, gerPlant, grenadier, panzer, gerDozer, matTeam0, unlitTeam0);
            nations.GetArrayElementAtIndex(0).FindPropertyRelative("airfield").objectReferenceValue = gerAirfield;
            SetDefences(nations.GetArrayElementAtIndex(0), gerMGNest, gerATNest, gerFlakNest);
            SetNation(nations.GetArrayElementAtIndex(1), Faction.USSR, sovHQ, sovBarracks, sovMotor, sovDepot, sovHouse, sovPlant, rifleman, t34, sovDozer, matTeam1, unlitTeam1);
            nations.GetArrayElementAtIndex(1).FindPropertyRelative("airfield").objectReferenceValue = sovAirfield;
            SetDefences(nations.GetArrayElementAtIndex(1), sovMGNest, sovATNest, sovFlakNest);
            mso.FindProperty("context").objectReferenceValue = ctx;
            mso.FindProperty("ai").objectReferenceValue = ai;
            mso.FindProperty("abilities").objectReferenceValue = abilities;
            mso.FindProperty("playerHq").vector3Value = MapBuilder.PlayerHq;
            mso.FindProperty("enemyHq").vector3Value = MapBuilder.EnemyHq;
            mso.FindProperty("playerArmy").vector3Value = new Vector3(0f, 0f, -52f);
            mso.FindProperty("enemyArmy").vector3Value = new Vector3(0f, 0f, 62f);
            mso.ApplyModifiedPropertiesWithoutUndo();

            // Supply piles
            var piles = new GameObject("Supplies").transform;
            int pileIndex = 0;
            foreach (var def in map.supplies)
            {
                int pv = pileIndex++ % 3;
                var pile = (GameObject)PrefabUtility.InstantiatePrefab(pilePrefabs[pv], piles);
                pile.transform.rotation = Quaternion.Euler(0f, 57f * pileIndex % 360f, 0f);
                pile.name = "Supplies_" + def.name.Replace(" ", "");
                var pos = def.pos;
                if (Terrain.activeTerrain != null) pos.y = Terrain.activeTerrain.SampleHeight(pos) + Terrain.activeTerrain.transform.position.y;   // the terrain object sits at -Lift: SampleHeight alone left piles floating 3 m up
                pile.transform.position = pos;
                pile.GetComponent<SupplyPile>().capacity = def.amount;
            }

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
                              BuildingData depot, BuildingData house, BuildingData plant, UnitData infantry, UnitData tank, UnitData dozer,
                              Material paint, Material unlit)
        {
            p.FindPropertyRelative("faction").enumValueIndex = (int)faction;
            p.FindPropertyRelative("hq").objectReferenceValue = hq;
            p.FindPropertyRelative("barracks").objectReferenceValue = barracks;
            p.FindPropertyRelative("motorPool").objectReferenceValue = motorPool;
            p.FindPropertyRelative("supplyDepot").objectReferenceValue = depot;
            p.FindPropertyRelative("house").objectReferenceValue = house;
            p.FindPropertyRelative("plant").objectReferenceValue = plant;
            p.FindPropertyRelative("infantry").objectReferenceValue = infantry;
            p.FindPropertyRelative("tank").objectReferenceValue = tank;
            p.FindPropertyRelative("dozer").objectReferenceValue = dozer;
            p.FindPropertyRelative("paint").objectReferenceValue = paint;
            p.FindPropertyRelative("unlit").objectReferenceValue = unlit;
        }

        static void SetDefences(SerializedProperty p, BuildingData mg, BuildingData at, BuildingData flak)
        {
            p.FindPropertyRelative("mgNest").objectReferenceValue = mg;
            p.FindPropertyRelative("atGun").objectReferenceValue = at;
            p.FindPropertyRelative("flakGun").objectReferenceValue = flak;
        }

        /// <summary>The gun of a static defence: a UnitData that only carries weapon stats.</summary>
        static UnitData MakeWeapon(string id, Faction faction, DamageType type, float damage, float interval, float range, System.Action<UnitData> extra)
        {
            const string dir = "Assets/_Project/Data/Weapons";
            System.IO.Directory.CreateDirectory(dir);
            var data = AssetDatabase.LoadAssetAtPath<UnitData>($"{dir}/{id}.asset");
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<UnitData>();
                AssetDatabase.CreateAsset(data, $"{dir}/{id}.asset");
            }
            data.displayName = id; data.faction = faction;
            data.damageType = type; data.damage = damage; data.attackInterval = interval; data.attackRange = range;
            data.canHitAir = false; data.antiAir = false; data.airRange = 0f; data.splashRadius = 0f; data.description = "";
            extra?.Invoke(data);
            EditorUtility.SetDirty(data);
            return data;
        }

        static BuildingData MakeDefence(string id, string displayName, Faction faction, float hp, Cost cost, UnitData weapon)
        {
            var data = MakeBuilding(id, displayName, faction, new Vector2(6, 6), hp, cost, false);
            data.buildTime = 14f; data.maxCount = 6; data.weapon = weapon;
            data.visionRange = Mathf.Max(32f, Mathf.Max(weapon.attackRange, weapon.airRange) + 2f);
            string path = $"{BuildingPrefabDir}/{id}.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            var gun = root.GetComponent<Emplacement>() ?? root.AddComponent<Emplacement>();
            var so = new SerializedObject(gun);
            so.FindProperty("tracerMaterial").objectReferenceValue = GetMat("Tracer", new Color(1f, 0.85f, 0.3f), unlit: true);
            so.ApplyModifiedPropertiesWithoutUndo();
            data.prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
            EditorUtility.SetDirty(data);
            return data;
        }

        static GameObject BuildPilePrefab(int variant)
        {
            string pname = variant == 0 ? "SupplyPile" : "SupplyPile" + "ABC"[variant];
            var root = new GameObject(pname);
            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);
            var model = FindModel("Props", "SupplyPile" + "ABC"[variant]);
            if (model != null) AttachModel(visual.gameObject, model, out _);
            else
            {
                var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
                box.transform.SetParent(visual, false);
                box.transform.localPosition = new Vector3(0f, 1f, 0f);
                box.transform.localScale = new Vector3(5f, 2f, 5f);
                box.GetComponent<MeshRenderer>().sharedMaterial = GetMat("SupplyCrate", new Color(0.8f, 0.7f, 0.25f));
            }
            var obstacle = root.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.center = new Vector3(0f, 1f, 0f);
            obstacle.size = new Vector3(SupplyPile.Radius * 1.6f, 2f, SupplyPile.Radius * 1.6f);
            obstacle.carving = true;
            var pile = root.AddComponent<SupplyPile>();
            var so = new SerializedObject(pile);
            so.FindProperty("visual").objectReferenceValue = visual;
            so.ApplyModifiedPropertiesWithoutUndo();
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"Assets/_Project/Prefabs/Buildings/{pname}.prefab");
            Object.DestroyImmediate(root);
            return prefab;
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
                                 float cargo = 0f, bool builder = false, System.Action<UnitData> extra = null)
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
            data.cargo = cargo; data.isBuilder = builder;
            data.minRange = 0f; data.splashRadius = 0f; data.salvo = 1; data.canHitAir = false; data.heavyGun = false;
            data.turnSpeed = 0f; data.setupTime = 0f; data.isAircraft = false; data.ammo = 0; data.description = "";
            data.antiAir = false; data.airRange = 0f;
            extra?.Invoke(data);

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
        const float HqScale = 1f;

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

            if ((b.min.y < -0.1f && !model.name.EndsWith("Airfield")) || b.min.y > 0.3f)
                Debug.LogWarning($"Model '{model.name}': bottom is at y={b.min.y:0.00}. Put the pivot at the ground, centred under the model.");

            var box = inst.AddComponent<BoxCollider>();
            box.center = b.center / scale; // the collider is in the model's local space
            box.size = b.size / scale;
            return b.max.y;
        }

        /// <summary>One box over the whole field would swallow clicks on the parked planes: a thin pad, the hangar and the hut instead.
        /// Positions are in game space (see Buildings/Airfield.cs for the ground plan).</summary>
        static void AirfieldColliders(Transform model)
        {
            Object.DestroyImmediate(model.GetComponent<BoxCollider>());
            var solid = new GameObject("Colliders").transform;
            solid.SetParent(model.parent, false);
            void Box(Vector3 centre, Vector3 size)
            {
                var c = solid.gameObject.AddComponent<BoxCollider>();
                c.center = centre; c.size = size;
            }
            Box(new Vector3(0f, -0.1f, 0f), new Vector3(Airfield.Width, 0.45f, Airfield.Depth));
            foreach (float x in Airfield.SlotX) Box(new Vector3(x, 1.85f, -14.2f), new Vector3(9.4f, 3.7f, 6.4f));   // hangars
            Box(new Vector3(-24.3f, 3f, -14.6f), new Vector3(4.6f, 6f, 4.4f));                                     // control tower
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
                float visualScale = bodyType == Body.Infantry ? 2.0f : bodyType == Body.Plane ? 0.85f : 1.25f;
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
            else if (bodyType == Body.Truck || bodyType == Body.Dozer)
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
            if (bodyType != Body.Plane)   // planes fly themselves
            {
                var agent = root.AddComponent<NavMeshAgent>();
                agent.acceleration = 20f;
                agent.angularSpeed = 360f;
                agent.radius = data.radius;
                agent.height = height;
                root.AddComponent<UnitMover>();
            }
            root.AddComponent<Selectable>();
            root.AddComponent<Health>();
            root.AddComponent<Targetable>();
            var unit = root.AddComponent<Unit>();
            if (data.isBuilder) root.AddComponent<Builder>();
            if (data.IsSupplyTruck) root.AddComponent<SupplyHauler>();
            UnitCombat combat = bodyType == Body.Plane ? root.AddComponent<Aircraft>() : root.AddComponent<UnitCombat>();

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

        /// <summary>A bunker: a small, tough building that infantry garrison and fight from.</summary>
        static BuildingData MakeBunker(string id, Faction faction)
        {
            var data = MakeBuilding(id, "Bunker", faction, new Vector2(8, 8), 1500, new Cost(250), false);
            data.buildTime = 15f; data.maxCount = 6; data.visionRange = 38f;
            string path = $"{BuildingPrefabDir}/{id}.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            var g = root.GetComponent<Garrison>() ?? root.AddComponent<Garrison>();
            var so = new SerializedObject(g);
            so.FindProperty("capacity").intValue = 5;
            so.FindProperty("footprint").vector2Value = new Vector2(8, 8);
            so.ApplyModifiedPropertiesWithoutUndo();
            data.prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
            EditorUtility.SetDirty(data);
            return data;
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
            data.cost = cost; data.isHQ = isHQ; data.maxCount = 0; data.isDropOff = false; data.freeUnit = null;
            data.dollarsPerSecond = 0f; data.deliveryBonus = 0f; data.visionRange = isHQ ? 45f : 35f; data.produces = new System.Collections.Generic.List<UnitData>(produces);
            data.weapon = null; data.repairRadius = 0f; data.healsInfantry = false; data.repairsVehicles = false; data.aircraftSlots = 0;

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
                // HQ models were ~30 m wide (three tank lengths); 0.7 is the interim until the field-HQ replacement lands
                height = AttachModel(buildVisual.gameObject, buildingModel, out buildingTeamRenderers, isHQ ? HqScale : 1f);
                Weathering.ApplyToModel(buildVisual.Find("Model").gameObject);
                if (id.EndsWith("Airfield")) AirfieldColliders(buildVisual.Find("Model"));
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
            if (id.EndsWith("Airfield"))   // reaches down with the pad's earth skirt on uneven ground
            {
                obstacle.center = new Vector3(0f, height * 0.5f - 1f, 0f);
                obstacle.size = new Vector3(footprint.x, height + 2f, footprint.y);
            }

            root.AddComponent<Selectable>();
            root.AddComponent<Health>();
            root.AddComponent<Targetable>();
            var building = root.AddComponent<Building>();
            // airfields and gun positions have no stage models: they rise out of the ground
            if (buildingModel != null && !id.EndsWith("Airfield") && !id.EndsWith("Gun") && !id.EndsWith("Nest")) root.AddComponent<BuildingStates>();

            var rso = new SerializedObject(root.GetComponent<Selectable>());
            rso.FindProperty("selectionIndicator").objectReferenceValue = ring;
            rso.ApplyModifiedPropertiesWithoutUndo();

            var scaffold = isHQ ? null : MakeScaffold(root.transform, footprint, height);
            var bso = new SerializedObject(building);
            bso.FindProperty("scaffold").objectReferenceValue = scaffold;
            bso.FindProperty("height").floatValue = height;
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

        /// <summary>Timber scaffolding round a building site: posts, two tiers of rails and braces, planks to stand on.</summary>
        static GameObject MakeScaffold(Transform parent, Vector2 footprint, float height)
        {
            // a modelled scaffold (Tools/Blender/models/scaffold.py) for this footprint wins over the primitive one below
            var scaffoldModel = FindModel("Props", $"Scaffold_{Mathf.RoundToInt(footprint.x)}x{Mathf.RoundToInt(footprint.y)}");
            if (scaffoldModel != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(scaffoldModel, parent);
                inst.name = "Scaffold";
                inst.transform.localPosition = Vector3.zero;
                inst.transform.localRotation = Quaternion.identity;
                inst.transform.localScale = new Vector3(1f, Mathf.Clamp(height * 0.85f, 2.6f, 5.5f) / 4.4f, 1f); // the model's top deck is 4.4 m up
                inst.SetActive(false);
                return inst;
            }
            var wood = GetMat("ScaffoldWood", new Color(0.48f, 0.34f, 0.18f));
            var plank = GetMat("ScaffoldPlank", new Color(0.66f, 0.52f, 0.3f));
            var root = new GameObject("Scaffold").transform;
            root.SetParent(parent, false);

            void Beam(Vector3 a, Vector3 b, float thick, Material mat)
            {
                var beam = GameObject.CreatePrimitive(PrimitiveType.Cube);
                beam.name = "Beam";
                Object.DestroyImmediate(beam.GetComponent<Collider>());
                beam.transform.SetParent(root, false);
                beam.transform.localPosition = (a + b) * 0.5f;
                beam.transform.localRotation = Quaternion.LookRotation(b - a);
                beam.transform.localScale = new Vector3(thick, thick, (b - a).magnitude);
                beam.GetComponent<MeshRenderer>().sharedMaterial = mat;
            }

            float hx = footprint.x * 0.5f, hz = footprint.y * 0.5f;
            float top = Mathf.Clamp(height * 0.85f, 2.6f, 5.5f);
            var corners = new[] { new Vector3(-hx, 0f, -hz), new Vector3(hx, 0f, -hz), new Vector3(hx, 0f, hz), new Vector3(-hx, 0f, hz) };
            for (int side = 0; side < 4; side++)
            {
                Vector3 a = corners[side], b = corners[(side + 1) % 4];
                int bays = Mathf.Max(2, Mathf.RoundToInt((b - a).magnitude / 3f));
                for (int i = 0; i < bays; i++)
                {
                    Vector3 p = Vector3.Lerp(a, b, i / (float)bays), q = Vector3.Lerp(a, b, (i + 1) / (float)bays);
                    Beam(p + Vector3.down * 0.5f, p + Vector3.up * (top + 0.5f), 0.18f, wood);
                    foreach (float y in new[] { top * 0.5f, top })
                    {
                        Beam(p + Vector3.up * y, q + Vector3.up * y, 0.13f, wood);
                        var inward = -new Vector3(p.x + q.x, 0f, p.z + q.z).normalized * 0.3f;
                        Beam(p + inward + Vector3.up * (y + 0.09f), q + inward + Vector3.up * (y + 0.09f), 0.09f, plank);
                        Beam(p + inward * 1.8f + Vector3.up * (y + 0.09f), q + inward * 1.8f + Vector3.up * (y + 0.09f), 0.09f, plank);
                    }
                    if (i % 2 == side % 2) Beam(p, q + Vector3.up * top * 0.5f, 0.1f, wood);
                    else Beam(p + Vector3.up * top * 0.5f, q + Vector3.up * top, 0.1f, wood);
                }
            }
            root.gameObject.SetActive(false);
            return root.gameObject;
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
