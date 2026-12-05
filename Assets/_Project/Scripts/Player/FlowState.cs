using System;
using Ojas.Systems;
using UnityEngine;

namespace Ojas.Player
{
    /// <summary>
    /// "Flow": keeping near top speed (running, jumping, dashing) for a couple of seconds builds a 0..1 flow level.
    /// Flow thickens the ember trail, lights foot sparks, makes the sun emblem blaze and warms the music a little.
    /// Slowing down lets it fade. Checks speed in FixedUpdate (a few float ops); effects change only when the
    /// level crosses steps, never with per-frame allocations.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FlowState : MonoBehaviour
    {
        [SerializeField] private OjasController controller;
        [SerializeField] private OjasFace face;
        [Tooltip("Flow runs only where the scene turns the feel systems on.")]
        [SerializeField] private OjasAbilities abilities;
        [Tooltip("The ember trail: emission per unit scales up with flow.")]
        [SerializeField] private ParticleSystem trail;
        [Tooltip("Looping sparks at the feet, on only in strong flow.")]
        [SerializeField] private ParticleSystem footSparks;

        [Header("Tuning")]
        [Tooltip("Counts as fast at this fraction of max slide speed or more.")]
        [SerializeField, Range(0.5f, 1f)] private float fastFraction = 0.9f;
        [Tooltip("Seconds of fast movement to reach full flow.")]
        [SerializeField, Min(0.1f)] private float buildTime = 2.2f;
        [Tooltip("Seconds to lose full flow when slow.")]
        [SerializeField, Min(0.1f)] private float fadeTime = 0.6f;
        [Tooltip("Trail emission multiplier at full flow.")]
        [SerializeField, Min(1f)] private float trailBoost = 2.6f;
        [Tooltip("Flow above this lights the foot sparks and plays the flow sound once.")]
        [SerializeField, Range(0f, 1f)] private float sparkThreshold = 0.85f;
        [Tooltip("How much the music's light layer rises at full flow.")]
        [SerializeField, Range(0f, 1f)] private float musicLift = 0.3f;

        /// <summary>Raised when strong flow starts (true) or ends (false).</summary>
        public event Action<bool> FlowChanged;

        public float Level => level;

        private float level;
        private float baseTrailRate;
        private bool strong;
        private int appliedStep = -1;

        private void Awake()
        {
            if (controller == null) { Debug.LogError($"[FlowState] '{name}': OjasController is not assigned. Disabling.", this); enabled = false; return; }
            if (face == null) Debug.LogError($"[FlowState] '{name}': OjasFace is not assigned; no emblem blaze.", this);
            if (trail == null) Debug.LogError($"[FlowState] '{name}': Trail is not assigned; no trail boost.", this);
            else baseTrailRate = trail.emission.rateOverDistanceMultiplier;
            if (footSparks != null) footSparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private void Start()
        {
            if (abilities == null || !abilities.FeelSystemsOn) enabled = false; // off in this scene
        }

        private void OnEnable() { if (controller != null) controller.Respawned += ResetFlow; }
        private void OnDisable() { if (controller != null) controller.Respawned -= ResetFlow; }

        private void ResetFlow()
        {
            level = 0f;
            Apply(true);
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            float max = controller.Config.maxSlideSpeed;
            bool fast = controller.IsDashing || Mathf.Abs(controller.Velocity.x) >= max * fastFraction;
            float before = level;
            level = fast ? Mathf.Min(1f, level + dt / buildTime) : Mathf.Max(0f, level - dt / fadeTime);
            if (level != before) Apply(false);
        }

        private void Apply(bool force)
        {
            // Effects update in 10% steps (no work while the level sits still).
            int step = Mathf.RoundToInt(level * 10f);
            if (step != appliedStep || force)
            {
                appliedStep = step;
                float k = step / 10f;
                if (trail != null)
                {
                    var em = trail.emission;
                    em.rateOverDistanceMultiplier = baseTrailRate * Mathf.Lerp(1f, trailBoost, k * QualityManager.ParticleScale);
                }
                if (face != null) face.SetFlow(k);
                if (AudioManager.Instance != null) AudioManager.Instance.SetFlowLift(k * musicLift);
            }

            bool nowStrong = level >= sparkThreshold;
            if (nowStrong == strong) return;
            strong = nowStrong;
            if (footSparks != null)
            {
                if (strong && QualityManager.Current != Ojas.Systems.QualityLevel.Low) footSparks.Play(true);
                else footSparks.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
            if (strong) { AudioManager.Play(GameSound.FlowStart); Haptics.Pulse(10, 60); }
            FlowChanged?.Invoke(strong);
        }
    }
}
