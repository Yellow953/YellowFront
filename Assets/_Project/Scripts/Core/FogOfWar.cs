using UnityEngine;
using UnityEngine.InputSystem;
using YellowFront.Economy;
using YellowFront.Units;

namespace YellowFront.Core
{
    /// <summary>
    /// Grid-based fog of war for the player's team.
    /// - Every own unit/building (and owned sector) reveals a circle.
    /// - Unexplored = near black, explored but not visible = dimmed, visible = clear.
    /// - Enemy units are hidden unless currently visible; enemy buildings stay shown once explored.
    /// The fog is drawn as a transparent plane just above the ground, textured from the grid (bilinear = soft edges).
    /// AI does NOT use this (it sees everything). F9 toggles the fog for debugging.
    /// </summary>
    public class FogOfWar : MonoBehaviour
    {
        public static FogOfWar Instance { get; private set; }

        [SerializeField] Material fogMaterial;
        [SerializeField] float mapHalfExtent = 200f;
        [SerializeField] float cellSize = 2f;
        [SerializeField, Range(0f, 1f)] float unexploredAlpha = 0.74f;
        [SerializeField, Range(0f, 1f)] float exploredAlpha = 0.32f;
        [SerializeField] float updateInterval = 0.1f;

        int n;
        bool[] visible, explored;
        float[] alpha, blurA, blurB;
        Color32[] pixels;
        Texture2D tex;
        GameObject plane;
        float nextUpdate;

        public bool FogEnabled { get; private set; } = true;

        void Awake()
        {
            Instance = this;
            n = Mathf.CeilToInt(mapHalfExtent * 2f / cellSize);
            visible = new bool[n * n];
            explored = new bool[n * n];
            alpha = new float[n * n];
            blurA = new float[n * n];
            blurB = new float[n * n];
            pixels = new Color32[n * n];
            for (int i = 0; i < alpha.Length; i++) alpha[i] = unexploredAlpha;

            tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var mat = new Material(fogMaterial);
            mat.SetTexture("_BaseMap", tex);
            plane = BuildPlane(mat);
        }

        void Start()
        {
            FogEnabled = MatchSettings.Fog;
            plane.SetActive(FogEnabled);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (tex != null) Destroy(tex);
        }

        GameObject BuildPlane(Material mat)
        {
            var go = new GameObject("FogPlane");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(0f, 2.6f, 0f);
            float h = mapHalfExtent;
            var mesh = new Mesh();
            mesh.vertices = new[] { new Vector3(-h, 0, -h), new Vector3(-h, 0, h), new Vector3(h, 0, h), new Vector3(h, 0, -h) };
            mesh.uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go;
        }

        void LateUpdate()
        {
            var kb = Keyboard.current;
            if (Keybindings.Pressed(Cmd.ToggleFog))
            {
                FogEnabled = !FogEnabled;
                plane.SetActive(FogEnabled);
            }

            if (Time.time >= nextUpdate)
            {
                nextUpdate = Time.time + updateInterval;
                RecomputeVision();
                UploadTexture();
            }
            ApplyToTargets();
        }

        // ---------- queries ----------

        int Index(Vector3 p)
        {
            int x = Mathf.FloorToInt((p.x + mapHalfExtent) / cellSize);
            int z = Mathf.FloorToInt((p.z + mapHalfExtent) / cellSize);
            if (x < 0 || z < 0 || x >= n || z >= n) return -1;
            return z * n + x;
        }

        public bool IsVisible(Vector3 p) { int i = Index(p); return i >= 0 && visible[i]; }
        public bool IsExplored(Vector3 p) { int i = Index(p); return i >= 0 && explored[i]; }

        // ---------- vision ----------

        readonly System.Collections.Generic.List<(Vector3 pos, float radius, float until)> reveals = new();

        /// <summary>Temporary sight, e.g. from a reconnaissance flight.</summary>
        public void Reveal(Vector3 pos, float radius, float seconds) => reveals.Add((pos, radius, Time.time + seconds));

        void RecomputeVision()
        {
            System.Array.Clear(visible, 0, visible.Length);
            int player = GameContext.Instance.PlayerTeam;
            foreach (var t in Targetable.All)
                if (t.Team != player) continue;
                else if (t.Airborne) StampCircle(t.transform.position, t.VisionRange);
                else Stamp(t.transform.position, t.VisionRange);
            reveals.RemoveAll(r => r.until < Time.time);
            foreach (var r in reveals) StampCircle(r.pos, r.radius);
        }

        void Stamp(Vector3 pos, float radius)
        {
            var grid = MapGrid.Instance;
            if (grid == null || grid.Size != n) { StampCircle(pos, radius); return; }

            // Ray fan: march outward in every direction and stop at the first blocked cell.
            float rc = radius / cellSize;
            float cx = (pos.x + mapHalfExtent) / cellSize, cz = (pos.z + mapHalfExtent) / cellSize;
            int rays = Mathf.Max(16, Mathf.CeilToInt(2f * Mathf.PI * rc * 2f));
            for (int r = 0; r < rays; r++)
            {
                float ang = r / (float)rays * Mathf.PI * 2f;
                float dx = Mathf.Cos(ang) * 0.5f, dz = Mathf.Sin(ang) * 0.5f;
                float x = cx, z = cz;
                for (float s = 0f; s <= rc; s += 0.5f)
                {
                    int ix = Mathf.FloorToInt(x), iz = Mathf.FloorToInt(z);
                    if (ix < 0 || iz < 0 || ix >= n || iz >= n) break;
                    int i = iz * n + ix;
                    visible[i] = true;
                    explored[i] = true;
                    if (s > 0f && grid.IsBlockedCell(ix, iz)) break;
                    x += dx; z += dz;
                }
            }
        }

        void StampCircle(Vector3 pos, float radius)
        {
            float rc = radius / cellSize;
            int r = Mathf.CeilToInt(rc);
            float r2 = rc * rc;
            int cx = Mathf.FloorToInt((pos.x + mapHalfExtent) / cellSize);
            int cz = Mathf.FloorToInt((pos.z + mapHalfExtent) / cellSize);
            for (int dz = -r; dz <= r; dz++)
            {
                int z = cz + dz;
                if (z < 0 || z >= n) continue;
                for (int dx = -r; dx <= r; dx++)
                {
                    int x = cx + dx;
                    if (x < 0 || x >= n || dx * dx + dz * dz > r2) continue;
                    int i = z * n + x;
                    visible[i] = true;
                    explored[i] = true;
                }
            }
        }

        void UploadTexture()
        {
            for (int i = 0; i < alpha.Length; i++)
            {
                float target = visible[i] ? 0f : (explored[i] ? exploredAlpha : unexploredAlpha);
                alpha[i] = Mathf.MoveTowards(alpha[i], target, 0.35f);
            }
            // 5x5 box blur (two passes) so the vision edge is a soft haze rather than blocks
            Blur(alpha, blurA, 1);
            Blur(blurA, blurB, n);
            // explored but out of sight: a soft, slightly desaturating grey veil (terrain stays readable); unexplored: near-black blue
            for (int i = 0; i < alpha.Length; i++)
            {
                float k = Mathf.Clamp01((blurB[i] - exploredAlpha) / Mathf.Max(0.01f, unexploredAlpha - exploredAlpha));
                pixels[i] = new Color32((byte)Mathf.Lerp(58f, 14f, k), (byte)Mathf.Lerp(60f, 18f, k), (byte)Mathf.Lerp(62f, 24f, k), (byte)(blurB[i] * 255f));
            }
            tex.SetPixels32(pixels);
            tex.Apply(false);
        }

        void Blur(float[] src, float[] dst, int stride)
        {
            int last = src.Length - 1;
            for (int i = 0; i < src.Length; i++)
            {
                float sum = 0f;
                for (int k = -2; k <= 2; k++) sum += src[Mathf.Clamp(i + k * stride, 0, last)];
                dst[i] = sum * 0.2f;
            }
        }

        void ApplyToTargets()
        {
            int player = GameContext.Instance.PlayerTeam;
            foreach (var t in Targetable.All)
            {
                if (t.Team == player) { t.SetHidden(false); continue; }
                if (!FogEnabled) { t.SetHidden(false); continue; }
                Vector3 p = t.transform.position;
                t.SetHidden(t.IsBuilding ? !IsExplored(p) : !IsVisible(p));
            }
        }
    }
}
