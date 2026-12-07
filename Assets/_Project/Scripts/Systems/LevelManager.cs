using Ojas.Core;
using Ojas.Player;
using Ojas.World;
using UnityEngine;

namespace Ojas.Systems
{
    /// <summary>
    /// Runs one level (GDD 12.3): active checkpoint, shards, orbs, deaths, time, and completion when the
    /// Great Diya is lit. LevelResultsUI shows these values when the level is complete.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LevelManager : MonoBehaviour
    {
        [SerializeField] private OjasController player;
        [Tooltip("Surya Shards in this level (GDD 5.11: 3).")]
        [SerializeField, Range(0, 3)] private int totalShards = 3;
        [Tooltip("Light orbs placed in this level (set by the level builder; shown on the Results screen).")]
        [SerializeField, Min(0)] private int totalOrbs;
        [Tooltip("Spirit cages in this level (GDD 5.13: 3).")]
        [SerializeField, Range(0, 5)] private int totalSpirits = 3;
        [Tooltip("Display name, shown on the Results screen.")]
        [SerializeField] private string levelTitle = "First Light";
        [SerializeField, Min(1)] private int levelNumber = 1;

        /// <summary>Where Ojas respawns: the last lit checkpoint Diya, or the level start.</summary>
        public Vector2 RespawnPosition { get; private set; }

        public int TotalShards => totalShards;
        public int TotalOrbs => totalOrbs;
        public int TotalSpirits => totalSpirits;
        public string LevelTitle => levelTitle;
        public int LevelNumber => levelNumber;

        public int ShardsCollected { get; private set; }
        public int ShardMask { get; private set; }
        public int OrbsCollected { get; private set; }
        public int Deaths { get; private set; }
        /// <summary>Light Spirits freed this run (GDD 5.13; shown on the Results screen).</summary>
        public int SpiritsFreed { get; private set; }
        public bool IsComplete { get; private set; }
        public float ElapsedTime => (IsComplete ? completeTime : Time.time) - startTime;

        private float startTime;
        private float completeTime;

        private void Awake()
        {
            if (player == null)
            {
                Debug.LogError($"[LevelManager] '{name}': Player (OjasController) is not assigned. Disabling.", this);
                enabled = false;
                return;
            }
            RespawnPosition = player.transform.position;
        }

        private void Start()
        {
            startTime = Time.time;
            if (AudioManager.Instance != null) AudioManager.Instance.PlayLevelMusic();
            ProgressSave.RecordStarted(gameObject.scene.name); // Continue (main menu) comes back here
        }

        private void OnEnable()
        {
            GameEvents.DiyaLit += OnDiyaLit;
            GameEvents.ShardCollected += OnShardCollected;
            GameEvents.OrbCollected += OnOrbCollected;
            GameEvents.PlayerDied += OnPlayerDied;
            GameEvents.SpiritFreed += OnSpiritFreed;
        }

        private void OnSpiritFreed() => SpiritsFreed++;

        private void OnDisable()
        {
            GameEvents.DiyaLit -= OnDiyaLit;
            GameEvents.ShardCollected -= OnShardCollected;
            GameEvents.OrbCollected -= OnOrbCollected;
            GameEvents.PlayerDied -= OnPlayerDied;
            GameEvents.SpiritFreed -= OnSpiritFreed;
        }

        private void OnDiyaLit(Diya diya)
        {
            if (diya.IsGreat) CompleteLevel();
            else RespawnPosition = diya.SpawnPosition;
        }

        private void OnShardCollected(int index)
        {
            int bit = 1 << index;
            if ((ShardMask & bit) != 0) return;
            ShardMask |= bit;
            ShardsCollected++;
        }

        private void OnOrbCollected() => OrbsCollected++;

        private void OnPlayerDied()
        {
            if (!IsComplete) Deaths++;
        }

        private void CompleteLevel()
        {
            if (IsComplete) return;
            IsComplete = true;
            completeTime = Time.time;
            player.InputEnabled = false;
            ProgressSave.RecordCompleted(gameObject.scene.name); // unlocks the next level
            GameEvents.RaiseLevelCompleted();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Debug.Log($"[LevelManager] Level complete. Shards {ShardsCollected}/{totalShards}, orbs {OrbsCollected}, spirits {SpiritsFreed}, deaths {Deaths}, time {ElapsedTime:F1} s.", this);
#endif
        }
    }
}
