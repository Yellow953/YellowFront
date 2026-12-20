using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace YellowFront.EditorTools
{
    /// <summary>In-engine scale shots for the building kit: new buildings beside a Tiger and infantry on Kursk, at the game camera.</summary>
    public static class BuildingShots
    {
        static GameObject Fbx(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Models/Buildings/{name}.fbx");

        static GameObject Place(List<GameObject> made, GameObject src, float x, float z, float yaw, Material team)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(src);
            float y = Terrain.activeTerrain != null ? Terrain.activeTerrain.SampleHeight(new Vector3(x, 0, z)) + Terrain.activeTerrain.transform.position.y : 0f;
            go.transform.position = new Vector3(x, y, z);
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            var rs = new List<Renderer>();
            foreach (var r in go.GetComponentsInChildren<Renderer>()) if (r.name != "Flag") rs.Add(r);   // the flag keeps its wind + cloth material
            YellowFront.Units.TeamMaterials.Apply(rs.ToArray(), team);
            made.Add(go);
            return go;
        }

        static void Only(GameObject go, params string[] keep)
        {
            foreach (Transform c in go.transform)
                if (c.name.StartsWith("Stage") || c.name == "Final" || c.name == "Main" || c.name == "Garden")
                    c.gameObject.SetActive(System.Array.IndexOf(keep, c.name) >= 0);
        }

        /// <summary>Triangle counts per kit model, texture memory, and the CPU cost / batches of rendering the pilot set versus the empty field.</summary>
        public static string Measure(float bx = -30f, float bz = -30f)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var n in new[] { "KurskHutIntact", "KurskHutDamaged", "KurskHutBurnt", "GermanHQField" })
            {
                var go = Fbx(n); long tris = 0; var per = new List<string>();
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true)) { long t = mf.sharedMesh.triangles.Length / 3; tris += t; per.Add($"{mf.name}={t}"); }
                sb.AppendLine($"{n}: {tris} tris ({string.Join(", ", per)})");
            }
            long mem = 0;
            foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/_Project/Textures/Buildings" }))
            {
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(g));
                long b = UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t); mem += b;
                sb.AppendLine($"  tex {t.name} {t.width}x{t.height} {t.format} {b / 1024f / 1024f:F1} MB");
            }
            sb.AppendLine($"texture memory total: {mem / 1024f / 1024f:F1} MB");
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Skirmish_Kursk.unity", OpenSceneMode.Single);
            var rig = GameObject.Find("CameraRig"); var cam = rig.GetComponentInChildren<Camera>();
            var teamMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Weathered/TeamGermany_flat_Team.mat");
            rig.transform.position = new Vector3(bx + 6f, 0f, bz - 4f); rig.transform.rotation = Quaternion.identity;
            cam.transform.localPosition = new Vector3(0f, 38f, -38f / Mathf.Tan(48f * Mathf.Deg2Rad)); cam.transform.localRotation = Quaternion.Euler(48f, 0f, 0f);
            cam.ResetProjectionMatrix();
            var rt = new RenderTexture(1920, 1080, 24); cam.targetTexture = rt;
            string Run(string label)
            {
                for (int i = 0; i < 5; i++) cam.Render();
                var w = System.Diagnostics.Stopwatch.StartNew(); const int N = 40;
                for (int i = 0; i < N; i++) cam.Render();
                w.Stop();
                return $"{label}: {w.Elapsed.TotalMilliseconds / N:F2} ms CPU per render, batches {UnityEditor.UnityStats.drawCalls}, tris {UnityEditor.UnityStats.triangles}";
            }
            sb.AppendLine(Run("empty field"));
            var made = new List<GameObject>();
            var hq = Place(made, Fbx("GermanHQField"), bx, bz, 180f, teamMat); Only(hq, "Final");
            Place(made, Fbx("KurskHutIntact"), bx - 26f, bz + 2f, 180f, teamMat);
            sb.AppendLine(Run("with HQ (Final) + 1 hut"));
            for (int i = 0; i < 4; i++) Place(made, Fbx("KurskHutIntact"), bx - 40f - i * 9f, bz + 2f, 180f, teamMat);
            sb.AppendLine(Run("with HQ + 5 huts"));
            cam.targetTexture = null;
            foreach (var g in made) Object.DestroyImmediate(g);
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Skirmish_Kursk.unity", OpenSceneMode.Single);
            return sb.ToString();
        }

        /// <param name="stage">Main, Stage1, Stage2 or Final for the HQ</param>
        public static void Pilot(string tag, string stage = "Final", float bx = -30f, float bz = -30f)
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Skirmish_Kursk.unity", OpenSceneMode.Single);
            var rig = GameObject.Find("CameraRig");
            var cam = rig.GetComponentInChildren<Camera>();
            var teamMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Weathered/TeamGermany_flat_Team.mat");
            var made = new List<GameObject>();
            var hq = Place(made, Fbx("GermanHQField"), bx, bz, 180f, teamMat);
            Only(hq, stage);
            Place(made, Fbx("KurskHutIntact"), bx - 26f, bz + 2f, 180f, teamMat);
            Place(made, Fbx("KurskHutDamaged"), bx - 40f, bz + 2f, 180f, teamMat);
            Place(made, Fbx("KurskHutBurnt"), bx - 54f, bz + 2f, 180f, teamMat);
            var tiger = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Units/GermanPanzerIV.prefab"));
            tiger.transform.position = new Vector3(bx + 17f, 0f, bz - 8f); tiger.transform.rotation = Quaternion.Euler(0f, 215f, 0f);
            tiger.GetComponent<YellowFront.Units.Unit>().ApplyTeamMaterial(teamMat); made.Add(tiger);
            for (int i = 0; i < 6; i++)
            {
                var s = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Units/GermanGrenadier.prefab"));
                s.transform.position = new Vector3(bx - 4f + (i % 3) * 1.6f, 0f, bz - 11f - (i / 3) * 1.6f); s.transform.rotation = Quaternion.Euler(0f, 180f + i * 9f, 0f);
                s.GetComponent<YellowFront.Units.Unit>().ApplyTeamMaterial(teamMat); made.Add(s);
            }
            foreach (var g in made)   // sit units on the terrain
                if (g.GetComponent<YellowFront.Units.Unit>() != null && Terrain.activeTerrain != null)
                    g.transform.position = new Vector3(g.transform.position.x, Terrain.activeTerrain.SampleHeight(g.transform.position) + Terrain.activeTerrain.transform.position.y, g.transform.position.z);

            string dir = Path.GetFullPath("Screenshots/Buildings"); Directory.CreateDirectory(dir);
            var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            // name, centre x, centre z, camera height, yaw
            var shots = new (string n, float x, float z, float h, float yaw)[]
            {
                ("hq", bx + 6f, bz - 4f, 38f, 0f), ("wide", bx - 20f, bz, 74f, 0f), ("huts", bx - 40f, bz - 6f, 30f, 0f), ("close", bx + 4f, bz - 8f, 20f, 25f),
            };
            foreach (var s in shots)
            {
                float pitch = 48f;
                rig.transform.position = new Vector3(s.x, 0f, s.z); rig.transform.rotation = Quaternion.Euler(0f, s.yaw, 0f);
                cam.transform.localPosition = new Vector3(0f, s.h, -s.h / Mathf.Tan(pitch * Mathf.Deg2Rad)); cam.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
                cam.ResetProjectionMatrix();
                cam.targetTexture = rt;
                foreach (var wf in Object.FindObjectsByType<YellowFront.Core.WheatField>(FindObjectsInactive.Exclude)) wf.DrawFor(cam);
                cam.Render();
                RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); tex.Apply(); RenderTexture.active = null; cam.targetTexture = null;
                File.WriteAllBytes($"{dir}/Engine_{tag}_{s.n}.png", tex.EncodeToPNG());
            }
            foreach (var g in made) Object.DestroyImmediate(g);
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Skirmish_Kursk.unity", OpenSceneMode.Single);
            Debug.Log($"[BuildingShots] wrote {shots.Length} shots to {dir}");
        }
    }
}
