using Ojas.Systems;
using UnityEngine;
using UnityEngine.Pool;

namespace Ojas.Enemies
{
    /// <summary>
    /// Shadow Spitter (GDD 6.2): rooted on a ledge. Turns to face Ojas when he is in range, glows red with
    /// flashing eyes (the warning), then spits a slow dark orb that arcs toward him. Orbs are pooled per
    /// Spitter and can be destroyed by Light Strike.
    /// Patrol = idle; Chase = face Ojas, wait for the next spit; Attack = glow + spit.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ShadowSpitter : EnemyBase
    {
        private static readonly Color WarnTint = new Color(0.55f, 0.04f, 0.05f, 1f);
        private const float MinWarnTime = 0.6f;

        [SerializeField] private SpitterConfig config;
        [SerializeField] private SpitOrb orbPrefab;
        [Tooltip("Where orbs leave the mouth.")]
        [SerializeField] private Transform mouth;

        private ObjectPool<SpitOrb> pool;
        private float lastSpitTime = float.NegativeInfinity;
        private float idleTimer;

        protected override EnemyConfig BaseConfig => config;

        private float WarnTime => Mathf.Max(MinWarnTime, config.attackWarnTime);

        protected override void Awake()
        {
            base.Awake();
            if (!enabled) return;
            if (orbPrefab == null || mouth == null)
            {
                Debug.LogError($"[ShadowSpitter] '{name}': Orb Prefab or Mouth is not assigned. Disabling.", this);
                enabled = false;
                return;
            }
            rb.bodyType = RigidbodyType2D.Kinematic;

            int size = config.orbPoolSize;
            pool = new ObjectPool<SpitOrb>(CreateOrb, o => o.gameObject.SetActive(true), o => o.gameObject.SetActive(false),
                o => { if (o != null) Destroy(o.gameObject); }, false, size, size);
            SpitOrb[] warm = new SpitOrb[size]; // load-time only
            for (int i = 0; i < size; i++) warm[i] = pool.Get();
            for (int i = 0; i < size; i++) pool.Release(warm[i]);
        }

        private SpitOrb CreateOrb()
        {
            SpitOrb orb = Instantiate(orbPrefab, transform.parent);
            orb.Bind(pool);
            orb.gameObject.SetActive(false);
            return orb;
        }

        protected override void OnStateEntered(EnemyState previous, EnemyState next)
        {
            if (next == EnemyState.Attack) BeginWarning(WarnTime);
            if (next != EnemyState.Attack) SetVisualSquash(Vector2.one);
        }

        protected override void TickPatrol(float dt)
        {
            idleTimer += dt;
            float s = Mathf.Sin(idleTimer * 2.5f) * 0.03f;
            SetVisualSquash(new Vector2(1f - s, 1f + s));
            if (DistanceToPlayer(out _) <= config.detectRange) ChangeState(EnemyState.Chase);
        }

        protected override void TickChase(float dt)
        {
            float distance = DistanceToPlayer(out Vector2 player);
            if (distance > config.loseRange) { ChangeState(EnemyState.Patrol); return; }
            SetFacing(player.x >= rb.position.x ? 1 : -1);
            if (Time.time - lastSpitTime >= config.spitInterval - WarnTime) ChangeState(EnemyState.Attack);
        }

        protected override void TickAttack(float dt)
        {
            float t = Mathf.Clamp01(stateTime / WarnTime);
            SetVisualSquash(new Vector2(1f + 0.15f * t, 1f - 0.1f * t)); // swells before spitting
            if (TryGetPlayer(out Vector2 player)) SetFacing(player.x >= rb.position.x ? 1 : -1);
            if (stateTime < WarnTime) return;

            Spit(player);
            lastSpitTime = Time.time;
            SetVisualSquash(new Vector2(0.85f, 1.15f));
            ChangeState(EnemyState.Chase);
        }

        private void Spit(Vector2 target)
        {
            if (pool.CountInactive == 0) return; // all orbs in flight: skip instead of allocating
            Vector2 from = mouth.position;
            float t = config.orbFlightTime;
            float g = config.orbGravity;
            Vector2 d = target - from;
            // Ballistic launch that reaches the target in time t under gravity g.
            Vector2 velocity = new Vector2(d.x / t, (d.y + 0.5f * g * t * t) / t);
            pool.Get().Launch(from, velocity, g, config.orbLifetime, config.orbDamage);
            AudioManager.PlayAt(GameSound.SpitterSpit, from);
        }

        protected override Color BodyTint()
        {
            if (State != EnemyState.Attack) return BaseBodyColor;
            float pulse = 0.5f + 0.5f * Mathf.Sin(stateTime * 24f);
            return Color.Lerp(BaseBodyColor, WarnTint, Mathf.Clamp01(stateTime / WarnTime) * (0.6f + 0.4f * pulse));
        }

        protected override void OnReset()
        {
            lastSpitTime = float.NegativeInfinity;
            idleTimer = 0f;
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            pool?.Clear();
        }
    }
}
