using UnityEngine;
using UnityEngine.Pool;

namespace Ojas.Systems
{
    /// <summary>
    /// A one-shot particle effect owned by PoolManager. Returns itself to its pool when the particles finish.
    /// </summary>
    [RequireComponent(typeof(ParticleSystem))]
    [DisallowMultipleComponent]
    public sealed class PooledVfx : MonoBehaviour
    {
        private ParticleSystem particles;
        private ParticleSystemRenderer particleRenderer;
        private IObjectPool<PooledVfx> pool;

        private void Awake()
        {
            particles = GetComponent<ParticleSystem>();
            particleRenderer = GetComponent<ParticleSystemRenderer>();
            ParticleSystem.MainModule main = particles.main;
            main.stopAction = ParticleSystemStopAction.Callback; // calls OnParticleSystemStopped
            main.playOnAwake = false;
        }

        internal void Bind(IObjectPool<PooledVfx> owner) => pool = owner;

        internal void PlayAt(Vector3 position, bool flipX)
        {
            transform.position = position;
            // Mirror directional effects (slash arcs) for left-facing attacks.
            if (particleRenderer != null) particleRenderer.flip = flipX ? Vector3.right : Vector3.zero;
            particles.Play(true);
        }

        private void OnParticleSystemStopped()
        {
            if (pool != null) pool.Release(this);
            else gameObject.SetActive(false);
        }
    }
}
