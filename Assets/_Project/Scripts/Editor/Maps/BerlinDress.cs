using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace YellowFront.EditorTools
{
    /// <summary>
    /// Berlin dressing with the Wilhelmine tenement kit (Tools/Blender/models/berlin_*.py): perimeter blocks of corner buildings and tenements that snap
    /// into continuous street walls, street furniture on the sidewalks, barricades and wrecks.
    /// Stage 3 builds one golden patch (the west lane x cross-street crossing); Stage 5 widens `Patch` to the whole map.
    /// Streets: carriageway 10 m, sidewalks 3 m, so facade lines sit 8 m from every street axis.
    /// </summary>
    public static class BerlinDress
    {
        public const float Facade = 8f;               // street axis -> facade line
        public const float Depth = 10f;               // tenement depth
        public const float CornerArm = 12.4f;         // each wing of a corner building, from the corner point
        public static readonly Rect PatchRect = new(-74f, -72f, 60f, 60f);   // x, z, w, h of the golden patch

        public static bool InPatch(float x, float z, float pad = 0f) => x > PatchRect.xMin - pad && x < PatchRect.xMax + pad && z > PatchRect.yMin - pad && z < PatchRect.yMax + pad;

        // -------------------------------------------------------------------------------------------------- lots
        static readonly Dictionary<string, (float w, float h)> TenSize = new() { ["A"] = (16f, 21.3f), ["B"] = (12.8f, 18.7f), ["C"] = (19.2f, 21.3f) };

        static float HeightOf(string state, float full) => state switch { "intact" => full, "damaged" => full * 0.95f, "shell" => full * 0.7f, _ => 4.2f };

        static void ToneSwap(GameObject go, string tone)
        {
            if (string.IsNullOrEmpty(tone) || tone == "beige") return;
            var mat = AssetDatabase.LoadAssetAtPath<Material>($"{BuildingKitImport.MatDir}/YF_Stucco{char.ToUpper(tone[0])}{tone.Substring(1)}.mat");
            var from = AssetDatabase.LoadAssetAtPath<Material>($"{BuildingKitImport.MatDir}/YF_StuccoBeige.mat");
            if (mat == null || from == null) return;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var ms = r.sharedMaterials;
                bool any = false;
                for (int i = 0; i < ms.Length; i++) if (ms[i] == from) { ms[i] = mat; any = true; }
                if (any) r.sharedMaterials = ms;
            }
        }

        static string Name(string layout, string state, int gf) => $"BerlinTen{layout}_{char.ToUpper(state[0])}{state.Substring(1)}" + (state == "collapsed" ? "" : $"_g{gf}");

        /// <summary>A tenement on the facade line `f` of a street facing `out` (0 +z, 90 +x, 180 -z, 270 -x), spanning [a, a+W] along the street.</summary>
        public static GameObject Ten(MapBuilder m, string layout, string state, int gf, float facing, float f, float a, string tone = "beige")
        {
            var (w, hFull) = TenSize[layout];
            float h = HeightOf(state, hFull);
            float c = a + w * 0.5f;
            Vector3 p;
            switch ((int)facing)
            {
                case 0: p = new Vector3(c, 0f, f - Depth * 0.5f); break;
                case 90: p = new Vector3(f - Depth * 0.5f, 0f, c); break;
                case 180: p = new Vector3(c, 0f, f + Depth * 0.5f); break;
                default: p = new Vector3(f + Depth * 0.5f, 0f, c); break;
            }
            var go = m.Solid(Name(layout, state, gf), p.x, p.z, facing, new Vector3(w, h, Depth), 0f, state != "collapsed");
            ToneSwap(go, tone);
            return go;
        }

        /// <summary>A corner building. (x, z) is the corner point where the two facade planes meet, `yaw` the facing of the pair: 0 = (+x,+z), 90 = (+x,-z), 180 = (-x,-z), 270 = (-x,+z).</summary>
        public static GameObject Corner(MapBuilder m, string state, int gf, float x, float z, float yaw, string tone = "beige")
        {
            const float wa = 12.4f, d = Depth;
            float h = HeightOf(state, 21.3f);
            string name = "BerlinCorner_" + char.ToUpper(state[0]) + state.Substring(1) + (state == "collapsed" ? "" : $"_g{gf}");
            var go = m.SolidParts(name, x, z, yaw, new[]
            {
                (new Vector3(-wa * 0.5f, h * 0.5f, -d * 0.5f), new Vector3(wa, h, d)),
                (new Vector3(-d * 0.5f, h * 0.5f, -(wa + d) * 0.5f), new Vector3(d, h, wa - d)),
            }, state != "collapsed");
            ToneSwap(go, tone);
            return go;
        }

        /// <summary>A free-standing party wall; the exposed face looks along +x of the model, so yaw 0 shows it to +x.</summary>
        public static GameObject Firewall(MapBuilder m, string variant, int floors, float x, float z, float yaw) =>
            m.Solid($"BerlinFw_{variant}_{floors}", x, z, yaw, new Vector3(0.45f, floors == 5 ? 20f : 16.5f, Depth), 0f, true);

        // -------------------------------------------------------------------------------------------------- street kit
        static GameObject Kit(MapBuilder m, string prop, float x, float z, float yaw, Vector3? scale = null)
        {
            var go = m.Put(prop, x, z, yaw);
            if (go != null && scale.HasValue) go.transform.localScale = scale.Value;
            return go;
        }

        /// <summary>Sidewalk strip + kerb along one facade line. along: 'x' or 'z'; line = facade coordinate; out = +1/-1 direction of the street from the facade.</summary>
        static void Sidewalk(MapBuilder m, char along, float line, int out_, float from, float to, System.Func<float, bool> skip)
        {
            for (float t = from + 2f; t < to; t += 4f)
            {
                if (skip != null && skip(t)) continue;
                bool broken = m.R() < 0.28f;
                string prop = broken ? "BerlinStreet_SidewalkBroken" : "BerlinStreet_Sidewalk";
                float off = out_ * 1.5f;
                if (along == 'x') Kit(m, prop, t, line + off, 0f, new Vector3(1f, 1f, 0.75f));
                else Kit(m, prop, line + off, t, 90f, new Vector3(1f, 1f, 0.75f));
                float koff = out_ * 3.1f;
                if (along == 'x') Kit(m, "BerlinStreet_Kerb", t, line + koff, 0f);
                else Kit(m, "BerlinStreet_Kerb", line + koff, t, 90f);
            }
        }

        public static void SidewalkRun(MapBuilder m, char along, float line, int out_, float from, float to) => Sidewalk(m, along, line, out_, from, to, null);

        // -------------------------------------------------------------------------------------------------- the golden patch
        public static void Patch(MapBuilder m)
        {
            const float lx = -44f, sz = -42f;                        // the west lane and the cross street
            float fW = lx - Facade, fE = lx + Facade, fS = sz - Facade, fN = sz + Facade;      // facade lines: -52, -36, -50, -34

            // --- NE block (x -36..-8, z -34..-6): four corner buildings round a courtyard, 3.2 m passages between them
            Corner(m, "shell", 0, fE, fN, 180f);
            Corner(m, "damaged", 1, -8f, fN, 90f);
            Corner(m, "collapsed", 0, fE, -6f, 270f);
            Corner(m, "shell", 2, -8f, -6f, 0f, "soot");
            // --- NW block (x -80..-52)
            Corner(m, "damaged", 2, fW, fN, 90f, "grey");
            // (the north-west corner at (fW,-6) is not built: the canal runs through it)
            Corner(m, "shell", 1, -80f, fN, 180f);
            // --- SW block (x -80..-52, z < -50): a corner, then tenements along the lane and along the cross street
            Corner(m, "shell", 2, fW, fS, 0f, "grey");
            Ten(m, "B", "damaged", 1, 90f, fW, -75.2f, "ochre");                       // lane row: corner, then B (z -75.2..-62.4), then A: one continuous street wall
            Ten(m, "A", "shell", 1, 90f, fW, -91.2f);
            // cross-street row: a lost 16 m lot between the corner (ends x -64.4) and x -80.4; both firewalls stand scarred with old wallpaper and floor stubs, rubble fills the gap
            Firewall(m, "Scar", 5, -64.4f - 0.225f, fS - Depth * 0.5f, 180f);
            Firewall(m, "Scar", 4, -80.4f + 0.225f, fS - Depth * 0.5f, 0f);
            var heap = m.Solid("BerlinStreet_RubblePileM", -72.4f, fS - 4.5f, 0f, new Vector3(9f, 2.4f, 6.5f), 0f, false);
            heap.transform.localScale = Vector3.one * 1.4f;

            // --- the yard: the home supply (-34,-58) keeps its ring open; only barricade, wreck, U-Bahn and rubble
            m.Solid("BerlinStreet_BarricadeRubble", lx, sz, 28f, new Vector3(5.6f, 1.4f, 1.6f), 0f, false);
            m.Solid("BerlinStreet_BarricadeRubble", lx, -18f, 8f, new Vector3(5.6f, 1.4f, 1.6f), 0f, false);
            m.Solid("BerlinStreet_BarricadeAT", lx, -66f, -4f, new Vector3(5.6f, 1.3f, 2.2f), 0f, false);
            m.Solid("BerlinStreet_RubbleMountainM", -24f, sz, 20f, new Vector3(11f, 3.6f, 9f), 0f, false);
            m.Solid("BerlinStreet_RubbleMountainM", lx, -58f, 70f, new Vector3(9f, 3f, 8f), 0f, false).transform.localScale = Vector3.one * 0.85f;
            Kit(m, "BerlinStreet_UBahn", -27f, -48.2f, 0f);
            m.Solid("BerlinStreet_UBahn", -27f, -48.2f, 0f, new Vector3(3.8f, 1.2f, 5.0f), 0f, false);
            m.Wreck("SovietT34", -36f, sz, 95f, false);
            m.Solid("BerlinStreet_CarWreck", -57f, -45f, 20f, new Vector3(1.9f, 1.6f, 4.4f), 0f, false);
            m.Solid("BerlinStreet_TruckWreck", -57f, -29.5f, -20f, new Vector3(2.4f, 2.4f, 6.8f), 0f, false);
            m.Solid("BerlinStreet_CarWreck", -40f, -22f, 160f, new Vector3(1.9f, 1.6f, 4.4f), 0f, false);

            // --- sidewalks and kerbs along the facade lines; they stop at the cross street's carriageway
            bool atLane(float t) => Mathf.Abs(t - lx) < 6.5f;
            bool atCross(float t) => Mathf.Abs(t - sz) < 6.5f;
            Sidewalk(m, 'x', fN, -1, PatchRect.xMin, PatchRect.xMax, atLane);          // north side of the cross street (facing -z)
            Sidewalk(m, 'x', fS, +1, PatchRect.xMin, PatchRect.xMax, atLane);          // south side
            Sidewalk(m, 'z', fW, +1, PatchRect.yMin, PatchRect.yMax, atCross);         // west side of the lane (facing +x)
            Sidewalk(m, 'z', fE, -1, PatchRect.yMin, PatchRect.yMax, atCross);         // east side (facing -x)

            // --- tram track along the cross street, torn near the mountain, wire poles on the south sidewalk
            for (float x = PatchRect.xMin + 2f; x < PatchRect.xMax; x += 4f)
            {
                if (Mathf.Abs(x + 24f) < 5.5f) continue;
                Kit(m, Mathf.Abs(x + 33f) < 3f ? "BerlinStreet_TramTrackTorn" : "BerlinStreet_TramTrack", x, -43.2f, 90f);
            }
            foreach (var x in new[] { -64f, -38.7f })
                Kit(m, x == -38.7f ? "BerlinStreet_WirePoleBent" : "BerlinStreet_WirePole", x, -45.6f, -90f);

            // --- lamp posts, staggered; every third one bent
            int li = 0;
            for (float z = -70f; z < -12f; z += 16f) { if (Mathf.Abs(z - sz) < 9f) continue; Kit(m, li++ % 3 == 1 ? "BerlinStreet_LampBent" : "BerlinStreet_Lamp", fE - 1.8f, z, 90f); Kit(m, "BerlinStreet_Lamp", fW + 1.8f, z + 8f, -90f); }
            for (float x = -72f; x < -14f; x += 16f) { if (Mathf.Abs(x - lx) < 9f || Mathf.Abs(x + 24f) < 8f) continue; Kit(m, li++ % 3 == 1 ? "BerlinStreet_LampBent" : "BerlinStreet_Lamp", x, fS + 1.8f, 180f); Kit(m, "BerlinStreet_Lamp", x + 8f, fN - 1.8f, 0f); }

            // --- craters in the paving, burnt-out spots, smoke
            Kit(m, "BerlinStreet_CraterM", -46f, -27f, m.R(0f, 360f));
            Kit(m, "BerlinStreet_CraterS", -41f, -53f, m.R(0f, 360f));
            Kit(m, "BerlinStreet_CraterL", -60f, sz + 2f, m.R(0f, 360f));
            m.Fire(-30f, -28f, 1f); m.Fire(-66f, -30f, 1f);
            m.RuinSmoke(-28f, -22f, 0f, new Vector3(0f, 12f, 0f)); m.RuinSmoke(-56f, -22f, 0f, new Vector3(0f, 12f, 0f));
            m.Decal("Scorch", -30f, -28f, 7f, 20f); m.Decal("Scorch", -66f, -30f, 6f, 70f);
        }
    }
}
