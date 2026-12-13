using System.Collections.Generic;
using UnityEngine;
using YellowFront.Core;
using YellowFront.Units;

namespace YellowFront.Economy
{
    /// <summary>
    /// Capturable map sector. A team captures it by being the only team with units inside the radius.
    /// Contested sectors freeze. The owner earns income every second.
    /// </summary>
    public class Sector : MonoBehaviour
    {
        public static readonly List<Sector> All = new();

        public string displayName = "Sector";
        public float radius = 18f;
        public float manpowerPerSecond = 0.4f;
        public float materielPerSecond = 0.3f;
        public float supplyPerSecond = 0.3f;
        public float captureSeconds = 8f;
        public int startOwner = -1;
        [SerializeField] Renderer flag;
        [SerializeField] Transform flagTransform;

        public int Owner { get; private set; } = -1;
        public int Capturer { get; private set; } = -1;
        public float Progress { get; private set; }

        LineRenderer ring;
        float nextScan;
        const float ScanInterval = 0.2f;

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        void Awake()
        {
            Owner = startOwner;
            ring = gameObject.AddComponent<LineRenderer>();
            ring.loop = true;
            ring.useWorldSpace = false;
            ring.widthMultiplier = 0.18f;
            ring.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            const int n = 64;
            ring.positionCount = n;
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2f;
                ring.SetPosition(i, new Vector3(Mathf.Cos(a) * radius, 0.3f, Mathf.Sin(a) * radius));
            }
            nextScan = Time.time + Random.value * ScanInterval;
        }

        void Start() => Refresh();

        void Update()
        {
            if (Owner >= 0 && EconomyManager.Instance != null)
            {
                float dt = EconomyManager.Instance.IncomeScale * Time.deltaTime;
                EconomyManager.Instance.AddIncome(Owner, manpowerPerSecond * dt, materielPerSecond * dt, supplyPerSecond * dt);
            }

            if (Time.time < nextScan) return;
            nextScan = Time.time + ScanInterval;
            Scan(ScanInterval);
        }

        void Scan(float dt)
        {
            int present = -1, teams = 0;
            Vector3 c = transform.position;
            float r2 = radius * radius;
            foreach (var u in Unit.All)
            {
                Vector3 d = u.transform.position - c; d.y = 0f;
                if (d.sqrMagnitude > r2) continue;
                if (present != u.Team) { present = u.Team; teams++; }
                if (teams > 1) break;
            }

            float step = dt / captureSeconds;
            if (teams == 0)
            {
                Progress = Mathf.Max(0f, Progress - step * 0.5f); // slow decay when abandoned
                if (Progress <= 0f) Capturer = -1;
            }
            else if (teams == 1)
            {
                if (Owner == present) { Progress = 0f; Capturer = -1; }
                else if (Capturer == -1 || Capturer == present)
                {
                    Capturer = present;
                    Progress += step;
                    if (Progress >= 1f) { Owner = present; Progress = 0f; Capturer = -1; }
                }
                else
                {
                    Progress -= step; // enemy is undoing the other team's capture progress
                    if (Progress <= 0f) { Progress = 0f; Capturer = -1; }
                }
            }
            // teams > 1: contested, frozen

            Refresh();
        }

        void Refresh()
        {
            var ctx = GameContext.Instance;
            if (ctx == null) return;
            int shown = Capturer >= 0 ? Capturer : Owner;
            var mat = ctx.TeamUnlit(shown);
            if (flag != null) flag.sharedMaterial = mat;
            ring.sharedMaterial = ctx.TeamUnlit(Owner);
            if (flagTransform != null)
            {
                float h = Capturer >= 0 ? Mathf.Lerp(1f, 6f, Progress) : (Owner >= 0 ? 6f : 1f);
                var p = flagTransform.localPosition; p.y = h; flagTransform.localPosition = p;
            }
        }

        void OnDrawGizmosSelected() { Gizmos.color = Color.yellow; Gizmos.DrawWireSphere(transform.position, radius); }
    }
}
