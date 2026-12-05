using UnityEngine;
using UnityEngine.EventSystems;

namespace Ojas.UI.Controls
{
    /// <summary>
    /// One on-screen button. Only forwards pointer events (with the finger id) to <see cref="TouchControls"/>,
    /// which decides what is held, so a finger can slide from Left to Right and lift anywhere.
    /// Needs a Graphic with Raycast Target on this object.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TouchButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private TouchControls controls;
        [Tooltip("Animated visuals of this button.")]
        [SerializeField] private TouchButtonVisual visual;
        [Tooltip("True for Left/Right: a finger sliding onto this button presses it, sliding off releases it.")]
        [SerializeField] private bool slideAcross = true;

        public TouchButtonVisual Visual => visual;
        public bool SlideAcross => slideAcross;

        private void Awake()
        {
            if (controls == null) Debug.LogError($"[TouchButton] '{name}': TouchControls is not assigned; the button does nothing.", this);
            if (visual == null) Debug.LogError($"[TouchButton] '{name}': Visual is not assigned; no press animation.", this);
        }

        public void OnPointerDown(PointerEventData e) { if (controls != null) controls.PointerDown(this, e.pointerId); }
        public void OnPointerUp(PointerEventData e) { if (controls != null) controls.PointerUp(e.pointerId); }
        public void OnPointerEnter(PointerEventData e) { if (controls != null) controls.PointerEnter(this, e.pointerId); }
        public void OnPointerExit(PointerEventData e) { if (controls != null) controls.PointerExit(this, e.pointerId); }
    }
}
