using Ojas.Systems;
using UnityEngine;

namespace Ojas.Enemies
{
    /// <summary>
    /// Shadow Slime (GDD 6.2): patrols between platform edges. When Ojas is within range it crouches with
    /// flashing eyes (the warning), then hops toward him, but only onto ground it can land on.
    /// Patrol = walk; Chase = face Ojas and wait for the next hop; Attack = crouch + hop.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ShadowSlime : EnemyBase
    {
        [SerializeField] private SlimeConfig config;

        private bool launched;
        private float squashTimer;

        protected override EnemyConfig BaseConfig => config;

        protected override void Awake()
        {
            base.Awake();
            if (!enabled) return;
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.gravityScale = config.gravityScale;
            rb.freezeRotation = true;
        }

        protected override void OnStateEntered(EnemyState previous, EnemyState next)
        {
            if (next == EnemyState.Attack)
            {
                launched = false;
                if (TryGetPlayer(out Vector2 p)) SetFacing(p.x >= rb.position.x ? 1 : -1);
                BeginWarning(config.hopWindUp);
            }
            else if (next == EnemyState.Patrol)
            {
                SetVisualSquash(Vector2.one);
            }
        }

        protected override void TickPatrol(float dt)
        {
            if (!HasGroundAhead(Facing, 0.05f) || HasWallAhead(Facing, 0.1f)) SetFacing(-Facing);
            rb.linearVelocity = new Vector2(Facing * config.patrolSpeed, rb.linearVelocity.y);

            squashTimer += dt;
            float s = Mathf.Sin(squashTimer * 10f) * 0.06f;
            SetVisualSquash(new Vector2(1f + s, 1f - s));

            if (DistanceToPlayer(out _) <= config.detectRange) ChangeState(EnemyState.Chase);
        }

        protected override void TickChase(float dt)
        {
            Vector2 v = rb.linearVelocity;
            v.x = Mathf.MoveTowards(v.x, 0f, 10f * dt);
            rb.linearVelocity = v;

            float distance = DistanceToPlayer(out Vector2 player);
            if (distance > config.loseRange) { ChangeState(EnemyState.Patrol); return; }
            int toward = player.x >= rb.position.x ? 1 : -1;
            SetFacing(toward);

            squashTimer += dt;
            float s = Mathf.Sin(squashTimer * 6f) * 0.04f;
            SetVisualSquash(new Vector2(1f + s, 1f - s));

            if (stateTime < config.hopRest || !IsGrounded) return;
            if (CanHop(toward)) ChangeState(EnemyState.Attack);
        }

        // Only hop where there is ground to land on and no wall in the way: slimes never jump off ledges.
        private bool CanHop(int direction)
        {
            if (!HasGroundAhead(direction, 0.05f) || HasWallAhead(direction, config.hopDistance)) return false;
            return HasGroundAt(rb.position.x + direction * config.hopDistance, 0.5f);
        }

        protected override void TickAttack(float dt)
        {
            if (!launched)
            {
                // Crouch wind-up: squash deeper as the hop nears.
                float t = Mathf.Clamp01(stateTime / config.hopWindUp);
                SetVisualSquash(new Vector2(1f + 0.25f * t, 1f - 0.3f * t));
                Vector2 v = rb.linearVelocity;
                v.x = 0f;
                rb.linearVelocity = v;
                if (stateTime < config.hopWindUp) return;

                if (!CanHop(Facing)) { ChangeState(EnemyState.Chase); return; }
                float gravity = Mathf.Abs(Physics2D.gravity.y) * config.gravityScale;
                float up = Mathf.Sqrt(2f * gravity * config.hopHeight);
                float airTime = 2f * up / gravity;
                rb.linearVelocity = new Vector2(Facing * config.hopDistance / airTime, up);
                launched = true;
                SetVisualSquash(new Vector2(0.85f, 1.2f));
                AudioManager.PlayAt(GameSound.SlimeHop, rb.position);
                return;
            }

            if (stateTime > config.hopWindUp + 0.1f && IsGrounded)
            {
                SetVisualSquash(new Vector2(1.2f, 0.8f));
                ChangeState(EnemyState.Chase);
            }
        }

        protected override void OnReset()
        {
            launched = false;
            squashTimer = 0f;
        }
    }
}
