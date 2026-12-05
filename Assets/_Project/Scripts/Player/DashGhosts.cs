using UnityEngine;

namespace Ojas.Player
{
    /// <summary>
    /// Gold afterimages behind a dashing Ojas: a small fixed set of ghost sprites (made once in Awake, never during
    /// play) that copy the body and eyes, then fade out with an ease. Update runs only while a dash is on or a
    /// ghost is still fading.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DashGhosts : MonoBehaviour
    {
        private const int GhostCount = 6;

        [SerializeField] private OjasController controller;
        [SerializeField] private OjasAbilities abilities;
        [Tooltip("Copied into each ghost (sprite + world pose).")]
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private SpriteRenderer eyes;
        [Tooltip("OJAS/Sprite Silhouette material.")]
        [SerializeField] private Material ghostMaterial;
        [SerializeField] private Color startColor = new Color(1f, 0.72f, 0.25f, 0.55f);
        [SerializeField] private Color endColor = new Color(1f, 0.45f, 0.1f, 0f);
        [SerializeField, Min(0.01f)] private float interval = 0.028f;
        [SerializeField, Min(0.05f)] private float fadeTime = 0.24f;
        [SerializeField] private int sortingOrder = 9;

        private SpriteRenderer[] ghostBodies;
        private SpriteRenderer[] ghostEyes;
        private float[] born;
        private int next;
        private float nextSpawn;
        private int alive;

        private void Awake()
        {
            bool valid = controller != null && abilities != null && body != null && ghostMaterial != null;
            if (!valid) { Debug.LogError($"[DashGhosts] '{name}': a reference is not assigned. Disabling.", this); enabled = false; return; }

            // Built at load: a world-space holder so ghosts stay where they were left.
            var holder = new GameObject("DashGhosts").transform;
            ghostBodies = new SpriteRenderer[GhostCount];
            ghostEyes = new SpriteRenderer[GhostCount];
            born = new float[GhostCount];
            for (int i = 0; i < GhostCount; i++)
            {
                ghostBodies[i] = MakeGhost(holder, "Ghost", sortingOrder);
                if (eyes != null) ghostEyes[i] = MakeGhost(ghostBodies[i].transform, "Eyes", sortingOrder);
                ghostBodies[i].gameObject.SetActive(false);
            }
            enabled = false;
        }

        private SpriteRenderer MakeGhost(Transform parent, string ghostName, int order)
        {
            var go = new GameObject(ghostName);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sharedMaterial = ghostMaterial;
            sr.sortingOrder = order;
            return sr;
        }

        // Events are wired for the component's whole life (Update is switched on/off with `enabled`).
        private void Start()
        {
            if (abilities != null) abilities.DashStarted += OnDashStarted;
        }

        private void OnDestroy()
        {
            if (abilities != null) abilities.DashStarted -= OnDashStarted;
        }

        private void OnDashStarted(int direction)
        {
            nextSpawn = 0f;
            Spawn(Time.time);
            enabled = true;
        }

        private void Spawn(float now)
        {
            SpriteRenderer g = ghostBodies[next];
            Transform src = body.transform;
            g.transform.SetPositionAndRotation(src.position, src.rotation);
            g.transform.localScale = src.lossyScale;
            g.sprite = body.sprite;
            g.color = startColor;
            if (ghostEyes[next] != null && eyes != null)
            {
                ghostEyes[next].sprite = eyes.sprite;
                ghostEyes[next].transform.localPosition = eyes.transform.localPosition;
                ghostEyes[next].transform.localScale = eyes.transform.localScale;
                ghostEyes[next].color = startColor;
            }
            if (!g.gameObject.activeSelf) { g.gameObject.SetActive(true); alive++; }
            born[next] = now;
            next = (next + 1) % GhostCount;
            nextSpawn = now + interval;
        }

        private void Update()
        {
            float now = Time.time;
            if (controller.IsDashing && now >= nextSpawn) Spawn(now);

            for (int i = 0; i < GhostCount; i++)
            {
                SpriteRenderer g = ghostBodies[i];
                if (!g.gameObject.activeSelf) continue;
                float t = (now - born[i]) / fadeTime;
                if (t >= 1f) { g.gameObject.SetActive(false); alive--; continue; }
                float e = 1f - (1f - t) * (1f - t); // ease-out
                Color c = Color.LerpUnclamped(startColor, endColor, e);
                g.color = c;
                if (ghostEyes[i] != null) ghostEyes[i].color = c;
            }
            if (alive <= 0 && !controller.IsDashing) { alive = 0; enabled = false; }
        }
    }
}
