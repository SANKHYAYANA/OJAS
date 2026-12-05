using Ojas.Core;
using Ojas.Player;
using Ojas.Systems;
using Ojas.World;
using UnityEngine;

namespace Ojas.Enemies
{
    /// <summary>The five states every shadow creature uses (GDD 6.2).</summary>
    public enum EnemyState
    {
        Patrol = 0,
        Chase = 1,
        Attack = 2,
        Stunned = 3,
        Dead = 4,
    }

    /// <summary>
    /// Shared behaviour for every shadow creature (GDD 3, 6.2): a small state machine (Patrol, Chase, Attack,
    /// Stunned, Dead), health, hit flash, knockback, stomp handling, red-eye warnings, edge smoke, and a death
    /// burst into smoke that drops a light orb.
    ///
    /// Layout: the root holds the Rigidbody2D, this script and a trigger hurtbox on the Hazard layer (touches
    /// Ojas, hit by Light Strike). An optional child "Body" collider on the Enemy layer collides with the ground.
    /// Enemies are placed in the level and reused: when Ojas respawns, living enemies reset to their start.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public abstract class EnemyBase : MonoBehaviour, IDamageable
    {
        private const float StompContactGrace = 0.15f;
        private const float FallOutY = -30f;
        private const float GroundProbeDepth = 0.6f;
        private const int MaxProbeHits = 2;

        [Header("Parts")]
        [Tooltip("Trigger on the Hazard layer: touches Ojas and is what Light Strike hits.")]
        [SerializeField] protected Collider2D hurtbox;
        [Tooltip("Solid collider on the Enemy layer (walkers). Leave empty for flyers.")]
        [SerializeField] protected Collider2D bodyCollider;
        [Tooltip("Child holding the art. Flipped to face, squashed for wind-ups.")]
        [SerializeField] protected Transform visual;
        [SerializeField] protected SpriteRenderer bodyRenderer;
        [Tooltip("Glowing red eyes. They flash before every attack.")]
        [SerializeField] protected SpriteRenderer[] eyes = System.Array.Empty<SpriteRenderer>();
        [Tooltip("Looping smoke at the body's edges.")]
        [SerializeField] protected ParticleSystem edgeSmoke;
        [SerializeField] protected PooledVfx deathVfx;
        [Tooltip("A light orb child, hidden until the enemy is defeated.")]
        [SerializeField] protected LightOrb dropOrb;
        [Tooltip("What counts as ground and walls for ledge checks.")]
        [SerializeField] protected LayerMask groundLayers;

        public EnemyState State { get; private set; }
        public bool IsAlive => State != EnemyState.Dead;
        public int Health { get; private set; }
        public int MaxHealth => BaseConfig != null ? BaseConfig.maxHealth : 1;

        /// <summary>Raised when health changes (hit, or reset when Ojas respawns). Arguments: current, max.</summary>
        public event System.Action<int, int> HealthChanged;

        /// <summary>Light energy Ojas loses on touching this enemy right now (the Brute hits harder while charging).</summary>
        protected virtual float ContactDamage => BaseConfig.contactDamage;
        public int Facing { get; private set; } = 1;

        protected Rigidbody2D rb;
        protected float stateTime;
        protected ContactFilter2D groundFilter;

        private readonly RaycastHit2D[] probeHits = new RaycastHit2D[MaxProbeHits];
        private Vector2 spawnPosition;
        private int spawnFacing;
        private Color bodyColor;
        private Color[] eyeColors;
        private Vector3[] eyeScales;
        private Vector3 visualScale = Vector3.one;
        private float flashUntil = float.NegativeInfinity;
        private float warnStart = float.NegativeInfinity;
        private float warnUntil = float.NegativeInfinity;
        private float stunUntil;
        private float noContactUntil = float.NegativeInfinity;
        private Vector2 kinematicKnock;
        private float orbDropAt = float.PositiveInfinity;
        private bool valid;

        /// <summary>The config shared by every enemy (each type returns its own config here).</summary>
        protected abstract EnemyConfig BaseConfig { get; }

        // ---------- Unity lifecycle ----------

        protected virtual void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            // Subscribed once for the object's life (every += or -= on an event allocates); ignored while disabled.
            GameEvents.PlayerRespawned += OnPlayerRespawned;
            valid = true;
            if (BaseConfig == null) { Debug.LogError($"[{GetType().Name}] '{name}': Config is not assigned. Disabling.", this); valid = false; }
            if (hurtbox == null) { Debug.LogError($"[{GetType().Name}] '{name}': Hurtbox is not assigned. Disabling.", this); valid = false; }
            if (visual == null || bodyRenderer == null) { Debug.LogError($"[{GetType().Name}] '{name}': Visual or Body Renderer is not assigned. Disabling.", this); valid = false; }
            if (eyes.Length == 0) Debug.LogError($"[{GetType().Name}] '{name}': No eyes assigned; attacks will have no warning flash.", this);
            if (deathVfx == null) Debug.LogError($"[{GetType().Name}] '{name}': Death VFX is not assigned.", this);
            if (dropOrb == null) Debug.LogError($"[{GetType().Name}] '{name}': Drop Orb is not assigned; it won't drop a light orb.", this);
            if (!valid) { enabled = false; return; }

            hurtbox.isTrigger = true;
            groundFilter = new ContactFilter2D();
            groundFilter.SetLayerMask(groundLayers);
            groundFilter.useTriggers = false;

            spawnPosition = rb.position;
            visualScale = visual.localScale;
            spawnFacing = visualScale.x < 0f ? -1 : 1;
            visualScale.x = Mathf.Abs(visualScale.x);
            bodyColor = bodyRenderer.color;
            eyeColors = new Color[eyes.Length];
            eyeScales = new Vector3[eyes.Length];
            for (int i = 0; i < eyes.Length; i++)
            {
                if (eyes[i] == null) continue;
                eyeColors[i] = eyes[i].color;
                eyeScales[i] = eyes[i].transform.localScale;
            }
            if (dropOrb != null) dropOrb.gameObject.SetActive(false);

            Health = BaseConfig.maxHealth;
            SetFacing(spawnFacing);
        }

        protected virtual void OnEnable()
        {
            if (!valid) return;
            DamageableRegistry.Register(hurtbox, this);
        }

        protected virtual void OnDisable()
        {
            if (hurtbox != null) DamageableRegistry.Unregister(hurtbox);
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            if (State == EnemyState.Dead)
            {
                if (Time.time >= orbDropAt)
                {
                    orbDropAt = float.PositiveInfinity;
                    if (dropOrb != null) dropOrb.Spawn(DeathPosition + Vector2.up * 0.3f);
                }
                return;
            }

            stateTime += dt;
            if (rb.position.y < FallOutY) { Die(false); return; }

            switch (State)
            {
                case EnemyState.Patrol: TickPatrol(dt); break;
                case EnemyState.Chase: TickChase(dt); break;
                case EnemyState.Attack: TickAttack(dt); break;
                case EnemyState.Stunned: TickStunned(dt); break;
            }
        }

        private void Update()
        {
            if (State == EnemyState.Dead) return;
            float now = Time.time;

            bodyRenderer.color = now < flashUntil ? Color.white : BodyTint();

            bool warning = now < warnUntil;
            float blink = warning ? Mathf.Abs(Mathf.Sin((now - warnStart) * 22f)) : 0f;
            float grow = warning ? 1f + 0.6f * Mathf.Clamp01((now - warnStart) / 0.15f) : 1f;
            for (int i = 0; i < eyes.Length; i++)
            {
                SpriteRenderer eye = eyes[i];
                if (eye == null) continue;
                Color c = EyeTint(eyeColors[i]);
                if (warning) c = Color.Lerp(c, new Color(1f, 0.85f, 0.8f, 1f), blink * 0.6f);
                eye.color = c;
                eye.transform.localScale = eyeScales[i] * grow;
            }
        }

        // ---------- State machine ----------

        protected void ChangeState(EnemyState next)
        {
            if (State == EnemyState.Dead) return;
            EnemyState previous = State;
            State = next;
            stateTime = 0f;
            OnStateEntered(previous, next);
        }

        /// <summary>Called after every state change.</summary>
        protected virtual void OnStateEntered(EnemyState previous, EnemyState next) { }

        protected abstract void TickPatrol(float dt);
        protected abstract void TickChase(float dt);
        protected abstract void TickAttack(float dt);

        /// <summary>Default stun: slide with the knockback, then go back to patrolling.</summary>
        protected virtual void TickStunned(float dt)
        {
            if (rb.bodyType == RigidbodyType2D.Kinematic)
            {
                rb.MovePosition(rb.position + kinematicKnock * dt);
                kinematicKnock = Vector2.MoveTowards(kinematicKnock, Vector2.zero, 20f * dt);
            }
            else
            {
                Vector2 v = rb.linearVelocity;
                v.x = Mathf.MoveTowards(v.x, 0f, 12f * dt);
                // Knockback must not push walkers off ledges either.
                if (v.x != 0f && !HasGroundAhead(v.x > 0f ? 1 : -1, 0.1f)) v.x = 0f;
                rb.linearVelocity = v;
            }
            if (Time.time >= stunUntil) ChangeState(EnemyState.Patrol);
        }

        /// <summary>Stuns for a duration (hits, the Brute's wall crash).</summary>
        protected void Stun(float duration)
        {
            stunUntil = Time.time + duration;
            ChangeState(EnemyState.Stunned);
        }

        protected float StunRemaining => Mathf.Max(0f, stunUntil - Time.time);

        // ---------- Damage ----------

        public bool TakeHit(in HitInfo hit)
        {
            if (State == EnemyState.Dead) return false;
            if (!CanBeHurtBy(in hit))
            {
                OnHitBlocked(in hit);
                return false;
            }

            Health = Mathf.Max(0, Health - hit.Damage);
            HealthChanged?.Invoke(Health, BaseConfig.maxHealth);
            flashUntil = Time.time + BaseConfig.hitFlashTime;
            if (Health <= 0)
            {
                Die(true);
                return true;
            }

            float side = rb.position.x >= hit.SourcePosition.x ? 1f : -1f;
            float knock = hit.Knockback * BaseConfig.knockbackScale;
            if (rb.bodyType == RigidbodyType2D.Kinematic) kinematicKnock = new Vector2(side * knock, 0f);
            else rb.linearVelocity = new Vector2(side * knock, knock > 0f ? 3f : rb.linearVelocity.y);
            OnHurt(in hit);
            Stun(BaseConfig.hitStunTime);
            return true;
        }

        /// <summary>Override to block some hits (the Brute only takes hits from behind or while stunned).</summary>
        protected virtual bool CanBeHurtBy(in HitInfo hit) => true;

        /// <summary>Feedback for a blocked hit.</summary>
        protected virtual void OnHitBlocked(in HitInfo hit) { }

        /// <summary>Called after a hit that didn't kill.</summary>
        protected virtual void OnHurt(in HitInfo hit) { }

        /// <summary>Whether touching Ojas right now hurts him (false e.g. while stunned).</summary>
        protected virtual bool ContactHurts => State != EnemyState.Stunned;

        // Ojas touching the hurtbox: a stomp from above, or a hit on Ojas.
        private void OnTriggerStay2D(Collider2D other)
        {
            if (State == EnemyState.Dead || !other.CompareTag("Player")) return;
            OjasDamage player = OjasDamage.Instance;
            if (player == null || player.IsDead) return;

            float now = Time.time;
            OjasConfig ojas = player.Config;
            bool above = player.Velocity.y <= 0.5f && player.BottomY >= hurtbox.bounds.max.y - ojas.stompTolerance;
            if (above)
            {
                HitInfo stomp = new HitInfo(ojas.stompDamage, HitKind.Stomp, player.transform.position, 0f);
                bool landed = TakeHit(in stomp);
                player.Controller.Bounce(BaseConfig.stompBounceHeight);
                noContactUntil = now + StompContactGrace;
                if (landed)
                {
                    AudioManager.Play(GameSound.Stomp);
                    HitStop.Trigger(ojas.hitStopDuration);
                    CameraShake.Shake(0.08f);
                }
                return;
            }

            if (now < noContactUntil || !ContactHurts) return;
            player.Hurt(rb.position, ContactDamage);
        }

        private void Die(bool effects)
        {
            State = EnemyState.Dead;
            stateTime = 0f;
            DeathPosition = rb.position;
            rb.linearVelocity = Vector2.zero;
            rb.simulated = false; // switches off every collider on this body
            if (visual != null) visual.gameObject.SetActive(false);
            if (edgeSmoke != null) edgeSmoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            OnDied();
            if (!effects) return;
            GameEvents.RaiseEnemyKilled(DeathPosition);

            if (PoolManager.Instance != null) PoolManager.Instance.PlayVfx(deathVfx, DeathPosition);
            AudioManager.PlayAt(GameSound.EnemyDie, DeathPosition);
            orbDropAt = Time.time + BaseConfig.orbDropDelay; // GDD 6.2: the smoke turns into a light orb
        }

        protected Vector2 DeathPosition { get; private set; }

        /// <summary>Called once on death (stop loops, release projectiles).</summary>
        protected virtual void OnDied() { }

        // ---------- Reset on respawn ----------

        protected virtual void OnDestroy() => GameEvents.PlayerRespawned -= OnPlayerRespawned;

        private void OnPlayerRespawned(Vector2 position)
        {
            if (!valid || !isActiveAndEnabled) return; // disabled (pooled or switched off): nothing to reset
            if (State == EnemyState.Dead) return; // defeated enemies stay defeated
            rb.position = spawnPosition;
            transform.position = spawnPosition;
            rb.linearVelocity = Vector2.zero;
            kinematicKnock = Vector2.zero;
            Health = BaseConfig.maxHealth;
            HealthChanged?.Invoke(Health, BaseConfig.maxHealth);
            flashUntil = warnUntil = float.NegativeInfinity;
            SetFacing(spawnFacing);
            SetVisualSquash(Vector2.one);
            if (visual != null) visual.localRotation = Quaternion.identity;
            OnReset();
            ChangeState(EnemyState.Patrol);
        }

        /// <summary>Called when the enemy is put back at its start after Ojas respawns.</summary>
        protected virtual void OnReset() { }

        // ---------- Helpers for subclasses ----------

        /// <summary>Starts the red-eye warning flash (GDD 6.2) with a sound.</summary>
        protected void BeginWarning(float duration)
        {
            warnStart = Time.time;
            warnUntil = warnStart + duration;
            AudioManager.PlayAt(GameSound.EnemyWarn, rb.position);
        }

        protected void EndWarning() => warnUntil = float.NegativeInfinity;

        /// <summary>Body colour when not flashing; override for tints (e.g. a red wind-up glow).</summary>
        protected virtual Color BodyTint() => bodyColor;

        /// <summary>Eye colour when not warning; override to dim eyes while stunned.</summary>
        protected virtual Color EyeTint(Color baseColor) => baseColor;

        protected Color BaseBodyColor => bodyColor;

        protected void SetFacing(int direction)
        {
            Facing = direction >= 0 ? 1 : -1;
            ApplyVisualScale(Vector2.one);
        }

        /// <summary>Squash/stretch the art (1,1 = normal). Keeps the facing flip.</summary>
        protected void SetVisualSquash(Vector2 squash) => ApplyVisualScale(squash);

        private void ApplyVisualScale(Vector2 squash)
        {
            if (visual == null) return;
            visual.localScale = new Vector3(visualScale.x * squash.x * Facing, visualScale.y * squash.y, visualScale.z);
        }

        protected bool TryGetPlayer(out Vector2 position)
        {
            OjasDamage player = OjasDamage.Instance;
            if (player == null || player.IsDead) { position = default; return false; }
            position = player.transform.position;
            return true;
        }

        /// <summary>Distance to Ojas, or infinity if there is no living Ojas.</summary>
        protected float DistanceToPlayer(out Vector2 playerPosition)
        {
            if (!TryGetPlayer(out playerPosition)) return float.PositiveInfinity;
            return Vector2.Distance(rb.position, playerPosition);
        }

        protected Bounds BodyBounds => bodyCollider != null ? bodyCollider.bounds : hurtbox.bounds;

        /// <summary>True if there is ground under the point just past the front edge (no walking off ledges).</summary>
        protected bool HasGroundAhead(int direction, float ahead)
        {
            Bounds b = BodyBounds;
            Vector2 origin = new Vector2(direction > 0 ? b.max.x + ahead : b.min.x - ahead, b.min.y + 0.1f);
            return Physics2D.Raycast(origin, Vector2.down, groundFilter, probeHits, GroundProbeDepth) > 0;
        }

        /// <summary>True if there is ground under a point a given distance away (hop landing spots).</summary>
        protected bool HasGroundAt(float worldX, float maxDrop)
        {
            Bounds b = BodyBounds;
            Vector2 origin = new Vector2(worldX, b.min.y + 0.1f);
            return Physics2D.Raycast(origin, Vector2.down, groundFilter, probeHits, maxDrop + 0.1f) > 0;
        }

        /// <summary>True if a wall is within `distance` of the front edge.</summary>
        protected bool HasWallAhead(int direction, float distance)
        {
            Bounds b = BodyBounds;
            Vector2 origin = new Vector2(direction > 0 ? b.max.x - 0.02f : b.min.x + 0.02f, b.center.y);
            int count = Physics2D.Raycast(origin, direction > 0 ? Vector2.right : Vector2.left, groundFilter, probeHits, distance + 0.02f);
            for (int i = 0; i < count; i++)
                if (Mathf.Abs(probeHits[i].normal.x) > 0.7f) return true;
            return false;
        }

        protected bool IsGrounded => bodyCollider != null && bodyCollider.IsTouching(groundFilter) && rb.linearVelocity.y <= 0.05f;
    }
}
