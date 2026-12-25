#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering.Universal;
using YellowFront.AI;
using YellowFront.Buildings;
using YellowFront.Economy;
using YellowFront.Units;

namespace YellowFront.Core
{
    /// <summary>
    /// Editor-only in-game checks for the unit roster. Enter Play mode on a skirmish map, then call
    /// ExpansionTest.Run("features"), Run("units"), Run("match") or Run("show"). Results go to Logs/ExpansionTest_*.txt.
    /// </summary>
    public class ExpansionTest : MonoBehaviour
    {
        readonly List<string> report = new();
        readonly List<string> errors = new();
        string mode;
        int passed, failed;

        public static void Run(string mode)
        {
            var t = new GameObject("ExpansionTest").AddComponent<ExpansionTest>();
            t.mode = mode;
        }

        void OnLog(string msg, string stack, LogType type)
        {
            if (type is LogType.Error or LogType.Exception or LogType.Assert) errors.Add(msg + "\n" + stack);
        }

        IEnumerator Start()
        {
            Application.runInBackground = true;
            Application.logMessageReceived += OnLog;
            yield return new WaitForSecondsRealtime(1f);
            if (mode == "units") yield return Units();
            else if (mode == "match") yield return Match();
            else if (mode == "show") yield return Show();
            else if (mode == "features") yield return Features();
            Application.logMessageReceived -= OnLog;
            report.Add($"\nPASSED {passed}  FAILED {failed}  ERRORS {errors.Count}");
            report.AddRange(errors.Distinct().Take(15));
            File.WriteAllLines($"Logs/ExpansionTest_{mode}.txt", report);
            Time.timeScale = 1f;
            Debug.Log("ExpansionTest done: " + mode);
        }

        void Check(string name, bool ok, string detail = "")
        {
            if (ok) passed++; else failed++;
            report.Add($"{(ok ? "PASS" : "FAIL")}  {name}  {detail}");
            File.WriteAllLines($"Logs/ExpansionTest_{mode}.txt", report);
        }

        static UnitData U(string id) => AssetDatabase.LoadAssetAtPath<UnitData>($"Assets/_Project/Data/Units/{id}.asset");
        static BuildingData B(string id) => AssetDatabase.LoadAssetAtPath<BuildingData>($"Assets/_Project/Data/Buildings/{id}.asset");

        static void Clear()
        {
            foreach (var u in Unit.All.ToArray()) Destroy(u.gameObject);
            foreach (var w in FindObjectsByType<Shellfire>()) Destroy(w.gameObject);
        }

        static Vector3 Ground(Vector3 p) { p.y = Building.GroundHeight(p); return p; }

        /// <summary>A stretch of open, walkable ground long enough for artillery.</summary>
        static Vector3 Arena()
        {
            for (int r = 0; r <= 90; r += 10)
                for (int a = 0; a < 360; a += 30)
                {
                    var p = new Vector3(Mathf.Cos(a * Mathf.Deg2Rad), 0f, Mathf.Sin(a * Mathf.Deg2Rad)) * r;
                    bool ok = true;
                    for (int d = -6; d <= 48 && ok; d += 6)
                        ok = NavMesh.SamplePosition(Ground(p + Vector3.forward * d), out _, 1.5f, NavMesh.AllAreas);
                    if (ok && MapGrid.Instance.HasLineOfSight(Ground(p), Ground(p + Vector3.forward * 45f))) return p;
                }
            return Vector3.zero;
        }

        static Unit Spawn(UnitData d, int team, Vector3 at, float yaw = 0f) => UnitSpawner.Spawn(d, team, Ground(at), Quaternion.Euler(0f, yaw, 0f));
        static void Dummy(Unit u) { u.GetComponent<UnitCombat>().enabled = false; }

        IEnumerator Wait(float seconds) { yield return new WaitForSeconds(seconds); }

        IEnumerator Until(System.Func<bool> done, float limit)
        {
            float end = Time.time + limit;
            while (!done() && Time.time < end) yield return null;
        }

        IEnumerator Units()
        {
            var ai = FindAnyObjectByType<AIPlayer>();
            if (ai != null) ai.enabled = false;
            Time.timeScale = 4f;
            Clear();
            foreach (var b in Building.All.ToArray()) if (!b.Data.isHQ) Destroy(b.gameObject);
            yield return null;
            var at = Arena();
            report.Add($"arena {at}");

            string[] german = { "GermanGrenadier", "GermanMG", "GermanAT", "GermanScout", "GermanPanzerIV", "GermanPz4", "GermanStuG", "GermanPak40", "GermanNebelwerfer" };
            string[] soviet = { "SovietRifleman", "SovietMG", "SovietAT", "SovietScout", "SovietT34", "SovietKV1", "SovietSU85", "SovietZiS3", "SovietKatyusha" };

            // every ground unit hurts the kind of enemy it is meant for
            for (int team = 0; team < 2; team++)
                foreach (var id in team == 0 ? german : soviet)
                {
                    Clear(); yield return null;
                    var data = U(id);
                    bool anti = data.damageType == DamageType.AntiTank;
                    var foe = U(anti ? (team == 0 ? "SovietT34" : "GermanPz4") : (team == 0 ? "SovietRifleman" : "GermanGrenadier"));
                    float dist = data.minRange > 0f ? 34f : data.attackRange * 0.7f;
                    var shooter = Spawn(data, team, at);
                    var targets = new List<Unit>();
                    for (int i = 0; i < (data.splashRadius > 0f ? 5 : 1); i++)
                        targets.Add(Spawn(foe, 1 - team, at + new Vector3((i - 2) * (data.splashRadius > 0f ? 2f : 0f), 0f, dist)));
                    foreach (var t in targets) Dummy(t);
                    // the artillery's spotter
                    var spotter = data.splashRadius > 0f ? Spawn(U(team == 0 ? "GermanDozer" : "SovietDozer"), team, at + new Vector3(8f, 0f, dist - 6f)) : null;
                    yield return null;
                    shooter.GetComponent<UnitCombat>().OrderAttack(targets[targets.Count / 2].GetComponent<Targetable>());
                    float start = Time.time;
                    float Lost() => targets.Sum(t => t == null ? foe.maxHealth : t.Health.Max - t.Health.Current);
                    yield return Until(() => Lost() > 0f, 16f);
                    Check($"{id} fires and damages {foe.name}", Lost() > 0f, $"first hit after {Time.time - start:0.0}s, {Lost():0} damage");
                    var model = shooter.transform.Find("Model");
                    if (model == null) Check($"{id} has a model", false);
                }

            // a fixed gun turns its hull to aim at something behind it
            foreach (var id in new[] { "GermanStuG", "SovietSU85", "GermanPak40" })
            {
                Clear(); yield return null;
                int team = id.StartsWith("German") ? 0 : 1;
                var gun = Spawn(U(id), team, at + Vector3.forward * 20f);
                var foe = Spawn(U(team == 0 ? "SovietT34" : "GermanPz4"), 1 - team, at);
                Dummy(foe);
                yield return Until(() => foe.Health.Current < foe.Health.Max, 15f);
                float off = Vector3.Angle(gun.transform.forward, foe.transform.position - gun.transform.position);
                Check($"{id} turns its hull before firing", foe.Health.Current < foe.Health.Max && off < 8f, $"off by {off:0} deg");
            }

            // artillery: too close
            foreach (var id in new[] { "GermanNebelwerfer", "SovietKatyusha" })
            {
                Clear(); yield return null;
                int team = id.StartsWith("German") ? 0 : 1;
                var gun = Spawn(U(id), team, at + Vector3.forward * 12f);
                var foe = Spawn(U(team == 0 ? "SovietRifleman" : "GermanGrenadier"), 1 - team, at + Vector3.forward * 22f);
                Dummy(foe);
                yield return Wait(4f);
                Check($"{id} does not auto-fire inside minimum range", foe.Health.Current >= foe.Health.Max);
                gun.GetComponent<UnitCombat>().OrderAttack(foe.GetComponent<Targetable>());
                yield return Wait(5f);
                float d = Vector3.Distance(gun.transform.position, foe.transform.position);
                Check($"{id} backs off on a direct order", d > 13f, $"distance {d:0}");
            }

            // ---------- aircraft ----------
            Clear(); yield return null;
            var bases = new Building[2];
            bases[0] = Building.Spawn(B("GermanAirfield"), 0, new Vector3(-30f, 0f, -90f), false);
            bases[1] = Building.Spawn(B("SovietAirfield"), 1, new Vector3(30f, 0f, 90f), false);
            EconomyManager.Instance.Refund(0, new Cost(20000));
            EconomyManager.Instance.Refund(1, new Cost(20000));
            yield return null;
            int queued = 0;
            for (int i = 0; i < 6; i++) if (bases[0].Enqueue(U(i % 2 == 0 ? "GermanBf109" : "GermanStuka"))) queued++;
            Check("airfield takes only 4 planes", queued == 4, $"queued {queued}");
            yield return Until(() => bases[0].Queue.Count == 0, 90f);
            var planes = Unit.All.Where(u => u.Data.isAircraft && u.Team == 0).Select(u => u.GetComponent<Aircraft>()).ToList();
            Check("4 planes parked", planes.Count == 4 && planes.All(p => !p.Airborne));
            Check("planes on separate spots", planes.Count == 4 && planes.SelectMany(a => planes.Where(b => b != a), (a, b) => Vector3.Distance(a.transform.position, b.transform.position)).All(d => d > 4f));
            foreach (var p in planes)
            {
                bool hasProp = p.GetComponentsInChildren<Transform>(true).Any(t => t.name == "prop");
                if (!hasProp) Check(p.name + " has a propeller node", false);
            }

            yield return Wait(1f);
            var cam = Camera.main;
            foreach (var p in planes)
            {
                var eye = p.transform.position + new Vector3(0f, 45f, -40f);
                bool hit = Physics.Raycast(eye, p.transform.position + Vector3.up * 1.2f - eye, out var h, 200f);
                Check($"click on {p.GetComponent<Unit>().Data.name} at {bases[0].transform.InverseTransformPoint(p.transform.position)} selects the plane", hit && h.collider.GetComponentInParent<Unit>() == p.GetComponent<Unit>(), hit ? h.collider.transform.root.name : "nothing");
            }
            var placer = FindAnyObjectByType<BuildPlacer>();
            foreach (var hq in Building.All.Where(b => b.Data.isHQ).ToArray())
            {
                int spots = 0;
                var data = B(hq.Team == 0 ? "GermanAirfield" : "SovietAirfield");
                for (int x = -60; x <= 60; x += 6)
                    for (int z = -60; z <= 60; z += 6)
                        if (placer.IsValid(data, Ground(hq.transform.position + new Vector3(x, 0f, z)), hq.Team, out _)) spots++;
                Check($"team {hq.Team} has level room for an airfield near its HQ", spots >= 5, $"{spots} of 441 sample spots");
            }
            foreach (var p in planes) Destroy(p.gameObject);
            yield return null;
            foreach (var id in new[] { "GermanStuka", "SovietIl2", "GermanBf109", "SovietYak3" })
            {
                Clear(); yield return null;
                int team = id.StartsWith("German") ? 0 : 1;
                bases[team].Enqueue(U(id));
                yield return Until(() => bases[team].Queue.Count == 0, 30f);
                yield return null;
                var unit = Unit.All.FirstOrDefault(u => u.Data.name == id);
                if (unit == null) { Check(id + " is produced", false); continue; }
                var plane = unit.GetComponent<Aircraft>();
                Vector3 pad = unit.transform.position;
                var foe = Spawn(U(team == 0 ? "SovietRifleman" : "GermanGrenadier"), 1 - team, at);
                Dummy(foe);
                foe.Health.Init(5000f);
                plane.OrderAttack(foe.GetComponent<Targetable>());
                yield return Until(() => unit.transform.position.y - Building.GroundHeight(unit.transform.position) > 8f, 30f);
                Check($"{id} takes off", plane.Airborne, $"height {unit.transform.position.y - Building.GroundHeight(unit.transform.position):0}");
                yield return Until(() => foe.Health.Current < foe.Health.Max, 30f);
                Check($"{id} hits a ground target", foe.Health.Current < foe.Health.Max, $"{foe.Health.Max - foe.Health.Current:0} damage, ammo left {plane.Ammo}");
                yield return Until(() => !plane.Airborne && plane.Ammo >= unit.Data.ammo, 200f);
                float off = Vector3.Distance(unit.transform.position, pad);
                Check($"{id} empties, lands on its spot and rearms", !plane.Airborne && plane.Ammo >= unit.Data.ammo && off < 1f, $"ammo {plane.Ammo}/{unit.Data.ammo}, {off:0.0} m from spot, airborne {plane.Airborne}");
            }

            // ---------- anti-air ----------
            Clear(); yield return null;
            bases[1].Enqueue(U("SovietIl2"));
            yield return Until(() => bases[1].Queue.Count == 0, 30f);
            yield return null;
            var bandit = Unit.All.First(u => u.Data.name == "SovietIl2");
            bandit.Health.Init(100000f);
            var bp = bandit.GetComponent<Aircraft>();
            bp.OrderMove(Ground(at));
            yield return Wait(8f);
            var target = bandit.GetComponent<Targetable>();
            Check("flying plane counts as airborne", target.Airborne && target.Armor == ArmorType.Aircraft);
            foreach (var (id, can) in new[] { ("GermanGrenadier", false), ("GermanPanzerIV", false), ("GermanAT", false), ("GermanNebelwerfer", false), ("GermanMG", true), ("GermanScout", true) })
            {
                foreach (var u in Unit.All.ToArray()) if (u.Team == 0) Destroy(u.gameObject);
                yield return null;
                var g = Spawn(U(id), 0, at);
                g.Health.Init(100000f);   // the plane shoots back; this check is only about what the gun can reach
                bandit.Health.Heal(100000f);
                bp.OrderMove(Ground(at));
                // measure only once the plane is really overhead, not while it is off rearming
                yield return Until(() =>
                {
                    if (bp.IsIdle) bp.OrderMove(Ground(at));   // it goes home when its rockets are gone: send it out again
                    return bp.StateName == "Flying" && Vector3.Distance(Ground(bandit.transform.position), Ground(at)) < 30f;
                }, 90f);
                float before = bandit.Health.Current;
                var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
                var holder = typeof(Building).GetField("onRunway", flags).GetValue(bases[1]) as Aircraft;
                string start = $"start {bp.StateName}, ammo {bp.Ammo}, mission {typeof(Aircraft).GetField("mission", flags).GetValue(bp)}, runway {(holder == null ? "free" : holder == bp ? "his" : "other " + holder.name + " " + holder.StateName)}";
                float closest = float.MaxValue;
                string states = "";
                for (int k = 0; k < 28; k++)
                {
                    yield return Wait(0.5f);
                    if (k % 8 == 7) bp.OrderMove(Ground(at));
                    var off = bandit.transform.position - g.transform.position; off.y = 0f;
                    closest = Mathf.Min(closest, off.magnitude);
                    if (!states.Contains(bp.StateName)) states += bp.StateName + " ";
                }
                bool hit = bandit.Health.Current < before - 0.1f;
                Check($"{id} {(can ? "can" : "cannot")} hit a plane", hit == can, $"{before - bandit.Health.Current:0} damage, plane came within {closest:0} m ({states.Trim()}), gun moved {Vector3.Distance(g.transform.position, at):0} m, {start}");
            }

            // ---------- fighters ----------
            Clear(); yield return null;
            bases[0].Enqueue(U("GermanBf109"));
            yield return Until(() => bases[0].Queue.Count == 0, 30f);
            bases[1].Enqueue(U("SovietIl2"));
            yield return Until(() => bases[1].Queue.Count == 0, 30f);
            yield return null;
            var fighter = Unit.All.First(u => u.Data.name == "GermanBf109").GetComponent<Aircraft>();
            var intruder = Unit.All.First(u => u.Data.name == "SovietIl2");
            float hp = intruder.Health.Current;
            intruder.GetComponent<Aircraft>().OrderMove(bases[0].transform.position + Vector3.forward * 30f);
            yield return Until(() => fighter.Airborne, 25f);
            Check("fighter scrambles at an intruder", fighter.Airborne);
            yield return Until(() => intruder == null || intruder.Health.Current < hp, 40f);
            Check("fighter hits the intruder", intruder == null || intruder.Health.Current < hp);
            for (int i = 0; i < 24 && intruder != null; i++)   // keep it in the air over the fighter's field
            {
                intruder.GetComponent<Aircraft>().OrderMove(bases[0].transform.position + Vector3.forward * 30f);
                yield return Until(() => intruder == null, 5f);
            }
            Check("intruder is shot down", intruder == null, intruder == null ? "" : $"health {intruder.Health.Current:0}");

            // ---------- losing the airfield ----------
            Clear(); yield return null;
            bases[0].Enqueue(U("GermanStuka"));
            yield return Until(() => bases[0].Queue.Count == 0, 30f);
            yield return null;
            var parked = Unit.All.First(u => u.Data.name == "GermanStuka");
            bases[0].Health.TakeDamage(1e6f, null);
            yield return Wait(2f);
            Check("parked plane is lost with its airfield", parked == null);
            bases[1].Enqueue(U("SovietYak3"));
            yield return Until(() => bases[1].Queue.Count == 0, 30f);
            yield return null;
            var orphan = Unit.All.First(u => u.Data.name == "SovietYak3");
            orphan.GetComponent<Aircraft>().OrderMove(Ground(at));
            yield return Wait(4f);
            bases[1].Health.TakeDamage(1e6f, null);
            yield return Until(() => orphan == null, 120f);
            Check("plane with nowhere to land goes down eventually", orphan == null);
        }

        /// <summary>Guard, rally, healing and repair, the runway, anti-aircraft, howitzers and static defences.</summary>
        IEnumerator Features()
        {
            var ai = FindAnyObjectByType<AIPlayer>();
            if (ai != null) ai.enabled = false;
            Time.timeScale = 4f;
            Clear();
            foreach (var b in Building.All.ToArray()) if (!b.Data.isHQ) Destroy(b.gameObject);
            yield return null;
            var at = Arena();
            report.Add($"arena {at}");
            EconomyManager.Instance.Refund(0, new Cost(30000));
            EconomyManager.Instance.Refund(1, new Cost(30000));

            // ---------- guard ----------
            var guard = Spawn(U("GermanPz4"), 0, at);
            var post = Ground(at + Vector3.forward * 4f);
            guard.GetComponent<UnitCombat>().OrderGuard(post);
            yield return Wait(3f);
            var foe = Spawn(U("SovietRifleman"), 1, at + Vector3.forward * 34f);
            Dummy(foe);
            yield return Until(() => foe == null || foe.Health.Current < foe.Health.Max, 15f);
            Check("guard engages an enemy near its post", foe == null || foe.Health.Current < foe.Health.Max);
            if (foe != null) Destroy(foe.gameObject);
            yield return Wait(8f);
            float off = Vector3.Distance(guard.transform.position, post);
            Check("guard returns to its post", off < 6f, $"{off:0.0} m away");
            var friend = Spawn(U("GermanDozer"), 0, at + new Vector3(0f, 0f, 8f));
            guard.GetComponent<UnitCombat>().OrderGuard(friend.transform.position, friend.GetComponent<Targetable>());
            friend.GetComponent<UnitMover>().MoveTo(Ground(at + Vector3.forward * 28f));
            yield return Wait(12f);
            off = Vector3.Distance(guard.transform.position, friend.transform.position);
            var gm = guard.GetComponent<UnitMover>().Agent;
            Check("guard follows the friend it guards", off < 9f, $"{off:0.0} m from it; friend at {friend.transform.position - at}, guard at {guard.transform.position - at}, heading for {gm.destination - at}, speed {gm.velocity.magnitude:0.0}");

            // ---------- rally ----------
            Clear(); yield return null;
            var barracks = Building.Spawn(B("GermanBarracks"), 0, new Vector3(-40f, 0f, -90f), false);
            yield return null;
            barracks.RallyPoint = Ground(barracks.transform.position + new Vector3(18f, 0f, 16f));
            barracks.Enqueue(U("GermanGrenadier"));
            yield return Until(() => barracks.Queue.Count == 0, 20f);
            yield return Wait(8f);
            var recruit = Unit.All.FirstOrDefault(u => u.Data.name == "GermanGrenadier");
            Check("new unit walks to the rally flag", recruit != null && Vector3.Distance(recruit.transform.position, barracks.RallyPoint) < 5f,
                  recruit == null ? "no unit" : $"{Vector3.Distance(recruit.transform.position, barracks.RallyPoint):0.0} m");

            // ---------- healing and repair ----------
            var factory = Building.Spawn(B("GermanMotorPool"), 0, new Vector3(20f, 0f, -90f), false);
            yield return null;
            var sore = Spawn(U("GermanGrenadier"), 0, barracks.Approach(barracks.transform.position + Vector3.back * 30f));
            var tank = Spawn(U("GermanPz4"), 0, factory.Approach(factory.transform.position + Vector3.back * 30f));
            var away = Spawn(U("GermanPz4"), 0, at);
            foreach (var u in new[] { sore, tank, away }) u.Health.SetCurrent(u.Health.Max * 0.4f);
            yield return Wait(8f);
            Check("barracks heals infantry", sore.Health.Fraction > 0.6f, $"{sore.Health.Fraction:P0}");
            Check("war factory repairs vehicles", tank.Health.Fraction > 0.6f, $"{tank.Health.Fraction:P0}");
            Check("nothing heals out in the field", away.Health.Fraction < 0.41f, $"{away.Health.Fraction:P0}");
            var dozer = Spawn(U("GermanDozer"), 0, at + Vector3.forward * 5f);
            barracks.Health.SetCurrent(barracks.Health.Max * 0.5f);
            dozer.GetComponent<Builder>().Assign(barracks);
            yield return Until(() => barracks.Health.Fraction > 0.7f, 60f);
            Check("dozer drives over and repairs a damaged building", barracks.Health.Fraction > 0.7f, $"{barracks.Health.Fraction:P0}");

            yield return Until(() => dozer.GetComponent<Builder>().IsIdle && barracks.Health.Fraction > 0.999f, 60f);
            barracks.Health.SetCurrent(barracks.Health.Max * 0.8f);
            yield return Until(() => barracks.Health.Fraction > 0.95f, 30f);
            Check("an idle dozer repairs without being told", barracks.Health.Fraction > 0.95f, $"{barracks.Health.Fraction:P0}");
            barracks.Health.SetCurrent(barracks.Health.Max * 0.5f);
            yield return Until(() => !dozer.GetComponent<Builder>().IsIdle, 5f);
            dozer.GetComponent<Builder>().Release();
            dozer.GetComponent<UnitMover>().MoveTo(Ground(at + Vector3.forward * 30f), 5f);
            yield return Wait(1f);
            Check("a move order takes it off the job", dozer.GetComponent<Builder>().IsIdle);

            // ---------- static defences ----------
            Clear(); yield return null;
            foreach (var (id, foeId) in new[] { ("GermanMGNest", "SovietRifleman"), ("SovietMGNest", "GermanGrenadier"), ("GermanATGun", "SovietT34"),
                                                ("SovietATGun", "GermanPz4"), ("GermanFlakGun", "SovietRifleman"), ("SovietFlakGun", "GermanGrenadier") })
            {
                Clear(); yield return null;
                int team = id.StartsWith("German") ? 0 : 1;
                var nest = Building.Spawn(B(id), team, at, false);
                yield return null;
                var target = Spawn(U(foeId), 1 - team, at + Vector3.forward * 20f);
                Dummy(target);
                yield return Until(() => target == null || target.Health.Current < target.Health.Max, 10f);
                Check($"{id} fires at {foeId}", target == null || target.Health.Current < target.Health.Max);
                Check($"{id} has a turning gun", nest.GetComponentsInChildren<Transform>(true).Any(t => t.name == "turret"));
                Destroy(nest.gameObject);
            }

            // ---------- howitzers ----------
            foreach (var id in new[] { "GermanHowitzer", "SovietHowitzer" })
            {
                Clear(); yield return null;
                int team = id.StartsWith("German") ? 0 : 1;
                var data = U(id);
                var gun = Spawn(data, team, at);
                var target = Spawn(U(team == 0 ? "SovietRifleman" : "GermanGrenadier"), 1 - team, at + Vector3.forward * 46f);
                Dummy(target);
                target.Health.Init(2000f);
                Spawn(U(team == 0 ? "GermanDozer" : "SovietDozer"), team, at + new Vector3(8f, 0f, 36f));
                yield return null;
                gun.GetComponent<UnitCombat>().OrderAttack(target.GetComponent<Targetable>());
                yield return Until(() => target.Health.Current < 2000f, 20f);
                Check($"{id} shells a distant target", target.Health.Current < 2000f, $"{2000f - target.Health.Current:0} damage");
            }

            // ---------- anti-aircraft and the runway ----------
            Clear(); yield return null;
            var field = Building.Spawn(B("SovietAirfield"), 1, new Vector3(30f, 0f, 90f), false);
            yield return null;
            for (int i = 0; i < 4; i++) field.Enqueue(U("SovietIl2"));
            yield return Until(() => field.Queue.Count == 0, 90f);
            yield return null;
            var flight = Unit.All.Where(u => u.Data.name == "SovietIl2").Select(u => u.GetComponent<Aircraft>()).ToList();
            foreach (var p in flight) { p.GetComponent<Health>().Init(100000f); p.OrderMove(Ground(at)); }
            var states = flight.Select(_ => new List<string>()).ToArray();
            bool together = false, onDeck = true;
            float end = Time.time + 150f;
            var last = flight.Select(p => (at: p.transform.position, yaw: p.transform.eulerAngles.y)).ToArray();
            float jump = 0f, climb = 0f, turn = 0f;
            string climbAt = "", turnAt = "";
            var was = flight.Select(p => p.StateName).ToArray();
            float ordered = Time.time, allUp = 0f, closest = 999f;
            yield return null;
            while (Time.time < end && !(states.All(s => s.Contains("Landing")) && flight.All(p => !p.Airborne)))
            {
                // smoothness: no teleporting, no elevator rides, no snapping round in the air
                for (int i = 0; i < flight.Count; i++)
                {
                    var now = flight[i].transform.position;
                    float yaw = flight[i].transform.eulerAngles.y, dt = Mathf.Max(Time.deltaTime, 0.001f);
                    var moved = now - last[i].at;
                    float flat = new Vector2(moved.x, moved.z).magnitude;
                    jump = Mathf.Max(jump, flat - 24f * dt);
                    var where = $"moved {moved:0.00} from {field.transform.InverseTransformPoint(last[i].at):0.00}, frame {Time.frameCount} {was[i]}>{flight[i].StateName} at field {field.transform.InverseTransformPoint(now):0.00}, dt {dt:0.000}";
                    if (Mathf.Abs(moved.y) / dt > climb) { climb = Mathf.Abs(moved.y) / dt; climbAt = where; }
                    if (flight[i].StateName is "Takeoff" or "Flying" or "Returning" or "Landing")
                        if (Mathf.Abs(Mathf.DeltaAngle(last[i].yaw, yaw)) / dt > turn) { turn = Mathf.Abs(Mathf.DeltaAngle(last[i].yaw, yaw)) / dt; turnAt = where; }
                    was[i] = flight[i].StateName;
                    last[i] = (now, yaw);
                }
                for (int i = 0; i < flight.Count; i++)
                    if (states[i].LastOrDefault() != flight[i].StateName) states[i].Add(flight[i].StateName);
                // on the ground, planes must never share a stretch of concrete
                var down = flight.Where(p => p.StateName != "Parked" && p.transform.position.y - Airfield.Point(field, 0f, 0f).y < 1f).ToList();
                foreach (var a in down) foreach (var b in down)
                    if (a != b) closest = Mathf.Min(closest, Vector3.Distance(a.transform.position, b.transform.position));
                together |= down.Any(p => p.StateName == "Landing") && down.Any(p => p.StateName is "TaxiOut" or "Takeoff");
                if (allUp == 0f && states.All(s => s.Contains("Flying") || s.Contains("Returning"))) allUp = Time.time - ordered;
                foreach (var p in flight)
                    if (p.StateName is "TaxiOut" or "TaxiIn") onDeck &= Mathf.Abs(p.transform.position.y - Airfield.Point(field, 0f, 0f).y) < 0.3f;
                yield return null;
            }
            for (int i = 0; i < flight.Count; i++) if (states[i].LastOrDefault() != flight[i].StateName) states[i].Add(flight[i].StateName);
            for (int i = 0; i < flight.Count; i++)
                Check($"plane {i + 1} taxis, takes off, lands and taxis back", new[] { "TaxiOut", "Takeoff", "Flying", "Returning", "Landing", "TaxiIn", "Parked" }.All(states[i].Contains), string.Join(">", states[i]));
            Check("nobody lands into departing planes", !together);
            Check("planes keep apart on the ground", closest > 4.5f, $"closest {closest:0.0} m");
            Check("four planes are up quickly", allUp > 0f && allUp < 20f, $"{allUp:0.0} s from the order");
            Check("planes move without jumps", jump < 0.6f, $"largest step beyond top speed {jump:0.00} m");
            Check("planes climb and descend gently", climb < 14f, $"steepest {climb:0.0} m/s, {climbAt}");
            Check("planes turn smoothly in the air", turn < 200f, $"fastest {turn:0} deg/s, {turnAt}");
            Check("taxiing planes stay on the ground", onDeck);

            foreach (var id in new[] { "GermanFlak", "GermanFlakGun" })
            {
                foreach (var u in Unit.All.ToArray()) if (u.Team == 0) Destroy(u.gameObject);
                foreach (var b in Building.All.ToArray()) if (b.Team == 0 && !b.Data.isHQ) Destroy(b.gameObject);
                yield return null;
                if (id.EndsWith("Gun")) Building.Spawn(B(id), 0, at, false); else Spawn(U(id), 0, at);
                var bandit = flight[0];
                var hp = bandit.GetComponent<Health>();
                hp.Heal(1e6f);
                for (int i = 0; i < 4; i++) { bandit.OrderMove(Ground(at)); yield return Wait(8f); }
                Check($"{id} shoots at planes", hp.Current < hp.Max - 30f, $"{hp.Max - hp.Current:0} damage");
            }
            yield return Wait(1f);
            Time.timeScale = 1f;
        }

        IEnumerator Match()
        {
            var second = new GameObject("AIPlayer_South").AddComponent<AIPlayer>();
            second.ConfigureDefences(B("GermanMGNest"), B("GermanATGun"), B("GermanFlakGun"));
            typeof(AIPlayer).GetField("team", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(second, 0);
            second.Configure(B("GermanBarracks"), B("GermanMotorPool"), B("GermanDepot"), B("GermanHouse"), B("GermanPlant"), B("GermanAirfield"));
            var seen = new Dictionary<string, int>[] { new(), new() };
            var counted = new HashSet<Unit>();
            var fields = new bool[2];
            var flew = new bool[2];
            var guns = new[] { new HashSet<Building>(), new HashSet<Building>() };
            Time.timeScale = 8f;
            float nextSample = 0f;
            var manager = FindAnyObjectByType<MatchManager>();
            float worst = 0f;
            while (manager.Current == MatchManager.State.Playing && manager.Elapsed < 1500f)
            {
                worst = Mathf.Max(worst, Time.unscaledDeltaTime);
                if (Time.time >= nextSample)
                {
                    nextSample = Time.time + 2f;
                    foreach (var u in Unit.All)
                    {
                        if (u.Data.isAircraft && u.GetComponent<Aircraft>().Airborne) flew[u.Team] = true;
                        if (!counted.Add(u)) continue;
                        seen[u.Team].TryGetValue(u.Data.name, out int n);
                        seen[u.Team][u.Data.name] = n + 1;
                    }
                    foreach (var b in Building.All)
                    {
                        if (b.Data.aircraftSlots > 0 && b.IsConstructed) fields[b.Team] = true;
                        if (b.Data.weapon != null && b.IsConstructed) guns[b.Team].Add(b);
                    }
                }
                yield return null;
            }
            report.Add($"map {UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}, difficulty {AI.Difficulty.Current}, result {manager.Current} (player = south/Germany) at {manager.Elapsed / 60f:0.0} min, longest frame {worst * 1000f:0} ms");
            for (int t = 0; t < 2; t++)
            {
                report.Add($"team {t}: " + string.Join(", ", seen[t].OrderBy(k => k.Key).Select(k => $"{k.Key} {k.Value}")));
                Check($"team {t} built an airfield", fields[t]);
                Check($"team {t} flew aircraft", flew[t]);
                Check($"team {t} built a gun position", guns[t].Count > 0, string.Join(", ", guns[t].Where(b => b != null).Select(b => b.Data.name)));
                Check($"team {t} fielded at least 7 unit types", seen[t].Count >= 7, $"{seen[t].Count}");
            }
        }

        /// <summary>Lines every unit up in front of the camera and saves pictures.</summary>
        IEnumerator Show()
        {
            var ai = FindAnyObjectByType<AIPlayer>();
            if (ai != null) ai.enabled = false;
            var fog = FindAnyObjectByType<FogOfWar>();
            if (fog != null)
            {
                typeof(FogOfWar).GetProperty("FogEnabled").SetValue(fog, false);
                fog.gameObject.SetActive(false);
            }
            Clear();
            foreach (var b in Building.All.ToArray()) if (!b.Data.isHQ) Destroy(b.gameObject);
            yield return null;
            var at = Arena() + new Vector3(0f, 0f, 10f);
            string[][] rows =
            {
                new[] { "GermanFlak", "GermanHowitzer", "GermanNebelwerfer", "GermanPak40", "GermanPz4" },
                new[] { "SovietFlak", "SovietHowitzer", "SovietKatyusha", "SovietZiS3", "SovietT34" },
            };
            for (int r = 0; r < 2; r++)
                for (int i = 0; i < rows[r].Length; i++)
                    Dummy(Spawn(U(rows[r][i]), r, at + new Vector3((i - 2) * 8f, 0f, r * 10f - 14f), 215f));
            string[] posts = { "MGNest", "ATGun", "FlakGun" };
            for (int r = 0; r < 2; r++)
                for (int i = 0; i < 3; i++)
                {
                    var d = Building.Spawn(B((r == 0 ? "German" : "Soviet") + posts[i]), r, at + new Vector3((i - 1) * 9f + (r * 2 - 1) * 14f, 0f, 8f), false);
                    d.GetComponent<Emplacement>().enabled = false;
                }
            yield return Wait(2f);
            Shot("Logs/Show_units.png", at, 55f);
            Clear();
            foreach (var b in Building.All.ToArray()) if (!b.Data.isHQ) Destroy(b.gameObject);
            yield return null;
            var a = Building.Spawn(B("GermanAirfield"), 0, at + new Vector3(-31f, 0f, -6f), false);
            var s = Building.Spawn(B("SovietAirfield"), 1, at + new Vector3(31f, 0f, -6f), false);
            yield return null;
            foreach (var f in new[] { a, s })
            {
                EconomyManager.Instance.Refund(f.Team, new Cost(9000));
                foreach (var u in f.Data.produces) f.Enqueue(u);
                foreach (var u in f.Data.produces) f.Enqueue(u);
            }
            Time.timeScale = 4f;
            yield return Until(() => a.Queue.Count == 0 && s.Queue.Count == 0, 120f);
            Time.timeScale = 1f;
            yield return Wait(1f);
            Shot("Logs/Show_airfields.png", at, 100f);
            foreach (var u in Unit.All.ToArray()) u.GetComponent<UnitCombat>().OrderMove(at + new Vector3(u.Team == 0 ? -20f : 20f, 0f, 30f));
            yield return Wait(4.2f);
            Shot("Logs/Show_takeoff.png", at, 100f);
            // shells in the air and bursting
            Clear();
            foreach (var b in Building.All.ToArray()) if (!b.Data.isHQ) Destroy(b.gameObject);
            yield return null;
            var from = at + new Vector3(-18f, 3f, -4f);
            Shellfire.Salvo(null, 0, Ground(from) + Vector3.up * 2f, Ground(at + new Vector3(14f, 0f, 2f)), 1, 0f, 6f, DamageType.Explosive, Round.Shell);
            Shellfire.Salvo(null, 0, Ground(from) + Vector3.up * 2f, Ground(at + new Vector3(6f, 0f, -12f)), 6, 0f, 5f, DamageType.Explosive, Round.Rocket);
            yield return Wait(0.9f);
            Shot("Logs/Show_inflight.png", at, 50f);
            yield return Wait(1.0f);
            Shellfire.Salvo(null, 0, Ground(at + new Vector3(-10f, 0f, 6f)) + Vector3.up * 14f, Ground(at), 1, 0f, 6f, DamageType.Explosive, Round.Bomb);
            yield return Wait(1.4f);
            Shot("Logs/Show_blast.png", at, 50f);
        }

        static void Shot(string path, Vector3 look, float distance)
        {
            var cam = Camera.main;
            var keepPos = cam.transform.position;
            var keepRot = cam.transform.rotation;
            var rot = Quaternion.Euler(48f, 0f, 0f);
            cam.transform.SetPositionAndRotation(Ground(look) - rot * Vector3.forward * distance, rot);
            var rt = new RenderTexture(1920, 1080, 24);
            var request = new UniversalRenderPipeline.SingleCameraRequest { destination = rt };
            UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(cam, request);
            var previous = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            RenderTexture.active = previous;
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Destroy(tex);
            rt.Release();
            cam.transform.SetPositionAndRotation(keepPos, keepRot);
        }
    }
}
#endif
