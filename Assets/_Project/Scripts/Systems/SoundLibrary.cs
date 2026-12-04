using System;
using UnityEngine;

namespace Ojas.Systems
{
    /// <summary>Every one-shot game sound. Add new ones at the end so existing assets keep their mapping.</summary>
    public enum GameSound
    {
        Jump = 0,
        Land = 1,
        OrbCollect = 2,
        ShardCollect = 3,
        DiyaLight = 4,
        Death = 5,
        Respawn = 6,
        LevelComplete = 7,
        UiClick = 8,
        UiBack = 9,
        LightStrike = 10,
        LightStrikeHit = 11,
        Stomp = 12,
        PlayerHurt = 13,
        EnemyWarn = 14,
        EnemyDie = 15,
        EnemyDeflect = 16,
        SpitterSpit = 17,
        BruteRoar = 18,
        BruteImpact = 19,
        TrapShake = 20,
        CrusherSlam = 21,
        DartWarn = 22,
        DartFire = 23,
        PlatformFall = 24,
        BridgeTileFall = 25,
        WallBreak = 26,
        ProjectileBreak = 27,
        SlimeHop = 28,
        CageBreak = 29,
        SpiritChirp = 30,
        SpiritRise = 31,
        LanternLight = 32,
        RahuRumble = 33,
        RahuRoar = 34,
        ChainRattle = 35,
    }

    /// <summary>One sound: a few clip variants picked at random, with volume and a random pitch range.</summary>
    [Serializable]
    public sealed class SoundDef
    {
        public GameSound id;
        public AudioClip[] clips = Array.Empty<AudioClip>();
        [Range(0f, 1f)] public float volume = 1f;
        [Tooltip("Random pitch between x and y each time it plays.")]
        public Vector2 pitchRange = new Vector2(1f, 1f);
    }

    /// <summary>
    /// Maps game events to audio clips and holds all audio tuning (GDD 11). See Docs/AudioPlan.md for the choices.
    /// </summary>
    [CreateAssetMenu(fileName = "SoundLibrary", menuName = "OJAS/Audio/Sound Library", order = 0)]
    public sealed class SoundLibrary : ScriptableObject
    {
        [Header("One-shot sounds")]
        public SoundDef[] sounds = Array.Empty<SoundDef>();

        [Header("Land (volume scales with fall speed)")]
        [Tooltip("Below this fall speed (units/s) landing makes no sound.")]
        [Min(0f)] public float landMinFallSpeed = 1.5f;
        [Tooltip("Fall speed that plays the land sound at full volume.")]
        [Min(0.1f)] public float landFullVolumeFallSpeed = 18f;
        [Range(0f, 1f)] public float landMinVolume = 0.25f;

        [Header("Slide loop (pitch rises with speed)")]
        public AudioClip slideLoop;
        [Range(0f, 1f)] public float slideMaxVolume = 0.35f;
        [Min(0.1f)] public float slidePitchMin = 0.8f;
        [Min(0.1f)] public float slidePitchMax = 1.3f;
        [Tooltip("How fast the slide volume follows speed, in volume per second.")]
        [Min(0.1f)] public float slideFadeSpeed = 6f;

        [Header("Patrol Blade whine (one shared loop; pitch rises as a blade speeds up)")]
        public AudioClip bladeLoop;
        [Range(0f, 1f)] public float bladeLoopMaxVolume = 0.3f;
        [Tooltip("How fast the whine follows the blades, in volume per second.")]
        [Min(0.1f)] public float bladeLoopFadeSpeed = 3f;

        [Header("Orb chain (pitch rises with each orb in a quick chain)")]
        [Min(0f)] public float orbChainWindow = 0.6f;
        [Min(0f)] public float orbChainPitchStep = 0.06f;
        [Min(0)] public int orbChainMaxSteps = 8;

        [Header("World sounds (traps and enemies)")]
        [Tooltip("World sounds closer than this to the camera play at full volume, in units.")]
        [Min(0f)] public float worldFullVolumeDistance = 11f;
        [Tooltip("World sounds farther than this from the camera are silent, so off-screen traps don't spam.")]
        [Min(0.1f)] public float worldSilentDistance = 18f;

        [Header("Music (GDD 11.1)")]
        public AudioClip darkLayer;
        [Tooltip("Plays in sync with the dark layer; fades in when a Diya is lit.")]
        public AudioClip lightLayer;
        public AudioClip menuMusic;
        public AudioClip bossMusic;
        [Range(0f, 1f)] public float musicVolume = 0.8f;
        [Min(0.01f)] public float lightLayerFadeTime = 2f;
        [Tooltip("Music level while the level-complete jingle plays.")]
        [Range(0f, 1f)] public float levelCompleteMusicDuck = 0.3f;
        [Min(0.01f)] public float musicDuckTime = 1f;

        private SoundDef[] byId;

        /// <summary>Returns the sound for an id, or null if it isn't set up.</summary>
        public SoundDef Get(GameSound id)
        {
            if (byId == null) BuildLookup();
            int index = (int)id;
            return index >= 0 && index < byId.Length ? byId[index] : null;
        }

        /// <summary>Builds the id lookup now (at load), so the first sound played in gameplay allocates nothing.</summary>
        public void Prepare()
        {
            if (byId == null) BuildLookup();
        }

        private void OnEnable() => byId = null;

        private void OnValidate() => byId = null;

        private void BuildLookup()
        {
            int max = 0;
            foreach (GameSound value in Enum.GetValues(typeof(GameSound))) max = Mathf.Max(max, (int)value);
            byId = new SoundDef[max + 1];
            for (int i = 0; i < sounds.Length; i++)
            {
                SoundDef def = sounds[i];
                if (def == null) continue;
                int index = (int)def.id;
                if (index < 0 || index >= byId.Length) continue;
                if (byId[index] != null) Debug.LogWarning($"[SoundLibrary] '{name}': {def.id} is listed twice; the first entry is used.", this);
                else byId[index] = def;
            }
        }
    }
}
