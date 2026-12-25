using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using YellowFront.Core;
using YellowFront.Economy;
using YellowFront.Units;

namespace YellowFront.Buildings
{
    /// <summary>Ghost-preview building placement. The selected dozers then go and build it.</summary>
    public class BuildPlacer : MonoBehaviour
    {
        public static BuildPlacer Instance { get; private set; }

        [SerializeField] Camera cam;
        [SerializeField] LayerMask groundMask = ~0;
        [SerializeField] float gridSize = 2f;
        [SerializeField] float mapHalfExtent = 190f;

        BuildingData data;
        readonly System.Collections.Generic.List<Builder> builders = new();
        GameObject ghost;
        Renderer padRenderer;
        Renderer[] modelRenderers;
        MaterialPropertyBlock tint;
        Vector3 pos;

        public bool IsPlacing => data != null;
        public BuildingData Current => data;
        public string Reason { get; private set; } = "";
        /// <summary>Frame of the last placement/cancel, so other input handlers can ignore that click.</summary>
        public int LastActionFrame { get; private set; } = -1;

        void Awake()
        {
            Instance = this;
            if (cam == null) cam = Camera.main;
        }

        public void Begin(BuildingData d, System.Collections.Generic.IEnumerable<Builder> crew)
        {
            Cancel();
            builders.AddRange(crew);
            data = d;
            MakeGhost(d);
        }

        /// <summary>The building itself, tinted, standing on a pad that marks the ground it needs.</summary>
        void MakeGhost(BuildingData d)
        {
            ghost = new GameObject("PlacementGhost");

            var pad = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(pad.GetComponent<Collider>());
            pad.transform.SetParent(ghost.transform, false);
            pad.transform.localPosition = new Vector3(0f, 0.15f, 0f);
            pad.transform.localScale = new Vector3(d.footprint.x, 0.1f, d.footprint.y);
            padRenderer = pad.GetComponent<MeshRenderer>();

            // footprint grid on the pad, one line per placement cell
            gridLines.Clear();
            float cell = gridSize;
            for (float x = -d.footprint.x * 0.5f; x <= d.footprint.x * 0.5f + 0.01f; x += cell) gridLines.Add(MakeGridLine(ghost.transform, new Vector3(x, 0.22f, -d.footprint.y * 0.5f), new Vector3(x, 0.22f, d.footprint.y * 0.5f)));
            for (float z = -d.footprint.y * 0.5f; z <= d.footprint.y * 0.5f + 0.01f; z += cell) gridLines.Add(MakeGridLine(ghost.transform, new Vector3(-d.footprint.x * 0.5f, 0.22f, z), new Vector3(d.footprint.x * 0.5f, 0.22f, z)));

            var model = Instantiate(d.prefab.transform.Find("Visual").gameObject, ghost.transform);
            foreach (var c in model.GetComponentsInChildren<Collider>()) Destroy(c);
            modelRenderers = model.GetComponentsInChildren<Renderer>();
            var paint = GameContext.Instance.TeamMaterial(GameContext.Instance.PlayerTeam);
            TeamMaterials.Apply(modelRenderers, paint);
            tint = new MaterialPropertyBlock();
            ghost.SetActive(false);
        }

        readonly System.Collections.Generic.List<LineRenderer> gridLines = new();

        static LineRenderer MakeGridLine(Transform parent, Vector3 a, Vector3 b)
        {
            var go = new GameObject("GridLine");
            go.transform.SetParent(parent, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = Units.WorldGfx.LineMaterial;
            lr.useWorldSpace = false; lr.positionCount = 2; lr.SetPositions(new[] { a, b });
            lr.alignment = LineAlignment.View; lr.widthMultiplier = 0.1f;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return lr;
        }

        public void Cancel()
        {
            data = null;
            builders.Clear();
            if (ghost != null) Destroy(ghost);
            ghost = null;
        }

        void Update()
        {
            if (!IsPlacing) return;
            var mouse = Mouse.current;
            var kb = Keyboard.current;
            if (mouse == null) return;
            int team = GameContext.Instance.PlayerTeam;

            if (mouse.rightButton.wasPressedThisFrame || (kb != null && kb.escapeKey.wasPressedThisFrame))
            {
                LastActionFrame = Time.frameCount;
                if (kb != null && kb.escapeKey.wasPressedThisFrame) MatchManager.EscConsumedFrame = Time.frameCount;
                Cancel();
                return;
            }

            bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (overUI || !Physics.Raycast(cam.ScreenPointToRay(mouse.position.ReadValue()), out var hit, 1000f, groundMask))
            {
                ghost.SetActive(false);
                Reason = "";
                return;
            }

            pos = Snap(hit.point);
            ghost.SetActive(true);
            ghost.transform.position = new Vector3(pos.x, Building.SiteHeight(data, pos), pos.z);
            ghost.transform.rotation = Quaternion.LookRotation(team == 0 ? Vector3.forward : Vector3.back);
            bool valid = IsValid(data, pos, team, out string reason);
            Reason = reason;
            var ctx = GameContext.Instance;
            padRenderer.sharedMaterial = valid ? ctx.ghostValid : ctx.ghostInvalid;
            tint.SetColor("_BaseColor", valid ? new Color(0.65f, 1f, 0.65f) : new Color(1f, 0.4f, 0.35f));
            foreach (var r in modelRenderers) r.SetPropertyBlock(tint);
            var gc = valid ? new Color(0.6f, 1f, 0.65f, 0.9f) : new Color(1f, 0.38f, 0.33f, 0.95f);
            foreach (var l in gridLines) if (l != null) l.startColor = l.endColor = gc;

            if (mouse.leftButton.wasPressedThisFrame && valid)
            {
                if (EconomyManager.Instance.TrySpend(team, data.cost))
                {
                    var site = Building.Spawn(data, team, pos);
                    foreach (var builder in builders)
                        if (builder != null) builder.Assign(site);
                    LastActionFrame = Time.frameCount;
                    Cancel();
                }
            }
        }

        Vector3 Snap(Vector3 p) => new(Mathf.Round(p.x / gridSize) * gridSize, 0f, Mathf.Round(p.z / gridSize) * gridSize);

        public bool IsValid(BuildingData d, Vector3 p, int team, out string reason)
        {
            reason = "";
            if (!EconomyManager.Instance.CanAfford(team, d.cost)) { reason = "Not enough resources"; return false; }
            if (Mathf.Abs(p.x) + d.footprint.x * 0.5f > mapHalfExtent + 6f || Mathf.Abs(p.z) + d.footprint.y * 0.5f > mapHalfExtent + 6f) { reason = "Outside the map"; return false; }

            if (d.maxCount > 0 && Building.Count(team, d) >= d.maxCount) { reason = $"No more than {d.maxCount}"; return false; }
            var fog = FogOfWar.Instance;
            if (team == GameContext.Instance.PlayerTeam && fog != null && fog.FogEnabled && !fog.IsExplored(p)) { reason = "Unexplored ground"; return false; }

            foreach (var b in Building.All)
            {
                var o = b.transform.position - p;
                float halfX = (d.footprint.x + b.Data.footprint.x) * 0.5f + 2f;
                float halfZ = (d.footprint.y + b.Data.footprint.y) * 0.5f + 2f;
                if (Mathf.Abs(o.x) < halfX && Mathf.Abs(o.z) < halfZ) { reason = "Blocked by another building"; return false; }
            }
            foreach (var pile in SupplyPile.All)
            {
                var o = pile.transform.position - p;
                if (Mathf.Abs(o.x) < d.footprint.x * 0.5f + SupplyPile.Radius + 1f && Mathf.Abs(o.z) < d.footprint.y * 0.5f + SupplyPile.Radius + 1f)
                { reason = "Too close to the supply pile"; return false; }
            }

            if (d.aircraftSlots > 0)
            {
                Building.GroundRange(p, d.footprint, out float low, out float high);
                if (high - low > 1.9f) { reason = "An airfield needs level ground"; return false; }   // the pad's earth skirt covers this much
            }

            var grid = MapGrid.Instance;
            if (grid != null)
            {
                float hx = d.footprint.x * 0.5f, hz = d.footprint.y * 0.5f;
                int nx = Mathf.CeilToInt(hx / 7f), nz = Mathf.CeilToInt(hz / 7f);
                for (int x = -nx; x <= nx; x++)
                    for (int z = -nz; z <= nz; z++)
                        if (grid.IsBlocked(p + new Vector3(hx * x / nx, 0f, hz * z / nz))) { reason = "Blocked by terrain"; return false; }
            }

            if (!NavMesh.SamplePosition(p, out _, 3f, NavMesh.AllAreas)) { reason = "Can\'t build here"; return false; }
            return true;
        }
    }
}
