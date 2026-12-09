using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using YellowFront.Core;
using YellowFront.Units;

namespace YellowFront.EditorTools
{
    /// <summary>Builds the prototype skirmish test scene: ground + NavMesh, camera rig, selection manager, test units.</summary>
    public static class SkirmishSceneBuilder
    {
        const string ScenePath = "Assets/_Project/Scenes/Skirmish.unity";
        const string MatDir = "Assets/_Project/Materials";

        [MenuItem("YellowFront/Build Skirmish Test Scene")]
        public static void Build()
        {
            int groundLayer = EnsureLayer("Ground");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // Ground
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.layer = groundLayer;
            ground.transform.localScale = new Vector3(40f, 1f, 40f); // 400 x 400
            ground.GetComponent<MeshRenderer>().sharedMaterial = GetMat("Ground", new Color(0.33f, 0.4f, 0.24f));
            var surface = ground.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.BuildNavMesh();

            // Camera rig
            var mainCam = Camera.main;
            var rig = new GameObject("CameraRig");
            rig.transform.position = Vector3.zero;
            mainCam.transform.SetParent(rig.transform, false);
            rig.AddComponent<RTSCamera>();

            // Selection
            var sel = new GameObject("SelectionManager").AddComponent<SelectionManager>();
            var so = new SerializedObject(sel);
            so.FindProperty("cam").objectReferenceValue = mainCam;
            so.FindProperty("groundMask").intValue = 1 << groundLayer;
            so.ApplyModifiedPropertiesWithoutUndo();

            // Test units
            var unitMat = GetMat("UnitAllied", new Color(0.55f, 0.15f, 0.15f)); // red: USSR placeholder
            var ringMat = GetMat("SelectionRing", new Color(0.3f, 1f, 0.3f));
            var parent = new GameObject("Units").transform;
            for (int i = 0; i < 12; i++)
            {
                var u = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                u.name = $"TestUnit_{i:00}";
                u.transform.SetParent(parent);
                u.transform.position = new Vector3((i % 4 - 1.5f) * 3f, 1f, (i / 4 - 1f) * 3f);
                u.GetComponent<MeshRenderer>().sharedMaterial = unitMat;

                var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                ring.name = "SelectionRing";
                Object.DestroyImmediate(ring.GetComponent<Collider>());
                ring.transform.SetParent(u.transform, false);
                ring.transform.localPosition = new Vector3(0f, -0.98f, 0f);
                ring.transform.localScale = new Vector3(1.8f, 0.01f, 1.8f);
                ring.GetComponent<MeshRenderer>().sharedMaterial = ringMat;

                var agent = u.AddComponent<NavMeshAgent>();
                agent.speed = 6f;
                agent.acceleration = 20f;
                agent.radius = 0.5f;
                u.AddComponent<UnitMover>();
                var s = u.AddComponent<Selectable>();
                var sso = new SerializedObject(s);
                sso.FindProperty("selectionIndicator").objectReferenceValue = ring;
                sso.ApplyModifiedPropertiesWithoutUndo();
            }

            // Place camera for a good starting view
            mainCam.transform.localPosition = new Vector3(0f, 40f, -28f);
            mainCam.transform.localRotation = Quaternion.Euler(55f, 0f, 0f);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"Skirmish test scene built: {ScenePath}");
        }

        static Material GetMat(string name, Color color)
        {
            System.IO.Directory.CreateDirectory(MatDir);
            string path = $"{MatDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = color };
            mat.SetColor("_BaseColor", color);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        static int EnsureLayer(string layerName)
        {
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tagManager.FindProperty("layers");
            for (int i = 8; i < layers.arraySize; i++)
                if (layers.GetArrayElementAtIndex(i).stringValue == layerName) return i;
            for (int i = 8; i < layers.arraySize; i++)
            {
                var p = layers.GetArrayElementAtIndex(i);
                if (string.IsNullOrEmpty(p.stringValue))
                {
                    p.stringValue = layerName;
                    tagManager.ApplyModifiedProperties();
                    return i;
                }
            }
            throw new System.Exception("No free layer slot for " + layerName);
        }
    }
}
