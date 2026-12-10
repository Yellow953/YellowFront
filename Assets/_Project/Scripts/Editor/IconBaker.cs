using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using YellowFront.Buildings;
using YellowFront.Units;

namespace YellowFront.EditorTools
{
    /// <summary>Photographs every unit and building model for the command bar buttons.</summary>
    public static class IconBaker
    {
        const string Dir = "Assets/_Project/Textures/Icons";
        const int Res = 256;

        public static void Bake(UnitData[] units, BuildingData[] buildings)
        {
            System.IO.Directory.CreateDirectory(Dir);
            EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var cam = Camera.main;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.2f, 0.22f, 0.17f);
            cam.fieldOfView = 24f;
            var sun = Object.FindAnyObjectByType<Light>();
            sun.transform.rotation = Quaternion.Euler(40f, -30f, 0f);
            sun.intensity = 1.8f;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.57f, 0.6f);

            foreach (var u in units) Capture(u.name, u.prefab, cam);
            foreach (var b in buildings) Capture(b.name, b.prefab, cam);
            AssetDatabase.Refresh();

            foreach (var u in units) { u.icon = Load(u.name); EditorUtility.SetDirty(u); }
            foreach (var b in buildings) { b.icon = Load(b.name); EditorUtility.SetDirty(b); }
            AssetDatabase.SaveAssets();
        }

        static Sprite Load(string name)
        {
            string path = $"{Dir}/{name}.png";
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            if (imp != null && imp.textureType != TextureImporterType.Sprite)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.mipmapEnabled = false;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static void Capture(string name, GameObject prefab, Camera cam)
        {
            if (prefab == null) return;
            var go = Object.Instantiate(prefab);
            var model = go.transform.Find("Model") != null ? go.transform.Find("Model") : go.transform.Find("Visual");
            foreach (Transform child in go.transform)
                if (child != model) child.gameObject.SetActive(false);   // no rings or health bars in the portrait
            var renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length > 0)
            {
                var bounds = renderers[0].bounds;
                foreach (var r in renderers) bounds.Encapsulate(r.bounds);
                var dir = Quaternion.Euler(28f, -145f, 0f) * Vector3.forward;
                float distance = bounds.extents.magnitude / Mathf.Sin(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 0.9f;
                cam.transform.SetPositionAndRotation(bounds.center - dir * distance, Quaternion.LookRotation(dir));
                cam.farClipPlane = distance * 3f;

                var rt = new RenderTexture(Res, Res, 24);
                var request = new UniversalRenderPipeline.SingleCameraRequest { destination = rt };
                RenderPipeline.SubmitRenderRequest(cam, request);
                var previous = RenderTexture.active;
                RenderTexture.active = rt;
                var tex = new Texture2D(Res, Res, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, Res, Res), 0, 0);
                RenderTexture.active = previous;
                System.IO.File.WriteAllBytes($"{Dir}/{name}.png", tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                rt.Release();
            }
            Object.DestroyImmediate(go);
        }
    }
}
