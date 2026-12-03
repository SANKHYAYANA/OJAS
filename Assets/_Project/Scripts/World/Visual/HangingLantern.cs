using Ojas.Systems;
using UnityEngine;

namespace Ojas.World.Visual
{
    /// <summary>
    /// Hanging lantern (GDD 10.6): sways gently; lights up with a small flare when Ojas comes near and
    /// stays lit. Glow is a sprite (no Light2D) to keep the light budget. The per-frame work is one rotation.
    /// </summary>
    [RequireComponent(typeof(CircleCollider2D))]
    [DisallowMultipleComponent]
    public sealed class HangingLantern : MonoBehaviour
    {
        [Tooltip("The lantern body (rotates to sway).")]
        [SerializeField] private Transform swingRoot;
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private SpriteRenderer glow;
        [SerializeField] private Color unlitColor = new Color(0.17f, 0.17f, 0.19f, 1f);
        [SerializeField] private Color litColor = new Color(1f, 0.72f, 0.38f, 1f);
        [SerializeField, Range(0f, 1f)] private float glowAlpha = 0.55f;
        [SerializeField, Min(0.01f)] private float lightUpTime = 0.4f;
        [SerializeField, Min(0f)] private float swayDegrees = 4f;

        private CircleCollider2D trigger;
        private bool lit;
        private float litTimer;
        private float phase;

        private void Awake()
        {
            trigger = GetComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            if (swingRoot == null || body == null || glow == null)
            {
                Debug.LogError($"[HangingLantern] '{name}': Swing Root, Body or Glow is not assigned. Disabling.", this);
                enabled = false;
                return;
            }
            phase = transform.position.x * 1.7f; // neighbours sway out of step
            body.color = unlitColor;
            SetGlow(0f, 1f);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (lit || !other.CompareTag("Player")) return;
            lit = true;
            litTimer = 0f;
            trigger.enabled = false;
            AudioManager.PlayAt(GameSound.LanternLight, transform.position);
        }

        private void Update()
        {
            float now = Time.time;
            if (swingRoot != null) swingRoot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(now * 1.3f + phase) * swayDegrees);
            if (!lit || litTimer >= lightUpTime) return;

            litTimer += Time.deltaTime;
            float t = Mathf.Clamp01(litTimer / lightUpTime);
            body.color = Color.Lerp(unlitColor, litColor, t);
            // Flare: overshoot, then settle.
            float flare = 1f + 0.6f * Mathf.Sin(t * Mathf.PI);
            SetGlow(t, flare);
        }

        private void SetGlow(float amount, float scale)
        {
            Color c = glow.color;
            c.a = glowAlpha * amount;
            glow.color = c;
            glow.transform.localScale = Vector3.one * scale;
        }
    }
}
