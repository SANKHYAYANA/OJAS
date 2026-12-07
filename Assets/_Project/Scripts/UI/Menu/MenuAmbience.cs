using UnityEngine;
using UnityEngine.UI;

namespace Ojas.UI.Menu
{
    /// <summary>
    /// Life on the painted main menu: the diya flames flicker, the title's sun breathes, the Play button glows softly
    /// and a few embers drift up. Fixed object counts (no spawning), colours through CanvasRenderer, unscaled time.
    /// Lives in its own nested canvas so the moving bits don't rebuild the menu's buttons.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MenuAmbience : MonoBehaviour
    {
        [SerializeField] private Graphic[] flames = new Graphic[0];
        [SerializeField] private Graphic titleGlow;
        [SerializeField] private Graphic playGlow;
        [SerializeField] private Graphic[] embers = new Graphic[0];
        [Tooltip("Embers rise inside this rect (usually the background).")]
        [SerializeField] private RectTransform emberArea;
        [SerializeField, Min(1f)] private float emberSpeed = 55f;

        private RectTransform[] flameRects, emberRects;
        private float[] emberX, emberY, emberSpeedK, emberPhase, emberLife;
        private float areaW, areaH;

        private void Awake()
        {
            flameRects = new RectTransform[flames.Length];
            for (int i = 0; i < flames.Length; i++) flameRects[i] = flames[i] != null ? flames[i].rectTransform : null;
            int n = embers.Length;
            emberRects = new RectTransform[n];
            emberX = new float[n]; emberY = new float[n]; emberSpeedK = new float[n]; emberPhase = new float[n]; emberLife = new float[n];
            if (emberArea == null && n > 0) Debug.LogError($"[MenuAmbience] '{name}': Ember Area is not assigned; embers stay still.", this);
            areaW = emberArea != null ? emberArea.rect.width : 1920f;
            areaH = emberArea != null ? emberArea.rect.height : 1080f;
            for (int i = 0; i < n; i++)
            {
                emberRects[i] = embers[i] != null ? embers[i].rectTransform : null;
                Respawn(i, Random.Range(0f, 1f)); // start spread over the screen
            }
        }

        private void Respawn(int i, float height01)
        {
            emberX[i] = Random.Range(-0.5f, 0.5f) * areaW;
            emberY[i] = (height01 - 0.5f) * areaH;
            emberSpeedK[i] = Random.Range(0.6f, 1.4f);
            emberPhase[i] = Random.Range(0f, 6.28f);
            emberLife[i] = Random.Range(0.55f, 0.95f); // fades out at this height (0..1)
        }

        private void Update()
        {
            float t = Time.unscaledTime, dt = Time.unscaledDeltaTime;

            for (int i = 0; i < flames.Length; i++)
            {
                if (flames[i] == null) continue;
                float n = Mathf.PerlinNoise(t * 2.6f + i * 7.13f, i * 1.7f);
                float k = 0.55f + 0.45f * n;
                flames[i].canvasRenderer.SetAlpha(k);
                float s = 0.9f + 0.2f * n;
                flameRects[i].localScale = new Vector3(s, s, 1f);
            }

            if (titleGlow != null) titleGlow.canvasRenderer.SetAlpha(0.45f + 0.3f * Mathf.Sin(t * 1.3f));
            if (playGlow != null) playGlow.canvasRenderer.SetAlpha(0.5f + 0.35f * Mathf.Sin(t * 2.2f));

            for (int i = 0; i < embers.Length; i++)
            {
                if (emberRects[i] == null) continue;
                emberY[i] += emberSpeed * emberSpeedK[i] * dt;
                float h01 = emberY[i] / areaH + 0.5f;
                if (h01 > emberLife[i]) { Respawn(i, 0f); h01 = 0f; }
                float sway = Mathf.Sin(t * 1.1f + emberPhase[i]) * 18f;
                emberRects[i].anchoredPosition = new Vector2(emberX[i] + sway, emberY[i]);
                float fadeIn = Mathf.Clamp01(h01 * 8f), fadeOut = Mathf.Clamp01((emberLife[i] - h01) * 5f);
                float flicker = 0.75f + 0.25f * Mathf.Sin(t * 9f + emberPhase[i] * 3f);
                embers[i].canvasRenderer.SetAlpha(fadeIn * fadeOut * flicker);
            }
        }
    }
}
