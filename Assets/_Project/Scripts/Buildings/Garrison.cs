using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using YellowFront.Core;
using YellowFront.Units;

namespace YellowFront.Buildings
{
    /// <summary>
    /// Infantry can walk into a structure and fight from it, as in Generals. Put it on a bunker (a Building) or on a house,
    /// ruin or block standing on the map. A map structure belongs to nobody until soldiers move in; it then flies their colours,
    /// gives their side its view, can be shot at, and when it is destroyed the survivors tumble out.
    /// </summary>
    [RequireComponent(typeof(Selectable), typeof(Health), typeof(Targetable))]
    public class Garrison : MonoBehaviour
    {
        public static readonly List<Garrison> All = new();

        const float EnterReach = 2.6f;       // metres from the wall at which a soldier slips inside
        const float RangeBonus = 1.25f;      // windows and loopholes give a better field of fire
        const float CrewLoss = 0.3f;         // share of health lost by those inside when the walls come down

        [SerializeField] int capacity = 5;
        [SerializeField] Vector2 footprint = new(8f, 8f);
        [SerializeField] float mapHealth = 600f;         // for map structures; a bunker takes its health from its BuildingData
        [SerializeField] float sight = 32f;
        [SerializeField] GameObject rubble;              // left standing where a map structure was

        Selectable selectable;
        Health health;
        Targetable targetable;
        Building building;
        readonly List<Unit> inside = new();
        readonly List<Unit> pending = new();
        readonly Dictionary<Unit, float> nextShot = new();
        float nextScan;
        GameObject smoke;

        public int Capacity => capacity;
        public int Count => inside.Count;
        public IReadOnlyList<Unit> Occupants => inside;
        public int Team => selectable.TeamId;
        public Targetable Target => targetable;
        public Health Health => health;
        public bool IsMapStructure => building == null;
        public bool IsOpen => (building == null || building.IsConstructed) && !health.IsDead;

        public void Setup(int slots, Vector2 size, float hp, GameObject rubbleModel)
        {
            capacity = slots; footprint = size; mapHealth = hp; rubble = rubbleModel;
        }

        void Awake()
        {
            selectable = GetComponent<Selectable>();
            health = GetComponent<Health>();
            targetable = GetComponent<Targetable>();
            building = GetComponent<Building>();
            if (building == null)
            {
                selectable.TeamId = -1;
                health.Init(mapHealth);
                targetable.Configure(ArmorType.Structure, Mathf.Max(footprint.x, footprint.y) * 0.5f, true, sight);
                targetable.enabled = false;   // nobody's, so nobody shoots at it
            }
            health.Died += OnDied;
        }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        // ---------- who may go in ----------

        public bool CanEnter(Unit u)
        {
            if (u == null || !IsOpen || u.Shelter != null) return false;
            if (u.Data.armor != ArmorType.Infantry) return false;
            if (inside.Count + pending.Count >= capacity && !pending.Contains(u)) return false;
            return inside.Count == 0 || Team == u.Team;   // an enemy-held building has to be taken apart first
        }

        float EdgeDistance(Vector3 p)
        {
            var c = transform.position;
            // the footprint is turned with the model, so measure in its own space
            var l = transform.InverseTransformPoint(p);
            float dx = Mathf.Max(0f, Mathf.Abs(l.x) - footprint.x * 0.5f), dz = Mathf.Max(0f, Mathf.Abs(l.z) - footprint.y * 0.5f);
            return new Vector2(dx, dz).magnitude;
        }

        Vector3 Approach(Vector3 from)
        {
            var l = transform.InverseTransformPoint(from);
            float hx = footprint.x * 0.5f + 1.2f, hz = footprint.y * 0.5f + 1.2f;
            var p = new Vector3(Mathf.Clamp(l.x, -hx, hx), 0f, Mathf.Clamp(l.z, -hz, hz));
            if (Mathf.Abs(p.x) < hx && Mathf.Abs(p.z) < hz) p.z = l.z < 0f ? -hz : hz;
            return transform.TransformPoint(p);
        }

        /// <summary>Sends a soldier to go in. False if the building cannot take him.</summary>
        public bool Order(Unit u)
        {
            if (!CanEnter(u) || !u.TryGetComponent<UnitCombat>(out var combat)) return false;
            combat.OrderMove(Approach(u.transform.position), 12f);
            u.Pending = this;   // after the order: any new order clears it
            if (!pending.Contains(u)) pending.Add(u);
            return true;
        }

        // ---------- going in and out ----------

        void Enter(Unit u)
        {
            pending.Remove(u);
            u.Pending = null;
            if (!CanEnter(u)) return;
            if (inside.Count == 0 && IsMapStructure)
            {
                selectable.TeamId = u.Team;
                targetable.enabled = true;
            }
            inside.Add(u);
            u.Shelter = this;
            nextShot[u] = Time.time + Random.Range(0.1f, 0.5f);
            SetPresent(u, false);
            u.transform.position = transform.position;
            if (u.Team == GameContext.Instance.PlayerTeam) Sfx.PlayUI(SfxKind.BuildDone);
        }

        static void SetPresent(Unit u, bool present)
        {
            if (present && u.TryGetComponent<NavMeshAgent>(out var agent)) agent.enabled = true;
            foreach (var r in u.GetComponentsInChildren<Renderer>(true)) r.enabled = present;
            foreach (var c in u.GetComponentsInChildren<Collider>(true)) c.enabled = present;
            u.GetComponent<Selectable>().SetSelected(false);
            u.GetComponent<Selectable>().enabled = present;
            u.GetComponent<Targetable>().enabled = present;
            u.GetComponent<UnitCombat>().enabled = present;
            if (!present && u.TryGetComponent<NavMeshAgent>(out var a)) a.enabled = false;
        }

        /// <summary>Everyone steps outside, on the side nearest the soldiers' rally point if there is one.</summary>
        public void Evacuate(bool hurt = false)
        {
            for (int i = 0; i < inside.Count; i++)
            {
                var u = inside[i];
                if (u == null) continue;
                u.Shelter = null;
                float a = (i + 0.5f) / Mathf.Max(1, inside.Count) * Mathf.PI * 2f;
                var spot = transform.TransformPoint(new Vector3(Mathf.Sin(a) * (footprint.x * 0.5f + 2f), 0f, Mathf.Cos(a) * (footprint.y * 0.5f + 2f)));
                if (NavMesh.SamplePosition(spot, out var hit, 10f, NavMesh.AllAreas)) spot = hit.position;
                SetPresent(u, true);
                if (u.TryGetComponent<NavMeshAgent>(out var agent)) agent.Warp(spot); else u.transform.position = spot;
                if (hurt && !u.Health.IsDead) u.Health.TakeDamage(u.Health.Max * CrewLoss, null);
            }
            inside.Clear();
            nextShot.Clear();
            if (IsMapStructure && !health.IsDead)
            {
                targetable.enabled = false;
                selectable.SetSelected(false);
                selectable.TeamId = -1;
            }
        }

        void OnDied(Health h, Unit killer)
        {
            Evacuate(true);
            foreach (var u in pending) if (u != null) u.Pending = null;
            pending.Clear();
            if (!IsMapStructure) return;   // a bunker is a Building: Wreckage handles the fire
            var pos = transform.position;
            float r = Mathf.Max(footprint.x, footprint.y) * 0.3f;
            for (int i = 0; i < 5; i++)
            {
                var o = new Vector3(Random.Range(-r, r), 1.5f + i * 0.4f, Random.Range(-r, r));
                Fx.Play("Explosion", pos + o, Quaternion.identity);
                var fire = Fx.Play("Fire", pos + o * 0.6f, Quaternion.identity, false);
                if (fire != null) Destroy(fire, 40f);
            }
            if (rubble != null)
            {
                var heap = Instantiate(rubble, pos, transform.rotation);
                heap.transform.localScale = Vector3.one * Mathf.Max(footprint.x, footprint.y) / 6f;
            }
            if (MapGrid.Instance != null && TryGetComponent<Collider>(out var col)) MapGrid.Instance.Clear(col.bounds);
        }

        // ---------- fighting from inside ----------

        void Update()
        {
            for (int i = pending.Count - 1; i >= 0; i--)
            {
                var u = pending[i];
                if (u == null || u.Pending != this || u.Health.IsDead) { pending.RemoveAt(i); if (u != null && u.Pending == this) u.Pending = null; }
                else if (EdgeDistance(u.transform.position) <= EnterReach) Enter(u);
            }

            if (health.Fraction < 0.5f && smoke == null && !health.IsDead)
                smoke = Fx.Play("Fire", transform.position + Vector3.up * 2.2f, Quaternion.identity, false);
            if (health.Fraction >= 0.5f && smoke != null) { Destroy(smoke); smoke = null; }

            if (inside.Count == 0 || !IsOpen) return;
            inside.RemoveAll(u => u == null);
            if (Time.time < nextScan) return;
            nextScan = Time.time + 0.2f;
            foreach (var u in inside)
            {
                if (!u.Data.CanAttack || Time.time < nextShot[u]) continue;
                var enemy = FindTarget(u);
                if (enemy != null) Fire(u, enemy);
            }
        }

        Targetable FindTarget(Unit shooter)
        {
            float reach = shooter.Data.attackRange * RangeBonus;
            Targetable bestUnit = null, bestBuilding = null;
            float bu = reach, bb = reach;
            foreach (var t in Targetable.All)
            {
                if (t.Team == Team || t.Team < 0 || t.Health.IsDead || (t.Airborne && !shooter.Data.canHitAir)) continue;
                float d = new Vector2(t.transform.position.x - transform.position.x, t.transform.position.z - transform.position.z).magnitude
                          - t.Radius - Mathf.Max(footprint.x, footprint.y) * 0.5f;
                if (d > Mathf.Max(bu, bb)) continue;
                if (!t.Airborne && MapGrid.Instance != null && !MapGrid.Instance.HasLineOfSight(Muzzle(t.transform.position), t.transform.position)) continue;
                if (t.IsBuilding) { if (d < bb) { bb = d; bestBuilding = t; } }
                else if (d < bu) { bu = d; bestUnit = t; }
            }
            return bestUnit != null ? bestUnit : bestBuilding;
        }

        /// <summary>A firing point on the wall nearest the target, so the shot is not blocked by the building itself.</summary>
        Vector3 Muzzle(Vector3 toward)
        {
            var dir = toward - transform.position;
            dir.y = 0f;
            dir = dir.sqrMagnitude < 0.01f ? transform.forward : dir.normalized;
            return transform.position + dir * (Mathf.Max(footprint.x, footprint.y) * 0.5f + 1.5f) + Vector3.up * 1.8f;
        }

        void Fire(Unit u, Targetable target)
        {
            var d = u.Data;
            nextShot[u] = Time.time + d.attackInterval;
            float dmg = d.damage * DamageTable.Multiplier(d.damageType, target.Armor) * u.DamageBonus;
            var from = Muzzle(target.transform.position);
            var to = target.transform.position + Vector3.up + Random.insideUnitSphere * (target.IsBuilding ? 2f : 0.5f);
            if ((to - from).sqrMagnitude > 0.01f)
            {
                Fx.Play("MuzzleRifle", from, Quaternion.LookRotation(to - from));
                Fx.Play("HitRifle", to, Quaternion.Euler(-90f, 0f, 0f));
            }
            Sfx.Play(d.damageType == DamageType.AntiTank ? SfxKind.Cannon : SfxKind.Rifle, from, 0.04f);
            target.Health.TakeDamage(dmg, u);
        }
    }
}
