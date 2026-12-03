using Ojas.Core;
using Ojas.Systems;
using UnityEngine;

namespace Ojas.World
{
    /// <summary>
    /// Surya Shard collectible (GDD 5.11): 3 per level, each with its own index (0 to 2).
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    [DisallowMultipleComponent]
    public sealed class SuryaShard : MonoBehaviour
    {
        [Tooltip("0 = main path, 1 = detour, 2 = hidden (GDD 7.1).")]
        [SerializeField, Range(0, 2)] private int shardIndex;
        [SerializeField] private PooledVfx collectVfx;

        public int ShardIndex => shardIndex;

        private bool collected;

        private void Awake()
        {
            if (collectVfx == null) Debug.LogError($"[SuryaShard] '{name}': Collect VFX is not assigned.", this);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (collected || !other.CompareTag("Player")) return;
            collected = true;

            if (PoolManager.Instance != null) PoolManager.Instance.PlayVfx(collectVfx, transform.position);
            ScreenFlash.Flash();
            GameEvents.RaiseShardCollected(shardIndex); // AudioManager plays the shard sound
            gameObject.SetActive(false);
        }
    }
}
