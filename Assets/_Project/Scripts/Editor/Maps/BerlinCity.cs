using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace YellowFront.EditorTools
{
    /// <summary>
    /// Stage 5: dresses the whole of Berlin from the approved plan (BerlinPlan) with the Wilhelmine kit. Every straight street gets a continuous frontage
    /// 8 m off its axis: corner buildings at the junctions, tenements A/B/C between them, lost lots with scarred firewalls where a house is gone.
    /// About 70 % of the modules are ruined (shell or collapsed), 20 % damaged, 10 % intact. The golden patch is built by BerlinDress.Patch and skipped here.
    /// </summary>
    public static class BerlinCity
    {
        const float H = BerlinDress.Facade, Depth = BerlinDress.Depth, Arm = 12.4f, Limit = 168f;

        struct Seg { public bool alongZ; public float c, t0, t1; }
        static readonly List<Seg> segs = new();
        static readonly List<Rect> placed = new();
        static readonly Dictionary<(int, int), List<Vector2>> arms = new();
        static readonly string[] Tones = { "grey", "beige", "ochre", "soot", "grey", "beige" };
        static MapBuilder M;
        static int lampTick;

        // ---------------------------------------------------------------------------------------------------- geometry helpers
        public static float DistToCanal(float x, float z)
        {
            float best = 1e9f;
            var p = new Vector2(x, z);
            var c = BerlinPlan.Canal;
            for (int i = 0; i + 1 < c.Length; i++)
            {
                Vector2 a = c[i], b = c[i + 1], ab = b - a;
                if (ab.sqrMagnitude < 1e-4f) continue;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                best = Mathf.Min(best, (p - (a + ab * t)).magnitude);
            }
            return best;
        }

        static bool InPoly(Vector2 p, Vector2[] poly)
        {
            bool inside = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
                if ((poly[i].y > p.y) != (poly[j].y > p.y) && p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x) inside = !inside;
            return inside;
        }

        public static bool InTiergarten(float x, float z) => InPoly(new Vector2(x, z), BerlinPlan.Tiergarten);

        static float RectDist(Rect r, Vector2 p) => new Vector2(Mathf.Max(r.xMin - p.x, 0f, p.x - r.xMax), Mathf.Max(r.yMin - p.y, 0f, p.y - r.yMax)).magnitude;

        static Rect Inflate(Rect r, float d) => new(r.xMin - d, r.yMin - d, r.width + 2f * d, r.height + 2f * d);

        static readonly Rect ReichstagZone = new(-78f, 26f, 94f, 46f);   // Reichstag, the jogged street round it and the Gate's approach

        static bool Blocked(Rect r)
        {
            if (r.xMin < -Limit || r.xMax > Limit || r.yMin < -Limit || r.yMax > Limit) return true;
            if (r.Overlaps(Inflate(BerlinDress.PatchRect, 0.5f)) || r.Overlaps(ReichstagZone)) return true;
            foreach (var hq in new[] { MapBuilder.PlayerHq, MapBuilder.EnemyHq })
                if (RectDist(r, new Vector2(hq.x, hq.z)) < 34f) return true;
            foreach (var s in M.Def.supplies)
                if (RectDist(r, new Vector2(s.pos.x, s.pos.z)) < s.radius + 3f) return true;
            var pts = new[] { r.min, r.max, new Vector2(r.xMin, r.yMax), new Vector2(r.xMax, r.yMin), r.center, new Vector2(r.center.x, r.yMin), new Vector2(r.center.x, r.yMax), new Vector2(r.xMin, r.center.y), new Vector2(r.xMax, r.center.y) };
            foreach (var p in pts)
            {
                if (DistToCanal(p.x, p.y) < 9f) return true;
                if (InTiergarten(p.x, p.y)) return true;
            }
            var shrunk = Inflate(r, -0.6f);
            foreach (var q in placed) if (shrunk.Overlaps(q)) return true;
            return false;
        }

        // ---------------------------------------------------------------------------------------------------- module choice
        static string PickState()
        {
            float r = M.R();
            return r < 0.10f ? "intact" : r < 0.30f ? "damaged" : r < 0.75f ? "shell" : "collapsed";
        }

        static string PickTone(string state)
        {
            if ((state == "shell" || state == "collapsed") && M.R() < 0.3f) return "soot";
            return Tones[M.Rng.Next(Tones.Length)];
        }

        // ---------------------------------------------------------------------------------------------------- the street frames
        static void Collect()
        {
            segs.Clear();
            foreach (var line in BerlinPlan.Streets)
                for (int i = 0; i + 1 < line.Length; i++)
                {
                    Vector2 a = line[i], b = line[i + 1];
                    if (Mathf.Abs(a.x - b.x) < 0.01f) Add(true, a.x, a.y, b.y);
                    else if (Mathf.Abs(a.y - b.y) < 0.01f) Add(false, a.y, a.x, b.x);
                }
        }

        static void Add(bool alongZ, float c, float u, float v)
        {
            float t0 = Mathf.Clamp(Mathf.Min(u, v), -Limit - 20f, Limit + 20f), t1 = Mathf.Clamp(Mathf.Max(u, v), -Limit - 20f, Limit + 20f);
            for (int k = 0; k < segs.Count; k++)   // merge with a collinear neighbour
            {
                var s = segs[k];
                if (s.alongZ == alongZ && Mathf.Abs(s.c - c) < 0.01f && t0 <= s.t1 + 0.01f && t1 >= s.t0 - 0.01f)
                {
                    s.t0 = Mathf.Min(s.t0, t0); s.t1 = Mathf.Max(s.t1, t1); segs[k] = s;
                    return;
                }
            }
            segs.Add(new Seg { alongZ = alongZ, c = c, t0 = t0, t1 = t1 });
        }

        static List<float> Crossings(int si)
        {
            var s = segs[si];
            var list = new List<float>();
            foreach (var o in segs)
                if (o.alongZ != s.alongZ && s.c >= o.t0 - 0.01f && s.c <= o.t1 + 0.01f && o.c >= s.t0 - 0.01f && o.c <= s.t1 + 0.01f) list.Add(o.c);
            list.Sort();
            return list;
        }

        static void AddArm(int si, int side, float a, float b)
        {
            var key = (si, side);
            if (!arms.TryGetValue(key, out var l)) arms[key] = l = new List<Vector2>();
            l.Add(new Vector2(Mathf.Min(a, b), Mathf.Max(a, b)));
        }

        // ---------------------------------------------------------------------------------------------------- the build
        public static void Dress(MapBuilder m)
        {
            M = m; placed.Clear(); arms.Clear(); lampTick = 0;
            Collect();
            int nCorner = 0, nTen = 0, nGap = 0;

            // --- corner buildings at every junction quadrant whose two streets run on for a full arm
            for (int i = 0; i < segs.Count; i++)
                for (int j = 0; j < segs.Count; j++)
                {
                    Seg a = segs[i], b = segs[j];
                    if (!a.alongZ || b.alongZ) continue;
                    float cx = a.c, cz = b.c;
                    if (cx < b.t0 || cx > b.t1 || cz < a.t0 || cz > a.t1) continue;
                    for (int qx = -1; qx <= 1; qx += 2)
                        for (int qz = -1; qz <= 1; qz += 2)
                        {
                            float reach = H + Arm;
                            float za = cz + qz * reach, xb = cx + qx * reach;
                            if (za < a.t0 || za > a.t1 || xb < b.t0 || xb > b.t1) continue;
                            float px = cx + qx * H, pz = cz + qz * H;
                            var armX = new Rect(Mathf.Min(px, px + qx * Arm), Mathf.Min(pz, pz + qz * Depth), Arm, Depth);
                            var armZ = new Rect(Mathf.Min(px, px + qx * Depth), Mathf.Min(pz, pz + qz * Arm), Depth, Arm);
                            if (Blocked(armX) || Blocked(armZ)) continue;
                            string state = PickState();
                            int gf = M.Rng.Next(3);
                            float yaw = qx > 0 ? (qz > 0 ? 180f : 270f) : (qz > 0 ? 90f : 0f);
                            BerlinDress.Corner(M, state, gf, px, pz, yaw, PickTone(state));
                            placed.Add(armX); placed.Add(armZ);
                            AddArm(i, qx, cz + qz * H, cz + qz * (H + Arm));
                            AddArm(j, qz, cx + qx * H, cx + qx * (H + Arm));
                            BerlinDress.SidewalkRun(M, 'x', pz, -qz, Mathf.Min(px, px + qx * Arm), Mathf.Max(px, px + qx * Arm));
                            BerlinDress.SidewalkRun(M, 'z', px, -qx, Mathf.Min(pz, pz + qz * Arm), Mathf.Max(pz, pz + qz * Arm));
                            nCorner++;
                        }
                }

            // --- tenements along every frontage between the corners
            for (int si = 0; si < segs.Count; si++)
            {
                var s = segs[si];
                var cross = Crossings(si);
                for (int side = -1; side <= 1; side += 2)
                {
                    var blockedIv = new List<Vector2>();
                    foreach (var t in cross) blockedIv.Add(new Vector2(t - H, t + H));
                    if (arms.TryGetValue((si, side), out var al)) blockedIv.AddRange(al);
                    blockedIv.Sort((p, q) => p.x.CompareTo(q.x));
                    float cur = s.t0;
                    var free = new List<Vector2>();
                    foreach (var iv in blockedIv)
                    {
                        if (iv.x > cur + 3.2f) free.Add(new Vector2(cur, Mathf.Min(iv.x, s.t1)));
                        cur = Mathf.Max(cur, iv.y);
                    }
                    if (s.t1 > cur + 3.2f) free.Add(new Vector2(cur, s.t1));
                    foreach (var iv in free) Fill(s, side, iv.x, iv.y, ref nTen, ref nGap);
                }
            }
            Debug.Log($"BerlinCity: {nCorner} corner buildings, {nTen} tenements, {nGap} lost lots");
        }

        struct Slot { public float a, w; public string layout, state, tone; public int gf; public bool gap; }

        static void Fill(Seg s, int side, float u0, float u1, ref int nTen, ref int nGap)
        {
            float line = s.c + side * H;
            var slots = new List<Slot>();
            float pos = u0;
            string prevLayout = "";
            while (u1 - pos >= 12.75f)
            {
                float rem = u1 - pos;
                var cand = new List<(string l, float w)>();
                foreach (var (l, w) in new[] { ("A", 16f), ("B", 12.8f), ("C", 19.2f), ("A", 16f) })
                    if (w <= rem + 0.01f && l != prevLayout) cand.Add((l, w));
                if (cand.Count == 0) foreach (var (l, w) in new[] { ("A", 16f), ("B", 12.8f), ("C", 19.2f) }) if (w <= rem + 0.01f) cand.Add((l, w));
                var good = cand.FindAll(c => rem - c.w < 0.01f || rem - c.w >= 12.75f);
                var pick = (good.Count > 0 ? good : cand)[M.Rng.Next(good.Count > 0 ? good.Count : cand.Count)];
                bool gap = M.R() < 0.07f && slots.Count > 0;
                string state = PickState();
                int gf = pick.l == "B" ? M.Rng.Next(2) : M.Rng.Next(3);
                slots.Add(new Slot { a = pos, w = pick.w, layout = pick.l, state = state, tone = PickTone(state), gf = gf, gap = gap });
                prevLayout = pick.l;
                pos += pick.w;
            }
            // leftover: a passage / lost lot
            float left = u1 - pos;
            if (left >= 3f) slots.Add(new Slot { a = pos, w = left, gap = true });

            for (int i = 0; i < slots.Count; i++)
            {
                var sl = slots[i];
                Rect fp = s.alongZ
                    ? new Rect(side > 0 ? line : line - Depth, sl.a, Depth, sl.w)
                    : new Rect(sl.a, side > 0 ? line : line - Depth, sl.w, Depth);
                if (sl.gap || Blocked(fp))
                {
                    if (sl.w < 6f || Blocked(fp)) { if (!sl.gap) slots[i] = new Slot { a = sl.a, w = sl.w, gap = true, state = "blocked" }; continue; }
                    nGap++;
                    float mid = sl.a + sl.w * 0.5f;
                    float sc = Mathf.Clamp(sl.w / 9f, 0.8f, 1.7f);
                    var size = new Vector3(9f * sc, 2.4f * sc, 6.5f * sc);
                    var pile = s.alongZ
                        ? M.Solid("BerlinStreet_RubblePileM", line + side * 4.5f, mid, M.R(0f, 360f), size, 0f, false)
                        : M.Solid("BerlinStreet_RubblePileM", mid, line + side * 4.5f, M.R(0f, 360f), size, 0f, false);
                    if (pile != null) pile.transform.localScale = Vector3.one * sc;
                    placed.Add(fp);
                    continue;
                }
                float facing = s.alongZ ? (side > 0 ? 270f : 90f) : (side > 0 ? 180f : 0f);
                BerlinDress.Ten(M, sl.layout, sl.state, sl.gf, facing, line, sl.a, sl.tone);
                placed.Add(fp);
                nTen++;
                if (s.alongZ) BerlinDress.SidewalkRun(M, 'z', line, -side, sl.a, sl.a + sl.w);
                else BerlinDress.SidewalkRun(M, 'x', line, -side, sl.a, sl.a + sl.w);
                if ((lampTick++ & 1) == 0 && sl.state != "collapsed")
                {
                    float mid = sl.a + sl.w * 0.5f;
                    bool bent = M.R() < 0.33f;
                    string lamp = bent ? "BerlinStreet_LampBent" : "BerlinStreet_Lamp";
                    if (s.alongZ) M.Put(lamp, line - side * 1.8f, mid, side > 0 ? 90f : -90f);
                    else M.Put(lamp, mid, line - side * 1.8f, side > 0 ? 0f : 180f);
                }
            }
            // scarred firewalls where a standing building meets a gap
            for (int i = 0; i < slots.Count; i++)
            {
                var sl = slots[i];
                if (sl.state != null && sl.state != "blocked" && !sl.gap) continue;
                if (!sl.gap || sl.w < 6f || sl.state == "blocked") continue;
                bool leftStands = i > 0 && !slots[i - 1].gap && slots[i - 1].state != "collapsed";
                bool rightStands = i + 1 < slots.Count && !slots[i + 1].gap && slots[i + 1].state != "collapsed";
                string variant = M.R() < 0.65f ? "Scar" : "Blank";
                int floors = M.R() < 0.6f ? 5 : 4;
                float perp = line + side * Depth * 0.5f;
                if (leftStands)
                {
                    float p = sl.a + 0.225f;
                    if (s.alongZ) BerlinDress.Firewall(M, variant, floors, perp, p, 270f); else BerlinDress.Firewall(M, variant, floors, p, perp, 0f);
                }
                if (rightStands)
                {
                    float p = sl.a + sl.w - 0.225f;
                    if (s.alongZ) BerlinDress.Firewall(M, variant, floors, perp, p, 90f); else BerlinDress.Firewall(M, variant, floors, p, perp, 180f);
                }
            }
        }

        // ---------------------------------------------------------------------------------------------------- plan props
        static bool InPatch(float x, float z, float pad = 2f) => BerlinDress.InPatch(x, z, pad);

        static bool OnCrossStreet(float z)
        {
            foreach (var s in segs) if (!s.alongZ && Mathf.Abs(s.c - z) < 3f) return true;
            return false;
        }

        public static void Props(MapBuilder m)
        {
            M = m;
            // barricades from the plan: rubble across, anti-tank, burnt trams
            foreach (var (x, z, kind) in BerlinPlan.Barricades)
            {
                if (InPatch(x, z)) continue;
                float yaw = OnCrossStreet(z) ? 90f : 0f;
                yaw += m.R(-10f, 10f);
                if (kind == "tram") m.Solid("BerlinStreet_TramWreck", x, z, yaw + 90f, new Vector3(2.8f, 3.4f, 9.6f), 0f, false);
                else if (kind == "at") m.Solid("BerlinStreet_BarricadeAT", x, z, yaw, new Vector3(5.6f, 1.3f, 2.2f), 0f, false);
                else m.Solid("BerlinStreet_BarricadeRubble", x, z, yaw, new Vector3(5.6f, 1.4f, 1.6f), 0f, false);
            }
            // rubble mountains shape the lanes
            foreach (var r in BerlinPlan.Mountains)
            {
                if (InPatch(r.x, r.y)) continue;
                float sc = Mathf.Clamp(r.z / 7.5f, 0.75f, 1.2f);
                var g = m.Solid("BerlinStreet_RubbleMountainM", r.x, r.y, m.R(0f, 360f), new Vector3(11f * sc, 3.6f * sc, 9f * sc), 0f, false);
                if (g != null) g.transform.localScale = Vector3.one * sc;
            }
            foreach (var u in BerlinPlan.UBahn)
                if (!InPatch(u.x, u.y)) { m.Put("BerlinStreet_UBahn", u.x, u.y, 0f); m.Solid("BerlinStreet_UBahn", u.x, u.y, 0f, new Vector3(3.8f, 1.2f, 5.0f), 0f, false); }
            foreach (var (x, z, kind) in BerlinPlan.Wrecks)
            {
                if (InPatch(x, z)) continue;
                float yaw = m.R(0f, 360f);
                if (kind == "tank") m.Wreck(m.R() < 0.5f ? "SovietT34" : "GermanPanzerIV", x, z, yaw, m.R() < 0.6f);
                else if (kind == "truck") m.Solid("BerlinStreet_TruckWreck", x, z, yaw, new Vector3(2.4f, 2.4f, 6.8f), 0f, false);
                else m.Solid("BerlinStreet_TramWreck", x, z, yaw, new Vector3(2.8f, 3.4f, 9.6f), 0f, false);
            }
            // tram lines with torn sections, and their wire poles
            for (float x = -Limit; x < Limit; x += 4f)
            {
                if (InPatch(x, -43.2f, 3f) || Mathf.Abs(x + 24f) < 5f || Mathf.Abs(x - 24f) < 5f || Mathf.Abs(x - 84f) < 6f) continue;
                m.Put(m.R() < 0.14f ? "BerlinStreet_TramTrackTorn" : "BerlinStreet_TramTrack", x, -43.2f, 90f);
            }
            for (float z = -Limit; z < 80f; z += 4f)
            {
                if (Mathf.Abs(z + 42f) < 9f || Mathf.Abs(z - 2f) < 9f || Mathf.Abs(z - 46f) < 9f) continue;
                if (MapBuilder.PlayerHq.z + 30f > z && z > MapBuilder.PlayerHq.z - 30f) continue;
                if (BerlinDress.InPatch(-1.6f, z, 0f)) continue;
                m.Put(m.R() < 0.12f ? "BerlinStreet_TramTrackTorn" : "BerlinStreet_TramTrack", -1.6f, z, 0f);
            }
            int wi = 0;
            foreach (var p in BerlinPlan.WirePoles)
                if (!InPatch(p.x, p.y, 3f) && DistToCanal(p.x, p.y) > 8f) m.Put(wi++ % 5 == 3 ? "BerlinStreet_WirePoleBent" : "BerlinStreet_WirePole", p.x, p.y, p.y < 0f ? -90f : 90f);
            // craters in the paving
            foreach (var c in BerlinPlan.Craters)
            {
                if (InPatch(c.x, c.y, 3f)) continue;
                string k = m.R() < 0.4f ? "BerlinStreet_CraterS" : m.R() < 0.7f ? "BerlinStreet_CraterM" : "BerlinStreet_CraterL";
                m.Put(k, c.x, c.y, m.R(0f, 360f));
            }
            // Tiergarten: shattered trees, stumps, thin woods
            int si = 0;
            foreach (var p in BerlinPlan.Stumps)
            {
                if (InPatch(p.x, p.y, 2f) || DistToCanal(p.x, p.y) < 7f) continue;
                m.Put(new[] { "BerlinStreet_StumpA", "BerlinStreet_StumpB", "BerlinStreet_StumpC" }[si++ % 3], p.x, p.y, m.R(0f, 360f), m.R(0.85f, 1.3f));
            }
            var trees = new[] { "OakA", "BirchA", "OakB", "BirchB", "BurntTreeA", "BurntTreeA" };
            for (int i = 0; i < 26; i++)
            {
                float x = m.R(-166f, -100f), z = m.R(2f, 130f);
                if (!InTiergarten(x, z) || m.DistToRoad(x, z) < m.Def.roadWidth + 6f || DistToCanal(x, z) < 8f || m.NearSupply(x, z, 12f)) continue;
                m.Forest(x, z, 14f, 12f, trees, "BushB", 0.6f);
            }
        }

        // ---------------------------------------------------------------------------------------------------- landmarks and the canal
        public static void Landmarks(MapBuilder m)
        {
            M = m;
            var r = BerlinPlan.Reichstag;
            m.Solid("BerlinStreet_Reichstag", r.x, r.y, 180f, new Vector3(r.width, 13f, r.height), 0f, true);
            m.Put("BerlinStreet_RubblePileM", r.x - 15.5f, r.y + 1f, 40f, 1.0f);
            m.Fire(r.x - 3f, r.y - 2f, 1.2f); m.RuinSmoke(r.x, r.y, 0f, new Vector3(0f, 22f, 0f));
            m.Solid("BerlinStreet_RubbleMountainM", r.x + 15f, r.y + 11f, 120f, new Vector3(9f, 3f, 8f), 0f, false);
            // Brandenburg Gate: shot up, scorched, rubble at the pillars
            var g = BerlinPlan.Gate;
            m.Put("BerlinStreet_RubblePileS", g.x - 5f, g.y + 4f, 10f, 1f);
            m.Put("BerlinStreet_RubblePileS", g.x + 6f, g.y - 3f, 200f, 1f);
            m.Decal("Scorch", g.x, g.y, 14f, 0f); m.Fire(g.x + 2.5f, g.y + 3f, 1f);
            // Flakturm on the horizon
            m.Put("BerlinStreet_FlakTower", BerlinPlan.FlakTower.x, BerlinPlan.FlakTower.y, 200f);
            foreach (var s in BerlinPlan.Smoke) m.SmokeColumn(s.x, s.y, 7f + m.R(0f, 3f));
            Canal(m);
        }

        /// <summary>A strip of dark, still water along the canal; the terrain (dished by MapBuilder.Canal) hides it wherever the ground rises to a street or the plaza.</summary>
        static void Canal(MapBuilder m)
        {
            var c = BerlinPlan.Canal;
            float y = -m.Def.canalDepth + 0.8f;
            var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
            float along = 0f;
            for (int i = 0; i < c.Length; i++)
            {
                Vector2 d = (i + 1 < c.Length ? c[i + 1] - c[i] : c[i] - c[i - 1]).normalized;
                if (i > 0 && i + 1 < c.Length) d = ((c[i + 1] - c[i]).normalized + (c[i] - c[i - 1]).normalized).normalized;
                Vector2 n = new(-d.y, d.x);
                float half = m.Def.canalHalf + 1.5f;
                verts.Add(new Vector3(c[i].x + n.x * half, y, c[i].y + n.y * half)); verts.Add(new Vector3(c[i].x - n.x * half, y, c[i].y - n.y * half));
                if (i > 0) along += (c[i] - c[i - 1]).magnitude;
                uvs.Add(new Vector2(0f, along / 6f)); uvs.Add(new Vector2(1f, along / 6f));
                if (i > 0) { int b = i * 2; tris.AddRange(new[] { b - 2, b, b - 1, b - 1, b, b + 1 }); }
            }
            var mesh = new Mesh { name = "CanalWater" };
            mesh.SetVertices(verts); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var go = new GameObject("CanalWater");
            go.transform.SetParent(m.Deco, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = WaterMaterial();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // stone kerb along both bank tops, wherever the ground is really dished
            for (int i = 0; i + 1 < c.Length; i++)
            {
                Vector2 d = (c[i + 1] - c[i]), n = new Vector2(-d.y, d.x).normalized;
                float len = d.magnitude, yaw = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg + 90f;
                for (float t = 2f; t < len; t += 4f)
                    foreach (float sd in new[] { -1f, 1f })
                    {
                        var p = c[i] + d.normalized * t + n * sd * (m.Def.canalHalf + m.Def.canalBank + 0.4f);
                        var inside = c[i] + d.normalized * t + n * sd * (m.Def.canalHalf - 0.5f);
                        if (m.Canal(inside.x, inside.y, 99f) < m.Def.canalDepth * 0.9f || Mathf.Abs(p.x) > 168f || Mathf.Abs(p.y) > 168f) continue;
                        m.Put("BerlinStreet_Kerb", p.x, p.y, yaw);
                    }
            }
            // oily dark rubble and flotsam at the banks
            for (int i = 0; i + 1 < c.Length; i += 3)
                if (m.R() < 0.6f) m.Put("BerlinStreet_RubblePileS", c[i].x + m.R(-1f, 1f), c[i].y + (m.R() < 0.5f ? 5.4f : -5.4f), m.R(0f, 360f), 0.7f);
        }

        static Material WaterMaterial()
        {
            const string path = "Assets/_Project/Materials/Fx/Water_Canal.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                System.IO.Directory.CreateDirectory("Assets/_Project/Materials/Fx");
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", new Color(0.20f, 0.31f, 0.31f));   // murky green-grey canal water under the smoke
            mat.SetFloat("_Smoothness", 0.85f); mat.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
