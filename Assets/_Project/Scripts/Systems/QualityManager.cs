using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Ojas.Systems
{
    /// <summary>
    /// Quality presets (GDD 12.8, CLAUDE.md). Picks one at startup from the phone's RAM, unless the player chose one:
    ///   Low    (3 GB or less): reduced particles, no post-processing, 30 FPS.
    ///   Medium (over 3 GB, the 4 GB main target): bloom, particles at the medium scale, 60 FPS.
    ///   High   (6 GB or more): bloom + vignette, full particles, 60 FPS.
    /// Particle systems with QualityScaledParticles and every pooled effect follow <see cref="ParticleScale"/>.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-200)] // before anything reads ParticleScale in OnEnable
    public sealed class QualityManager : MonoBehaviour
    {
        private const string PrefKey = "ojas.settings.quality"; // -1 = automatic
        // Phones report a little less than their marketed RAM (a "3 GB" phone shows about 2.7-2.9 GB).
        private const int LowMaxMegabytes = 3300;
        private const int HighMinMegabytes = 5300;

        [SerializeField] private VfxConfig vfxConfig;
        [Tooltip("Global volume with Bloom and Vignette overrides.")]
        [SerializeField] private Volume postVolume;
        [Tooltip("Camera whose post-processing is switched off on Low.")]
        [SerializeField] private Camera targetCamera;

        public static QualityLevel Current { get; private set; } = QualityLevel.Medium;

        /// <summary>Multiplier for particle counts and rates at the current level.</summary>
        public static float ParticleScale { get; private set; } = 0.8f;

        /// <summary>Raised after the level changes.</summary>
        public static event Action<QualityLevel> Changed;

        public static QualityManager Instance { get; private set; }

        private Bloom bloom;
        private Vignette vignette;
        private UniversalAdditionalCameraData cameraData;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Changed = null;
            Instance = null;
            Current = QualityLevel.Medium;
            ParticleScale = 0.8f;
        }

        /// <summary>Preset chosen from RAM alone.</summary>
        public static QualityLevel Detect()
        {
            int mb = SystemInfo.systemMemorySize;
            if (mb <= 0) return QualityLevel.Medium; // unknown: the main target
            if (mb <= LowMaxMegabytes) return QualityLevel.Low;
            return mb >= HighMinMegabytes ? QualityLevel.High : QualityLevel.Medium;
        }

        /// <summary>The player's choice, or null for automatic.</summary>
        public static QualityLevel? SavedChoice
        {
            get
            {
                int v = PlayerPrefs.GetInt(PrefKey, -1);
                return v < 0 || v > 2 ? (QualityLevel?)null : (QualityLevel)v;
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogError($"[QualityManager] A second QualityManager on '{name}' was disabled. Keep one per scene.", this);
                enabled = false;
                return;
            }
            Instance = this;
            if (vfxConfig == null) Debug.LogError($"[QualityManager] '{name}': VfxConfig is not assigned; using built-in particle scales.", this);
            if (postVolume == null) Debug.LogError($"[QualityManager] '{name}': Post Volume is not assigned; bloom and vignette stay as they are.", this);
            if (targetCamera == null) targetCamera = Camera.main;
            if (targetCamera != null) targetCamera.TryGetComponent(out cameraData);

            // volume.profile makes a per-scene copy, so switching effects never edits the asset.
            if (postVolume != null && postVolume.profile != null)
            {
                postVolume.profile.TryGet(out bloom);
                postVolume.profile.TryGet(out vignette);
            }

            QualityLevel? saved = SavedChoice;
            Apply(saved ?? Detect());
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Player setting (Settings screen / Low Quality toggle). Pass null for automatic.</summary>
        public static void SetChoice(QualityLevel? level)
        {
            PlayerPrefs.SetInt(PrefKey, level.HasValue ? (int)level.Value : -1);
            PlayerPrefs.Save();
            if (Instance != null) Instance.Apply(level ?? Detect());
        }

        private void Apply(QualityLevel level)
        {
            Current = level;
            ParticleScale = vfxConfig != null ? vfxConfig.Scale(level) : (level == QualityLevel.Low ? 0.45f : level == QualityLevel.Medium ? 0.8f : 1f);

            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = level == QualityLevel.Low ? 30 : 60;

            bool post = level != QualityLevel.Low;
            if (cameraData != null) cameraData.renderPostProcessing = post;
            if (bloom != null) bloom.active = post;
            if (bloom != null && post)
            {
                // Bloom is the most expensive part of the frame (about 90 draw calls at full settings): trim it per level.
                bool high = level == QualityLevel.High;
                int iterations = vfxConfig != null ? (high ? vfxConfig.highBloomIterations : vfxConfig.mediumBloomIterations) : (high ? 5 : 4);
                bool quarter = vfxConfig != null ? (high ? vfxConfig.highBloomQuarterRes : vfxConfig.mediumBloomQuarterRes) : !high;
                bloom.maxIterations.Override(iterations);
                bloom.downscale.Override(quarter ? BloomDownscaleMode.Quarter : BloomDownscaleMode.Half);
            }
            if (vignette != null) vignette.active = level == QualityLevel.High;

            try { Changed?.Invoke(level); }
            catch (Exception e) { Debug.LogException(e, this); }
        }
    }
}
