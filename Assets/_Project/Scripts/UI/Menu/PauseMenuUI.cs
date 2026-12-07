using Ojas.Core;
using Ojas.Systems;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Ojas.UI.Menu
{
    /// <summary>
    /// The Pause button (top-right) and pause menu (GDD 9.1): Resume, Restart, Settings, Main Menu. Pausing freezes time
    /// (GamePause), turns off player input and lets go of held touch buttons. The game pauses by itself when the app
    /// loses focus (calls, notifications; GDD 9.3). Esc / Android back toggles it. Hidden once the level is complete.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PauseMenuUI : MonoBehaviour
    {
        [SerializeField] private Button pauseButton;
        [SerializeField] private MenuPanel pausePanel;
        [SerializeField] private Button resume;
        [SerializeField] private Button restart;
        [SerializeField] private Button settings;
        [SerializeField] private Button mainMenu;
        [SerializeField] private SettingsUI settingsScreen;
        [SerializeField] private ScreenFader fader;

        private InputReader input;
        private InputAction backAction;
        private bool levelComplete;
        private bool valid;

        private void Awake()
        {
            if (pauseButton == null || pausePanel == null || resume == null || restart == null || settings == null || mainMenu == null
                || settingsScreen == null || fader == null)
            {
                Debug.LogError($"[PauseMenuUI] '{name}': a reference is not assigned (rebuild the pause menu). Disabling.", this);
                return;
            }
            valid = true;
            pauseButton.onClick.AddListener(Pause);
            resume.onClick.AddListener(Resume);
            restart.onClick.AddListener(OnRestart);
            settings.onClick.AddListener(OnSettings);
            mainMenu.onClick.AddListener(OnMainMenu);
            GameEvents.LevelCompleted += OnLevelCompleted;

            backAction = new InputAction("Pause", InputActionType.Button);
            backAction.AddBinding("<Keyboard>/escape");
            backAction.AddBinding("<Keyboard>/p");
            backAction.AddBinding("<Gamepad>/start");
            backAction.performed += OnBackPerformed;
        }

        private void Start() => input = FindFirstObjectByType<InputReader>();

        private void OnEnable() { if (backAction != null) backAction.Enable(); }
        private void OnDisable() { if (backAction != null) backAction.Disable(); }

        private void OnDestroy()
        {
            if (!valid) return;
            pauseButton.onClick.RemoveListener(Pause);
            resume.onClick.RemoveListener(Resume);
            restart.onClick.RemoveListener(OnRestart);
            settings.onClick.RemoveListener(OnSettings);
            mainMenu.onClick.RemoveListener(OnMainMenu);
            GameEvents.LevelCompleted -= OnLevelCompleted;
            backAction.performed -= OnBackPerformed;
            backAction.Dispose();
            if (GamePause.IsPaused) GamePause.Clear(); // never leave the next scene frozen
        }

        private void OnApplicationPause(bool paused) { if (paused) Pause(); }
#if !UNITY_EDITOR
        private void OnApplicationFocus(bool focus) { if (!focus) Pause(); } // not in the Editor: clicking another window would pause
#endif

        public void Pause()
        {
            if (!valid || GamePause.IsPaused || levelComplete || fader.Busy) return;
            GamePause.Set(true);
            if (input != null) input.enabled = false;
            pausePanel.Open();
        }

        public void Resume()
        {
            if (!valid || !GamePause.IsPaused || fader.Busy) return;
            settingsScreen.Close();
            pausePanel.Close();
            GamePause.Set(false);
            if (input != null) input.enabled = true;
        }

        private void OnRestart()
        {
            if (fader.Busy) return;
            fader.LoadScene(gameObject.scene.name);
        }

        private void OnSettings() { if (!fader.Busy) settingsScreen.Open(); }

        private void OnMainMenu()
        {
            if (fader.Busy) return;
            if (Application.CanStreamedLevelBeLoaded(ProgressSave.MainMenuScene)) fader.LoadScene(ProgressSave.MainMenuScene);
            else Debug.LogError("[PauseMenuUI] The MainMenu scene is not in the build settings.", this);
        }

        private void OnLevelCompleted()
        {
            levelComplete = true;
            pauseButton.gameObject.SetActive(false); // the Results screen takes over
        }

        private void OnBackPerformed(InputAction.CallbackContext _)
        {
            if (levelComplete || fader.Busy) return;
            if (settingsScreen.IsOpen) settingsScreen.Close();
            else if (GamePause.IsPaused) Resume();
            else Pause();
        }
    }
}
