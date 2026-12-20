using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace YellowFront.EditorTools
{
    /// <summary>Renders a full German or Soviet base (every player building in its Final state) from the RTS camera: Screenshots/Buildings/InGame_*.png.</summary>
    public static class BaseShots
    {
        public static void Run(string tag, string state = "Final")
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Skirmish_Kursk.unity", OpenSceneMode.Single);
            var rig = GameObject.Find("CameraRig");
            var cam = rig.GetComponentInChildren<Camera>();
            string dir = Path.GetFullPath("Screenshots/Buildings"); Directory.CreateDirectory(dir);
            for (int f = 0; f < 2; f++)
            {
                string pre = f == 0 ? "German" : "Soviet";
                var team = AssetDatabase.LoadAssetAtPath<Material>($"Assets/_Project/Materials/Weathered/{(f == 0 ? "TeamSlot1" : "TeamSlot2")}_flat_Team.mat");
                var made = new System.Collections.Generic.List<GameObject>();
                // (building, x, z) around a base centre; fronts face +z
                (string, float, float)[] lay = { ("HQ", 0, 14), ("Barracks", -25, -8), ("MotorPool", 3, -12), ("Depot", 30, -2), ("Plant", 30, -22), ("House", -24, -28), ("House", -12, -28), ("Bunker", -38, 12), ("Bunker", 38, 14) };
                foreach (var (id, x, z) in lay)
                {
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/Buildings/{pre}{id}.prefab"));
                    go.transform.position = new Vector3(x, Building(x, z), z);
                    foreach (var t in go.GetComponentsInChildren<Transform>(true))
                        if (t.name is "Stage1" or "Stage2" or "Damaged" or "Ruin" or "Final" && t.parent.parent != null && t.parent.parent.name == "Visual")
                            t.gameObject.SetActive(t.name == state);
                    foreach (var sc in go.GetComponentsInChildren<Transform>(true)) if (sc.name == "Scaffold") sc.gameObject.SetActive(state.StartsWith("Stage"));
                    if (team != null) go.GetComponent<YellowFront.Buildings.Building>().ApplyTeamMaterial(team);
                    made.Add(go);
                }
                rig.transform.position = new Vector3(0f, 0f, -14f); rig.transform.rotation = Quaternion.identity;
                cam.transform.localPosition = new Vector3(0f, 74f, -68f); cam.transform.localRotation = Quaternion.Euler(48f, 0f, 0f);
                cam.ResetProjectionMatrix();
                var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
                var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
                cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); RenderTexture.active = null; cam.targetTexture = null;
                File.WriteAllBytes($"{dir}/InGame_{pre}_{tag}.png", tex.EncodeToPNG());
                foreach (var g in made) Object.DestroyImmediate(g);
            }
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Skirmish_Kursk.unity", OpenSceneMode.Single);
        }

        static float Building(float x, float z) { var t = Terrain.activeTerrain; return t != null ? t.SampleHeight(new Vector3(x, 0, z)) + t.transform.position.y : 0f; }
    }
}
