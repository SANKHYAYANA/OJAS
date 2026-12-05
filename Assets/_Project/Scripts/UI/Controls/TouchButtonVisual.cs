using UnityEngine;
using UnityEngine.UI;

namespace Ojas.UI.Controls
{
    /// <summary>
    /// Press / held / release animation for one touch button (gold on black, GDD art style):
    /// press = quick ease-out shrink, the disc warms up, the rim and halo light up, a ripple ring spreads and the icon
    /// nudges in its direction; held = soft glow pulse; release = springy overshoot back to rest.
    /// Colors go through CanvasRenderer (no mesh rebuilds). Runs on unscaled time (works during hit-stop).
    /// Update is switched off whenever the button is idle.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TouchButtonVisual : MonoBehaviour
    {
        [Header("Parts")]
        [Tooltip("Scaled as a whole (disc, rim, halo, icon).")]
        [SerializeField] private RectTransform content;
        [SerializeField] private Graphic fill;
        [SerializeField] private Graphic rim;
        [SerializeField] private Graphic halo;
        [SerializeField] private Graphic ripple;
        [SerializeField] private Graphic icon;

        [Header("Motion")]
        [SerializeField, Range(0.5f, 1f)] private float pressedScale = 0.88f;
        [SerializeField, Min(0.01f)] private float pressTime = 0.06f;
        [SerializeField, Min(0.01f)] private float releaseTime = 0.22f;
        [Tooltip("Icon shift while pressed, in canvas units (points the way the button acts).")]
        [SerializeField] private Vector2 iconNudge = new Vector2(8f, 0f);
        [SerializeField, Min(0.01f)] private float rippleTime = 0.38f;
        [SerializeField, Range(1f, 2.5f)] private float rippleEndScale = 1.55f;
        [SerializeField, Min(0f)] private float heldPulseSpeed = 6f;

        [Header("Colors (normal -> pressed)")]
        [SerializeField] private Color fillNormal = new Color(0.05f, 0.045f, 0.06f, 0.5f);
        [SerializeField] private Color fillPressed = new Color(0.3f, 0.2f, 0.06f, 0.72f);
        [SerializeField] private Color rimNormal = new Color(1f, 0.76f, 0.29f, 0.55f);
        [SerializeField] private Color rimPressed = new Color(1f, 0.88f, 0.55f, 1f);
        [SerializeField] private Color haloColor = new Color(1f, 0.72f, 0.25f, 0.85f);
        [SerializeField] private Color iconNormal = new Color(1f, 0.9f, 0.7f, 0.8f);
        [SerializeField] private Color iconPressed = new Color(1f, 0.98f, 0.9f, 1f);
        [SerializeField] private Color rippleColor = new Color(1f, 0.85f, 0.45f, 0.9f);

        private bool pressed;
        private float stateStart;
        private float fromAmount;     // press amount (0 rest .. 1 pressed) when the current state started
        private float amount;         // current press amount, may overshoot below 0 on release
        private float rippleStart = -10f;
        private Vector2 iconRest;
        private bool ready;

        private void Awake()
        {
            if (content == null || fill == null || rim == null || halo == null || ripple == null || icon == null)
            {
                Debug.LogError($"[TouchButtonVisual] '{name}': a part is not assigned. Disabling.", this);
                enabled = false;
                return;
            }
            iconRest = icon.rectTransform.anchoredPosition;
            ready = true;
            Apply(0f, 0f, -1f);
            enabled = false;
        }

        /// <summary>Called by TouchControls on press and release. Responds the same frame.</summary>
        public void SetPressed(bool value)
        {
            if (!ready || value == pressed) return;
            pressed = value;
            fromAmount = amount;
            stateStart = Time.unscaledTime;
            if (value) rippleStart = stateStart;
            enabled = true;
            Tick(stateStart); // feedback within the same frame
        }

        private void Update() => Tick(Time.unscaledTime);

        private void Tick(float now)
        {
            float t;
            if (pressed)
            {
                t = Mathf.Clamp01((now - stateStart) / pressTime);
                amount = Mathf.LerpUnclamped(fromAmount, 1f, EaseOutCubic(t));
            }
            else
            {
                t = Mathf.Clamp01((now - stateStart) / releaseTime);
                // Back-out: dips slightly past rest (button pops a bit bigger) then settles.
                amount = Mathf.LerpUnclamped(fromAmount, 0f, EaseOutBack(t));
            }

            float pulse = pressed && t >= 1f ? 0.5f + 0.5f * Mathf.Sin((now - stateStart) * heldPulseSpeed) : 0f;
            float rippleT = (now - rippleStart) / rippleTime;
            Apply(amount, pulse, rippleT);

            bool rippleDone = rippleT >= 1f;
            if (!pressed && t >= 1f && rippleDone)
            {
                amount = 0f;
                Apply(0f, 0f, -1f);
                enabled = false; // idle: no Update
            }
        }

        private void Apply(float a, float pulse, float rippleT)
        {
            float clamped = Mathf.Clamp01(a);
            float scale = Mathf.LerpUnclamped(1f, pressedScale, a);
            content.localScale = new Vector3(scale, scale, 1f);

            fill.canvasRenderer.SetColor(Color.Lerp(fillNormal, fillPressed, clamped));
            rim.canvasRenderer.SetColor(Color.Lerp(rimNormal, rimPressed, clamped));

            Color h = haloColor;
            h.a *= clamped * (0.75f + 0.25f * pulse);
            halo.canvasRenderer.SetColor(h);
            float haloScale = 1f + 0.06f * clamped + 0.03f * pulse;
            halo.rectTransform.localScale = new Vector3(haloScale, haloScale, 1f);

            icon.canvasRenderer.SetColor(Color.Lerp(iconNormal, iconPressed, clamped));
            icon.rectTransform.anchoredPosition = iconRest + iconNudge * a;

            if (rippleT >= 0f && rippleT < 1f)
            {
                float e = EaseOutCubic(rippleT);
                float rs = Mathf.Lerp(0.92f, rippleEndScale, e);
                ripple.rectTransform.localScale = new Vector3(rs, rs, 1f);
                Color r = rippleColor;
                r.a *= 1f - e;
                ripple.canvasRenderer.SetColor(r);
            }
            else ripple.canvasRenderer.SetAlpha(0f);
        }

        private static float EaseOutCubic(float t) { float u = 1f - t; return 1f - u * u * u; }

        private static float EaseOutBack(float t)
        {
            const float c1 = 2.2f; // a little more pop than the standard 1.70158
            const float c3 = c1 + 1f;
            float u = t - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }
    }
}
