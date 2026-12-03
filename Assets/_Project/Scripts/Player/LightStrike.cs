using Ojas.Core;
using Ojas.Systems;
using UnityEngine;

namespace Ojas.Player
{
    /// <summary>
    /// Light Strike (GDD 5.12): a short golden slash in front of Ojas. Hits each target once per strike,
    /// with a small forward lunge, hit-stop and knockback. All values come from OjasConfig.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LightStrike : MonoBehaviour
    {
        private const int MaxOverlaps = 8;

        [SerializeField] private OjasConfig config;
        [SerializeField] private InputReader input;
        [SerializeField] private OjasController controller;
        [SerializeField] private BoxCollider2D body;
        [Tooltip("Layers the slash can hit: enemy hurtboxes, enemy projectiles, cracked walls.")]
        [SerializeField] private LayerMask hitLayers;
        [SerializeField] private PooledVfx slashVfx;
        [SerializeField] private PooledVfx hitVfx;

        /// <summary>Raised when a strike starts. Argument: facing direction (+1 right, -1 left).</summary>
        public event System.Action<int> Struck;

        private readonly Collider2D[] overlaps = new Collider2D[MaxOverlaps];
        private readonly IDamageable[] alreadyHit = new IDamageable[MaxOverlaps];
        private int alreadyHitCount;
        private ContactFilter2D filter;

        private bool active;
        private float activeUntil;
        private float readyAt;
        private int strikeFacing = 1;
        private bool landedThisStrike;

        private void Awake()
        {
            bool valid = true;
            if (config == null) { Debug.LogError($"[LightStrike] '{name}': OjasConfig is not assigned. Disabling.", this); valid = false; }
            if (input == null) { Debug.LogError($"[LightStrike] '{name}': InputReader is not assigned. Disabling.", this); valid = false; }
            if (controller == null) { Debug.LogError($"[LightStrike] '{name}': OjasController is not assigned. Disabling.", this); valid = false; }
            if (body == null) { Debug.LogError($"[LightStrike] '{name}': Body collider is not assigned. Disabling.", this); valid = false; }
            if (hitLayers.value == 0) Debug.LogError($"[LightStrike] '{name}': Hit Layers is empty; the slash can't hit anything.", this);
            if (slashVfx == null || hitVfx == null) Debug.LogError($"[LightStrike] '{name}': Slash or hit VFX is not assigned.", this);
            if (!valid) { enabled = false; return; }

            filter = new ContactFilter2D();
            filter.SetLayerMask(hitLayers);
            filter.useTriggers = true;
        }

        private void OnEnable()
        {
            if (input != null) input.AttackPressed += OnAttackPressed;
        }

        private void OnDisable()
        {
            if (input != null) input.AttackPressed -= OnAttackPressed;
            active = false;
        }

        private void OnAttackPressed()
        {
            float now = Time.time;
            if (now < readyAt || !controller.InputEnabled) return;
            OjasDamage damage = OjasDamage.Instance;
            if (damage != null && damage.IsDead) return;

            readyAt = now + config.strikeCooldown;
            activeUntil = now + config.strikeDuration;
            active = true;
            landedThisStrike = false;
            alreadyHitCount = 0;
            strikeFacing = controller.FacingDirection;

            controller.Lunge(config.strikeLungeDistance, config.strikeLungeTime);
            AudioManager.Play(GameSound.LightStrike);
            if (PoolManager.Instance != null)
            {
                Vector3 front = transform.position + new Vector3(strikeFacing * (body.size.x * 0.5f + config.strikeRange * 0.45f), 0f, 0f);
                PoolManager.Instance.PlayVfx(slashVfx, front, strikeFacing < 0);
            }
            Struck?.Invoke(strikeFacing);
            Sweep(); // hit on the press frame too, so close enemies never slip through
        }

        private void FixedUpdate()
        {
            if (!active) return;
            if (Time.time > activeUntil) { active = false; return; }
            Sweep();
        }

        private void Sweep()
        {
            float halfBody = body.size.x * 0.5f;
            Vector2 center = (Vector2)transform.position + new Vector2(strikeFacing * (halfBody + config.strikeRange * 0.5f), 0f);
            Vector2 size = new Vector2(config.strikeRange, config.strikeHeight);
            int count = Physics2D.OverlapBox(center, size, 0f, filter, overlaps);

            for (int i = 0; i < count; i++)
            {
                if (!DamageableRegistry.TryGet(overlaps[i], out IDamageable target)) continue;
                if (target == null || !target.IsAlive || WasHit(target)) continue;
                if (alreadyHitCount < alreadyHit.Length) alreadyHit[alreadyHitCount++] = target;

                HitInfo hit = new HitInfo(config.strikeDamage, HitKind.LightStrike, transform.position, config.strikeKnockback);
                if (!target.TakeHit(in hit)) continue;

                if (PoolManager.Instance != null) PoolManager.Instance.PlayVfx(hitVfx, overlaps[i].bounds.center);
                if (!landedThisStrike)
                {
                    landedThisStrike = true;
                    AudioManager.Play(GameSound.LightStrikeHit);
                    HitStop.Trigger(config.hitStopDuration);
                    CameraShake.Shake(0.08f);
                }
            }
        }

        private bool WasHit(IDamageable target)
        {
            for (int i = 0; i < alreadyHitCount; i++)
                if (ReferenceEquals(alreadyHit[i], target)) return true;
            return false;
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (config == null || body == null) return;
            int f = Application.isPlaying ? strikeFacing : 1;
            Gizmos.color = new Color(1f, 0.8f, 0.2f, 0.6f);
            Vector3 c = transform.position + new Vector3(f * (body.size.x * 0.5f + config.strikeRange * 0.5f), 0f, 0f);
            Gizmos.DrawWireCube(c, new Vector3(config.strikeRange, config.strikeHeight, 0f));
        }
#endif
    }
}
