using UnityEngine;
using YellowFront.Units;

namespace YellowFront.Buildings
{
    /// <summary>
    /// Drives the kit model's state groups (Tools/Blender): Stage1 and Stage2 while a dozer builds, Final when finished, Damaged under half health,
    /// plus the small life: motor-pool door lift when a unit rolls out, antenna sway, chimney smoke. On death the Ruin group is left standing.
    /// </summary>
    [RequireComponent(typeof(Building))]
    public class BuildingStates : MonoBehaviour
    {
        Building building;
        Transform model, stage1, stage2, final, damaged, ruin, door, antenna;
        Vector3 doorRest, antennaPivot;
        float doorOpen;
        int lastQueue;
        int state = -1;

        static Transform Find(Transform root, string n) => root == null ? null : root.Find(n);

        void Awake()
        {
            building = GetComponent<Building>();
            var vis = transform.Find("Visual");
            model = vis != null ? vis.Find("Model") : null;
            if (model == null) { enabled = false; return; }
            // FBX groups can sit one level down, under the root node of the file
            var root = model;
            if (model.Find("Final") == null && model.childCount == 1) root = model.GetChild(0);
            stage1 = Find(root, "Stage1"); stage2 = Find(root, "Stage2"); final = Find(root, "Final");
            damaged = Find(root, "Damaged"); ruin = Find(root, "Ruin"); door = Find(root, "Door"); antenna = Find(root, "Antenna");
            if (ruin != null) ruin.gameObject.SetActive(false);
            if (door != null) doorRest = door.localPosition;
            if (antenna != null) { antennaPivot = antenna.localPosition; }
            if (final == null) enabled = false;
        }

        void OnEnable() { building = building != null ? building : GetComponent<Building>(); }

        void Show(int s)
        {
            if (s == state) return;
            state = s;
            Set(stage1, s == 0); Set(stage2, s == 1);
            Set(final, s >= 2); Set(damaged, s == 3);
        }

        static void Set(Transform t, bool on) { if (t != null && t.gameObject.activeSelf != on) t.gameObject.SetActive(on); }

        void Update()
        {
            if (building.Health == null) return;
            if (!building.IsConstructed)
            {
                float p = building.ConstructionProgress;
                Show(p < 0.45f ? 0 : 1);
                return;
            }
            Show(building.Health.Fraction < 0.5f && damaged != null ? 3 : 2);

            if (door != null)
            {
                int q = building.Queue.Count;
                bool opening = q > 0 && building.FrontProgress > 0.92f || q < lastQueue;
                if (q < lastQueue) doorOpen = 1f;
                lastQueue = q;
                doorOpen = Mathf.MoveTowards(doorOpen, opening ? 1f : 0f, Time.deltaTime * (opening ? 1.2f : 0.35f));
                door.localPosition = doorRest + Vector3.up * (doorOpen * 3.4f);
            }
            if (antenna != null)
            {
                float t = Time.time * 0.9f + transform.position.x;
                antenna.localRotation = Quaternion.Euler(Mathf.Sin(t) * 0.6f, 0f, Mathf.Sin(t * 1.3f + 1f) * 0.8f);
            }
        }

        /// <summary>The standing ruin of a destroyed building, left behind where it stood.</summary>
        public static void SpawnRuin(Building b)
        {
            var vis = b.transform.Find("Visual");
            var model = vis != null ? vis.Find("Model") : null;
            if (model == null) return;
            var root = model;
            if (model.Find("Ruin") == null && model.childCount == 1) root = model.GetChild(0);
            var r = root.Find("Ruin");
            if (r == null) return;
            var copy = Object.Instantiate(model.gameObject, model.position, model.rotation);
            copy.name = "Ruin";
            copy.transform.localScale = model.lossyScale;
            foreach (var c in copy.GetComponentsInChildren<Collider>()) Object.Destroy(c);
            foreach (var bs in copy.GetComponentsInChildren<BuildingStates>()) Object.Destroy(bs);
            var croot = copy.transform;
            if (croot.Find("Final") == null && croot.childCount == 1) croot = croot.GetChild(0);
            foreach (Transform ch in croot) ch.gameObject.SetActive(ch.name == "Ruin");
            Object.Destroy(copy, 240f);
        }
    }
}
