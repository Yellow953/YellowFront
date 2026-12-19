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
            ("hq", 0f, -48f, 0f, 57f),
            ("village", -24f, -12f, 0f, 42f),
            ("field", -100f, -50f, 0f, 50f),
            ("wide", 0f, 0f, 0f, 112f),
            ("closeup", -24f, 6f, 20f, 17f),
            ("berm", 40f, -48f, 0f, 45f),
            ("ravine", 138f, 30f, 90f, 60f),
        };

        public static void Run(string map, string tag)
        {
            EditorSceneManager.OpenScene($"Assets/_Project/Scenes/Skirmish_{map}.unity", OpenSceneMode.Single);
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
                float pitch = Mathf.Lerp(pn, pf, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(hmin, hmax, s.h)));
                rig.transform.position = new Vector3(s.x, 0f, s.z);
                rig.transform.rotation = Quaternion.Euler(0f, s.yaw, 0f);
                cam.transform.localPosition = new Vector3(0f, s.h, -s.h / Mathf.Tan(pitch * Mathf.Deg2Rad));
                cam.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
                cam.targetTexture = rt;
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
