using Ojas.Core;
using Ojas.Systems;
using UnityEngine;

namespace Ojas.World.Traps
{
    /// <summary>
    /// Cracked wall (GDD 6.1): solid stone with glowing cracks. Light Strike breaks it (stomps don't),
    /// usually opening a secret. Stays broken for the rest of the level.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    [DisallowMultipleComponent]
    public sealed class CrackedWall : MonoBehaviour, IDamageable
    {
        [Tooltip("Light Strikes needed to break it.")]
        [SerializeField, Min(1)] private int health = 1;
        [SerializeField] private SpriteRenderer[] renderers = System.Array.Empty<SpriteRenderer>();
        [SerializeField] private PooledVfx breakVfx;

        private BoxCollider2D box;
        private int remaining;

        public bool IsAlive => remaining > 0;

        private void Awake()
        {
            box = GetComponent<BoxCollider2D>();
            remaining = health;
            if (breakVfx == null) Debug.LogError($"[CrackedWall] '{name}': Break VFX is not assigned.", this);
        }

        private void OnEnable() => DamageableRegistry.Register(box, this);

        private void OnDisable() => DamageableRegistry.Unregister(box);

        public bool TakeHit(in HitInfo hit)
        {
            if (remaining <= 0 || hit.Kind != HitKind.LightStrike) return false;
            remaining -= hit.Damage;
            if (remaining > 0)
            {
                AudioManager.PlayAt(GameSound.WallBreak, transform.position, 0.5f, 1.3f);
                return true;
            }

            box.enabled = false;
            for (int i = 0; i < renderers.Length; i++) if (renderers[i] != null) renderers[i].enabled = false;
            if (PoolManager.Instance != null) PoolManager.Instance.PlayVfx(breakVfx, transform.position);
            AudioManager.PlayAt(GameSound.WallBreak, transform.position);
            CameraShake.Shake(0.15f);
            return true;
        }
    }
}
