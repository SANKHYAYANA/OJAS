using Ojas.Core;
using Ojas.Player;
using Ojas.Systems;
using UnityEngine;

namespace Ojas.World.Traps
{
    /// <summary>
    /// Falling platform (GDD 6.1): when Ojas lands on it, it shakes (the warning), falls, and comes back
    /// after a few seconds. Also comes back at once when Ojas respawns.
    /// Needs a kinematic Rigidbody2D so Ojas rides it down for the first moment of the fall.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    [DisallowMultipleComponent]
    public sealed class FallingPlatform : MonoBehaviour
    {
        private enum State { Idle, Shaking, Falling, Gone, Returning }

        private const float FallTime = 1.4f;

        [SerializeField] private TrapConfig config;
        [Tooltip("Child holding the art. It shakes; the collider does not, so the hitbox stays fair.")]
        [SerializeField] private Transform visual;
        [SerializeField] private SpriteRenderer[] renderers = System.Array.Empty<SpriteRenderer>();

        private Rigidbody2D rb;
        private BoxCollider2D box;
        private Vector2 home;
        private Vector3 visualHome;
        private Color[] baseColors;
        private State state;
        private float timer;
        private float fallSpeed;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            box = GetComponent<BoxCollider2D>();
            if (config == null) { Debug.LogError($"[FallingPlatform] '{name}': TrapConfig is not assigned. Disabling.", this); enabled = false; return; }
            if (visual == null) Debug.LogError($"[FallingPlatform] '{name}': Visual is not assigned; it won't shake.", this);

            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            home = rb.position;
            if (visual != null) visualHome = visual.localPosition;
            baseColors = new Color[renderers.Length];
            for (int i = 0; i < renderers.Length; i++) baseColors[i] = renderers[i] != null ? renderers[i].color : Color.white;
        }

        private void OnEnable()
        {
            OjasController.StoodOn += OnStoodOn;
            GameEvents.PlayerRespawned += OnPlayerRespawned;
        }

        private void OnDisable()
        {
            OjasController.StoodOn -= OnStoodOn;
            GameEvents.PlayerRespawned -= OnPlayerRespawned;
        }

        private void OnStoodOn(Collider2D ground)
        {
            if (state != State.Idle || ground != box) return;
            state = State.Shaking;
            timer = 0f;
            AudioManager.PlayAt(GameSound.TrapShake, transform.position);
        }

        private void OnPlayerRespawned(Vector2 position)
        {
            if (state != State.Idle) Restore(false);
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            switch (state)
            {
                case State.Shaking:
                    timer += dt;
                    if (visual != null)
                    {
                        float a = config.fallShakeAmount;
                        visual.localPosition = visualHome + new Vector3(Mathf.Sin(timer * 90f) * a, Mathf.Sin(timer * 70f) * a * 0.5f, 0f);
                    }
                    if (timer >= config.fallShakeTime)
                    {
                        if (visual != null) visual.localPosition = visualHome;
                        state = State.Falling;
                        timer = 0f;
                        fallSpeed = 0f;
                        AudioManager.PlayAt(GameSound.PlatformFall, transform.position);
                    }
                    break;

                case State.Falling:
                    timer += dt;
                    fallSpeed += config.fallGravity * dt;
                    rb.linearVelocity = new Vector2(0f, -fallSpeed);
                    if (timer >= FallTime)
                    {
                        rb.linearVelocity = Vector2.zero;
                        SetVisible(false, 0f);
                        state = State.Gone;
                        timer = 0f;
                    }
                    break;

                case State.Gone:
                    timer += dt;
                    if (timer >= config.fallRespawnTime) Restore(true);
                    break;

                case State.Returning:
                    timer += dt;
                    float t = Mathf.Clamp01(timer / config.fallFadeInTime);
                    SetAlpha(t * t * (3f - 2f * t));
                    if (t >= 1f) state = State.Idle;
                    break;
            }
        }

        private void Restore(bool fade)
        {
            rb.linearVelocity = Vector2.zero;
            rb.position = home;
            transform.position = home;
            if (visual != null) visual.localPosition = visualHome;
            SetVisible(true, fade ? 0f : 1f);
            state = fade ? State.Returning : State.Idle;
            timer = 0f;
        }

        private void SetVisible(bool visible, float alpha)
        {
            box.enabled = visible;
            for (int i = 0; i < renderers.Length; i++) if (renderers[i] != null) renderers[i].enabled = visible;
            SetAlpha(alpha);
        }

        private void SetAlpha(float alpha)
        {
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                Color c = baseColors[i];
                c.a *= alpha;
                renderers[i].color = c;
            }
        }
    }
}
