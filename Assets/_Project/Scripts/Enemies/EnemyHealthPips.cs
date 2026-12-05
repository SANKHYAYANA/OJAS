using UnityEngine;

namespace Ojas.Enemies
{
    /// <summary>
    /// A small row of red pips over an enemy showing the hits it has left. Hidden until the enemy is hit; then it pops
    /// in, the lost pip bursts and goes dark, and the row fades away after a moment. Enemies with 1 health show none.
    /// Pips are made once at load (no gameplay allocations); Update runs only while the row is visible.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EnemyHealthPips : MonoBehaviour
    {
        private const int MaxPips = 8;

        [SerializeField] private EnemyBase enemy;
        [SerializeField] private Sprite pipSprite;
        [SerializeField] private Material pipMaterial;
        [Tooltip("Height of the row above the enemy's pivot, in units.")]
        [SerializeField] private float height = 1.2f;
        [SerializeField, Min(0.05f)] private float spacing = 0.34f;
        [SerializeField, Min(0.01f)] private float pipSize = 0.27f;
        [SerializeField] private int sortingOrder = 40;
        [SerializeField] private Color fullColor = new Color(1f, 0.22f, 0.16f, 1f);
        [SerializeField] private Color emptyColor = new Color(0.22f, 0.05f, 0.05f, 0.75f);
        [SerializeField, Min(0.1f)] private float showTime = 1.6f;
        [SerializeField, Min(0.05f)] private float fadeTime = 0.35f;
        [SerializeField, Min(0.05f)] private float popTime = 0.22f;

        private SpriteRenderer[] pips;
        private Transform row;
        private int count;
        private int shownHealth;
        private int lostIndex = -1;
        private float shownAt = float.NegativeInfinity;
        private float alpha;

        private void Awake()
        {
            if (enemy == null) enemy = GetComponent<EnemyBase>();
            if (enemy == null || pipSprite == null)
            {
                Debug.LogError($"[EnemyHealthPips] '{name}': Enemy or Pip Sprite is not assigned. Disabling.", this);
                enabled = false;
                return;
            }
            count = Mathf.Min(enemy.MaxHealth, MaxPips);
            if (count <= 1) { enabled = false; return; } // one-hit enemies need no bar

            row = new GameObject("HealthPips").transform;
            row.SetParent(transform, false);
            row.localPosition = new Vector3(0f, height, 0f);
            pips = new SpriteRenderer[count];
            float start = -(count - 1) * spacing * 0.5f;
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("Pip" + i);
                go.transform.SetParent(row, false);
                go.transform.localPosition = new Vector3(start + i * spacing, 0f, 0f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = pipSprite;
                if (pipMaterial != null) sr.sharedMaterial = pipMaterial;
                sr.sortingOrder = sortingOrder;
                float s = pipSize / Mathf.Max(0.01f, pipSprite.bounds.size.x);
                go.transform.localScale = new Vector3(s, s, 1f);
                pips[i] = sr;
            }
            shownHealth = count;
            row.gameObject.SetActive(false);
            enemy.HealthChanged += OnHealthChanged; // for the enemy's whole life (Update toggles itself)
            enabled = false;
        }

        private void OnDestroy()
        {
            if (enemy != null) enemy.HealthChanged -= OnHealthChanged;
        }

        private void OnHealthChanged(int health, int max)
        {
            if (pips == null) return;
            if (health <= 0 || health >= max)
            {
                // Dead (death effects take over) or reset after a respawn: hide.
                shownHealth = Mathf.Min(health <= 0 ? 0 : max, count);
                row.gameObject.SetActive(false);
                enabled = false;
                return;
            }
            lostIndex = health < shownHealth ? Mathf.Min(health, count - 1) : -1;
            shownHealth = Mathf.Min(health, count);
            shownAt = Time.time;
            row.gameObject.SetActive(true);
            enabled = true;
            Apply(1f, 0f);
        }

        private void Update()
        {
            float since = Time.time - shownAt;
            float a = since <= showTime ? 1f : 1f - Mathf.Clamp01((since - showTime) / fadeTime);
            Apply(a, since);
            if (a <= 0f)
            {
                row.gameObject.SetActive(false);
                enabled = false;
            }
        }

        private void Apply(float a, float since)
        {
            alpha = a;
            // Whole row: quick pop in (overshoot) at each hit.
            float tp = Mathf.Clamp01(since / popTime);
            float rowScale = Mathf.LerpUnclamped(0.6f, 1f, EaseOutBack(tp));
            row.localScale = new Vector3(rowScale, rowScale, 1f);

            for (int i = 0; i < count; i++)
            {
                Color c = i < shownHealth ? fullColor : emptyColor;
                if (i == lostIndex && tp < 1f)
                {
                    // The pip just lost flashes white and swells before going dark.
                    c = Color.Lerp(Color.white, emptyColor, tp);
                    float s = 1f + 0.8f * (1f - tp);
                    pips[i].transform.localRotation = Quaternion.Euler(0f, 0f, 45f * tp);
                    SetPipScale(i, s);
                }
                else if (i == lostIndex)
                {
                    SetPipScale(i, 1f);
                    pips[i].transform.localRotation = Quaternion.identity;
                }
                c.a *= alpha;
                pips[i].color = c;
            }
        }

        private void SetPipScale(int i, float k)
        {
            float s = pipSize / Mathf.Max(0.01f, pipSprite.bounds.size.x) * k;
            pips[i].transform.localScale = new Vector3(s, s, 1f);
        }

        private static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float u = t - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }
    }
}
