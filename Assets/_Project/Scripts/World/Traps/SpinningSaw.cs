using Ojas.Player;
using UnityEngine;

namespace Ojas.World.Traps
{
    /// <summary>
    /// Spinning saw (GDD 6.1): instant death. Static, or moving back and forth on a rail whose track is drawn
    /// in the level, so its full path is visible before Ojas can reach it.
    /// </summary>
    [RequireComponent(typeof(CircleCollider2D))]
    [DisallowMultipleComponent]
    public sealed class SpinningSaw : MonoBehaviour
    {
        [SerializeField] private TrapConfig config;
        [Tooltip("The spinning art (child). Only the visual rotates.")]
        [SerializeField] private Transform blade;
        [Tooltip("Optional rail: the saw travels between its start position and this offset.")]
        [SerializeField] private bool onRail;
        [SerializeField] private Vector2 railOffset = new Vector2(4f, 0f);
        [Tooltip("0..1: where on the rail the saw starts, so neighbouring saws can be out of step.")]
        [SerializeField, Range(0f, 1f)] private float railPhase;

        private Vector2 railStart;
        private Vector2 railEnd;
        private float railLength;
        private float t;        // 0..1 along the rail
        private int direction = 1;
        private float pauseUntil;

        private void Awake()
        {
            if (config == null) { Debug.LogError($"[SpinningSaw] '{name}': TrapConfig is not assigned. Disabling.", this); enabled = false; return; }
            if (blade == null) Debug.LogError($"[SpinningSaw] '{name}': Blade is not assigned; the saw won't spin.", this);
            railStart = transform.position;
            railEnd = railStart + railOffset;
            railLength = railOffset.magnitude;
            t = railPhase;
        }

        private void Update()
        {
            if (blade != null) blade.Rotate(0f, 0f, -config.sawSpinSpeed * Time.deltaTime);

            if (!onRail || railLength < 0.01f || Time.time < pauseUntil) return;
            t += direction * config.sawRailSpeed * Time.deltaTime / railLength;
            if (t >= 1f) { t = 1f; direction = -1; pauseUntil = Time.time + config.sawRailPause; }
            else if (t <= 0f) { t = 0f; direction = 1; pauseUntil = Time.time + config.sawRailPause; }
            float eased = t * t * (3f - 2f * t); // ease at the rail ends
            transform.position = Vector2.Lerp(railStart, railEnd, eased);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;
            OjasDamage player = OjasDamage.Instance;
            if (player != null) player.Kill();
        }

        public bool OnRail => onRail;
        public Vector2 RailOffset => railOffset;

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            if (!onRail) return;
            Vector3 start = Application.isPlaying ? (Vector3)railStart : transform.position;
            Gizmos.color = new Color(0.9f, 0.2f, 0.16f, 0.8f);
            Gizmos.DrawLine(start, start + (Vector3)railOffset);
        }
#endif
    }
}
