using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Ojas.UI.Menu
{
    /// <summary>
    /// A menu screen that opens over the main menu or the game (Levels, Settings, Credits, Pause): fades in while its box
    /// eases up from 94 % with a small overshoot; fades out quickly on close. Unscaled time (works while paused).
    /// Update runs only while animating.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MenuPanel : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [Tooltip("This screen's own canvas: switched off while hidden so it costs nothing to draw.")]
        [SerializeField] private Canvas canvas;
        [Tooltip("The box that scales in (the dim background only fades).")]
        [SerializeField] private RectTransform box;
        [Tooltip("Selected when opened (keyboard / gamepad navigation).")]
        [SerializeField] private Selectable firstSelected;
        [SerializeField, Min(0.05f)] private float showTime = 0.28f;
        [SerializeField, Min(0.05f)] private float hideTime = 0.16f;

        public bool IsOpen { get; private set; }
        public event Action Opened;
        public event Action Closed;

        private float startTime;
        private bool showing;
        private bool valid;

        private void Awake()
        {
            if (group == null || box == null)
            {
                Debug.LogError($"[MenuPanel] '{name}': Group or Box is not assigned. Disabling.", this);
                enabled = false;
                return;
            }
            valid = true;
            group.alpha = 0f;
            group.interactable = false;
            if (canvas != null) canvas.enabled = false;
            group.blocksRaycasts = false;
            enabled = false;
        }

        public void Open()
        {
            if (!valid || IsOpen) return;
            IsOpen = true;
            showing = true;
            startTime = Time.unscaledTime;
            if (canvas != null) canvas.enabled = true;
            group.interactable = true;
            group.blocksRaycasts = true;
            enabled = true;
            if (firstSelected != null && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(firstSelected.gameObject);
            Opened?.Invoke();
        }

        public void Close()
        {
            if (!valid || !IsOpen) return;
            IsOpen = false;
            showing = false;
            startTime = Time.unscaledTime;
            group.interactable = false;
            group.blocksRaycasts = false;
            enabled = true;
            Closed?.Invoke();
        }

        private void Update()
        {
            float t = Mathf.Clamp01((Time.unscaledTime - startTime) / (showing ? showTime : hideTime));
            float alpha, scale;
            if (showing)
            {
                float u = 1f - t;
                alpha = 1f - u * u * u;
                const float c1 = 1.7f, c3 = c1 + 1f; // ease-out-back
                float v = t - 1f;
                scale = Mathf.LerpUnclamped(0.94f, 1f, 1f + c3 * v * v * v + c1 * v * v);
            }
            else
            {
                alpha = 1f - t * t;
                scale = Mathf.Lerp(1f, 0.97f, t);
            }
            group.alpha = alpha;
            box.localScale = new Vector3(scale, scale, 1f);
            if (t >= 1f)
            {
                enabled = false;
                if (!showing && canvas != null) canvas.enabled = false;
            }
        }
    }
}
