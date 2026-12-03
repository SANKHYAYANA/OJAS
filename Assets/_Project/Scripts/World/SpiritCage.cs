using Ojas.Core;
using Ojas.Systems;
using UnityEngine;

namespace Ojas.World
{
    /// <summary>
    /// A dark cage holding a Light Spirit (GDD 5.13). One Light Strike breaks it and frees the spirit.
    /// Uses a trigger collider on the Breakable layer so Light Strike can find it but Ojas passes through.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    [DisallowMultipleComponent]
    public sealed class SpiritCage : MonoBehaviour, IDamageable
    {
        [SerializeField] private SpriteRenderer[] cageRenderers = System.Array.Empty<SpriteRenderer>();
        [SerializeField] private LightSpirit spirit;
        [SerializeField] private PooledVfx breakVfx;

        private Collider2D hitbox;
        private bool broken;

        public bool IsAlive => !broken;

        private void Awake()
        {
            hitbox = GetComponent<Collider2D>();
            hitbox.isTrigger = true;
            if (spirit == null) Debug.LogError($"[SpiritCage] '{name}': Spirit is not assigned; breaking it frees nothing.", this);
            if (breakVfx == null) Debug.LogError($"[SpiritCage] '{name}': Break VFX is not assigned.", this);
        }

        private void OnEnable() => DamageableRegistry.Register(hitbox, this);

        private void OnDisable() => DamageableRegistry.Unregister(hitbox);

        public bool TakeHit(in HitInfo hit)
        {
            if (broken || hit.Kind != HitKind.LightStrike) return false;
            broken = true;
            hitbox.enabled = false;
            for (int i = 0; i < cageRenderers.Length; i++) if (cageRenderers[i] != null) cageRenderers[i].enabled = false;
            if (PoolManager.Instance != null) PoolManager.Instance.PlayVfx(breakVfx, transform.position);
            AudioManager.PlayAt(GameSound.CageBreak, transform.position);
            if (spirit != null) spirit.Free();
            GameEvents.RaiseSpiritFreed();
            return true;
        }
    }
}
