using UnityEngine;

namespace Ojas.Enemies
{
    /// <summary>Shadow Brute values (GDD 6.2).</summary>
    [CreateAssetMenu(fileName = "BruteConfig", menuName = "OJAS/Enemies/Shadow Brute Config", order = 13)]
    public sealed class BruteConfig : EnemyConfig
    {
        [Header("Shadow Brute")]
        [Min(0f)] public float patrolSpeed = 1.2f;
        [Tooltip("Roar wind-up before a charge (the warning), in seconds.")]
        [Min(0.5f)] public float roarTime = 1f;
        [Min(0.1f)] public float chargeSpeed = 7f;
        [Tooltip("Longest charge, in units.")]
        [Min(0.5f)] public float maxChargeDistance = 10f;
        [Tooltip("Stun after charging into a wall, in seconds.")]
        [Min(0f)] public float wallStunTime = 1.5f;
        [Tooltip("Rest after a charge that didn't hit a wall, in seconds.")]
        [Min(0f)] public float chargeRecoverTime = 0.8f;
        [Tooltip("Ojas must be within this height difference for a charge, in units.")]
        [Min(0f)] public float chargeHeightTolerance = 1.5f;
        public float gravityScale = 3f;
        [Tooltip("Light energy Ojas loses when hit by the charge itself (a plain touch uses Contact Damage).")]
        [Min(0f)] public float chargeDamage = 50f;
    }
}
