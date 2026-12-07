using Ojas.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ojas.UI.Menu
{
    /// <summary>
    /// Full-screen black fade for menu scene changes: fades in from black when the scene starts, and fades to black
    /// before loading another scene (time and audio are unpaused first). Unscaled time; Update only while fading.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ScreenFader : MonoBehaviour
    {
        [Tooltip("CanvasGroup on a full-screen black Image (blocks touches while fading out).")]
        [SerializeField] private CanvasGroup group;
        [Tooltip("The fader's own canvas: switched off while fully clear.")]
        [SerializeField] private Canvas canvas;
        [SerializeField] private bool fadeInOnStart = true;
        [SerializeField, Min(0.05f)] private float fadeInTime = 0.55f;
        [SerializeField, Min(0.05f)] private float fadeOutTime = 0.3f;

        private enum Mode { Idle, In, Out, Loading }
        private Mode mode;
        private float startTime, fromAlpha;
        private string pendingScene;

        /// <summary>True once a scene load has started (buttons should ignore further presses).</summary>
        public bool Busy => mode == Mode.Out || mode == Mode.Loading;

        private void Awake()
        {
            if (group == null) { Debug.LogError($"[ScreenFader] '{name}': Group is not assigned. Disabling.", this); enabled = false; return; }
            group.interactable = false;
            if (fadeInOnStart)
            {
                group.alpha = 1f;
                group.blocksRaycasts = false;
                mode = Mode.In;
                startTime = -1f; // starts on the first frame (a long scene load doesn't eat the fade)
            }
            else
            {
                group.alpha = 0f;
                group.blocksRaycasts = false;
                if (canvas != null) canvas.enabled = false;
                enabled = false;
            }
        }

        public void LoadScene(string sceneName)
        {
            if (group == null || Busy) return;
            if (!Application.CanStreamedLevelBeLoaded(sceneName)) { Debug.LogError("[ScreenFader] Scene is not in the build: " + sceneName, this); return; }
            pendingScene = sceneName;
            if (canvas != null) canvas.enabled = true;
            mode = Mode.Out;
            startTime = Time.unscaledTime;
            fromAlpha = group.alpha;
            group.blocksRaycasts = true;
            enabled = true;
        }

        private void Update()
        {
            if (startTime < 0f) startTime = Time.unscaledTime;
            if (mode == Mode.In)
            {
                float t = Mathf.Clamp01((Time.unscaledTime - startTime) / fadeInTime);
                group.alpha = 1f - t * t * (3f - 2f * t);
                if (t >= 1f) { group.alpha = 0f; mode = Mode.Idle; enabled = false; if (canvas != null) canvas.enabled = false; }
            }
            else if (mode == Mode.Out)
            {
                float t = Mathf.Clamp01((Time.unscaledTime - startTime) / fadeOutTime);
                group.alpha = Mathf.Lerp(fromAlpha, 1f, t * t * (3f - 2f * t));
                if (t >= 1f)
                {
                    mode = Mode.Loading;
                    enabled = false;
                    GamePause.Clear();
                    SceneManager.LoadSceneAsync(pendingScene);
                }
            }
        }
    }
}
