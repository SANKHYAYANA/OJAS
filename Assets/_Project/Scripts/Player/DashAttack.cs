using System;
using Ojas.Core;
using Ojas.Systems;
using UnityEngine;

namespace Ojas.Player
{
    /// <summary>
    /// The dash is an attack: every enemy, enemy projectile or cracked wall Ojas passes through takes a hit.
    /// A dash that defeats something refills the dash at once (dash chain), and each link in a chain hits harder
    /// on the senses (pitch, shake, effects). A blocked hit (Shadow Brute from the front) stops the dash with a clang.
    /// Runs only while dashing; non-alloc overlap queries.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DashAttack : MonoBehaviour
    {
        private const int MaxOverlaps = 12;
        private const float ChainWindow = 1.2f; // a new dash within this time after a dash kill continues the chain

        [SerializeField] private OjasConfig config;
        [SerializeField] private OjasController controller;
        [SerializeField] private OjasAbilities abilities;
        [SerializeField] private OjasEnergy energy;
        [Tooltip("Same layers as the Light Strike: enemy hurtboxes, projectiles, cracked walls.")]
        [SerializeField] private LayerMask hitLayers;
        [SerializeField] private PooledVfx hitVfx;
        [SerializeField] private PooledVfx killVfx;

        /// <summary>Raised when a dash hit lands. Arguments: hit position, chain count (1 = first kill in a chain, 0 = a hit that didn't kill).</summary>
        public event Action<Vector2, int> DashHit;
        /// <summary>Raised when a dash is stopped by a blocked hit.</summary>
        public event Action<Vector2> DashBlocked;

        /// <summary>Kills in the current dash chain (0 when no chain is running).</summary>
        public int Chain => chain;

        private readonly Collider2D[] overlaps = new Collider2D[MaxOverlaps];
        private readonly IDamageable[] alreadyHit = new IDamageable[MaxOverlaps];
        private int alreadyHitCount;
        private ContactFilter2D filter;
        private int chain;
        private float lastKillTime = float.NegativeInfinity;

        private void Awake()
        {
            bool valid = true;
            if (config == null) { Debug.LogError($"[DashAttack] '{name}': OjasConfig is not assigned. Disabling.", this); valid = false; }
            if (controller == null) { Debug.LogError($"[DashAttack] '{name}': OjasController is not assigned. Disabling.", this); valid = false; }
            if (abilities == null) { Debug.LogError($"[DashAttack] '{name}': OjasAbilities is not assigned. Disabling.", this); valid = false; }
            if (energy == null) Debug.LogError($"[DashAttack] '{name}': OjasEnergy is not assigned; dash kills give no energy.", this);
            if (hitLayers.value == 0) Debug.LogError($"[DashAttack] '{name}': Hit Layers is empty; the dash can't hit anything.", this);
            if (hitVfx == null || killVfx == null) Debug.LogError($"[DashAttack] '{name}': hit or kill VFX is not assigned.", this);
            if (!valid) { enabled = false; return; }
            filter = new ContactFilter2D();
            filter.SetLayerMask(hitLayers);
            filter.useTriggers = true;
        }

        private void OnEnable()
        {
            if (abilities != null) abilities.DashStarted += OnDashStarted;
        }

        private void OnDisable()
        {
            if (abilities != null) abilities.DashStarted -= OnDashStarted;
        }

        private void OnDashStarted(int direction)
        {
            alreadyHitCount = 0;
            if (Time.time - lastKillTime > ChainWindow) chain = 0;
            Sweep(); // hit on the press frame too
        }

        private void FixedUpdate()
        {
            if (!controller.IsDashing) return;
            Sweep();
        }

        private void Sweep()
        {
            Vector2 centre = (Vector2)transform.position + new Vector2(controller.DashDirection * 0.15f, 0f);
            int count = Physics2D.OverlapBox(centre, config.dashHitSize, 0f, filter, overlaps);
            for (int i = 0; i < count; i++)
            {
                if (!DamageableRegistry.TryGet(overlaps[i], out IDamageable target)) continue;
                if (target == null || !target.IsAlive || WasHit(target)) continue;
                if (alreadyHitCount < alreadyHit.Length) alreadyHit[alreadyHitCount++] = target;

                Vector2 at = overlaps[i].bounds.center;
                HitInfo hit = new HitInfo(config.dashDamage, HitKind.Dash, transform.position, config.dashKnockback);
                if (!target.TakeHit(in hit))
                {
                    // Blocked (Brute from the front): clang, stop, bounce back.
                    controller.StopDash(false);
                    controller.Knockback(new Vector2(-controller.DashDirection * 7f, 4f), 0.2f);
                    HitStop.Trigger(config.dashHitStop);
                    CameraShake.Shake(0.2f);
                    DashBlocked?.Invoke(at);
                    return;
                }

                bool killed = !target.IsAlive;
                if (PoolManager.Instance != null) PoolManager.Instance.PlayVfx(killed ? killVfx : hitVfx, at, controller.DashDirection < 0, 1f + 0.15f * chain);
                if (killed)
                {
                    chain++;
                    lastKillTime = Time.time;
                    if (energy != null && config.dashKillEnergy > 0f) energy.Add(config.dashKillEnergy);
                    if (config.dashKillRefills) abilities.RefillDash();
                }
                AudioManager.Play(GameSound.DashHit, 1f, 1f + 0.06f * Mathf.Min(chain, 8));
                HitStop.Trigger(config.dashHitStop + 0.01f * Mathf.Min(chain, 3));
                CameraShake.Shake(0.1f + 0.03f * Mathf.Min(chain, 5));
                Haptics.Pulse(killed ? 28 : 18, killed ? 200 : 140);
                DashHit?.Invoke(at, killed ? chain : 0);
            }
        }

        private bool WasHit(IDamageable target)
        {
            for (int i = 0; i < alreadyHitCount; i++)
                if (ReferenceEquals(alreadyHit[i], target)) return true;
            return false;
        }
    }
}
