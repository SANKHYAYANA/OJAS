using Ojas.Core;
using Ojas.Player;
using Ojas.Systems;
using UnityEngine;
using UnityEngine.Pool;

namespace Ojas.Enemies
{
    /// <summary>
    /// A slow dark orb spat by a Shadow Spitter. Arcs under low gravity; hurts Ojas on touch; bursts on
    /// ground; can be destroyed by Light Strike (GDD 6.2). Always returned to its Spitter's pool.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    [DisallowMultipleComponent]
    public sealed class SpitOrb : MonoBehaviour, IDamageable
    {
        private const int MaxHits = 1;

        [SerializeField] private LayerMask groundLayers;
        [SerializeField] private PooledVfx burstVfx;

        private readonly RaycastHit2D[] hits = new RaycastHit2D[MaxHits];
        private ContactFilter2D groundFilter;
        private Rigidbody2D rb;
        private Collider2D hitbox;
        private IObjectPool<SpitOrb> pool;
        private Vector2 velocity;
        private float gravity;
        private float dieAt;
        private bool flying;

        public bool IsAlive => flying;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            // Subscribed once for the object's life (every += or -= on an event allocates); ignored while disabled.
            GameEvents.PlayerRespawned += OnPlayerRespawned;
            hitbox = GetComponent<Collider2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            hitbox.isTrigger = true;
            groundFilter = new ContactFilter2D();
            groundFilter.SetLayerMask(groundLayers);
            groundFilter.useTriggers = false;
            if (groundLayers.value == 0) Debug.LogError($"[SpitOrb] '{name}': Ground Layers is empty; orbs pass through the ground.", this);
            if (burstVfx == null) Debug.LogError($"[SpitOrb] '{name}': Burst VFX is not assigned.", this);
        }

        private void OnEnable()
        {
            DamageableRegistry.Register(hitbox, this);
        }

        private void OnDisable()
        {
            DamageableRegistry.Unregister(hitbox);
        }

        private float damage = 20f;

        internal void Bind(IObjectPool<SpitOrb> owner) => pool = owner;

        internal void Launch(Vector2 position, Vector2 launchVelocity, float orbGravity, float lifetime, float energyDamage)
        {
            damage = energyDamage;
            transform.position = position;
            rb.position = position;
            velocity = launchVelocity;
            gravity = orbGravity;
            dieAt = Time.time + lifetime;
            flying = true;
        }

        private void FixedUpdate()
        {
            if (!flying) return;
            float dt = Time.fixedDeltaTime;
            velocity.y -= gravity * dt;
            Vector2 step = velocity * dt;
            float distance = step.magnitude;
            if (distance > 0f && Physics2D.Raycast(rb.position, step, groundFilter, hits, distance + 0.15f) > 0)
            {
                Burst(hits[0].point, false);
                return;
            }
            rb.MovePosition(rb.position + step);
            if (Time.time >= dieAt) Burst(rb.position, false);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!flying || !other.CompareTag("Player")) return;
            OjasDamage player = OjasDamage.Instance;
            if (player != null) player.Hurt(rb.position, damage);
            Burst(rb.position, false);
        }

        public bool TakeHit(in HitInfo hit)
        {
            if (!flying) return false;
            Burst(rb.position, true);
            return true;
        }

        private void OnDestroy() => GameEvents.PlayerRespawned -= OnPlayerRespawned;

        private void OnPlayerRespawned(Vector2 position)
        {
            if (!isActiveAndEnabled) return; // disabled (pooled or switched off): nothing to reset
            if (flying) Release();
        }

        private void Burst(Vector2 at, bool struck)
        {
            if (PoolManager.Instance != null) PoolManager.Instance.PlayVfx(burstVfx, at);
            AudioManager.PlayAt(GameSound.ProjectileBreak, at, struck ? 1f : 0.6f);
            Release();
        }

        private void Release()
        {
            flying = false;
            if (pool != null) pool.Release(this);
            else gameObject.SetActive(false);
        }
    }
}
