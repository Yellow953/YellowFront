using UnityEngine;
using UnityEngine.SceneManagement;

namespace YellowFront.Core
{
    /// <summary>
    /// The bed of sound under a match: wind, far-off fighting and, away from the snow, birds.
    /// The loops are Resources/Sfx/Ambience*.wav (see Tools/Audio/make_sfx.py); a missing one is simply silent,
    /// except the wind, which falls back to synthesised noise. Follows the effects volume.
    /// </summary>
    public class Ambience : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] float windVolume = 0.16f;

        AudioSource wind, battle, birds;
        float windLevel, battleLevel, birdLevel, fadeIn;

        void Start()
        {
            if (Application.isBatchMode) { enabled = false; return; }
            string map = SceneManager.GetActiveScene().name;
            bool snow = map.Contains("Moscow"), city = map.Contains("Berlin");

            windLevel = (snow ? 0.75f : 0.55f) * (windVolume / 0.16f);
            battleLevel = city ? 0.7f : 0.5f;
            birdLevel = snow ? 0f : city ? 0.2f : 0.55f;

            var windClip = Resources.Load<AudioClip>("Sfx/AmbienceWind");
            wind = Loop(windClip != null ? windClip : FallbackWind());
            battle = Loop(Resources.Load<AudioClip>("Sfx/AmbienceBattle"));
            if (birdLevel > 0f) birds = Loop(Resources.Load<AudioClip>("Sfx/AmbienceBirds"));
        }

        AudioSource Loop(AudioClip clip)
        {
            if (clip == null) return null;
            var s = gameObject.AddComponent<AudioSource>();
            s.clip = clip; s.volume = 0f; s.spatialBlend = 0f; s.playOnAwake = false; s.loop = true; s.priority = 32;
            s.time = Random.Range(0f, clip.length * 0.9f);
            s.Play();
            return s;
        }

        void Update()
        {
            fadeIn = Mathf.Min(1f, fadeIn + Time.unscaledDeltaTime / 3f);
            float v = fadeIn * Sfx.Volume;
            float t = Time.unscaledTime;
            if (wind != null) wind.volume = windLevel * v * (0.8f + 0.4f * Mathf.PerlinNoise(t * 0.07f, 0f));
            if (battle != null) battle.volume = battleLevel * v * (0.6f + 0.8f * Mathf.PerlinNoise(t * 0.03f, 7f));
            if (birds != null) birds.volume = birdLevel * v;
        }

        static AudioClip FallbackWind()
        {
            const int rate = 22050;
            var rng = new System.Random(5);
            var data = new float[rate * 6];
            float low = 0f, lower = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                low += 0.05f * ((float)(rng.NextDouble() * 2 - 1) - low);
                lower += 0.01f * (low - lower);
                data[i] = Mathf.Clamp(lower * 2f, -1f, 1f);
            }
            // cross-fade the tail into the head so the loop is seamless
            int fade = rate / 2;
            for (int i = 0; i < fade; i++)
                data[i] = Mathf.Lerp(data[data.Length - fade + i], data[i], i / (float)fade);
            var trimmed = new float[data.Length - fade];
            System.Array.Copy(data, trimmed, trimmed.Length);
            var clip = AudioClip.Create("wind", trimmed.Length, 1, rate, false);
            clip.SetData(trimmed, 0);
            return clip;
        }
    }
}
