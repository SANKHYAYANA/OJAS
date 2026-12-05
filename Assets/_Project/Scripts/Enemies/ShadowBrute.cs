using Ojas.Core;
using Ojas.Player;
using Ojas.Systems;
using UnityEngine;

namespace Ojas.Enemies
{
    /// <summary>
    /// Shadow Brute (GDD 6.2): a big walker. When Ojas is in front of it and at a similar height, it roars
    /// (the 1 s warning) and charges. Charging into a wall stuns it; it stops at ledges. It only takes damage
    /// from behind or while stunned; frontal hits clang off.
    /// Patrol = walk; Chase = notice Ojas behind it and turn slowly; Attack = roar, charge, recover.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ShadowBrute : EnemyBase
    {
        private enum Phase { Roar, Charge, Recover }

        private const float TurnDelay = 0.6f;
        private static readonly Color StunnedEyes = new Color(0.45f, 0.4f, 0.4f, 0.8f);

        [SerializeField] private BruteConfig config;
        [SerializeField] private PooledVfx impactVfx;
        [SerializeField] private PooledVfx deflectVfx;

        private Phase phase;
        private float chargeStartX;
        private float walkTimer;
        private bool wallStunned;

        protected override EnemyConfig BaseConfig => config;

        // The charge itself hits harder than a plain touch.
        protected override float ContactDamage => State == EnemyState.Attack && phase == Phase.Charge ? config.chargeDamage : config.contactDamage;

        protected override void Awake()
        {
            base.Awake();
            if (!enabled) return;
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.gravityScale = config.gravityScale;
            rb.freezeRotation = true;
            if (impactVfx == null || deflectVfx == null) Debug.LogError($"[ShadowBrute] '{name}': Impact or deflect VFX is not assigned.", this);
        }

        protected override void OnStateEntered(EnemyState previous, EnemyState next)
        {
            if (previous == EnemyState.Stunned || previous == EnemyState.Attack)
            {
                if (visual != null) visual.localRotation = Quaternion.identity;
                SetVisualSquash(Vector2.one);
            }
            if (next != EnemyState.Stunned) wallStunned = false;
            if (next == EnemyState.Attack)
            {
                phase = Phase.Roar;
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                BeginWarning(config.roarTime);
                AudioManager.PlayAt(GameSound.BruteRoar, rb.position);
            }
        }

        private bool PlayerAtChargeHeight(out Vector2 player, out float distance)
        {
            distance = DistanceToPlayer(out player);
            return distance <= config.detectRange && Mathf.Abs(player.y - rb.position.y) <= config.chargeHeightTolerance;
        }

        protected override void TickPatrol(float dt)
        {
            if (!HasGroundAhead(Facing, 0.05f) || HasWallAhead(Facing, 0.1f)) SetFacing(-Facing);
            rb.linearVelocity = new Vector2(Facing * config.patrolSpeed, rb.linearVelocity.y);
            walkTimer += dt;
            float s = Mathf.Abs(Mathf.Sin(walkTimer * 5f)) * 0.05f; // heavy footstep bob
            SetVisualSquash(new Vector2(1f + s, 1f - s));

            if (!PlayerAtChargeHeight(out Vector2 player, out _)) return;
            bool inFront = (player.x - rb.position.x) * Facing > 0f;
            ChangeState(inFront ? EnemyState.Attack : EnemyState.Chase);
        }

        // Ojas is behind: stop and turn around after a moment (the window to hit it from behind).
        protected override void TickChase(float dt)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            if (!PlayerAtChargeHeight(out Vector2 player, out float distance))
            {
                if (distance > config.loseRange) ChangeState(EnemyState.Patrol);
                return;
            }
            if (stateTime < TurnDelay) return;
            SetFacing(player.x >= rb.position.x ? 1 : -1);
            ChangeState(EnemyState.Attack);
        }

        protected override void TickAttack(float dt)
        {
            switch (phase)
            {
                case Phase.Roar:
                    // Rears back and shakes: the 1 s warning.
                    float t = Mathf.Clamp01(stateTime / config.roarTime);
                    if (visual != null) visual.localRotation = Quaternion.Euler(0f, 0f, Facing * (6f * t + Mathf.Sin(stateTime * 50f) * 2f));
                    SetVisualSquash(new Vector2(1f - 0.08f * t, 1f + 0.1f * t));
                    if (stateTime < config.roarTime) return;

                    if (visual != null) visual.localRotation = Quaternion.Euler(0f, 0f, -Facing * 6f); // lean into the charge
                    SetVisualSquash(new Vector2(1.08f, 0.94f));
                    chargeStartX = rb.position.x;
                    phase = Phase.Charge;
                    break;

                case Phase.Charge:
                    if (HasWallAhead(Facing, 0.15f))
                    {
                        WallCrash();
                        return;
                    }
                    if (!HasGroundAhead(Facing, 0.1f) || Mathf.Abs(rb.position.x - chargeStartX) >= config.maxChargeDistance)
                    {
                        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                        phase = Phase.Recover;
                        stateTime = 0f;
                        return;
                    }
                    rb.linearVelocity = new Vector2(Facing * config.chargeSpeed, rb.linearVelocity.y);
                    break;

                case Phase.Recover:
                    rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                    if (stateTime >= config.chargeRecoverTime) ChangeState(EnemyState.Patrol);
                    break;
            }
        }

        private void WallCrash()
        {
            rb.linearVelocity = new Vector2(-Facing * 1.5f, rb.linearVelocity.y);
            Bounds b = BodyBounds;
            Vector3 front = new Vector3(Facing > 0 ? b.max.x : b.min.x, b.center.y, 0f);
            if (PoolManager.Instance != null) PoolManager.Instance.PlayVfx(impactVfx, front);
            AudioManager.PlayAt(GameSound.BruteImpact, front);
            CameraShake.Shake(0.25f);
            Stun(config.wallStunTime);
            wallStunned = true;
        }

        protected override void TickStunned(float dt)
        {
            base.TickStunned(dt);
            if (State != EnemyState.Stunned || visual == null) return;
            // Dazed wobble so the stun reads clearly.
            float wobble = wallStunned ? 8f : 3f;
            visual.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(stateTime * 9f) * wobble);
        }

        protected override bool CanBeHurtBy(in HitInfo hit)
        {
            if (State == EnemyState.Stunned) return true;
            return (hit.SourcePosition.x - rb.position.x) * Facing < 0f; // from behind
        }

        protected override void OnHitBlocked(in HitInfo hit)
        {
            Bounds b = BodyBounds;
            Vector3 at = new Vector3(hit.SourcePosition.x > b.center.x ? b.max.x : b.min.x, b.center.y, 0f);
            if (PoolManager.Instance != null) PoolManager.Instance.PlayVfx(deflectVfx, at);
            AudioManager.PlayAt(GameSound.EnemyDeflect, at);
            if (hit.Kind != HitKind.LightStrike) return;
            OjasDamage player = OjasDamage.Instance;
            if (player == null) return;
            float away = hit.SourcePosition.x >= rb.position.x ? 1f : -1f;
            player.Controller.Knockback(new Vector2(away * 6f, 3f), 0.15f); // the clang pushes Ojas back a little
        }

        protected override bool ContactHurts => State != EnemyState.Stunned;

        protected override Color EyeTint(Color baseColor) => State == EnemyState.Stunned ? StunnedEyes : baseColor;

        protected override void OnReset()
        {
            wallStunned = false;
            walkTimer = 0f;
        }
    }
}
