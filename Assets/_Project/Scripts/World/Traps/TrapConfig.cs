using UnityEngine;

namespace Ojas.World.Traps
{
    /// <summary>
    /// Start values for every trap (GDD 6.1). Each trap reads its own section; per-placement settings
    /// (rail ends, timer offsets) live on the trap component in the level.
    /// </summary>
    [CreateAssetMenu(fileName = "TrapConfig", menuName = "OJAS/Config/Trap Config", order = 2)]
    public sealed class TrapConfig : ScriptableObject
    {
        [Header("Spinning saw")]
        [Tooltip("Spin speed, in degrees/s.")]
        public float sawSpinSpeed = 360f;
        [Tooltip("Speed along a rail, in units/s.")]
        [Min(0.1f)] public float sawRailSpeed = 2.5f;
        [Tooltip("Pause at each rail end, in seconds.")]
        [Min(0f)] public float sawRailPause = 0.3f;

        [Header("Falling platform")]
        [Tooltip("Shake time after Ojas lands on it (the warning), in seconds.")]
        [Min(0.05f)] public float fallShakeTime = 0.6f;
        [Tooltip("Shake distance, in units.")]
        [Min(0f)] public float fallShakeAmount = 0.06f;
        [Tooltip("Gravity while falling, in units/s^2.")]
        [Min(0.1f)] public float fallGravity = 30f;
        [Tooltip("Time until it comes back, in seconds.")]
        [Min(0.1f)] public float fallRespawnTime = 3f;
        [Tooltip("Fade-in time when it comes back, in seconds.")]
        [Min(0.01f)] public float fallFadeInTime = 0.25f;

        [Header("Moving platform")]
        [Min(0.1f)] public float moveSpeed = 2f;
        [Tooltip("Pause at each end, in seconds.")]
        [Min(0f)] public float movePause = 0.5f;

        [Header("Crusher")]
        [Tooltip("Time between slams (top of one rise to the next warning), in seconds.")]
        [Min(0.1f)] public float crusherInterval = 2.2f;
        [Tooltip("Warning shake before each slam, in seconds.")]
        [Min(0.1f)] public float crusherWarnTime = 0.7f;
        [Min(0f)] public float crusherShakeAmount = 0.08f;
        [Tooltip("Slam speed, in units/s.")]
        [Min(0.1f)] public float crusherSlamSpeed = 22f;
        [Tooltip("Time it stays down, in seconds.")]
        [Min(0f)] public float crusherHoldTime = 0.6f;
        [Tooltip("Rise speed, in units/s.")]
        [Min(0.1f)] public float crusherRiseSpeed = 2.5f;

        [Header("Dart shooter")]
        [Tooltip("Time between shots, in seconds.")]
        [Min(0.2f)] public float dartInterval = 2f;
        [Tooltip("Red eye flash before each shot (the warning), in seconds.")]
        [Min(0.1f)] public float dartWarnTime = 0.5f;
        [Tooltip("Dart speed, in units/s.")]
        [Min(0.1f)] public float dartSpeed = 7f;
        [Tooltip("Darts disappear after this distance, in units.")]
        [Min(1f)] public float dartMaxDistance = 18f;

        [Header("Collapsing bridge")]
        [Tooltip("Shake time after Ojas steps on a tile (the warning), in seconds.")]
        [Min(0.05f)] public float bridgeShakeTime = 0.35f;
        [Tooltip("Delay between neighbouring tiles dropping, in seconds.")]
        [Min(0f)] public float bridgeChainDelay = 0.15f;
        [Min(0f)] public float bridgeShakeAmount = 0.05f;
        [Min(0.1f)] public float bridgeFallGravity = 30f;
        [Tooltip("Time until dropped tiles come back, in seconds.")]
        [Min(0.1f)] public float bridgeRespawnTime = 4f;

        [Header("Swinging log")]
        [Tooltip("Time for one full swing there and back, in seconds.")]
        [Min(0.5f)] public float logPeriod = 3.6f;
        [Tooltip("Swing to each side, in degrees.")]
        [Range(5f, 80f)] public float logSwingAngle = 50f;
    }
}
