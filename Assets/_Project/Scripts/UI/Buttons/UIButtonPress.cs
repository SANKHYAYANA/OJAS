using UnityEngine;
using UnityEngine.EventSystems;

namespace Ojas.UI
{
    /// <summary>
    /// Press feedback for a UI button (GDD 9.3): shrinks on press, springs back with a small overshoot on
    /// release. Unscaled time, so it works on paused screens. Update runs only while the scale is moving.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class UIButtonPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [Tooltip("Below 1 the button sinks; above 1 it lifts (used where the art underneath must stay covered).")]
        [SerializeField, Range(0.7f, 1.15f)] private float pressedScale = 0.93f;
        [SerializeField, Min(0.01f)] private float pressTime = 0.06f;
        [SerializeField, Min(0.01f)] private float releaseTime = 0.22f;

        private RectTransform rect;
        private float from = 1f, to = 1f, timer, duration;
        private bool releasing;

        private void Awake()
        {
            rect = (RectTransform)transform;
            enabled = false;
        }

        public void OnPointerDown(PointerEventData eventData) => Go(pressedScale, pressTime, false);
        public void OnPointerUp(PointerEventData eventData) => Go(1f, releaseTime, true);
        public void OnPointerExit(PointerEventData eventData) { if (!Mathf.Approximately(to, 1f)) Go(1f, releaseTime, true); }

        private void Go(float target, float time, bool release)
        {
            from = rect.localScale.x;
            to = target;
            duration = time;
            timer = 0f;
            releasing = release;
            enabled = true;
        }

        private void Update()
        {
            timer += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(timer / duration);
            float e = releasing ? EaseOutBack(t) : 1f - (1f - t) * (1f - t);
            float s = Mathf.LerpUnclamped(from, to, e);
            rect.localScale = new Vector3(s, s, 1f);
            if (t >= 1f) enabled = false;
        }

        private static float EaseOutBack(float t)
        {
            const float c1 = 2.2f, c3 = c1 + 1f;
            float u = t - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }
    }
}
