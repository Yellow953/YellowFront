using UnityEngine;

namespace YellowFront.Core
{
    /// <summary>Wind over the battlefield and the mutter of far-off guns, synthesised like the other placeholder sounds.</summary>
    public class Ambience : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] float windVolume = 0.16f;

        AudioSource wind, guns;
        AudioClip boom;
        float nextBoom;

        void Start()
        {
            if (Application.isBatchMode) { enabled = false; return; }
            wind = Source(Wind(), windVolume);
            wind.loop = true;
            wind.Play();
            boom = Boom();
            guns = Source(null, 0.3f);
            nextBoom = Time.time + 3f;
        }

        AudioSource Source(AudioClip clip, float volume)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.clip = clip; s.volume = volume; s.spatialBlend = 0f; s.playOnAwake = false;
            return s;
        }

        void Update()
        {
            wind.volume = windVolume * (0.75f + 0.5f * Mathf.PerlinNoise(Time.time * 0.15f, 0f));
            if (Time.time < nextBoom) return;
            nextBoom = Time.time + Random.Range(1.5f, 9f);
            guns.pitch = Random.Range(0.6f, 1.1f);
            guns.panStereo = Random.Range(-0.8f, 0.8f);
            guns.PlayOneShot(boom, Random.Range(0.25f, 0.9f));
        }

        const int Rate = 22050;

        static AudioClip Wind()
        {
            var rng = new System.Random(5);
            var data = new float[Rate * 6];
            float low = 0f, lower = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                low += 0.05f * ((float)(rng.NextDouble() * 2 - 1) - low);
                lower += 0.01f * (low - lower);
                data[i] = Mathf.Clamp(lower * 7f, -1f, 1f);
            }
            // cross-fade the tail into the head so the loop is seamless
            int fade = Rate / 2;
            for (int i = 0; i < fade; i++)
                data[i] = Mathf.Lerp(data[data.Length - fade + i], data[i], i / (float)fade);
            var clip = AudioClip.Create("wind", data.Length - fade, 1, Rate, false);
            var trimmed = new float[data.Length - fade];
            System.Array.Copy(data, trimmed, trimmed.Length);
            clip.SetData(trimmed, 0);
            return clip;
        }

        static AudioClip Boom()
        {
            var rng = new System.Random(9);
            var data = new float[Rate * 2];
            float low = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)Rate;
                low += 0.03f * ((float)(rng.NextDouble() * 2 - 1) - low);
                data[i] = Mathf.Clamp(low * 5f * Mathf.Exp(-t * 2.4f) * Mathf.Clamp01(t * 25f) * Mathf.Clamp01((2f - t) * 4f), -1f, 1f);
            }
            var clip = AudioClip.Create("distantguns", data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
