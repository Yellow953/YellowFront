using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace YellowFront.Core
{
    /// <summary>
    /// Real crop volume. Clump positions are baked by the map builder into a binary file (16 m cells); at run time each cell that is in view and in range
    /// becomes one instanced draw of a wheat-clump mesh. Instance data lives in a GraphicsBuffer per cell (built on first use, heights read from the terrain);
    /// far cells draw a thinned random subset (the order inside a cell is shuffled, so the first N instances are an even thinning) and sink into the painted ground at the fade range.
    /// Culling is per cell on the CPU: a cell is one draw call, so a compute-culled indirect path would save nothing at this scale.
    /// </summary>
    [ExecuteAlways]
    public class WheatField : MonoBehaviour
    {
        public static float Density = 1f;                 // 0..1, set by the quality preset
        public TextAsset data;
        public Mesh mesh, meshFar;   // meshFar: half the stalks, used beyond farMeshDistance (each clump is drawn wider to make up)
        public float farMeshDistance = 30f;
        public Material material;
        public Terrain terrain;
        public float drawDistance = 105f, thinStart = 38f, shadowDistance = 42f;

        struct Cell
        {
            public Vector2 centre; public Vector2[] xz; public byte[] tint, lodge;
            public GraphicsBuffer buffer; public float minY, maxY;
        }
        Cell[] cells;
        readonly Plane[] planes = new Plane[6];
        MaterialPropertyBlock block;
        float lastDensity = -1f;

        void OnEnable() { Load(); }
        void OnDisable() { Release(); }
        void OnDestroy() { Release(); }

        void Release()
        {
            if (cells == null) return;
            for (int i = 0; i < cells.Length; i++) { cells[i].buffer?.Release(); cells[i].buffer = null; }
        }

        void Load()
        {
            Release();
            cells = null;
            if (data == null) return;
            using var r = new BinaryReader(new MemoryStream(data.bytes));
            int n = r.ReadInt32();
            cells = new Cell[n];
            for (int c = 0; c < n; c++)
            {
                var cell = new Cell { centre = new Vector2(r.ReadSingle(), r.ReadSingle()) };
                int m = r.ReadInt32();
                cell.xz = new Vector2[m]; cell.tint = new byte[m]; cell.lodge = new byte[m];
                for (int i = 0; i < m; i++) { cell.xz[i] = new Vector2(r.ReadSingle(), r.ReadSingle()); cell.tint[i] = r.ReadByte(); cell.lodge[i] = r.ReadByte(); }
                cells[c] = cell;
            }
        }

        void Update()
        {
            if (!Application.isPlaying) return;
            var cam = Camera.main;
            if (cam != null) DrawFor(cam);
        }

        void Build(ref Cell c)
        {
            int m = c.xz.Length;
            var arr = new Vector4[m * 2];
            float minY = 1e9f, maxY = -1e9f;
            float oy = terrain != null ? terrain.transform.position.y : 0f;
            for (int i = 0; i < m; i++)
            {
                float y = (terrain != null ? terrain.SampleHeight(new Vector3(c.xz[i].x, 0f, c.xz[i].y)) : 0f) + oy;
                minY = Mathf.Min(minY, y); maxY = Mathf.Max(maxY, y);
                uint h = (uint)(c.xz[i].x * 1237.1f + c.xz[i].y * 7919.3f) * 2654435761u;
                float yaw = (h & 1023u) / 1023f * 6.2832f, scale = 0.88f + ((h >> 10) & 255u) / 255f * 0.3f;
                arr[i * 2] = new Vector4(c.xz[i].x, y, c.xz[i].y, yaw);
                arr[i * 2 + 1] = new Vector4(scale, c.tint[i] / 255f, c.lodge[i] / 255f, 0f);
            }
            c.buffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, m * 2, 16);
            c.buffer.SetData(arr);
            c.minY = minY; c.maxY = maxY;
        }

        /// <summary>Queue this frame's draws for one camera (the game camera each frame; the art-shot tool calls it before a manual render).</summary>
        public void DrawFor(Camera cam)
        {
            if (cells == null || mesh == null || material == null || Density <= 0.01f) return;
            if (lastDensity != Density) lastDensity = Density;
            GeometryUtility.CalculateFrustumPlanes(cam, planes);
            block ??= new MaterialPropertyBlock();
            Vector3 cp = cam.transform.position;
            float range = drawDistance * Mathf.Lerp(0.7f, 1f, Density);
            for (int ci = 0; ci < cells.Length; ci++)
            {
                ref Cell c = ref cells[ci];
                // distance to the nearest point of the cell, not its centre, so a big cell is not dropped while its near edge is under the camera
                float dx = Mathf.Max(Mathf.Abs(cp.x - c.centre.x) - 8f, 0f), dz = Mathf.Max(Mathf.Abs(cp.z - c.centre.y) - 8f, 0f);
                float dist = Mathf.Sqrt(dx * dx + dz * dz + cp.y * cp.y);
                if (dist > range) continue;
                float y0 = c.buffer != null ? c.minY : -5f, y1 = c.buffer != null ? c.maxY + 1.4f : 12f;
                var bounds = new Bounds(new Vector3(c.centre.x, (y0 + y1) * 0.5f, c.centre.y), new Vector3(16.5f, y1 - y0, 16.5f));
                if (!GeometryUtility.TestPlanesAABB(planes, bounds)) continue;
                if (c.buffer == null) Build(ref c);
                bounds = new Bounds(new Vector3(c.centre.x, (c.minY + c.maxY + 1.4f) * 0.5f, c.centre.y), new Vector3(16.5f, c.maxY - c.minY + 1.4f, 16.5f));
                // thinning with distance: the nearer, the more of the cell is drawn; the density preset scales the whole thing
                float far = Mathf.Pow(Mathf.InverseLerp(thinStart, range, dist), 0.8f);
                float distKeep = Mathf.Lerp(1f, 0.12f, far);                      // far clumps: fewer, but each one wider, so the field keeps its mass
                float keep = distKeep * Mathf.Lerp(0.55f, 1f, Density);
                bool useFar = meshFar != null && dist > farMeshDistance;
                block.SetFloat("_Boost", Mathf.Clamp(1f / Mathf.Sqrt(Mathf.Max(0.12f, keep)) * (useFar ? 1.3f : 1f), 1f, 3.2f));
                int count = Mathf.Max(1, Mathf.RoundToInt(c.xz.Length * keep));
                block.SetBuffer("_Data", c.buffer);
                var rp = new RenderParams(material)
                {
                    camera = cam, matProps = block, worldBounds = bounds,
                    shadowCastingMode = dist < shadowDistance ? ShadowCastingMode.On : ShadowCastingMode.Off, receiveShadows = false,
                };
                Graphics.RenderMeshPrimitives(rp, useFar ? meshFar : mesh, 0, count);
            }
        }
    }
}
