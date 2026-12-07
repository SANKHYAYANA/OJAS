using Ojas.Core;
using Ojas.Player;
using Ojas.Systems;
using UnityEngine;

namespace Ojas.UI.Controls
{
    /// <summary>
    /// On-screen controls (GDD 4 controls table): Left and Right at the bottom-left; Jump, Strike and Dash at the bottom-right.
    /// Tracks which finger holds which button (multi-touch; slide across Left/Right without lifting) and feeds
    /// <see cref="InputReader"/>, so keyboard and touch work together. No per-frame work except the fade-out.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class TouchControls : MonoBehaviour
    {
        private const int MaxPointers = 8;
        private const int LeftIndex = 0, RightIndex = 1, JumpIndex = 2, DashIndex = 3, StrikeIndex = 4, ButtonCount = 5;

        [Tooltip("Player input. Found in the scene on Awake if left empty (the player is a prefab instance).")]
        [SerializeField] private InputReader input;
        [SerializeField] private TouchButton left;
        [SerializeField] private TouchButton right;
        [SerializeField] private TouchButton jump;
        [Tooltip("Shown only while the Divine Dash is unlocked (OjasAbilities).")]
        [SerializeField] private TouchButton dash;
        [Tooltip("Light Strike (GDD 5.12): always shown.")]
        [SerializeField] private TouchButton strike;
        [Tooltip("Show the buttons in the Editor and on desktop too (they always show on phones).")]
        [SerializeField] private bool showOnDesktop = true;
        [SerializeField, Min(0.01f)] private float fadeOutTime = 0.35f;

        private CanvasGroup group;
        private readonly TouchButton[] buttons = new TouchButton[ButtonCount];
        private readonly bool[] held = new bool[ButtonCount];
        private readonly int[] slotPointer = new int[MaxPointers];
        private readonly int[] slotButton = new int[MaxPointers]; // -1 = finger down but on no button
        private int slotCount;
        private int lastMove; // most recent direction pressed, wins when both are held
        private float fadeStart = -1f;

        private void Awake()
        {
            group = GetComponent<CanvasGroup>();
            buttons[LeftIndex] = left;
            buttons[RightIndex] = right;
            buttons[JumpIndex] = jump;
            buttons[DashIndex] = dash;
            buttons[StrikeIndex] = strike;
            if (strike == null) Debug.LogError($"[TouchControls] '{name}': Strike button is not assigned.", this);
            if (dash == null) Debug.LogError($"[TouchControls] '{name}': Dash button is not assigned.", this);
            if (left == null || right == null || jump == null) Debug.LogError($"[TouchControls] '{name}': a button is not assigned.", this);
            if (input == null) input = FindFirstObjectByType<InputReader>();
            if (input == null) Debug.LogError($"[TouchControls] '{name}': no InputReader in the scene; the buttons do nothing.", this);

            bool show = Application.isMobilePlatform || showOnDesktop;
            gameObject.SetActive(show);
            enabled = false; // Update only runs while fading out, so events are wired in Awake/OnDestroy
            GameEvents.LevelCompleted += OnLevelCompleted;
            GamePause.Changed += OnPauseChanged; // let go of held buttons when the game pauses
        }

        private OjasAbilities abilities;

        private void Start()
        {
            // The player (and its abilities) is set up in Awake, so it is found here.
            abilities = OjasAbilities.Instance;
            if (abilities != null) abilities.DashUnlockChanged += OnDashUnlockChanged;
            OnDashUnlockChanged(abilities != null && abilities.DashUnlocked);
        }

        private void OnDashUnlockChanged(bool unlocked)
        {
            if (dash != null) dash.gameObject.SetActive(unlocked);
        }

        private void OnDestroy()
        {
            GameEvents.LevelCompleted -= OnLevelCompleted;
            GamePause.Changed -= OnPauseChanged;
            if (abilities != null) abilities.DashUnlockChanged -= OnDashUnlockChanged;
        }

        private void OnPauseChanged(bool paused) { if (paused) ReleaseAll(); }

        private void OnApplicationFocus(bool focus) { if (!focus) ReleaseAll(); }
        private void OnApplicationPause(bool paused) { if (paused) ReleaseAll(); }

        // ---------- called by TouchButton ----------
        public void PointerDown(TouchButton button, int pointerId)
        {
            int b = IndexOf(button);
            if (b < 0) return;
            int s = FindSlot(pointerId);
            if (s < 0)
            {
                if (slotCount >= MaxPointers) return;
                s = slotCount++;
                slotPointer[s] = pointerId;
            }
            slotButton[s] = b;
            if (b == LeftIndex || b == RightIndex) lastMove = b == LeftIndex ? -1 : 1; // Jump/Dash don't steer
            Refresh();
        }

        public void PointerEnter(TouchButton button, int pointerId)
        {
            if (!button.SlideAcross) return;
            int s = FindSlot(pointerId);
            if (s < 0) return; // hover without a press (mouse)
            int from = slotButton[s];
            if (from == JumpIndex || from == DashIndex || from == StrikeIndex) return; // action buttons never turn into a move
            int b = IndexOf(button);
            if (b < 0) return;
            slotButton[s] = b;
            lastMove = b == LeftIndex ? -1 : 1;
            Refresh();
        }

        public void PointerExit(TouchButton button, int pointerId)
        {
            if (!button.SlideAcross) return; // Jump stays held while the thumb drifts
            int s = FindSlot(pointerId);
            if (s < 0 || slotButton[s] != IndexOf(button)) return;
            slotButton[s] = -1; // finger still down; re-entering a move button presses it again
            Refresh();
        }

        public void PointerUp(int pointerId)
        {
            int s = FindSlot(pointerId);
            if (s < 0) return;
            slotCount--;
            slotPointer[s] = slotPointer[slotCount];
            slotButton[s] = slotButton[slotCount];
            Refresh();
        }

        // ---------- state ----------
        private void Refresh()
        {
            for (int b = 0; b < ButtonCount; b++)
            {
                bool now = false;
                for (int s = 0; s < slotCount; s++) if (slotButton[s] == b) { now = true; break; }
                if (now == held[b]) continue;
                held[b] = now;
                if (now && b == DashIndex && input != null) input.TouchDash(); // dash fires on the press edge
                if (now && b == StrikeIndex && input != null) input.TouchStrike(); // strike fires on the press edge
                if (buttons[b] != null && buttons[b].Visual != null) buttons[b].Visual.SetPressed(now);
            }

            if (input == null) return;
            int move = held[LeftIndex] && held[RightIndex] ? lastMove : held[RightIndex] ? 1 : held[LeftIndex] ? -1 : 0;
            input.SetTouchMove(move);
            input.SetTouchJump(held[JumpIndex]);
        }

        private void ReleaseAll()
        {
            slotCount = 0;
            Refresh();
        }

        private int FindSlot(int pointerId)
        {
            for (int s = 0; s < slotCount; s++) if (slotPointer[s] == pointerId) return s;
            return -1;
        }

        private int IndexOf(TouchButton button)
        {
            for (int b = 0; b < ButtonCount; b++) if (buttons[b] == button) return b;
            return -1;
        }

        // ---------- fade out at the end of the level ----------
        private void OnLevelCompleted()
        {
            ReleaseAll();
            group.blocksRaycasts = false;
            group.interactable = false;
            fadeStart = Time.unscaledTime;
            enabled = true;
        }

        private void Update()
        {
            if (fadeStart < 0f) { enabled = false; return; }
            float t = Mathf.Clamp01((Time.unscaledTime - fadeStart) / fadeOutTime);
            group.alpha = 1f - t * t * (3f - 2f * t);
            if (t >= 1f) { fadeStart = -1f; enabled = false; }
        }
    }
}
