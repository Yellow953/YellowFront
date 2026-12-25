using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace YellowFront.Core
{
    /// <summary>
    /// Menu music (main menu and skirmish setup only; matches have none). Creates itself and survives scene loads. Clips
    /// are Resources/Music/Menu*. See Resources/Music/CREDITS.txt.
    /// </summary>
    public class Music : MonoBehaviour
    {
        const string VolumeKey = "vol.music";
        const float FadeSeconds = 2.5f;

        static float volume = -1f;

        /// <summary>The player's music volume (0..1), kept in PlayerPrefs.</summary>
        public static float Volume
        {
            get { if (volume < 0f) volume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, 0.6f)); return volume; }
            set
            {
                volume = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(VolumeKey, volume);
            }
        }

        AudioSource source;
        AudioClip[] tracks;
        float fade, target;
        int track;

        static Music instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { instance = null; volume = -1f; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (Application.isBatchMode || instance != null) return;
            var go = new GameObject("Music");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<Music>();
        }

        void Awake()
        {
            tracks = Array.FindAll(Resources.LoadAll<AudioClip>("Music"), c => c.name.StartsWith("Menu"));
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.priority = 0;
            source.volume = 0f;
            source.ignoreListenerPause = true;
            SceneManager.sceneLoaded += OnScene;
            Enter(SceneManager.GetActiveScene());
        }

        void OnDestroy() => SceneManager.sceneLoaded -= OnScene;

        void OnScene(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single) Enter(scene);
        }

        void Enter(Scene scene)
        {
            target = scene.name.StartsWith("Skirmish") || tracks.Length == 0 ? 0f : 1f;
            if (target <= 0f || source.isPlaying) return;
            source.clip = tracks[track++ % tracks.Length];
            source.time = 0f;
            source.Play();
        }

        void Update()
        {
            fade = Mathf.MoveTowards(fade, target, Mathf.Min(Time.unscaledDeltaTime, 0.1f) / FadeSeconds);
            source.volume = fade * Volume;
            if (fade <= 0f && target <= 0f && source.isPlaying) source.Stop();
        }
    }
}
