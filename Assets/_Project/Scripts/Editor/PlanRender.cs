using System.Text;
using UnityEditor;
using UnityEngine;

namespace YellowFront.EditorTools
{
    /// <summary>Top-down plan of Kursk's land use and dressing budget, drawn from the same data and functions the dressing uses. Writes Screenshots/ArtPass/Kursk_plan.svg + stats.</summary>
    public static class PlanRender
    {
        const float World = 400f, Play = 165f;
        const int N = 800;   // raster pixels (0.5 m)

        static float X(float x) => (x + 200f) * 2.6f;
        static float Y(float z) => (200f - z) * 2.6f;

        public static string Run()
        {
            var def = Kursk.Def;
            var m = MapBuilder.ForPlan(def);
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
            var px = new Color32[N * N];
            string[] names = { "Wheat", "Rye", "Sunflowers", "Fallow", "Weed strips / grass", "Balka (ravine + banks)", "Groves", "Villages &amp; gardens", "Roads / tracks / resource earth", "Base areas", "Outside play area", "Tall steppe grass", "Meadow / pasture" };
            var tally = new double[names.Length];
            Color32[] col =
            {
                new(0xDC, 0xC4, 0x7C, 255), new(0xC4, 0xB8, 0x8E, 255), new(0xC9, 0xC2, 0x30, 255), new(0xA8, 0x98, 0x66, 255), new(0x7E, 0x9E, 0x4A, 255), new(0x35, 0x5E, 0x3A, 255),
                new(0x2D, 0x7A, 0x3A, 255), new(0xC9, 0x7C, 0x5C, 255), new(0x84, 0x66, 0x48, 255), new(0x76, 0x80, 0x9A, 255), new(0x3A, 0x3F, 0x36, 255), new(0x9A, 0xA6, 0x52, 255), new(0x6C, 0xC0, 0x5A, 255),
            };
            int hq = 9;
            for (int j = 0; j < N; j++)
                for (int i = 0; i < N; i++)
                {
                    float x = -World / 2 + (i + 0.5f) * World / N, z = -World / 2 + (j + 0.5f) * World / N;
                    int cls;
                    bool inside = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) <= Play;
                    float road = m.DistToRoad(x, z);
                    var c = m.Crop(x, z);
                    if (!inside) cls = 10;
                    else if (Mathf.Min(Vector2.Distance(new Vector2(x, z), new Vector2(MapBuilder.PlayerHq.x, MapBuilder.PlayerHq.z)), Vector2.Distance(new Vector2(x, z), new Vector2(MapBuilder.EnemyHq.x, MapBuilder.EnemyHq.z))) < 24f) cls = hq;
                    else if (road < def.roadWidth + 1.2f) cls = 8;
                    else if (NearSupply(def, x, z)) cls = 8;
                    else if (m.Ravine(x, z) > 0.02f) cls = 5;
                    else if (InZone(def, x, z, 0, 7)) cls = 7;
                    else if (InZone(def, x, z, 7, 11)) cls = 6;
                    else if (c.cover > 0.5f) cls = c.kind switch { 3 => 2, 4 => 1, 2 => 3, 5 => 11, 6 => 12, _ => 0 };
                    else cls = 4;
                    px[j * N + i] = col[cls];
                    tally[cls] += 1;
                }
            tex.SetPixels32(px); tex.Apply();
            string b64 = System.Convert.ToBase64String(tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            double playTotal = 0; for (int k = 0; k < tally.Length; k++) if (k != 10) playTotal += tally[k];
            var sb = new StringBuilder();
            sb.Append("<svg xmlns='http://www.w3.org/2000/svg' xmlns:xlink='http://www.w3.org/1999/xlink' width='1500' height='1500' font-family='Helvetica, Arial, sans-serif'>");
            sb.Append("<rect width='1500' height='1500' fill='#1d1f1b'/>");
            sb.Append($"<image x='0' y='0' width='1040' height='1040' xlink:href='data:image/png;base64,{b64}' style='image-rendering:auto'/>");
            // play-area frame
            sb.Append($"<rect x='{X(-Play)}' y='{Y(Play)}' width='{2 * Play * 2.6f}' height='{2 * Play * 2.6f}' fill='none' stroke='#ffffff' stroke-opacity='.35' stroke-dasharray='6 6'/>");
            // lanes
            string[] laneNames = { "CENTRE LANE", "", "WEST LANE", "EAST LANE", "", "" };
            for (int r = 0; r < def.roads.Length; r++)
            {
                var pts = new StringBuilder();
                foreach (var p in def.roads[r]) pts.Append($"{X(p.x):F0},{Y(p.y):F0} ");
                sb.Append($"<polyline points='{pts}' fill='none' stroke='#fff' stroke-opacity='.55' stroke-width='2' stroke-dasharray='10 7'/>");
            }
            sb.Append(Label(X(8f), Y(63f), "CENTRE LANE", 14, "#fff", 0.9f));
            sb.Append(Label(X(-62f), Y(-46f), "WEST LANE", 14, "#fff", 0.9f));
            sb.Append(Label(X(70f), Y(46f), "EAST LANE", 14, "#fff", 0.9f));
            sb.Append(Label(X(-170f), Y(-8f), "E-W ROAD", 12, "#fff", 0.8f));
            // berms
            foreach (var b in def.berms) sb.Append($"<rect x='{X(b.x - b.w)}' y='{Y(b.y + b.z)}' width='{2 * b.w * 2.6f}' height='{2 * b.z * 2.6f}' fill='#6b4a2a' fill-opacity='.8' stroke='#e8c89a'/>");
            foreach (var f in def.folds) { var pts = string.Join(" ", System.Linq.Enumerable.Select(f.pts, q => $"{X(q.x)},{Y(q.y)}")); sb.Append($"<polyline points='{pts}' fill='none' stroke='#6b4a2a' stroke-opacity='.9' stroke-width='{f.halfWidth * 2.6f * 1.2f}' stroke-linecap='round' stroke-linejoin='round'/>"); }
            // trails
            foreach (var t in KurskLayout.Trails)
            {
                var pts = new StringBuilder();
                foreach (var p in t) pts.Append($"{X(p.x):F0},{Y(p.y):F0} ");
                sb.Append($"<polyline points='{pts}' fill='none' stroke='#3a2a1a' stroke-width='3' stroke-linecap='round'/>");
            }
            // lane groves that stay as blockers
            for (int k = 7; k < def.noCrop.Length; k++) sb.Append($"<circle cx='{X(def.noCrop[k].x)}' cy='{Y(def.noCrop[k].y)}' r='{def.noCrop[k].z * 2.6f}' fill='none' stroke='#c8f0c0' stroke-dasharray='4 3'/>");
            // resource points / objective
            foreach (var s in def.supplies)
            {
                sb.Append($"<circle cx='{X(s.pos.x)}' cy='{Y(s.pos.z)}' r='{s.radius * 2.6f}' fill='#ffd23a' fill-opacity='.18' stroke='#ffd23a' stroke-width='2'/>");
                sb.Append(s.home ? Label(X(s.pos.x), Y(s.pos.z) + s.radius * 2.6f + 14f, s.name.ToUpper() + " (home yard)", 11, "#ffe27a", 1f, "middle") : Label(X(s.pos.x), Y(s.pos.z) + 4f, s.name == "Hill 252" ? "HILL 252 (objective)" : s.name.ToUpper(), 11, "#ffe27a", 1f, "middle"));
            }
            // headquarters (spawns)
            sb.Append(Star(X(MapBuilder.PlayerHq.x), Y(MapBuilder.PlayerHq.z), "PLAYER HQ / SPAWN"));
            sb.Append(Star(X(MapBuilder.EnemyHq.x), Y(MapBuilder.EnemyHq.z), "ENEMY HQ / SPAWN"));
            // buildings
            foreach (var h in KurskLayout.Village) sb.Append(House(h));
            foreach (var h in KurskLayout.Hamlet) sb.Append(House(h));
            sb.Append($"<rect x='{X(KurskLayout.Church.x) - 9}' y='{Y(KurskLayout.Church.y) - 14}' width='18' height='28' fill='#f2efe6' stroke='#222' stroke-width='2'/>{Label(X(KurskLayout.Church.x) + 14, Y(KurskLayout.Church.y) + 4, "CHURCH", 11, "#fff", 1f)}");
            sb.Append($"<circle cx='{X(KurskLayout.Windmill.x)}' cy='{Y(KurskLayout.Windmill.y)}' r='10' fill='#f2efe6' stroke='#222' stroke-width='2'/>{Label(X(KurskLayout.Windmill.x) + 14, Y(KurskLayout.Windmill.y) + 4, "WINDMILL (own rise)", 11, "#fff", 1f)}");
            sb.Append(Label(X(-98f), Y(30f), "VILLAGE STRIP (5 houses)", 13, "#fff", 1f, "middle"));
            foreach (var t in KurskLayout.ChurchTrees) sb.Append(Tree(X(t.x), Y(t.y), 5));
            foreach (var t in KurskLayout.LoneTrees) sb.Append(Tree(X(t.x), Y(t.y), 7));
            foreach (var cl in KurskLayout.Clumps) for (int k = 0; k < (int)cl.z; k++) sb.Append(Tree(X(cl.x) + (k - 1) * 9f, Y(cl.y) + (k % 2) * 7f, 5));
            foreach (var h in KurskLayout.Village) if (h.state != KurskLayout.State.Burnt || true) { sb.Append(Tree(X(h.x) + 18f, Y(h.z) + (h.z > 0 ? -16f : 16f), 4)); sb.Append(Tree(X(h.x) - 16f, Y(h.z) + (h.z > 0 ? -12f : 12f), 4)); }
            foreach (var hl in KurskLayout.Hills) sb.Append($"<circle cx='{X(hl.x)}' cy='{Y(hl.y)}' r='{hl.z * 2.6f}' fill='none' stroke='#fff' stroke-opacity='.6' stroke-dasharray='2 5' stroke-width='2'/>");
            sb.Append(Label(X(-11f), Y(9f) - 36f * 2.6f - 6f, "HILL 252 RISE (+2.8 m, gentle)", 11, "#fff", 1f, "middle"));
            foreach (var r in def.ravines)
                for (int i = 0; i + 1 < r.Length; i++)
                    for (float t = 0.12f; t < 1f; t += 0.3f) { var p = Vector2.Lerp(r[i], r[i + 1], t); sb.Append(Tree(X(p.x) + (t * 37f % 9f) - 4f, Y(p.y), 4, "#4fae5b")); }
            sb.Append(Label(X(148f), Y(-120f), "BALKA", 13, "#cfe8cf", 1f, "middle"));
            sb.Append(Label(X(-148f), Y(120f), "BALKA", 13, "#cfe8cf", 1f, "middle"));
            // props clusters (8 max): dumps, defences; wrecks
            int n = 0;
            foreach (var d in KurskLayout.Dumps) sb.Append(Prop(X(d.x), Y(d.y), $"{++n} SUPPLY DUMP", "#ffb347"));
            foreach (var d in KurskLayout.Defences) sb.Append(Prop(X(d.x), Y(d.y), $"{++n} HILL 252 DEFENCE LINE", "#ff6b6b"));
            foreach (var d in KurskLayout.WreckSites) sb.Append(Prop(X(d.x), Y(d.y), $"{++n} WRECK SITE", "#ff3b3b", true));
            // land-use panel
            sb.Append("<g transform='translate(1060,30)' fill='#fff'>");
            sb.Append("<text font-size='22' font-weight='bold'>KURSK - LAND USE PLAN</text>");
            sb.Append("<text y='24' font-size='12' fill='#bbb'>top-down, north up; 330 x 330 m play area (dashed)</text>");
            double crops = tally[0] + tally[1] + tally[2] + tally[3] + tally[11] + tally[12];
            double balka = tally[5] + tally[6], rest = playTotal;
            string P(double v) => $"{100.0 * v / rest:F0}%";
            string[] legend = { "Wheat", "Rye", "Sunflowers", "Fallow", "Weed strips / grass", "Balka (ravine + banks)", "Groves (lane blockers)", "Villages &amp; gardens", "Roads / tracks / resource earth", "Base areas", "", "Tall steppe grass", "Meadow / pasture" };
            int[] order = { 0, 11, 12, 1, 2, 3, 4, 5, 6, 7, 8, 9 };
            for (int r = 0; r < 12; r++)
            {
                int k = order[r];
                sb.Append($"<rect y='{50 + r * 24}' width='20' height='16' fill='rgb({col[k].r},{col[k].g},{col[k].b})' stroke='#000'/><text x='30' y='{63 + r * 24}' font-size='14'>{legend[k]}</text><text x='400' y='{63 + r * 24}' font-size='14' text-anchor='end'>{P(tally[k])}</text>");
            }
            sb.Append($"<text y='{356}' font-size='15' font-weight='bold'>CROP FIELDS TOTAL {P(crops)}  (wheat {P(tally[0])}, steppe {P(tally[11])}, meadow {P(tally[12])})</text>");
            sb.Append($"<text y='{378}' font-size='13' fill='#ddd'>balka+groves {P(balka)}  |  villages {P(tally[7])}  |  roads/earth {P(tally[8])}  |  bases {P(tally[9])}</text>");
            sb.Append("<text y='418' font-size='16' font-weight='bold'>HARD BUDGETS</text>");
            string[] bud =
            {
                "Buildings: 5 village houses (2 intact, 2 damaged, 1 chimney)",
                "  + the church alone by the east road + the windmill on its rise",
                "  No hamlet. Small garden plot behind each house.",
                "Trees ~50: balkas 25, village 10, church 3, lone 3,",
                "  four lane clumps of 2-3 = 10",
                "  No orchard, no poplar row, no map-edge woods.",
                "Props: 5 clusters = 2 supply dumps (one per base),",
                "  1 defence line on Hill 252's crest, 2 wreck sites",
                "Wrecks: 3 tanks (2 at the west site, 1 at the east site)",
                "Lane cover: 8 curved earth folds (asymmetric, equal cover); 4 clumps",
                "Hill 252: gentle rise in open wheat; windmill on a small rise",
                "Bases: dressed area shrunk, fields come to ~25 m of each HQ",
                "Deleted: all other buildings, ruins, carts, logs, crates,",
                "  barrels, fences, haystacks, sandbag arcs, hedgehogs",
            };
            for (int k = 0; k < bud.Length; k++) sb.Append($"<text y='{442 + k * 19}' font-size='13' fill='#e8e8e8' xml:space='preserve'>{bud[k]}</text>");
            sb.Append("<text y='726' font-size='16' font-weight='bold'>KEY</text>");
            sb.Append("<rect y='740' width='14' height='14' fill='#fff' stroke='#000' stroke-width='2'/><text x='22' y='752' font-size='13'>house: intact</text>");
            sb.Append("<rect y='760' width='14' height='14' fill='#f0a030' stroke='#000' stroke-width='2'/><text x='22' y='772' font-size='13'>house: damaged</text>");
            sb.Append("<rect y='780' width='14' height='14' fill='#222' stroke='#fff' stroke-width='2'/><text x='22' y='792' font-size='13'>chimney only (burnt)</text>");
            sb.Append("<circle cx='7' cy='810' r='5' fill='#2f8f3a' stroke='#0a2'/><text x='22' y='814' font-size='13'>tree</text>");
            sb.Append("<line x1='0' y1='832' x2='14' y2='832' stroke='#3a2a1a' stroke-width='3'/><text x='22' y='836' font-size='13'>tank track (leads to a wreck)</text>");
            sb.Append("<rect y='846' width='14' height='10' fill='#6b4a2a' stroke='#e8c89a'/><text x='22' y='856' font-size='13'>earth berm (lane shaper; 4 new ones replace groves)</text>");
            sb.Append("<text y='886' font-size='12' fill='#bbb'>Spawns, resource points, objective and lane structure unchanged (see notes).</text>");
            sb.Append("</g></svg>");

            string dir = "Screenshots/ArtPass";
            System.IO.Directory.CreateDirectory(dir);
            System.IO.File.WriteAllText($"{dir}/Kursk_plan.svg", sb.ToString());
            var res = new StringBuilder();
            for (int k = 0; k < tally.Length; k++) if (k != 10) res.AppendLine($"{names[k]}: {100.0 * tally[k] / rest:F1}%");
            res.AppendLine($"CROPS TOTAL {100.0 * crops / rest:F1}%");
            return res.ToString();
        }

        static float RoadZ(MapDef def, float x)
        {
            var v = def.roads[1];
            for (int i = 0; i + 1 < v.Length; i++) if (x >= v[i].x && x <= v[i + 1].x) return Mathf.Lerp(v[i].y, v[i + 1].y, Mathf.InverseLerp(v[i].x, v[i + 1].x, x));
            return 0f;
        }

        static bool NearSupply(MapDef def, float x, float z)
        {
            foreach (var s in def.supplies) if (Vector2.Distance(new Vector2(x, z), new Vector2(s.pos.x, s.pos.z)) < (s.home ? s.radius * 0.8f : 5f)) return true;
            return false;
        }

        static bool InZone(MapDef def, float x, float z, int from, int to)
        {
            for (int k = from; k < to && k < def.noCrop.Length; k++)
                if (Vector2.Distance(new Vector2(x, z), new Vector2(def.noCrop[k].x, def.noCrop[k].y)) < def.noCrop[k].z) return true;
            return false;
        }

        static string Label(float x, float y, string t, int size, string fill, float op, string anchor = "start") =>
            $"<text x='{x:F0}' y='{y:F0}' font-size='{size}' fill='{fill}' fill-opacity='{op}' text-anchor='{anchor}' stroke='#000' stroke-width='3' stroke-opacity='.65' paint-order='stroke' font-weight='bold'>{t}</text>";

        static string Tree(float x, float y, float r, string fill = "#2f8f3a") => $"<circle cx='{x:F0}' cy='{y:F0}' r='{r}' fill='{fill}' stroke='#0a3a10'/>";

        static string Star(float x, float y, string t) =>
            $"<circle cx='{x:F0}' cy='{y:F0}' r='18' fill='#5a6fd0' stroke='#fff' stroke-width='3'/>{Label(x, y + 40f, t, 13, "#fff", 1f, "middle")}";

        static string House(KurskLayout.House h)
        {
            string fill = h.state == KurskLayout.State.Intact ? "#fff" : h.state == KurskLayout.State.Damaged ? "#f0a030" : "#222", stroke = h.state == KurskLayout.State.Burnt ? "#fff" : "#000";
            return $"<rect x='{X(h.x) - 9:F0}' y='{Y(h.z) - 7:F0}' width='18' height='14' fill='{fill}' stroke='{stroke}' stroke-width='2'/>";
        }

        static string Prop(float x, float y, string t, string fill, bool wreck = false)
        {
            string shape = wreck ? $"<path d='M{x - 9:F0},{y - 9:F0} L{x + 9:F0},{y + 9:F0} M{x + 9:F0},{y - 9:F0} L{x - 9:F0},{y + 9:F0}' stroke='{fill}' stroke-width='5'/>"
                                 : $"<path d='M{x:F0},{y - 11:F0} L{x + 11:F0},{y:F0} L{x:F0},{y + 11:F0} L{x - 11:F0},{y:F0} Z' fill='{fill}' stroke='#000' stroke-width='2'/>";
            return shape + Label(x + 14f, y + 4f, t, 11, "#fff", 1f);
        }
    }
}
