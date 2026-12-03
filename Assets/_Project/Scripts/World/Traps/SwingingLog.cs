using Ojas.Player;
using Ojas.Systems;
using UnityEngine;

namespace Ojas.World.Traps
{
    /// <summary>
    /// Swinging log (GDD 6.1): a heavy log hanging level on two parallel ropes from a beam, swinging slowly
    /// like a pendulum. Instant death on touch. The swing is a sine of time (eased at both ends, never random),
    /// so it is easy to read; a soft shadow on the ground shows where it passes. Dust and a rope creak at each
    /// end of the swing.
    ///
    /// Sits on the log (kinematic Rigidbody2D + trigger). Its parent is the pivot (the middle of the beam).
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    [DisallowMultipleComponent]
    public sealed class SwingingLog : MonoBehaviour
    {
        [SerializeField] private TrapConfig config;
        [SerializeField] private VfxConfig vfxConfig;
        [Tooltip("Rope length from the beam to the log's centre, in units.")]
        [SerializeField, Min(0.5f)] private float ropeLength = 4f;
        [Tooltip("0..1: where in the swing it starts, so neighbouring logs can be out of step.")]
        [SerializeField, Range(0f, 1f)] private float phase;
        [Tooltip("Ground under the log (world y), for the shadow.")]
        [SerializeField] private float groundY;
        [Tooltip("Rope sprites (1 unit long, pivot at the top), hung from the beam at their start positions.")]
        [SerializeField] private Transform[] ropes = System.Array.Empty<Transform>();
        [SerializeField] private SpriteRenderer shadow;
        [SerializeField] private PooledVfx endDust;

        private Rigidbody2D rb;
        private Transform pivot;
        private Camera cam;
        private float lastSin;
        private float lastSlope;
        private float shadowAlpha;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            pivot = transform.parent;
            if (pivot == null) { Debug.LogError($"[SwingingLog] '{name}': needs a parent (the pivot). Disabling.", this); enabled = false; return; }
            if (!GetComponent<Collider2D>().isTrigger) Debug.LogError($"[SwingingLog] '{name}': the log collider must be a trigger.", this);
            if (config == null) { Debug.LogError($"[SwingingLog] '{name}': TrapConfig is not assigned. Disabling.", this); enabled = false; return; }
            if (vfxConfig == null) Debug.LogError($"[SwingingLog] '{name}': VfxConfig is not assigned; no end-of-swing dust.", this);
            if (shadow == null) Debug.LogError($"[SwingingLog] '{name}': Shadow is not assigned; the ground shadow is missing.", this);
            if (endDust == null) Debug.LogError($"[SwingingLog] '{name}': End Dust VFX is not assigned.", this);
            for (int i = 0; i < ropes.Length; i++) if (ropes[i] == null) Debug.LogError($"[SwingingLog] '{name}': rope {i} is missing.", this);

            cam = Camera.main;
            if (shadow != null) shadowAlpha = shadow.color.a;
            lastSin = SwingSin(Time.time);
            Vector2 p = PositionAt(lastSin);
            rb.position = p;
            transform.position = p;
        }

        private float SwingSin(float time) => Mathf.Sin((time / config.logPeriod + phase) * Mathf.PI * 2f);

        private Vector2 PositionAt(float swingSin)
        {
            float a = swingSin * config.logSwingAngle * Mathf.Deg2Rad;
            Vector3 p = pivot.position;
            return new Vector2(p.x + Mathf.Sin(a) * ropeLength, p.y - Mathf.Cos(a) * ropeLength);
        }

        private void FixedUpdate()
        {
            float s = SwingSin(Time.time);
            rb.MovePosition(PositionAt(s));

            // End of a swing: the sine turns around (once per half period).
            float slope = s - lastSin;
            if (slope * lastSlope < 0f) AtSwingEnd();
            lastSlope = slope;
            lastSin = s;
        }

        private void AtSwingEnd()
        {
            if (vfxConfig == null || cam == null) return;
            Vector3 log = transform.position;
            float dx = log.x - cam.transform.position.x;
            if (dx > vfxConfig.logDustRange || dx < -vfxConfig.logDustRange) return;
            if (endDust != null && PoolManager.Instance != null) PoolManager.Instance.PlayVfx(endDust, log);
            AudioManager.PlayAt(GameSound.TrapShake, log, 0.45f, 0.6f); // low creak of the ropes
        }

        private void LateUpdate()
        {
            // Ropes follow the (interpolated) log: same angle, same length, so the log hangs level.
            Vector3 log = transform.position;
            Vector3 p = pivot.position;
            float dx = log.x - p.x, dy = log.y - p.y;
            float length = Mathf.Sqrt(dx * dx + dy * dy);
            Quaternion angle = Quaternion.Euler(0f, 0f, Mathf.Atan2(dx, -dy) * Mathf.Rad2Deg);
            for (int i = 0; i < ropes.Length; i++)
            {
                Transform r = ropes[i];
                if (r == null) continue;
                r.rotation = angle;
                r.localScale = new Vector3(1f, length, 1f);
            }

            if (shadow == null) return;
            // Shadow under the log: darker and tighter the lower it swings.
            float height = Mathf.Max(0f, log.y - groundY);
            float closeness = Mathf.Clamp01(1f - height / (ropeLength + 2f));
            shadow.transform.position = new Vector3(log.x, groundY + 0.03f, 0f);
            shadow.transform.localScale = new Vector3(Mathf.Lerp(1.5f, 1f, closeness), 1f, 1f);
            Color c = shadow.color;
            c.a = shadowAlpha * Mathf.Lerp(0.3f, 1f, closeness);
            shadow.color = c;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;
            OjasDamage player = OjasDamage.Instance;
            if (player != null) player.Kill();
        }

#if UNITY_EDITOR
        /// <summary>Editor: per-placement setup (level builder). Hangs the log straight down for the editor view.</summary>
        public void EditorSetup(float rope, float startPhase, float ground)
        {
            ropeLength = rope;
            phase = startPhase;
            groundY = ground;
            transform.localPosition = new Vector3(0f, -rope, 0f);
            for (int i = 0; i < ropes.Length; i++) if (ropes[i] != null) ropes[i].localScale = new Vector3(1f, rope, 1f);
            if (shadow != null) shadow.transform.position = new Vector3(transform.position.x, ground + 0.03f, 0f);
        }
#endif
    }
}
