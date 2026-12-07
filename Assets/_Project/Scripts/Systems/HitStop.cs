using UnityEngine;

namespace Ojas.Systems
{
    /// <summary>
    /// Freezes time for a few hundredths of a second when a hit lands, so hits feel heavy (GDD 5.12).
    /// One per scene. Uses unscaled time so it always ends.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HitStop : MonoBehaviour
    {
        public static HitStop Instance { get; private set; }

        private float remaining;
        private bool active;

        /// <summary>Freezes time for this many real seconds. Overlapping calls keep the longest one.</summary>
        public static void Trigger(float duration)
        {
            if (Instance == null || duration <= 0f) return;
            Instance.Begin(duration);
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogError($"[HitStop] A second HitStop on '{name}' was disabled. Keep one per scene.", this);
                enabled = false;
                return;
            }
            Instance = this;
        }

        private void Begin(float duration)
        {
            if (Ojas.Core.GamePause.IsPaused || (Time.timeScale <= 0f && !active)) return; // paused by something else: don't fight it
            remaining = Mathf.Max(remaining, duration);
            active = true;
            Time.timeScale = 0f;
        }

        private void Update()
        {
            if (!active) return;
            remaining -= Time.unscaledDeltaTime;
            if (remaining <= 0f) End();
        }

        private void End()
        {
            active = false;
            remaining = 0f;
            Time.timeScale = Ojas.Core.GamePause.IsPaused ? 0f : 1f; // never unpause the pause menu
        }

        private void OnDisable()
        {
            if (active) End();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
