using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace YellowFront.EditorTools
{
    /// <summary>
    /// Swaps every environment renderer's material for a "YellowFront/Weathered" clone so props, ruins and trees share one
    /// palette: ground-contact grime, triplanar detail noise, desaturation, per-instance variation, and wind for foliage.
    /// Clones are cached assets in Materials/Weathered, named after their source, so re-running is idempotent.
    /// </summary>
    public static class Weathering
    {
        const string Dir = "Assets/_Project/Materials/Weathered";
        static readonly Dictionary<string, Material> cache = new();

        public static void Reset() => cache.Clear();

        enum Kind { Prop, Building, Leaves, Trunk, Grass, Team }

        static Kind Classify(Material m, string owner)
        {
            string n = (m.name + " " + owner).ToLowerInvariant();
            if (n.Contains("tuft")) return Kind.Grass;
            bool wood = n.Contains("bark") || n.Contains("trunk") || n.Contains("twig") || n.Contains("charred");
            bool tree = n.Contains("tree") || n.Contains("birch") || n.Contains("oak") || n.Contains("pine") || n.Contains("spruce") || n.Contains("bush")
                        || n.Contains("leaves") || n.Contains("needles") || n.Contains("winter") || n.Contains("lp");
            if (wood && (n.Contains("tree") || n.Contains("birch") || n.Contains("oak") || n.Contains("pine") || n.Contains("spruce") || n.Contains("winter") || n.Contains("bark") || n.Contains("trunk"))) return Kind.Trunk;
            if (tree) return Kind.Leaves;
            if (n.Contains("ruin") || n.Contains("house") || n.Contains("izba") || n.Contains("church") || n.Contains("block") || n.Contains("shed") || n.Contains("windmill")) return Kind.Building;
            return Kind.Prop;
        }

        public static Material For(Material src, string owner, MapDef def = null) => For(src, owner, def, null);

        static Material For(Material src, string owner, MapDef def, Kind? force)
        {
            if (src == null || src.shader == null) return src;
            string sn = src.shader.name;
            if (sn == "YellowFront/Weathered" || !(sn == "Universal Render Pipeline/Lit" || sn == "Universal Render Pipeline/Simple Lit" || sn == "Universal Render Pipeline/Baked Lit")) return src;
            var kind = force ?? Classify(src, owner);
            string key = $"{AssetDatabase.GetAssetPath(src)}|{src.name}|{kind}|{(src.mainTexture != null ? src.mainTexture.name : "")}";
            if (cache.TryGetValue(key, out var hit) && hit != null) return hit;

            System.IO.Directory.CreateDirectory(Dir);
            string path = $"{Dir}/{Sanitise(src.name + "_" + (src.mainTexture != null ? src.mainTexture.name : "flat") + "_" + kind)}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("YellowFront/Weathered")); AssetDatabase.CreateAsset(m, path); }
            m.shader = Shader.Find("YellowFront/Weathered");
            m.CopyMatchingPropertiesFromMaterial(src);
            if (src.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", src.GetTexture("_BaseMap"));
            if (src.HasProperty("_BaseColor")) m.SetColor("_BaseColor", src.GetColor("_BaseColor"));
            bool bump = src.HasProperty("_BumpMap") && src.GetTexture("_BumpMap") != null;
            if (bump) m.SetTexture("_BumpMap", src.GetTexture("_BumpMap"));
            if (bump) m.EnableKeyword("_NORMALMAP"); else m.DisableKeyword("_NORMALMAP");
            m.SetFloat("_Smoothness", Mathf.Min(src.HasProperty("_Smoothness") ? src.GetFloat("_Smoothness") : 0.1f, 0.25f));
            bool cut = src.HasProperty("_AlphaClip") && src.GetFloat("_AlphaClip") > 0.5f || src.IsKeywordEnabled("_ALPHATEST_ON");
            m.SetFloat("_AlphaClip", cut ? 1f : 0f);
            if (cut) m.EnableKeyword("_ALPHATEST_ON"); else m.DisableKeyword("_ALPHATEST_ON");
            if (src.HasProperty("_Cutoff")) m.SetFloat("_Cutoff", src.GetFloat("_Cutoff"));
            if (src.HasProperty("_Cull")) m.SetFloat("_Cull", src.GetFloat("_Cull"));

            // defaults, then per kind
            m.SetFloat("_WindStrength", 0f); m.SetFloat("_Flutter", 0f); m.SetFloat("_Translucency", 0f); m.SetFloat("_UpNormals", 0f);
            switch (kind)
            {
                case Kind.Building:
                    m.SetFloat("_GrimeHeight", 1.3f); m.SetFloat("_GrimeStrength", 0.55f); m.SetFloat("_DetailStrength", 0.26f); m.SetFloat("_Desaturate", 0.06f);
                    break;
                case Kind.Team:   // the flat faction colour: same shading as its neighbours, but hue and value left alone
                    m.SetFloat("_GrimeHeight", 1.0f); m.SetFloat("_GrimeStrength", 0.3f); m.SetFloat("_DetailStrength", 0.12f); m.SetFloat("_Desaturate", 0f);
                    m.SetFloat("_VarHue", 0f); m.SetFloat("_VarValue", 0f);
                    break;
                case Kind.Prop:
                    m.SetFloat("_GrimeHeight", 0.7f); m.SetFloat("_GrimeStrength", 0.5f); m.SetFloat("_DetailStrength", 0.26f); m.SetFloat("_Desaturate", 0.1f);
                    break;
                case Kind.Trunk:
                    m.SetFloat("_GrimeHeight", 1.0f); m.SetFloat("_GrimeStrength", 0.45f); m.SetFloat("_Desaturate", 0.1f);
                    m.SetFloat("_WindStrength", 0.10f); m.SetFloat("_WindHeight", 7f); m.SetFloat("_VarValue", 0.18f);
                    break;
                case Kind.Leaves:
                    m.SetFloat("_GrimeStrength", 0f); m.SetFloat("_DetailStrength", 0.18f); m.SetFloat("_Desaturate", 0.28f);
                    m.SetFloat("_WindStrength", 0.32f); m.SetFloat("_WindHeight", 7f); m.SetFloat("_Flutter", 0.035f);
                    m.SetFloat("_Translucency", 0.45f); m.SetFloat("_VarHue", 0.035f); m.SetFloat("_VarValue", 0.2f);
                    m.SetColor("_BaseColor", src.GetColor("_BaseColor") * new Color(0.80f, 0.86f, 0.68f, 1f));   // muted, less lime
                    m.SetFloat("_Cull", 0f);
                    break;
                case Kind.Grass:
                    m.SetFloat("_GrimeStrength", 0f); m.SetFloat("_DetailStrength", 0.1f); m.SetFloat("_Desaturate", 0.04f);
                    m.SetFloat("_WindStrength", 0.14f); m.SetFloat("_WindHeight", 0.5f); m.SetFloat("_WindSpeed", 2.2f);
                    m.SetFloat("_VarHue", 0.008f); m.SetFloat("_VarValue", 0.2f); m.SetFloat("_Cull", 0f); m.SetFloat("_UpNormals", 1f);
                    { var c = m.GetColor("_BaseColor"); m.SetColor("_BaseColor", new Color(Mathf.Min(c.r * 1.2f, 1f), Mathf.Min(c.g * 1.15f, 1f), Mathf.Min(c.b * 1.0f, 1f), 1f)); }
                    break;
            }
            // grass: no shadow or depth-normal writes (thin blades produce speckle in SSAO and self-shadow acne, and cost a lot)
            m.SetShaderPassEnabled("ShadowCaster", kind != Kind.Grass);
            m.SetShaderPassEnabled("DepthNormals", kind != Kind.Grass);
            m.SetShaderPassEnabled("DepthOnly", kind != Kind.Grass);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            cache[key] = m;
            return m;
        }

        /// <summary>The team-colour material on the shared shader. Colour untouched; only grime and detail noise are added.</summary>
        public static Material ForTeam(Material src) => For(src, "team", null, Kind.Team);

        /// <summary>
        /// Faction building/unit model: every slot except those named "TeamColor*" gets the Building look. The TeamColor slots are the
        /// "mask": TeamMaterials swaps them at spawn for the flat team material, so the faction colour is never touched by grime or palette.
        /// </summary>
        public static void ApplyToModel(GameObject model)
        {
            foreach (var r in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mats = r.sharedMaterials; bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null || mats[i].name.StartsWith(YellowFront.Units.TeamMaterials.SlotPrefix)) continue;
                    var w = For(mats[i], r.gameObject.name, null, Kind.Building);
                    if (w != mats[i]) { mats[i] = w; changed = true; }
                }
                if (changed) r.sharedMaterials = mats;
            }
        }

        static string Sanitise(string s) { foreach (var c in System.IO.Path.GetInvalidFileNameChars()) s = s.Replace(c, '_'); return s.Replace(' ', '_'); }

        /// <summary>Applies the shared look to everything under root (props, trees, ruins, wrecks). Skips particles, decals and units.</summary>
        public static void Apply(Transform root, MapDef def)
        {
            int n = 0;
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.sharedMaterial != null && r.sharedMaterial.name.StartsWith("Decal")) continue;
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var w = For(mats[i], r.gameObject.name, def);
                    if (w != mats[i]) { mats[i] = w; changed = true; }
                }
                if (changed) { r.sharedMaterials = mats; n++; }
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"Weathering: {n} renderers on the shared shader");
        }
    }
}
