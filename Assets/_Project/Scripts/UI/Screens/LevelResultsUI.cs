using Ojas.Core;
using Ojas.Systems;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Ojas.UI
{
    /// <summary>
    /// Results screen (GDD 9.1): shown a moment after the Great Diya is lit, once the colour wave has spread.
    /// Time, deaths, orbs and spirits freed, with Replay and Next. Animated in code with unscaled time:
    /// the dim fades in, the panel pops with a small overshoot, the rows slide up one after another, then
    /// the buttons pop. Update runs only while waiting or animating; all text is set once, when shown.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LevelResultsUI : MonoBehaviour
    {
        [SerializeField] private LevelManager levelManager;
        [SerializeField] private Canvas canvas;
        [SerializeField] private CanvasGroup rootGroup;
        [SerializeField] private Image dim;
        [SerializeField] private RectTransform panel;
        [SerializeField] private CanvasGroup panelGroup;

        [Header("Text")]
        [SerializeField] private Text title;
        [SerializeField] private Text subtitle;
        [SerializeField] private Text timeValue;
        [SerializeField] private Text deathsValue;
        [SerializeField] private Text orbsValue;
        [SerializeField] private Text spiritsValue;

        [Header("Rows and buttons (animated in order)")]
        [SerializeField] private RectTransform[] rows = System.Array.Empty<RectTransform>();
        [SerializeField] private CanvasGroup[] rowGroups = System.Array.Empty<CanvasGroup>();
        [SerializeField] private RectTransform buttonsRoot;
        [SerializeField] private CanvasGroup buttonsGroup;
        [SerializeField] private Button replayButton;
        [SerializeField] private Button nextButton;
        [SerializeField] private Text nextLabel;

        [Header("Flow")]
        [Tooltip("Scene loaded by Next. If it is not in the build, Next shows 'coming soon' and is disabled.")]
        [SerializeField] private string nextSceneName = "Level_02";
        [Tooltip("Seconds after the Great Diya is lit before the screen appears (lets the colour wave and the hand's burn play).")]
        [SerializeField, Min(0f)] private float showDelay = 2.4f;

        [Header("Motion")]
        [SerializeField, Range(0f, 1f)] private float dimAlpha = 0.62f;
        [SerializeField, Min(0.05f)] private float dimTime = 0.45f;
        [SerializeField, Min(0.05f)] private float panelTime = 0.5f;
        [SerializeField, Range(0.5f, 1f)] private float panelStartScale = 0.82f;
        [SerializeField, Min(0f)] private float rowStart = 0.28f;
        [SerializeField, Min(0f)] private float rowStagger = 0.09f;
        [SerializeField, Min(0.05f)] private float rowTime = 0.32f;
        [SerializeField] private float rowSlide = 28f;

        private enum State { Hidden, Waiting, Animating, Shown }

        private State state;
        private float timer;
        private Vector2[] rowHome;
        private float buttonsStart;
        private float animEnd;
        private bool valid;

        private void Awake()
        {
            valid = true;
            if (levelManager == null) { Debug.LogError($"[LevelResultsUI] '{name}': LevelManager is not assigned.", this); valid = false; }
            if (canvas == null || rootGroup == null || panel == null || panelGroup == null || dim == null)
            { Debug.LogError($"[LevelResultsUI] '{name}': Canvas, Root Group, Dim, Panel or Panel Group is not assigned.", this); valid = false; }
            if (timeValue == null || deathsValue == null || orbsValue == null || spiritsValue == null)
            { Debug.LogError($"[LevelResultsUI] '{name}': a stat Text is not assigned.", this); valid = false; }
            if (replayButton == null || nextButton == null || buttonsRoot == null || buttonsGroup == null)
            { Debug.LogError($"[LevelResultsUI] '{name}': Replay/Next buttons or their root are not assigned.", this); valid = false; }
            if (rows.Length != rowGroups.Length) { Debug.LogError($"[LevelResultsUI] '{name}': Rows and Row Groups must match.", this); valid = false; }

            rowHome = new Vector2[rows.Length];
            for (int i = 0; i < rows.Length; i++) if (rows[i] != null) rowHome[i] = rows[i].anchoredPosition;
            buttonsStart = rowStart + rows.Length * rowStagger + 0.05f;
            animEnd = Mathf.Max(panelTime, buttonsStart + panelTime);

            if (valid)
            {
                replayButton.onClick.AddListener(OnReplay);
                nextButton.onClick.AddListener(OnNext);
                Hide();
            }
            GameEvents.LevelCompleted += OnLevelCompleted;
            enabled = false;
        }

        private void OnDestroy()
        {
            GameEvents.LevelCompleted -= OnLevelCompleted;
            if (replayButton != null) replayButton.onClick.RemoveListener(OnReplay);
            if (nextButton != null) nextButton.onClick.RemoveListener(OnNext);
        }

        private void Hide()
        {
            state = State.Hidden;
            rootGroup.alpha = 0f;
            rootGroup.blocksRaycasts = false;
            rootGroup.interactable = false;
            canvas.enabled = false; // no canvas cost while playing
        }

        private void OnLevelCompleted()
        {
            if (!valid || state != State.Hidden) return;
            state = State.Waiting;
            timer = 0f;
            enabled = true;
        }

        private void Update()
        {
            timer += Time.unscaledDeltaTime;
            if (state == State.Waiting)
            {
                if (timer >= showDelay) Show();
                return;
            }
            if (state != State.Animating) { enabled = false; return; }

            float t = timer;
            SetDim(EaseOutCubic(Mathf.Clamp01(t / dimTime)));

            float p = Mathf.Clamp01(t / panelTime);
            panelGroup.alpha = EaseOutCubic(Mathf.Clamp01(p * 1.6f));
            float s = Mathf.LerpUnclamped(panelStartScale, 1f, EaseOutBack(p));
            panel.localScale = new Vector3(s, s, 1f);

            for (int i = 0; i < rows.Length; i++)
            {
                if (rows[i] == null) continue;
                float r = Mathf.Clamp01((t - rowStart - i * rowStagger) / rowTime);
                float e = EaseOutCubic(r);
                rowGroups[i].alpha = e;
                rows[i].anchoredPosition = rowHome[i] + new Vector2(0f, -rowSlide * (1f - e));
            }

            float b = Mathf.Clamp01((t - buttonsStart) / panelTime);
            buttonsGroup.alpha = EaseOutCubic(Mathf.Clamp01(b * 1.6f));
            float bs = Mathf.LerpUnclamped(0.8f, 1f, EaseOutBack(b));
            buttonsRoot.localScale = new Vector3(bs, bs, 1f);

            if (t >= animEnd)
            {
                state = State.Shown;
                rootGroup.interactable = true;
                enabled = false;
            }
        }

        private void Show()
        {
            state = State.Animating;
            timer = 0f;

            // Text is built once here (not per frame).
            int seconds = Mathf.FloorToInt(levelManager.ElapsedTime);
            timeValue.text = string.Format("{0}:{1:00}", seconds / 60, seconds % 60);
            deathsValue.text = levelManager.Deaths.ToString();
            orbsValue.text = levelManager.TotalOrbs > 0
                ? string.Format("{0} / {1}", levelManager.OrbsCollected, levelManager.TotalOrbs)
                : levelManager.OrbsCollected.ToString();
            spiritsValue.text = string.Format("{0} / {1}", levelManager.SpiritsFreed, levelManager.TotalSpirits);
            if (title != null) title.text = levelManager.LevelTitle;
            if (subtitle != null) subtitle.text = string.Format("Level {0} complete", levelManager.LevelNumber);

            bool hasNext = !string.IsNullOrEmpty(nextSceneName) && Application.CanStreamedLevelBeLoaded(nextSceneName);
            bool hasMenu = Application.CanStreamedLevelBeLoaded(ProgressSave.MainMenuScene);
            nextButton.interactable = hasNext || hasMenu; // no next level yet: Next goes back to the main menu
            if (nextLabel != null && !hasNext)
                nextLabel.text = hasMenu ? "Main Menu" : string.Format("Level {0}\ncoming soon", levelManager.LevelNumber + 1);

            canvas.enabled = true;
            rootGroup.alpha = 1f;
            rootGroup.blocksRaycasts = true;
            rootGroup.interactable = false; // until the buttons have landed
            SetDim(0f);
            panelGroup.alpha = 0f;
            panel.localScale = new Vector3(panelStartScale, panelStartScale, 1f);
            buttonsGroup.alpha = 0f;
            for (int i = 0; i < rowGroups.Length; i++) if (rowGroups[i] != null) rowGroups[i].alpha = 0f;

            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(hasNext ? nextButton.gameObject : replayButton.gameObject);
        }

        private void SetDim(float k)
        {
            Color c = dim.color;
            c.a = dimAlpha * k;
            dim.color = c;
        }

        private void OnReplay()
        {
            replayButton.interactable = false;
            nextButton.interactable = false;
            GamePause.Clear();
            Scene active = SceneManager.GetActiveScene();
            if (active.buildIndex >= 0) SceneManager.LoadScene(active.buildIndex);
            else SceneManager.LoadScene(active.name);
        }

        private void OnNext()
        {
            string target = !string.IsNullOrEmpty(nextSceneName) && Application.CanStreamedLevelBeLoaded(nextSceneName)
                ? nextSceneName : ProgressSave.MainMenuScene;
            if (!Application.CanStreamedLevelBeLoaded(target)) return;
            replayButton.interactable = false;
            nextButton.interactable = false;
            GamePause.Clear();
            SceneManager.LoadScene(target);
        }

        private static float EaseOutCubic(float t) { float u = 1f - t; return 1f - u * u * u; }

        private static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            float u = t - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }
    }
}
