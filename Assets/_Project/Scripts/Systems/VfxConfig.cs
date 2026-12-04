using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ojas.Systems
{
    /// <summary>Quality presets (GDD 12.8).</summary>
    public enum QualityLevel { Low = 0, Medium = 1, High = 2 }

    /// <summary>
    /// One particle effect's values. OJAS > Build > Prefabs builds every effect prefab from these, so tuning
    /// happens here (edit the asset, then rebuild the prefabs). Counts and rates are the High-quality values;
    /// QualityManager scales them down for Medium and Low at runtime.
    /// </summary>
    [Serializable]
    public sealed class VfxSpec
    {
        public string name;
        [Tooltip("Material in Art/Materials (VFX_GlowDot, VFX_GlowAdd, VFX_Smoke, VFX_Spark, VFX_Slash, VFX_Leaf, VFX_Shard).")]
        public string material = "VFX_GlowDot";
        [Tooltip("Particles in the burst (one-shot effects).")]
        [Min(0)] public int count;
        [Tooltip("Particles per second (looping effects).")]
        [Min(0f)] public float rate;
        [Tooltip("Particles per unit moved (trails).")]
        [Min(0f)] public float ratePerUnit;
        public Vector2 lifetime = new Vector2(0.3f, 0.6f);
        public Vector2 speed = new Vector2(1f, 2f);
        public Vector2 size = new Vector2(0.1f, 0.2f);
        public Color colorA = Color.white;
        public Color colorB = Color.white;
        [Tooltip("Emit from a circle of this radius (or the cone's base).")]
        [Min(0f)] public float radius = 0.1f;
        [Tooltip("Emit only from the circle's edge (rings).")]
        public bool edgeOnly;
        [Tooltip("Gravity multiplier (negative rises).")]
        public float gravity;
        [Tooltip("Cone half-angle in degrees, pointing up. 0 = circle (all directions).")]
        [Range(0f, 90f)] public float coneAngle;
        [Tooltip("Random start rotation range, in degrees.")]
        public float rotation;
        [Tooltip("Spin over lifetime, in degrees/s (leaves, debris).")]
        public float spin;
        [Tooltip("Stretched along velocity (sparks, shards).")]
        public bool stretch;
        [Tooltip("Start delay in seconds (layered effects, e.g. smoke turning into light).")]
        [Min(0f)] public float delay;
        [Tooltip("Pull toward the centre (negative) or push out (positive) over the lifetime, in units/s.")]
        public float radialPull;
        [Tooltip("Wobble (noise strength). 0 = off.")]
        [Min(0f)] public float noise;
        [Tooltip("Cap on live particles. 0 = worked out from count and rate. Never above 50 (CLAUDE.md).")]
        [Range(0, 50)] public int maxParticles;
        [Tooltip("Sorting order. 0 = the VFX default (30).")]
        public int sortingOrder;
    }

    /// <summary>
    /// All particle-effect values (CLAUDE.md: effects are configured, pooled and scaled by quality level).
    /// </summary>
    [CreateAssetMenu(fileName = "VfxConfig", menuName = "OJAS/Config/VFX Config", order = 5)]
    public sealed class VfxConfig : ScriptableObject
    {
        [Header("Quality scaling (particle counts and rates)")]
        [Range(0.1f, 1f)] public float lowScale = 0.45f;
        [Range(0.1f, 1f)] public float mediumScale = 0.8f;
        [Range(0.1f, 1f)] public float highScale = 1f;

        [Header("Ojas")]
        [Tooltip("Landing dust starts at this fall speed (units/s).")]
        [Min(0f)] public float landDustMinFallSpeed = 3f;
        [Tooltip("Landing dust is at its biggest from this fall speed (units/s).")]
        [Min(0.1f)] public float landDustFullFallSpeed = 18f;
        [Tooltip("Dust size multiplier at the smallest and the biggest landing.")]
        public Vector2 landDustIntensity = new Vector2(0.35f, 2f);
        [Tooltip("Slide sparks when Ojas reverses on the ground faster than this (units/s).")]
        [Min(0f)] public float slideSparkMinSpeed = 4f;
        [Min(0f)] public float slideSparkCooldown = 0.25f;

        [Header("Bloom cost per quality (Low has no post-processing)")]
        [Tooltip("Bloom blur iterations on Medium. Each one costs a few full-screen passes; 4 keeps the glow under the draw-call budget.")]
        [Range(1, 8)] public int mediumBloomIterations = 4;
        [Tooltip("Medium renders Bloom at quarter resolution (cheaper fill on phones).")]
        public bool mediumBloomQuarterRes = true;
        [Range(1, 8)] public int highBloomIterations = 5;
        public bool highBloomQuarterRes = false;

        [Header("Shard flash")]
        public Color flashColor = new Color(1f, 0.85f, 0.5f, 1f);
        [Range(0f, 1f)] public float flashAlpha = 0.45f;
        [Min(0.01f)] public float flashTime = 0.3f;

        [Header("Lantern flicker")]
        [Range(0f, 0.5f)] public float lanternFlicker = 0.15f;
        [Min(0f)] public float lanternFlickerSpeed = 5f;

        [Header("Swinging log")]
        [Tooltip("End-of-swing dust only plays within this distance of the camera (units).")]
        [Min(0f)] public float logDustRange = 16f;

        [Header("Effect definitions (read by OJAS > Build > Prefabs)")]
        public List<VfxSpec> effects = new List<VfxSpec>();

        /// <summary>Particle count/rate multiplier for a quality level.</summary>
        public float Scale(QualityLevel level) => level == QualityLevel.Low ? lowScale : level == QualityLevel.Medium ? mediumScale : highScale;

        /// <summary>Finds an effect by name (editor build time; not for per-frame use).</summary>
        public VfxSpec Find(string effectName)
        {
            for (int i = 0; i < effects.Count; i++) if (effects[i] != null && effects[i].name == effectName) return effects[i];
            return null;
        }
    }
}
