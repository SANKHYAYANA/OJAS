using UnityEngine;

namespace Ojas.World
{
    /// <summary>
    /// Tunable values for Diyas, color restoration, respawn and collectibles (GDD 5.7, 5.8, 5.11).
    /// </summary>
    [CreateAssetMenu(fileName = "WorldConfig", menuName = "OJAS/Config/World Config", order = 1)]
    public sealed class WorldConfig : ScriptableObject
    {
        [Header("Color restoration (GDD 5.8)")]
        [Tooltip("Speed the color wave circle expands, in units/s.")]
        [Min(0.1f)] public float colorWaveSpeed = 12f;

        [Tooltip("Width of the soft edge between gray and color, in units.")]
        [Min(0.01f)] public float colorWaveEdge = 1.5f;

        [Tooltip("Final radius of a checkpoint Diya's color circle, in units.")]
        [Min(0.1f)] public float diyaRestoreRadius = 12f;

        [Tooltip("Final radius of the Great Diya's wave. When reached, the whole level is in color.")]
        [Min(0.1f)] public float greatDiyaRestoreRadius = 80f;

        [Header("Diyas (GDD 5.7)")]
        [Tooltip("Time for a Diya's flame light to ease in after lighting, in seconds.")]
        [Min(0.01f)] public float diyaLightFadeTime = 0.3f;

        [Header("Respawn (GDD 5.7: under 1 s in total)")]
        [Tooltip("Fade to black after death, in seconds.")]
        [Min(0.01f)] public float respawnFadeOutTime = 0.3f;

        [Tooltip("Fade back in at the Diya, in seconds.")]
        [Min(0.01f)] public float respawnFadeInTime = 0.25f;

        [Header("Level start")]
        [Tooltip("The screen starts black and fades in once the first frames have run, so a loading hitch is never seen as a frozen frame.")]
        [Min(0.05f)] public float levelStartFadeInTime = 0.6f;
        [Tooltip("Smooth frames in a row (see Smooth Frame Time) before the fade-in starts; capped by Max Hold.")]
        [Min(1)] public int levelStartHoldFrames = 6;
        [Tooltip("A frame shorter than this (seconds) counts as smooth.")]
        [Min(0.005f)] public float levelStartSmoothFrameTime = 0.05f;
        [Tooltip("Never hold black longer than this (seconds, unscaled).")]
        [Min(0.1f)] public float levelStartMaxHold = 1.5f;

        [Header("Collectibles (GDD 5.11)")]
        [Tooltip("Energy a light orb refills.")]
        [Min(0f)] public float orbEnergyRefill = 15f;

        private void OnValidate()
        {
            if (respawnFadeOutTime + respawnFadeInTime >= 1f)
                Debug.LogWarning($"[WorldConfig] '{name}': respawn fades total {respawnFadeOutTime + respawnFadeInTime:F2} s; GDD 5.7 requires under 1 s.", this);
        }
    }
}
