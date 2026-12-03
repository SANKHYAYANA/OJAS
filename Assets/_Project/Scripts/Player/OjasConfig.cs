using UnityEngine;

namespace Ojas.Player
{
    /// <summary>
    /// Tunable values for Ojas (the player cube). Start values come from GDD section 5.1.
    /// Designers tune these in the asset; code must never hard-code them.
    /// Light, energy and ability values (GDD 5.2 to 5.6) will be added here later.
    /// </summary>
    [CreateAssetMenu(fileName = "OjasConfig", menuName = "OJAS/Config/Ojas Config", order = 0)]
    public sealed class OjasConfig : ScriptableObject
    {
        [Header("Sliding (GDD 5.1)")]
        [Tooltip("Top horizontal speed while sliding, in units/s.")]
        [Min(0.1f)] public float maxSlideSpeed = 7f;

        [Tooltip("Time to go from 0 to max slide speed, in seconds.")]
        [Min(0.01f)] public float accelerationTime = 0.35f;

        [Tooltip("Time to go from max slide speed to 0 when input is released, in seconds.")]
        [Min(0.01f)] public float decelerationTime = 0.15f;

        [Tooltip("Fraction of ground control available in the air (0.7 = 70%).")]
        [Range(0f, 1f)] public float airControl = 0.7f;

        [Header("Jumping (GDD 5.1)")]
        [Tooltip("Jump height when the button is tapped, in units.")]
        [Min(0.1f)] public float jumpHeightTap = 2.5f;

        [Tooltip("Jump height when the button is held for the full hold time, in units.")]
        [Min(0.1f)] public float jumpHeightHold = 4f;

        [Tooltip("How long holding jump keeps extending the jump, in seconds.")]
        [Min(0f)] public float maxJumpHoldTime = 0.25f;

        [Tooltip("Rigidbody2D gravity scale.")]
        [Min(0.1f)] public float gravityScale = 3f;

        [Tooltip("Time after leaving a ledge in which a jump still works, in seconds.")]
        [Min(0f)] public float coyoteTime = 0.1f;

        [Tooltip("Time before landing in which a pressed jump is remembered, in seconds.")]
        [Min(0f)] public float jumpBufferTime = 0.12f;

        [Tooltip("Maximum downward speed, in units/s.")]
        [Min(0.1f)] public float maxFallSpeed = 18f;

        [Header("Energy (GDD 5.4)")]
        [Tooltip("Full light energy.")]
        [Min(1f)] public float maxEnergy = 100f;

        [Header("Light Strike (GDD 5.12)")]
        [Tooltip("How far in front of Ojas the slash reaches, measured from Ojas's front face, in units.")]
        [Min(0.1f)] public float strikeRange = 1.5f;

        [Tooltip("Height of the slash hit area, in units.")]
        [Min(0.1f)] public float strikeHeight = 1.3f;

        [Tooltip("How long the slash can hit things, in seconds.")]
        [Min(0.01f)] public float strikeDuration = 0.15f;

        [Tooltip("Time from one strike to the next, in seconds.")]
        [Min(0f)] public float strikeCooldown = 0.4f;

        [Tooltip("Damage per strike.")]
        [Min(1)] public int strikeDamage = 1;

        [Tooltip("Knockback speed given to struck enemies, in units/s.")]
        [Min(0f)] public float strikeKnockback = 6f;

        [Tooltip("Small forward lunge on each strike, in units.")]
        [Min(0f)] public float strikeLungeDistance = 0.3f;

        [Tooltip("Time the lunge takes, in seconds.")]
        [Min(0.01f)] public float strikeLungeTime = 0.08f;

        [Tooltip("Freeze-frame when a strike or stomp lands, in seconds.")]
        [Min(0f)] public float hitStopDuration = 0.04f;

        [Header("Stomp (GDD 6.2)")]
        [Tooltip("Damage of landing on an enemy from above.")]
        [Min(1)] public int stompDamage = 1;

        [Tooltip("How high Ojas bounces after a stomp, in units.")]
        [Min(0f)] public float stompBounceHeight = 3f;

        [Tooltip("Ojas counts as above an enemy if its bottom is no more than this below the enemy's top, in units.")]
        [Min(0f)] public float stompTolerance = 0.3f;

        [Header("Taking hits (GDD 5.10)")]
        [Tooltip("Energy lost per enemy hit.")]
        [Min(0f)] public float hitEnergyLoss = 34f;

        [Tooltip("Distance Ojas is knocked back by a hit, in units.")]
        [Min(0f)] public float hitKnockbackDistance = 2f;

        [Tooltip("Time Ojas has no control after a hit, in seconds.")]
        [Min(0f)] public float hitControlLockTime = 0.25f;

        [Tooltip("Invulnerability after a hit (Ojas blinks), in seconds.")]
        [Min(0f)] public float invulnerabilityTime = 1f;

        [Tooltip("White flash on a hit, in seconds.")]
        [Min(0f)] public float hitFlashTime = 0.1f;

        [Header("Ground detection (technical)")]
        [Tooltip("How far below the collider the ground check reaches, in units.")]
        [Min(0.001f)] public float groundCheckDistance = 0.05f;

        [Tooltip("A surface counts as ground only if its normal's Y is at least this (0.7 = slopes up to about 45 degrees).")]
        [Range(0f, 1f)] public float minGroundNormalY = 0.7f;

        [Header("Jump flip - visual only (GDD 5.1)")]
        [Tooltip("Degrees the visual rotates during a jump, in the facing direction.")]
        public float flipAngle = 90f;

        [Tooltip("Duration of the eased flip, in seconds. Snaps to the nearest 90 degrees on landing.")]
        [Min(0.01f)] public float flipDuration = 0.3f;

        [Header("Landing squash - visual only (GDD 5.1)")]
        [Tooltip("Visual scale at full squash strength (X wider, Y shorter).")]
        public Vector2 landingSquashScale = new Vector2(1.25f, 0.75f);

        [Tooltip("Time to spring back to 1 x 1 after landing, in seconds.")]
        [Min(0.01f)] public float squashRecoveryTime = 0.12f;

        [Tooltip("Below this fall speed (units/s), landing does not squash. Full squash at max fall speed.")]
        [Min(0f)] public float minSquashFallSpeed = 2f;

        // Derived values. Pure math, no allocations: safe to call from FixedUpdate.

        /// <summary>Ground acceleration in units/s^2.</summary>
        public float GroundAcceleration => maxSlideSpeed / accelerationTime;

        /// <summary>Ground deceleration in units/s^2.</summary>
        public float GroundDeceleration => maxSlideSpeed / decelerationTime;

        /// <summary>Air acceleration in units/s^2.</summary>
        public float AirAcceleration => GroundAcceleration * airControl;

        /// <summary>Air deceleration in units/s^2 (no input while airborne).</summary>
        public float AirDeceleration => GroundDeceleration * airControl;

        /// <summary>Effective downward gravity for Ojas, in units/s^2 (positive).</summary>
        public float EffectiveGravity => Mathf.Abs(Physics2D.gravity.y) * gravityScale;

        /// <summary>Initial jump velocity that reaches the tap height: v = sqrt(2 g h).</summary>
        public float TapJumpVelocity => Mathf.Sqrt(2f * EffectiveGravity * jumpHeightTap);

        /// <summary>Initial jump velocity that would reach the hold height: v = sqrt(2 g h).</summary>
        public float HoldJumpVelocity => Mathf.Sqrt(2f * EffectiveGravity * jumpHeightHold);

        /// <summary>Launch speed that reaches the given height under Ojas's gravity: v = sqrt(2 g h).</summary>
        public float VelocityForHeight(float height) => Mathf.Sqrt(2f * EffectiveGravity * Mathf.Max(0f, height));

        /// <summary>
        /// 0 to 1 squash strength for a landing at the given downward speed (positive value).
        /// </summary>
        public float SquashStrength(float fallSpeed)
        {
            if (fallSpeed <= minSquashFallSpeed) return 0f;
            return Mathf.Clamp01((fallSpeed - minSquashFallSpeed) / (maxFallSpeed - minSquashFallSpeed));
        }

        private void OnValidate()
        {
            if (jumpHeightHold < jumpHeightTap)
            {
                Debug.LogWarning($"[OjasConfig] '{name}': jumpHeightHold ({jumpHeightHold}) is lower than jumpHeightTap ({jumpHeightTap}). Raising it to match.", this);
                jumpHeightHold = jumpHeightTap;
            }

            if (maxFallSpeed <= minSquashFallSpeed)
            {
                Debug.LogWarning($"[OjasConfig] '{name}': maxFallSpeed must be above minSquashFallSpeed.", this);
                maxFallSpeed = minSquashFallSpeed + 0.1f;
            }
        }
    }
}
