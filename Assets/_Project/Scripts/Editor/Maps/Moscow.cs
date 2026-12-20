using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using YellowFront.Core;

namespace YellowFront.EditorTools
{
    /// <summary>Moscow, December 1941: the outskirts. A log-izba village on a frozen river, a railway embankment, birch and spruce edges and the brick works of the city edge.
    /// Generated from the approved plan (Tools/Plans/moscow_layout.json via MoscowPlan.cs); the kit is Tools/Blender/models/moscow_kit.py.</summary>
    public static class Moscow
    {
        static readonly string[] Spruce = { "SnowPineA", "SnowPineB", "SnowPineC", "SnowPineA" };
        static readonly string[] Birch = { "WinterA", "WinterB", "WinterA", "SnowPineC" };
        static readonly string[] Shrubs = { "BushSnow" };

        public static MapDef Def => new()
        {
            id = "Moscow",
            title = "Moscow",
            tagline = "December 1941  -  the frozen gates of the capital",
            roads = Roads(),
            roadWidth = 2.2f,
            tyreRuts = true,
            supplies = City.Supplies("Southern Depot", "Northern Depot", "Izba Village", "Brick Works", "Birch Crossroads"),
            craters = ToCraters(),
            amplitude = 0.9f,
            patchiness = 0.45f,
            urban = false,
            layers = new[] { "Snow", "SnowDirty", "Slush", "Snow", "Scorched", "Mud" },
            tiles = new[] { 12f, 10f, 7f, 12f, 6f, 6f },
            grass = false,
            snow = 0.6f,
            weather = "Snowfall",
            canal = MoscowPlan.River,
            canalDepth = 2.6f, canalHalf = 6f, canalBank = 2.4f,
            canalCrossings = Crossings(),
            sunAngles = new Vector3(34f, 215f, 0f),
            sunColor = new Color(1f, 0.96f, 0.9f),
            sunIntensity = 1.45f,
            shadowStrength = 0.7f,
            skyAmbient = new Color(0.62f, 0.68f, 0.80f), equatorAmbient = new Color(0.56f, 0.60f, 0.68f), groundAmbient = new Color(0.44f, 0.47f, 0.54f),
            fogColor = new Color(0.80f, 0.84f, 0.90f),
            fogStart = 110f, fogEnd = 360f,
            exposure = 0.12f, contrast = 6f, saturation = -16f, temperature = -4f,
            shadowTint = new Color(0.93f, 0.97f, 1.04f), highlightTint = new Color(1.02f, 1.0f, 0.98f),
            grain = 0.1f, vignette = 0.1f,
            populate = Populate,
        };

        static Vector2[][] Roads()
        {
            var list = new List<Vector2[]>(MoscowPlan.Tracks) { MoscowPlan.Street };
            return list.ToArray();
        }

        static Vector2[] ToCraters() => MoscowPlan.Craters;

        static Rect[] Crossings()
        {
            var r = new List<Rect>();
            for (int i = 0; i < MoscowPlan.Crossings.Length; i++)
            {
                var c = MoscowPlan.Crossings[i];
                float hw = i == 0 ? 6f : 3.6f;   // the ford is a wide ice ramp, the bridges are narrow causeways
                r.Add(new Rect(c.x - hw, c.y - 11f, hw * 2f, 22f));
            }
            return r.ToArray();
        }

        // ------------------------------------------------------------------ helpers
        static float DistTo(Vector2[] line, float x, float z)
        {
            float best = 1e9f; var p = new Vector2(x, z);
            for (int i = 0; i + 1 < line.Length; i++)
            {
                Vector2 a = line[i], b = line[i + 1], ab = b - a;
                if (ab.sqrMagnitude < 1e-4f) continue;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                best = Mathf.Min(best, (p - (a + ab * t)).magnitude);
            }
            return best;
        }

        static Vector2 Nearest(Vector2[] line, float x, float z)
        {
            float best = 1e9f; Vector2 q = line[0]; var p = new Vector2(x, z);
            for (int i = 0; i + 1 < line.Length; i++)
            {
                Vector2 a = line[i], b = line[i + 1], ab = b - a;
                if (ab.sqrMagnitude < 1e-4f) continue;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                var c = a + ab * t;
                if ((p - c).magnitude < best) { best = (p - c).magnitude; q = c; }
            }
            return q;
        }

        static bool InPoly(Vector2 p, Vector2[] poly)
        {
            bool inside = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
                if ((poly[i].y > p.y) != (poly[j].y > p.y) && p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x) inside = !inside;
            return inside;
        }

        static float Yaw(Vector2 from, Vector2 to) => Mathf.Atan2(to.x - from.x, to.y - from.y) * Mathf.Rad2Deg;   // front (+z) of a model turned towards `to`

        /// <summary>Is a circle at (x, z) clear of the river, railway, tracks, supplies and bases?</summary>
        static bool Free(MapBuilder m, float x, float z, float r)
        {
            if (Mathf.Abs(x) > 168f || Mathf.Abs(z) > 168f) return false;
            if (DistTo(MoscowPlan.River, x, z) < 11f + r) return false;
            if (DistTo(MoscowPlan.Railway, x, z) < 5f + r) return false;
            if (m.DistToRoad(x, z) < m.Def.roadWidth + 2.5f + r) return false;
            if (m.NearSupply(x, z, 14f + r)) return false;
            if (Vector2.Distance(new Vector2(x, z), new Vector2(MapBuilder.PlayerHq.x, MapBuilder.PlayerHq.z)) < 30f + r) return false;
            if (Vector2.Distance(new Vector2(x, z), new Vector2(MapBuilder.EnemyHq.x, MapBuilder.EnemyHq.z)) < 30f + r) return false;
            return true;
        }

        static Material IceMaterial()
        {
            const string path = "Assets/_Project/Materials/Fx/Ice_River.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                System.IO.Directory.CreateDirectory("Assets/_Project/Materials/Fx");
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", new Color(0.14f, 0.24f, 0.36f));   // snow-dusted ice, a little blue
            mat.SetFloat("_Smoothness", 0.25f); mat.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>The frozen river: an ice sheet in the dished river bed. The terrain (dished by MapBuilder.Canal) rises over it at the three crossings.</summary>
        static void River(MapBuilder m)
        {
            var c = MoscowPlan.River;
            float y = -m.Def.canalDepth + 0.9f;
            var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
            float along = 0f;
            for (int i = 0; i < c.Length; i++)
            {
                Vector2 d = (i + 1 < c.Length ? c[i + 1] - c[i] : c[i] - c[i - 1]).normalized;
                if (i > 0 && i + 1 < c.Length) d = ((c[i + 1] - c[i]).normalized + (c[i] - c[i - 1]).normalized).normalized;
                Vector2 n = new(-d.y, d.x);
                float half = m.Def.canalHalf + 1.6f;
                verts.Add(new Vector3(c[i].x + n.x * half, y, c[i].y + n.y * half)); verts.Add(new Vector3(c[i].x - n.x * half, y, c[i].y - n.y * half));
                if (i > 0) along += (c[i] - c[i - 1]).magnitude;
                uvs.Add(new Vector2(0f, along / 8f)); uvs.Add(new Vector2(1f, along / 8f));
                if (i > 0) { int b = i * 2; tris.AddRange(new[] { b - 2, b - 1, b, b - 1, b + 1, b }); }
            }
            var mesh = new Mesh { name = "RiverIce" };
            mesh.SetVertices(verts); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var go = new GameObject("RiverIce");
            go.transform.SetParent(m.Deco, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = IceMaterial();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // reeds, dark open water at the bank and snowed-in boulders along the shore
            for (int i = 1; i + 1 < c.Length; i += 2)
                foreach (float sd in new[] { -1f, 1f })
                    if (m.R() < 0.6f)
                    {
                        Vector2 d = (c[i + 1] - c[i - 1]).normalized, n = new(-d.y, d.x);
                        var p = c[i] + n * sd * (m.Def.canalHalf + m.Def.canalBank + m.R(0.5f, 2f));
                        if (m.Canal(c[i].x, c[i].y, 99f) > 0.1f || DistTo(MoscowPlan.Crossings, p.x, p.y) < 8f) m.Put("Boulder", p.x, p.y, m.R(0f, 360f), m.R(0.6f, 1.1f));
                    }
        }

        // ------------------------------------------------------------------ populate
        static void Populate(MapBuilder m)
        {
            Village(m);
            RiverAndRail(m);
            Military(m);
            CityEdge(m);
            Woods(m);

            m.BaseCamp(MapBuilder.PlayerHq, 1f);
            m.BaseCamp(MapBuilder.EnemyHq, -1f);
            foreach (var c in m.Def.craters) m.Put("Debris", c.x + m.R(-1.5f, 1.5f), c.y + m.R(-1.5f, 1.5f), m.R(0f, 360f), m.R(0.4f, 0.8f));
            m.Scatter(new[] { "Boulder" }, 60, 3, 2.5f, 0.1f, 0.25f);
            m.Scatter(Shrubs, 50, 3, 3f, 0.5f, 0.9f);
            m.Border(new[] { "SnowPineA", "SnowPineB", "SnowPineC", "SnowPineA", "WinterB" }, 700);
        }

        static void Village(MapBuilder m)
        {
            int n = 0;
            foreach (var h in MoscowPlan.Izbas)
            {
                var here = new Vector2(h.x, h.z);
                var street = Nearest(MoscowPlan.Street, h.x, h.z);
                float yaw = Yaw(here, street) + m.R(-4f, 4f);
                bool b = h.w >= 12f;
                string v = b ? "B" : "A";
                var size = b ? new Vector3(7.6f, 4.2f, 5.4f) : new Vector3(6.6f, 4.2f, 5.2f);
                switch (h.state)
                {
                    case "intact":
                        m.Solid("MoscowIzba" + v + "intact", h.x, h.z, yaw, size);
                        m.RuinSmoke(h.x, h.z, yaw, b ? new Vector3(1.4f, 5.4f, -0.3f) : new Vector3(-0.9f, 5.4f, -0.5f));
                        break;
                    case "damaged":
                        m.Solid("MoscowIzba" + v + "damaged", h.x, h.z, yaw, size);
                        m.RuinSmoke(h.x, h.z, yaw, b ? new Vector3(1.4f, 5.2f, -0.3f) : new Vector3(-0.9f, 5.2f, -0.5f));
                        break;
                    default:
                        m.Solid("MoscowIzba" + v + "burnt", h.x, h.z, yaw, new Vector3(4.2f, 3f, 4.2f), 0f, false);
                        m.Decal("Scorch", h.x, h.z, 10f, m.R(0f, 360f), 1f);
                        m.RuinSmoke(h.x, h.z, yaw, new Vector3(b ? 1.4f : -0.9f, 4.4f, -0.4f));
                        break;
                }
                // yard: a log fence behind the house, a woodpile, a tree
                Vector2 back = (here - street).normalized, side = new(-back.y, back.x);
                float fy = Mathf.Atan2(side.x, side.y) * Mathf.Rad2Deg + 90f;
                for (int k = -1; k <= 1; k += 2)
                {
                    var p = here + back * 7.5f + side * k * 2.2f;
                    if (m.R() < 0.85f) m.Put("MoscowLogFence", p.x, p.y, fy + m.R(-5f, 5f));
                }
                if (n % 2 == 0)
                {
                    var p = here + back * 4.2f + side * (b ? 5.5f : 4.6f);
                    m.Put("MoscowWoodpile", p.x, p.y, Yaw(Vector2.zero, side) + 90f);
                }
                if (n % 3 == 1) { var p = here + back * 9f + side * 4f; m.Put("WinterA", p.x, p.y, m.R(0f, 360f), m.R(0.8f, 1f)); }
                n++;
            }
            foreach (var w in MoscowPlan.Wells) m.Solid("MoscowWell", w.x, w.y, m.R(0f, 360f), new Vector3(1.8f, 2.2f, 1.8f), 0f, false);
            foreach (var bn in MoscowPlan.Banyas) m.Solid("MoscowBanya", bn.x, bn.y, Yaw(bn, Nearest(MoscowPlan.Street, bn.x, bn.y)), new Vector3(4.2f, 3f, 3.8f), 0f, false);
            // the church stands at the end of the street, its entrance towards it
            var ch = MoscowPlan.Church;
            m.Solid("MoscowChurch", ch.x, ch.y, Yaw(ch, Nearest(MoscowPlan.Street, ch.x, ch.y)), new Vector3(7.2f, 7f, 12.4f), -0.45f);
            m.Put("Cart", -116f, 8f, 70f); m.Put("Haystack", -104f, -22f, 20f, 1.0f); m.Put("LogPile", -90f, 8f, 100f); m.Put("Haystack", -134f, -18f, 80f, 0.9f);
            m.Put("MoscowWoodpile", -121f, -12f, 30f);
        }

        static void RiverAndRail(MapBuilder m)
        {
            River(m);
            // the three crossings: a ford of beaten ice, a timber trestle bridge, a bridge dropped into the river
            var cs = MoscowPlan.Crossings;
            var cb = m.Put("MoscowBridge", cs[1].x, cs[1].y, 0f); if (cb != null) cb.transform.position += Vector3.down * 0.5f;
            var cr = m.Put("MoscowBridgeBroken", cs[2].x, cs[2].y, 0f); if (cr != null) cr.transform.position += Vector3.down * 0.5f;
            m.Decal("Stain", cs[0].x, cs[0].y, 14f, 0f, 1f);
            m.Put("Crates", cs[0].x + 7f, cs[0].y + 2f, 20f); m.Put("Barrels", cs[0].x + 8f, cs[0].y - 3f, 200f);

            // railway: 6 m track pieces, level crossings with planks and warning posts, telegraph poles
            var rl = MoscowPlan.Railway;
            float acc = 0f, pole = 0f;
            for (int i = 0; i + 1 < rl.Length; i++)
            {
                Vector2 a = rl[i], b = rl[i + 1], d = (b - a).normalized; float len = (b - a).magnitude;
                float yaw = -Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                for (float t = 3f; t < len; t += 6f)
                {
                    var p = a + d * t;
                    bool cross = false;
                    foreach (var lc in MoscowPlan.LevelCrossings) if (Mathf.Abs(lc.x - p.x) < 3.2f) cross = true;
                    m.Put(cross ? "MoscowRailCross" : "MoscowRail", p.x, p.y, yaw);
                    acc += 6f; pole += 6f;
                    if (pole >= 30f) { pole = 0f; var q = p + new Vector2(-d.y, d.x) * 4.8f; m.Put("Pole", q.x, q.y, m.R(0f, 360f)); }
                }
            }
            var halt = MoscowPlan.Halt;
            m.Solid("MoscowBanya", halt.x, halt.y + 5f, 180f, new Vector3(4.2f, 3f, 3.8f), 0f, false);
            m.Put("Bench", halt.x + 6f, halt.y + 4.5f, 180f);
            m.Put("MoscowWoodpile", halt.x - 6f, halt.y + 5f, 0f);
        }

        static void Military(MapBuilder m)
        {
            // trenches: dark-earth cuts with a spoil bank on the enemy side; decor only, the lanes stay open
            foreach (var tr in MoscowPlan.Trench)
            {
                float acc = 0f;
                for (int i = 0; i + 1 < tr.Length; i++)
                {
                    Vector2 a = tr[i], b = tr[i + 1], d = (b - a).normalized; float len = (b - a).magnitude;
                    acc += len;
                    if (acc < 3.8f) continue;
                    acc = 0f;
                    if (DistTo(MoscowPlan.River, a.x, a.y) < 14f || m.DistToRoad(a.x, a.y) < m.Def.roadWidth + 3f) continue;
                    m.Put("MoscowSnowTrench", a.x, a.y, -Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                    if (m.R() < 0.5f) m.Decal("Stain", a.x, a.y, 6f, m.R(0f, 360f), 1f);
                }
            }
            foreach (var w in MoscowPlan.Wire)
                for (int i = 0; i + 1 < w.Length; i++)
                {
                    Vector2 a = w[i], b = w[i + 1], d = (b - a).normalized; float len = (b - a).magnitude;
                    for (float t = 1.5f; t < len; t += 3f)
                    {
                        var p = a + d * t;
                        if (m.DistToRoad(p.x, p.y) < m.Def.roadWidth + 2f) continue;
                        m.Put("MoscowBarbedWire", p.x, p.y, -Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                    }
                }
            foreach (var b in MoscowPlan.Bunkers)
            {
                var o = m.Solid("MoscowLogBunker", b.x, b.y, b.y < 0f ? 0f : 0f, new Vector3(5.4f, 2.4f, 4.4f), 0f, false);
                o.AddComponent<Cover>();
                m.Decal("Stain", b.x, b.y, 9f, 0f, 1f);
            }
            foreach (var h in MoscowPlan.Hedgehogs)
                if (DistTo(MoscowPlan.River, h.x, h.y) > 9f) m.Put("MoscowHedgehogM", h.x, h.y, m.R(0f, 360f), m.R(0.95f, 1.1f));
            for (int i = 0; i < MoscowPlan.Wrecks.Length; i++)
            {
                var w = MoscowPlan.Wrecks[i];
                bool tank = i % 3 != 2;
                string u = tank ? (i % 2 == 0 ? "GermanPanzerIV" : "SovietT34") : (i % 2 == 0 ? "GermanTruck" : "SovietTruck");
                m.Wreck(u, w.x, w.y, m.R(0f, 360f), i % 2 == 0);
            }
            foreach (var g in MoscowPlan.Guns) m.Put("Barricade", g.x, g.y, m.R(0f, 360f), 0.8f);
        }

        static void CityEdge(MapBuilder m)
        {
            var f = MoscowPlan.Factory;
            var parts = new[] { (new Vector3(0f, 3.5f, 0f), new Vector3(34f, 7f, 14f)), (new Vector3(21.6f, 2.4f, -4f), new Vector3(8.4f, 4.8f, 6.4f)) };
            m.SolidParts("MoscowFactorydamaged", f.x, f.y, 180f, parts);
            m.Decal("Scorch", f.x - 4f, f.y - 9f, 12f, 0f, 1f);
            m.SmokeColumn(f.x - 21.6f, f.y + 4f, 5f);
            int n = 0;
            foreach (var c in MoscowPlan.CityEdge)
            {
                bool b = n % 2 == 1;
                string st = c.state;
                string name = "MoscowBrick" + (b ? "B" : "A") + st;
                float W = b ? 11f : 14f, D = b ? 8f : 9f, H = b ? 12f : 9f;
                m.Solid(name, c.x, c.z, c.yaw + 180f, new Vector3(W + 0.3f, H, D + 0.3f));
                if (st != "intact") { m.Decal("Scorch", c.x, c.z, 14f, m.R(0f, 360f), 1f); m.RuinSmoke(c.x, c.z, 0f, new Vector3(0f, 9f, 0f)); }
                n++;
            }
        }

        static void Woods(MapBuilder m)
        {
            // spruce edges and birch groves: 12 m cells inside the plan polygons, kept off roads, the river, the railway and the supplies
            void Fill(Vector2[] poly, string[] mix, float density, float step)
            {
                float x0 = 1e9f, x1 = -1e9f, z0 = 1e9f, z1 = -1e9f;
                foreach (var p in poly) { x0 = Mathf.Min(x0, p.x); x1 = Mathf.Max(x1, p.x); z0 = Mathf.Min(z0, p.y); z1 = Mathf.Max(z1, p.y); }
                for (float z = z0 + step / 2f; z < z1; z += step)
                    for (float x = x0 + step / 2f; x < x1; x += step)
                    {
                        var q = new Vector2(x + m.R(-2f, 2f), z + m.R(-2f, 2f));
                        if (!InPoly(q, poly) || !Free(m, q.x, q.y, step * 0.7f)) continue;
                        m.Forest(q.x, q.y, step - 1f, step - 1f, mix, "BushSnow", density);
                    }
            }
            foreach (var p in MoscowPlan.Spruce) Fill(p, Spruce, 0.55f, 13f);
            foreach (var p in MoscowPlan.Birch) Fill(p, Birch, 0.8f, 12f);
        }
    }
}
