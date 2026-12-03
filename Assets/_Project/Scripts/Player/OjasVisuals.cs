using UnityEngine;

namespace Ojas.Player
{
    /// <summary>
    /// Visual-only feedback for Ojas (GDD 5.1): a 90-degree flip during jumps and a squash on landing.
    /// Works on child transforms only, never on the Rigidbody2D or collider.
    /// Hierarchy: Ojas (physics) > squashRoot (world-aligned scale) > flipRoot (rotation) > sprites.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class OjasVisuals : MonoBehaviour
    {
        private const float CubeHalfSize = 0.5f; // Ojas is 1 x 1 unit (GDD 3)

        [SerializeField] private OjasController controller;
        [SerializeField] private OjasConfig config;
        [Tooltip("Scaled for the landing squash. Must not rotate.")]
        [SerializeField] private Transform squashRoot;
        [Tooltip("Rotated for the jump flip. Child of squashRoot.")]
        [SerializeField] private Transform flipRoot;
        [Tooltip("Light trail; cleared on respawn so it doesn't streak across the level.")]
        [SerializeField] private ParticleSystem trail;

        private float angle;
        private bool flipping;
        private float flipFrom;
        private float flipTo;
        private float flipDuration;
        private float flipTime;

        private bool squashing;
        private Vector2 squashFrom;
        private float squashTime;

        private void Awake()
        {
            bool valid = true;
            if (controller == null) { Debug.LogError($"[OjasVisuals] '{name}': OjasController is not assigned. Disabling.", this); valid = false; }
            if (config == null) { Debug.LogError($"[OjasVisuals] '{name}': OjasConfig is not assigned. Disabling.", this); valid = false; }
            if (squashRoot == null) { Debug.LogError($"[OjasVisuals] '{name}': Squash Root is not assigned. Disabling.", this); valid = false; }
            if (flipRoot == null) { Debug.LogError($"[OjasVisuals] '{name}': Flip Root is not assigned. Disabling.", this); valid = false; }
            if (trail == null) Debug.LogError($"[OjasVisuals] '{name}': Trail is not assigned; respawn may leave a streak.", this);
            if (!valid) enabled = false;
        }

        private void OnEnable()
        {
            if (controller == null) return;
            controller.Jumped += OnJumped;
            controller.Landed += OnLanded;
            controller.Respawned += OnRespawned;
        }

        private void OnDisable()
        {
            if (controller == null) return;
            controller.Jumped -= OnJumped;
            controller.Landed -= OnLanded;
            controller.Respawned -= OnRespawned;
        }

        private void OnRespawned()
        {
            angle = 0f;
            flipping = false;
            squashing = false;
            flipRoot.localRotation = Quaternion.identity;
            ApplySquash(Vector2.one);

            if (trail != null)
            {
                trail.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                trail.Play(true);
            }
        }

        private void OnJumped()
        {
            // Facing right flips clockwise (negative Z), like tipping forward.
            float start = SnapTo90(angle);
            StartFlip(angle, start - controller.FacingDirection * config.flipAngle, config.flipDuration);
        }

        private void OnLanded(float fallSpeed)
        {
            // Always land flat: settle to the nearest face quickly if a flip is unfinished.
            float nearest = SnapTo90(angle);
            if (Mathf.Abs(nearest - angle) > 0.01f) StartFlip(angle, nearest, config.squashRecoveryTime);

            float strength = config.SquashStrength(fallSpeed);
            if (strength <= 0f) return;
            squashFrom = Vector2.Lerp(Vector2.one, config.landingSquashScale, strength);
            squashTime = 0f;
            squashing = true;
            ApplySquash(squashFrom);
        }

        private void StartFlip(float from, float to, float duration)
        {
            flipFrom = from;
            flipTo = to;
            flipDuration = duration;
            flipTime = 0f;
            flipping = true;
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;

            if (flipping)
            {
                flipTime += dt;
                float t = Mathf.Clamp01(flipTime / flipDuration);
                angle = Mathf.LerpUnclamped(flipFrom, flipTo, EaseInOutCubic(t));
                if (t >= 1f)
                {
                    angle = Mathf.Repeat(flipTo, 360f);
                    flipping = false;
                }
                flipRoot.localRotation = Quaternion.Euler(0f, 0f, angle);
            }

            if (squashing)
            {
                squashTime += dt;
                float t = Mathf.Clamp01(squashTime / config.squashRecoveryTime);
                Vector2 scale = Vector2.LerpUnclamped(squashFrom, Vector2.one, EaseOutBack(t));
                if (t >= 1f)
                {
                    scale = Vector2.one;
                    squashing = false;
                }
                ApplySquash(scale);
            }
        }

        private void ApplySquash(Vector2 scale)
        {
            squashRoot.localScale = new Vector3(scale.x, scale.y, 1f);
            // Keep the bottom edge on the ground while squashed.
            squashRoot.localPosition = new Vector3(0f, (scale.y - 1f) * CubeHalfSize, 0f);
        }

        private static float SnapTo90(float degrees) => Mathf.Round(degrees / 90f) * 90f;

        private static float EaseInOutCubic(float t)
        {
            return t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) * 0.5f;
        }

        private static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float u = t - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }
    }
}
