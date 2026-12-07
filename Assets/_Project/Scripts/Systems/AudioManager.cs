using Ojas.Core;
using Ojas.World;
using UnityEngine;
using UnityEngine.Audio;

namespace Ojas.Systems
{
    /// <summary>
    /// Persistent audio (GDD 11): pooled SFX voices, a slide loop, two synced music layers (dark + light) and a
    /// boss track that crossfades in during Rahu's Shadow Chase (GDD 5.14), all routed through the OJAS mixer.
    /// Listens to GameEvents, so gameplay objects never hold clips.
    /// Total voices = SFX voices + slide + blade whine + 3 music = at most 16 (GDD 11.3).
    /// Volumes are saved in PlayerPrefs until the SaveSystem exists.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AudioManager : MonoBehaviour
    {
        private const string MusicVolumeParam = "MusicVolume";
        private const string SfxVolumeParam = "SfxVolume";
        private const string MusicPrefKey = "ojas.settings.musicVolume";
        private const string MusicSetPrefKey = "ojas.settings.musicSet";
        private const string SfxPrefKey = "ojas.settings.sfxVolume";

        public static AudioManager Instance { get; private set; }

        [SerializeField] private SoundLibrary library;
        [SerializeField] private AudioMixer mixer;
        [SerializeField] private AudioMixerGroup musicGroup;
        [SerializeField] private AudioMixerGroup sfxGroup;
        [Tooltip("One-shot voices. Plus the slide loop, the blade whine and 3 music sources, the total stays at 16 or fewer.")]
        [SerializeField, Range(1, MaxSfxVoices)] private int sfxVoices = MaxSfxVoices;
        [Tooltip("Crossfade time between the level music and the boss track when a chase starts or ends (GDD 5.14: 0.5 s).")]
        [SerializeField, Min(0.05f)] private float chaseCrossfadeTime = 0.5f;

        private const int MaxSfxVoices = 11;

        private AudioSource[] voices;
        private int nextVoice;
        private AudioSource slideSource;
        private AudioSource bladeSource;   // one shared whine for the loudest Patrol Blade near the camera
        private float bladeOfferVolume, bladeOfferPitch = 1f;
        private AudioSource darkSource;
        private AudioSource lightSource;
        private AudioSource bossSource;
        private float bossLevel;       // 0 = level music, 1 = boss track
        private float bossTarget;

        private float slideTargetVolume;
        private float slideTargetPitch = 1f;

        private bool musicPlaying;
        private float lightLayerLevel;
        private float lightLayerTarget;
        private float duckLevel = 1f;
        private float flowLift;        // 0..1 extra light-layer volume while Ojas is in flow
        private float flowLiftTarget;

        // Major pentatonic steps (semitones 0 2 4 7 9 12 14 16) as pitch ratios: orb chains climb a scale that
        // always sounds sweet, never a wrong note.
        private static readonly float[] PentatonicPitch =
            { 1f, 1.12246f, 1.25992f, 1.49831f, 1.68179f, 2f, 2.24492f, 2.51984f };

        /// <summary>Pitch ratio for step n of a climbing major pentatonic scale (clamped to the table).</summary>
        public static float PentatonicStep(int step)
        {
            if (step < 0) step = 0;
            if (step >= PentatonicPitch.Length) step = PentatonicPitch.Length - 1;
            return PentatonicPitch[step];
        }

        /// <summary>Flow state 0..1: the music's light layer swells a little, even before a Diya is lit.</summary>
        public void SetFlowLift(float amount01) => flowLiftTarget = Mathf.Clamp01(amount01);
        private float duckTarget = 1f;

        private float lastOrbTime = float.NegativeInfinity;
        private int orbChainStep;

        private float musicVolume = 1f;
        private float sfxVolume = 1f;

        /// <summary>Music volume 0..1 (settings). Saved immediately.</summary>
        public float MusicVolume
        {
            get => musicVolume;
            set { musicVolume = Mathf.Clamp01(value); ApplyVolumes(); PlayerPrefs.SetFloat(MusicPrefKey, musicVolume); } // saved when Settings closes or the app pauses
        }

        /// <summary>
        /// Which level music set plays (Classic or Shadow). Saved immediately; restarts the level music if it is playing.
        /// Falls back to Classic if the Shadow clips are missing.
        /// </summary>
        public MusicSet CurrentMusicSet
        {
            get => musicSet;
            set
            {
                if (value == musicSet) return;
                musicSet = value;
                PlayerPrefs.SetInt(MusicSetPrefKey, (int)value);
                PlayerPrefs.Save();
                if (musicPlaying) PlayLevelMusic();
            }
        }

        private MusicSet musicSet = MusicSet.Classic;

        /// <summary>Sound effects volume 0..1 (settings). Saved immediately.</summary>
        public float SfxVolume
        {
            get => sfxVolume;
            set { sfxVolume = Mathf.Clamp01(value); ApplyVolumes(); PlayerPrefs.SetFloat(SfxPrefKey, sfxVolume); }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                // A persistent AudioManager already exists (e.g. after a scene load): keep that one.
                Destroy(gameObject);
                return;
            }
            Instance = this;
            if (transform.parent == null) DontDestroyOnLoad(gameObject);
            else Debug.LogError($"[AudioManager] '{name}' must be a root object to persist between scenes.", this);

            if (library == null) Debug.LogError($"[AudioManager] '{name}': SoundLibrary is not assigned; the game will be silent.", this);
            else library.Prepare(); // build the sound lookup at load, not on the first sound in gameplay
            if (mixer == null || musicGroup == null || sfxGroup == null) Debug.LogError($"[AudioManager] '{name}': Mixer or mixer groups are not assigned; volume settings won't work.", this);

            sfxVoices = Mathf.Clamp(sfxVoices, 1, MaxSfxVoices);
            voices = new AudioSource[sfxVoices];
            for (int i = 0; i < sfxVoices; i++) voices[i] = CreateSource("SFX Voice", sfxGroup, false);
            slideSource = CreateSource("Slide Loop", sfxGroup, true);
            bladeSource = CreateSource("Blade Whine Loop", sfxGroup, true);
            darkSource = CreateSource("Music Dark Layer", musicGroup, true);
            lightSource = CreateSource("Music Light Layer", musicGroup, true);
            bossSource = CreateSource("Music Boss", musicGroup, true);

            musicVolume = PlayerPrefs.GetFloat(MusicPrefKey, 1f);
            sfxVolume = PlayerPrefs.GetFloat(SfxPrefKey, 1f);
            int defaultSet = library != null ? (int)library.defaultMusicSet : 0;
            musicSet = PlayerPrefs.GetInt(MusicSetPrefKey, defaultSet) == (int)MusicSet.Shadow ? MusicSet.Shadow : MusicSet.Classic;
        }

        private AudioSource CreateSource(string sourceName, AudioMixerGroup group, bool loop)
        {
            GameObject go = new GameObject(sourceName);
            go.transform.SetParent(transform, false);
            AudioSource source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;
            source.outputAudioMixerGroup = group;
            return source;
        }

        // Mixer values set in Awake can be overwritten by the mixer's snapshot, so apply in Start.
        private void Start() => ApplyVolumes();

        private void OnEnable()
        {
            GameEvents.DiyaLit += OnDiyaLit;
            GameEvents.OrbCollected += OnOrbCollected;
            GameEvents.ShardCollected += OnShardCollected;
            GameEvents.PlayerDied += OnPlayerDied;
            GameEvents.PlayerRespawned += OnPlayerRespawned;
            GameEvents.LevelCompleted += OnLevelCompleted;
            GameEvents.ChaseChanged += OnChaseChanged;
            GamePause.Changed += OnGamePauseChanged;
        }

        private void OnDisable()
        {
            GameEvents.DiyaLit -= OnDiyaLit;
            GameEvents.OrbCollected -= OnOrbCollected;
            GameEvents.ShardCollected -= OnShardCollected;
            GameEvents.PlayerDied -= OnPlayerDied;
            GameEvents.PlayerRespawned -= OnPlayerRespawned;
            GameEvents.LevelCompleted -= OnLevelCompleted;
            GameEvents.ChaseChanged -= OnChaseChanged;
            GamePause.Changed -= OnGamePauseChanged;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        // Pause menu: music and loops hold their place; one-shots (UI clicks) keep playing.
        private void OnGamePauseChanged(bool paused)
        {
            if (darkSource == null) return; // a duplicate AudioManager that is about to be destroyed
            if (paused) { darkSource.Pause(); lightSource.Pause(); bossSource.Pause(); slideSource.Pause(); bladeSource.Pause(); }
            else { darkSource.UnPause(); lightSource.UnPause(); bossSource.UnPause(); slideSource.UnPause(); bladeSource.UnPause(); }
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) PlayerPrefs.Save();
        }

        private void ApplyVolumes()
        {
            if (mixer == null) return;
            mixer.SetFloat(MusicVolumeParam, LinearToDecibels(musicVolume));
            mixer.SetFloat(SfxVolumeParam, LinearToDecibels(sfxVolume));
        }

        private static float LinearToDecibels(float linear) => Mathf.Log10(Mathf.Max(linear, 0.0001f)) * 20f;

        // ---------- One-shots ----------

        /// <summary>Plays a sound from the library. Safe to call when audio isn't set up.</summary>
        public static void Play(GameSound id, float volumeScale = 1f, float pitchScale = 1f)
        {
            if (Instance != null) Instance.PlayInternal(id, volumeScale, pitchScale);
        }

        /// <summary>
        /// Plays a world sound (trap, enemy) whose volume falls off with distance from the camera,
        /// so hazards far off-screen stay silent.
        /// </summary>
        public static void PlayAt(GameSound id, Vector3 position, float volumeScale = 1f, float pitchScale = 1f)
        {
            if (Instance == null || Instance.library == null) return;
            float attenuation = Instance.WorldAttenuation(position);
            if (attenuation <= 0f) return;
            Instance.PlayInternal(id, volumeScale * attenuation, pitchScale);
        }

        private Transform listener;

        private float WorldAttenuation(Vector3 position)
        {
            if (listener == null)
            {
                Camera cam = Camera.main; // looked up once, then cached
                if (cam == null) return 1f;
                listener = cam.transform;
            }
            float dx = position.x - listener.position.x;
            float dy = position.y - listener.position.y;
            float distance = Mathf.Sqrt(dx * dx + dy * dy);
            return 1f - Mathf.InverseLerp(library.worldFullVolumeDistance, library.worldSilentDistance, distance);
        }

        private void PlayInternal(GameSound id, float volumeScale, float pitchScale)
        {
            if (library == null) return;
            SoundDef def = library.Get(id);
            if (def == null || def.clips == null || def.clips.Length == 0) return;
            AudioClip clip = def.clips[def.clips.Length == 1 ? 0 : Random.Range(0, def.clips.Length)];
            if (clip == null) return;

            AudioSource source = NextVoice();
            source.clip = clip;
            source.volume = def.volume * volumeScale;
            source.pitch = Random.Range(def.pitchRange.x, def.pitchRange.y) * pitchScale;
            source.Play();
        }

        private AudioSource NextVoice()
        {
            for (int i = 0; i < voices.Length; i++)
            {
                int index = (nextVoice + i) % voices.Length;
                if (!voices[index].isPlaying)
                {
                    nextVoice = (index + 1) % voices.Length;
                    return voices[index];
                }
            }
            AudioSource oldest = voices[nextVoice]; // all busy: reuse the oldest
            nextVoice = (nextVoice + 1) % voices.Length;
            return oldest;
        }

        /// <summary>Land sound with volume scaled by fall speed (units/s).</summary>
        public void PlayLand(float fallSpeed)
        {
            if (library == null || fallSpeed < library.landMinFallSpeed) return;
            float t = Mathf.InverseLerp(library.landMinFallSpeed, library.landFullVolumeFallSpeed, fallSpeed);
            PlayInternal(GameSound.Land, Mathf.Lerp(library.landMinVolume, 1f, t), 1f);
        }

        /// <summary>Slide loop: 0 = silent (stopped or airborne), 1 = full speed. Call every frame from the player.</summary>
        public void SetSlide(float speed01)
        {
            if (library == null) return;
            speed01 = Mathf.Clamp01(speed01);
            slideTargetVolume = speed01 * library.slideMaxVolume;
            slideTargetPitch = Mathf.Lerp(library.slidePitchMin, library.slidePitchMax, speed01);
        }

        /// <summary>
        /// Patrol Blades offer their whine every frame (loudness 0..1 by distance and speed, and a pitch); the loudest
        /// offer of the frame drives one shared looping voice, so any number of blades costs one voice.
        /// </summary>
        public static void OfferBladeLoop(float loudness01, float pitch)
        {
            AudioManager m = Instance;
            if (m == null || loudness01 <= m.bladeOfferVolume) return;
            m.bladeOfferVolume = Mathf.Min(loudness01, 1f);
            m.bladeOfferPitch = pitch;
        }

        // ---------- Music ----------

        /// <summary>Starts the level music: dark layer audible, light layer silent and in sync.</summary>
        public void PlayLevelMusic()
        {
            if (library == null) return;
            darkSource.Stop();
            lightSource.Stop();
            bool shadow = musicSet == MusicSet.Shadow && library.shadowDarkLayer != null;
            if (musicSet == MusicSet.Shadow && !shadow) Debug.LogWarning("[AudioManager] Shadow music clips are not assigned; playing Classic.", this);
            darkSource.clip = shadow ? library.shadowDarkLayer : library.darkLayer;
            lightSource.clip = shadow ? library.shadowLightLayer : library.lightLayer;
            lightLayerLevel = 0f;
            lightLayerTarget = 0f;
            duckLevel = duckTarget = 1f;
            bossSource.Stop();
            bossLevel = bossTarget = 0f;
            UpdateMusicVolumes();

            double start = AudioSettings.dspTime + 0.1; // same start time keeps the layers in sync
            if (darkSource.clip != null) darkSource.PlayScheduled(start);
            if (lightSource.clip != null) lightSource.PlayScheduled(start);
            musicPlaying = darkSource.clip != null || lightSource.clip != null;
        }

        public void StopMusic()
        {
            darkSource.Stop();
            lightSource.Stop();
            bossSource.Stop();
            bossLevel = bossTarget = 0f;
            musicPlaying = false;
        }

        private void UpdateMusicVolumes()
        {
            float baseVolume = library != null ? library.musicVolume : 1f;
            // Equal-power crossfade between the level layers and the boss track.
            float level = Mathf.Cos(bossLevel * Mathf.PI * 0.5f), boss = Mathf.Sin(bossLevel * Mathf.PI * 0.5f);
            darkSource.volume = baseVolume * duckLevel * level;
            lightSource.volume = baseVolume * duckLevel * Mathf.Min(1f, lightLayerLevel + flowLift) * level;
            bossSource.volume = baseVolume * duckLevel * boss;
        }

        private void Update()
        {
            if (library == null) return;
            float dt = Time.unscaledDeltaTime;

            // Slide loop follows speed smoothly.
            float step = library.slideFadeSpeed * dt;
            slideSource.volume = Mathf.MoveTowards(slideSource.volume, slideTargetVolume, step);
            slideSource.pitch = Mathf.MoveTowards(slideSource.pitch, slideTargetPitch, step);
            if (slideSource.volume > 0.001f)
            {
                if (!slideSource.isPlaying && library.slideLoop != null)
                {
                    slideSource.clip = library.slideLoop;
                    slideSource.Play();
                }
            }
            else if (slideSource.isPlaying)
            {
                slideSource.Stop();
            }

            // Blade whine: follows this frame's loudest offer smoothly, then the offer resets for the next frame.
            float bladeTarget = bladeOfferVolume * library.bladeLoopMaxVolume;
            float bladeStep = library.bladeLoopFadeSpeed * dt;
            bladeSource.volume = Mathf.MoveTowards(bladeSource.volume, bladeTarget, bladeStep);
            bladeSource.pitch = Mathf.MoveTowards(bladeSource.pitch, bladeOfferPitch, bladeStep * 2f);
            bladeOfferVolume = 0f;
            if (bladeSource.volume > 0.001f)
            {
                if (!bladeSource.isPlaying && library.bladeLoop != null)
                {
                    bladeSource.clip = library.bladeLoop;
                    bladeSource.Play();
                }
            }
            else if (bladeSource.isPlaying) bladeSource.Stop();

            // Music layer fades.
            if (musicPlaying)
            {
                lightLayerLevel = Mathf.MoveTowards(lightLayerLevel, lightLayerTarget, dt / library.lightLayerFadeTime);
                flowLift = Mathf.MoveTowards(flowLift, flowLiftTarget, dt * 0.8f);
                duckLevel = Mathf.MoveTowards(duckLevel, duckTarget, dt / library.musicDuckTime);
                bossLevel = Mathf.MoveTowards(bossLevel, bossTarget, dt / chaseCrossfadeTime);
                if (bossLevel <= 0f && bossTarget <= 0f && bossSource.isPlaying) bossSource.Stop();
                UpdateMusicVolumes();
            }
        }

        // ---------- Game events ----------

        private void OnDiyaLit(Diya diya)
        {
            PlayInternal(GameSound.DiyaLight, 1f, 1f);
            lightLayerTarget = 1f; // GDD 11.1: lighting a Diya "turns on the light" in the music
        }

        private void OnOrbCollected()
        {
            float now = Time.time;
            orbChainStep = now - lastOrbTime <= library.orbChainWindow ? Mathf.Min(orbChainStep + 1, library.orbChainMaxSteps) : 0;
            lastOrbTime = now;
            PlayInternal(GameSound.OrbCollect, 1f, PentatonicStep(orbChainStep)); // climbs a major pentatonic scale
        }

        // GDD 5.14: the boss track crossfades in while the hand chases Ojas, and out when the chase ends.
        private void OnChaseChanged(bool active)
        {
            if (library == null || library.bossMusic == null || !musicPlaying) return;
            bossTarget = active ? 1f : 0f;
            if (active && !bossSource.isPlaying)
            {
                bossSource.clip = library.bossMusic;
                bossSource.time = 0f;
                bossSource.Play();
            }
        }

        private void OnShardCollected(int index) => PlayInternal(GameSound.ShardCollect, 1f, 1f);

        private void OnPlayerDied()
        {
            PlayInternal(GameSound.Death, 1f, 1f);
            SetSlide(0f);
        }

        private void OnPlayerRespawned(Vector2 position) => PlayInternal(GameSound.Respawn, 1f, 1f);

        private void OnLevelCompleted()
        {
            PlayInternal(GameSound.LevelComplete, 1f, 1f);
            duckTarget = library.levelCompleteMusicDuck;
            SetSlide(0f);
        }
    }
}
