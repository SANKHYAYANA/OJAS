using Ojas.Systems;
using UnityEngine;

namespace Ojas.Player
{
    /// <summary>
    /// Bounce rhythm feedback: a jump timed right on landing plays a rising "boing" (pitch climbs with jumps in a row)
    /// and a gold ring at the feet. Event-driven only.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RhythmFeedback : MonoBehaviour
    {
        [SerializeField] private OjasController controller;
        [SerializeField] private PooledVfx ringVfx;
        [Tooltip("Ring position relative to Ojas (the feet).")]
        [SerializeField] private Vector2 feetOffset = new Vector2(0f, -0.5f);

        private void Awake()
        {
            if (controller == null) { Debug.LogError($"[RhythmFeedback] '{name}': OjasController is not assigned. Disabling.", this); enabled = false; return; }
            if (ringVfx == null) Debug.LogError($"[RhythmFeedback] '{name}': Ring VFX is not assigned.", this);
        }

        private void OnEnable() { if (controller != null) controller.RhythmJumped += OnRhythmJumped; }
        private void OnDisable() { if (controller != null) controller.RhythmJumped -= OnRhythmJumped; }

        private void OnRhythmJumped(int count)
        {
            AudioManager.Play(GameSound.RhythmJump, 1f, AudioManager.PentatonicStep(Mathf.Min(count - 1, 4)));
            Vector3 p = transform.position;
            if (PoolManager.Instance != null && ringVfx != null)
                PoolManager.Instance.PlayVfx(ringVfx, new Vector3(p.x + feetOffset.x, p.y + feetOffset.y, 0f), false, 0.8f + 0.2f * Mathf.Min(count, 3));
            Haptics.Pulse(8, 50);
        }
    }
}
