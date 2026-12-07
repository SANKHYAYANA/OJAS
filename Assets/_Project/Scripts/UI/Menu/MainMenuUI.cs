using Ojas.Core;
using Ojas.Systems;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Ojas.UI.Menu
{
    /// <summary>
    /// Main menu (GDD 9.1): Play starts the first unfinished level, Continue goes back to the last level played (dimmed on
    /// a fresh install), Levels / Settings / Credits open their screens, Exit quits. Back (Esc / Android back) closes the
    /// open screen. Starts the music and fades in from black.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MainMenuUI : MonoBehaviour
    {
        [SerializeField] private LevelCatalog catalog;
        [SerializeField] private ScreenFader fader;
        [Header("Buttons (over the painted ones)")]
        [SerializeField] private Button play;
        [SerializeField] private Button continueButton;
        [Tooltip("The Continue art: darkened when there is nothing to continue.")]
        [SerializeField] private Graphic continueArt;
        [SerializeField] private Button levels;
        [SerializeField] private Button settings;
        [SerializeField] private Button credits;
        [SerializeField] private Button exit;
        [Header("Screens")]
        [SerializeField] private LevelSelectUI levelSelect;
        [SerializeField] private SettingsUI settingsScreen;
        [SerializeField] private MenuPanel creditsPanel;
        [SerializeField] private Button creditsBack;

        private static readonly Color Dimmed = new Color(0.42f, 0.42f, 0.42f, 1f);
        private InputAction backAction;
        private bool valid;

        private void Awake()
        {
            if (catalog == null || fader == null || play == null || continueButton == null || levels == null || settings == null
                || credits == null || exit == null || levelSelect == null || settingsScreen == null || creditsPanel == null || creditsBack == null)
            {
                Debug.LogError($"[MainMenuUI] '{name}': a reference is not assigned (rebuild the menu). Disabling.", this);
                return;
            }
            valid = true;
            play.onClick.AddListener(OnPlay);
            continueButton.onClick.AddListener(OnContinue);
            levels.onClick.AddListener(OnLevels);
            settings.onClick.AddListener(OnSettings);
            credits.onClick.AddListener(OnCredits);
            exit.onClick.AddListener(OnExit);
            creditsBack.onClick.AddListener(OnCreditsBack);

            backAction = new InputAction("Back", InputActionType.Button);
            backAction.AddBinding("<Keyboard>/escape");
            backAction.AddBinding("<Gamepad>/buttonEast");
            backAction.performed += OnBackPerformed;
        }

        private void OnEnable() { if (backAction != null) backAction.Enable(); }
        private void OnDisable() { if (backAction != null) backAction.Disable(); }

        private void OnDestroy()
        {
            if (!valid) return;
            play.onClick.RemoveListener(OnPlay);
            continueButton.onClick.RemoveListener(OnContinue);
            levels.onClick.RemoveListener(OnLevels);
            settings.onClick.RemoveListener(OnSettings);
            credits.onClick.RemoveListener(OnCredits);
            exit.onClick.RemoveListener(OnExit);
            creditsBack.onClick.RemoveListener(OnCreditsBack);
            backAction.performed -= OnBackPerformed;
            backAction.Dispose();
        }

        private void Start()
        {
            GamePause.Clear();
            if (QualityManager.Instance == null) Application.targetFrameRate = 60; // the menu has no QualityManager
            if (!valid) return;
            string last = ProgressSave.LastScene;
            bool canContinue = !string.IsNullOrEmpty(last) && Application.CanStreamedLevelBeLoaded(last);
            continueButton.interactable = canContinue;
            if (continueArt != null) continueArt.color = canContinue ? Color.white : Dimmed;
            if (AudioManager.Instance != null) AudioManager.Instance.PlayLevelMusic();
        }

        private bool AnyScreenOpen => levelSelect.IsOpen || settingsScreen.IsOpen || creditsPanel.IsOpen;

        private void OnPlay()
        {
            if (fader.Busy || AnyScreenOpen) return;
            string scene = catalog.FirstUnfinishedScene();
            if (!string.IsNullOrEmpty(scene)) fader.LoadScene(scene);
        }

        private void OnContinue()
        {
            if (fader.Busy || AnyScreenOpen) return;
            string last = ProgressSave.LastScene;
            if (!string.IsNullOrEmpty(last)) fader.LoadScene(last);
        }

        private void OnLevels() { if (!fader.Busy && !AnyScreenOpen) levelSelect.Open(); }
        private void OnSettings() { if (!fader.Busy && !AnyScreenOpen) settingsScreen.Open(); }
        private void OnCredits() { if (!fader.Busy && !AnyScreenOpen) creditsPanel.Open(); }
        private void OnCreditsBack() => creditsPanel.Close();

        private void OnExit()
        {
            if (fader.Busy) return;
            PlayerPrefs.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void OnBackPerformed(InputAction.CallbackContext _)
        {
            if (settingsScreen.IsOpen) settingsScreen.Close();
            else if (levelSelect.IsOpen) levelSelect.Close();
            else if (creditsPanel.IsOpen) creditsPanel.Close();
        }
    }
}
