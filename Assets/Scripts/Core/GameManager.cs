using System;
using System.Collections;
using UnityEngine;

namespace IronFront.Core
{
    /// <summary>
    /// Root singleton. Owns the high-level game state machine and the services
    /// (save, audio, quality, events) so gameplay systems never depend on UI.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public enum GameState { Boot, MainMenu, Loading, InMatch, Paused, Results }

        public GameState State { get; private set; } = GameState.Boot;

        public event Action<GameState> OnStateChanged;

        [Header("Match settings (design target: 50 fighters)")]
        public int totalFighters = 50;
        public int botCount = 49;
        public MatchMode selectedMode = MatchMode.Solo;
        public int selectedStageIndex = 0;

        public enum MatchMode { Solo, Duo, Squad }

        /// <summary>
        /// Touch is the primary input: on Android always true. In the Editor it
        /// is flipped to true by File > Simulate Touch Play, so the phone HUD
        /// (joystick + buttons) can be previewed without a device.
        /// </summary>
        public bool IsTouchDevice => Application.isMobilePlatform || TouchSimulation;

        /// <summary>Toggled by Editor/TouchSimulator or by the on-screen fallback joystick.</summary>
        public static bool TouchSimulation;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Application.targetFrameRate = 30; // Redmi Note 8 Pro target
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Debug.Log("[GameManager] Awake. Target FPS = " + Application.targetFrameRate);
        }

        void Start()
        {
            SetState(GameState.MainMenu);
        }

        public void SetState(GameState next)
        {
            if (State == next) return;
            State = next;
            Debug.Log("[GameManager] State -> " + next);
            OnStateChanged?.Invoke(next);
        }

        /// <summary>Loads the Game scene; called by the main menu Play button.</summary>
        public void StartMatch(MatchMode mode, int stageIndex = 0)
        {
            selectedMode = mode;
            selectedStageIndex = stageIndex;
            SetState(GameState.Loading);
            StartCoroutine(LoadSceneRoutine("Game", GameState.InMatch));
        }

        public void StartMatch() => StartMatch(selectedMode, selectedStageIndex);

        public void QuitToMenu()
        {
            Time.timeScale = 1f;
            GameRefs.Clear();
            SetState(GameState.Loading);
            StartCoroutine(LoadSceneRoutine("MainMenu", GameState.MainMenu));
        }

        IEnumerator LoadSceneRoutine(string sceneName, GameState arrived)
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene(sceneName);
            yield return null; // let the scene Awake/Start run
            yield return null;
            SetState(arrived);
        }

        public void Pause(bool paused)
        {
            Time.timeScale = paused ? 0f : 1f;
            SetState(paused ? GameState.Paused : GameState.InMatch);
        }
    }
}
