using Ojas.World;
using UnityEngine;

namespace Ojas.Player
{
    /// <summary>
    /// Orb magnet: light orbs within a small radius drift, then rush, into Ojas (accelerating, so the last moment snaps).
    /// Each collect in a quick run climbs a pentatonic scale (AudioManager). Walks the LightOrb registry in
    /// FixedUpdate: a squared-distance check per active orb, no physics queries, no allocations.
    /// On only where the scene turns the feel systems on.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class OrbMagnet : MonoBehaviour
    {
        [SerializeField] private OjasController controller;
        [SerializeField] private OjasEnergy energy;
        [SerializeField] private OjasAbilities abilities;

        [SerializeField, Min(0.5f)] private float radius = 2.5f;
        [Tooltip("Pull acceleration, units/s².")]
        [SerializeField, Min(1f)] private float acceleration = 55f;
        [SerializeField, Min(1f)] private float maxSpeed = 22f;
        [SerializeField, Min(0.05f)] private float collectDistance = 0.3f;
        [Tooltip("Aim at the body's centre (offset from the pivot).")]
        [SerializeField] private Vector2 targetOffset = Vector2.zero;

        private Transform body;
        private bool dead;

        private void Awake()
        {
            if (controller == null) { Debug.LogError($"[OrbMagnet] '{name}': OjasController is not assigned. Disabling.", this); enabled = false; return; }
            if (energy == null) Debug.LogError($"[OrbMagnet] '{name}': OjasEnergy is not assigned; magnet orbs give no energy.", this);
            body = controller.transform;
        }

        private void Start()
        {
            if (abilities == null || !abilities.FeelSystemsOn) enabled = false; // off in this scene
        }

        private void OnEnable()
        {
            if (controller == null) return;
            controller.Respawned += OnRespawned;
            Core.GameEvents.PlayerDied += OnDied;
        }

        private void OnDisable()
        {
            if (controller == null) return;
            controller.Respawned -= OnRespawned;
            Core.GameEvents.PlayerDied -= OnDied;
        }

        private void OnDied() => dead = true;

        private void OnRespawned()
        {
            dead = false;
            for (int i = 0; i < LightOrb.ActiveCount; i++) LightOrb.GetActive(i).ReturnHome();
        }

        private void FixedUpdate()
        {
            if (dead) return;
            float dt = Time.fixedDeltaTime;
            Vector3 p = body.position;
            Vector3 target = new Vector3(p.x + targetOffset.x, p.y + targetOffset.y, 0f);
            float r2 = radius * radius;

            // Backwards: collecting an orb swap-removes it from the registry.
            for (int i = LightOrb.ActiveCount - 1; i >= 0; i--)
            {
                LightOrb orb = LightOrb.GetActive(i);
                if (!orb.Pulled)
                {
                    Vector3 o = orb.transform.position;
                    float dx = o.x - target.x, dy = o.y - target.y;
                    if (dx * dx + dy * dy > r2) continue;
                }
                if (orb.MagnetStep(target, acceleration, maxSpeed, collectDistance, dt)) orb.Collect(energy);
            }
        }
    }
}
