using Ojas.Systems;
using UnityEngine;

namespace Ojas.Player
{
    /// <summary>
    /// Ojas's movement particles (pooled): a puff on jump, landing dust scaled by fall speed, and sparks when
    /// Ojas reverses on the ground at speed. The glowing trail is a looping system on the prefab.
    /// Event-driven, except a cheap direction check in FixedUpdate.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class OjasEffects : MonoBehaviour
    {
        private const float FeetOffset = 0.5f; // Ojas is 1 x 1, pivot at the centre

        [SerializeField] private OjasController controller;
        [SerializeField] private VfxConfig config;
        [SerializeField] private PooledVfx jumpPuff;
        [SerializeField] private PooledVfx landDust;
        [SerializeField] private PooledVfx slideSparks;

        private const float StartDustSpeed = 2.5f; // units/s: crossing this from a standstill kicks up dust
        private const float StopSpeed = 0.6f;

        private int lastFacing;
        private bool running;
        private float sparkReadyTime;

        private void Awake()
        {
            bool valid = true;
            if (controller == null) { Debug.LogError($"[OjasEffects] '{name}': OjasController is not assigned. Disabling.", this); valid = false; }
            if (config == null) { Debug.LogError($"[OjasEffects] '{name}': VfxConfig is not assigned. Disabling.", this); valid = false; }
            if (jumpPuff == null || landDust == null || slideSparks == null) Debug.LogError($"[OjasEffects] '{name}': a movement VFX is not assigned; it won't play.", this);
            if (!valid) enabled = false;
        }

        private void OnEnable()
        {
            if (controller == null) return;
            controller.Jumped += OnJumped;
            controller.Landed += OnLanded;
            lastFacing = controller.FacingDirection;
        }

        private void OnDisable()
        {
            if (controller == null) return;
            controller.Jumped -= OnJumped;
            controller.Landed -= OnLanded;
        }

        private Vector3 Feet => transform.position + Vector3.down * FeetOffset;

        private void OnJumped() => Play(jumpPuff, Feet, false, 1f);

        private void OnLanded(float fallSpeed)
        {
            if (fallSpeed < config.landDustMinFallSpeed) return;
            float t = Mathf.InverseLerp(config.landDustMinFallSpeed, config.landDustFullFallSpeed, fallSpeed);
            Play(landDust, Feet, false, Mathf.Lerp(config.landDustIntensity.x, config.landDustIntensity.y, t));
        }

        private void FixedUpdate()
        {
            CheckStartDust();

            int facing = controller.FacingDirection;
            if (facing == lastFacing) return;
            lastFacing = facing;
            // Reversing while still sliding the old way: sparks fly back from the feet.
            float vx = controller.Velocity.x;
            if (!controller.IsGrounded || vx * facing >= 0f || Mathf.Abs(vx) < config.slideSparkMinSpeed) return;
            if (Time.time < sparkReadyTime) return;
            sparkReadyTime = Time.time + config.slideSparkCooldown;
            Play(slideSparks, Feet, vx < 0f, 1f);
        }

        // A small puff behind the feet when Ojas starts running from a standstill.
        private void CheckStartDust()
        {
            float speed = Mathf.Abs(controller.Velocity.x);
            if (!controller.IsGrounded) { running = speed > StopSpeed; return; }
            if (!running && speed > StartDustSpeed)
            {
                running = true;
                Play(jumpPuff, Feet - Vector3.right * (controller.FacingDirection * 0.3f), controller.FacingDirection > 0, 0.45f);
            }
            else if (running && speed < StopSpeed) running = false;
        }

        private static void Play(PooledVfx vfx, Vector3 position, bool flip, float intensity)
        {
            if (vfx != null && PoolManager.Instance != null) PoolManager.Instance.PlayVfx(vfx, position, flip, intensity);
        }
    }
}
