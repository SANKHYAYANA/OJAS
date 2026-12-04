using Ojas.Systems;
using UnityEngine;

namespace Ojas.World
{
    /// <summary>
    /// Secret type "foreground fade room" (GDD 7.4): a dark wall drawn in front of the gameplay plane hides a small
    /// room. When Ojas walks into it, the wall fades to see-through (eased) and reveals what is inside; when he
    /// leaves, it fades back. The wall has no collider. Never hide a hazard behind one (7.1 rule 4).
    /// Update runs only while a fade is in progress.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    [DisallowMultipleComponent]
    public sealed class ForegroundFadeRoom : MonoBehaviour
    {
        [Tooltip("The foreground wall pieces that fade.")]
        [SerializeField] private SpriteRenderer[] walls = System.Array.Empty<SpriteRenderer>();
        [Tooltip("Wall alpha while Ojas is inside (see-through, a faint outline stays).")]
        [SerializeField, Range(0f, 1f)] private float insideAlpha = 0.12f;
        [Tooltip("Fade time, in seconds.")]
        [SerializeField, Min(0.01f)] private float fadeTime = 0.35f;

        private float[] baseAlpha;
        private float level = 1f;    // 1 = solid, 0 = see-through
        private float from = 1f, to = 1f, t = 1f;
        private bool revealedOnce;

        private void Awake()
        {
            GetComponent<Collider2D>().isTrigger = true;
            if (walls.Length == 0) Debug.LogError($"[ForegroundFadeRoom] '{name}': no wall renderers assigned; nothing will fade.", this);
            baseAlpha = new float[walls.Length];
            for (int i = 0; i < walls.Length; i++) baseAlpha[i] = walls[i] != null ? walls[i].color.a : 1f;
            enabled = false;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;
            StartFade(0f);
            if (!revealedOnce)
            {
                revealedOnce = true;
                AudioManager.PlayAt(GameSound.LanternLight, transform.position); // a soft chime: you found something
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.CompareTag("Player")) StartFade(1f);
        }

        private void StartFade(float target)
        {
            from = level;
            to = target;
            t = 0f;
            enabled = true;
        }

        private void Update()
        {
            t = Mathf.Min(1f, t + Time.deltaTime / fadeTime);
            float e = t * t * (3f - 2f * t);
            level = Mathf.Lerp(from, to, e);
            float a = Mathf.Lerp(insideAlpha, 1f, level);
            for (int i = 0; i < walls.Length; i++)
            {
                if (walls[i] == null) continue;
                Color c = walls[i].color;
                c.a = baseAlpha[i] * a;
                walls[i].color = c;
            }
            if (t >= 1f) enabled = false;
        }
    }
}
