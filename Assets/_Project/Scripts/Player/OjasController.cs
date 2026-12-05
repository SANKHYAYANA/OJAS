using System;
using Ojas.Systems;
using UnityEngine;

namespace Ojas.Player
{
    /// <summary>
    /// Ojas movement (GDD 5.1): sliding with acceleration, variable-height jump, coyote time,
    /// jump buffer and a fall speed cap. All values come from OjasConfig.
    /// Physics only: the flip and squash live in OjasVisuals and never touch the Rigidbody2D.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [DisallowMultipleComponent]
    public sealed class OjasController : MonoBehaviour
    {
        private const int MaxGroundHits = 4;
        private const float InputDeadZone = 0.01f;
        private const float GroundedVelocityTolerance = 0.01f;

        [SerializeField] private OjasConfig config;
        [SerializeField] private InputReader input;
        [Tooltip("Layers Ojas can stand on.")]
        [SerializeField] private LayerMask groundLayers;

        /// <summary>Raised the physics step a jump starts.</summary>
        public event Action Jumped;

        /// <summary>Raised on touching ground after being airborne. Argument: downward speed at impact (units/s, positive).</summary>
        public event Action<float> Landed;

        /// <summary>Raised after Respawn() moves Ojas.</summary>
        public event Action Respawned;

        /// <summary>
        /// Raised when Ojas starts standing on a collider (falling platforms and bridge tiles listen to this
        /// instead of polling). Static because there is one Ojas.
        /// </summary>
        public static event Action<Collider2D> StoodOn;

        /// <summary>Raised when a dash ends. Argument: true if it ran its full length, false if cut short (wall, blocked hit, knockback).</summary>
        public event Action<bool> DashEnded;

        /// <summary>Raised on a rhythm jump (jumping right as Ojas lands). Argument: rhythm jumps in a row (1, 2, ...).</summary>
        public event Action<int> RhythmJumped;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => StoodOn = null;

        public bool IsGrounded => isGrounded;

        /// <summary>True during a dash (no gravity, fixed speed).</summary>
        public bool IsDashing => dashing;

        /// <summary>Direction of the current or last dash (+1 right, -1 left).</summary>
        public int DashDirection => dashDirection;

        /// <summary>True if the last dash was stopped by a wall (for the bonk).</summary>
        public bool DashHitWall => dashHitWall;

        /// <summary>Current extra max speed from rhythm jumps (0 = none, 0.1 = +10%).</summary>
        public float SpeedBonus => speedBonus;

        /// <summary>Bounce rhythm on/off (set by OjasAbilities from the scene's LevelAbilities).</summary>
        public bool RhythmEnabled { get; set; }

        /// <summary>Current Rigidbody2D velocity.</summary>
        public Vector2 Velocity => rb != null ? rb.linearVelocity : Vector2.zero;

        public OjasConfig Config => config;

        /// <summary>When false, input is ignored (during respawn fades, after level complete).</summary>
        public bool InputEnabled
        {
            get => inputEnabled;
            set
            {
                inputEnabled = value;
                if (!value) lastJumpPressedTime = float.NegativeInfinity;
            }
        }

        /// <summary>+1 facing right, -1 facing left.</summary>
        public int FacingDirection => facing;

        private Rigidbody2D rb;
        private readonly RaycastHit2D[] groundHits = new RaycastHit2D[MaxGroundHits];
        private ContactFilter2D groundFilter;

        private bool isGrounded;
        private bool inputEnabled = true;
        private int facing = 1;
        private float lastGroundedTime = float.NegativeInfinity;
        private float lastJumpPressedTime = float.NegativeInfinity;

        private bool jumpRising;      // true from jump start until the hold window closes or Ojas stops rising
        private float jumpStartTime;
        private float jumpStartY;
        private float lastFallSpeed;  // downward speed in the last airborne step, reported on landing

        private Collider2D groundCollider;
        private Rigidbody2D groundBody;
        private float controlLockedUntil = float.NegativeInfinity; // knockback: no steering until then
        private float lungeUntil = float.NegativeInfinity;
        private float lungeSpeed;

        private BoxCollider2D box;
        private readonly RaycastHit2D[] dashHits = new RaycastHit2D[MaxGroundHits];
        private bool dashing;
        private bool dashHitWall;
        private int dashDirection = 1;
        private float dashUntil;
        private float dashSpeed;

        private float lastLandTime = float.NegativeInfinity;
        private int rhythmCount;
        private float speedBonus;

        /// <summary>The collider Ojas is standing on, or null in the air.</summary>
        public Collider2D GroundCollider => isGrounded ? groundCollider : null;

        /// <summary>Knocks Ojas with a velocity and blocks steering for a moment (enemy hits).</summary>
        public void Knockback(Vector2 velocity, float controlLockTime)
        {
            if (dashing) StopDash(false);
            rb.linearVelocity = velocity;
            jumpRising = false;
            lungeUntil = float.NegativeInfinity;
            controlLockedUntil = Time.time + controlLockTime;
            if (velocity.y > 0f) { isGrounded = false; lastGroundedTime = float.NegativeInfinity; }
        }

        /// <summary>Short forward burst (Light Strike lunge): moves `distance` units in `time` seconds in the facing direction.</summary>
        public void Lunge(float distance, float time)
        {
            if (distance <= 0f || time <= 0f) return;
            lungeSpeed = facing * distance / time;
            lungeUntil = Time.time + time;
        }

        /// <summary>Bounces Ojas up to the given height (stomp). Holding jump does not extend it.</summary>
        public void Bounce(float height)
        {
            Vector2 v = rb.linearVelocity;
            v.y = config.VelocityForHeight(height);
            rb.linearVelocity = v;
            jumpRising = false;
            isGrounded = false;
            lastGroundedTime = float.NegativeInfinity;
            lastFallSpeed = 0f;
        }

        /// <summary>
        /// Starts a dash in a direction (GDD 5.5): dashDistance units in dashDuration seconds, no gravity.
        /// Rules (cooldown, air charges, unlock) live in OjasAbilities; this only moves the body.
        /// </summary>
        public void StartDash(int direction)
        {
            dashDirection = direction >= 0 ? 1 : -1;
            facing = dashDirection;
            dashSpeed = config.dashDistance / config.dashDuration;
            dashUntil = Time.time + config.dashDuration;
            dashHitWall = false;
            dashing = true;
            jumpRising = false;
            lungeUntil = float.NegativeInfinity;
            controlLockedUntil = float.NegativeInfinity;
            rb.gravityScale = 0f;
            rb.linearVelocity = new Vector2(dashDirection * dashSpeed, 0f);
        }

        /// <summary>Ends the dash early (a blocked hit). Keeps momentum unless <paramref name="keepMomentum"/> is false.</summary>
        public void StopDash(bool keepMomentum)
        {
            if (!dashing) return;
            dashing = false;
            rb.gravityScale = config.gravityScale;
            float exit = keepMomentum ? dashDirection * config.maxSlideSpeed * config.dashExitSpeed : 0f;
            rb.linearVelocity = new Vector2(exit, 0f);
            DashEnded?.Invoke(keepMomentum);
        }

        // One physics step of a dash (ends it when time is up or a real wall is hit).
        private void DashStep(float now, float dt)
        {
            if (now >= dashUntil) { StopDash(true); return; }

            // Corner forgiveness: if the step would hit a wall whose top is just above Ojas's feet, lift him over it.
            if (box != null && config.dashCornerCorrection > 0f)
            {
                Vector2 dir = new Vector2(dashDirection, 0f);
                float step = dashSpeed * dt + 0.02f;
                int count = rb.Cast(dir, groundFilter, dashHits, step);
                bool wall = false;
                for (int i = 0; i < count; i++) if (Mathf.Abs(dashHits[i].normal.x) > 0.7f) { wall = true; break; }
                if (wall)
                {
                    Vector2 size = box.size * 0.96f;
                    Vector2 origin = rb.position + box.offset;
                    float lifted = -1f;
                    for (int k = 1; k <= 3 && lifted < 0f; k++)
                    {
                        float lift = config.dashCornerCorrection * k / 3f;
                        if (Physics2D.BoxCast(origin + Vector2.up * lift, size, 0f, dir, groundFilter, dashHits, step) == 0) lifted = lift;
                    }
                    if (lifted > 0f) rb.position += Vector2.up * (lifted + 0.01f);
                    else { dashHitWall = true; StopDash(false); return; } // a real wall: stop dead (the bonk is handled by the feel layer)
                }
            }
            rb.linearVelocity = new Vector2(dashDirection * dashSpeed, 0f);
        }

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            box = GetComponent<BoxCollider2D>();

            bool valid = true;
            if (config == null) { Debug.LogError($"[OjasController] '{name}': OjasConfig is not assigned. Disabling.", this); valid = false; }
            if (input == null) { Debug.LogError($"[OjasController] '{name}': InputReader is not assigned. Disabling.", this); valid = false; }
            if (groundLayers.value == 0) { Debug.LogError($"[OjasController] '{name}': Ground Layers mask is empty, Ojas can never be grounded. Disabling.", this); valid = false; }
            if (!valid) { enabled = false; return; }

            rb.gravityScale = config.gravityScale;
            rb.freezeRotation = true;

            groundFilter = new ContactFilter2D();
            groundFilter.SetLayerMask(groundLayers);
            groundFilter.useTriggers = false;
        }

        private void OnEnable()
        {
            if (input != null) input.JumpPressed += OnJumpPressed;
        }

        private void OnDisable()
        {
            if (input != null) input.JumpPressed -= OnJumpPressed;
        }

        private void OnJumpPressed()
        {
            if (inputEnabled) lastJumpPressedTime = Time.time;
        }

        /// <summary>Moves Ojas to a position and clears all motion and jump state (checkpoint respawn).</summary>
        public void Respawn(Vector2 position)
        {
            rb.position = position;
            transform.position = position;
            rb.linearVelocity = Vector2.zero;
            isGrounded = false;
            jumpRising = false;
            lastFallSpeed = 0f;
            lastGroundedTime = float.NegativeInfinity;
            lastJumpPressedTime = float.NegativeInfinity;
            if (dashing) StopDash(false);
            rhythmCount = 0;
            speedBonus = 0f;
            controlLockedUntil = float.NegativeInfinity;
            lungeUntil = float.NegativeInfinity;
            groundCollider = null;
            groundBody = null;
            Respawned?.Invoke();
        }

        private void FixedUpdate()
        {
            float now = Time.time;
            float dt = Time.fixedDeltaTime;
            Vector2 v = rb.linearVelocity;

            // Ground state and landing.
            bool wasGrounded = isGrounded;
            Collider2D previousGround = groundCollider;
            isGrounded = CheckGround(v.y);
            if (isGrounded)
            {
                lastGroundedTime = now;
                if (!wasGrounded)
                {
                    jumpRising = false;
                    lastLandTime = now;
                    Landed?.Invoke(lastFallSpeed);
                }
                if (!wasGrounded || groundCollider != previousGround) StoodOn?.Invoke(groundCollider);

                // Rhythm bonus fades if Ojas stays on the ground or slows down.
                if (rhythmCount > 0 && (now - lastLandTime > config.rhythmResetTime || Mathf.Abs(v.x) < config.maxSlideSpeed * 0.5f))
                {
                    rhythmCount = 0;
                    speedBonus = 0f;
                }
            }

            if (dashing)
            {
                DashStep(now, dt);
                if (!isGrounded) lastFallSpeed = 0f;
                return;
            }

            // Moving platforms: steer relative to the platform so Ojas is carried along.
            Vector2 groundVelocity = isGrounded && groundBody != null && groundBody.bodyType == RigidbodyType2D.Kinematic
                ? groundBody.linearVelocity : Vector2.zero;

            // Horizontal sliding: move velocity toward the target speed.
            float moveX = inputEnabled ? input.MoveX : 0f;
            bool hasInput = moveX > InputDeadZone || moveX < -InputDeadZone;
            if (moveX > InputDeadZone) facing = 1;
            else if (moveX < -InputDeadZone) facing = -1;

            if (now < lungeUntil)
            {
                v.x = lungeSpeed + groundVelocity.x;
            }
            else if (now >= controlLockedUntil)
            {
                float targetX = moveX * config.maxSlideSpeed * (1f + speedBonus);
                float decel = isGrounded ? config.GroundDeceleration : config.AirDeceleration;
                float rate;
                if (!hasInput) rate = decel;
                else
                {
                    rate = isGrounded ? config.GroundAcceleration : config.AirAcceleration;
                    if ((v.x - groundVelocity.x) * targetX < 0f && decel > rate) rate = decel; // snappy turn-around
                }
                v.x = Mathf.MoveTowards(v.x - groundVelocity.x, targetX, rate * dt) + groundVelocity.x;
            }

            // Stay on platforms moving down instead of bouncing off them.
            if (isGrounded && groundVelocity.y < 0f && v.y > groundVelocity.y && !jumpRising) v.y = groundVelocity.y;

            // Jump start: buffered press + (grounded or within coyote time).
            bool jumpBuffered = now - lastJumpPressedTime <= config.jumpBufferTime;
            bool canJump = (isGrounded || now - lastGroundedTime <= config.coyoteTime) && now >= controlLockedUntil;
            if (jumpBuffered && canJump && !jumpRising)
            {
                v.y = config.HoldJumpVelocity + Mathf.Max(0f, groundVelocity.y);
                // Rhythm jump: jumping right as Ojas lands keeps a small, capped speed bonus going.
                bool rhythm = RhythmEnabled && isGrounded && now - lastLandTime <= config.rhythmWindow && Mathf.Abs(v.x) >= config.maxSlideSpeed * 0.5f;
                if (rhythm)
                {
                    rhythmCount++;
                    speedBonus = Mathf.Min(rhythmCount * config.rhythmSpeedStep, config.rhythmSpeedMax);
                }
                jumpRising = true;
                jumpStartTime = now;
                jumpStartY = rb.position.y;
                lastJumpPressedTime = float.NegativeInfinity; // consume buffer
                lastGroundedTime = float.NegativeInfinity;    // consume coyote time
                isGrounded = false;
                Jumped?.Invoke();
                if (rhythm) RhythmJumped?.Invoke(rhythmCount);
            }
            else if (jumpRising)
            {
                // Variable height: launched for the full (hold) height; releasing early cuts the
                // upward speed so the apex lands on the tap height (or stops rising if already past it).
                if (v.y <= 0f)
                {
                    jumpRising = false;
                }
                else if (!inputEnabled || !input.JumpHeld)
                {
                    float risen = rb.position.y - jumpStartY;
                    float remaining = config.jumpHeightTap - risen;
                    float maxUp = remaining > 0f ? Mathf.Sqrt(2f * config.EffectiveGravity * remaining) : 0f;
                    if (v.y > maxUp) v.y = maxUp;
                    jumpRising = false;
                }
                else if (now - jumpStartTime >= config.maxJumpHoldTime)
                {
                    jumpRising = false; // held long enough: full jump is committed
                }
            }

            // Fall speed cap.
            if (v.y < -config.maxFallSpeed) v.y = -config.maxFallSpeed;
            if (!isGrounded) lastFallSpeed = v.y < 0f ? -v.y : 0f;

            rb.linearVelocity = v;
        }

        private bool CheckGround(float velocityY)
        {
            int count = rb.Cast(Vector2.down, groundFilter, groundHits, config.groundCheckDistance);
            for (int i = 0; i < count; i++)
            {
                RaycastHit2D hit = groundHits[i];
                if (hit.normal.y < config.minGroundNormalY) continue;

                // Not grounded while moving up away from the surface (e.g. the first step of a jump).
                Rigidbody2D surfaceBody = hit.rigidbody;
                float surfaceVelocityY = surfaceBody != null ? surfaceBody.linearVelocity.y : 0f;
                if (velocityY <= surfaceVelocityY + GroundedVelocityTolerance)
                {
                    groundCollider = hit.collider;
                    groundBody = surfaceBody;
                    return true;
                }
            }
            groundCollider = null;
            groundBody = null;
            return false;
        }
    }
}
