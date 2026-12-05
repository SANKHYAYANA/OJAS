using UnityEngine;

namespace Ojas.Enemies
{
    /// <summary>Shadow Spitter values (GDD 6.2).</summary>
    [CreateAssetMenu(fileName = "SpitterConfig", menuName = "OJAS/Enemies/Shadow Spitter Config", order = 12)]
    public sealed class SpitterConfig : EnemyConfig
    {
        [Header("Shadow Spitter")]
        [Tooltip("Time from one spit to the next, in seconds.")]
        [Min(0.5f)] public float spitInterval = 2.5f;
        [Tooltip("Flight time of a spit orb to its aim point, in seconds (longer = slower, higher arc).")]
        [Min(0.2f)] public float orbFlightTime = 1.3f;
        [Tooltip("Gravity on spit orbs, in units/s^2 (low = slow, floaty arc).")]
        [Min(0.1f)] public float orbGravity = 8f;
        [Tooltip("Spit orbs disappear after this long, in seconds.")]
        [Min(0.5f)] public float orbLifetime = 4f;
        [Tooltip("Spit orbs pooled per Spitter.")]
        [Range(1, 6)] public int orbPoolSize = 3;
        [Tooltip("Light energy Ojas loses when a spit orb hits him.")]
        [Min(0f)] public float orbDamage = 20f;
    }
}
