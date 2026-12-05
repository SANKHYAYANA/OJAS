using System.Collections.Generic;
using UnityEngine;

namespace Ojas.Core
{
    /// <summary>How a hit was delivered. Some targets react differently (e.g. the Brute ignores frontal hits).</summary>
    public enum HitKind
    {
        LightStrike = 0,
        Stomp = 1,
        Dash = 2,
    }

    /// <summary>One hit from Ojas (GDD 5.12 Light Strike, 6.2 stomp).</summary>
    public readonly struct HitInfo
    {
        public readonly int Damage;
        public readonly HitKind Kind;
        /// <summary>World position of the attacker (Ojas) at the moment of the hit.</summary>
        public readonly Vector2 SourcePosition;
        /// <summary>Knockback speed to apply to the target, in units/s (0 = none).</summary>
        public readonly float Knockback;

        public HitInfo(int damage, HitKind kind, Vector2 sourcePosition, float knockback)
        {
            Damage = damage;
            Kind = kind;
            SourcePosition = sourcePosition;
            Knockback = knockback;
        }
    }

    /// <summary>Anything Ojas can hit: enemies, enemy projectiles, cracked walls.</summary>
    public interface IDamageable
    {
        /// <summary>True while the target can still be hit.</summary>
        bool IsAlive { get; }

        /// <summary>Applies a hit. Returns true if it landed (for hit-stop and the hit sound), false if it was blocked.</summary>
        bool TakeHit(in HitInfo hit);
    }

    /// <summary>
    /// Maps colliders to damageable targets so attacks can resolve overlaps without GetComponent during physics.
    /// Targets register in OnEnable and unregister in OnDisable.
    /// </summary>
    public static class DamageableRegistry
    {
        private static readonly Dictionary<Collider2D, IDamageable> Targets = new Dictionary<Collider2D, IDamageable>(64);

        public static void Register(Collider2D collider, IDamageable target)
        {
            if (collider != null) Targets[collider] = target;
        }

        public static void Unregister(Collider2D collider)
        {
            if (collider != null) Targets.Remove(collider);
        }

        public static bool TryGet(Collider2D collider, out IDamageable target) => Targets.TryGetValue(collider, out target);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetAll() => Targets.Clear();
    }
}
