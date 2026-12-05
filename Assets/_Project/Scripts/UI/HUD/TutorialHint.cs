using Ojas.Core;
using UnityEngine;

namespace Ojas.UI
{
    /// <summary>
    /// A small glowing hint in the world (GDD 9.2): fades in when Ojas comes near, fades out when he leaves,
    /// and goes away for good once the player has done the action (or has walked past it, for the move hint).
    /// Update runs only while fading.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    [DisallowMultipleComponent]
    public sealed class TutorialHint : MonoBehaviour
    {
        public enum Dismiss { WhenPassed, WhenSpiritFreed }

        [SerializeField] private TextMesh text;
        [Tooltip("Text shown instead on phones and tablets (touch controls). Empty = same text everywhere.")]
        [SerializeField, TextArea] private string touchText;
        [Tooltip("Optional soft glow behind the text.")]
        [SerializeField] private SpriteRenderer glow;
        [SerializeField] private Dismiss dismiss = Dismiss.WhenPassed;
        [SerializeField, Min(0.05f)] private float fadeInTime = 0.45f;
        [SerializeField, Min(0.05f)] private float fadeOutTime = 0.6f;
        [Tooltip("Gentle bob of the text, in units (secondary motion while shown).")]
        [SerializeField, Min(0f)] private float bob = 0.08f;

        /// <summary>Touch wording for a keyboard hint (used by the level builders). Empty = keep the same text.</summary>
        public static string TouchTextFor(string keyboardText)
        {
            if (keyboardText == null) return string.Empty;
            if (keyboardText.StartsWith("A / D")) return "LEFT / RIGHT   move\nJUMP   jump  (hold for higher)";
            if (keyboardText.StartsWith("J   Light Strike")) return "STRIKE   Light Strike\nbreak the cage, free the spirit";
            if (keyboardText.Contains("(or J   Light Strike)")) return keyboardText.Replace("(or J   Light Strike)", "(or STRIKE)");
            return string.Empty;
        }

        private MeshRenderer textRenderer;
        private float textAlpha, glowAlpha;
        private float value, target;
        private bool done;
        private Vector3 textHome;

        private void Awake()
        {
            GetComponent<Collider2D>().isTrigger = true;
            if (text == null) { Debug.LogError($"[TutorialHint] '{name}': Text is not assigned. Disabling.", this); done = true; enabled = false; return; }
            if (Application.isMobilePlatform && !string.IsNullOrEmpty(touchText)) text.text = touchText; // once, at load
            textRenderer = text.GetComponent<MeshRenderer>();
            textAlpha = text.color.a;
            textHome = text.transform.localPosition;
            if (glow != null) glowAlpha = glow.color.a;
            Apply(0f);
            enabled = false;
            if (dismiss == Dismiss.WhenSpiritFreed) GameEvents.SpiritFreed += OnSpiritFreed;
        }

        // Subscribed for the object's whole life: enabled only toggles the fade Update.
        private void OnDestroy() => GameEvents.SpiritFreed -= OnSpiritFreed;

        private void OnSpiritFreed() => FadeTo(0f, true);

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!done && other.CompareTag("Player")) FadeTo(1f, false);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (done || !other.CompareTag("Player")) return;
            FadeTo(0f, dismiss == Dismiss.WhenPassed && other.transform.position.x > transform.position.x);
        }

        private void FadeTo(float to, bool finish)
        {
            if (done) return;
            done = finish;
            target = to;
            enabled = true;
        }

        private void Update()
        {
            float step = Time.deltaTime / (target > value ? fadeInTime : fadeOutTime);
            value = Mathf.MoveTowards(value, target, step);
            Apply(value * value * (3f - 2f * value)); // smoothstep
            if (Mathf.Approximately(value, target) && (value <= 0f || bob <= 0f)) enabled = false;
        }

        private void Apply(float k)
        {
            bool visible = k > 0.001f; // hidden hints cost no draw call
            if (textRenderer != null && textRenderer.enabled != visible) textRenderer.enabled = visible;
            if (glow != null && glow.enabled != visible) glow.enabled = visible;
            Color c = text.color; c.a = textAlpha * k; text.color = c;
            text.transform.localPosition = textHome + new Vector3(0f, bob * Mathf.Sin(Time.time * 2.2f) + (1f - k) * -0.25f, 0f);
            if (glow != null) { Color g = glow.color; g.a = glowAlpha * k; glow.color = g; }
        }
    }
}
