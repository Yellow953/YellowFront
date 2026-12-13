using UnityEngine;

namespace YellowFront.Units
{
    /// <summary>Gold chevrons floating over a veteran unit.</summary>
    public class RankPips : MonoBehaviour
    {
        static Material gold;
        Transform cam;

        public static void Show(Unit unit, int rank)
        {
            var old = unit.transform.Find("Rank");
            if (old != null) Destroy(old.gameObject);
            var root = new GameObject("Rank");
            root.transform.SetParent(unit.transform, false);
            root.transform.localPosition = new Vector3(0f, unit.Data.armor != ArmorType.Infantry ? 4.4f : 4f, 0f);
            root.AddComponent<RankPips>();
            // an asset rather than Shader.Find, so the shader is not stripped from player builds
            if (gold == null) gold = Resources.Load<Material>("Fx/RankGold");
            for (int i = 0; i < rank; i++)
                foreach (var side in new[] { -1f, 1f })
                {
                    var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    Destroy(q.GetComponent<Collider>());
                    q.transform.SetParent(root.transform, false);
                    q.transform.localPosition = new Vector3(side * 0.17f, i * 0.28f, 0f);
                    q.transform.localRotation = Quaternion.Euler(0f, 0f, -side * 32f);
                    q.transform.localScale = new Vector3(0.45f, 0.13f, 1f);
                    q.GetComponent<MeshRenderer>().sharedMaterial = gold;
                }
        }

        void LateUpdate()
        {
            if (cam == null && Camera.main != null) cam = Camera.main.transform;
            if (cam != null) transform.rotation = cam.rotation;
        }
    }
}
