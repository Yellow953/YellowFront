using UnityEngine;
using YellowFront.Buildings;

namespace YellowFront.Units
{
    /// <summary>Shared look for world-space feedback: amber for ours, red for enemies, thin lines that keep their on-screen width at any zoom.</summary>
    public static class WorldGfx
    {
        public static readonly Color Amber = new(242 / 255f, 183 / 255f, 5 / 255f, 1f);
        public static readonly Color Red = new(229 / 255f, 72 / 255f, 77 / 255f, 1f);
        public static readonly Color Green = new(110 / 255f, 189 / 255f, 128 / 255f, 1f);
        public static readonly Color OffWhite = new(236 / 255f, 230 / 255f, 214 / 255f, 1f);

        static Material lineMat;
        public static Material LineMaterial
        {
            get
            {
                if (lineMat == null)
                {
                    var sh = Shader.Find("Sprites/Default");
                    lineMat = new Material(sh) { name = "WorldLine", hideFlags = HideFlags.HideAndDontSave };
                }
                return lineMat;
            }
        }

        /// <summary>World units per screen pixel at a point, for a perspective camera.</summary>
        public static float PixelSize(Camera cam, Vector3 p)
        {
            if (cam == null) return 0.02f;
            float dist = Mathf.Abs(Vector3.Dot(p - cam.transform.position, cam.transform.forward));
            return 2f * dist * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Max(1, cam.pixelHeight);
        }

        /// <summary>A flat line renderer lying on the ground (local XY maps to world XZ).</summary>
        public static LineRenderer FlatLine(Transform parent, string name, bool loop)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = LineMaterial;
            lr.useWorldSpace = false; lr.loop = loop; lr.alignment = LineAlignment.TransformZ;
            lr.numCornerVertices = 2; lr.numCapVertices = 2;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; lr.receiveShadows = false;
            return lr;
        }

        public static Vector3[] Ellipse(float rx, float rz, int n = 56)
        {
            var p = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                p[i] = new Vector3(Mathf.Cos(a) * rx, Mathf.Sin(a) * rz, 0f);   // x, y -> world x, z
            }
            return p;
        }

        /// <summary>A rectangle with 45-degree cut corners.</summary>
        public static Vector3[] ChamferRect(float hx, float hz, float cut)
        {
            cut = Mathf.Min(cut, Mathf.Min(hx, hz) * 0.9f);
            return new[]
            {
                new Vector3(-hx + cut, -hz, 0), new Vector3(hx - cut, -hz, 0), new Vector3(hx, -hz + cut, 0), new Vector3(hx, hz - cut, 0),
                new Vector3(hx - cut, hz, 0), new Vector3(-hx + cut, hz, 0), new Vector3(-hx, hz - cut, 0), new Vector3(-hx, -hz + cut, 0),
            };
        }
    }

    /// <summary>
    /// Thin amber ring under a selected unit or building (red when it is an enemy), a fainter one when hovered. Sized to the
    /// footprint, 3 px wide whatever the zoom, with a soft glow line underneath.
    /// </summary>
    public class SelectionRing : MonoBehaviour
    {
        Selectable sel;
        LineRenderer line, glow;
        Camera cam;

        void Awake()
        {
            sel = GetComponent<Selectable>();
            var holder = new GameObject("RingHolder").transform;
            holder.SetParent(transform, false);
            holder.localPosition = new Vector3(0f, 0.14f, 0f);
            glow = WorldGfx.FlatLine(holder, "Glow", true);
            line = WorldGfx.FlatLine(holder, "Line", true);
            Vector3[] pts;
            if (TryGetComponent<Unit>(out var u))
            {
                float r = Mathf.Clamp(u.Radius * 1.25f + 0.2f, 0.4f, 1.9f);
                pts = WorldGfx.Ellipse(r, r);
            }
            else
            {
                var b = new Bounds(transform.position, Vector3.zero);
                bool any = false;
                foreach (var c in GetComponentsInChildren<Collider>())
                {
                    if (c.isTrigger) continue;
                    if (!any) { b = c.bounds; any = true; } else b.Encapsulate(c.bounds);
                }
                var half = any ? new Vector2(b.extents.x, b.extents.z) : new Vector2(3f, 3f);
                half += Vector2.one * 0.5f;
                pts = WorldGfx.ChamferRect(half.x, half.y, 0.9f);
            }
            line.positionCount = glow.positionCount = pts.Length;
            line.SetPositions(pts); glow.SetPositions(pts);
            line.enabled = glow.enabled = false;
        }

        public void Refresh()
        {
            bool show = sel.IsSelected || sel.IsHovered;
            line.enabled = glow.enabled = show;
            if (!show) return;
            bool enemy = sel.TeamId != Core.GameContext.Instance.PlayerTeam;
            var c = enemy ? WorldGfx.Red : WorldGfx.Amber;
            float a = sel.IsSelected ? 1f : 0.6f;
            line.startColor = line.endColor = new Color(c.r, c.g, c.b, a);
            glow.startColor = glow.endColor = new Color(c.r, c.g, c.b, a * 0.22f);
        }

        void LateUpdate()
        {
            if (!line.enabled) return;
            if (cam == null) cam = Camera.main;
            float px = WorldGfx.PixelSize(cam, transform.position);
            line.widthMultiplier = px * 3f;
            glow.widthMultiplier = px * 9f;
        }
    }

    /// <summary>While a production building of ours is selected: a line from its door to a flag where new units will gather.</summary>
    public class RallyFlag : MonoBehaviour
    {
        public Transform Door;
        Building building;
        Selectable sel;
        GameObject marker;
        LineRenderer path, pole, cloth, ring;
        Camera cam;

        void Start()
        {
            building = GetComponent<Building>();
            sel = GetComponent<Selectable>();
            marker = new GameObject("RallyMarker");
            path = Line("Path", 2);
            pole = Line("Pole", 2);
            cloth = Line("Flag", 2);
            ring = WorldGfx.FlatLine(marker.transform, "Ring", true);
            ring.positionCount = 32; ring.SetPositions(WorldGfx.Ellipse(1.1f, 1.1f, 32));
            marker.SetActive(false);
        }

        LineRenderer Line(string name, int points)
        {
            var go = new GameObject(name);
            go.transform.SetParent(marker.transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = WorldGfx.LineMaterial;
            lr.useWorldSpace = true; lr.positionCount = points;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; lr.receiveShadows = false;
            return lr;
        }

        void LateUpdate()
        {
            if (marker == null) return;
            bool show = sel.IsSelected && building.IsConstructed && building.Team == Core.GameContext.Instance.PlayerTeam;
            if (marker.activeSelf != show) marker.SetActive(show);
            if (!show) return;
            if (cam == null) cam = Camera.main;
            var at = building.RallyPoint;
            at.y = Building.GroundHeight(at) + 0.2f;
            var from = Door.position;
            from.y = Building.GroundHeight(from) + 0.4f;
            float px = WorldGfx.PixelSize(cam, at);
            var c = WorldGfx.Amber;

            path.SetPosition(0, from); path.SetPosition(1, at);
            path.widthMultiplier = px * 3.5f;
            path.startColor = path.endColor = new Color(1f, 1f, 1f, 0.85f);
            pole.SetPosition(0, at); pole.SetPosition(1, at + Vector3.up * 4f);
            pole.widthMultiplier = Mathf.Max(0.18f, px * 4f);
            pole.startColor = pole.endColor = WorldGfx.OffWhite;
            var side = cam != null ? cam.transform.right : Vector3.right;
            cloth.SetPosition(0, at + Vector3.up * 3.4f); cloth.SetPosition(1, at + Vector3.up * 3.4f + side * 2f);
            cloth.widthCurve = AnimationCurve.Linear(0f, 1.2f, 1f, 0.15f);
            cloth.startColor = cloth.endColor = c;
            ring.transform.parent.position = Vector3.zero;
            ring.transform.position = at;
            ring.widthMultiplier = px * 2.5f;
            ring.startColor = ring.endColor = c;
        }

        void OnDestroy() { if (marker != null) Destroy(marker); }
    }

    /// <summary>A small green cross rising off a unit that is being healed or repaired.</summary>
    public class RepairPulse : MonoBehaviour
    {
        LineRenderer a, b;
        Unit unit;
        float born;
        Camera cam;
        static readonly System.Collections.Generic.Dictionary<Unit, float> recent = new();

        public static void Spawn(Unit u)
        {
            if (recent.TryGetValue(u, out var last) && Time.time - last < 1.1f) return;
            if (u.TryGetComponent<Targetable>(out var t) && t.Hidden) return;
            recent[u] = Time.time;
            var p = new GameObject("RepairPulse").AddComponent<RepairPulse>();
            p.unit = u;
            p.born = Time.time;
            p.a = p.Line(); p.b = p.Line();
        }

        LineRenderer Line()
        {
            var go = new GameObject("Bar");
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = WorldGfx.LineMaterial;
            lr.useWorldSpace = true; lr.positionCount = 2;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return lr;
        }

        void LateUpdate()
        {
            float t = (Time.time - born) / 1f;
            if (t >= 1f || unit == null) { Destroy(gameObject); return; }
            if (cam == null) cam = Camera.main;
            var at = unit.transform.position + Vector3.up * (2.6f + t * 1.4f);
            var right = cam.transform.right * 0.45f;
            var up = cam.transform.up * 0.45f;
            var c = new Color(WorldGfx.Green.r, WorldGfx.Green.g, WorldGfx.Green.b, 1f - t * t);
            a.SetPosition(0, at - right); a.SetPosition(1, at + right);
            b.SetPosition(0, at - up); b.SetPosition(1, at + up);
            a.widthMultiplier = b.widthMultiplier = 0.26f;
            a.startColor = a.endColor = b.startColor = b.endColor = c;
        }
    }

    /// <summary>The circle a guard order will cover, laid over the ground under the cursor.</summary>
    public class GuardPreview : MonoBehaviour
    {
        const int Points = 96;
        LineRenderer edge, centre;

        public static GuardPreview Create() => new GameObject("GuardPreview").AddComponent<GuardPreview>();

        void Awake()
        {
            edge = Line("Edge");
            centre = Line("Centre");
        }

        LineRenderer Line(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = WorldGfx.LineMaterial;
            lr.useWorldSpace = true;
            lr.loop = true;
            lr.positionCount = Points;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            return lr;
        }

        /// <param name="radius">Zero hides it.</param>
        public void Show(Vector3 at, float radius)
        {
            edge.enabled = centre.enabled = radius > 0f;
            if (radius <= 0f) return;
            float px = WorldGfx.PixelSize(Camera.main, at);
            Draw(edge, at, radius, px * 3f, new Color(WorldGfx.Amber.r, WorldGfx.Amber.g, WorldGfx.Amber.b, 0.9f));
            Draw(centre, at, 1.5f, px * 2f, WorldGfx.OffWhite);
        }

        static void Draw(LineRenderer line, Vector3 at, float radius, float width, Color colour)
        {
            line.widthMultiplier = width;
            line.startColor = line.endColor = colour;
            for (int i = 0; i < Points; i++)
            {
                float a = i * Mathf.PI * 2f / Points;
                var p = at + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius;
                p.y = Building.GroundHeight(p) + 0.4f;
                line.SetPosition(i, p);
            }
        }
    }

    /// <summary>A short pulse where an order was given: green for move, amber for attack-move, red for attack.</summary>
    public class OrderMarker : MonoBehaviour
    {
        public enum Kind { Move, AttackMove, Attack }
        LineRenderer ring, dot;
        float born, life = 0.7f;
        Camera cam;
        Color colour;

        public static void Spawn(Vector3 at, Kind kind)
        {
            var go = new GameObject("OrderMarker");
            go.transform.position = new Vector3(at.x, at.y + 0.2f, at.z);
            var m = go.AddComponent<OrderMarker>();
            m.colour = kind == Kind.Move ? WorldGfx.Green : kind == Kind.AttackMove ? WorldGfx.Amber : WorldGfx.Red;
            m.ring = WorldGfx.FlatLine(go.transform, "Ring", true);
            m.dot = WorldGfx.FlatLine(go.transform, "Dot", true);
            m.ring.positionCount = 40; m.ring.SetPositions(WorldGfx.Ellipse(1f, 1f, 40));
            m.dot.positionCount = 16; m.dot.SetPositions(WorldGfx.Ellipse(0.12f, 0.12f, 16));
            m.born = Time.time;
        }

        void LateUpdate()
        {
            float t = (Time.time - born) / life;
            if (t >= 1f) { Destroy(gameObject); return; }
            if (cam == null) cam = Camera.main;
            float px = WorldGfx.PixelSize(cam, transform.position);
            float grow = 1f - Mathf.Pow(1f - t, 2f);
            ring.transform.localScale = Vector3.one * Mathf.Lerp(0.35f, 1.15f, grow);
            float fade = 1f - t * t;
            ring.startColor = ring.endColor = new Color(colour.r, colour.g, colour.b, fade);
            dot.startColor = dot.endColor = new Color(colour.r, colour.g, colour.b, fade);
            ring.widthMultiplier = px * 3f / Mathf.Max(0.2f, ring.transform.localScale.x);
            dot.widthMultiplier = px * 4f;
        }
    }
}
