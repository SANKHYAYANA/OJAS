using Ojas.Core;
using Ojas.Player;
using Ojas.Systems;
using UnityEngine;

namespace Ojas.World.Traps
{
    /// <summary>
    /// Patrol Blade (GDD 6.1): a spinning saw blade that rolls along the ground between two points like a guard,
    /// easing to a stop and turning at each end. When Ojas is within range on its floor, its eye-slot glows red
    /// (the warning), then it speeds up toward him until he leaves the floor or it reaches its patrol limit.
    /// Instant death on touch. Light Strike can't break it: it sparks and Ojas bounces back.
    /// Movement is code-driven (no physics body); the art rolls to match the distance travelled.
    /// </summary>
    [RequireComponent(typeof(CircleCollider2D))]
    [DisallowMultipleComponent]
    public sealed class PatrolBlade : MonoBehaviour, IDamageable
    {
        private enum State { Patrol, Warn, Chase, Turn }

        [SerializeField] private PatrolBladeConfig config;
        [Tooltip("The rolling art (child). Only the visual rotates.")]
        [SerializeField] private Transform blade;
        [SerializeField] private SpriteRenderer bladeRenderer;
        [Tooltip("Red glow in the hub's eye-slot: dim while patrolling, pulsing while warning, bright while chasing.")]
        [SerializeField] private SpriteRenderer eyeSlot;
        [Tooltip("Ground sparks at the contact point while rolling (looping).")]
        [SerializeField] private ParticleSystem groundSparks;
        [Tooltip("Red trail left behind while chasing (looping, world space).")]
        [SerializeField] private ParticleSystem chaseTrail;
        [Tooltip("Burst when Light Strike glances off.")]
        [SerializeField] private PooledVfx strikeSparks;

        [Header("Placement (set by the level builder)")]
        [Tooltip("Left and right limits of the blade's centre, in world x.")]
        [SerializeField] private float leftX;
        [SerializeField] private float rightX = 4f;
        [Tooltip("Walkable surface the blade rolls on, in world y.")]
        [SerializeField] private float floorY;
        [Tooltip("0..1: where along its range it starts (0.5 = out of step with a blade that starts at 0).")]
        [SerializeField, Range(0f, 1f)] private float startAt;
        [Tooltip("Slow variant for a first meeting: every speed is scaled by the config's Slow Scale.")]
        [SerializeField] private bool slow;

        private CircleCollider2D hitCollider;
        private Camera cam;
        private State state;
        private float x;
        private int dir = 1;            // travel direction
        private int wantDir = 1;        // direction it is turning toward (reverses only after easing to a stop)
        private float speed;            // current speed (>= 0)
        private float timer;
        private float cooldownUntil;
        private float bounce;           // squash at a turn, 1..0
        private float eyeBase;
        private Color eyeColor;
        private bool valid;

        public bool IsAlive => true;

        private float Scale => slow ? config.slowScale : 1f;

        private void Awake()
        {
            hitCollider = GetComponent<CircleCollider2D>();
            valid = config != null && blade != null;
            if (config == null) Debug.LogError($"[PatrolBlade] '{name}': PatrolBladeConfig is not assigned. Disabling.", this);
            if (blade == null) Debug.LogError($"[PatrolBlade] '{name}': Blade transform is not assigned. Disabling.", this);
            if (eyeSlot == null) Debug.LogError($"[PatrolBlade] '{name}': Eye Slot is not assigned; there is no warning glow.", this);
            if (groundSparks == null || chaseTrail == null) Debug.LogError($"[PatrolBlade] '{name}': Ground Sparks or Chase Trail is not assigned.", this);
            if (strikeSparks == null) Debug.LogError($"[PatrolBlade] '{name}': Strike Sparks VFX is not assigned.", this);
            if (!valid) { enabled = false; return; }
            if (rightX < leftX) { float t = leftX; leftX = rightX; rightX = t; }

            hitCollider.isTrigger = true;
            hitCollider.radius = config.hitRadius;
            cam = Camera.main;
            if (eyeSlot != null) { eyeColor = eyeSlot.color; eyeBase = eyeColor.a; }
            // Subscribed once for the object's life (every += or -= on an event allocates); ignored while disabled.
            GameEvents.PlayerRespawned += OnPlayerRespawned;
            ResetToStart();
        }

        private void OnDestroy() => GameEvents.PlayerRespawned -= OnPlayerRespawned;

        private void OnEnable()
        {
            if (valid) DamageableRegistry.Register(hitCollider, this);
        }

        private void OnDisable()
        {
            if (hitCollider != null) DamageableRegistry.Unregister(hitCollider);
        }

        private void ResetToStart()
        {
            x = Mathf.Lerp(leftX, rightX, startAt);
            dir = wantDir = startAt >= 0.5f ? -1 : 1;
            speed = config.patrolSpeed * Scale;
            state = State.Patrol;
            timer = 0f;
            cooldownUntil = 0f;
            bounce = 0f;
            transform.position = new Vector3(x, floorY + config.radius, transform.position.z);
            if (chaseTrail != null) chaseTrail.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (groundSparks != null && !groundSparks.isPlaying) groundSparks.Play(true);
            AimSparks();
            SetEye(eyeBase);
        }

        private void OnPlayerRespawned(Vector2 position)
        {
            if (!isActiveAndEnabled) return; // disabled: nothing to reset
            ResetToStart();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            float s = Scale;
            OjasDamage player = OjasDamage.Instance;
            bool onFloor = player != null && !player.IsDead && OnMyFloor(player.transform.position);
            float px = onFloor ? player.transform.position.x : 0f;

            switch (state)
            {
                case State.Patrol:
                    MoveToward(config.patrolSpeed * s, dt);
                    if (onFloor && Time.time >= cooldownUntil && Mathf.Abs(px - x) <= config.detectRange)
                    {
                        state = State.Warn;
                        timer = 0f;
                        wantDir = px >= x ? 1 : -1;
                        AudioManager.PlayAt(GameSound.EnemyWarn, transform.position);
                    }
                    break;

                case State.Warn:
                    // Eases to a stop facing Ojas and revs in place while the eye-slot pulses.
                    timer += dt;
                    MoveToward(0f, dt);
                    if (timer >= config.warnTime)
                    {
                        state = State.Chase;
                        if (chaseTrail != null) chaseTrail.Play(true);
                    }
                    break;

                case State.Chase:
                    if (!onFloor) { EndChase(); break; }
                    wantDir = px >= x ? 1 : -1; // Ojas jumped over it: it slows, stops and comes back
                    MoveToward(config.chaseSpeed * s, dt);
                    break;

                case State.Turn:
                    timer += dt;
                    if (timer >= config.turnPause) { state = State.Patrol; }
                    break;
            }

            Animate(dt);
            OfferSound(s);
        }

        // Eases the speed toward a target; reverses only after slowing to a stop, so turns are never instant.
        private void MoveToward(float targetSpeed, float dt)
        {
            float accel = config.chaseSpeed * Scale / config.speedChangeTime;
            if (wantDir != dir)
            {
                speed = Mathf.MoveTowards(speed, 0f, accel * dt);
                if (speed <= 0.001f) { dir = wantDir; bounce = 1f; AimSparks(); }
            }
            else speed = Mathf.MoveTowards(speed, targetSpeed, accel * dt);

            x += dir * speed * dt;
            if (x > rightX || x < leftX)
            {
                // Patrol limit: stop, pause, turn around. A chase ends here too.
                x = Mathf.Clamp(x, leftX, rightX);
                speed = 0f;
                dir = wantDir = x >= rightX ? -1 : 1;
                bounce = 1f;
                AimSparks();
                if (state == State.Chase) EndChase();
                state = State.Turn;
                timer = 0f;
            }
            transform.position = new Vector3(x, floorY + config.radius, transform.position.z);
        }

        private void EndChase()
        {
            state = State.Patrol;
            cooldownUntil = Time.time + config.chaseCooldown;
            if (chaseTrail != null) chaseTrail.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        private bool OnMyFloor(Vector3 p)
        {
            if (p.x < leftX - 1f || p.x > rightX + 1f) return false;
            float dy = p.y - floorY;
            return dy > -0.3f && dy < config.floorHeightBand;
        }

        private void Animate(float dt)
        {
            if (bladeRenderer != null && !bladeRenderer.isVisible) return; // off screen: no visual work

            // Roll to match the distance travelled; rev in place while warning.
            float spin = dir * speed / config.radius * Mathf.Rad2Deg;
            if (state == State.Warn) spin += wantDir * config.revSpin * Mathf.Clamp01(timer / config.warnTime);
            blade.Rotate(0f, 0f, -spin * dt);

            // Squash at each turn (eased back out), so the reversal reads as weight.
            if (bounce > 0f)
            {
                bounce = Mathf.Max(0f, bounce - dt / 0.22f);
                float e = bounce * bounce;
                blade.localScale = new Vector3(1f + 0.1f * e, 1f - 0.1f * e, 1f);
            }

            if (eyeSlot == null) return;
            float a;
            if (state == State.Warn) a = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(timer / config.warnTime * Mathf.PI * 3f));
            else if (state == State.Chase) a = 0.9f;
            else a = eyeBase;
            SetEye(a);
        }

        private void SetEye(float alpha)
        {
            if (eyeSlot == null) return;
            Color c = eyeColor;
            c.a = alpha;
            eyeSlot.color = c;
        }

        // Ground sparks fly up and back from the contact point, against the direction of travel.
        private void AimSparks()
        {
            if (groundSparks == null) return;
            groundSparks.transform.localRotation = Quaternion.Euler(0f, 0f, dir > 0 ? 35f : -35f);
        }

        private void OfferSound(float s)
        {
            if (cam == null) return;
            float dist = Mathf.Abs(cam.transform.position.x - x) + Mathf.Abs(cam.transform.position.y - transform.position.y) * 0.5f;
            float loud = 1f - dist / config.hearingDistance;
            if (loud <= 0f) return;
            float t = Mathf.Clamp01(speed / (config.chaseSpeed * s));
            if (state == State.Warn) t = Mathf.Clamp01(timer / config.warnTime);
            AudioManager.OfferBladeLoop(loud * (0.45f + 0.55f * t), Mathf.Lerp(config.whinePitch.x, config.whinePitch.y, t));
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;
            OjasDamage player = OjasDamage.Instance;
            if (player != null) player.Kill();
        }

        /// <summary>Light Strike glances off: sparks, a clang, and Ojas bounces back. Never breaks.</summary>
        public bool TakeHit(in HitInfo hit)
        {
            Vector2 at = (Vector2)transform.position + (hit.SourcePosition - (Vector2)transform.position).normalized * config.radius;
            if (PoolManager.Instance != null) PoolManager.Instance.PlayVfx(strikeSparks, at);
            AudioManager.PlayAt(GameSound.EnemyDeflect, at);
            CameraShake.Shake(0.06f);
            OjasDamage player = OjasDamage.Instance;
            if (player != null)
            {
                float away = hit.SourcePosition.x >= x ? 1f : -1f;
                player.Controller.Knockback(new Vector2(away * config.strikeRecoil.x, config.strikeRecoil.y), config.strikeRecoilLock);
            }
            return false;
        }

#if UNITY_EDITOR
        /// <summary>Level builder: patrol range (blade centre limits), floor height, start point and variant.</summary>
        public void EditorSetup(float left, float right, float floor, float start, bool slowVariant)
        {
            leftX = left; rightX = right; floorY = floor; startAt = start; slow = slowVariant;
            float r = config != null ? config.radius : 0.62f;
            transform.position = new Vector3(Mathf.Lerp(left, right, start), floor + r, 0f);
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.9f, 0.2f, 0.16f, 0.8f);
            Gizmos.DrawLine(new Vector3(leftX, floorY + 0.05f, 0f), new Vector3(rightX, floorY + 0.05f, 0f));
        }
#endif
    }
}
