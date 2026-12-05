using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ojas.Systems
{
    /// <summary>
    /// Single source of player input. Gameplay scripts read from this and never touch devices directly,
    /// on-screen touch buttons (TouchControls) feed the same values.
    /// Bindings: A/D or Left/Right arrows to move, Space to jump, J for Light Strike, Shift or K to dash.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class InputReader : MonoBehaviour
    {
        /// <summary>Raised once each time jump is pressed.</summary>
        public event Action JumpPressed;

        /// <summary>Raised once each time attack (Light Strike) is pressed.</summary>
        public event Action AttackPressed;

        /// <summary>Raised once each time dash is pressed (Shift or K, or the touch Dash button).</summary>
        public event Action DashPressed;

        /// <summary>Horizontal input from -1 (left) to 1 (right).</summary>
        public float MoveX => Mathf.Clamp((moveAction != null ? moveAction.ReadValue<float>() : 0f) + touchMove, -1f, 1f);

        /// <summary>True while the jump button is held.</summary>
        public bool JumpHeld => touchJumpHeld || (jumpAction != null && jumpAction.IsPressed());

        private int touchMove;
        private bool touchJumpHeld;

        /// <summary>On-screen buttons: -1 left, 0 none, +1 right. Added to the keyboard value.</summary>
        public void SetTouchMove(int direction) => touchMove = direction < 0 ? -1 : direction > 0 ? 1 : 0;

        /// <summary>On-screen Jump button. Pressing raises <see cref="JumpPressed"/>; holding gives the higher jump.</summary>
        public void SetTouchJump(bool held)
        {
            if (held && !touchJumpHeld) JumpPressed?.Invoke();
            touchJumpHeld = held;
        }

        /// <summary>On-screen Dash button press.</summary>
        public void TouchDash() => DashPressed?.Invoke();

        /// <summary>On-screen Strike button press (Light Strike).</summary>
        public void TouchStrike() => AttackPressed?.Invoke();

        private InputAction moveAction;
        private InputAction jumpAction;
        private InputAction attackAction;
        private InputAction dashAction;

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
            dashAction = new InputAction("Dash", InputActionType.Button, "<Keyboard>/leftShift");
            dashAction.AddBinding("<Keyboard>/k");
        }

        private void OnEnable()
        {
            jumpAction.performed += OnJumpPerformed;
            attackAction.performed += OnAttackPerformed;
            dashAction.performed += OnDashPerformed;
            moveAction.Enable();
            jumpAction.Enable();
            attackAction.Enable();
            dashAction.Enable();
        }

        private void OnDisable()
        {
            touchMove = 0;
            touchJumpHeld = false;
            jumpAction.performed -= OnJumpPerformed;
            attackAction.performed -= OnAttackPerformed;
            dashAction.performed -= OnDashPerformed;
            moveAction.Disable();
            jumpAction.Disable();
            attackAction.Disable();
            dashAction.Disable();
        }

        private void OnDestroy()
        {
            moveAction?.Dispose();
            jumpAction?.Dispose();
            attackAction?.Dispose();
            dashAction?.Dispose();
        }

        private void OnJumpPerformed(InputAction.CallbackContext context)
        {
            JumpPressed?.Invoke();
        }

        private void OnAttackPerformed(InputAction.CallbackContext context)
        {
            AttackPressed?.Invoke();
        }

        private void OnDashPerformed(InputAction.CallbackContext context)
        {
            DashPressed?.Invoke();
        }
    }
}
