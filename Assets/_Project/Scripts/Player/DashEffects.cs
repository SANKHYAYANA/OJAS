using Ojas.Systems;
using UnityEngine;

namespace Ojas.Player
{
    /// <summary>
    /// The feel of the dash, apart from the ghosts and the hit itself: whoosh (pitch climbs along a dash chain), a gold
    /// burst ring where the dash starts, speed lines while dashing, a camera kick and zoom punch, a haptic tap,
    /// a bonk when a wall stops the dash, and a soft "ready" ping + sparkle when the dash recharges.
    /// Event-driven only.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DashEffects : MonoBehaviour
    {
        [SerializeField] private OjasController controller;
        [SerializeField] private OjasAbilities abilities;
        [SerializeField] private DashAttack attack;
        [SerializeField] private PooledVfx burstVfx;
        [SerializeField] private PooledVfx readyVfx;
        [SerializeField] private PooledVfx bonkVfx;
        [Tooltip("Looping speed lines, emitting only while dashing.")]
        [SerializeField] private ParticleSystem speedLines;

        private bool usedSinceReady;

        private void Awake()
        {
            bool valid = controller != null && abilities != null;
            if (!valid) { Debug.LogError($"[DashEffects] '{name}': controller or abilities is not assigned. Disabling.", this); enabled = false; return; }
            if (attack == null) Debug.LogError($"[DashEffects] '{name}': DashAttack is not assigned.", this);
            if (burstVfx == null || readyVfx == null || bonkVfx == null) Debug.LogError($"[DashEffects] '{name}': a VFX is not assigned.", this);
            if (speedLines == null) Debug.LogError($"[DashEffects] '{name}': Speed Lines is not assigned.", this);
            else speedLines.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private void OnEnable()
        {
            if (abilities == null) return;
            abilities.DashStarted += OnDashStarted;
            abilities.DashReady += OnDashReady;
            controller.DashEnded += OnDashEnded;
        }

        private void OnDisable()
        {
            if (abilities == null) return;
            abilities.DashStarted -= OnDashStarted;
            abilities.DashReady -= OnDashReady;
            controller.DashEnded -= OnDashEnded;
        }

        private void OnDashStarted(int dir)
        {
            usedSinceReady = true;
            int chain = attack != null ? attack.Chain : 0;
            AudioManager.Play(GameSound.DashWhoosh, 1f, 1f + 0.07f * Mathf.Min(chain, 6));
            if (PoolManager.Instance != null) PoolManager.Instance.PlayVfx(burstVfx, transform.position, dir < 0, 1f + 0.1f * Mathf.Min(chain, 4));
            if (speedLines != null)
            {
                // Lines stream backwards (world space: Ojas outruns them, so they read as long streaks behind).
                var vel = speedLines.velocityOverLifetime;
                vel.enabled = true;
                vel.space = ParticleSystemSimulationSpace.World;
                vel.x = new ParticleSystem.MinMaxCurve(-dir * 16f);
                vel.y = new ParticleSystem.MinMaxCurve(0f);
                vel.z = new ParticleSystem.MinMaxCurve(0f);
                speedLines.Play(true);
            }
            CameraShake.Kick(new Vector2(dir, 0f), 0.2f); // a power-up move: a stronger kick than a jump
            CameraShake.Shake(0.12f);
            CameraZoomPunch.Punch(0.06f);
            Haptics.Pulse(22, 150);
        }

        private void OnDashEnded(bool fullLength)
        {
            if (speedLines != null) speedLines.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (fullLength || !controller.DashHitWall) return; // blocked hits play their own clang
            // Stopped by a wall: a little bonk.
            AudioManager.Play(GameSound.DashBonk);
            Vector3 at = transform.position + new Vector3(controller.DashDirection * 0.5f, 0f, 0f);
            if (PoolManager.Instance != null) PoolManager.Instance.PlayVfx(bonkVfx, at, controller.DashDirection < 0);
            CameraShake.Shake(0.12f);
            Haptics.Pulse(20, 160);
        }

        private void OnDashReady()
        {
            if (!usedSinceReady) return; // only after a real use (not on unlock)
            usedSinceReady = false;
            AudioManager.Play(GameSound.DashReady);
            if (PoolManager.Instance != null) PoolManager.Instance.PlayVfx(readyVfx, transform.position);
        }
    }
}
