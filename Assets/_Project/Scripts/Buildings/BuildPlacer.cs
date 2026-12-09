using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using YellowFront.Core;
using YellowFront.Economy;

namespace YellowFront.Buildings
{
    /// <summary>Ghost-preview building placement. Buildings must be near your HQ and not overlap other buildings.</summary>
    public class BuildPlacer : MonoBehaviour
    {
        public static BuildPlacer Instance { get; private set; }

        [SerializeField] Camera cam;
        [SerializeField] LayerMask groundMask = ~0;
        [SerializeField] float hqBuildRadius = 55f;
        [SerializeField] float gridSize = 2f;
        [SerializeField] float mapHalfExtent = 190f;

        BuildingData data;
        GameObject ghost;
        Renderer ghostRenderer;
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

        public void Begin(BuildingData d)
        {
            Cancel();
            data = d;
            ghost = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ghost.name = "PlacementGhost";
            Destroy(ghost.GetComponent<Collider>());
            ghost.transform.localScale = new Vector3(d.footprint.x, 3f, d.footprint.y);
            ghostRenderer = ghost.GetComponent<MeshRenderer>();
            ghost.SetActive(false);
        }

        public void Cancel()
        {
            data = null;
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
            ghost.transform.position = pos + Vector3.up * 1.5f;
            ghost.transform.rotation = Quaternion.LookRotation(team == 0 ? Vector3.forward : Vector3.back);
            bool valid = IsValid(data, pos, team, out string reason);
            Reason = reason;
            var ctx = GameContext.Instance;
            ghostRenderer.sharedMaterial = valid ? ctx.ghostValid : ctx.ghostInvalid;

            if (mouse.leftButton.wasPressedThisFrame && valid)
            {
                if (EconomyManager.Instance.TrySpend(team, data.cost))
                {
                    Building.Spawn(data, team, pos);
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
            if (Mathf.Abs(p.x) > mapHalfExtent || Mathf.Abs(p.z) > mapHalfExtent) { reason = "Outside the map"; return false; }

            if (!d.isHQ)
            {
                Building hq = null;
                foreach (var b in Building.All)
                    if (b.Team == team && b.Data.isHQ) { hq = b; break; }
                if (hq == null) { reason = "No HQ"; return false; }
                Vector3 off = hq.transform.position - p; off.y = 0f;
                bool nearHq = off.magnitude <= hqBuildRadius;

                bool nearSector = false;
                if (d.allowNearOwnedSector)
                {
                    foreach (var s in Sector.All)
                    {
                        if (s.Owner != team) continue;
                        Vector3 so = s.transform.position - p; so.y = 0f;
                        if (so.magnitude <= s.radius + 12f) { nearSector = true; break; }
                    }
                }

                if (!nearHq && !nearSector)
                {
                    reason = d.allowNearOwnedSector ? "Too far from HQ or an owned sector" : "Too far from HQ";
                    return false;
                }
            }

            foreach (var b in Building.All)
            {
                var o = b.transform.position - p;
                float halfX = (d.footprint.x + b.Data.footprint.x) * 0.5f + 2f;
                float halfZ = (d.footprint.y + b.Data.footprint.y) * 0.5f + 2f;
                if (Mathf.Abs(o.x) < halfX && Mathf.Abs(o.z) < halfZ) { reason = "Blocked by another building"; return false; }
            }

            var grid = MapGrid.Instance;
            if (grid != null)
            {
                float hx = d.footprint.x * 0.5f, hz = d.footprint.y * 0.5f;
                foreach (var corner in new[] { new Vector3(0, 0, 0), new Vector3(hx, 0, hz), new Vector3(-hx, 0, hz), new Vector3(hx, 0, -hz), new Vector3(-hx, 0, -hz) })
                    if (grid.IsBlocked(p + corner)) { reason = "Blocked by terrain"; return false; }
            }

            if (!NavMesh.SamplePosition(p, out _, 3f, NavMesh.AllAreas)) { reason = "Can\'t build here"; return false; }
            return true;
        }
    }
}
