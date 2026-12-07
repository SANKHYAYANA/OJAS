using Ojas.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Ojas.UI.HUD
{
    /// <summary>
    /// Ojas's light energy bar (GDD 5.4 / 9.2): light energy is his health. The painted knight bar, top-left.
    /// On a hit the bar flinches, the lost part flashes white, holds a moment, then drains away (eased); on a refill the
    /// fill glides up and glows and the sun on the knight flares. Below 25 % the fill and the sun pulse between gold and red.
    /// The "current / max" number uses strings built once in Start (no allocation while playing).
    /// Event-driven; Update runs only while something is animating or the energy is low.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EnergyBar : MonoBehaviour
    {
        [Tooltip("Found in the scene on Start if left empty (the player is a prefab instance).")]
        [SerializeField] private OjasEnergy energy;
        [Tooltip("Horizontal-filled fill (grey art, tinted by the colours below).")]
        [SerializeField] private Image fill;
        [Tooltip("Horizontal-filled image behind the fill: shows the part just lost (white flash, then drains).")]
        [SerializeField] private Image lag;
        [Tooltip("Optional glow over the fill, flashed on a refill.")]
        [SerializeField] private Graphic glow;
        [Tooltip("Optional sun glow over the knight's painted sun (invisible at rest; pulses when low, flares on refill).")]
        [SerializeField] private RectTransform sun;
        [SerializeField] private Graphic sunGraphic;
        [Tooltip("Optional \"current / max\" number.")]
        [SerializeField] private Text valueText;
        [Tooltip("Optional: scaled down briefly on a hit (the whole bar flinches).")]
        [SerializeField] private RectTransform punchRoot;
        [SerializeField] private Color fullColor = new Color(1f, 0.82f, 0.35f, 1f);
        [SerializeField] private Color lowColor = new Color(1f, 0.25f, 0.12f, 1f);
        [SerializeField] private Color lagColor = new Color(1f, 0.55f, 0.3f, 0.85f);
        [SerializeField, Range(0f, 1f)] private float lowThreshold = 0.25f;
        [SerializeField, Min(0f)] private float lagHold = 0.35f;
        [SerializeField, Min(0.05f)] private float lagDrainTime = 0.45f;
        [SerializeField, Min(0.05f)] private float riseTime = 0.35f;
        [SerializeField, Min(0.05f)] private float glowTime = 0.5f;
        [SerializeField, Min(0.1f)] private float lowPulsePeriod = 0.8f;
        [SerializeField, Min(0.05f)] private float flinchTime = 0.18f;
        [SerializeField, Range(0f, 0.2f)] private float flinchAmount = 0.05f;

        private float target = 1f;      // energy / max
        private float shown = 1f;       // the fill
        private float lagShown = 1f;    // the white/orange part behind
        private float riseFrom = 1f, riseStart = -100f;
        private float lagFrom = 1f, hitTime = -100f;
        private float glowStart = -100f;

        private string[] numbers;       // "0 / 100" .. "100 / 100", built once
        private int numbersMax = -1;
        private int shownNumber = -1;
        private float maxEnergy = 100f;

        private void Awake()
        {
            if (fill == null || lag == null)
            {
                Debug.LogError($"[EnergyBar] '{name}': Fill or Lag is not assigned. Disabling.", this);
                enabled = false;
                return;
            }
            Setup(fill);
            Setup(lag);
            if (glow != null) glow.canvasRenderer.SetAlpha(0f);
        }

        private static void Setup(Image img)
        {
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillOrigin = (int)Image.OriginHorizontal.Left;
            img.fillAmount = 1f;
        }

        private void Start()
        {
            if (fill == null || lag == null) return;
            if (energy == null) energy = FindFirstObjectByType<OjasEnergy>();
            if (energy == null) { Debug.LogError($"[EnergyBar] '{name}': no OjasEnergy in the scene. Hiding.", this); gameObject.SetActive(false); return; }
            // Wired in Start/OnDestroy because Update switches itself on and off.
            energy.EnergyChanged += OnEnergyChanged;
            maxEnergy = energy.Max;
            BuildNumbers(maxEnergy);
            target = shown = lagShown = maxEnergy > 0f ? energy.Current / maxEnergy : 0f;
            Apply(Time.unscaledTime);
            enabled = target <= lowThreshold;
        }

        private void OnDestroy()
        {
            if (energy != null) energy.EnergyChanged -= OnEnergyChanged;
        }

        // Once per max value (Start, or if the max ever changes): no strings are built while playing.
        private void BuildNumbers(float max)
        {
            int m = Mathf.Max(0, Mathf.RoundToInt(max));
            if (valueText == null || m == numbersMax) return;
            numbersMax = m;
            numbers = new string[m + 1];
            string tail = " / " + m;
            for (int i = 0; i <= m; i++) numbers[i] = i + tail;
            shownNumber = -1;
        }

        private void OnEnergyChanged(float current, float max)
        {
            float now = Time.unscaledTime;
            if (!Mathf.Approximately(max, maxEnergy)) { maxEnergy = max; BuildNumbers(max); }
            float value = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            if (value < target)
            {
                // Hit: the fill drops at once (feedback this frame); the lost part flashes and drains after a hold.
                lagFrom = Mathf.Max(lagShown, shown);
                hitTime = now;
                shown = value;
                riseStart = -100f;
            }
            else if (value > target)
            {
                // Refill: glide up and glow. Big refills (a Diya) flare the sun too.
                riseFrom = shown;
                riseStart = now;
                if (value - target > 0.02f) glowStart = now;
            }
            target = value;
            enabled = true;
        }

        private void Update()
        {
            float now = Time.unscaledTime;
            bool busy = Apply(now);
            if (!busy && target > lowThreshold) enabled = false;
        }

        // Returns true while something is still animating.
        private bool Apply(float now)
        {
            bool busy = false;

            // Fill: rises with ease-out on refills.
            if (riseStart > 0f)
            {
                float t = Mathf.Clamp01((now - riseStart) / riseTime);
                float e = 1f - (1f - t) * (1f - t) * (1f - t);
                shown = Mathf.LerpUnclamped(riseFrom, target, e);
                if (t >= 1f) { shown = target; riseStart = -100f; } else busy = true;
            }
            fill.fillAmount = shown;

            // Number: follows the fill (counts up on refills), changed only when the whole number changes.
            if (numbers != null)
            {
                int n = Mathf.Clamp(Mathf.RoundToInt(shown * numbersMax), 0, numbersMax);
                if (n == 0 && shown > 0f) n = 1; // never show 0 while alive
                if (n != shownNumber) { shownNumber = n; valueText.text = numbers[n]; }
            }

            // Lag part: white flash, hold, then ease down to the fill.
            float since = now - hitTime;
            if (lagShown > shown || since < lagHold + lagDrainTime)
            {
                if (since < lagHold)
                {
                    lagShown = lagFrom;
                    lag.color = Color.Lerp(Color.white, lagColor, since / lagHold);
                }
                else
                {
                    float t = Mathf.Clamp01((since - lagHold) / lagDrainTime);
                    float e = t * t * (3f - 2f * t);
                    lagShown = Mathf.Lerp(lagFrom, shown, e);
                    lag.color = lagColor;
                    if (t >= 1f) lagShown = shown;
                }
                busy = busy || lagShown > shown;
            }
            if (lagShown < shown) lagShown = shown;
            lag.fillAmount = lagShown;

            // Refill glow.
            float g = (now - glowStart) / glowTime;
            if (glow != null)
            {
                float a = g < 1f ? 0.6f * (1f - g * g) : 0f;
                glow.canvasRenderer.SetAlpha(a);
                if (g < 1f) busy = true;
            }

            // Colour, low-energy pulse and the sun glow.
            float sunScale = 1f, sunAlpha = 0f;
            Color c = fullColor;
            bool low = target <= lowThreshold && target > 0f;
            if (low)
            {
                float p = 0.5f + 0.5f * Mathf.Sin(now * (2f * Mathf.PI / lowPulsePeriod));
                c = Color.Lerp(fullColor, lowColor, p);
                sunScale = 1f + 0.12f * p;
                sunAlpha = 0.25f + 0.5f * p;
            }
            else if (target <= 0f) c = lowColor;
            if (g < 1f)
            {
                float flare = Mathf.Sin(Mathf.Clamp01(g) * Mathf.PI);
                c = Color.Lerp(c, Color.white, 0.5f * (1f - g));
                sunScale += 0.25f * flare;
                sunAlpha = Mathf.Max(sunAlpha, 0.8f * flare);
            }
            fill.color = c;
            if (sunGraphic != null) { Color sc = c; sc.a = sunAlpha; sunGraphic.color = sc; }
            if (sun != null) sun.localScale = new Vector3(sunScale, sunScale, 1f);

            // Hit flinch: the whole bar dips and springs back (ease-out with a small overshoot).
            if (punchRoot != null)
            {
                float k = 1f;
                if (since < flinchTime)
                {
                    float t = since / flinchTime;
                    float back = 1f + 2.2f * (t - 1f) * (t - 1f) * (t - 1f) + 1.2f * (t - 1f) * (t - 1f); // easeOutBack 0..1
                    k = 1f - flinchAmount * (1f - back);
                    busy = true;
                }
                punchRoot.localScale = new Vector3(k, k, 1f);
            }
            return busy;
        }
    }
}
