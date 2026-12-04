using UnityEngine;

namespace Ojas.Systems
{
    /// <summary>
    /// Scales a looping particle system's rates and particle cap by the quality level (QualityManager).
    /// Optionally switches it off on Low (purely decorative effects).
    /// </summary>
    [RequireComponent(typeof(ParticleSystem))]
    [DisallowMultipleComponent]
    public sealed class QualityScaledParticles : MonoBehaviour
    {
        [Tooltip("Turn this effect off completely on Low quality.")]
        [SerializeField] private bool offOnLow;

        private ParticleSystem particles;
        private float baseRate;
        private float baseRatePerUnit;
        private int baseMax;

        private void Awake()
        {
            particles = GetComponent<ParticleSystem>();
            // Subscribed once for the object's life: pooled effects switch on and off during play, and every
            // += or -= on an event allocates (a new delegate and a new invocation list).
            QualityManager.Changed += OnQualityChanged;
            ParticleSystem.EmissionModule em = particles.emission;
            baseRate = em.rateOverTimeMultiplier;
            baseRatePerUnit = em.rateOverDistanceMultiplier;
            baseMax = particles.main.maxParticles;
        }

        private void OnEnable() => Apply(QualityManager.Current);

        private void OnDestroy() => QualityManager.Changed -= OnQualityChanged;

        private void OnQualityChanged(QualityLevel level) => Apply(level);

        private void Apply(QualityLevel level)
        {
            if (particles == null) return;
            float scale = QualityManager.ParticleScale;
            ParticleSystem.EmissionModule em = particles.emission;
            bool on = !(offOnLow && level == QualityLevel.Low);
            em.enabled = on;
            em.rateOverTimeMultiplier = baseRate * scale;
            em.rateOverDistanceMultiplier = baseRatePerUnit * scale;
            ParticleSystem.MainModule main = particles.main;
            main.maxParticles = Mathf.Max(1, Mathf.RoundToInt(baseMax * scale));
            if (!on) particles.Clear(false);
        }
    }
}
