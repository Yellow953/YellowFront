using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using YellowFront.Buildings;
using YellowFront.Core;
using YellowFront.Economy;
using YellowFront.Units;

namespace YellowFront.UI
{
    /// <summary>
    /// Command-bar radar: a top-down photo of the battlefield with fog, supply piles, units and the camera's view.
    /// Left-click (or drag) moves the camera there; right-click orders the selection there.
    /// </summary>
    [RequireComponent(typeof(UnityEngine.UI.RawImage))]
    public class Minimap : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        const int Res = 192;
        const float Half = 170f;   // metres from the centre shown on the map (the border woods are cut off)

        SelectionManager selection;
        Color32[] terrain, pixels;
        Texture2D tex;
        RenderTexture photo;
        int team, frame;
        float next;

        public void Init(SelectionManager manager) => selection = manager;

        static readonly System.Collections.Generic.List<(Vector3 at, float born)> pings = new();
        /// <summary>A brief expanding ring on the radar, e.g. where a unit is under attack.</summary>
        public static void Ping(Vector3 world) { pings.Add((world, Time.unscaledTime)); if (pings.Count > 6) pings.RemoveAt(0); }

        void Start()
        {
            team = GameContext.Instance.PlayerTeam;
            tex = new Texture2D(Res, Res, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            pixels = new Color32[Res * Res];
            GetComponent<UnityEngine.UI.RawImage>().texture = tex;
        }

        void OnDestroy()
        {
            if (tex != null) Destroy(tex);
            if (photo != null) photo.Release();
        }

        /// <summary>One orthographic shot from straight above, taken once the scene has settled.</summary>
        void Photograph()
        {
            photo = new RenderTexture(Res, Res, 24);
            var go = new GameObject("MinimapCamera");
            var cam = go.AddComponent<Camera>();
            cam.enabled = false;
            cam.orthographic = true;
            cam.orthographicSize = Half;
            cam.farClipPlane = 600f;
            cam.transform.SetPositionAndRotation(new Vector3(0f, 300f, 0f), Quaternion.Euler(90f, 0f, 0f));
            cam.GetUniversalAdditionalCameraData().renderShadows = false;

            var fogPlane = GameObject.Find("FogPlane");
            bool haze = RenderSettings.fog;
            RenderSettings.fog = false;
            if (fogPlane != null) fogPlane.SetActive(false);
            var request = new UniversalRenderPipeline.SingleCameraRequest { destination = photo };
            if (RenderPipeline.SupportsRenderRequest(cam, request)) RenderPipeline.SubmitRenderRequest(cam, request);
            RenderSettings.fog = haze;
            if (fogPlane != null) fogPlane.SetActive(true);

            var previous = RenderTexture.active;
            RenderTexture.active = photo;
            var read = new Texture2D(Res, Res, TextureFormat.RGBA32, false);
            read.ReadPixels(new Rect(0, 0, Res, Res), 0, 0);
            terrain = read.GetPixels32();
            RenderTexture.active = previous;
            Destroy(read);
            Destroy(go);
        }

        void Update()
        {
            if (++frame < 3 || Time.unscaledTime < next) return;
            next = Time.unscaledTime + (pings.Count > 0 ? 0.06f : 0.2f);
            if (terrain == null) Photograph();
            Redraw();
        }

        void Redraw()
        {
            var fog = FogOfWar.Instance;
            bool fogged = fog != null && fog.FogEnabled;
            for (int y = 0; y < Res; y++)
                for (int x = 0; x < Res; x++)
                {
                    var c = terrain[y * Res + x];
                    float k = 1.25f;
                    if (fogged)
                    {
                        var p = World(x, y);
                        k = fog.IsVisible(p) ? 1.25f : fog.IsExplored(p) ? 0.75f : 0.35f;
                    }
                    pixels[y * Res + x] = new Color32((byte)Mathf.Min(255f, c.r * k), (byte)Mathf.Min(255f, c.g * k), (byte)Mathf.Min(255f, c.b * k), 255);
                }

            foreach (var pile in SupplyPile.All)
                Dot(pile.transform.position, 2, new Color32(168, 160, 138, 255));
            foreach (var t in Targetable.All)
            {
                if (t.Team != team && t.Hidden) continue;
                var colour = t.Team == team ? new Color32(242, 183, 5, 255) : t.Team < 0 ? new Color32(150, 150, 142, 255) : new Color32(229, 72, 77, 255);
                Dot(t.transform.position, t.IsBuilding ? 4 : 2, colour);
            }
            for (int i = pings.Count - 1; i >= 0; i--)
            {
                float age = Time.unscaledTime - pings[i].born;
                if (age > 1.6f) { pings.RemoveAt(i); continue; }
                float k = age / 1.6f;
                byte a = (byte)(255 * (1f - k));
                Circle(pings[i].at, Mathf.Lerp(6f, 38f, k), new Color32(229, 72, 77, a));
                Circle(pings[i].at, Mathf.Lerp(5f, 36f, k), new Color32(229, 72, 77, a));
            }
            ViewOutline();
            tex.SetPixels32(pixels);
            tex.Apply(false);
        }

        static Vector3 World(int x, int y) => new((x + 0.5f) / Res * Half * 2f - Half, 0f, (y + 0.5f) / Res * Half * 2f - Half);
        static Vector2 Pixel(Vector3 w) => new((w.x + Half) / (Half * 2f) * Res, (w.z + Half) / (Half * 2f) * Res);

        void Plot(int x, int y, Color32 c)
        {
            if (x >= 0 && y >= 0 && x < Res && y < Res) pixels[y * Res + x] = c;
        }

        void Dot(Vector3 world, int radius, Color32 c)
        {
            var p = Pixel(world);
            for (int y = -radius; y <= radius; y++)
                for (int x = -radius; x <= radius; x++)
                    Plot((int)p.x + x, (int)p.y + y, c);
        }

        void Circle(Vector3 world, float radius, Color32 c)
        {
            var p = Pixel(world);
            float r = radius / (Half * 2f) * Res;
            for (int i = 0; i < 40; i++)
            {
                float a = i * Mathf.PI * 2f / 40f;
                Plot((int)(p.x + Mathf.Cos(a) * r), (int)(p.y + Mathf.Sin(a) * r), c);
            }
        }

        /// <summary>The trapezoid of ground the main camera can see.</summary>
        void ViewOutline()
        {
            var cam = Camera.main;
            if (cam == null) return;
            var ground = new Plane(Vector3.up, Vector3.zero);
            var corners = new Vector2[4];
            var viewport = new[] { new Vector2(0, 0.12f), new Vector2(1, 0.12f), new Vector2(1, 1), new Vector2(0, 1) };
            for (int i = 0; i < 4; i++)
            {
                var ray = cam.ViewportPointToRay(viewport[i]);
                if (!ground.Raycast(ray, out float d)) d = 300f;
                corners[i] = Pixel(ray.GetPoint(d));
            }
            for (int i = 0; i < 4; i++)
            {
                Vector2 a = corners[i], b = corners[(i + 1) % 4];
                int steps = Mathf.CeilToInt(Vector2.Distance(a, b));
                for (int s = 0; s <= steps; s++)
                {
                    var q = Vector2.Lerp(a, b, steps == 0 ? 0f : s / (float)steps);
                    Plot((int)q.x, (int)q.y, new Color32(236, 230, 214, 255));
                }
            }
        }

        public void OnPointerDown(PointerEventData e) => Act(e);
        public void OnDrag(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left) Act(e);
        }

        void Act(PointerEventData e)
        {
            var rt = (RectTransform)transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position, e.pressEventCamera, out var local)) return;
            var uv = new Vector2((local.x - rt.rect.xMin) / rt.rect.width, (local.y - rt.rect.yMin) / rt.rect.height);
            var world = new Vector3(Mathf.Clamp01(uv.x) * Half * 2f - Half, 0f, Mathf.Clamp01(uv.y) * Half * 2f - Half);
            if (e.button == PointerEventData.InputButton.Right)
            {
                if (selection != null) selection.OrderTo(world);
                return;
            }
            var rig = FindAnyObjectByType<RTSCamera>();
            if (rig != null) rig.transform.position = new Vector3(world.x, rig.transform.position.y, world.z);
        }
    }
}
