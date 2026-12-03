using UnityEngine;
using UnityEngine.Rendering;

namespace Ojas.World.Visual
{
    /// <summary>
    /// Background parallax (GDD 10): the layer follows the camera by a fraction of its movement.
    /// Factor 0 = moves with the world; 1 = fixed to the camera (infinitely far).
    /// Positions are set just before the camera renders, after Cinemachine has moved it, so layers never jitter.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ParallaxLayer : MonoBehaviour
    {
        [Tooltip("Fraction of camera movement the layer follows, per axis.")]
        [SerializeField] private Vector2 factor = new Vector2(0.8f, 0.9f);
        [Tooltip("The sky layer: freed Light Spirits become stars here, and Rahu's eyes live here.")]
        [SerializeField] private bool isSky;

        /// <summary>The sky layer's transform (camera-locked), or null.</summary>
        public static Transform SkyAnchor { get; private set; }

        private Camera targetCamera;
        private Vector3 startPosition;
        private Vector3 cameraStart;
        private bool initialised;

        private void Awake()
        {
            targetCamera = Camera.main;
            if (targetCamera == null) { Debug.LogError($"[ParallaxLayer] '{name}': No Main Camera found. Disabling.", this); enabled = false; return; }
            startPosition = transform.position;
        }

        private void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
            if (isSky) SkyAnchor = transform;
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
            if (SkyAnchor == transform) SkyAnchor = null;
        }

        private void OnBeginCameraRendering(ScriptableRenderContext context, Camera rendering)
        {
            if (rendering != targetCamera) return;
            Vector3 cam = targetCamera.transform.position;
            if (!initialised)
            {
                cameraStart = cam;
                initialised = true;
            }
            transform.position = new Vector3(
                startPosition.x + (cam.x - cameraStart.x) * factor.x,
                startPosition.y + (cam.y - cameraStart.y) * factor.y,
                startPosition.z);
        }
    }
}
