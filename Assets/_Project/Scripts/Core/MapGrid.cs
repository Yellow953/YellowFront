using UnityEngine;

namespace YellowFront.Core
{
    /// <summary>
    /// 2 m grid of blocked cells built from VisionBlockers. Used for line of sight: fog of war, target acquisition,
    /// firing, AI vision and building placement all go through here so terrain behaves the same everywhere.
    /// </summary>
    public class MapGrid : MonoBehaviour
    {
        public static MapGrid Instance { get; private set; }

        [SerializeField] float mapHalfExtent = 200f;
        [SerializeField] float cellSize = 2f;

        int n;
        bool[] blocked;

        public float CellSize => cellSize;
        public int Size => n;

        void Awake()
        {
            Instance = this;
            n = Mathf.CeilToInt(mapHalfExtent * 2f / cellSize);
            blocked = new bool[n * n];
        }

        // Start, not Awake: every blocker must be enabled before we rasterise them.
        void Start()
        {
            foreach (var b in VisionBlocker.All)
            {
                var bounds = b.Bounds;
                int x0 = Cell(bounds.min.x), x1 = Cell(bounds.max.x);
                int z0 = Cell(bounds.min.z), z1 = Cell(bounds.max.z);
                for (int z = z0; z <= z1; z++)
                    for (int x = x0; x <= x1; x++)
                        if (x >= 0 && z >= 0 && x < n && z < n) blocked[z * n + x] = true;
            }
        }

        /// <summary>A building has fallen: its cells no longer block sight.</summary>
        public void Clear(Bounds bounds)
        {
            for (int z = Cell(bounds.min.z); z <= Cell(bounds.max.z); z++)
                for (int x = Cell(bounds.min.x); x <= Cell(bounds.max.x); x++)
                    if (x >= 0 && z >= 0 && x < n && z < n) blocked[z * n + x] = false;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        int Cell(float world) => Mathf.FloorToInt((world + mapHalfExtent) / cellSize);

        public bool IsBlockedCell(int x, int z) => x >= 0 && z >= 0 && x < n && z < n && blocked[z * n + x];

        public bool IsBlocked(Vector3 p) => IsBlockedCell(Cell(p.x), Cell(p.z));

        /// <summary>True if no blocked cell lies between the two points (their own cells are ignored).</summary>
        public bool HasLineOfSight(Vector3 a, Vector3 b)
        {
            int ax = Cell(a.x), az = Cell(a.z), bx = Cell(b.x), bz = Cell(b.z);
            float dx = b.x - a.x, dz = b.z - a.z;
            float dist = Mathf.Sqrt(dx * dx + dz * dz);
            int steps = Mathf.CeilToInt(dist / (cellSize * 0.5f));
            for (int i = 1; i < steps; i++)
            {
                float t = i / (float)steps;
                int x = Cell(a.x + dx * t), z = Cell(a.z + dz * t);
                if ((x == ax && z == az) || (x == bx && z == bz)) continue;
                if (IsBlockedCell(x, z)) return false;
            }
            return true;
        }
    }
}
