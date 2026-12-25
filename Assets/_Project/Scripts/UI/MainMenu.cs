using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using YellowFront.AI;
using YellowFront.Core;
using static YellowFront.UI.UIKit;

namespace YellowFront.UI
{
    /// <summary>
    /// Title screen over a wartime backdrop, and the skirmish screen where a match is set up.
    /// Visuals come from <see cref="Theme"/>; what each option does lives in MatchSettings and Difficulty.
    /// </summary>
    public class MainMenu : MonoBehaviour
    {
        // scene names are Skirmish_<id>; the builder generates one per entry
        static readonly (string id, string title, string date, string tagline, string terrain)[] Maps =
        {
            ("Kursk", "KURSK", "July 1943", "The great tank battle on the steppe: woods, wheat and a shelled village around Hill 252.", "Open steppe"),
            ("Moscow", "MOSCOW", "December 1941", "Snowbound streets at the gates of the capital. Tight lanes between the tenements.", "Snowbound city"),
            ("Berlin", "BERLIN", "April 1945", "A shattered city under a smoke-filled sky, fought block by block to the Brandenburg Gate.", "Ruined city"),
        };

        const float Left = 128f;        // shared left edge of the title block and the menu list

        GameObject title, skirmish, controls, graphics;
        TMP_Text summary;
        GameObject current;
        MenuControl firstTitle, firstSkirmish, firstControls, firstGraphics;
        readonly List<Action> refresh = new();

        void Start()
        {
            Time.timeScale = 1f;
            EnsureCamera();
            EnsureEventSystem();
            var canvas = NewCanvas(transform, "MenuCanvas");
            Canvas.ForceUpdateCanvases();
            // hairlines must stay at least one device pixel wide or they vanish at fractional UI scales
            hair = Mathf.Max(1f, 1f / Mathf.Max(0.25f, canvas.scaleFactor));
            var root = (RectTransform)canvas.transform;
            Backdrop(root);
            Fill(NewRect("Ambient", root)).gameObject.AddComponent<Ambient>();
            title = BuildTitle(root);
            skirmish = BuildSkirmish(root);
            controls = BuildControls(root);
            graphics = BuildGraphics(root);
            Show(title);
        }

        // The menu is an overlay canvas, but Unity still warns "No cameras rendering" and "no audio listeners"
        // if the scene lacks them (e.g. a stale or hand-edited menu scene), so guarantee one of each.
        static void EnsureCamera()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Menu Camera") { tag = "MainCamera" };
                cam = go.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.09f, 0.1f, 0.08f);
            }
            cam.enabled = true;
            if (FindFirstObjectByType<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
        }

        void Update()
        {
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            bool back = (kb != null && kb.escapeKey.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame);
            if (back && current != title) Show(title);
            // Enter starts the battle from any setting row (rows don't use Enter themselves)
            bool enter = (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame));
            if (enter && current == skirmish && EventSystem.current != null)
            {
                var focused = EventSystem.current.currentSelectedGameObject;
                var mc = focused != null ? focused.GetComponent<MenuControl>() : null;
                if (mc == null || !mc.submitActivates) StartBattle();
            }
        }

        void Show(GameObject screen)
        {
            current = screen;
            foreach (var s in new[] { title, skirmish, controls, graphics })
            {
                if (s == screen) { s.SetActive(true); var g = s.GetComponent<CanvasGroup>(); if (g != null) { g.alpha = 1f; g.blocksRaycasts = true; } }
                else if (s.activeSelf) StartCoroutine(FadeOut(s));
            }
            Refresh();
            var first = screen == title ? firstTitle : screen == skirmish ? firstSkirmish : screen == graphics ? firstGraphics : firstControls;
            if (first != null && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(first.gameObject);
        }

        /// <summary>The screen being left fades out over 200 ms while the next one fades and slides in above or below it.</summary>
        System.Collections.IEnumerator FadeOut(GameObject s)
        {
            var g = s.GetComponent<CanvasGroup>();
            if (g == null) g = s.AddComponent<CanvasGroup>();
            g.blocksRaycasts = false;
            float t = 0f, d = Theme.ReduceMotion ? 0.001f : 0.2f;
            while (t < d && current != s) { t += Time.unscaledDeltaTime; g.alpha = 1f - t / d; yield return null; }
            if (current != s) s.SetActive(false);
            g.alpha = 1f; g.blocksRaycasts = true;
        }

        void Refresh() { foreach (var r in refresh) r(); }

        // ---------- shared pieces ----------

        /// <summary>The backdrop behind every menu screen, cropped to fill any window shape, with a very slow zoom and pan.</summary>
        static void Backdrop(RectTransform root)
        {
            var tex = Resources.Load<Texture2D>("Menu/Title");
            if (tex == null) return;
            var wrap = Fill(NewRect("Backdrop", root));
            wrap.gameObject.AddComponent<SlowDrift>();
            var photo = Fill(NewRect("Photo", wrap));
            var image = photo.gameObject.AddComponent<RawImage>();
            image.texture = tex;
            image.raycastTarget = false;
            var fit = photo.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = (float)tex.width / tex.height;
        }

        static float hair = 1f;

        static Image[] Edges(RectTransform parent, float w, Color c, bool inset = true)
        {
            w = Mathf.Max(w, hair);
            var e = new Image[4];
            for (int i = 0; i < 4; i++)
            {
                var r = NewRect("Edge" + i, parent);
                switch (i)
                {
                    case 0: r.anchorMin = new Vector2(0, 1); r.anchorMax = new Vector2(1, 1); r.pivot = new Vector2(0.5f, 1); r.sizeDelta = new Vector2(0, w); break;
                    case 1: r.anchorMin = new Vector2(0, 0); r.anchorMax = new Vector2(1, 0); r.pivot = new Vector2(0.5f, 0); r.sizeDelta = new Vector2(0, w); break;
                    case 2: r.anchorMin = new Vector2(0, 0); r.anchorMax = new Vector2(0, 1); r.pivot = new Vector2(0, 0.5f); r.sizeDelta = new Vector2(w, 0); break;
                    default: r.anchorMin = new Vector2(1, 0); r.anchorMax = new Vector2(1, 1); r.pivot = new Vector2(1, 0.5f); r.sizeDelta = new Vector2(w, 0); break;
                }
                e[i] = r.gameObject.AddComponent<Image>();
                e[i].color = c; e[i].raycastTarget = false;
            }
            return e;
        }

        static void Paint(Image[] edges, Color c) { foreach (var e in edges) e.color = c; }
        static Color Alpha(Color c, float a) => new(c.r, c.g, c.b, a);

        /// <summary>Clips everything under rt to a rounded rectangle.</summary>
        static Material clipMaterial;
        static void Clip(RectTransform rt, float radius)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = RoundedR(radius); img.type = Image.Type.Sliced; img.color = Color.white; img.raycastTarget = false;
            // alpha-clip so the transparent corners really cut the stencil
            if (clipMaterial == null)
            {
                clipMaterial = new Material(Shader.Find("UI/Default"));
                clipMaterial.SetFloat("_UseUIAlphaClip", 1f);
                clipMaterial.EnableKeyword("UNITY_UI_ALPHACLIP");
            }
            img.material = clipMaterial;
            var mask = rt.gameObject.AddComponent<Mask>(); mask.showMaskGraphic = false;
        }

        static Image Solid(RectTransform rt, Color c, bool raycast = false)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.color = c; img.raycastTarget = raycast;
            return img;
        }

        /// <summary>A translucent panel with a 1px amber hairline.</summary>
        static RectTransform Panel(RectTransform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, bool inset = false)
        {
            var rt = Box(parent, name, anchor, pos, size);
            var img = AddPanel(rt, inset ? Theme.PanelInset : Theme.Panel);
            img.raycastTarget = false;
            Edges(rt, 1f, inset ? Alpha(Theme.Amber, 0.08f) : Theme.PanelBorder);
            return rt;
        }

        static TMP_Text T(Transform parent, string text, Face face, float size, Color colour, Vector2 anchor, Vector2 pos, Vector2 box,
                          float spacing = 0f, TextAlignmentOptions align = TextAlignmentOptions.Left)
        {
            var label = Text(parent, text, size, colour, anchor, pos, box);
            label.Style(face, size, colour, spacing);
            label.alignment = align;
            return label;
        }

        // ---------- title ----------

        GameObject BuildTitle(RectTransform root)
        {
            var screen = Fill(NewRect("Title", root));

            // calm dark area behind all the text: black 85% at the left edge, clear by 45% of the width
            var fade = Fill(NewRect("Fade", screen));
            fade.anchorMax = new Vector2(0.45f, 1f);
            var shade = fade.gameObject.AddComponent<RawImage>();
            shade.texture = Gradient();
            shade.color = new Color(0f, 0f, 0f, 0.85f);
            shade.raycastTarget = false;

            // title block: wordmark, rule exactly as wide as the wordmark, subtitle
            var block = Fill(NewRect("Block", screen));
            block.gameObject.AddComponent<Reveal>().delay = 0f;

            const float titleSize = 144f;
            var name = T(block, $"<color={Theme.Hex_Amber}>YELLOW</color><color={Theme.Hex_Primary}>FRONT</color>", Face.DisplayBold, titleSize,
                         Color.white, new Vector2(0, 1), new Vector2(Left, -112), new Vector2(1500, 208), 2f);
            name.richText = true;
            name.ForceMeshUpdate();
            var size = name.GetRenderedValues(true);
            float ruleW = size.x - 2f * titleSize * 0.01f;      // drop the letter-spacing the last glyph carries
            float ruleY = -112f - 200f;
            Solid(Box(block, "Rule", new Vector2(0, 1), new Vector2(Left + 4f, ruleY), new Vector2(ruleW - 4f, 2)), Theme.Amber);

            var sub = T(block, "THE EASTERN FRONT · 1941–1945", Face.BodyBold, 30, Theme.TextSecondary, new Vector2(0, 1),
                        new Vector2(Left + 4f, ruleY - 24f), new Vector2(ruleW, 48), 12f);

            // menu list: a deliberate 80px below the subtitle, same left edge
            float menuTop = ruleY - 24f - 48f - 80f;
            var menu = Fill(NewRect("Menu", screen));
            var reveal = menu.gameObject.AddComponent<Reveal>(); reveal.delay = 0.16f;
            firstTitle = Entry(menu, menuTop, "SKIRMISH", Blurb[0], menuTop - 312f, () => Show(skirmish));
            Entry(menu, menuTop - 80f, "CONTROLS", Blurb[1], menuTop - 312f, () => Show(controls));
            Entry(menu, menuTop - 160f, "SETTINGS", "Sound volume and graphics quality", menuTop - 312f, () => Show(graphics));
            Entry(menu, menuTop - 240f, "QUIT", Blurb[2], menuTop - 312f, Quit);

            // a soft shade along the bottom edge keeps the muted version text readable; no box
            var floor = NewRect("Floor", screen);
            floor.anchorMin = new Vector2(0, 0); floor.anchorMax = new Vector2(1, 0); floor.pivot = new Vector2(0.5f, 0); floor.sizeDelta = new Vector2(0, 120);
            var floorImage = floor.gameObject.AddComponent<RawImage>(); floorImage.texture = VGradient(); floorImage.color = new Color(0, 0, 0, 0.55f); floorImage.raycastTarget = false;
            T(screen, "v" + Application.version + " prototype", Face.Body, 20, Theme.TextMuted, new Vector2(1, 0), new Vector2(-40, 28), new Vector2(400, 28),
              2f, TextAlignmentOptions.Right);
            return screen.gameObject;
        }

        /// <summary>A menu line: dim until hovered or focused, then full strength with an amber bar and a short slide right.</summary>
        MenuControl Entry(RectTransform parent, float y, string text, string blurb, float blurbY, Action click)
        {
            var hint = T(parent, blurb, Face.Body, 22, Theme.TextSecondary, new Vector2(0, 1), new Vector2(Left + 4f, blurbY), new Vector2(620, 32), 1f);
            hint.color = Alpha(Theme.TextSecondary, 0f);
            var rt = Box(parent, text, new Vector2(0, 1), new Vector2(Left, y), new Vector2(520, 72));
            Solid(rt, new Color(0, 0, 0, 0), true);
            var label = T(rt, text, Face.CondBold, 58, Theme.TextPrimary, new Vector2(0, 0.5f), Vector2.zero, new Vector2(520, 72), 8f, TextAlignmentOptions.MidlineLeft);
            var bar = Box(rt, "Bar", new Vector2(0, 0.5f), new Vector2(-20f, 0), new Vector2(4, 44));
            var barImage = Solid(bar, Theme.Amber);
            var control = rt.gameObject.AddComponent<MenuControl>();
            control.selectOnHover = true;
            control.onClick = click;
            control.visual = c =>
            {
                float h = Mathf.Max(c.Hover, c.Focus);
                label.color = Alpha(Theme.TextPrimary, Mathf.Lerp(0.7f, 1f, h) * (1f - 0.12f * c.Press));
                label.rectTransform.anchoredPosition = new Vector2(8f * h, 0f);
                barImage.color = Alpha(Theme.Amber, h);
                bar.localScale = new Vector3(1f, Mathf.Lerp(0.4f, 1f, h), 1f);
                hint.color = Alpha(Theme.TextSecondary, h);
            };
            return control;
        }

        // ---------- skirmish setup ----------
        // Full-bleed: blurred map backdrop, hero on the left, settings column on the right, action bar at the bottom.
        // Layout is done with space and type; the only frames left are the tiny key-caps.

        const float Margin = 96f, ColW = 736f;
        static bool heroPreview = true;      // large preview image in the hero (the backdrop carries the map otherwise)

        Texture2D[] mapTex, mapGray;
        Texture[] mapBlur;
        Crossfade bg, preview;
        TMP_Text heroLabel, heroName, heroDate, heroDesc, heroTerrain;
        RectTransform thumbRow, previewBox;
        int lastMap = -1;

        static readonly string[] Blurb = { "Battle the AI on a historic front", "Review keyboard and mouse commands", "Exit to the desktop" };

        GameObject BuildSkirmish(RectTransform root)
        {
            var screen = Fill(NewRect("Skirmish", root));
            BuildMapTextures();

            // --- background layers ---
            Solid(screen, new Color(0.03f, 0.028f, 0.025f, 1f), true);
            var bgLayer = Fill(NewRect("Backdrop", screen));
            bgLayer.gameObject.AddComponent<Reveal>().slide = 0f;
            bg = CrossfadeFill(bgLayer, new Color(0.46f, 0.46f, 0.46f, 1f), 1.12f);
            var side = Fill(NewRect("SideShade", screen));
            side.anchorMax = new Vector2(0.8f, 1f);
            var sideImage = side.gameObject.AddComponent<RawImage>();
            sideImage.texture = Gradient(); sideImage.color = new Color(0.02f, 0.018f, 0.015f, 0.8f); sideImage.raycastTarget = false;
            var vignette = Fill(NewRect("Vignette", screen)).gameObject.AddComponent<RawImage>();
            vignette.texture = VignetteTexture(); vignette.color = new Color(0, 0, 0, 0.7f); vignette.raycastTarget = false;
            var grain = Fill(NewRect("Grain", screen)).gameObject.AddComponent<RawImage>();
            grain.texture = GrainTexture(); grain.color = new Color(1, 1, 1, 0.025f); grain.raycastTarget = false;
            grain.uvRect = new Rect(0, 0, 30f, 17f); grain.gameObject.AddComponent<Grain>();

            // --- hero (left) ---
            var hero = Fill(NewRect("Hero", screen));
            var heroReveal = hero.gameObject.AddComponent<Reveal>(); heroReveal.delay = 0.12f; heroReveal.dir = new Vector2(0, -1); heroReveal.slide = 28f;
            heroLabel = T(hero, "SKIRMISH", Face.CondBold, 20, Theme.Amber, new Vector2(0, 1), new Vector2(Margin, -64), new Vector2(400, 30), 12f);
            heroName = T(hero, "", Face.DisplayBold, 112, Theme.TextPrimary, new Vector2(0, 1), new Vector2(Margin - 4f, -100), new Vector2(1000, 150), 2f);
            heroDate = T(hero, "", Face.CondBold, 24, Theme.TextSecondary, new Vector2(0, 1), new Vector2(Margin, -254), new Vector2(700, 34), 10f);
            heroDesc = T(hero, "", Face.Body, 26, Alpha(Theme.TextPrimary, 0.85f), new Vector2(0, 1), new Vector2(Margin, -304), new Vector2(720, 76));
            heroDesc.textWrappingMode = TextWrappingModes.Normal; heroDesc.lineSpacing = 4f; heroDesc.alignment = TextAlignmentOptions.TopLeft;
            heroTerrain = T(hero, "", Face.Body, 22, Theme.TextPrimary, new Vector2(0, 1), new Vector2(Margin, -418), new Vector2(200, 30));
            foreach (var t in new[] { heroName, heroDate, heroDesc, heroTerrain }) t.gameObject.AddComponent<ValueAnim>();
            T(hero, "TERRAIN", Face.CondBold, 14, Theme.TextSecondary, new Vector2(0, 1), new Vector2(Margin, -394), new Vector2(200, 22), 8f);
            T(hero, "PLAYERS", Face.CondBold, 14, Theme.TextSecondary, new Vector2(0, 1), new Vector2(Margin + 240, -394), new Vector2(200, 22), 8f);
            T(hero, "1 v 1 against the AI", Face.Body, 22, Theme.TextPrimary, new Vector2(0, 1), new Vector2(Margin + 240, -418), new Vector2(300, 30));

            // optional large preview with a soft shadow (no border)
            previewBox = Box(hero, "Preview", new Vector2(0, 1), new Vector2(Margin, -472), new Vector2(480, 270));
            var shadow = NewRect("Shadow", previewBox);
            shadow.anchorMin = Vector2.zero; shadow.anchorMax = Vector2.one; shadow.offsetMin = new Vector2(-30, -42); shadow.offsetMax = new Vector2(30, 18);
            var shadowImage = shadow.gameObject.AddComponent<Image>();
            shadowImage.sprite = Theme.Soft; shadowImage.type = Image.Type.Sliced; shadowImage.color = new Color(0, 0, 0, 0.55f); shadowImage.raycastTarget = false;
            var previewClip = Fill(NewRect("Image", previewBox)); Clip(previewClip, Theme.RadiusLarge);
            preview = CrossfadeFill(previewClip, Color.white, 1f);

            // thumbnail strip
            thumbRow = Box(hero, "Maps", new Vector2(0, 1), new Vector2(Margin, -790), new Vector2(800, 170));
            for (int i = 0; i < Maps.Length; i++) Thumb(thumbRow, i);
            if (!heroPreview) { previewBox.gameObject.SetActive(false); }

            // --- settings (right) ---
            var settings = Fill(NewRect("Settings", screen));
            T(settings, "YOUR SIDE", Face.CondBold, 20, Theme.TextSecondary, new Vector2(1, 1), new Vector2(-Margin - ColW + 320, -64), new Vector2(320, 30), 12f);
            Factions(settings);
            int n = 0;
            SettingsLabel(settings, "FORCES", -424f, n++);
            Selector(settings, -456f, n++, "Enemy AI", new[] { "Easy", "Normal", "Hard" }, () => (int)Difficulty.Current, v => Difficulty.Current = (AIDifficulty)v);
            Selector(settings, -512f, n++, "Starting army", MatchSettings.Armies, () => MatchSettings.Army, v => MatchSettings.Army = v);
            SettingsLabel(settings, "RULES", -600f, n++);
            Selector(settings, -632f, n++, "Starting money", MatchSettings.Resources, () => MatchSettings.Resource, v => MatchSettings.Resource = v);
            Selector(settings, -688f, n++, "Income", MatchSettings.Incomes, () => MatchSettings.Income, v => MatchSettings.Income = v);
            Selector(settings, -744f, n++, "Fog of war", new[] { "Off", "On" }, () => MatchSettings.Fog ? 1 : 0, v => MatchSettings.Fog = v == 1);
            Selector(settings, -800f, n++, "Commander abilities", new[] { "Off", "On" }, () => MatchSettings.Abilities ? 1 : 0, v => MatchSettings.Abilities = v == 1);

            // --- action bar ---
            var bar = NewRect("ActionBar", screen);
            bar.anchorMin = new Vector2(0, 0); bar.anchorMax = new Vector2(1, 0); bar.pivot = new Vector2(0.5f, 0); bar.sizeDelta = new Vector2(0, 220);
            bar.anchoredPosition = Vector2.zero;
            var barShade = bar.gameObject.AddComponent<RawImage>();
            barShade.texture = VGradient(); barShade.color = new Color(0.02f, 0.018f, 0.015f, 0.95f); barShade.raycastTarget = false;
            bar.gameObject.AddComponent<Reveal>().delay = 0.3f;
            GhostBack(bar, new Vector2(0, 0), new Vector2(Margin, 28), () => Show(title)).submitActivates = true;
            summary = T(bar, "", Face.Body, 24, Theme.TextSecondary, new Vector2(0.5f, 0), new Vector2(0, 52), new Vector2(1000, 40), 1f, TextAlignmentOptions.Center);
            summary.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            firstSkirmish = StartButton(bar, new Vector2(1, 0), new Vector2(-Margin, 20), () => StartBattle());

            refresh.Add(RefreshHero);
            return screen.gameObject;
        }

        void StartBattle() => SceneManager.LoadScene("Skirmish_" + Maps[Chosen].id);

        void RefreshHero()
        {
            int i = Chosen; var m = Maps[i];
            bool changed = i != lastMap;
            if (changed)
            {
                bg.Set(mapBlur[i], lastMap < 0);
                preview.Set(mapTex[i], lastMap < 0);
                heroName.text = m.title; heroDate.text = m.date.ToUpper(); heroDesc.text = m.tagline; heroTerrain.text = m.terrain;
                if (lastMap >= 0)
                {
                    var up = new Vector2(0, -14f);
                    heroName.GetComponent<ValueAnim>().Play(up);
                    heroDate.GetComponent<ValueAnim>().Play(up); heroDesc.GetComponent<ValueAnim>().Play(up); heroTerrain.GetComponent<ValueAnim>().Play(up);
                }
                lastMap = i;
            }
            string place = char.ToUpper(m.title[0]) + m.title.Substring(1).ToLower();
            summary.text = $"{MatchSettings.Sides[MatchSettings.Side]} vs {MatchSettings.Sides[1 - MatchSettings.Side]} · {Difficulty.Current} AI · {place}, {m.date}";
        }

        static int Chosen => Mathf.Clamp(PlayerPrefs.GetInt("map", 0), 0, Maps.Length - 1);

        // ----- textures -----

        void BuildMapTextures()
        {
            mapTex = new Texture2D[Maps.Length]; mapGray = new Texture2D[Maps.Length]; mapBlur = new Texture[Maps.Length];
            for (int i = 0; i < Maps.Length; i++)
            {
                mapTex[i] = Resources.Load<Texture2D>("Menu/" + Maps[i].id);
                if (mapTex[i] == null) continue;
                mapBlur[i] = Shrink(mapTex[i], 160, 90, true);
                mapGray[i] = Desaturated(mapTex[i]);
            }
        }

        /// <summary>Repeated half-size blits give a soft blur; the live render texture is used as is.</summary>
        static RenderTexture Shrink(Texture src, int w, int h, bool chain)
        {
            Texture cur = src; RenderTexture last = null;
            int cw = src.width, ch = src.height;
            while (true)
            {
                cw = Mathf.Max(w, cw / 2); ch = Mathf.Max(h, ch / 2);
                var rt = RenderTexture.GetTemporary(cw, ch, 0);
                rt.filterMode = FilterMode.Bilinear;
                Graphics.Blit(cur, rt);
                if (last != null) RenderTexture.ReleaseTemporary(last);
                last = rt; cur = rt;
                if (cw <= w && ch <= h) break;
            }
            var final = new RenderTexture(w, h, 0) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            Graphics.Blit(last, final);
            RenderTexture.ReleaseTemporary(last);
            return final;
        }

        static Texture2D Desaturated(Texture2D src)
        {
            var rt = RenderTexture.GetTemporary(320, 180, 0);
            Graphics.Blit(src, rt);
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(320, 180, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            tex.ReadPixels(new Rect(0, 0, 320, 180), 0, 0);
            RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
            var px = tex.GetPixels();
            for (int i = 0; i < px.Length; i++)
            {
                float l = px[i].r * 0.3f + px[i].g * 0.59f + px[i].b * 0.11f;
                px[i] = new Color(Mathf.Lerp(px[i].r, l, 0.9f), Mathf.Lerp(px[i].g, l, 0.9f), Mathf.Lerp(px[i].b, l, 0.9f), 1f);
            }
            tex.SetPixels(px); tex.Apply();
            return tex;
        }

        static Texture2D vignetteTex, grainTex;
        static Texture2D VignetteTexture()
        {
            if (vignetteTex != null) return vignetteTex;
            const int n = 128;
            vignetteTex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y) / (n - 1), new Vector2(0.5f, 0.5f)) * 2f;
                    vignetteTex.SetPixel(x, y, new Color(1, 1, 1, Mathf.SmoothStep(0.55f, 1.35f, d)));
                }
            vignetteTex.Apply();
            return vignetteTex;
        }

        static Texture2D GrainTexture()
        {
            if (grainTex != null) return grainTex;
            const int n = 128;
            grainTex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            var rng = new System.Random(3);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++) { float v = (float)rng.NextDouble(); grainTex.SetPixel(x, y, new Color(v, v, v, v)); }
            grainTex.Apply();
            return grainTex;
        }

        static Texture2D vGradient;
        /// <summary>Clear at the top, dark at the bottom.</summary>
        static Texture2D VGradient()
        {
            if (vGradient != null) return vGradient;
            vGradient = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int i = 0; i < 64; i++)
            {
                float a = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(1f - i / 40f));   // row 0 is the bottom
                vGradient.SetPixel(0, i, new Color(1, 1, 1, a));
            }
            vGradient.Apply();
            return vGradient;
        }

        /// <summary>Two stacked images that cover the parent whatever its shape, with an optional overscan.</summary>
        static Crossfade CrossfadeFill(RectTransform parent, Color tint, float scale)
        {
            var holder = Fill(NewRect("Cover", parent));
            holder.localScale = new Vector3(scale, scale, 1f);
            var fit = holder.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; fit.aspectRatio = 16f / 9f;
            var cf = holder.gameObject.AddComponent<Crossfade>();
            cf.under = Fill(NewRect("A", holder)).gameObject.AddComponent<RawImage>();
            cf.top = Fill(NewRect("B", holder)).gameObject.AddComponent<RawImage>();
            cf.Init(tint);
            return cf;
        }

        // ----- thumbnails -----

        /// <summary>A small 16:9 map card: dim and grey until chosen or hovered; a 3px amber bar marks the chosen one. No frame.</summary>
        void Thumb(RectTransform row, int i)
        {
            const float w = 249f, h = 140f;
            var card = Box(row, Maps[i].id, new Vector2(0, 1), new Vector2(i * (w + 16f), 0), new Vector2(w, h));
            Solid(card, new Color(0, 0, 0, 0.01f), true);
            var clip = Fill(NewRect("Clip", card)); Clip(clip, Theme.Radius);
            var grey = Fill(NewRect("Grey", clip)).gameObject.AddComponent<RawImage>(); grey.texture = mapGray[i]; grey.raycastTarget = false;
            var colour = Fill(NewRect("Colour", clip)).gameObject.AddComponent<RawImage>(); colour.texture = mapTex[i]; colour.raycastTarget = false;
            var scrim = Fill(NewRect("Scrim", clip)); scrim.anchorMax = new Vector2(1, 0.7f);
            var scrimImage = scrim.gameObject.AddComponent<RawImage>(); scrimImage.texture = VGradient(); scrimImage.color = new Color(0, 0, 0, 0.9f); scrimImage.raycastTarget = false;
            var index = T(clip, (i + 1).ToString("00"), Face.CondBold, 14, Theme.TextSecondary, new Vector2(0, 0), new Vector2(14, 38), new Vector2(60, 20), 6f);
            var name = T(clip, Maps[i].title, Face.Display, 26, Theme.TextPrimary, new Vector2(0, 0), new Vector2(14, 10), new Vector2(w - 28, 34), 3f);
            var bar = Solid(Box(card, "Bar", new Vector2(0, 0), new Vector2(0, -10), new Vector2(w, 3)), Theme.Amber);
            bar.rectTransform.pivot = new Vector2(0.5f, 0.5f); bar.rectTransform.anchoredPosition = new Vector2(w / 2f, -9f);
            var control = card.gameObject.AddComponent<MenuControl>();
            control.onClick = () => { PlayerPrefs.SetInt("map", i); Refresh(); };
            control.visual = c =>
            {
                float on = c.Chosen, hot = Mathf.Max(c.Hover, c.Focus);
                float lit = Mathf.Max(on, hot * 0.85f);
                colour.color = new Color(1, 1, 1, lit);
                float b = Mathf.Lerp(0.5f, 1f, lit);
                grey.color = new Color(b, b, b, 1f); colour.color = new Color(b, b, b, lit);
                card.anchoredPosition = new Vector2(i * (w + 16f), 8f * hot);
                bar.color = Alpha(Theme.Amber, Mathf.Max(on, 0.5f * c.Focus));
                bar.rectTransform.localScale = new Vector3(Mathf.Lerp(0.3f, 1f, Mathf.Max(on, c.Focus)), 1f, 1f);
                name.color = Color.Lerp(Theme.TextSecondary, Theme.TextPrimary, lit);
            };
            refresh.Add(() => control.SetChosen(Chosen == i));
        }

        // ----- factions -----

        static readonly Rect[] FactionCrop = { new Rect(0.589f, 0.268f, 0.26f, 0.361f), new Rect(0.25f, 0.234f, 0.24f, 0.33f) };

        /// <summary>Two tall image-led tiles, cropped from the title art; faction colour wash, name in large type. Text and colour only.</summary>
        void Factions(RectTransform col)
        {
            var art = Resources.Load<Texture2D>("Menu/Title");
            const float w = 360f, h = 280f;
            for (int i = 0; i < MatchSettings.Sides.Length; i++)
            {
                int side = i; string sideName = MatchSettings.Sides[i];
                var tile = Box(col, sideName, new Vector2(1, 1), new Vector2(-Margin - (1 - i) * (w + 16f) * 1f - (i == 0 ? 0 : 0) , -104), new Vector2(w, h));
                tile.anchoredPosition = new Vector2(-Margin - (MatchSettings.Sides.Length - 1 - i) * (w + 16f), -104);
                Solid(tile, new Color(0, 0, 0, 0.01f), true);
                var clip = Fill(NewRect("Clip", tile)); Clip(clip, Theme.RadiusLarge);
                var image = Fill(NewRect("Art", clip)).gameObject.AddComponent<RawImage>();
                image.texture = art; image.uvRect = FactionCrop[Mathf.Min(i, 1)]; image.raycastTarget = false;
                var wash = Solid(Fill(NewRect("Wash", clip)), Alpha(Theme.FactionColour(sideName), 0.32f));
                var scrim = Fill(NewRect("Scrim", clip)); scrim.anchorMax = new Vector2(1, 0.6f);
                var scrimImage = scrim.gameObject.AddComponent<RawImage>(); scrimImage.texture = VGradient(); scrimImage.color = new Color(0, 0, 0, 0.9f); scrimImage.raycastTarget = false;
                var label = T(clip, sideName.ToUpper(), Face.Display, 40, Theme.TextPrimary, new Vector2(0, 0), new Vector2(24, 28), new Vector2(w - 40, 56), 3f);
                var bar = Solid(Box(clip, "Bar", new Vector2(0, 0), Vector2.zero, new Vector2(w, 4)), Theme.Amber);
                var control = tile.gameObject.AddComponent<MenuControl>();
                control.onClick = () => { MatchSettings.Side = side; Refresh(); };
                control.visual = c =>
                {
                    float on = c.Chosen, hot = Mathf.Max(c.Hover, c.Focus);
                    float b = Mathf.Lerp(0.42f, 1f, Mathf.Max(on, hot * 0.75f));
                    image.color = new Color(b, b, b, 1f);
                    wash.color = Alpha(Theme.FactionColour(sideName), Mathf.Lerp(0.38f, 0.22f, on));
                    bar.color = Alpha(Theme.Amber, Mathf.Max(on, 0.6f * c.Focus));
                    label.color = Color.Lerp(Theme.TextSecondary, Theme.TextPrimary, Mathf.Max(on, hot));
                    tile.anchoredPosition = new Vector2(-Margin - (MatchSettings.Sides.Length - 1 - side) * (w + 16f), -104f + 6f * hot);
                };
                refresh.Add(() => control.SetChosen(MatchSettings.Side == side));
                var reveal = tile.gameObject.AddComponent<Reveal>(); reveal.delay = 0.22f + 0.03f * i; reveal.dir = new Vector2(0, -1); reveal.slide = 20f;
            }
        }

        // ----- settings rows -----

        static void SettingsLabel(RectTransform col, string text, float y, int order)
        {
            var label = T(col, text, Face.CondBold, 18, Theme.Amber, new Vector2(1, 1), new Vector2(-Margin - ColW + 400, y), new Vector2(400, 28), 12f);
            var reveal = label.gameObject.AddComponent<Reveal>(); reveal.delay = 0.25f + 0.03f * order; reveal.dir = new Vector2(1, 0); reveal.slide = 24f;
        }

        /// <summary>One setting as one row: label left, "‹ VALUE ›" selector right. Left/right keys, arrows or a click cycle the value.</summary>
        void Selector(RectTransform col, float y, int order, string label, string[] options, Func<int> get, Action<int> set)
        {
            var row = Box(col, label, new Vector2(1, 1), new Vector2(-Margin, y), new Vector2(ColW, 56));
            Solid(row, new Color(0, 0, 0, 0.01f), true);
            var light = AddPanel(Fill(NewRect("Highlight", row)), Color.clear, false);
            var accent = Solid(Box(row, "Accent", new Vector2(0, 0.5f), Vector2.zero, new Vector2(2, 56)), Theme.Amber);
            var name = T(row, label, Face.Body, 24, Theme.TextPrimary, new Vector2(0, 0.5f), new Vector2(20, 0), new Vector2(380, 56), 0f, TextAlignmentOptions.MidlineLeft);
            var left = T(row, "‹", Face.Body, 44, Theme.TextSecondary, new Vector2(1, 0.5f), new Vector2(-264, 2), new Vector2(40, 56), 0f, TextAlignmentOptions.Center);
            var right = T(row, "›", Face.Body, 44, Theme.TextSecondary, new Vector2(1, 0.5f), new Vector2(-24, 2), new Vector2(40, 56), 0f, TextAlignmentOptions.Center);
            foreach (var a in new[] { left, right }) { a.rectTransform.pivot = new Vector2(0.5f, 0.5f); }
            var value = T(row, "", Face.CondBold, 26, Theme.TextPrimary, new Vector2(1, 0.5f), new Vector2(-144, 0), new Vector2(180, 56), 4f, TextAlignmentOptions.Center);
            value.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            var anim = value.gameObject.AddComponent<ValueAnim>();
            int dir = 1; string shown = null;

            void Cycle(int d) { int n = options.Length; dir = d; set((get() + d + n) % n); Refresh(); }
            AddClick(left.rectTransform, () => Cycle(-1));
            AddClick(right.rectTransform, () => Cycle(1));

            var control = row.gameObject.AddComponent<MenuControl>();
            control.submitActivates = false;
            control.onClick = () => Cycle(1);
            control.onHorizontal = d => { Cycle(d == MoveDirection.Left ? -1 : 1); return true; };
            control.visual = c =>
            {
                float hot = Mathf.Max(c.Hover, c.Focus);
                light.color = new Color(1, 1, 1, 0.04f * hot);
                accent.color = Alpha(Theme.Amber, hot);
                name.color = Color.Lerp(Alpha(Theme.TextPrimary, 0.85f), Theme.TextPrimary, hot);
                var arrow = Color.Lerp(Theme.TextMuted, Color.Lerp(Theme.TextSecondary, Theme.TextPrimary, c.Hover), 0.5f + 0.5f * hot);
                arrow = Color.Lerp(arrow, Theme.Amber, c.Focus);
                left.color = right.color = arrow;
            };
            refresh.Add(() =>
            {
                string v = options[get()].ToUpper();
                if (shown != null && v != shown) anim.Play(new Vector2(14f * dir, 0));
                value.text = shown = v;
            });
            var reveal = row.gameObject.AddComponent<Reveal>(); reveal.delay = 0.25f + 0.03f * order; reveal.dir = new Vector2(1, 0); reveal.slide = 24f;
        }

        static void AddClick(RectTransform arrow, Action click)
        {
            var hit = NewRect("Hit", arrow);
            hit.anchorMin = hit.anchorMax = new Vector2(0.5f, 0.5f); hit.pivot = new Vector2(0.5f, 0.5f);
            hit.anchoredPosition = Vector2.zero; hit.sizeDelta = new Vector2(56, 56);
            var image = hit.gameObject.AddComponent<Image>(); image.color = new Color(0, 0, 0, 0.01f); image.raycastTarget = true;
            hit.gameObject.AddComponent<ClickArea>().onClick = click;
        }

        // ----- footer buttons -----

        /// <summary>Text button with an Esc key-cap hint. No outline.</summary>
        MenuControl GhostBack(RectTransform parent, Vector2 anchor, Vector2 pos, Action click)
        {
            var rt = Box(parent, "BACK", anchor, pos, new Vector2(220, 56));
            Solid(rt, new Color(0, 0, 0, 0.01f), true);
            var cap = Box(rt, "KeyCap", new Vector2(0, 0.5f), Vector2.zero, new Vector2(52, 30));
            var capImage = AddPanel(cap, new Color(1, 1, 1, 0.1f), false);
            var capText = T(cap, "ESC", Face.CondBold, 14, Theme.TextSecondary, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(52, 30), 4f, TextAlignmentOptions.Center);
            capText.rectTransform.anchorMin = Vector2.zero; capText.rectTransform.anchorMax = Vector2.one; capText.rectTransform.offsetMin = capText.rectTransform.offsetMax = Vector2.zero;
            var label = T(rt, "BACK", Face.CondBold, 26, Theme.TextSecondary, new Vector2(0, 0.5f), new Vector2(72, 0), new Vector2(140, 56), 8f, TextAlignmentOptions.MidlineLeft);
            var control = rt.gameObject.AddComponent<MenuControl>();
            control.onClick = click;
            control.visual = c =>
            {
                float hot = Mathf.Max(c.Hover, c.Focus);
                label.color = Color.Lerp(Theme.TextSecondary, Theme.Amber, c.Focus * (1f - c.Hover * 0.5f));
                if (c.Focus < 0.5f) label.color = Color.Lerp(Theme.TextSecondary, Theme.TextPrimary, c.Hover);
                capImage.color = new Color(1, 1, 1, Mathf.Lerp(0.1f, 0.2f, hot));
                label.rectTransform.anchoredPosition = new Vector2(72f + 4f * hot, 0);
            };
            return control;
        }

        /// <summary>The one solid amber element: Anton label, an arrow that nudges right, brighter fill on hover.</summary>
        MenuControl StartButton(RectTransform parent, Vector2 anchor, Vector2 pos, Action click)
        {
            var wrap = Box(parent, "START BATTLE", anchor, pos, new Vector2(380, 68));
            var g = NewRect("Glow", wrap);
            g.anchorMin = Vector2.zero; g.anchorMax = Vector2.one; g.offsetMin = new Vector2(-28, -28); g.offsetMax = new Vector2(28, 28);
            var glow = g.gameObject.AddComponent<Image>();
            glow.sprite = Theme.Soft; glow.type = Image.Type.Sliced; glow.color = Color.clear; glow.raycastTarget = false;
            var face = Fill(NewRect("Face", wrap));
            const float round = 26f;     // very round ends, but not a full pill
            var bg = AddPanel(face, Theme.Amber);
            bg.sprite = RoundedR(round);
            // a light glint that sweeps across on hover, clipped to the button shape
            var fx = Fill(NewRect("Shine", face)); Clip(fx, round);
            var shine = Box(fx, "Band", new Vector2(0, 0.5f), new Vector2(-80, 0), new Vector2(110, 170));
            shine.pivot = new Vector2(0.5f, 0.5f); shine.localRotation = Quaternion.Euler(0, 0, 20f);
            var shineImage = shine.gameObject.AddComponent<Image>();
            shineImage.sprite = Theme.Soft; shineImage.type = Image.Type.Sliced; shineImage.color = Color.clear; shineImage.raycastTarget = false;
            var label = T(face, "START BATTLE", Face.Display, 34, Theme.OnAmber, new Vector2(0.5f, 0.5f), new Vector2(-22, 0), new Vector2(300, 68), 6f, TextAlignmentOptions.Center);
            label.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            // arrow drawn from three bars: shaft and two angled head strokes
            var arrow = Box(face, "Arrow", new Vector2(1, 0.5f), new Vector2(-40, 0), new Vector2(30, 24));
            arrow.pivot = new Vector2(0.5f, 0.5f);
            var shaft = Box(arrow, "Shaft", new Vector2(0.5f, 0.5f), new Vector2(-3, 0), new Vector2(24, 4));
            Solid(shaft, Theme.OnAmber);
            foreach (float a in new[] { 45f, -45f })
            {
                // both strokes end at the shaft's tip (x = 9) and swing back from it
                var stroke = Box(arrow, "Head", new Vector2(0.5f, 0.5f), new Vector2(10, 0), new Vector2(14, 4));
                stroke.pivot = new Vector2(1, 0.5f); stroke.anchoredPosition = new Vector2(10, 0);
                stroke.localRotation = Quaternion.Euler(0, 0, a); Solid(stroke, Theme.OnAmber);
            }
            var control = face.gameObject.AddComponent<MenuControl>();
            control.onClick = click;
            control.visual = c =>
            {
                float hot = Mathf.Max(c.Hover, c.Focus);
                bg.color = Color.Lerp(Theme.Amber, Theme.AmberPressed, c.Press);
                // hover: the button lifts slightly and a glint sweeps across it; keyboard focus adds a soft amber halo
                face.localScale = Vector3.one * (1f + 0.035f * hot - 0.02f * c.Press);
                shine.anchoredPosition = new Vector2(Mathf.Lerp(-80f, 460f, hot), 0);
                shineImage.color = new Color(1, 1, 1, 0.3f * Mathf.Sin(Mathf.PI * hot));
                glow.color = Alpha(Theme.Amber, 0.55f * c.Focus);
                arrow.anchoredPosition = new Vector2(-40f, 0);
            };
            return control;
        }

        // ---------- controls ----------

        GameObject BuildControls(RectTransform root)
        {
            var screen = Fill(NewRect("Controls", root));
            Solid(screen, new Color(0f, 0f, 0f, 0.62f), true);
            var panel = Panel(screen, "Panel", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000, 760));
            T(panel, "CONTROLS", Face.Display, 56, Theme.TextPrimary, new Vector2(0, 1), new Vector2(48, -20), new Vector2(600, 72), 8f);
            Solid(Box(panel, "Accent", new Vector2(0, 1), new Vector2(52, -96), new Vector2(64, 3)), Theme.Amber);

            var lines = new[]
            {
                ("Pan the view", "Arrows, screen edge or middle-drag"), ("Zoom", "Scroll wheel"), ("Rotate", ", and . or Alt + middle-drag"),
                ("Select", "Left-click or drag a box"), ("Move, attack, set rally", "Right-click"), ("Attack-move", "A, then left-click"),
                ("Artillery / Recon / Reserves", "F1 / F2 / F3"), ("Control groups", "Ctrl+1-9 set, 1-9 select"), ("Build / train grid", "QWERT / ASDFG / ZXCVB"), ("Jump to last event", "Space"), ("Deselect / cancel / pause", "Esc, P pauses"), ("Show or hide fog", "F9"),
            };
            for (int i = 0; i < lines.Length; i++)
            {
                T(panel, lines[i].Item1, Face.Body, 24, Theme.TextSecondary, new Vector2(0, 1), new Vector2(48, -128 - i * 42), new Vector2(420, 40), 0f, TextAlignmentOptions.MidlineLeft);
                T(panel, lines[i].Item2, Face.Body, 24, Theme.TextPrimary, new Vector2(0, 1), new Vector2(488, -128 - i * 42), new Vector2(460, 40), 0f, TextAlignmentOptions.MidlineLeft);
            }
            firstControls = GhostBack(panel, new Vector2(0, 0), new Vector2(48, 32), () => Show(title));
            return screen.gameObject;
        }

        static readonly string[] VolumeSteps = { "Off", "10%", "20%", "30%", "40%", "50%", "60%", "70%", "80%", "90%", "100%" };

        GameObject BuildGraphics(RectTransform root)
        {
            var screen = Fill(NewRect("Graphics", root));
            Solid(screen, new Color(0f, 0f, 0f, 0.62f), true);
            var panel = Panel(screen, "Panel", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000, 640));
            T(panel, "SETTINGS", Face.Display, 56, Theme.TextPrimary, new Vector2(0, 1), new Vector2(48, -20), new Vector2(600, 72), 8f);
            Solid(Box(panel, "Accent", new Vector2(0, 1), new Vector2(52, -96), new Vector2(64, 3)), Theme.Amber);
            int n = 0;
            Selector(panel, -130f, n++, "Quality preset", GraphicsApplier.Levels, () => GraphicsApplier.CurrentLevel, v => GraphicsApplier.SetLevel(v));
            Selector(panel, -200f, n++, "Crop density", GraphicsApplier.CropDensityNames, () => GraphicsApplier.CropDensityChoice, v => GraphicsApplier.CropDensityChoice = v);
            Selector(panel, -340f, n++, "Music volume", VolumeSteps, () => Mathf.RoundToInt(Music.Volume * 10f), v => Music.Volume = v / 10f);
            Selector(panel, -410f, n++, "Effects volume", VolumeSteps, () => Mathf.RoundToInt(Sfx.Volume * 10f), v => Sfx.Volume = v / 10f);
            T(panel, "Crop density thins the 3D wheat and grass. 'By preset' follows the quality preset; Full is the most detailed.", Face.Body, 20, Theme.TextSecondary, new Vector2(0, 1), new Vector2(48, -500), new Vector2(900, 56), 0f, TextAlignmentOptions.TopLeft);
            firstGraphics = GhostBack(panel, new Vector2(0, 0), new Vector2(48, 32), () => Show(title));
            return screen.gameObject;
        }

        // ---------- helpers ----------

        static RectTransform Fill(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        /// <summary>A rect pinned to one corner or edge of its parent, offset from it.</summary>
        static RectTransform Box(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rt = NewRect(name, parent);
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            return rt;
        }

        static TMP_Text Text(Transform parent, string text, float size, Color colour, Vector2 anchor, Vector2 position, Vector2 box)
        {
            var label = NewText(parent, "Text", text, size, TextAlignmentOptions.Left, colour);
            var rt = label.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = position;
            rt.sizeDelta = box;
            return label;
        }

        /// <summary>Opaque at the left edge, clear at the right.</summary>
        static Texture2D Gradient()
        {
            var tex = new Texture2D(128, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int i = 0; i < 128; i++)
            {
                float a = 1f - Mathf.SmoothStep(0f, 1f, i / 127f);
                tex.SetPixel(i, 0, new Color(1f, 1f, 1f, a));
            }
            tex.Apply();
            return tex;
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
