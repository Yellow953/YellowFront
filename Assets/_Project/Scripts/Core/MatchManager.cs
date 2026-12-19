using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using YellowFront.Buildings;

namespace YellowFront.Core
{
    /// <summary>
    /// Match state: a team is defeated when its HQ is destroyed. Handles pause, restart and returning to the menu.
    /// </summary>
    public class MatchManager : MonoBehaviour
    {
        public enum State { Playing, Won, Lost }

        public static MatchManager Instance { get; private set; }
        /// <summary>Frame in which something consumed an Esc press (cancel placement etc.), so Esc does not also pause.</summary>
        public static int EscConsumedFrame = -1;

        public State Current { get; private set; } = State.Playing;
        public bool Paused { get; private set; }
        public float Elapsed { get; private set; }

        [SerializeField] int teamCount = 2;
        bool[] hqSeen;
        float nextCheck;

        void Awake()
        {
            Instance = this;
            Time.timeScale = 1f;
            hqSeen = new bool[teamCount];
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Time.timeScale = 1f;
        }

        void Update()
        {
            if (Current != State.Playing) return;
            Elapsed += Time.deltaTime;
            if (Time.time < nextCheck) return;
            nextCheck = Time.time + 0.5f;

            var alive = new bool[teamCount];
            foreach (var b in Building.All)
                if (b.Data.isHQ && b.Team < teamCount) alive[b.Team] = true;
            for (int t = 0; t < teamCount; t++) if (alive[t]) hqSeen[t] = true;

            int player = GameContext.Instance.PlayerTeam;
            bool playerLost = hqSeen[player] && !alive[player];
            bool enemyLost = false;
            for (int t = 0; t < teamCount; t++)
                if (t != player && hqSeen[t] && !alive[t]) enemyLost = true;

            if (playerLost) End(State.Lost);
            else if (enemyLost) End(State.Won);
        }

        void LateUpdate()
        {
            // LateUpdate so placement / attack-move cancel (also Esc) can claim the key first.
            var kb = Keyboard.current;
            if (kb == null || Current != State.Playing) return;
            bool esc = kb.escapeKey.wasPressedThisFrame && EscConsumedFrame != Time.frameCount;
            if (esc || Keybindings.Pressed(Cmd.Pause)) SetPaused(!Paused);
            else if (Keybindings.Pressed(Cmd.Menu)) SetPaused(true);
        }

        void End(State result)
        {
            Current = result;
            Sfx.PlayUI(result == State.Won ? SfxKind.Win : SfxKind.Lose);
            Paused = false;
            Time.timeScale = 0f;
        }

        public void SetPaused(bool paused)
        {
            if (Current != State.Playing) return;
            Paused = paused;
            Time.timeScale = paused ? 0f : 1f;
        }

        public void Restart()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void ToMenu()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("MainMenu");
        }
    }
}
