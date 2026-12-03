using UnityEngine;

namespace Ojas.Enemies
{
    /// <summary>Shadow Slime values (GDD 6.2).</summary>
    [CreateAssetMenu(fileName = "SlimeConfig", menuName = "OJAS/Enemies/Shadow Slime Config", order = 10)]
    public sealed class SlimeConfig : EnemyConfig
    {
        [Header("Shadow Slime")]
        [Tooltip("Patrol speed, in units/s.")]
        [Min(0f)] public float patrolSpeed = 1.5f;
        [Tooltip("Crouch before each hop toward Ojas (the warning), in seconds.")]
        [Min(0.5f)] public float hopWindUp = 0.5f;
        [Min(0f)] public float hopHeight = 1.2f;
        [Tooltip("Horizontal distance of one hop, in units.")]
        [Min(0f)] public float hopDistance = 2f;
        [Tooltip("Rest after landing before the next hop, in seconds.")]
        [Min(0f)] public float hopRest = 0.4f;
        public float gravityScale = 3f;
    }
}
