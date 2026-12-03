using Ojas.Core;
using Ojas.Player;
using Ojas.World;
using Unity.Cinemachine;
using UnityEngine;

namespace Ojas.Systems
{
    /// <summary>
    /// Respawn after death (GDD 5.7): fade to black, move Ojas to the last lit Diya, fade back in with a
    /// sparkle. Total time comes from WorldConfig and must stay under 1 second. No loading, no scene change.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RespawnController : MonoBehaviour
    {
        private enum State { Idle, FadingOut, FadingIn }

        [SerializeField] private WorldConfig worldConfig;
        [SerializeField] private LevelManager levelManager;
        [SerializeField] private OjasController player;
        [SerializeField] private OjasEnergy playerEnergy;
        [Tooltip("Full-screen black overlay; alpha is animated.")]
        [SerializeField] private CanvasGroup fadeOverlay;
        [Tooltip("Optional: snapped to Ojas while the screen is black so it doesn't pan across the level.")]
        [SerializeField] private CinemachineCamera followCamera;
        [SerializeField] private PooledVfx respawnVfx;

        private State state;
        private float timer;

        private void Awake()
        {
            bool valid = true;
            if (worldConfig == null) { Debug.LogError($"[RespawnController] '{name}': WorldConfig is not assigned.", this); valid = false; }
            if (levelManager == null) { Debug.LogError($"[RespawnController] '{name}': LevelManager is not assigned.", this); valid = false; }
            if (player == null) { Debug.LogError($"[RespawnController] '{name}': Player is not assigned.", this); valid = false; }
            if (fadeOverlay == null) { Debug.LogError($"[RespawnController] '{name}': Fade Overlay is not assigned.", this); valid = false; }
            if (playerEnergy == null) Debug.LogError($"[RespawnController] '{name}': Player Energy is not assigned; energy won't refill on respawn.", this);
            if (!valid) { enabled = false; return; }

            fadeOverlay.alpha = 0f;
            fadeOverlay.blocksRaycasts = false;
            fadeOverlay.interactable = false;
        }

        private void OnEnable()
        {
            GameEvents.PlayerDied += OnPlayerDied;
            if (playerEnergy != null) playerEnergy.EnergyEmpty += OnEnergyEmpty;
        }

        private void OnDisable()
        {
            GameEvents.PlayerDied -= OnPlayerDied;
            if (playerEnergy != null) playerEnergy.EnergyEmpty -= OnEnergyEmpty;
        }

        private void OnPlayerDied()
        {
            if (state != State.Idle || levelManager.IsComplete) return;
            state = State.FadingOut;
            timer = 0f;
            player.InputEnabled = false;
        }

        // Energy reaching 0 is a death like any other (GDD 5.4): raise the shared event so stats and audio react.
        private void OnEnergyEmpty() => GameEvents.RaisePlayerDied();

        private void Update()
        {
            if (state == State.Idle) return;

            timer += Time.deltaTime;
            if (state == State.FadingOut)
            {
                float t = Mathf.Clamp01(timer / worldConfig.respawnFadeOutTime);
                fadeOverlay.alpha = EaseInOutQuad(t);
                if (t >= 1f)
                {
                    RespawnNow();
                    state = State.FadingIn;
                    timer = 0f;
                }
            }
            else
            {
                float t = Mathf.Clamp01(timer / worldConfig.respawnFadeInTime);
                fadeOverlay.alpha = 1f - EaseInOutQuad(t);
                if (t >= 1f)
                {
                    fadeOverlay.alpha = 0f;
                    state = State.Idle;
                }
            }
        }

        private void RespawnNow()
        {
            Vector2 position = levelManager.RespawnPosition;
            player.Respawn(position);
            if (playerEnergy != null) playerEnergy.Refill();
            if (followCamera != null) followCamera.PreviousStateIsValid = false; // snap, no pan
            if (PoolManager.Instance != null) PoolManager.Instance.PlayVfx(respawnVfx, position);
            player.InputEnabled = true;
            GameEvents.RaisePlayerRespawned(position);
        }

        private static float EaseInOutQuad(float t) => t < 0.5f ? 2f * t * t : 1f - 2f * (1f - t) * (1f - t);
    }
}
