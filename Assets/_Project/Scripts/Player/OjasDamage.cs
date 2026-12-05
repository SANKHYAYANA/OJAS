using Ojas.Core;
using Ojas.Systems;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Ojas.Player
{
    /// <summary>
    /// How Ojas takes damage (GDD 5.10). Enemy hits: -34 energy, knockback, white flash, 1 s of blinking
    /// invulnerability. Instant-death hazards (spikes, saws, crushers) call Kill().
    /// Hazards find Ojas through <see cref="Instance"/> (there is one Ojas per level).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class OjasDamage : MonoBehaviour
    {
        private const float BlinkInterval = 0.08f;
        private const float FlashLightMultiplier = 3f;

        public static OjasDamage Instance { get; private set; }

        [SerializeField] private OjasConfig config;
        [SerializeField] private OjasController controller;
        [SerializeField] private OjasEnergy energy;
        [SerializeField] private BoxCollider2D body;
        [Tooltip("Renderers that blink during invulnerability (body and symbol).")]
        [SerializeField] private SpriteRenderer[] blinkRenderers = System.Array.Empty<SpriteRenderer>();
        [Tooltip("Ojas's glow; flashes bright when hit.")]
        [SerializeField] private Light2D glow;
        [SerializeField] private PooledVfx hitVfx;
        [SerializeField] private PooledVfx deathVfx;

        private bool dead;
        private float invulnerableUntil = float.NegativeInfinity;
        private float flashUntil = float.NegativeInfinity;
        private float baseGlowIntensity;
        private bool blinking;

        public OjasController Controller => controller;
        public bool IsDead => dead;
        public bool IsInvulnerable => Time.time < invulnerableUntil;

        /// <summary>Bottom of Ojas's collider in world space (for stomp checks).</summary>
        public float BottomY => body != null ? body.bounds.min.y : transform.position.y - 0.5f;

        /// <summary>Current velocity.</summary>
        public Vector2 Velocity => controller != null ? controller.Velocity : Vector2.zero;

        public OjasConfig Config => config;

        /// <summary>Raised when an enemy or projectile hit lands (not on instant death).</summary>
        public event System.Action Hit;

        private void Awake()
        {
            bool valid = true;
            if (config == null) { Debug.LogError($"[OjasDamage] '{name}': OjasConfig is not assigned. Disabling.", this); valid = false; }
            if (controller == null) { Debug.LogError($"[OjasDamage] '{name}': OjasController is not assigned. Disabling.", this); valid = false; }
            if (energy == null) { Debug.LogError($"[OjasDamage] '{name}': OjasEnergy is not assigned. Disabling.", this); valid = false; }
            if (body == null) Debug.LogError($"[OjasDamage] '{name}': Body collider is not assigned; stomps use the transform instead.", this);
            if (hitVfx == null || deathVfx == null) Debug.LogError($"[OjasDamage] '{name}': Hit or death VFX is not assigned.", this);
            if (glow != null) baseGlowIntensity = glow.intensity;
            if (!valid) { enabled = false; return; }
        }

        private void OnEnable()
        {
            if (Instance != null && Instance != this) Debug.LogError($"[OjasDamage] Two Ojas in the scene: '{Instance.name}' and '{name}'. Hazards use the newest.", this);
            Instance = this;
            GameEvents.PlayerDied += OnPlayerDied;
            GameEvents.PlayerRespawned += OnPlayerRespawned;
        }

        private void OnDisable()
        {
            if (Instance == this) Instance = null;
            GameEvents.PlayerDied -= OnPlayerDied;
            GameEvents.PlayerRespawned -= OnPlayerRespawned;
            StopBlink();
        }

        /// <summary>
        /// Enemy or projectile hit from a world position: loses energy (each enemy says how much; -1 = the default) and is knocked away from the source.
        /// Ignored while invulnerable or dead. Returns true if the hit landed.
        /// </summary>
        public bool Hurt(Vector2 sourcePosition, float energyLoss = -1f)
        {
            if (!enabled || dead || IsInvulnerable) return false;
            if (controller != null && controller.IsDashing) return false; // enemies can't hurt a dashing Ojas (traps still can)

            float now = Time.time;
            invulnerableUntil = now + config.invulnerabilityTime;
            flashUntil = now + config.hitFlashTime;
            blinking = true;
            if (glow != null) glow.intensity = baseGlowIntensity * FlashLightMultiplier;

            float side = transform.position.x >= sourcePosition.x ? 1f : -1f;
            float lockTime = Mathf.Max(0.01f, config.hitControlLockTime);
            Vector2 knock = new Vector2(side * config.hitKnockbackDistance / lockTime, config.VelocityForHeight(0.6f));
            controller.Knockback(knock, lockTime);

            AudioManager.Play(GameSound.PlayerHurt);
            CameraShake.Shake(0.15f);
            if (PoolManager.Instance != null) PoolManager.Instance.PlayVfx(hitVfx, transform.position);

            Hit?.Invoke();
            energy.Drain(energyLoss >= 0f ? energyLoss : config.hitEnergyLoss); // may reach 0: RespawnController handles that death
            return true;
        }

        /// <summary>Instant death (spikes, saws, crushers). Respawns at the last Diya.</summary>
        public void Kill()
        {
            if (!enabled || dead) return;
            if (PoolManager.Instance != null) PoolManager.Instance.PlayVfx(deathVfx, transform.position);
            CameraShake.Shake(0.2f);
            GameEvents.RaisePlayerDied(); // OnPlayerDied marks us dead
        }

        private void OnPlayerDied()
        {
            dead = true;
            StopBlink();
        }

        private void OnPlayerRespawned(Vector2 position)
        {
            dead = false;
            invulnerableUntil = float.NegativeInfinity;
            StopBlink();
        }

        private void Update()
        {
            if (!blinking) return;
            float now = Time.time;

            if (glow != null && now >= flashUntil) glow.intensity = baseGlowIntensity;

            if (now >= invulnerableUntil)
            {
                StopBlink();
                return;
            }
            bool visible = Mathf.FloorToInt((invulnerableUntil - now) / BlinkInterval) % 2 == 0;
            for (int i = 0; i < blinkRenderers.Length; i++)
                if (blinkRenderers[i] != null) blinkRenderers[i].enabled = visible;
        }

        private void StopBlink()
        {
            blinking = false;
            for (int i = 0; i < blinkRenderers.Length; i++)
                if (blinkRenderers[i] != null) blinkRenderers[i].enabled = true;
            if (glow != null) glow.intensity = baseGlowIntensity;
        }
    }
}
