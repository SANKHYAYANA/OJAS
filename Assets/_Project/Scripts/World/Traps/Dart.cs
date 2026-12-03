using Ojas.Player;
using Ojas.Systems;
using UnityEngine;
using UnityEngine.Pool;

namespace Ojas.World.Traps
{
    /// <summary>
    /// A dart from a DartShooter. Flies straight; hurts Ojas on touch (an enemy-style hit, GDD 5.10);
    /// stops at walls. Always returned to its shooter's pool, never destroyed.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    [DisallowMultipleComponent]
    public sealed class Dart : MonoBehaviour
    {
        private const int MaxHits = 1;

        [SerializeField] private LayerMask wallLayers;
        [SerializeField] private PooledVfx impactVfx;
        [Tooltip("Optional smoke trail (child, world space); cleared each launch so it never streaks from the last hit.")]
        [SerializeField] private ParticleSystem trail;

        private readonly RaycastHit2D[] hits = new RaycastHit2D[MaxHits];
        private ContactFilter2D wallFilter;
        private Rigidbody2D rb;
        private IObjectPool<Dart> pool;
        private Vector2 velocity;
        private float travelled;
        private float maxDistance;
        private bool flying;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            wallFilter = new ContactFilter2D();
            wallFilter.SetLayerMask(wallLayers);
            wallFilter.useTriggers = false;
            if (wallLayers.value == 0) Debug.LogError($"[Dart] '{name}': Wall Layers is empty; darts fly through walls.", this);
        }

        internal void Bind(IObjectPool<Dart> owner) => pool = owner;

        internal void Launch(TrapConfig config, Vector3 position, Vector3 direction)
        {
            transform.position = position;
            transform.right = direction;
            rb.position = position;
            velocity = (Vector2)direction.normalized * config.dartSpeed;
            maxDistance = config.dartMaxDistance;
            travelled = 0f;
            flying = true;
            if (trail != null) { trail.Clear(true); trail.Play(true); }
        }

        private void FixedUpdate()
        {
            if (!flying) return;
            Vector2 step = velocity * Time.fixedDeltaTime;
            Vector2 from = rb.position;
            int count = Physics2D.Raycast(from, velocity, wallFilter, hits, step.magnitude + 0.25f);
            if (count > 0)
            {
                if (PoolManager.Instance != null) PoolManager.Instance.PlayVfx(impactVfx, hits[0].point);
                Release();
                return;
            }
            rb.MovePosition(from + step);
            travelled += step.magnitude;
            if (travelled >= maxDistance) Release();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!flying || !other.CompareTag("Player")) return;
            OjasDamage player = OjasDamage.Instance;
            if (player != null) player.Hurt(rb.position - velocity.normalized); // knock Ojas along the dart's path
            if (PoolManager.Instance != null) PoolManager.Instance.PlayVfx(impactVfx, rb.position);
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
