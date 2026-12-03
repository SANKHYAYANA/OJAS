using UnityEngine;

namespace Ojas.World.Visual
{
    /// <summary>
    /// Slowly drifts a tiled background strip sideways (cloud wisps in front of Rahu's eyes), wrapping every
    /// tile so it never runs out. One localPosition write per frame, no allocations.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DriftingStrip : MonoBehaviour
    {
        [Tooltip("Units per second (negative drifts left).")]
        [SerializeField] private float speed = 0.25f;
        [Tooltip("Width of one tile of the strip, in units (the wrap distance).")]
        [SerializeField, Min(0.1f)] private float tileWidth = 16f;

        private Vector3 home;
        private float offset;

        private void Awake() => home = transform.localPosition;

        private void Update()
        {
            offset = Mathf.Repeat(offset + speed * Time.deltaTime, tileWidth);
            transform.localPosition = new Vector3(home.x + offset - tileWidth * 0.5f, home.y, home.z);
        }
    }
}
