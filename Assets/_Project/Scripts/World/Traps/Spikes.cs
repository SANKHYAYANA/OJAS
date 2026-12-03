using Ojas.Player;
using UnityEngine;

namespace Ojas.World.Traps
{
    /// <summary>
    /// Static red-tipped spikes (GDD 6.1): instant death on touch. Always visible, so they warn by being there.
    /// Width is set on the tiled sprite and the trigger together (1, 2 or 3 units).
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    [DisallowMultipleComponent]
    public sealed class Spikes : MonoBehaviour
    {
        [Tooltip("Width in units (1, 2 or 3 in the catalogue).")]
        [SerializeField, Range(1, 8)] private int width = 1;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [Tooltip("Optional glint sparkles along the tips (shape sized with the width).")]
        [SerializeField] private ParticleSystem glint;

        private void Awake()
        {
            if (spriteRenderer == null) Debug.LogError($"[Spikes] '{name}': Sprite Renderer is not assigned.", this);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;
            OjasDamage player = OjasDamage.Instance;
            if (player != null) player.Kill();
        }

#if UNITY_EDITOR
        // Deferred: changing a SpriteRenderer's size inside OnValidate logs SendMessage warnings.
        private void OnValidate() => UnityEditor.EditorApplication.delayCall += () => { if (this != null) ApplyWidth(); };

        /// <summary>Editor: resizes the sprite and trigger to the width. The trigger is a little smaller than the art (fair hitbox).</summary>
        public void ApplyWidth()
        {
            BoxCollider2D box = GetComponent<BoxCollider2D>();
            if (box != null)
            {
                box.isTrigger = true;
                box.size = new Vector2(width - 0.2f, 0.45f);
                box.offset = new Vector2(0f, 0.25f);
            }
            if (spriteRenderer != null)
            {
                spriteRenderer.drawMode = SpriteDrawMode.Tiled;
                spriteRenderer.size = new Vector2(width, 0.6f);
            }
            if (glint != null)
            {
                ParticleSystem.ShapeModule sh = glint.shape;
                sh.shapeType = ParticleSystemShapeType.Box;
                sh.rotation = Vector3.zero;
                sh.scale = new Vector3(Mathf.Max(0.3f, width - 0.3f), 0.05f, 0.05f);
                glint.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            }
        }
#endif
    }
}
