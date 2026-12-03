using UnityEngine;

namespace Ojas.Enemies
{
    /// <summary>Shadow Bat values (GDD 6.2).</summary>
    [CreateAssetMenu(fileName = "BatConfig", menuName = "OJAS/Enemies/Shadow Bat Config", order = 11)]
    public sealed class BatConfig : EnemyConfig
    {
        [Header("Shadow Bat")]
        [Tooltip("Patrol flight speed, in units/s.")]
        [Min(0f)] public float flySpeed = 2.5f;
        [Tooltip("Half-width of the patrol path, in units.")]
        [Min(0f)] public float patrolHalfWidth = 3f;
        [Tooltip("Height of the sine wave, in units.")]
        [Min(0f)] public float waveHeight = 0.6f;
        [Tooltip("Sine waves per patrol pass.")]
        [Min(0f)] public float waveFrequency = 1.5f;
        [Tooltip("Dive speed, in units/s.")]
        [Min(0.1f)] public float diveSpeed = 7f;
        [Tooltip("The dive goes this far past the aimed point, in units.")]
        [Min(0f)] public float diveOvershoot = 1f;
        [Tooltip("Speed flying back up to the patrol path, in units/s.")]
        [Min(0.1f)] public float returnSpeed = 3f;
        [Tooltip("Time after returning before it can dive again, in seconds.")]
        [Min(0f)] public float diveCooldown = 1.5f;
    }
}
