using Ojas.Core;
using Ojas.Player;
using Ojas.Systems;
using UnityEngine;

namespace Ojas.World
{
    /// <summary>
    /// Light orb collectible (GDD 5.11): refills energy, counts toward the level score.
    /// Placed in the level and switched off on collect, so nothing is created or destroyed.
    /// Active orbs sit in a fixed-size registry so the player's <see cref="OrbMagnet"/> can pull nearby ones in
    /// without physics queries or per-orb Update calls.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    [DisallowMultipleComponent]
    public sealed class LightOrb : MonoBehaviour
    {
        private const int MaxActive = 256;

        [SerializeField] private WorldConfig worldConfig;
        [SerializeField] private PooledVfx collectVfx;

        // ---- registry of active orbs (swap-remove, no allocations after load) ----
        private static readonly LightOrb[] active = new LightOrb[MaxActive];
        private static int activeCount;

        /// <summary>Number of active (uncollected, enabled) orbs.</summary>
        public static int ActiveCount => activeCount;
        /// <summary>Active orb by index, 0..ActiveCount-1.</summary>
        public static LightOrb GetActive(int index) => active[index];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRegistry()
        {
            System.Array.Clear(active, 0, MaxActive);
            activeCount = 0;
        }

        private int registryIndex = -1;
        private bool collected;

        // Magnet pull state.
        private Vector3 home;
        private float pullSpeed;

        /// <summary>True while the magnet is pulling this orb.</summary>
        public bool Pulled { get; private set; }

        private void Awake()
        {
            if (worldConfig == null) Debug.LogError($"[LightOrb] '{name}': WorldConfig is not assigned; the orb gives no energy.", this);
            if (collectVfx == null) Debug.LogError($"[LightOrb] '{name}': Collect VFX is not assigned.", this);
            home = transform.position;
        }

        private void OnEnable()
        {
            if (registryIndex >= 0 || activeCount >= MaxActive) return;
            registryIndex = activeCount;
            active[activeCount++] = this;
        }

        private void OnDisable()
        {
            if (registryIndex < 0) return;
            int last = --activeCount;
            LightOrb moved = active[last];
            active[registryIndex] = moved;
            moved.registryIndex = registryIndex;
            active[last] = null;
            registryIndex = -1;
        }

        /// <summary>Shows the orb at a position, ready to collect (orbs dropped by defeated enemies).</summary>
        public void Spawn(Vector3 position)
        {
            transform.position = position;
            home = position;
            Pulled = false;
            pullSpeed = 0f;
            collected = false;
            gameObject.SetActive(true);
        }

        /// <summary>
        /// One magnet step: accelerates toward the target and returns true once close enough to collect.
        /// </summary>
        public bool MagnetStep(Vector3 target, float acceleration, float maxSpeed, float collectDistance, float dt)
        {
            Pulled = true;
            pullSpeed = Mathf.Min(pullSpeed + acceleration * dt, maxSpeed);
            Vector3 p = Vector3.MoveTowards(transform.position, target, pullSpeed * dt);
            transform.position = p;
            float dx = target.x - p.x, dy = target.y - p.y;
            return dx * dx + dy * dy <= collectDistance * collectDistance;
        }

        /// <summary>Puts a pulled (not collected) orb back where it was (player respawned).</summary>
        public void ReturnHome()
        {
            if (!Pulled) return;
            Pulled = false;
            pullSpeed = 0f;
            transform.position = home;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (collected || !other.CompareTag("Player")) return;
            Rigidbody2D body = other.attachedRigidbody;
            OjasEnergy energy = null;
            if (body != null) body.TryGetComponent(out energy);
            Collect(energy);
        }

        /// <summary>Collects the orb (trigger touch or the magnet reaching Ojas).</summary>
        public void Collect(OjasEnergy energy)
        {
            if (collected) return;
            collected = true;
            if (worldConfig != null && energy != null) energy.Add(worldConfig.orbEnergyRefill);

            if (PoolManager.Instance != null) PoolManager.Instance.PlayVfx(collectVfx, transform.position);
            GameEvents.RaiseOrbCollected(); // AudioManager plays the chained orb sound
            Pulled = false;
            pullSpeed = 0f;
            gameObject.SetActive(false);
        }
    }
}
