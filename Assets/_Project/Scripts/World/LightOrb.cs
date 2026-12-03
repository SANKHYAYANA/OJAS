using Ojas.Core;
using Ojas.Player;
using Ojas.Systems;
using UnityEngine;

namespace Ojas.World
{
    /// <summary>
    /// Light orb collectible (GDD 5.11): refills energy, counts toward the level score.
    /// Placed in the level and switched off on collect, so nothing is created or destroyed.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    [DisallowMultipleComponent]
    public sealed class LightOrb : MonoBehaviour
    {
        [SerializeField] private WorldConfig worldConfig;
        [SerializeField] private PooledVfx collectVfx;

        private bool collected;

        private void Awake()
        {
            if (worldConfig == null) Debug.LogError($"[LightOrb] '{name}': WorldConfig is not assigned; the orb gives no energy.", this);
            if (collectVfx == null) Debug.LogError($"[LightOrb] '{name}': Collect VFX is not assigned.", this);
        }

        /// <summary>Shows the orb at a position, ready to collect (orbs dropped by defeated enemies).</summary>
        public void Spawn(Vector3 position)
        {
            transform.position = position;
            collected = false;
            gameObject.SetActive(true);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (collected || !other.CompareTag("Player")) return;
            collected = true;

            Rigidbody2D body = other.attachedRigidbody;
            if (worldConfig != null && body != null && body.TryGetComponent(out OjasEnergy energy))
                energy.Add(worldConfig.orbEnergyRefill);

            if (PoolManager.Instance != null) PoolManager.Instance.PlayVfx(collectVfx, transform.position);
            GameEvents.RaiseOrbCollected(); // AudioManager plays the chained orb sound
            gameObject.SetActive(false);
        }
    }
}
