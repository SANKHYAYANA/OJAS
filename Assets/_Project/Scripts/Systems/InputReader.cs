using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ojas.Systems
{
    /// <summary>
    /// Single source of player input. Gameplay scripts read from this and never touch devices directly,
    /// so on-screen touch buttons can feed the same values later.
    /// Current bindings (testing): A/D or Left/Right arrows to move, Space to jump, J for Light Strike.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class InputReader : MonoBehaviour
    {
        /// <summary>Raised once each time jump is pressed.</summary>
        public event Action JumpPressed;

        /// <summary>Raised once each time attack (Light Strike) is pressed.</summary>
        public event Action AttackPressed;

        /// <summary>Horizontal input from -1 (left) to 1 (right).</summary>
        public float MoveX => moveAction != null ? moveAction.ReadValue<float>() : 0f;

        /// <summary>True while the jump button is held.</summary>
        public bool JumpHeld => jumpAction != null && jumpAction.IsPressed();

        private InputAction moveAction;
        private InputAction jumpAction;
        private InputAction attackAction;

        private void Awake()
        {
            // Built once here; no allocations after this.
            moveAction = new InputAction("Move", InputActionType.Value, expectedControlType: "Axis");
            moveAction.AddCompositeBinding("1DAxis")
                .With("Negative", "<Keyboard>/a")
                .With("Positive", "<Keyboard>/d");
            moveAction.AddCompositeBinding("1DAxis")
                .With("Negative", "<Keyboard>/leftArrow")
                .With("Positive", "<Keyboard>/rightArrow");

            jumpAction = new InputAction("Jump", InputActionType.Button, "<Keyboard>/space");
            attackAction = new InputAction("Attack", InputActionType.Button, "<Keyboard>/j");
        }

        private void OnEnable()
        {
            jumpAction.performed += OnJumpPerformed;
            attackAction.performed += OnAttackPerformed;
            moveAction.Enable();
            jumpAction.Enable();
            attackAction.Enable();
        }

        private void OnDisable()
        {
            jumpAction.performed -= OnJumpPerformed;
            attackAction.performed -= OnAttackPerformed;
            moveAction.Disable();
            jumpAction.Disable();
            attackAction.Disable();
        }

        private void OnDestroy()
        {
            moveAction?.Dispose();
            jumpAction?.Dispose();
            attackAction?.Dispose();
        }

        private void OnJumpPerformed(InputAction.CallbackContext context)
        {
            JumpPressed?.Invoke();
        }

        private void OnAttackPerformed(InputAction.CallbackContext context)
        {
            AttackPressed?.Invoke();
        }
    }
}
