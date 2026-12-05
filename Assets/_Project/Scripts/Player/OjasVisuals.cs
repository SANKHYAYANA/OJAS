using UnityEngine;

namespace Ojas.Player
{
    /// <summary>
    /// Visual-only body motion for the knight-cube Ojas (GDD 5.1): leans into the run, tilts nose-up while rising and
    /// nose-down while falling (spring, with a little overshoot), turns around with a quick "paper turn", stretches on
    /// jump and squashes on landing. Never touches the Rigidbody2D or collider.
    /// Hierarchy: Ojas (physics) > squashRoot (world-aligned scale) > flipRoot (tilt) > facingRoot (mirror) > sprites.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class OjasVisuals : MonoBehaviour
    {
        private const float CubeHalfSize = 0.5f; // Ojas is 1 x 1 unit (GDD 3)
        private const float SpringStep = 1f / 120f;
        private const float MaxSpringTime = 0.1f;
        private const float MaxTilt = 25f;

        [SerializeField] private OjasController controller;
        [SerializeField] private OjasConfig config;
        [Tooltip("Optional: dash stretch and rhythm-jump stretch.")]
        [SerializeField] private OjasAbilities abilities;
        [Tooltip("Scaled for the jump stretch / landing squash. Must not rotate.")]
        [SerializeField] private Transform squashRoot;
        [Tooltip("Rotated for lean and air tilt. Child of squashRoot.")]
        [SerializeField] private Transform flipRoot;
        [Tooltip("Mirrored on X when Ojas turns around. Child of flipRoot; holds the sprites.")]
        [SerializeField] private Transform facingRoot;
        [Tooltip("Light trail; cleared on respawn so it doesn't streak across the level.")]
        [SerializeField] private ParticleSystem trail;

        private float tilt;
        private float tiltVelocity;

        private int facing = 1;
        private float facingFrom = 1f;
        private float facingScale = 1f;
        private float turnTime;
        private bool turning;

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
            if (facingRoot == null) { Debug.LogError($"[OjasVisuals] '{name}': Facing Root is not assigned. Disabling.", this); valid = false; }
            if (trail == null) Debug.LogError($"[OjasVisuals] '{name}': Trail is not assigned; respawn may leave a streak.", this);
            if (!valid) enabled = false;
        }

        private void OnEnable()
        {
            if (controller == null) return;
            controller.Jumped += OnJumped;
            controller.Landed += OnLanded;
            controller.Respawned += OnRespawned;
            controller.RhythmJumped += OnRhythmJumped;
            if (abilities != null) abilities.DashStarted += OnDashStarted;
            SnapFacing(controller.FacingDirection);
        }

        private void OnDisable()
        {
            if (controller == null) return;
            controller.Jumped -= OnJumped;
            controller.Landed -= OnLanded;
            controller.Respawned -= OnRespawned;
            controller.RhythmJumped -= OnRhythmJumped;
            if (abilities != null) abilities.DashStarted -= OnDashStarted;
        }

        private void OnRespawned()
        {
            tilt = 0f;
            tiltVelocity = 0f;
            squashing = false;
            flipRoot.localRotation = Quaternion.identity;
            ApplySquash(Vector2.one);
            SnapFacing(controller.FacingDirection);

            if (trail != null)
            {
                trail.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                trail.Play(true);
            }
        }

        private void OnJumped()
        {
            StartSquash(config.jumpStretchScale);
            // A small kick backwards so the nose-up tilt reads instantly.
            tiltVelocity += 160f * facing;
        }

        // Dash: a long, thin streak that springs back as the dash ends; the body levels out.
        private void OnDashStarted(int direction)
        {
            StartSquash(new Vector2(1.38f, 0.74f));
            tiltVelocity = 0f;
            tilt *= 0.3f;
        }

        // Rhythm jump: a bigger, springier stretch each time in a row.
        private void OnRhythmJumped(int count)
        {
            float k = Mathf.Min(count, 3) * 0.05f;
            StartSquash(new Vector2(config.jumpStretchScale.x - k, config.jumpStretchScale.y + k));
        }

        private void OnLanded(float fallSpeed)
        {
            // Settle forward a touch on impact (secondary motion), then the spring brings it back.
            tiltVelocity -= 120f * facing * Mathf.Clamp01(fallSpeed / config.maxFallSpeed + 0.3f);

            float strength = config.SquashStrength(fallSpeed);
            if (strength <= 0f) return;
            StartSquash(Vector2.Lerp(Vector2.one, config.landingSquashScale, strength));
        }

        private void StartSquash(Vector2 from)
        {
            squashFrom = from;
            squashTime = 0f;
            squashing = true;
            ApplySquash(squashFrom);
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            // ---- Facing: a quick eased mirror ("paper turn") when the direction changes.
            int newFacing = controller.FacingDirection;
            if (newFacing != facing)
            {
                facing = newFacing;
                facingFrom = facingScale;
                turnTime = 0f;
                turning = true;
            }
            if (turning)
            {
                turnTime += dt;
                float t = Mathf.Clamp01(turnTime / config.turnDuration);
                facingScale = Mathf.LerpUnclamped(facingFrom, facing, EaseInOutCubic(t));
                if (t >= 1f) { facingScale = facing; turning = false; }
                // Never fully zero-width: keeps a sliver visible and avoids a degenerate matrix.
                float sx = Mathf.Abs(facingScale) < 0.08f ? (facingScale < 0f ? -0.08f : 0.08f) : facingScale;
                facingRoot.localScale = new Vector3(sx, 1f, 1f);
            }

            // ---- Lean / tilt target (degrees, +Z = counter-clockwise).
            Vector2 v = controller.Velocity;
            float target;
            if (controller.IsGrounded)
            {
                float speed01 = Mathf.Clamp(v.x / config.maxSlideSpeed, -1f, 1f);
                target = -speed01 * config.leanMaxAngle; // lean forward into the run
            }
            else
            {
                float t = Mathf.Clamp(v.y * config.airTiltPerSpeed, -config.airTiltMax, config.airTiltMax);
                target = t * facing; // nose up when rising, nose down when falling, toward the facing side
            }

            // Under-damped spring for a little overshoot. Fixed small sub-steps keep it stable at any frame rate
            // (a 10 FPS hitch would otherwise blow it up).
            float remaining = Mathf.Min(dt, MaxSpringTime);
            while (remaining > 0f)
            {
                float h = remaining < SpringStep ? remaining : SpringStep;
                float accel = (target - tilt) * config.tiltStiffness - tiltVelocity * config.tiltDamping;
                tiltVelocity += accel * h;
                tilt += tiltVelocity * h;
                remaining -= h;
            }
            tilt = Mathf.Clamp(tilt, -MaxTilt, MaxTilt);
            flipRoot.localRotation = Quaternion.Euler(0f, 0f, tilt);

            // ---- Squash and stretch.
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

        private void SnapFacing(int direction)
        {
            facing = direction >= 0 ? 1 : -1;
            facingScale = facing;
            turning = false;
            if (facingRoot != null) facingRoot.localScale = new Vector3(facing, 1f, 1f);
        }

        private void ApplySquash(Vector2 scale)
        {
            squashRoot.localScale = new Vector3(scale.x, scale.y, 1f);
            // Keep the bottom edge on the ground while squashed or stretched.
            squashRoot.localPosition = new Vector3(0f, (scale.y - 1f) * CubeHalfSize, 0f);
        }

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
