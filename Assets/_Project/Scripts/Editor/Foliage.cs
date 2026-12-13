using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace YellowFront.EditorTools
{
    /// <summary>
    /// Builds tree and bush prefabs from alpha-cut leaf cards on tapered trunks.
    /// Textures come from Tools/Terrain/gen_foliage.py.
    /// </summary>
    public static class Foliage
    {
        const string TexDir = "Assets/_Project/Textures/Foliage";
        const string Dir = "Assets/_Project/Models/Foliage";

        public static GameObject Prefab(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{Dir}/{name}.prefab");

        public static void Build()
        {
            System.IO.Directory.CreateDirectory(Dir);
            AssetDatabase.Refresh();
            var bark = Mat("Bark", "Bark", Color.white, false);
            var birchBark = Mat("BirchBark", "BirchBark", Color.white, false);
            var pine = Mat("PineNeedles", "PineBough", new Color(0.92f, 0.95f, 0.88f), true);
            var leaves = Mat("Leaves", "LeafCluster", Color.white, true);
            var birchLeaves = Mat("BirchLeaves", "BirchCluster", Color.white, true);
            var leavesAutumn = Mat("LeavesDry", "BirchCluster", new Color(1.1f, 0.98f, 0.72f), true);
            var bush = Mat("Bush", "BushCluster", Color.white, true);

            Pine("PineA", 1, 11f, bark, pine);
            Pine("PineB", 2, 9f, bark, pine);
            Pine("PineC", 3, 13f, bark, pine);
            Leafy("BirchA", 4, 9f, 3.0f, birchBark, birchLeaves);
            Leafy("BirchB", 5, 10.5f, 3.3f, birchBark, leavesAutumn);
            Leafy("OakB", 16, 8f, 3.6f, bark, leaves);
            Leafy("OakA", 6, 9.5f, 4.3f, bark, leaves);
            Bush("BushA", 7, 1.3f, bush);
            // tall, thin firs that throw long shadows across the steppe
            Pine("SpruceA", 14, 15f, bark, pine, 0.6f);
            Pine("SpruceB", 15, 13f, bark, pine, 0.68f);
            Bush("BushB", 8, 0.9f, bush);
            var snowPine = Mat("SnowNeedles", "PineBoughSnow", Color.white, true);
            var twigs = Mat("Twigs", "Twigs", Color.white, true);
            Pine("SnowPineA", 1, 11f, bark, snowPine);
            Pine("SnowPineB", 2, 9f, bark, snowPine);
            Pine("SnowPineC", 3, 13f, bark, snowPine);
            Leafy("WinterA", 9, 9f, 3.0f, birchBark, twigs);
            Leafy("WinterB", 10, 10f, 3.6f, bark, twigs);
            Bush("BushSnow", 11, 1.1f, twigs);
            // street trees stripped by shellfire
            Leafy("BurntTreeA", 12, 8f, 2.4f, bark, Mat("Charred", "Twigs", new Color(0.42f, 0.36f, 0.32f), true));
            // big separate leaves on a visible frame of branches
            var oak = Mat("LPOak", "LPOak", new Color(0.66f, 0.7f, 0.5f), true);
            var oakPale = Mat("LPOakPale", "LPOakPale", new Color(0.78f, 0.74f, 0.48f), true);
            var birchLeaf = Mat("LPBirch", "LPBirch", new Color(0.82f, 0.7f, 0.46f), true);
            Airy("LPTreeA", 31, 1f, bark, oak);
            Airy("LPTreeB", 32, 0.9f, bark, oakPale);
            Airy("LPTreeC", 33, 1.1f, bark, birchLeaf);
            Airy("LPTreeD", 34, 0.82f, bark, oak);
            AssetDatabase.SaveAssets();
        }

        static void Airy(string name, int seed, float k, Material bark, Material leaves)
        {
            var r = new System.Random(seed);
            var m = new Builder();
            Vector3 fork = new(0.1f, 3.2f, 0f), top = new(-0.1f, 6.2f, 0.1f);
            m.Limb(Vector3.zero, fork * k, 0.3f * k, 0.18f * k, 8);
            m.Limb(fork * k, top * k, 0.18f * k, 0.05f, 6);
            var crown = new Vector3(0f, 5f, 0f) * k;
            for (int i = 0; i < 13; i++)
            {
                float y = 2.4f + i * 0.3f, a = i * 2.4f + seed, len = Range(r, 1.4f, 2.6f) * (1f - (y - 2.4f) / 7f);
                var from = new Vector3(0f, y, 0f) * k;
                var mid = new Vector3(Mathf.Cos(a) * len * 0.6f, y + len * 0.35f, Mathf.Sin(a) * len * 0.6f) * k;
                var end = new Vector3(Mathf.Cos(a + 0.3f) * len, y + len * 0.75f, Mathf.Sin(a + 0.3f) * len) * k;
                m.Limb(from, mid, 0.1f * k, 0.055f * k, 5);
                m.Limb(mid, end, 0.055f * k, 0.015f, 4);
                for (int t = 0; t < 2; t++)
                {
                    var tip = end + new Vector3(Range(r, -0.6f, 0.6f), Range(r, -0.3f, 0.7f), Range(r, -0.6f, 0.6f)) * k;
                    m.Limb(mid, tip, 0.025f, 0.006f, 3);
                    for (int c = 0; c < 17; c++)
                    {
                        var o = new Vector3(Range(r, -1f, 1f), Range(r, -0.7f, 0.9f), Range(r, -1f, 1f));
                        Card(m, r, tip + o * 0.8f * k, crown, Range(r, 0.38f, 0.64f) * k);
                    }
                }
            }
            m.Save(name, bark, leaves);
        }

        static Material Mat(string name, string texture, Color tint, bool cutout)
        {
            string texPath = $"{TexDir}/{texture}.png";
            var imp = (TextureImporter)AssetImporter.GetAtPath(texPath);
            if (imp != null && cutout && !imp.mipMapsPreserveCoverage)
            {
                imp.alphaIsTransparency = true;
                imp.mipMapsPreserveCoverage = true;
                imp.alphaTestReferenceValue = 0.4f;
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.SaveAndReimport();
            }
            string path = $"{Dir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texPath));
            m.SetColor("_BaseColor", tint);
            m.SetFloat("_Smoothness", 0f);
            m.SetFloat("_EnvironmentReflections", 0f);
            m.SetFloat("_SpecularHighlights", 0f);
            m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            m.enableInstancing = true;
            if (cutout)
            {
                m.SetFloat("_AlphaClip", 1f);
                m.SetFloat("_Cutoff", 0.4f);
                m.SetFloat("_Cull", (float)CullMode.Off);
                m.EnableKeyword("_ALPHATEST_ON");
                m.doubleSidedGI = true;
                m.renderQueue = (int)RenderQueue.AlphaTest;
                m.SetOverrideTag("RenderType", "TransparentCutout");
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        sealed class Builder
        {
            public readonly List<Vector3> V = new();
            public readonly List<Vector3> N = new();
            public readonly List<Vector2> U = new();
            public readonly List<int>[] T = { new(), new() };   // 0 = wood, 1 = foliage

            public void Quad(int sub, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 na, Vector3 nb, Vector3 nc, Vector3 nd,
                             float u0 = 0f, float u1 = 1f)
            {
                int i = V.Count;
                V.Add(a); V.Add(b); V.Add(c); V.Add(d);
                N.Add(na.normalized); N.Add(nb.normalized); N.Add(nc.normalized); N.Add(nd.normalized);
                U.Add(new Vector2(u0, 0f)); U.Add(new Vector2(u0, 1f)); U.Add(new Vector2(u1, 1f)); U.Add(new Vector2(u1, 0f));
                T[sub].AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }

            public void Limb(Vector3 from, Vector3 to, float r0, float r1, int seg = 7)
            {
                var axis = (to - from).normalized;
                var side = Vector3.Cross(axis, Mathf.Abs(axis.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
                var other = Vector3.Cross(axis, side);
                for (int k = 0; k < seg; k++)
                {
                    float a = k * Mathf.PI * 2f / seg, b = (k + 1) * Mathf.PI * 2f / seg;
                    Vector3 da = side * Mathf.Cos(a) + other * Mathf.Sin(a), db = side * Mathf.Cos(b) + other * Mathf.Sin(b);
                    Quad(0, from + da * r0, to + da * r1, to + db * r1, from + db * r0, da, da, db, db, k / (float)seg, (k + 1) / (float)seg);
                }
            }

            public void Save(string name, Material wood, Material foliage)
            {
                string meshPath = $"{Dir}/{name}.asset";
                var mesh = new Mesh { name = name };
                mesh.SetVertices(V); mesh.SetNormals(N); mesh.SetUVs(0, U);
                mesh.subMeshCount = 2;
                mesh.SetTriangles(T[0], 0); mesh.SetTriangles(T[1], 1);
                mesh.RecalculateBounds();
                AssetDatabase.DeleteAsset(meshPath);
                AssetDatabase.CreateAsset(mesh, meshPath);

                var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
                go.GetComponent<MeshFilter>().sharedMesh = mesh;
                go.GetComponent<MeshRenderer>().sharedMaterials = new[] { wood != null ? wood : foliage, foliage };
                PrefabUtility.SaveAsPrefabAsset(go, $"{Dir}/{name}.prefab");
                Object.DestroyImmediate(go);
            }
        }

        static float Range(System.Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);

        static void Pine(string name, int seed, float h, Material bark, Material needles, float girth = 1f)
        {
            var r = new System.Random(seed);
            var m = new Builder();
            m.Limb(Vector3.zero, new Vector3(0f, h * 0.94f, 0f), h * 0.028f, 0.03f);
            const int tiers = 13;
            for (int i = 0; i < tiers; i++)
            {
                float t = i / (float)(tiers - 1);
                float y = h * Mathf.Lerp(0.17f, 0.93f, t);
                float len = Mathf.Lerp(h * 0.27f * girth, 0.55f, t);
                int branches = t > 0.75f ? 5 : 7;
                float spin = Range(r, 0f, 6.28f);
                for (int k = 0; k < branches; k++)
                {
                    float a = spin + k * Mathf.PI * 2f / branches + Range(r, -0.25f, 0.25f);
                    float l = len * Range(r, 0.75f, 1.15f);
                    var dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                    var side = new Vector3(dir.z, 0f, -dir.x) * l * 0.36f;
                    var root = new Vector3(0f, y + Range(r, -0.2f, 0.2f), 0f);
                    var mid = root + dir * l * 0.55f + Vector3.down * l * 0.08f;
                    var tip = root + dir * l + Vector3.down * l * 0.3f;
                    var nr = dir * 0.55f + Vector3.up;
                    var nt = dir + Vector3.up * 0.6f;
                    // two segments so the bough bends down towards its tip
                    m.Quad(1, root - side, root + side, mid + side, mid - side, nr, nr, nt, nt, 0f, 0.55f);
                    m.Quad(1, mid - side, mid + side, tip + side, tip - side, nt, nt, nt, nt, 0.55f, 1f);
                }
            }
            // crown spike
            for (int k = 0; k < 3; k++)
            {
                float a = k * Mathf.PI / 3f;
                var side = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.45f;
                Vector3 b = new(0f, h * 0.86f, 0f), top = new(0f, h * 1.05f, 0f);
                var up = Vector3.up;
                m.Quad(1, b - side, b + side, top + side, top - side, up, up, up, up);
            }
            m.Save(name, bark, needles);
        }

        /// <summary>A leaf card facing a random way, lit as if it were part of a ball around the crown centre.</summary>
        static void Card(Builder m, System.Random r, Vector3 pos, Vector3 crown, float size)
        {
            var q = Quaternion.Euler(Range(r, -50f, 50f), Range(r, 0f, 360f), Range(r, -50f, 50f));
            Vector3 x = q * Vector3.right * size * 0.5f, z = q * Vector3.forward * size * 0.5f;
            Vector3 a = pos - x - z, b = pos - x + z, c = pos + x + z, d = pos + x - z;
            Vector3 N(Vector3 p) => (p - crown).normalized + Vector3.up * 0.55f;
            m.Quad(1, a, b, c, d, N(a), N(b), N(c), N(d));
        }

        /// <summary>A broadleaf: a trunk that forks into boughs, each ending in several small sprays of leaves.
        /// The gaps between boughs keep the crown from reading as one round lump.</summary>
        static void Leafy(string name, int seed, float h, float spread, Material bark, Material leaves)
        {
            var r = new System.Random(seed);
            var m = new Builder();
            var fork = new Vector3(0f, h * 0.36f, 0f);
            m.Limb(Vector3.zero, fork, h * 0.034f, h * 0.022f);
            var crown = new Vector3(0f, h * 0.66f, 0f);
            var lead = new Vector3(Range(r, -0.4f, 0.4f), h * 0.84f, Range(r, -0.4f, 0.4f));
            m.Limb(fork, lead, h * 0.02f, 0.04f, 5);
            var clumps = new List<Vector3> { lead, lead + Vector3.up * h * 0.08f };
            const int boughs = 7;
            for (int k = 0; k < boughs; k++)
            {
                float a = k * Mathf.PI * 2f / boughs + Range(r, -0.35f, 0.35f);
                float reach = spread * Range(r, 0.7f, 1.05f);
                var from = Vector3.Lerp(fork, lead, Range(r, 0f, 0.55f));
                var tip = new Vector3(Mathf.Sin(a) * reach, h * Range(r, 0.5f, 0.8f), Mathf.Cos(a) * reach);
                var mid = Vector3.Lerp(from, tip, 0.55f) + Vector3.up * h * 0.05f;
                m.Limb(from, mid, h * 0.012f, h * 0.008f, 4);
                m.Limb(mid, tip, h * 0.008f, 0.02f, 4);
                clumps.Add(tip);
                clumps.Add(mid + new Vector3(Range(r, -0.8f, 0.8f), Range(r, 0.4f, 1.3f), Range(r, -0.8f, 0.8f)));
            }
            foreach (var c in clumps)
                for (int i = 0; i < 9; i++)
                {
                    var o = new Vector3(Range(r, -1f, 1f), Range(r, -0.55f, 0.6f), Range(r, -1f, 1f));
                    Card(m, r, c + o * spread * 0.27f, crown, spread * Range(r, 0.34f, 0.52f));
                }
            m.Save(name, bark, leaves);
        }

        static void Bush(string name, int seed, float radius, Material leaves)
        {
            var r = new System.Random(seed);
            var m = new Builder();
            var centre = new Vector3(0f, radius * 0.25f, 0f);
            for (int i = 0; i < 26; i++)
            {
                var o = new Vector3(Range(r, -1f, 1f), Range(r, 0f, 0.75f), Range(r, -1f, 1f));
                Card(m, r, Vector3.Scale(o, Vector3.one * radius * 0.85f) + Vector3.up * radius * 0.25f, centre, radius * Range(r, 0.75f, 1.2f));
            }
            m.Save(name, null, leaves);
        }
    }
}
