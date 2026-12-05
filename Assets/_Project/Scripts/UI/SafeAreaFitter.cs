using UnityEngine;

namespace Ojas.UI
{
    /// <summary>
    /// Fits this RectTransform (a full-screen child of a Screen Space canvas) to the device's safe area, so buttons
    /// and HUD never sit under a camera notch, punch hole or rounded corner. The game itself still draws edge to edge.
    /// Re-checks twice a second (turning the phone over swaps which side the notch is on); the check is a rect
    /// compare, no allocations.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    [DisallowMultipleComponent]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        private const float CheckInterval = 0.5f;

        private RectTransform rt;
        private Rect applied;
        private Vector2Int appliedScreen;
        private float nextCheck;

        private void Awake()
        {
            rt = (RectTransform)transform;
            Apply();
        }

        private void Update()
        {
            float now = Time.unscaledTime;
            if (now < nextCheck) return;
            nextCheck = now + CheckInterval;
            if (Screen.safeArea != applied || Screen.width != appliedScreen.x || Screen.height != appliedScreen.y) Apply();
        }

        private void Apply()
        {
            Rect safe = Screen.safeArea;
            int w = Screen.width, h = Screen.height;
            applied = safe;
            appliedScreen = new Vector2Int(w, h);
            if (w <= 0 || h <= 0) return;
            rt.anchorMin = new Vector2(safe.xMin / w, safe.yMin / h);
            rt.anchorMax = new Vector2(safe.xMax / w, safe.yMax / h);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
