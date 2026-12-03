using Ojas.Player;
using Ojas.Systems;
using UnityEngine;

namespace Ojas.World.Visual
{
    /// <summary>
    /// Rahu's huge eyes in the far background clouds (GDD 10.6). Open slowly, follow Ojas, then close and
    /// fade, with a low rumble. Purely atmospheric. One per level on the sky layer, played by RahuEyesMoment triggers.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RahuEyes : MonoBehaviour
    {
        private enum Phase { Hidden, Opening, Watching, Closing }

        [Tooltip("Each eye (lid opening is its Y scale).")]
        [SerializeField] private SpriteRenderer[] eyes = System.Array.Empty<SpriteRenderer>();
        [Tooltip("Each eye's pupil (moves toward Ojas).")]
        [SerializeField] private Transform[] pupils = System.Array.Empty<Transform>();
        [SerializeField] private SpriteRenderer[] pupilRenderers = System.Array.Empty<SpriteRenderer>();
        [Tooltip("Additive outer glows (children of the eyes, so they open with the lids).")]
        [SerializeField] private SpriteRenderer[] glowRenderers = System.Array.Empty<SpriteRenderer>();
        [SerializeField, Range(0f, 1f)] private float glowAlpha = 0.55f;
        [SerializeField, Min(0.1f)] private float openTime = 1.5f;
        [SerializeField, Min(0.1f)] private float watchTime = 2f;
        [SerializeField, Min(0.1f)] private float closeTime = 1.5f;
        [Tooltip("Dim on purpose: they must never compete with real hazards.")]
        [SerializeField, Range(0f, 1f)] private float maxAlpha = 0.6f;
        [SerializeField, Min(0f)] private float pupilTravel = 0.18f;

        private Phase phase;
        private float timer;
        private Vector3[] eyeScales;
        private Vector3[] pupilHomes;

        public bool IsPlaying => phase != Phase.Hidden;

        private void Awake()
        {
            if (eyes.Length == 0) { Debug.LogError($"[RahuEyes] '{name}': No eyes assigned. Disabling.", this); enabled = false; return; }
            eyeScales = new Vector3[eyes.Length];
            for (int i = 0; i < eyes.Length; i++) if (eyes[i] != null) eyeScales[i] = eyes[i].transform.localScale;
            pupilHomes = new Vector3[pupils.Length];
            for (int i = 0; i < pupils.Length; i++) if (pupils[i] != null) pupilHomes[i] = pupils[i].localPosition;
            Apply(0f, 0f);
        }

        /// <summary>Starts one opening. Ignored if already playing.</summary>
        public void Play()
        {
            if (!enabled || phase != Phase.Hidden) return;
            phase = Phase.Opening;
            timer = 0f;
            AudioManager.Play(GameSound.RahuRumble);
        }

        private void Update()
        {
            if (phase == Phase.Hidden) return;
            timer += Time.deltaTime;
            float open, alpha;
            switch (phase)
            {
                case Phase.Opening:
                    float t = Mathf.Clamp01(timer / openTime);
                    open = t * t * (3f - 2f * t);
                    alpha = open;
                    if (t >= 1f) { phase = Phase.Watching; timer = 0f; }
                    break;
                case Phase.Watching:
                    open = 1f;
                    alpha = 1f;
                    if (timer >= watchTime) { phase = Phase.Closing; timer = 0f; }
                    break;
                default:
                    float c = Mathf.Clamp01(timer / closeTime);
                    open = 1f - c * c;
                    alpha = 1f - c;
                    if (c >= 1f) { phase = Phase.Hidden; open = 0f; alpha = 0f; }
                    break;
            }
            Apply(open, alpha);
            LookAtOjas();
        }

        private void Apply(float open, float alpha)
        {
            for (int i = 0; i < eyes.Length; i++)
            {
                SpriteRenderer eye = eyes[i];
                if (eye == null) continue;
                Vector3 s = eyeScales[i];
                eye.transform.localScale = new Vector3(s.x, s.y * Mathf.Max(0.02f, open), s.z);
                Color col = eye.color;
                col.a = maxAlpha * alpha;
                eye.color = col;
                eye.enabled = alpha > 0.001f;
            }
            for (int i = 0; i < pupilRenderers.Length; i++)
            {
                SpriteRenderer p = pupilRenderers[i];
                if (p == null) continue;
                Color col = p.color;
                col.a = Mathf.Clamp01(maxAlpha * 1.6f * alpha); // as faint as the eyes, a little darker
                p.color = col;
                p.enabled = alpha > 0.001f;
            }
            for (int i = 0; i < glowRenderers.Length; i++)
            {
                SpriteRenderer g = glowRenderers[i];
                if (g == null) continue;
                Color col = g.color;
                col.a = glowAlpha * alpha;
                g.color = col;
                g.enabled = alpha > 0.001f;
            }
        }

        // Pupils slide toward Ojas's direction on screen: slow and heavy.
        private void LookAtOjas()
        {
            OjasDamage player = OjasDamage.Instance;
            if (player == null) return;
            for (int i = 0; i < pupils.Length; i++)
            {
                Transform p = pupils[i];
                if (p == null) continue;
                Vector3 toPlayer = player.transform.position - p.position;
                toPlayer.z = 0f;
                Vector3 target = pupilHomes[i] + toPlayer.normalized * pupilTravel;
                p.localPosition = Vector3.Lerp(p.localPosition, target, 1f - Mathf.Exp(-2f * Time.deltaTime));
            }
        }
    }
}
