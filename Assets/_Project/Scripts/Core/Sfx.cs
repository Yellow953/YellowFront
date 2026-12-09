using System.Collections.Generic;
using UnityEngine;

namespace YellowFront.Core
{
    public enum SfxKind { Rifle, Cannon, ExplosionSmall, ExplosionBig, Click, BuildDone, Win, Lose }

    /// <summary>
    /// Placeholder sound effects synthesised at runtime (no audio assets yet). Drop real clips into
    /// Resources/Sfx/&lt;SfxKind&gt;.(wav|ogg) and they override the generated ones automatically.
    /// World sounds are 3D, pooled and rate-limited so hundreds of units do not turn into noise.
    /// </summary>
    public static class Sfx
    {
        const int PoolSize = 24;
        const float MaxDistance = 140f;

        static readonly Dictionary<SfxKind, AudioClip> clips = new();
        static readonly Dictionary<SfxKind, float> lastPlayed = new();
        static AudioSource[] pool;
        static AudioSource ui;
        static int next;

        public static float Volume = 0.6f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { clips.Clear(); lastPlayed.Clear(); pool = null; ui = null; next = 0; }

        static void EnsureInit()
        {
            if (pool != null && pool[0] != null) return;
            var go = new GameObject("Sfx");
            Object.DontDestroyOnLoad(go);
            pool = new AudioSource[PoolSize];
            for (int i = 0; i < PoolSize; i++)
            {
                var s = go.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.spatialBlend = 1f;
                s.rolloffMode = AudioRolloffMode.Linear;
                s.minDistance = 10f;
                s.maxDistance = MaxDistance;
                pool[i] = s;
            }
            ui = go.AddComponent<AudioSource>();
            ui.playOnAwake = false;
            ui.spatialBlend = 0f;
        }

        /// <summary>Plays a world sound at a position. minInterval throttles each kind globally.</summary>
        public static void Play(SfxKind kind, Vector3 position, float minInterval = 0.05f)
        {
            if (Application.isBatchMode) return;
            float now = Time.unscaledTime;
            if (lastPlayed.TryGetValue(kind, out var last) && now - last < minInterval) return;

            var cam = Camera.main;
            if (cam != null && (cam.transform.position - position).sqrMagnitude > MaxDistance * MaxDistance * 2.5f) return;

            EnsureInit();
            lastPlayed[kind] = now;
            var s = pool[next++ % PoolSize];
            s.transform.position = position;
            s.pitch = Random.Range(0.92f, 1.08f);
            s.PlayOneShot(Get(kind), Volume);
        }

        /// <summary>Plays a non-positional UI / event sound.</summary>
        public static void PlayUI(SfxKind kind)
        {
            if (Application.isBatchMode) return;
            EnsureInit();
            ui.pitch = 1f;
            ui.PlayOneShot(Get(kind), Volume);
        }

        static AudioClip Get(SfxKind kind)
        {
            if (clips.TryGetValue(kind, out var c) && c != null) return c;
            c = Resources.Load<AudioClip>("Sfx/" + kind) ?? Synthesize(kind);
            clips[kind] = c;
            return c;
        }

        // ---------- synthesis ----------

        const int Rate = 22050;

        static AudioClip Synthesize(SfxKind kind)
        {
            switch (kind)
            {
                case SfxKind.Rifle:          return Make(kind, 0.18f, (t, n) => Noise(n) * Mathf.Exp(-t * 38f) * 0.8f + Sine(t, 180f) * Mathf.Exp(-t * 30f) * 0.4f);
                case SfxKind.Cannon:         return Make(kind, 0.55f, (t, n) => Noise(n) * Mathf.Exp(-t * 9f) * 0.7f + Sine(t, 70f - t * 40f) * Mathf.Exp(-t * 7f) * 0.9f);
                case SfxKind.ExplosionSmall: return Make(kind, 0.6f, (t, n) => LowPassNoise(n, 0.25f) * Mathf.Exp(-t * 6f) * 1.2f + Sine(t, 55f) * Mathf.Exp(-t * 8f) * 0.6f);
                case SfxKind.ExplosionBig:   return Make(kind, 1.3f, (t, n) => LowPassNoise(n, 0.12f) * Mathf.Exp(-t * 2.8f) * 1.5f + Sine(t, 40f - t * 8f) * Mathf.Exp(-t * 3.5f) * 0.9f);
                case SfxKind.Click:          return Make(kind, 0.06f, (t, n) => Sine(t, 900f) * Mathf.Exp(-t * 70f) * 0.5f);
                case SfxKind.BuildDone:      return Make(kind, 0.5f, (t, n) => (Sine(t, t < 0.18f ? 520f : 780f)) * Mathf.Exp(-(t % 0.18f) * 12f) * 0.5f);
                case SfxKind.Win:            return Make(kind, 1.0f, (t, n) => Sine(t, t < 0.25f ? 440f : t < 0.5f ? 554f : 659f) * Mathf.Exp(-(t % 0.25f) * 4f) * 0.5f);
                default:                     return Make(kind, 1.0f, (t, n) => Sine(t, t < 0.3f ? 330f : t < 0.6f ? 262f : 196f) * Mathf.Exp(-(t % 0.3f) * 3.5f) * 0.5f);
            }
        }

        static float Sine(float t, float freq) => Mathf.Sin(2f * Mathf.PI * freq * t);

        static System.Random rng = new(1234);
        static float Noise(float _) => (float)(rng.NextDouble() * 2.0 - 1.0);

        static float lp;
        static float LowPassNoise(float _, float k) { lp += k * (Noise(0f) - lp); return lp * 3f; }

        static AudioClip Make(SfxKind kind, float seconds, System.Func<float, float, float> sample)
        {
            int count = Mathf.CeilToInt(seconds * Rate);
            var data = new float[count];
            lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Rate;
                float fade = Mathf.Clamp01((count - i) / (Rate * 0.01f)); // avoid a click at the end
                data[i] = Mathf.Clamp(sample(t, i) * fade, -1f, 1f);
            }
            var clip = AudioClip.Create("sfx_" + kind, count, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
