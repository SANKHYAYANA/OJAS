using Ojas.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Ojas.UI.Controls
{
    /// <summary>
    /// The Dash button's recharge ring (GDD 5.5: the dash is a power-up, one use every 30 s).
    /// While recharging the ring fills clockwise and the icon is dimmed; when it is charged the ring flashes, the button
    /// pops, and then the ring keeps a slow golden glow pulse so the player sees at a glance that the dash is ready.
    /// Update runs only while recharging or ready; the pulse uses CanvasRenderer alpha (no mesh rebuild).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DashCooldownRing : MonoBehaviour
    {
        [Tooltip("Radial-filled ring image.")]
        [SerializeField] private Image ring;
        [Tooltip("The button's icon (dimmed while recharging).")]
        [SerializeField] private Graphic icon;
        [Tooltip("Scaled for the ready pop and the ready breathing.")]
        [SerializeField] private RectTransform popRoot;
        [SerializeField] private Color chargingColor = new Color(1f, 0.6f, 0.2f, 0.75f);
        [SerializeField] private Color readyColor = new Color(1f, 0.92f, 0.6f, 1f);
        [SerializeField, Range(0f, 1f)] private float dimIconAlpha = 0.35f;
        [SerializeField, Min(0.05f)] private float flashTime = 0.55f;
        [Tooltip("Seconds per glow pulse while the dash is ready.")]
        [SerializeField, Min(0.2f)] private float pulsePeriod = 1.4f;
        [Tooltip("How often the ring's fill is updated while recharging (a 30 s fill needs no 60 Hz rebuild).")]
        [SerializeField, Min(0f)] private float fillStep = 0.05f;

        private OjasAbilities abilities;
        private bool charging;
        private float readySince = -100f;
        private float nextFillAt;

        private void Awake()
        {
            if (ring == null) { Debug.LogError($"[DashCooldownRing] '{name}': Ring is not assigned. Disabling.", this); enabled = false; return; }
            if (icon == null || popRoot == null) Debug.LogError($"[DashCooldownRing] '{name}': Icon or Pop Root is not assigned.", this);
            ring.type = Image.Type.Filled;
            ring.fillMethod = Image.FillMethod.Radial360;
            ring.fillOrigin = (int)Image.Origin360.Top;
            ring.fillClockwise = true;
        }

        private void Start()
        {
            if (ring == null) return;
            abilities = OjasAbilities.Instance;
            if (abilities != null)
            {
                abilities.DashStarted += OnDashStarted;
                abilities.DashReady += OnDashReady;
            }
            // Events wired in Start/OnDestroy because Update switches itself on and off.
            if (abilities != null && !abilities.DashCharged && abilities.DashUnlocked) OnDashStarted(0);
            else { ShowReadyColors(); readySince = -100f; enabled = true; } // ready from the start: just the pulse
        }

        private void OnDestroy()
        {
            if (abilities == null) return;
            abilities.DashStarted -= OnDashStarted;
            abilities.DashReady -= OnDashReady;
        }

        // The button is hidden while the dash is locked; when it shows again, keep the pulse going.
        private void OnEnable() { if (abilities != null && !charging) enabled = true; }

        private void OnDashStarted(int _)
        {
            charging = true;
            nextFillAt = 0f;
            ring.fillAmount = 0f;
            ring.color = chargingColor;
            ring.canvasRenderer.SetAlpha(1f);
            if (icon != null) icon.canvasRenderer.SetAlpha(dimIconAlpha);
            if (popRoot != null) popRoot.localScale = Vector3.one;
            enabled = true;
        }

        private void OnDashReady()
        {
            charging = false;
            readySince = Time.unscaledTime;
            ShowReadyColors();
            enabled = true;
        }

        private void ShowReadyColors()
        {
            ring.fillAmount = 1f;
            ring.color = readyColor;
            if (icon != null) icon.canvasRenderer.SetAlpha(1f);
        }

        private void Update()
        {
            float now = Time.unscaledTime;
            if (charging)
            {
                if (now < nextFillAt) return;
                nextFillAt = now + fillStep;
                ring.fillAmount = abilities != null ? abilities.DashCharge01 : 1f;
                return;
            }

            float since = now - readySince;
            float scale, alpha;
            if (since < flashTime)
            {
                // Ready: a bright flash and an overshoot pop of the whole button.
                float t = since / flashTime;
                alpha = 1f;
                scale = 1f + 0.22f * Mathf.Sin(t * Mathf.PI) * (1f - 0.5f * t);
            }
            else
            {
                // Still ready: a slow breathing glow (eased with a sine), so the power-up keeps calling.
                float p = 0.5f + 0.5f * Mathf.Sin((since - flashTime) * (2f * Mathf.PI / pulsePeriod));
                alpha = Mathf.Lerp(0.55f, 1f, p);
                scale = 1f + 0.05f * p;
            }
            ring.canvasRenderer.SetAlpha(alpha);
            if (popRoot != null) popRoot.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
