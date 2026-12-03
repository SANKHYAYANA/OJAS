using UnityEngine;

namespace Ojas.World.Traps
{
    /// <summary>
    /// Moving platform (GDD 6.1): travels between its start and an end offset with eased stops and a short
    /// pause at each end. Kinematic and velocity-driven, so OjasController reads its velocity and carries Ojas.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [DisallowMultipleComponent]
    public sealed class MovingPlatform : MonoBehaviour
    {
        [SerializeField] private TrapConfig config;
        [SerializeField] private Vector2 endOffset = new Vector2(5f, 0f);
        [Tooltip("0..1: where on the path the platform starts.")]
        [SerializeField, Range(0f, 1f)] private float startPhase;

        private Rigidbody2D rb;
        private Vector2 start;
        private Vector2 end;
        private float length;
        private float t;
        private int direction = 1;
        private float pauseUntil;

        public Vector2 EndOffset => endOffset;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            if (config == null) { Debug.LogError($"[MovingPlatform] '{name}': TrapConfig is not assigned. Disabling.", this); enabled = false; return; }
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            start = rb.position;
            end = start + endOffset;
            length = endOffset.magnitude;
            t = startPhase;
            rb.position = Vector2.Lerp(start, end, Ease(t));
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            if (length < 0.01f) { rb.linearVelocity = Vector2.zero; return; }
            if (Time.time < pauseUntil) { rb.linearVelocity = Vector2.zero; return; }

            t += direction * config.moveSpeed * dt / length;
            if (t >= 1f) { t = 1f; direction = -1; pauseUntil = Time.time + config.movePause; }
            else if (t <= 0f) { t = 0f; direction = 1; pauseUntil = Time.time + config.movePause; }

            // Velocity that lands exactly on the eased target this step; Ojas reads it to ride along.
            Vector2 target = Vector2.Lerp(start, end, Ease(t));
            rb.linearVelocity = (target - rb.position) / dt;
        }

        // Gentle ease near the ends only, so the middle runs at about the configured speed.
        private static float Ease(float x) => x * x * (3f - 2f * x);

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            Vector3 s = Application.isPlaying ? (Vector3)start : transform.position;
            Gizmos.color = new Color(1f, 0.85f, 0.4f, 0.8f);
            Gizmos.DrawLine(s, s + (Vector3)endOffset);
        }
#endif
    }
}
