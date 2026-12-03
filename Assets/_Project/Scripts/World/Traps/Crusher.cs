using Ojas.Player;
using Ojas.Systems;
using UnityEngine;

namespace Ojas.World.Traps
{
    /// <summary>
    /// Crusher (GDD 6.1): a heavy stone block that slams down on a fixed timer. Before every slam it shakes,
    /// drops dust and its red underside glows (the warning). Being under it during the slam is instant death.
    /// The top is solid, so Ojas can ride it.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    [DisallowMultipleComponent]
    public sealed class Crusher : MonoBehaviour
    {
        private enum State { Up, Warning, Slamming, Down, Rising }

        private const int MaxOverlaps = 2;
        private const float KillZoneHeight = 0.35f;

        [SerializeField] private TrapConfig config;
        [Tooltip("How far the block drops, in units (top of the floor below to the block's bottom).")]
        [SerializeField, Min(0.5f)] private float dropDistance = 3f;
        [Tooltip("Seconds added to the first cycle, so neighbouring crushers can be out of step.")]
        [SerializeField, Min(0f)] private float timeOffset;
        [SerializeField] private Transform visual;
        [Tooltip("Red underside; glows during the warning.")]
        [SerializeField] private SpriteRenderer warningGlow;
        [Tooltip("Looping dust that falls during the warning.")]
        [SerializeField] private ParticleSystem warningDust;
        [SerializeField] private PooledVfx slamVfx;
        [SerializeField] private LayerMask playerLayer;

        private readonly Collider2D[] overlaps = new Collider2D[MaxOverlaps];
        private ContactFilter2D playerFilter;
        private Rigidbody2D rb;
        private BoxCollider2D box;
        private Vector2 top;
        private Vector3 visualHome;
        private State state;
        private float timer;
        private float speed;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            box = GetComponent<BoxCollider2D>();
            if (config == null) { Debug.LogError($"[Crusher] '{name}': TrapConfig is not assigned. Disabling.", this); enabled = false; return; }
            if (visual == null) Debug.LogError($"[Crusher] '{name}': Visual is not assigned; it won't shake.", this);
            if (warningGlow == null || warningDust == null) Debug.LogError($"[Crusher] '{name}': Warning glow or dust is not assigned; the warning is weaker.", this);
            if (playerLayer.value == 0) Debug.LogError($"[Crusher] '{name}': Player Layer is empty; it can't crush Ojas.", this);

            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            top = rb.position;
            if (visual != null) visualHome = visual.localPosition;
            playerFilter = new ContactFilter2D();
            playerFilter.SetLayerMask(playerLayer);
            playerFilter.useTriggers = false;
            timer = -timeOffset;
            SetGlow(0f);
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            timer += dt;
            switch (state)
            {
                case State.Up:
                    rb.linearVelocity = Vector2.zero;
                    if (timer >= config.crusherInterval) Enter(State.Warning);
                    break;

                case State.Warning:
                    rb.linearVelocity = Vector2.zero;
                    float w = Mathf.Clamp01(timer / config.crusherWarnTime);
                    if (visual != null)
                    {
                        float a = config.crusherShakeAmount * (0.4f + 0.6f * w);
                        visual.localPosition = visualHome + new Vector3(Mathf.Sin(timer * 80f) * a, 0f, 0f);
                    }
                    SetGlow(0.35f + 0.65f * Mathf.Abs(Mathf.Sin(timer * 18f)));
                    if (timer >= config.crusherWarnTime) Enter(State.Slamming);
                    break;

                case State.Slamming:
                    float remaining = rb.position.y - (top.y - dropDistance);
                    float step = config.crusherSlamSpeed * dt;
                    if (remaining <= step)
                    {
                        rb.linearVelocity = new Vector2(0f, -remaining / dt);
                        CheckCrush();
                        Enter(State.Down);
                        AudioManager.PlayAt(GameSound.CrusherSlam, transform.position);
                        CameraShakeIfNear(0.25f);
                        if (PoolManager.Instance != null) PoolManager.Instance.PlayVfx(slamVfx, BottomCenter(-remaining));
                    }
                    else
                    {
                        rb.linearVelocity = new Vector2(0f, -config.crusherSlamSpeed);
                        CheckCrush();
                    }
                    break;

                case State.Down:
                    rb.linearVelocity = Vector2.zero;
                    if (timer >= config.crusherHoldTime) Enter(State.Rising);
                    break;

                case State.Rising:
                    float up = top.y - rb.position.y;
                    float rise = config.crusherRiseSpeed * dt;
                    if (up <= rise) { rb.linearVelocity = new Vector2(0f, up / dt); Enter(State.Up); }
                    else rb.linearVelocity = new Vector2(0f, config.crusherRiseSpeed);
                    break;
            }
        }

        private void Enter(State next)
        {
            state = next;
            timer = 0f;
            if (next == State.Warning)
            {
                if (warningDust != null) warningDust.Play();
                AudioManager.PlayAt(GameSound.TrapShake, transform.position, 1f, 0.7f);
            }
            else if (next == State.Slamming)
            {
                if (visual != null) visual.localPosition = visualHome;
                if (warningDust != null) warningDust.Stop();
                SetGlow(1f);
            }
            else if (next == State.Rising || next == State.Up)
            {
                SetGlow(0f);
            }
        }

        // Ojas under the falling block (in the thin zone just below its bottom) is crushed.
        private void CheckCrush()
        {
            Bounds b = box.bounds;
            Vector2 center = new Vector2(b.center.x, b.min.y - KillZoneHeight * 0.5f + 0.05f);
            Vector2 size = new Vector2(b.size.x - 0.2f, KillZoneHeight);
            int count = Physics2D.OverlapBox(center, size, 0f, playerFilter, overlaps);
            for (int i = 0; i < count; i++)
            {
                if (!overlaps[i].CompareTag("Player")) continue;
                OjasDamage player = OjasDamage.Instance;
                if (player != null) player.Kill();
            }
        }

        private Vector3 BottomCenter(float extraY)
        {
            Bounds b = box.bounds;
            return new Vector3(b.center.x, b.min.y + extraY, 0f);
        }

        private void SetGlow(float alpha)
        {
            if (warningGlow == null) return;
            Color c = warningGlow.color;
            c.a = alpha;
            warningGlow.color = c;
        }

        private void CameraShakeIfNear(float strength)
        {
            OjasDamage player = OjasDamage.Instance;
            if (player == null) return;
            float dx = player.transform.position.x - transform.position.x;
            if (dx < 8f && dx > -8f) CameraShake.Shake(strength);
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            BoxCollider2D b = GetComponent<BoxCollider2D>();
            if (b == null) return;
            Vector3 p = Application.isPlaying ? (Vector3)top : transform.position;
            Gizmos.color = new Color(0.9f, 0.2f, 0.16f, 0.5f);
            Gizmos.DrawWireCube(p + (Vector3)b.offset + Vector3.down * dropDistance, b.size);
        }
#endif
    }
}
