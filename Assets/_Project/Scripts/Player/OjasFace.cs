using Ojas.Core;
using Ojas.World;
using UnityEngine;

namespace Ojas.Player
{
    /// <summary>
    /// The knight-cube's face (GDD 3): five eye expressions on one overlay sprite, random blinks, eyes that look where
    /// Ojas is going, and a gently pulsing sun emblem. Reacts to events only; the per-frame work is a few float updates.
    /// Expressions: Idle (default), Happy (collect / Diya / spirit / level done), Angry (Light Strike),
    /// Sad (hurt, low light, death), Alert (long falls).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class OjasFace : MonoBehaviour
    {
        public enum Expression { Idle, Happy, Angry, Sad, Alert }

        [SerializeField] private OjasController controller;
        [SerializeField] private OjasDamage damage;
        [SerializeField] private OjasEnergy energy;
        [SerializeField] private LightStrike strike;
        [Tooltip("Optional: determined eyes while dashing, emblem flash when the dash is ready.")]
        [SerializeField] private OjasAbilities abilities;

        [Header("Renderers")]
        [Tooltip("The eye overlay; its sprite is swapped per expression.")]
        [SerializeField] private SpriteRenderer eyes;
        [Tooltip("Additive glow over the sun emblem (optional).")]
        [SerializeField] private SpriteRenderer emblemGlow;

        [Header("Eye sprites (same canvas and pivot as the body)")]
        [SerializeField] private Sprite idleEyes;
        [SerializeField] private Sprite happyEyes;
        [SerializeField] private Sprite angryEyes;
        [SerializeField] private Sprite sadEyes;
        [SerializeField] private Sprite alertEyes;

        [Header("Timing")]
        [SerializeField, Min(0.05f)] private float happyTime = 0.9f;
        [SerializeField, Min(0.05f)] private float angryTime = 0.45f;
        [SerializeField, Min(0.05f)] private float hurtTime = 0.9f;
        [Tooltip("Random gap between blinks, in seconds.")]
        [SerializeField] private Vector2 blinkInterval = new Vector2(2f, 5f);
        [SerializeField, Min(0.02f)] private float blinkDuration = 0.13f;
        [SerializeField, Min(0.02f)] private float popDuration = 0.14f;

        [Header("Look and mood")]
        [Tooltip("How far the eyes shift forward at full speed and up/down with vertical speed (units).")]
        [SerializeField] private Vector2 lookOffset = new Vector2(0.035f, 0.025f);
        [Tooltip("Energy fraction below which the resting face is Sad (low light).")]
        [SerializeField, Range(0f, 1f)] private float lowEnergyFraction = 0.25f;
        [Tooltip("Falling faster than this (units/s) shows the Alert face.")]
        [SerializeField, Min(0f)] private float alertFallSpeed = 11f;

        [Header("Sun emblem glow")]
        [SerializeField] private Color emblemColor = new Color(1f, 0.76f, 0.29f, 1f);
        [SerializeField, Range(0f, 1f)] private float emblemAlpha = 0.35f;
        [SerializeField, Range(0f, 1f)] private float emblemPulse = 0.15f;
        [SerializeField, Min(0f)] private float emblemPulseSpeed = 2.2f;

        private Transform eyesTransform;
        private Expression shown = Expression.Idle;
        private Expression timed = Expression.Idle;
        private float timedUntil;
        private bool lowEnergy;
        private bool locked; // dead or level complete

        private float nextBlink;
        private float blinkStart = -1f;
        private float popStart = -1f;
        private float emblemBoostUntil;
        private Vector2 look;

        private void Awake()
        {
            bool valid = true;
            if (controller == null) { Debug.LogError($"[OjasFace] '{name}': OjasController is not assigned. Disabling.", this); valid = false; }
            if (eyes == null) { Debug.LogError($"[OjasFace] '{name}': Eyes renderer is not assigned. Disabling.", this); valid = false; }
            if (idleEyes == null || happyEyes == null || angryEyes == null || sadEyes == null || alertEyes == null)
            { Debug.LogError($"[OjasFace] '{name}': an eye sprite is missing. Disabling.", this); valid = false; }
            if (damage == null) Debug.LogError($"[OjasFace] '{name}': OjasDamage is not assigned; no hurt face.", this);
            if (energy == null) Debug.LogError($"[OjasFace] '{name}': OjasEnergy is not assigned; no low-light face.", this);
            if (strike == null) Debug.LogError($"[OjasFace] '{name}': LightStrike is not assigned; no angry face.", this);
            if (!valid) { enabled = false; return; }
            eyesTransform = eyes.transform;
            ScheduleBlink(Time.time);
        }

        private void OnEnable()
        {
            if (eyes == null) return;
            if (damage != null) damage.Hit += OnHit;
            if (energy != null) energy.EnergyChanged += OnEnergyChanged;
            if (strike != null) strike.Struck += OnStruck;
            if (controller != null) controller.Jumped += OnJumped;
            if (abilities != null) { abilities.DashStarted += OnDashStarted; abilities.DashReady += OnDashReady; }
            GameEvents.OrbCollected += OnHappy;
            GameEvents.SpiritFreed += OnHappy;
            GameEvents.ShardCollected += OnShard;
            GameEvents.DiyaLit += OnDiyaLit;
            GameEvents.LevelCompleted += OnLevelCompleted;
            GameEvents.PlayerDied += OnDied;
            GameEvents.PlayerRespawned += OnRespawned;
            Show(Expression.Idle, false);
        }

        private void OnDisable()
        {
            if (damage != null) damage.Hit -= OnHit;
            if (energy != null) energy.EnergyChanged -= OnEnergyChanged;
            if (strike != null) strike.Struck -= OnStruck;
            if (controller != null) controller.Jumped -= OnJumped;
            if (abilities != null) { abilities.DashStarted -= OnDashStarted; abilities.DashReady -= OnDashReady; }
            GameEvents.OrbCollected -= OnHappy;
            GameEvents.SpiritFreed -= OnHappy;
            GameEvents.ShardCollected -= OnShard;
            GameEvents.DiyaLit -= OnDiyaLit;
            GameEvents.LevelCompleted -= OnLevelCompleted;
            GameEvents.PlayerDied -= OnDied;
            GameEvents.PlayerRespawned -= OnRespawned;
        }

        // ---------- events ----------
        private void OnHappy() { Hold(Expression.Happy, happyTime); emblemBoostUntil = Time.time + 0.4f; }
        private void OnShard(int _) => OnHappy();
        private void OnDiyaLit(Diya _) => OnHappy();
        private void OnStruck(int _) { Hold(Expression.Angry, angryTime); emblemBoostUntil = Time.time + 0.2f; }
        private void OnHit() => Hold(Expression.Sad, hurtTime);
        private void OnDashStarted(int _) { Hold(Expression.Angry, 0.3f); emblemBoostUntil = Time.time + 0.25f; }
        private void OnDashReady() => emblemBoostUntil = Time.time + 0.45f; // the sun emblem flares: the power-up is back

        /// <summary>Flow state 0..1 (sustained top speed): the sun emblem burns brighter.</summary>
        public void SetFlow(float flow01) => flow = Mathf.Clamp01(flow01);

        private float flow;
        private void OnJumped() => popStart = Time.time; // eyes widen briefly
        private void OnEnergyChanged(float current, float max) => lowEnergy = max > 0f && current / max < lowEnergyFraction;
        private void OnLevelCompleted() { locked = false; Hold(Expression.Happy, 9999f); locked = true; }
        private void OnDied() { locked = false; Hold(Expression.Sad, 9999f); locked = true; }

        private void OnRespawned(Vector2 _)
        {
            locked = false;
            timedUntil = 0f;
            look = Vector2.zero;
            Show(Expression.Idle, true);
        }

        private void Hold(Expression e, float seconds)
        {
            if (locked) return;
            timed = e;
            timedUntil = Time.time + seconds;
        }

        // ---------- per frame ----------
        private void LateUpdate()
        {
            float now = Time.time;
            float dt = Time.deltaTime;
            Vector2 v = controller.Velocity;

            if (!locked && !controller.IsGrounded && v.y < -alertFallSpeed) Hold(Expression.Alert, 0.15f);

            Expression want = now < timedUntil ? timed : (lowEnergy ? Expression.Sad : Expression.Idle);
            if (want != shown) Show(want, true);

            // Blink (not on Happy: those eyes are already closed arcs).
            if (blinkStart < 0f && now >= nextBlink && shown != Expression.Happy) blinkStart = now;
            float eyeY = 1f;
            float eyeX = 1f;
            if (blinkStart >= 0f)
            {
                float t = (now - blinkStart) / blinkDuration;
                if (t >= 1f) { blinkStart = -1f; ScheduleBlink(now); }
                else eyeY = 1f - 0.88f * Mathf.Sin(t * Mathf.PI); // close and reopen
            }

            // Expression change / jump "pop": overshoot back to 1.
            if (popStart >= 0f)
            {
                float t = (now - popStart) / popDuration;
                if (t >= 1f) popStart = -1f;
                else
                {
                    float s = Mathf.LerpUnclamped(0.75f, 1f, EaseOutBack(t));
                    eyeX *= 2f - s; // wider when Y is squashed: keeps the pop lively
                    eyeY *= s;
                }
            }
            eyesTransform.localScale = new Vector3(eyeX, eyeY, 1f);

            // Look where we're going (local X is already mirrored by the facing root).
            float maxSpeed = controller.Config != null ? controller.Config.maxSlideSpeed : 7f;
            Vector2 lookTarget = new Vector2(
                Mathf.Clamp01(Mathf.Abs(v.x) / maxSpeed) * lookOffset.x,
                Mathf.Clamp(v.y * 0.08f, -1f, 1f) * lookOffset.y);
            look = Vector2.Lerp(look, lookTarget, 1f - Mathf.Exp(-14f * dt));
            eyesTransform.localPosition = new Vector3(look.x, look.y, 0f);

            // Sun emblem: gentle breathing pulse; brighter on happy/strike, dimmer on low light.
            if (emblemGlow != null)
            {
                float a = emblemAlpha + emblemPulse * Mathf.Sin(now * emblemPulseSpeed);
                if (now < emblemBoostUntil) a += 0.4f;
                a += 0.35f * flow + 0.1f * flow * Mathf.Sin(now * 9f);
                if (lowEnergy) a *= 0.45f;
                Color c = emblemColor;
                c.a = Mathf.Clamp01(a);
                emblemGlow.color = c;
            }
        }

        private void Show(Expression e, bool pop)
        {
            shown = e;
            eyes.sprite = SpriteFor(e);
            if (pop) popStart = Time.time;
            blinkStart = -1f;
        }

        private Sprite SpriteFor(Expression e)
        {
            switch (e)
            {
                case Expression.Happy: return happyEyes;
                case Expression.Angry: return angryEyes;
                case Expression.Sad: return sadEyes;
                case Expression.Alert: return alertEyes;
                default: return idleEyes;
            }
        }

        private void ScheduleBlink(float now) => nextBlink = now + Random.Range(blinkInterval.x, blinkInterval.y);

        private static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float u = t - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }
    }
}
