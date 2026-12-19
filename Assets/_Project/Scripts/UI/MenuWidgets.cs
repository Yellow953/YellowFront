using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace YellowFront.UI
{
    /// <summary>
    /// A menu control with smoothly tweened hover, keyboard/gamepad focus, chosen and pressed states.
    /// It only holds the four 0..1 values; each widget supplies a <see cref="visual"/> callback that paints them.
    /// Built on Selectable so arrows, WASD, the d-pad and Enter/A navigate and activate it.
    /// </summary>
    public class MenuControl : Selectable, IPointerClickHandler, ISubmitHandler
    {
        /// <summary>True after the last input was a keyboard/gamepad move, so focus rings only show for navigation.</summary>
        public static bool NavMode;

        public Action onClick;
        public Action<MenuControl> visual;
        /// <summary>Pointer entering also takes focus, so only one item is ever lit (main menu list).</summary>
        public bool selectOnHover;
        /// <summary>Handles left/right while focused (value selectors). Return true when the move was used.</summary>
        public Func<MoveDirection, bool> onHorizontal;
        /// <summary>False for rows where Enter should start the battle instead of activating the row.</summary>
        public bool submitActivates = true;

        public float Hover, Focus, Chosen, Press;
        bool hovered, pressed, chosenTarget, snapNext = true;

        public void SetChosen(bool on) { chosenTarget = on; }

        protected override void Awake()
        {
            base.Awake();
            transition = Transition.None;
            navigation = new Navigation { mode = Navigation.Mode.Automatic };
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            hovered = pressed = false;
            snapNext = true;
        }

        bool IsFocused => EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject;

        public override void OnPointerEnter(PointerEventData e)
        {
            base.OnPointerEnter(e);
            hovered = true; NavMode = false;
            Theme.PlayHover();
            if (selectOnHover && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(gameObject);
        }

        public override void OnPointerExit(PointerEventData e) { base.OnPointerExit(e); hovered = false; pressed = false; }
        public override void OnPointerDown(PointerEventData e) { base.OnPointerDown(e); pressed = true; NavMode = false; }
        public override void OnPointerUp(PointerEventData e) { base.OnPointerUp(e); pressed = false; }
        public override void OnMove(AxisEventData e)
        {
            NavMode = true;
            if (onHorizontal != null && (e.moveDir == MoveDirection.Left || e.moveDir == MoveDirection.Right) && onHorizontal(e.moveDir)) return;
            base.OnMove(e);
        }

        public void OnPointerClick(PointerEventData e) { if (e.button == PointerEventData.InputButton.Left) Activate(); }
        public void OnSubmit(BaseEventData e) { NavMode = true; if (submitActivates) Activate(); }

        void Activate()
        {
            if (!IsInteractable()) return;
            Theme.PlayClick();
            onClick?.Invoke();
        }

        static float Toward(float v, float target, float step) => Mathf.MoveTowards(v, target, step);

        void Update()
        {
            float step = Theme.ReduceMotion ? 1f : Time.unscaledDeltaTime / Theme.Fast;
            float tH = hovered ? 1f : 0f;
            float tF = IsFocused && (NavMode || selectOnHover) ? 1f : 0f;
            float tC = chosenTarget ? 1f : 0f;
            float tP = pressed ? 1f : 0f;
            if (snapNext) { Hover = tH; Focus = tF; Chosen = tC; Press = tP; snapNext = false; visual?.Invoke(this); return; }
            if (Hover == tH && Focus == tF && Chosen == tC && Press == tP) return;
            Hover = Toward(Hover, tH, step); Focus = Toward(Focus, tF, step);
            Chosen = Toward(Chosen, tC, step); Press = Toward(Press, tP, step * 2f);
            visual?.Invoke(this);
        }
    }

    /// <summary>Fades and slides a screen section in when it becomes visible (about 400 ms, staggered by delay).</summary>
    public class Reveal : MonoBehaviour
    {
        public float delay, duration = 0.4f, slide = 24f;
        public Vector2 dir = new(-1f, 0f);
        CanvasGroup group;
        RectTransform rt;
        Vector2 basePos;
        float t;

        void Awake()
        {
            group = gameObject.GetComponent<CanvasGroup>();
            if (group == null) group = gameObject.AddComponent<CanvasGroup>();
            rt = (RectTransform)transform;
            basePos = rt.anchoredPosition;
        }

        void OnEnable() { t = 0f; Apply(); }

        void Update()
        {
            if (t >= delay + duration) return;
            t += Time.unscaledDeltaTime;
            Apply();
        }

        void Apply()
        {
            if (Theme.ReduceMotion) { group.alpha = 1f; rt.anchoredPosition = basePos; return; }
            float k = Mathf.Clamp01((t - delay) / duration);
            k = 1f - (1f - k) * (1f - k) * (1f - k);   // ease-out
            group.alpha = k;
            rt.anchoredPosition = basePos + dir * (slide * (1f - k));
        }
    }

    /// <summary>Very slow zoom and pan of the backdrop: scale 1.00 to 1.06 and back over about 30 s each way.</summary>
    public class SlowDrift : MonoBehaviour
    {
        public float period = 30f, zoom = 0.06f;
        RectTransform rt;
        void Awake() { rt = (RectTransform)transform; }

        void Update()
        {
            if (Theme.ReduceMotion) { rt.localScale = Vector3.one; rt.anchoredPosition = Vector2.zero; return; }
            float p = Mathf.PingPong(Time.unscaledTime / period, 1f);
            p = p * p * (3f - 2f * p);
            float s = 1f + zoom * p;
            rt.localScale = new Vector3(s, s, 1f);
            var size = rt.rect.size;
            rt.anchoredPosition = new Vector2(-(s - 1f) * size.x * 0.35f, (s - 1f) * size.y * 0.2f);
        }
    }

    /// <summary>A cheap ambient layer: a few dozen snow flakes and a handful of slow smoke banks, all plain batched quads.</summary>
    public class Ambient : MonoBehaviour
    {
        struct Mote { public RectTransform rt; public RawImage img; public float x, y, speed, sway, phase, size, drift; }
        Mote[] flakes, smoke;
        RectTransform rt;

        void Awake()
        {
            rt = (RectTransform)transform;
            if (Theme.ReduceMotion) return;
            var rng = new System.Random(7);
            float R() => (float)rng.NextDouble();
            flakes = new Mote[72];
            for (int i = 0; i < flakes.Length; i++)
            {
                float size = 3f + R() * 5f;
                flakes[i] = Make("Flake", new Color(0.93f, 0.92f, 0.88f, 0.25f + 0.45f * R()), size);
                flakes[i].x = R(); flakes[i].y = R();
                flakes[i].speed = 28f + size * 7f + R() * 20f;
                flakes[i].sway = 10f + R() * 24f; flakes[i].phase = R() * 6.28f; flakes[i].size = size;
            }
            smoke = new Mote[5];
            for (int i = 0; i < smoke.Length; i++)
            {
                float size = 900f + R() * 500f;
                smoke[i] = Make("Smoke", new Color(0.55f, 0.52f, 0.47f, 0.045f + 0.02f * R()), size);
                smoke[i].x = R(); smoke[i].y = 0.1f + 0.5f * R(); smoke[i].drift = 6f + R() * 8f; smoke[i].size = size;
                smoke[i].rt.SetAsFirstSibling();
            }
        }

        Mote Make(string name, Color colour, float size)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(rt, false);
            r.anchorMin = r.anchorMax = Vector2.zero; r.pivot = new Vector2(0.5f, 0.5f);
            r.sizeDelta = new Vector2(size, size);
            var img = r.gameObject.AddComponent<RawImage>();
            img.texture = Theme.Dot; img.color = colour; img.raycastTarget = false;
            return new Mote { rt = r, img = img };
        }

        void Update()
        {
            if (flakes == null) return;
            float w = rt.rect.width, h = rt.rect.height, dt = Time.unscaledDeltaTime, t = Time.unscaledTime;
            for (int i = 0; i < flakes.Length; i++)
            {
                ref var f = ref flakes[i];
                f.y -= f.speed * dt / h;
                if (f.y < -0.02f) { f.y = 1.02f; f.x = (f.x * 7.3f + 0.37f) % 1f; }
                f.rt.anchoredPosition = new Vector2(f.x * w + Mathf.Sin(t * 0.6f + f.phase) * f.sway, f.y * h);
            }
            for (int i = 0; i < smoke.Length; i++)
            {
                ref var s = ref smoke[i];
                s.x += s.drift * dt / w;
                if (s.x > 1.4f) s.x = -0.4f;
                s.rt.anchoredPosition = new Vector2(s.x * w, s.y * h);
            }
        }
    }

    /// <summary>A plain click target (used for the arrows of value selectors, which must not take keyboard focus).</summary>
    public class ClickArea : MonoBehaviour, IPointerClickHandler
    {
        public Action onClick;
        public void OnPointerClick(PointerEventData e) { if (e.button == PointerEventData.InputButton.Left) { Theme.PlayClick(); onClick?.Invoke(); } }
    }

    /// <summary>Short slide + fade whenever a value or heading changes.</summary>
    public class ValueAnim : MonoBehaviour
    {
        CanvasGroup group; RectTransform rt; Vector2 basePos, from; float t = 1f; const float Dur = 0.2f;
        void Awake()
        {
            group = gameObject.GetComponent<CanvasGroup>();
            if (group == null) group = gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false; group.interactable = false;
            rt = (RectTransform)transform; basePos = rt.anchoredPosition;
        }
        public void Play(Vector2 offset) { if (Theme.ReduceMotion) return; from = offset; t = 0f; }
        void OnEnable() { t = 1f; if (rt != null) { rt.anchoredPosition = basePos; group.alpha = 1f; } }
        void Update()
        {
            if (t >= 1f) return;
            t = Mathf.Min(1f, t + Time.unscaledDeltaTime / Dur);
            float k = 1f - (1f - t) * (1f - t);
            group.alpha = k; rt.anchoredPosition = basePos + from * (1f - k);
        }
    }

    /// <summary>Two stacked images; Set() fades the new texture in over the old one.</summary>
    public class Crossfade : MonoBehaviour
    {
        public RawImage top, under;
        public Color tint = Color.white;
        public float duration = 0.4f;
        float t = 1f;
        public void Init(Color tintColour)
        {
            tint = tintColour;
            foreach (var i in new[] { top, under }) { i.raycastTarget = false; i.color = Color.clear; }
        }
        public void Set(Texture tex, bool instant)
        {
            var old = top; top = under; under = old;           // the previous front image stays underneath, opaque
            top.texture = tex; top.transform.SetAsLastSibling();
            t = (instant || Theme.ReduceMotion) ? 1f : 0f;
            if (under.texture == null) under.color = Color.clear;
            Apply();
        }
        void Apply()
        {
            top.color = new Color(tint.r, tint.g, tint.b, tint.a * t);
            if (t >= 1f) { under.color = Color.clear; }
        }
        void Update() { if (t >= 1f) return; t = Mathf.Min(1f, t + Time.unscaledDeltaTime / duration); Apply(); }
    }

    /// <summary>Faint animated film grain.</summary>
    public class Grain : MonoBehaviour
    {
        RawImage image; float next;
        void Awake() { image = GetComponent<RawImage>(); }
        void Update()
        {
            if (Theme.ReduceMotion || Time.unscaledTime < next) return;
            next = Time.unscaledTime + 0.09f;
            var r = image.uvRect; r.x = UnityEngine.Random.value; r.y = UnityEngine.Random.value; image.uvRect = r;
        }
    }
}
