using System;
using Ojas.Core;
using Ojas.Systems;
using Ojas.World;
using UnityEngine;

namespace Ojas.Player
{
    /// <summary>
    /// Ojas's unlockable abilities (GDD 12.3): for now the Divine Dash (GDD 5.5), a power-up with one charge.
    /// After a dash it recharges for 30 s (ground or air); each light orb collected meanwhile takes 1 s off.
    /// The scene's <see cref="LevelAbilities"/> decides whether the dash is unlocked
    /// (Prototype: on; Levels 1-2: built in but off until a level turns it on).
    /// Event-driven; Update only runs while recharging.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class OjasAbilities : MonoBehaviour
    {
        [SerializeField] private OjasConfig config;
        [SerializeField] private OjasController controller;
        [SerializeField] private InputReader input;

        /// <summary>Raised when a dash starts. Argument: direction (+1/-1).</summary>
        public event Action<int> DashStarted;
        /// <summary>Raised when the dash is charged again (recharge finished, or refilled).</summary>
        public event Action DashReady;
        /// <summary>Raised when the dash unlock changes (the touch Dash button shows or hides).</summary>
        public event Action<bool> DashUnlockChanged;

        /// <summary>The single Ojas's abilities (UI and effects find it here).</summary>
        public static OjasAbilities Instance { get; private set; }

        public bool DashUnlocked => dashUnlocked;

        /// <summary>Orb magnet, flow state, combo counter and bounce rhythm are on in this scene.</summary>
        public bool FeelSystemsOn => feelSystems;

        /// <summary>True when pressing Dash would dash right now.</summary>
        public bool DashAvailable => dashUnlocked && charged && !controller.IsDashing;

        /// <summary>True while the dash power-up is charged.</summary>
        public bool DashCharged => dashUnlocked && charged;

        /// <summary>Seconds until the dash is charged (0 when charged).</summary>
        public float DashSecondsLeft => charged ? 0f : Mathf.Max(0f, readyAt - Time.time);

        /// <summary>0 = just used, 1 = charged (for the recharge ring).</summary>
        public float DashCharge01
        {
            get
            {
                if (!dashUnlocked) return 0f;
                if (charged) return 1f;
                return Mathf.Clamp01(1f - (readyAt - Time.time) / Mathf.Max(0.01f, config.dashRechargeTime));
            }
        }

        private bool dashUnlocked;
        private bool feelSystems;
        private bool charged = true;
        private float readyAt;

        private void Awake()
        {
            bool valid = true;
            if (config == null) { Debug.LogError($"[OjasAbilities] '{name}': OjasConfig is not assigned. Disabling.", this); valid = false; }
            if (controller == null) { Debug.LogError($"[OjasAbilities] '{name}': OjasController is not assigned. Disabling.", this); valid = false; }
            if (input == null) { Debug.LogError($"[OjasAbilities] '{name}': InputReader is not assigned. Disabling.", this); valid = false; }
            if (!valid) { enabled = false; return; }
            Instance = this;

            // The scene says what is unlocked. No LevelAbilities = locked (Levels 1-2 until a level unlocks it).
            LevelAbilities level = FindFirstObjectByType<LevelAbilities>();
            dashUnlocked = level != null && level.DashUnlocked;
            feelSystems = level != null && level.FeelSystems;
            controller.RhythmEnabled = feelSystems;

            // Events wired here (not OnEnable) because Update switches itself on and off.
            input.DashPressed += OnDashPressed;
            GameEvents.OrbCollected += OnOrbCollected;
            enabled = false; // starts charged: nothing to tick
        }

        private void OnDestroy()
        {
            if (input != null) input.DashPressed -= OnDashPressed;
            GameEvents.OrbCollected -= OnOrbCollected;
            if (Instance == this) Instance = null;
        }

        /// <summary>Unlocks or locks the dash at runtime (a level's story moment, or the dev menu). Unlocking gives a full charge.</summary>
        public void SetDashUnlocked(bool value)
        {
            if (value == dashUnlocked) return;
            dashUnlocked = value;
            charged = true;
            enabled = false;
            DashUnlockChanged?.Invoke(value);
            if (value) DashReady?.Invoke();
        }

        /// <summary>Instantly charges the dash (dev tools, or a future pickup).</summary>
        public void RefillDash()
        {
            if (charged) return;
            charged = true;
            enabled = false;
            DashReady?.Invoke();
        }

        private void OnDashPressed()
        {
            if (!gameObject.activeInHierarchy || !DashAvailable || !controller.InputEnabled) return;
            OjasDamage damage = OjasDamage.Instance;
            if (damage != null && damage.IsDead) return;

            charged = false;
            readyAt = Time.time + config.dashRechargeTime;
            enabled = true; // tick the recharge

            int dir = controller.FacingDirection;
            controller.StartDash(dir);
            if (config.dashWindupFreeze > 0f) HitStop.Trigger(config.dashWindupFreeze); // anticipation freeze-frame
            DashStarted?.Invoke(dir);
        }


        private void OnOrbCollected()
        {
            if (charged || !dashUnlocked) return;
            readyAt -= config.dashOrbRechargeBonus; // collecting light brings the next dash sooner
        }

        private void Update()
        {
            if (charged) { enabled = false; return; }
            if (Time.time < readyAt) return;
            charged = true;
            enabled = false;
            DashReady?.Invoke();
        }
    }
}
