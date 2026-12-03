using UnityEngine;
using UnityEngine.Pool;

namespace Ojas.Systems
{
    /// <summary>
    /// A one-shot particle effect owned by PoolManager. Returns itself to its pool when the particles finish.
    /// Burst sizes follow the quality level and an optional intensity (e.g. landing dust by fall speed).
    /// </summary>
    [RequireComponent(typeof(ParticleSystem))]
    [DisallowMultipleComponent]
    public sealed class PooledVfx : MonoBehaviour
    {
        private const int MaxParticlesPerSystem = 50; // CLAUDE.md mobile cap

        private ParticleSystem particles;
        private ParticleSystem[] systems;     // this one and its children (layered effects)
        private ParticleSystemRenderer[] renderers;
        private short[] baseBurst;            // first burst count of each system (-1 = no burst)
        private IObjectPool<PooledVfx> pool;

        private void Awake()
        {
            particles = GetComponent<ParticleSystem>();
            ParticleSystem.MainModule main = particles.main;
            main.stopAction = ParticleSystemStopAction.Callback; // calls OnParticleSystemStopped
            main.playOnAwake = false;

            systems = GetComponentsInChildren<ParticleSystem>(true);
            renderers = new ParticleSystemRenderer[systems.Length];
            baseBurst = new short[systems.Length];
            for (int i = 0; i < systems.Length; i++)
            {
                renderers[i] = systems[i].GetComponent<ParticleSystemRenderer>();
                ParticleSystem.EmissionModule em = systems[i].emission;
                baseBurst[i] = em.burstCount > 0 ? (short)em.GetBurst(0).count.constant : (short)-1;
                // The root's stop callback must wait for every layer, so no child may outlive it.
                if (i > 0)
                {
                    ParticleSystem.MainModule cm = systems[i].main;
                    cm.playOnAwake = false;
                }
            }
        }

        internal void Bind(IObjectPool<PooledVfx> owner) => pool = owner;

        internal void PlayAt(Vector3 position, bool flipX, float intensity)
        {
            transform.position = position;
            float scale = QualityManager.ParticleScale * Mathf.Max(0f, intensity);
            for (int i = 0; i < systems.Length; i++)
            {
                // Mirror directional effects (slash arcs, slide sparks) for left-facing actions.
                if (renderers[i] != null) renderers[i].flip = flipX ? Vector3.right : Vector3.zero;
                if (baseBurst[i] < 0) continue;
                ParticleSystem.EmissionModule em = systems[i].emission;
                ParticleSystem.Burst b = em.GetBurst(0);
                int count = Mathf.Clamp(Mathf.RoundToInt(baseBurst[i] * scale), 1, MaxParticlesPerSystem);
                b.count = count;
                em.SetBurst(0, b);
                ParticleSystem.MainModule m = systems[i].main;
                if (m.maxParticles < count) m.maxParticles = count;
            }
            particles.Play(true);
        }

        private void OnParticleSystemStopped()
        {
            if (pool != null) pool.Release(this);
            else gameObject.SetActive(false);
        }
    }
}
