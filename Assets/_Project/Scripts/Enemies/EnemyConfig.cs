using UnityEngine;

namespace Ojas.Enemies
{
    /// <summary>
    /// Values every shadow creature shares (GDD 6.2). Each enemy type has its own config class below,
    /// and each enemy prefab points at one config asset.
    /// </summary>
    public abstract class EnemyConfig : ScriptableObject
    {
        [Header("Health and hits")]
        [Min(1)] public int maxHealth = 1;
        [Tooltip("Light energy Ojas loses when he touches this enemy (Ojas has 100).")]
        [Min(0f)] public float contactDamage = 34f;
        [Tooltip("White flash on being hit, in seconds.")]
        [Min(0f)] public float hitFlashTime = 0.08f;
        [Tooltip("Time the enemy is stunned by an ordinary hit (knockback), in seconds.")]
        [Min(0f)] public float hitStunTime = 0.3f;
        [Tooltip("Multiplier on the knockback speed from Light Strike (heavy enemies use less).")]
        [Range(0f, 2f)] public float knockbackScale = 1f;
        [Tooltip("Stomping this enemy bounces Ojas this high, in units.")]
        [Min(0f)] public float stompBounceHeight = 3f;

        [Header("Detection")]
        [Tooltip("Ojas closer than this (in units) is noticed.")]
        [Min(0f)] public float detectRange = 4f;
        [Tooltip("Ojas farther than this is forgotten.")]
        [Min(0f)] public float loseRange = 7f;

        [Header("Warnings (GDD 6.2: at least 0.5 s before every attack)")]
        [Min(0.5f)] public float attackWarnTime = 0.5f;

        [Header("Death")]
        [Tooltip("Death smoke lingers this long before the light orb appears, in seconds.")]
        [Min(0f)] public float orbDropDelay = 0.25f;

        protected virtual void OnValidate()
        {
            if (loseRange < detectRange) loseRange = detectRange;
        }
    }
}
