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
