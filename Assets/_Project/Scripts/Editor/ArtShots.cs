using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace YellowFront.EditorTools
{
    /// <summary>Renders the fixed comparison shots for the art pass: ArtShots.Run("Kursk","before").</summary>
    public static class ArtShots
    {
        // name, rig x, rig z, yaw, camera height
        static readonly (string n, float x, float z, float yaw, float h)[] Spots =
        {
            ("hq", 0f, -48f, 0f, 74f),
            ("pile", -36f, -60f, 0f, 22f),
            ("across", -92f, -80f, 35f, 28f),
            ("patch", -80f, -48f, 0f, 74f),
            ("patchclose", -76f, -42f, 20f, 18f),
            ("patchgrass", -62f, -52f, 80f, 20f),
            ("meadow", -97f, 14f, 0f, 20f),
            ("windmill", -74f, 24f, 0f, 40f),
            ("fallow", 150f, -135f, 0f, 40f),
            ("sun", 108f, -66f, 0f, 22f),
            ("weeds", -64f, -44f, 70f, 26f),
            ("village", -24f, -12f, 0f, 42f),
            ("ruins", -87f, 0f, 0f, 46f),
            ("pile2", -56f, -3f, 0f, 20f),
            ("vill2", -87f, -4f, 0f, 60f),
            ("ruinA", -108f, -14f, 0f, 19f),
            ("burnt", -86f, 14f, 0f, 19f),
            ("ruinD", -44f, 16f, 0f, 19f),
            ("field", -100f, -50f, 0f, 50f),
            ("wide", 0f, 0f, 0f, 112f),
            ("closeup", -24f, 6f, 20f, 17f),
            ("berm", 40f, -48f, 0f, 45f),
            ("ravine", 138f, 30f, 90f, 60f),
            ("mvillage", -112f, -4f, 0f, 44f), ("medge", -120f, -120f, 20f, 60f), ("mbirch", 190f, 70f, 90f, 50f), ("mriver", -3f, -26f, 0f, 38f), ("mchurch", -84f, 14f, 0f, 40f), ("mfactory", 100f, 10f, 0f, 50f), ("mrail", -44f, 36f, 0f, 40f), ("mtrench", 0f, 14f, 0f, 44f), ("base1", 0f, -62f, 0f, 56f), ("base2", 0f, 70f, 180f, 56f), ("gate", 0f, 22f, 0f, 44f), ("reich", -25f, 24f, 0f, 40f), ("canal", 44f, 2f, 270f, 34f),
            ("fight", 44f, -30f, 0f, 36f), ("flak", 120f, 90f, 40f, 70f), ("garden", -120f, 60f, 90f, 42f), ("plaza", -12f, -10f, 0f, 34f), ("ube", 17f, -50f, 0f, 30f),
            ("bp_wide", -44f, -42f, 0f, 74f), ("bp_mid", -44f, -42f, 0f, 40f), ("bp_close", -44f, -38f, 25f, 18f), ("bp_east", -26f, -30f, 90f, 24f),
            ("bp_gap", -57f, -68f, 0f, 22f), ("bp_mount", -26f, -42f, 160f, 22f), ("bp_corner", -40f, -30f, 215f, 16f),
        };

        public static string Only;   // comma list of spot names to render, null = all

        /// <summary>Both factions side by side (HQ, barracks, war factory, tank) on Kursk grass, with whatever team materials the project holds now.</summary>
        public static void Factions(string tag)
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Skirmish_Kursk.unity", OpenSceneMode.Single);
            var rig = GameObject.Find("CameraRig");
            var cam = rig.GetComponentInChildren<Camera>();
            var made = new System.Collections.Generic.List<GameObject>();
            string[] ids = { "HQ", "Barracks", "MotorPool" };
            for (int f = 0; f < 2; f++)
            {
                string pre = f == 0 ? "German" : "Soviet";
                var teamMat = AssetDatabase.LoadAssetAtPath<Material>($"Assets/_Project/Materials/Weathered/{(f == 0 ? "TeamSlot1" : "TeamSlot2")}_flat_Team.mat")
                              ?? AssetDatabase.LoadAssetAtPath<Material>($"Assets/_Project/Materials/{(f == 0 ? "TeamSlot1" : "TeamSlot2")}.mat");
                for (int i = 0; i < ids.Length; i++)
                {
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/Buildings/{pre}{ids[i]}.prefab"));
                    go.transform.position = new Vector3(-30f + i * 30f, 0f, f == 0 ? 20f : -20f);
                    go.GetComponent<YellowFront.Buildings.Building>().ApplyTeamMaterial(teamMat);
                    made.Add(go);
                }
                foreach (var t in new[] { f == 0 ? "GermanPanzerIV" : "SovietT34" })
                {
                    var u = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/Units/{t}.prefab"));
                    u.transform.position = new Vector3(40f, 0f, f == 0 ? 20f : -20f);
                    u.GetComponent<YellowFront.Units.Unit>().ApplyTeamMaterial(teamMat);
                    made.Add(u);
                }
            }
            rig.transform.position = new Vector3(5f, 0f, 0f); rig.transform.rotation = Quaternion.identity;
            cam.transform.localPosition = new Vector3(0f, 74f, -66f); cam.transform.localRotation = Quaternion.Euler(48f, 0f, 0f);
            cam.ResetProjectionMatrix();
            string dir = Path.GetFullPath("Screenshots/ArtPass"); Directory.CreateDirectory(dir);
            var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); RenderTexture.active = null; cam.targetTexture = null;
            File.WriteAllBytes($"{dir}/Factions_{tag}.png", tex.EncodeToPNG());
            foreach (var g in made) Object.DestroyImmediate(g);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Skirmish_Kursk.unity", OpenSceneMode.Single);   // reload: nothing from this shot is saved
        }

        /// <summary>Average on-screen colour (hex) of the ground at each point, seen from the default zoom (h 74), with the camera on the point and a 90 px block around it.
        /// Works in Edit and Play mode, so the two can be compared. pts: "name:x:z;name:x:z".</summary>
        public static string Measure(string pts, float h = 74f, float yaw = 0f)
        {
            var rig = GameObject.Find("CameraRig");
            var cam = rig.GetComponentInChildren<Camera>();
            var so = new SerializedObject(rig.GetComponent<YellowFront.Core.RTSCamera>());
            float pn = so.FindProperty("pitchNear").floatValue, pf = so.FindProperty("pitchFar").floatValue, hmin = so.FindProperty("minHeight").floatValue, hmax = so.FindProperty("maxHeight").floatValue;
            float pitch = Mathf.Lerp(pn, pf, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(hmin, hmax, h)));
            var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            var sb = new System.Text.StringBuilder();
            string dir = Path.GetFullPath("Screenshots/ArtPass"); Directory.CreateDirectory(dir);
            foreach (var e in pts.Split(';'))
            {
                var f = e.Split(':'); float x = float.Parse(f[1]), z = float.Parse(f[2]);
                rig.transform.position = new Vector3(x, 0f, z); rig.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                cam.transform.localPosition = new Vector3(0f, h, -h / Mathf.Tan(pitch * Mathf.Deg2Rad)); cam.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
                cam.ResetProjectionMatrix(); { var pm = cam.projectionMatrix; pm.m12 = -UI.ConsoleFrame.Base / 1080f; cam.projectionMatrix = pm; }
                cam.targetTexture = rt;
                foreach (var wf in Object.FindObjectsByType<YellowFront.Core.WheatField>(FindObjectsInactive.Exclude)) wf.DrawFor(cam);
                cam.Render();
                RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); tex.Apply(); RenderTexture.active = null;
                var t = Terrain.activeTerrain; float gy = t != null ? t.SampleHeight(new Vector3(x, 0f, z)) + t.transform.position.y : 0f;
                var sp = cam.WorldToScreenPoint(new Vector3(x, gy, z));
                cam.targetTexture = null;
                int cx = Mathf.Clamp((int)sp.x, 45, 1875), cy = Mathf.Clamp((int)sp.y, 45, 1035);
                var px = tex.GetPixels(cx - 45, cy - 45, 90, 90); float r = 0, g = 0, b = 0;
                foreach (var c in px) { r += c.r; g += c.g; b += c.b; }
                r /= px.Length; g /= px.Length; b /= px.Length;
                sb.Append($"{f[0]} #{(int)(Mathf.LinearToGammaSpace(0f) + r * 255 + 0.5f):X2}{(int)(g * 255 + 0.5f):X2}{(int)(b * 255 + 0.5f):X2} ");
                File.WriteAllBytes($"{dir}/M_{f[0]}.png", tex.EncodeToPNG());
            }
            Object.Destroy(rt);
            return sb.ToString();
        }

        static Texture2D prevWind;

        /// <summary>Play-mode 1080p screenshot for the overnight report: Screenshots/Overnight/&lt;map&gt;_&lt;name&gt;.png. Fog of war is switched off so the whole map shows.</summary>
        public static string Overnight(string map, string name, float x, float z, float yaw, float h)
        {
            var rig = GameObject.Find("CameraRig");
            var cam = rig.GetComponentInChildren<Camera>();
            var fog = GameObject.Find("FogOfWar"); if (fog != null) fog.SetActive(false);
            var so = new SerializedObject(rig.GetComponent<YellowFront.Core.RTSCamera>());
            float pn = so.FindProperty("pitchNear").floatValue, pf = so.FindProperty("pitchFar").floatValue, hmin = so.FindProperty("minHeight").floatValue, hmax = so.FindProperty("maxHeight").floatValue;
            float pitch = Mathf.Lerp(pn, pf, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(hmin, hmax, h)));
            rig.transform.position = new Vector3(x, 0f, z); rig.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            cam.transform.localPosition = new Vector3(0f, h, -h / Mathf.Tan(pitch * Mathf.Deg2Rad)); cam.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); tex.Apply(); RenderTexture.active = null; cam.targetTexture = null;
            string dir = Path.GetFullPath("Screenshots/Overnight"); Directory.CreateDirectory(dir);
            File.WriteAllBytes($"{dir}/{map}_{name}.png", tex.EncodeToPNG());
            Object.Destroy(rt); Object.Destroy(tex);
            return name;
        }

        /// <summary>Play-mode wind check: renders the steppe/wheat spot, saves it, and returns how much it differs from the previous call (mean absolute pixel difference, 0-255).</summary>
        public static string WindFrame(string tag, int i, float x = -62f, float z = -52f, float yaw = 80f, float h = 20f)
        {
            var rig = GameObject.Find("CameraRig");
            var cam = rig.GetComponentInChildren<Camera>();
            var so = new SerializedObject(rig.GetComponent<YellowFront.Core.RTSCamera>());
            float pn = so.FindProperty("pitchNear").floatValue, pf = so.FindProperty("pitchFar").floatValue, hmin = so.FindProperty("minHeight").floatValue, hmax = so.FindProperty("maxHeight").floatValue;
            float pitch = Mathf.Lerp(pn, pf, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(hmin, hmax, h)));
            rig.transform.position = new Vector3(x, 0f, z); rig.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            cam.transform.localPosition = new Vector3(0f, h, -h / Mathf.Tan(pitch * Mathf.Deg2Rad)); cam.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            var rt = new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32);
            var tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
            cam.targetTexture = rt;
            foreach (var wf in Object.FindObjectsByType<YellowFront.Core.WheatField>(FindObjectsInactive.Exclude)) wf.DrawFor(cam);
            cam.Render();
            RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); tex.Apply(); RenderTexture.active = null; cam.targetTexture = null;
            string dir = Path.GetFullPath("Screenshots/ArtPass"); Directory.CreateDirectory(dir);
            File.WriteAllBytes($"{dir}/Wind_{tag}_{i}.png", tex.EncodeToPNG());
            float diff = -1f;
            if (prevWind != null)
            {
                var a = prevWind.GetRawTextureData<byte>(); var b = tex.GetRawTextureData<byte>(); long sum = 0;
                for (int k = 0; k < a.Length; k++) sum += System.Math.Abs(a[k] - b[k]);
                diff = sum / (float)a.Length;
            }
            prevWind = tex; Object.Destroy(rt);
            return $"frame {i} t={Time.time:F2}s meanAbsDiff vs previous = {diff:F3}";
        }

        public static void Run(string map, string tag, bool reopen = true)
        {
            if (reopen) EditorSceneManager.OpenScene($"Assets/_Project/Scenes/Skirmish_{map}.unity", OpenSceneMode.Single);
            var rig = GameObject.Find("CameraRig");
            var cam = rig.GetComponentInChildren<Camera>();
            var rts = rig.GetComponent<YellowFront.Core.RTSCamera>();
            var so = new SerializedObject(rts);
            float pn = so.FindProperty("pitchNear").floatValue, pf = so.FindProperty("pitchFar").floatValue, hmin = so.FindProperty("minHeight").floatValue, hmax = so.FindProperty("maxHeight").floatValue;
            string dir = Path.GetFullPath("Screenshots/ArtPass");
            Directory.CreateDirectory(dir);
            var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            foreach (var s in Spots)
            {
                if (Only != null && System.Array.IndexOf(Only.Split(','), s.n) < 0) continue;
                float pitch = Mathf.Lerp(pn, pf, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(hmin, hmax, s.h)));
                rig.transform.position = new Vector3(s.x, 0f, s.z);
                rig.transform.rotation = Quaternion.Euler(0f, s.yaw, 0f);
                cam.transform.localPosition = new Vector3(0f, s.h, -s.h / Mathf.Tan(pitch * Mathf.Deg2Rad));
                cam.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
                cam.ResetProjectionMatrix(); { var pm = cam.projectionMatrix; pm.m12 = -UI.ConsoleFrame.Base / 1080f; cam.projectionMatrix = pm; }
                cam.targetTexture = rt;
                foreach (var wf in Object.FindObjectsByType<YellowFront.Core.WheatField>(FindObjectsInactive.Exclude)) wf.DrawFor(cam);
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
                tex.Apply();
                RenderTexture.active = null;
                cam.targetTexture = null;
                File.WriteAllBytes($"{dir}/{map}_{tag}_{s.n}.png", tex.EncodeToPNG());
            }
            Debug.Log($"ArtShots: wrote {Spots.Length} shots to {dir}");
        }
    }
}
