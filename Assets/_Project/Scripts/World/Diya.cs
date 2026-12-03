using Ojas.Core;
using Ojas.Player;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Ojas.World
{
    /// <summary>
    /// Checkpoint lamp (GDD 5.7). Lights when Ojas touches it: flame, light, chime, energy refill,
    /// and raises GameEvents.DiyaLit (checkpoint save + color wave). The Great Diya ends the level.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    [DisallowMultipleComponent]
    public sealed class Diya : MonoBehaviour
    {
        public enum DiyaKind { Checkpoint, Great }

        [SerializeField] private DiyaKind kind = DiyaKind.Checkpoint;
        [SerializeField] private WorldConfig worldConfig;

        [Header("Parts")]
        [SerializeField] private SpriteRenderer lampRenderer;
        [SerializeField] private ParticleSystem flame;
        [SerializeField] private Light2D flameLight;
        [Tooltip("Where Ojas reappears after a death.")]
        [SerializeField] private Transform spawnPoint;
        [Tooltip("Sparkle ring that rides out on the colour wave (pooled).")]
        [SerializeField] private Ojas.Systems.PooledVfx ringVfx;

        [Header("Look")]
        [SerializeField] private Color unlitColor = new Color(0.71f, 0.68f, 0.65f);
        [SerializeField] private Color litColor = new Color(0.85f, 0.47f, 0.23f);

        public bool IsLit { get; private set; }
        public bool IsGreat => kind == DiyaKind.Great;
        public Vector2 SpawnPosition => spawnPoint != null ? (Vector2)spawnPoint.position : (Vector2)transform.position;
        public float RestoreRadius => worldConfig == null ? 0f : (IsGreat ? worldConfig.greatDiyaRestoreRadius : worldConfig.diyaRestoreRadius);

        private float lightTargetIntensity;
        private float lightTimer;
        private bool valid;

        private void Awake()
        {
            valid = true;
            if (worldConfig == null) { Debug.LogError($"[Diya] '{name}': WorldConfig is not assigned.", this); valid = false; }
            if (lampRenderer == null) { Debug.LogError($"[Diya] '{name}': Lamp Renderer is not assigned.", this); valid = false; }
            if (flame == null) { Debug.LogError($"[Diya] '{name}': Flame particles are not assigned.", this); valid = false; }
            if (flameLight == null) { Debug.LogError($"[Diya] '{name}': Flame Light2D is not assigned.", this); valid = false; }
            if (spawnPoint == null) Debug.LogError($"[Diya] '{name}': Spawn Point is not assigned; using the Diya position.", this);

            if (!GetComponent<Collider2D>().isTrigger)
                Debug.LogError($"[Diya] '{name}': its Collider2D must be a trigger.", this);

            if (valid)
            {
                lightTargetIntensity = flameLight.intensity;
                flameLight.intensity = 0f;
                flameLight.enabled = false;
                flame.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                lampRenderer.color = unlitColor;
            }

            enabled = false; // Update runs only while the light eases in. Trigger messages still arrive.
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (IsLit || !valid || !other.CompareTag("Player")) return;

            OjasEnergy energy = null;
            Rigidbody2D body = other.attachedRigidbody;
            if (body != null) body.TryGetComponent(out energy);
            LightUp(energy);
        }

        /// <summary>Lights the Diya. Also called by Light Burst later. Refills the given energy, if any.</summary>
        public void LightUp(OjasEnergy energyToRefill)
        {
            if (IsLit || !valid) return;
            IsLit = true;

            lampRenderer.color = litColor;
            flame.Play(true);
            flameLight.enabled = true;
            lightTimer = 0f;
            enabled = true;

            if (energyToRefill != null) energyToRefill.Refill();
            if (ringVfx != null && Ojas.Systems.PoolManager.Instance != null)
                Ojas.Systems.PoolManager.Instance.PlayVfx(ringVfx, lampRenderer.transform.position, false, IsGreat ? 1.6f : 1f);
            GameEvents.RaiseDiyaLit(this); // AudioManager plays the chime and fades in the light music layer
        }

        private void Update()
        {
            lightTimer += Time.deltaTime;
            float t = Mathf.Clamp01(lightTimer / worldConfig.diyaLightFadeTime);
            float eased = 1f - (1f - t) * (1f - t); // ease-out
            flameLight.intensity = lightTargetIntensity * eased;
            if (t >= 1f) enabled = false;
        }
    }
}
