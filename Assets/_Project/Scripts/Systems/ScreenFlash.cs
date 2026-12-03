using UnityEngine;

namespace Ojas.Systems
{
    /// <summary>
    /// A short full-screen glow (Surya Shard pickup). A sprite in front of the camera that fades out with an
    /// ease; runs Update only while a flash is on screen. Values in VfxConfig.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    [DisallowMultipleComponent]
    public sealed class ScreenFlash : MonoBehaviour
    {
        [SerializeField] private VfxConfig config;

        private static ScreenFlash instance;
        private SpriteRenderer sprite;
        private float timer;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => instance = null;

        private void Awake()
        {
            sprite = GetComponent<SpriteRenderer>();
            if (config == null) { Debug.LogError($"[ScreenFlash] '{name}': VfxConfig is not assigned. Disabling.", this); enabled = false; return; }
            instance = this;
            sprite.enabled = false;
            enabled = false;
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        /// <summary>Flashes the screen once (does nothing if there is no ScreenFlash in the scene).</summary>
        public static void Flash()
        {
            if (instance == null || instance.config == null) return;
            instance.timer = 0f;
            instance.sprite.enabled = true;
            instance.enabled = true;
            instance.Apply(1f);
        }

        private void Update()
        {
            timer += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(timer / config.flashTime);
            Apply(1f - t * t * (3f - 2f * t)); // eased fade
            if (t >= 1f)
            {
                sprite.enabled = false;
                enabled = false;
            }
        }

        private void Apply(float amount)
        {
            Color c = config.flashColor;
            c.a = config.flashAlpha * amount;
            sprite.color = c;
        }
    }
}
