using Ojas.Core;
using Ojas.Player;
using Ojas.Systems;
using Ojas.World;
using UnityEngine;
using UnityEngine.UI;

namespace Ojas.UI.HUD
{
    /// <summary>
    /// Combo counter: orbs, enemy defeats, shards and freed spirits that follow each other within a short window
    /// build a combo. From 2 on, a gold "×N" pops in (overshoot), punches bigger on each step, glows warmer as it
    /// climbs, and chimes on every 5th step. When the window runs out it fades away.
    /// Strings are built once at load; Update runs only while the counter is on screen.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ComboCounter : MonoBehaviour
    {
        private const int MaxShown = 99;

        [SerializeField] private Text label;
        [SerializeField] private RectTransform popRoot;
        [SerializeField, Min(0.2f)] private float window = 1.5f;
        [SerializeField, Min(0.05f)] private float popTime = 0.26f;
        [SerializeField, Min(0.05f)] private float fadeTime = 0.35f;
        [SerializeField] private Color lowColor = new Color(1f, 0.86f, 0.5f, 1f);
        [SerializeField] private Color highColor = new Color(1f, 0.58f, 0.16f, 1f);

        private static string[] texts;

        private int count;
        private float lastStepTime = float.NegativeInfinity;
        private float popStart = float.NegativeInfinity;
        private float popFrom = 1.6f;
        private bool showing;
        private bool active;

        private void Awake()
        {
            if (label == null || popRoot == null)
            {
                Debug.LogError($"[ComboCounter] '{name}': Label or Pop Root is not assigned. Disabling.", this);
                enabled = false;
                return;
            }
            if (texts == null)
            {
                texts = new string[MaxShown + 1];
                for (int i = 0; i <= MaxShown; i++) texts[i] = "×" + i;
            }
            SetAlpha(0f);
            // Events are wired here (not OnEnable) because Update switches itself off while idle.
            GameEvents.OrbCollected += OnStep;
            GameEvents.EnemyKilled += OnEnemyKilled;
            GameEvents.ShardCollected += OnShard;
            GameEvents.SpiritFreed += OnStep;
            GameEvents.PlayerDied += OnBreak;
            GameEvents.LevelCompleted += OnBreak;
        }

        private void Start()
        {
            LevelAbilities level = FindFirstObjectByType<LevelAbilities>();
            active = level != null && level.FeelSystems;
            enabled = false;
        }

        private void OnDestroy()
        {
            GameEvents.OrbCollected -= OnStep;
            GameEvents.EnemyKilled -= OnEnemyKilled;
            GameEvents.ShardCollected -= OnShard;
            GameEvents.SpiritFreed -= OnStep;
            GameEvents.PlayerDied -= OnBreak;
            GameEvents.LevelCompleted -= OnBreak;
        }

        private void OnEnemyKilled(Vector2 _) => OnStep();
        private void OnShard(int _) => OnStep();

        private void OnStep()
        {
            if (!active || label == null) return;
            float now = Time.time;
            count = now - lastStepTime <= window ? count + 1 : 1;
            lastStepTime = now;
            if (count < 2) return;

            label.text = texts[Mathf.Min(count, MaxShown)];
            float heat = Mathf.Clamp01((count - 2) / 13f);
            Color c = Color.Lerp(lowColor, highColor, heat);
            label.color = c;
            popFrom = 1.45f + 0.25f * heat;
            popStart = now;
            showing = true;
            enabled = true;

            if (count % 5 == 0)
            {
                AudioManager.Play(GameSound.ComboStep, 1f, AudioManager.PentatonicStep(Mathf.Min(count / 5 - 1, 7)));
                Haptics.Pulse(12, 70);
            }
        }

        private void OnBreak()
        {
            count = 0;
            lastStepTime = float.NegativeInfinity;
        }

        private void Update()
        {
            float now = Time.time;
            float t = (now - popStart) / popTime;
            float scale = t >= 1f ? 1f : Mathf.LerpUnclamped(popFrom, 1f, EaseOutBack(Mathf.Clamp01(t)));
            popRoot.localScale = new Vector3(scale, scale, 1f);

            float sinceLast = now - lastStepTime;
            float alpha = 1f;
            if (sinceLast > window) alpha = 1f - Mathf.Clamp01((sinceLast - window) / fadeTime);
            SetAlpha(alpha);

            if (alpha <= 0f)
            {
                showing = false;
                count = 0;
                enabled = false; // idle: no Update until the next combo
            }
        }

        private void SetAlpha(float a)
        {
            Color c = label.color;
            c.a = a;
            label.color = c;
        }

        private static float EaseOutBack(float t)
        {
            const float c1 = 2.2f; // a little more overshoot than usual: it's a reward
            const float c3 = c1 + 1f;
            float u = t - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }

        /// <summary>True while the counter is visible.</summary>
        public bool Showing => showing;
    }
}
