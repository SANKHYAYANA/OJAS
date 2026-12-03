using Ojas.Systems;
using UnityEngine;

namespace Ojas.Player
{
    /// <summary>
    /// Player sounds (GDD 11.2): jump, land (louder for harder landings) and the slide loop whose pitch
    /// rises with speed. Sounds come from the SoundLibrary through AudioManager.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class OjasAudio : MonoBehaviour
    {
        [SerializeField] private OjasController controller;

        private void Awake()
        {
            if (controller == null)
            {
                Debug.LogError($"[OjasAudio] '{name}': OjasController is not assigned. Disabling.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            if (controller == null) return;
            controller.Jumped += OnJumped;
            controller.Landed += OnLanded;
        }

        private void OnDisable()
        {
            if (controller != null)
            {
                controller.Jumped -= OnJumped;
                controller.Landed -= OnLanded;
            }
            if (AudioManager.Instance != null) AudioManager.Instance.SetSlide(0f);
        }

        private void OnJumped() => AudioManager.Play(GameSound.Jump);

        private void OnLanded(float fallSpeed)
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayLand(fallSpeed);
        }

        private void Update()
        {
            AudioManager manager = AudioManager.Instance;
            if (manager == null) return;

            float speed01 = 0f;
            if (controller.IsGrounded && controller.InputEnabled)
            {
                float maxSpeed = controller.Config != null ? controller.Config.maxSlideSpeed : 7f;
                speed01 = Mathf.Abs(controller.Velocity.x) / maxSpeed;
            }
            manager.SetSlide(speed01);
        }
    }
}
