using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using YellowFront.Core;

namespace YellowFront.EditorTools
{
    /// <summary>Builds the particle prefabs in Resources/Fx from the soft puff texture.</summary>
    public static class FxBuilder
    {
        const string Dir = "Assets/_Project/Resources/Fx";
        static Material smoke, glow;

        public static void Build()
        {
            System.IO.Directory.CreateDirectory(Dir);
            AssetDatabase.Refresh();
            smoke = Mat("Smoke", false);
            glow = Mat("Glow", true);

            var dark = new Color(0.12f, 0.11f, 0.1f, 0.75f);
            var grey = new Color(0.55f, 0.52f, 0.47f, 0.5f);
            var dust = new Color(0.42f, 0.34f, 0.24f, 0.7f);
            var flame = new Color(1f, 0.62f, 0.18f, 1f);

            Save("MuzzleCannon", root =>
            {
                Burst(root, glow, flame, 7, 0.07f, 0.12f, 0.8f, 1.7f, 9f, 8f);
                Burst(root, smoke, grey, 14, 0.8f, 1.8f, 0.7f, 2.0f, 4f, 22f);
                Light(root, flame, 16f, 9f, 0.14f, false);
            });
            Save("MuzzleRifle", root =>
            {
                Burst(root, glow, flame, 3, 0.04f, 0.07f, 0.25f, 0.55f, 4f, 8f);
                Burst(root, smoke, grey, 3, 0.3f, 0.7f, 0.2f, 0.6f, 1.5f, 20f);
            });
            Save("HitCannon", root =>
            {
                Burst(root, glow, flame, 10, 0.1f, 0.22f, 1.0f, 2.4f, 6f, 80f);
                Burst(root, smoke, dust, 16, 0.7f, 1.7f, 0.9f, 2.6f, 5f, 55f);
                Burst(root, smoke, dark, 8, 1.2f, 2.4f, 1.2f, 2.8f, 2f, 30f);
                Light(root, flame, 12f, 8f, 0.2f, false);
            });
            Save("HitRifle", root => Burst(root, smoke, dust, 3, 0.25f, 0.6f, 0.2f, 0.55f, 1.8f, 45f));
            Save("Explosion", root =>
            {
                Burst(root, glow, flame, 26, 0.25f, 0.6f, 1.6f, 3.8f, 7f, 85f);
                Burst(root, smoke, dark, 26, 2f, 4.5f, 1.8f, 4.5f, 4f, 40f);
                Burst(root, smoke, dust, 20, 1f, 2.2f, 1.2f, 3f, 8f, 85f);
                Light(root, flame, 24f, 14f, 0.45f, false);
            });
            var sparks = new Color(1f, 0.78f, 0.35f, 1f);
            var soil = new Color(0.2f, 0.15f, 0.1f, 0.95f);
            Save("MuzzleHowitzer", root =>
            {
                Burst(root, glow, flame, 14, 0.09f, 0.16f, 1.4f, 3.0f, 12f, 10f);
                Burst(root, smoke, grey, 24, 1.4f, 3.2f, 1.2f, 3.4f, 6f, 24f);
                Light(root, flame, 24f, 13f, 0.16f, false);
            });
            // a shell: white flash, a tall column of earth, clods thrown out, smoke that hangs
            Save("BlastShell", root =>
            {
                Burst(root, glow, sparks, 8, 0.06f, 0.12f, 3f, 6f, 1f, 80f);
                Burst(root, glow, flame, 14, 0.2f, 0.45f, 1.2f, 3f, 6f, 60f);
                Column(root, smoke, soil, 22, 0.6f, 1.3f, 0.8f, 2.2f, 17f, 16f, 1.2f);
                Column(root, smoke, soil, 40, 0.6f, 1.2f, 0.15f, 0.45f, 14f, 55f, 2.6f);
                Burst(root, smoke, dust, 18, 1.2f, 2.6f, 1.6f, 3.6f, 9f, 85f);
                Burst(root, smoke, dark, 10, 2.5f, 5f, 2f, 4f, 2.5f, 30f);
                Light(root, flame, 20f, 14f, 0.25f, false);
            });
            // a bomb: the same, far bigger, with a rolling fireball
            Save("BlastBomb", root =>
            {
                Burst(root, glow, sparks, 10, 0.08f, 0.16f, 6f, 11f, 1f, 80f);
                Burst(root, glow, flame, 40, 0.35f, 0.9f, 2.5f, 5.5f, 9f, 75f);
                Column(root, smoke, soil, 34, 0.9f, 1.8f, 1.4f, 3.6f, 24f, 20f, 1.4f);
                Column(root, smoke, soil, 70, 0.8f, 1.7f, 0.2f, 0.6f, 20f, 60f, 2.8f);
                Column(root, glow, sparks, 30, 0.4f, 1f, 0.12f, 0.3f, 24f, 65f, 2f);
                Burst(root, smoke, dust, 34, 1.6f, 3.4f, 2.5f, 5.5f, 16f, 88f);
                Burst(root, smoke, dark, 30, 3.5f, 7f, 3f, 6.5f, 5f, 35f);
                Light(root, flame, 36f, 20f, 0.6f, false);
            });
            Save("BlastRocket", root =>
            {
                Burst(root, glow, sparks, 5, 0.05f, 0.1f, 2f, 4f, 1f, 80f);
                Burst(root, glow, flame, 18, 0.2f, 0.5f, 1.2f, 2.8f, 7f, 70f);
                Column(root, smoke, soil, 16, 0.5f, 1.1f, 0.5f, 1.4f, 11f, 40f, 1.8f);
                Burst(root, smoke, dark, 12, 1.6f, 3.4f, 1.6f, 3.4f, 3f, 45f);
                Light(root, flame, 16f, 11f, 0.25f, false);
            });
            Save("FlakBurst", root =>
            {
                Burst(root, glow, flame, 3, 0.04f, 0.09f, 0.8f, 1.6f, 1f, 80f);
                Burst(root, smoke, new Color(0.09f, 0.09f, 0.09f, 0.8f), 6, 0.9f, 1.8f, 0.8f, 1.8f, 1.2f, 85f);
            });
            Save("RocketTrail", root =>
            {
                var ps = NewSystem(root, smoke, new Color(0.78f, 0.75f, 0.7f, 0.65f));
                var main = ps.main;
                main.duration = 4f; main.loop = true;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.45f, 1.1f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0f, 0.4f);
                var em = ps.emission; em.rateOverTime = 0f; em.rateOverDistance = 2.2f;
                var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = 0.1f;
            }, true);
            Solid("Ordnance", "Universal Render Pipeline/Lit", new Color(0.13f, 0.14f, 0.1f));
            var streakMat = Mat("Streak", true);
            streakMat.SetTexture("_BaseMap", null);
            Save("Fire", root =>
            {
                Loop(root, glow, new Color(1f, 0.52f, 0.12f, 1f), 30f, 0.5f, 1.1f, 1.2f, 2.4f, 1.4f, 0.9f);
                Loop(root, smoke, new Color(0.045f, 0.042f, 0.04f, 0.9f), 13f, 5f, 8f, 2.2f, 4.2f, 2.6f, 0.5f);
                Light(root, flame, 9f, 3.5f, 1f, true);
            }, true);
            const string goldPath = "Assets/_Project/Resources/Fx/RankGold.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(goldPath) == null)
            {
                var gold = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                gold.SetColor("_BaseColor", new Color(1f, 0.8f, 0.2f));
                AssetDatabase.CreateAsset(gold, goldPath);
            }
            Save("Snowfall", root => Drift(root, smoke, new Color(1f, 1f, 1f, 0.9f), 700f, 0.09f, 0.2f, 3.2f), true);
            Save("Ash", root => Drift(root, smoke, new Color(0.18f, 0.16f, 0.14f, 0.7f), 130f, 0.07f, 0.2f, 1.1f), true);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Earth and fragments thrown up in a cone and pulled back down.</summary>
        static void Column(GameObject root, Material mat, Color color, int count, float life0, float life1, float size0, float size1,
                           float speed, float cone, float gravity)
        {
            var ps = NewSystem(root, mat, color);
            var main = ps.main;
            main.duration = 0.2f; main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life0, life1);
            main.startSize = new ParticleSystem.MinMaxCurve(size0, size1);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.35f, speed);
            main.gravityModifier = gravity;
            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = cone; shape.radius = 0.4f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
        }

        static void Solid(string name, string shader, Color color)
        {
            string path = $"{Dir}/{name}.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return;
            var m = new Material(Shader.Find(shader));
            m.SetColor("_BaseColor", color);
            AssetDatabase.CreateAsset(m, path);
        }

        /// <summary>A thin, slow column for smouldering ruins: a handful of big soft puffs that fade out; the quality preset scales it (QualitySmoke).</summary>
        public static void BuildRuinSmoke()
        {
            smoke = Mat("Smoke", false);
            Save("RuinSmoke", root =>
            {
                Loop(root, smoke, new Color(0.34f, 0.32f, 0.3f, 0.2f), 2.2f, 7f, 10f, 1.1f, 2.6f, 0.9f, 0.12f);
                root.AddComponent<QualitySmoke>();
            }, true);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Flakes falling through a wide box above the view.</summary>
        static void Drift(GameObject root, Material mat, Color color, float rate, float size0, float size1, float fall)
        {
            var ps = NewSystem(root, mat, color);
            var main = ps.main;
            main.duration = 5f; main.loop = true; main.prewarm = true;
            main.startLifetime = 34f / fall;
            main.startSize = new ParticleSystem.MinMaxCurve(size0, size1);
            main.startSpeed = 0f;
            main.maxParticles = 12000;
            var em = ps.emission; em.rateOverTime = rate;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.position = new Vector3(0f, 30f, 8f);
            shape.scale = new Vector3(110f, 1f, 90f);
            var move = ps.velocityOverLifetime;
            move.enabled = true; move.space = ParticleSystemSimulationSpace.World;
            move.x = new ParticleSystem.MinMaxCurve(0.2f, 1.4f);
            move.y = new ParticleSystem.MinMaxCurve(-fall * 1.2f, -fall * 0.8f);
            move.z = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);
            var fade = ps.colorOverLifetime; fade.enabled = false;
            var grow = ps.sizeOverLifetime; grow.enabled = false;
        }

        static Material Mat(string name, bool additive)
        {
            string path = $"{Dir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); AssetDatabase.CreateAsset(m, path); }
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Textures/Foliage/Puff.png"));
            m.SetColor("_BaseColor", additive ? new Color(1.6f, 1.4f, 1.2f, 1f) : Color.white);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", additive ? 2f : 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_ZWrite", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent + (additive ? 20 : 10);
            EditorUtility.SetDirty(m);
            return m;
        }

        static void Save(string name, System.Action<GameObject> fill, bool looping = false)
        {
            var root = new GameObject(name);
            // the root system only keeps the effect alive until every child has finished, then removes it
            var ps = root.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 1f; main.loop = looping; main.playOnAwake = true;
            main.stopAction = looping ? ParticleSystemStopAction.None : ParticleSystemStopAction.Destroy;
            var em = ps.emission; em.enabled = false;
            ps.GetComponent<ParticleSystemRenderer>().enabled = false;
            fill(root);
            PrefabUtility.SaveAsPrefabAsset(root, $"{Dir}/{name}.prefab");
            Object.DestroyImmediate(root);
        }

        static ParticleSystem NewSystem(GameObject root, Material mat, Color color)
        {
            var go = new GameObject("p");
            go.transform.SetParent(root.transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.startColor = color;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var fade = ps.colorOverLifetime; fade.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.08f), new GradientAlphaKey(0.7f, 0.5f), new GradientAlphaKey(0f, 1f) });
            fade.color = g;
            var grow = ps.sizeOverLifetime; grow.enabled = true;
            grow.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.45f, 1f, 1.35f));
            var rend = ps.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = mat;
            rend.shadowCastingMode = ShadowCastingMode.Off;
            rend.receiveShadows = false;
            return ps;
        }

        static void Burst(GameObject root, Material mat, Color color, int count, float life0, float life1, float size0, float size1,
                          float speed, float cone)
        {
            var ps = NewSystem(root, mat, color);
            var main = ps.main;
            main.duration = 0.2f; main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life0, life1);
            main.startSize = new ParticleSystem.MinMaxCurve(size0, size1);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.2f, speed);
            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = cone; shape.radius = 0.15f;
            var drag = ps.limitVelocityOverLifetime;
            drag.enabled = true; drag.dampen = 0.12f; drag.limit = 1f;
        }

        static void Loop(GameObject root, Material mat, Color color, float rate, float life0, float life1, float size0, float size1,
                         float rise, float radius)
        {
            var ps = NewSystem(root, mat, color);
            var main = ps.main;
            main.duration = 4f; main.loop = true; main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life0, life1);
            main.startSize = new ParticleSystem.MinMaxCurve(size0, size1);
            main.startSpeed = new ParticleSystem.MinMaxCurve(rise * 0.6f, rise);
            var em = ps.emission; em.rateOverTime = rate;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 8f; shape.radius = radius;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            var wind = ps.velocityOverLifetime;
            wind.enabled = true; wind.space = ParticleSystemSimulationSpace.World;
            wind.x = new ParticleSystem.MinMaxCurve(0.5f, 1.1f);
            wind.y = new ParticleSystem.MinMaxCurve(0f, 0f);
            wind.z = new ParticleSystem.MinMaxCurve(0.2f, 0.5f);
        }

        static void Light(GameObject root, Color color, float range, float intensity, float seconds, bool flicker)
        {
            var go = new GameObject("light");
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = new Vector3(0f, 0.6f, 0f);
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color; l.range = range; l.intensity = intensity;
            l.shadows = LightShadows.None;
            go.AddComponent<FlashLight>().Configure(seconds, flicker);
        }
    }
}
