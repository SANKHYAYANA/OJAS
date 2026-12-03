using Ojas.Core;
using Ojas.World;
using UnityEngine;
using UnityEngine.Audio;

namespace Ojas.Systems
{
    /// <summary>
    /// Persistent audio (GDD 11): pooled SFX voices, a slide loop, and two synced music layers (dark + light),
    /// all routed through the OJAS mixer. Listens to GameEvents, so gameplay objects never hold clips.
    /// Total voices = SFX voices + slide + 2 music = at most 16 (GDD 11.3).
    /// Volumes are saved in PlayerPrefs until the SaveSystem exists.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AudioManager : MonoBehaviour
    {
        private const string MusicVolumeParam = "MusicVolume";
        private const string SfxVolumeParam = "SfxVolume";
        private const string MusicPrefKey = "ojas.settings.musicVolume";
        private const string SfxPrefKey = "ojas.settings.sfxVolume";

        public static AudioManager Instance { get; private set; }

        [SerializeField] private SoundLibrary library;
        [SerializeField] private AudioMixer mixer;
        [SerializeField] private AudioMixerGroup musicGroup;
        [SerializeField] private AudioMixerGroup sfxGroup;
        [Tooltip("One-shot voices. Plus the slide loop and 2 music layers, the total stays at 16 or fewer.")]
        [SerializeField, Range(1, 13)] private int sfxVoices = 13;

        private AudioSource[] voices;
        private int nextVoice;
        private AudioSource slideSource;
        private AudioSource darkSource;
        private AudioSource lightSource;

        private float slideTargetVolume;
        private float slideTargetPitch = 1f;

        private bool musicPlaying;
        private float lightLayerLevel;
        private float lightLayerTarget;
        private float duckLevel = 1f;
        private float duckTarget = 1f;

        private float lastOrbTime = float.NegativeInfinity;
        private int orbChainStep;

        private float musicVolume = 1f;
        private float sfxVolume = 1f;

        /// <summary>Music volume 0..1 (settings). Saved immediately.</summary>
        public float MusicVolume
        {
            get => musicVolume;
            set { musicVolume = Mathf.Clamp01(value); ApplyVolumes(); PlayerPrefs.SetFloat(MusicPrefKey, musicVolume); PlayerPrefs.Save(); }
        }

        /// <summary>Sound effects volume 0..1 (settings). Saved immediately.</summary>
        public float SfxVolume
        {
            get => sfxVolume;
            set { sfxVolume = Mathf.Clamp01(value); ApplyVolumes(); PlayerPrefs.SetFloat(SfxPrefKey, sfxVolume); PlayerPrefs.Save(); }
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
            if (mixer == null || musicGroup == null || sfxGroup == null) Debug.LogError($"[AudioManager] '{name}': Mixer or mixer groups are not assigned; volume settings won't work.", this);

            voices = new AudioSource[sfxVoices];
            for (int i = 0; i < sfxVoices; i++) voices[i] = CreateSource("SFX Voice", sfxGroup, false);
            slideSource = CreateSource("Slide Loop", sfxGroup, true);
            darkSource = CreateSource("Music Dark Layer", musicGroup, true);
            lightSource = CreateSource("Music Light Layer", musicGroup, true);

            musicVolume = PlayerPrefs.GetFloat(MusicPrefKey, 1f);
            sfxVolume = PlayerPrefs.GetFloat(SfxPrefKey, 1f);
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
        }

        private void OnDisable()
        {
            GameEvents.DiyaLit -= OnDiyaLit;
            GameEvents.OrbCollected -= OnOrbCollected;
            GameEvents.ShardCollected -= OnShardCollected;
            GameEvents.PlayerDied -= OnPlayerDied;
            GameEvents.PlayerRespawned -= OnPlayerRespawned;
            GameEvents.LevelCompleted -= OnLevelCompleted;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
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

        // ---------- Music ----------

        /// <summary>Starts the level music: dark layer audible, light layer silent and in sync.</summary>
        public void PlayLevelMusic()
        {
            if (library == null) return;
            darkSource.Stop();
            lightSource.Stop();
            darkSource.clip = library.darkLayer;
            lightSource.clip = library.lightLayer;
            lightLayerLevel = 0f;
            lightLayerTarget = 0f;
            duckLevel = duckTarget = 1f;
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
            musicPlaying = false;
        }

        private void UpdateMusicVolumes()
        {
            float baseVolume = library != null ? library.musicVolume : 1f;
            darkSource.volume = baseVolume * duckLevel;
            lightSource.volume = baseVolume * duckLevel * lightLayerLevel;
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

            // Music layer fades.
            if (musicPlaying)
            {
                lightLayerLevel = Mathf.MoveTowards(lightLayerLevel, lightLayerTarget, dt / library.lightLayerFadeTime);
                duckLevel = Mathf.MoveTowards(duckLevel, duckTarget, dt / library.musicDuckTime);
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
            PlayInternal(GameSound.OrbCollect, 1f, 1f + orbChainStep * library.orbChainPitchStep);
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
