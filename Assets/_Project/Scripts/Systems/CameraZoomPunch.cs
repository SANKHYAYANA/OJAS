using Unity.Cinemachine;
using UnityEngine;

namespace Ojas.Systems
{
    /// <summary>
    /// A quick zoom "punch" on the follow camera (dash, big hits): the orthographic size dips by a fraction and eases
    /// back with a small overshoot. Respects the screen-shake setting. Update runs only while a punch is playing.
    /// Put it on the CinemachineCamera. The resting size is read once, so a level can still set its own size.
    /// </summary>
    [RequireComponent(typeof(CinemachineCamera))]
    [DisallowMultipleComponent]
    public sealed class CameraZoomPunch : MonoBehaviour
    {
        public static CameraZoomPunch Instance { get; private set; }

        [SerializeField, Min(0.01f)] private float duration = 0.28f;

        private CinemachineCamera cam;
        private float restSize;
        private float amount;
        private float start;

        private void Awake()
        {
            cam = GetComponent<CinemachineCamera>();
            restSize = cam.Lens.OrthographicSize;
            Instance = this;
            enabled = false;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Zooms in by a fraction of the view (0.03 = 3%) and eases back.</summary>
        public static void Punch(float fraction)
        {
            if (Instance == null || !CameraShake.Enabled || fraction <= 0f) return;
            Instance.amount = fraction;
            Instance.start = Time.unscaledTime;
            Instance.enabled = true;
        }

        private void Update()
        {
            float t = (Time.unscaledTime - start) / duration;
            float k;
            if (t >= 1f) { k = 0f; enabled = false; }
            else
            {
                // In fast (first 20%), then back out with an ease-out-back.
                k = t < 0.2f ? Mathf.Sin(t / 0.2f * Mathf.PI * 0.5f) : 1f - EaseOutBack((t - 0.2f) / 0.8f);
            }
            LensSettings lens = cam.Lens;
            lens.OrthographicSize = restSize * (1f - amount * k);
            cam.Lens = lens;
        }

        private static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float u = t - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }
    }
}
