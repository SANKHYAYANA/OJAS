using System;
using Ojas.World;
using UnityEngine;

namespace Ojas.Core
{
    /// <summary>
    /// Game-wide events so systems react instead of polling. Every subscriber must unsubscribe in OnDisable.
    /// </summary>
    public static class GameEvents
    {
        /// <summary>A Diya (checkpoint or Great Diya) was lit.</summary>
        public static event Action<Diya> DiyaLit;

        /// <summary>Ojas died (fell out of the level, ran out of energy, hit an instant-death hazard).</summary>
        public static event Action PlayerDied;

        /// <summary>Ojas reappeared at a checkpoint. Argument: respawn position.</summary>
        public static event Action<Vector2> PlayerRespawned;

        /// <summary>A light orb was collected.</summary>
        public static event Action OrbCollected;

        /// <summary>A Surya Shard was collected. Argument: shard index (0 to 2).</summary>
        public static event Action<int> ShardCollected;

        /// <summary>The Great Diya was lit.</summary>
        public static event Action LevelCompleted;

        /// <summary>A trapped Light Spirit was freed (GDD 5.13).</summary>
        public static event Action SpiritFreed;

        /// <summary>Rahu's Shadow Chase started (true) or ended (false) (GDD 5.14).</summary>
        public static event Action<bool> ChaseChanged;

        /// <summary>Raised when an enemy is defeated (any cause). Argument: where it died.</summary>
        public static event Action<Vector2> EnemyKilled;
        public static void RaiseEnemyKilled(Vector2 position) => EnemyKilled?.Invoke(position);

        public static void RaiseSpiritFreed() => SpiritFreed?.Invoke();
        public static void RaiseChaseChanged(bool active) => ChaseChanged?.Invoke(active);

        public static void RaiseDiyaLit(Diya diya) => DiyaLit?.Invoke(diya);
        public static void RaisePlayerDied() => PlayerDied?.Invoke();
        public static void RaisePlayerRespawned(Vector2 position) => PlayerRespawned?.Invoke(position);
        public static void RaiseOrbCollected() => OrbCollected?.Invoke();
        public static void RaiseShardCollected(int index) => ShardCollected?.Invoke(index);
        public static void RaiseLevelCompleted() => LevelCompleted?.Invoke();

        // Static events survive play sessions when domain reload is off; clear them on start.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetAll()
        {
            DiyaLit = null;
            PlayerDied = null;
            PlayerRespawned = null;
            OrbCollected = null;
            ShardCollected = null;
            LevelCompleted = null;
            SpiritFreed = null;
            ChaseChanged = null;
            EnemyKilled = null;
        }
    }
}
