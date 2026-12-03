using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace Ojas.Systems
{
    /// <summary>
    /// Object pools for one-shot VFX. Pools are built and pre-warmed at level load so gameplay never instantiates.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PoolManager : MonoBehaviour
    {
        [Serializable]
        private struct VfxPoolEntry
        {
            public PooledVfx prefab;
            [Min(0)] public int prewarm;
            [Min(1)] public int maxSize;
        }

        public static PoolManager Instance { get; private set; }

        [SerializeField] private VfxPoolEntry[] vfxPools = Array.Empty<VfxPoolEntry>();

        private readonly Dictionary<PooledVfx, ObjectPool<PooledVfx>> pools = new Dictionary<PooledVfx, ObjectPool<PooledVfx>>();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogError($"[PoolManager] A second PoolManager on '{name}' was disabled. Keep one per scene.", this);
                enabled = false;
                return;
            }
            Instance = this;

            for (int i = 0; i < vfxPools.Length; i++)
            {
                VfxPoolEntry entry = vfxPools[i];
                if (entry.prefab == null)
                {
                    Debug.LogError($"[PoolManager] VFX pool entry {i} has no prefab. Skipped.", this);
                    continue;
                }
                if (pools.ContainsKey(entry.prefab)) continue;
                pools.Add(entry.prefab, CreatePool(entry));
            }
        }

        private ObjectPool<PooledVfx> CreatePool(VfxPoolEntry entry)
        {
            PooledVfx prefab = entry.prefab;
            ObjectPool<PooledVfx> pool = null;
            pool = new ObjectPool<PooledVfx>(
                createFunc: () =>
                {
                    PooledVfx instance = Instantiate(prefab, transform);
                    instance.Bind(pool);
                    instance.gameObject.SetActive(false);
                    return instance;
                },
                actionOnGet: v => v.gameObject.SetActive(true),
                actionOnRelease: v => v.gameObject.SetActive(false),
                actionOnDestroy: v => { if (v != null) Destroy(v.gameObject); },
                collectionCheck: false,
                defaultCapacity: Mathf.Max(1, entry.prewarm),
                maxSize: Mathf.Max(1, entry.maxSize));

            // Pre-warm: create instances now, during load.
            int count = Mathf.Min(entry.prewarm, entry.maxSize);
            PooledVfx[] warm = new PooledVfx[count];
            for (int i = 0; i < count; i++) warm[i] = pool.Get();
            for (int i = 0; i < count; i++) pool.Release(warm[i]);
            return pool;
        }

        /// <summary>Plays a pooled one-shot effect. Intensity scales its burst sizes (1 = as authored). Does nothing if the prefab has no pool.</summary>
        public void PlayVfx(PooledVfx prefab, Vector3 position, bool flipX = false, float intensity = 1f)
        {
            if (prefab == null) return;
            if (!pools.TryGetValue(prefab, out ObjectPool<PooledVfx> pool))
            {
                Debug.LogError($"[PoolManager] No pool for VFX '{prefab.name}'. Add it to the PoolManager list.", this);
                return;
            }
            pool.Get().PlayAt(position, flipX, intensity);
        }

        private void OnEnable() => Application.lowMemory += OnLowMemory;

        private void OnDisable() => Application.lowMemory -= OnLowMemory;

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void OnLowMemory()
        {
            // Drop idle pooled objects; active effects finish and are destroyed if over capacity.
            foreach (ObjectPool<PooledVfx> pool in pools.Values) pool.Clear();
            Resources.UnloadUnusedAssets();
        }
    }
}
