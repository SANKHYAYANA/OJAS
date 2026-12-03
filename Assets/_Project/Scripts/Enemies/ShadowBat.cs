using UnityEngine;

namespace Ojas.Enemies
{
    /// <summary>
    /// Shadow Bat (GDD 6.2): flies a sine-wave patrol. When Ojas is within range (and not above it) it
    /// hovers and flashes its eyes (the warning), dives at the point where Ojas was, then flies back up.
    /// Patrol = sine flight; Attack = warn, dive, return. Kinematic, so it ignores gravity.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ShadowBat : EnemyBase
    {
        private enum Phase { Warn, Dive, Return }

        private const int MaxHits = 1;

        [SerializeField] private BatConfig config;

        private readonly RaycastHit2D[] hits = new RaycastHit2D[MaxHits];
        private Vector2 home;
        private float pathOffset;   // -halfWidth..+halfWidth along the patrol
        private int pathDirection = 1;
        private float flapTimer;
        private float cooldownUntil;
        private Phase phase;
        private Vector2 diveDirection;
        private float diveRemaining;

        protected override EnemyConfig BaseConfig => config;

        protected override void Awake()
        {
            base.Awake();
            if (!enabled) return;
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            home = rb.position;
        }

        protected override void OnStateEntered(EnemyState previous, EnemyState next)
        {
            if (next != EnemyState.Attack) return;
            phase = Phase.Warn;
            BeginWarning(config.attackWarnTime);
        }

        private Vector2 PathPoint()
        {
            float span = Mathf.Max(0.01f, config.patrolHalfWidth * 2f);
            float wave = Mathf.Sin((pathOffset + config.patrolHalfWidth) / span * config.waveFrequency * Mathf.PI * 2f);
            return home + new Vector2(pathOffset, wave * config.waveHeight);
        }

        private void Flap(float dt, float speed)
        {
            flapTimer += dt * speed;
            SetVisualSquash(new Vector2(1f, 0.8f + 0.2f * Mathf.Abs(Mathf.Sin(flapTimer))));
        }

        protected override void TickPatrol(float dt)
        {
            pathOffset += pathDirection * config.flySpeed * dt;
            if (pathOffset >= config.patrolHalfWidth) { pathOffset = config.patrolHalfWidth; pathDirection = -1; }
            else if (pathOffset <= -config.patrolHalfWidth) { pathOffset = -config.patrolHalfWidth; pathDirection = 1; }

            // Move toward the path point (smoothly rejoins the path after a dive or knockback).
            Vector2 next = Vector2.MoveTowards(rb.position, PathPoint(), config.flySpeed * 2f * dt);
            if (Mathf.Abs(next.x - rb.position.x) > 0.001f) SetFacing(next.x > rb.position.x ? 1 : -1);
            rb.MovePosition(next);
            Flap(dt, 14f);

            if (Time.time < cooldownUntil) return;
            float distance = DistanceToPlayer(out Vector2 player);
            if (distance <= config.detectRange && player.y <= rb.position.y + 0.5f) ChangeState(EnemyState.Attack);
        }

        protected override void TickChase(float dt) => ChangeState(EnemyState.Patrol); // bats don't chase; they dive

        protected override void TickAttack(float dt)
        {
            switch (phase)
            {
                case Phase.Warn:
                    // Hover in place with a small shiver while the eyes flash.
                    Flap(dt, 22f);
                    if (TryGetPlayer(out Vector2 p)) SetFacing(p.x >= rb.position.x ? 1 : -1);
                    if (stateTime < config.attackWarnTime) return;

                    if (!TryGetPlayer(out Vector2 target)) { ChangeState(EnemyState.Patrol); return; }
                    Vector2 toTarget = target - rb.position;
                    float length = toTarget.magnitude;
                    if (length < 0.01f) { ChangeState(EnemyState.Patrol); return; }
                    diveDirection = toTarget / length;
                    diveRemaining = length + config.diveOvershoot;
                    phase = Phase.Dive;
                    SetVisualSquash(new Vector2(0.8f, 1.15f));
                    break;

                case Phase.Dive:
                    float step = config.diveSpeed * dt;
                    // Stop at the ground instead of diving into it.
                    if (Physics2D.Raycast(rb.position, diveDirection, groundFilter, hits, step + 0.4f) > 0 || diveRemaining <= 0f)
                    {
                        phase = Phase.Return;
                        break;
                    }
                    rb.MovePosition(rb.position + diveDirection * step);
                    diveRemaining -= step;
                    break;

                case Phase.Return:
                    Vector2 back = PathPoint();
                    rb.MovePosition(Vector2.MoveTowards(rb.position, back, config.returnSpeed * dt));
                    Flap(dt, 16f);
                    if ((rb.position - back).sqrMagnitude < 0.04f)
                    {
                        cooldownUntil = Time.time + config.diveCooldown;
                        ChangeState(EnemyState.Patrol);
                    }
                    break;
            }
        }

        protected override void OnReset()
        {
            pathOffset = 0f;
            pathDirection = 1;
            cooldownUntil = 0f;
        }
    }
}
