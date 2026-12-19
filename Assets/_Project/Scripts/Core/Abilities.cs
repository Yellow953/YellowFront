using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using YellowFront.Economy;
using YellowFront.Units;

namespace YellowFront.Core
{
    public enum AbilityKind { Artillery, Recon, Reinforce }

    /// <summary>
    /// Commander abilities, for both sides: an artillery barrage, a reconnaissance overflight and fresh troops at the HQ.
    /// The player triggers them from the command bar (or keys F1-F3); the AI calls Use directly.
    /// </summary>
    public class Abilities : MonoBehaviour
    {
        public struct Info { public string name, tip; public Cost cost; public float cooldown; public bool needsTarget; }

        public static readonly Info[] All =
        {
            new() { name = "Artillery", tip = "Barrage on an explored spot", cost = new Cost(0, 300), cooldown = 75f, needsTarget = true },
            new() { name = "Recon", tip = "Reveal an area for 15 s", cost = new Cost(0, 100), cooldown = 45f, needsTarget = true },
            new() { name = "Reserves", tip = "5 infantry arrive at HQ", cost = new Cost(110, 0), cooldown = 100f, needsTarget = false },
        };

        public static Abilities Instance { get; private set; }

        [SerializeField] Camera cam;
        [SerializeField] LayerMask groundMask = ~0;
        [SerializeField] UnitData[] reinforcements;   // one infantry type per team

        readonly float[,] readyAt = new float[2, 3];
        public AbilityKind? Targeting { get; private set; }
        public int LastActionFrame { get; private set; } = -1;

        void Awake() => Instance = this;
        public void Configure(UnitData[] infantry) => reinforcements = infantry;
        void OnDestroy() { if (Instance == this) Instance = null; }

        public float Remaining(int team, AbilityKind kind) => Mathf.Max(0f, readyAt[team, (int)kind] - Time.time);

        public bool Ready(int team, AbilityKind kind) =>
            MatchSettings.Abilities && Remaining(team, kind) <= 0f && EconomyManager.Instance.CanAfford(team, All[(int)kind].cost);

        /// <summary>Button or hotkey pressed by the player.</summary>
        public void Begin(AbilityKind kind)
        {
            int player = GameContext.Instance.PlayerTeam;
            if (!Ready(player, kind))
            {
                if (MatchSettings.Abilities)
                {
                    float wait = Remaining(player, kind);
                    var cost = All[(int)kind].cost;
                    UI.EventFeed.Post(wait > 0f ? $"{All[(int)kind].name} ready in {Mathf.CeilToInt(wait)}s"
                        : cost.supplies > EconomyManager.Instance.Supplies(player) ? "Not enough supplies" : "Not enough manpower", UI.EventFeed.Kind.Warn);
                }
                return;
            }
            if (!All[(int)kind].needsTarget) { Use(player, kind, Vector3.zero); return; }
            Targeting = kind;
        }

        void Update()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (kb == null || mouse == null || Time.timeScale == 0f) return;
            for (int i = 0; i < 3; i++)
                if (Keybindings.Pressed(Keybindings.Power(i))) Begin((AbilityKind)i);
            if (Targeting == null) return;

            if (kb.escapeKey.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame)
            {
                if (kb.escapeKey.wasPressedThisFrame) MatchManager.EscConsumedFrame = Time.frameCount;
                Targeting = null;
                LastActionFrame = Time.frameCount;
                return;
            }
            bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (!mouse.leftButton.wasPressedThisFrame || overUI) return;
            if (!Physics.Raycast(cam.ScreenPointToRay(mouse.position.ReadValue()), out var hit, 1000f, groundMask)) return;
            var fog = FogOfWar.Instance;
            if (Targeting == AbilityKind.Artillery && fog != null && fog.FogEnabled && !fog.IsExplored(hit.point)) return;
            Use(GameContext.Instance.PlayerTeam, Targeting.Value, hit.point);
            Targeting = null;
            LastActionFrame = Time.frameCount;
        }

        public bool Use(int team, AbilityKind kind, Vector3 point)
        {
            if (!Ready(team, kind)) return false;
            if (!EconomyManager.Instance.TrySpend(team, All[(int)kind].cost)) return false;
            readyAt[team, (int)kind] = Time.time + All[(int)kind].cooldown;
            switch (kind)
            {
                case AbilityKind.Artillery: StartCoroutine(Barrage(point)); break;
                case AbilityKind.Recon:
                    if (team == GameContext.Instance.PlayerTeam && FogOfWar.Instance != null) FogOfWar.Instance.Reveal(point, 42f, 15f);
                    break;
                case AbilityKind.Reinforce: Reinforce(team); break;
            }
            return true;
        }

        IEnumerator Barrage(Vector3 centre)
        {
            Sfx.Play(SfxKind.Cannon, centre, 0f);
            yield return new WaitForSeconds(2.2f);   // shells in flight
            for (int i = 0; i < 14; i++)
            {
                var o = Random.insideUnitCircle * 10f;
                Shell(centre + new Vector3(o.x, 0f, o.y));
                yield return new WaitForSeconds(Random.Range(0.12f, 0.4f));
            }
        }

        static readonly List<Targetable> hits = new();

        static void Shell(Vector3 at)
        {
            if (Terrain.activeTerrain != null) at.y = Terrain.activeTerrain.SampleHeight(at) + Terrain.activeTerrain.transform.position.y;
            Fx.Play("Explosion", at + Vector3.up * 0.3f, Quaternion.identity, false);
            Sfx.Play(SfxKind.ExplosionSmall, at, 0.05f);
            hits.Clear();
            foreach (var t in Targetable.All)
            {
                var d = t.transform.position - at;
                d.y = 0f;
                if (d.magnitude - t.Radius < 4.5f) hits.Add(t);
            }
            foreach (var t in hits)
            {
                if (t == null || t.Health.IsDead) continue;
                float damage = t.Armor == ArmorType.HeavyArmor ? 55f : t.IsBuilding ? 45f : 70f;
                t.Health.TakeDamage(damage, null);
            }
        }

        void Reinforce(int team)
        {
            Vector3 hq = Vector3.zero;
            foreach (var t in Targetable.All)
                if (t.Team == team && t.IsBuilding && t.TryGetComponent<Buildings.Building>(out var b) && b.Data.isHQ) { hq = t.transform.position; break; }
            if (hq == Vector3.zero || team >= reinforcements.Length) return;
            float forward = hq.z < 0f ? 1f : -1f;
            for (int i = 0; i < 5; i++)
                UnitSpawner.Spawn(reinforcements[team], team, hq + new Vector3((i - 2) * 2.2f, 0f, forward * 15f),
                                  Quaternion.LookRotation(Vector3.forward * forward));
        }
    }
}
