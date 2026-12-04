using Ojas.Core;
using Ojas.Player;
using Ojas.Systems;
using Unity.Cinemachine;
using UnityEngine;

namespace Ojas.World.Chase
{
    /// <summary>
    /// Rahu's Shadow Chase (GDD 5.14). When Ojas passes the trigger X, a giant shadow hand rises from the void
    /// behind him (the warning), then sweeps after him. Touching its front is instant death. The camera leads
    /// further ahead and the music switches to the boss track. Lighting the Great Diya burns it away.
    /// If Ojas dies, the hand sinks and the chase restarts when he passes the trigger again.
    /// Lives on the moving root, with a kinematic Rigidbody2D and a trigger collider on the Hazard layer.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    [DisallowMultipleComponent]
    public sealed class RahuHandChase : MonoBehaviour
    {
        private enum State { Waiting, Rising, Chasing, Burning, Done }

        [SerializeField] private ChaseConfig config;
        [Tooltip("The chase starts when Ojas passes this world X.")]
        [SerializeField] private float triggerX;
        [Tooltip("The hand never moves past this world X (just before the Great Diya).")]
        [SerializeField] private float endX;
        [Tooltip("World Y of the hand's root while chasing.")]
        [SerializeField] private float chaseY;
        [Tooltip("Distance from the root to the hand's front (fingertips), in units.")]
        [SerializeField] private float frontOffset = 2f;
        [Tooltip("Scales the normal chase speed for this level (Level 1 uses a gentler hand). The catch-up speed is not scaled.")]
        [SerializeField, Range(0.5f, 1.2f)] private float speedScale = 1f;
        [SerializeField] private SpriteRenderer[] renderers = System.Array.Empty<SpriteRenderer>();
        [SerializeField] private ParticleSystem smoke;
        [SerializeField] private PooledVfx burnVfx;
        [Tooltip("Optional: the follow camera's composer, for the chase framing.")]
        [SerializeField] private CinemachinePositionComposer composer;

        private Rigidbody2D rb;
        private Collider2D killZone;
        private State state;
        private float timer;
        private float riseStartY;
        private float[] baseAlpha;
        private float normalScreenX;
        private float cameraBlend;      // 0 = normal framing, 1 = chase framing
        private float cameraBlendTarget;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            killZone = GetComponent<Collider2D>();
            if (config == null) { Debug.LogError($"[RahuHandChase] '{name}': ChaseConfig is not assigned. Disabling.", this); enabled = false; return; }
            if (renderers.Length == 0) Debug.LogError($"[RahuHandChase] '{name}': No renderers assigned; the hand is invisible.", this);
            if (burnVfx == null) Debug.LogError($"[RahuHandChase] '{name}': Burn VFX is not assigned.", this);
            if (composer == null) Debug.LogWarning($"[RahuHandChase] '{name}': No camera composer assigned; the camera won't lead ahead during the chase.", this);

            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            killZone.isTrigger = true;
            baseAlpha = new float[renderers.Length];
            for (int i = 0; i < renderers.Length; i++) baseAlpha[i] = renderers[i] != null ? renderers[i].color.a : 1f;
            if (composer != null) normalScreenX = composer.Composition.ScreenPosition.x;
            Hide();
        }

        private void OnEnable()
        {
            GameEvents.PlayerRespawned += OnPlayerRespawned;
            GameEvents.LevelCompleted += OnLevelCompleted;
        }

        private void OnDisable()
        {
            GameEvents.PlayerRespawned -= OnPlayerRespawned;
            GameEvents.LevelCompleted -= OnLevelCompleted;
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            OjasDamage player = OjasDamage.Instance;

            switch (state)
            {
                case State.Waiting:
                    if (player == null || player.IsDead || player.transform.position.x < triggerX) return;
                    StartRise(player.transform.position.x);
                    break;

                case State.Rising:
                    timer += dt;
                    float t = Mathf.Clamp01(timer / config.riseTime);
                    float eased = 1f - (1f - t) * (1f - t) * (1f - t);
                    rb.MovePosition(new Vector2(rb.position.x, Mathf.Lerp(riseStartY, chaseY, eased)));
                    if (t >= 1f) { state = State.Chasing; killZone.enabled = true; }
                    break;

                case State.Chasing:
                    float speed = config.speed * speedScale;
                    if (player != null)
                    {
                        float behind = player.transform.position.x - (rb.position.x + frontOffset);
                        if (behind > config.catchUpDistance) speed = config.catchUpSpeed;
                    }
                    float x = Mathf.Min(rb.position.x + speed * dt, endX - frontOffset);
                    rb.MovePosition(new Vector2(x, chaseY));
                    break;

                case State.Burning:
                    timer += dt;
                    float b = Mathf.Clamp01(timer / config.burnTime);
                    SetAlpha(1f - b);
                    rb.MovePosition(rb.position + new Vector2(0f, -3f * dt));
                    if (b >= 1f) { state = State.Done; Hide(); }
                    break;
            }
        }

        private void Update()
        {
            if (composer == null) return;
            if (Mathf.Approximately(cameraBlend, cameraBlendTarget)) return;
            cameraBlend = Mathf.MoveTowards(cameraBlend, cameraBlendTarget, Time.deltaTime / config.cameraEaseTime);
            float e = cameraBlend * cameraBlend * (3f - 2f * cameraBlend);
            ScreenComposerSettings c = composer.Composition;
            c.ScreenPosition.x = Mathf.Lerp(normalScreenX, config.cameraScreenX, e);
            composer.Composition = c;
        }

        private void StartRise(float playerX)
        {
            state = State.Rising;
            timer = 0f;
            float startX = playerX - config.startDistanceBehind - frontOffset;
            riseStartY = chaseY - config.riseDepth;
            rb.position = new Vector2(startX, riseStartY);
            transform.position = rb.position;
            SetVisible(true);
            SetAlpha(1f);
            killZone.enabled = false; // harmless while rising (the warning)
            if (smoke != null) smoke.Play();
            AudioManager.Play(GameSound.RahuRoar);
            CameraShake.Shake(0.3f);
            cameraBlendTarget = 1f;
            GameEvents.RaiseChaseChanged(true);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (state != State.Chasing || !other.CompareTag("Player")) return;
            OjasDamage player = OjasDamage.Instance;
            if (player != null) player.Kill();
        }

        private void OnPlayerRespawned(Vector2 position)
        {
            if (state == State.Done || state == State.Burning || state == State.Waiting) return;
            Hide(); // sinks back; the chase restarts when Ojas passes the trigger again
            GameEvents.RaiseChaseChanged(false);
        }

        private void OnLevelCompleted()
        {
            if (state != State.Rising && state != State.Chasing) return;
            state = State.Burning;
            timer = 0f;
            killZone.enabled = false;
            if (PoolManager.Instance != null) PoolManager.Instance.PlayVfx(burnVfx, transform.position + new Vector3(frontOffset, 2f, 0f));
            AudioManager.Play(GameSound.RahuRoar, 1f, 0.8f);
            if (smoke != null) smoke.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            cameraBlendTarget = 0f;
            GameEvents.RaiseChaseChanged(false);
        }

        private void Hide()
        {
            state = state == State.Done ? State.Done : State.Waiting;
            timer = 0f;
            if (killZone != null) killZone.enabled = false;
            SetVisible(false);
            if (smoke != null) smoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            cameraBlendTarget = 0f;
        }

        private void SetVisible(bool visible)
        {
            for (int i = 0; i < renderers.Length; i++) if (renderers[i] != null) renderers[i].enabled = visible;
        }

        private void SetAlpha(float a)
        {
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                Color c = renderers[i].color;
                c.a = baseAlpha[i] * a;
                renderers[i].color = c;
            }
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.9f, 0.2f, 0.16f, 0.8f);
            Gizmos.DrawLine(new Vector3(triggerX, chaseY - 6f, 0f), new Vector3(triggerX, chaseY + 10f, 0f));
            Gizmos.DrawLine(new Vector3(endX, chaseY - 6f, 0f), new Vector3(endX, chaseY + 10f, 0f));
        }
#endif
    }
}
