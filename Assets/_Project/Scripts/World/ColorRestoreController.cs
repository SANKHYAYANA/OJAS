using Ojas.Core;
using UnityEngine;

namespace Ojas.World
{
    /// <summary>
    /// Drives the global grayscale-to-color shader data (GDD 5.8). The level starts grayscale; each lit
    /// Diya adds a circle that expands at the wave speed up to its radius. When the Great Diya's wave
    /// reaches its radius, the whole level is switched to full color.
    /// One object per scene; no per-object scripts on the world.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ColorRestoreController : MonoBehaviour
    {
        private const int MaxCircles = 16; // must match OJAS_MAX_RESTORE_CIRCLES in ColorRestore.hlsl

        private static readonly int CirclesId = Shader.PropertyToID("_OjasRestoreCircles");
        private static readonly int CountId = Shader.PropertyToID("_OjasRestoreCount");
        private static readonly int EdgeId = Shader.PropertyToID("_OjasRestoreEdge");
        private static readonly int AllId = Shader.PropertyToID("_OjasRestoreAll");

        [SerializeField] private WorldConfig worldConfig;

        private readonly Vector4[] circles = new Vector4[MaxCircles]; // xy = center, z = current radius
        private readonly float[] targetRadii = new float[MaxCircles];
        private int count;
        private int greatCircle = -1;
        private bool animating;
        private float restoreAll;

        private void Awake()
        {
            if (worldConfig == null)
            {
                Debug.LogError($"[ColorRestoreController] '{name}': WorldConfig is not assigned. Disabling.", this);
                enabled = false;
                return;
            }
            ResetGlobals();
        }

        private void OnEnable() => GameEvents.DiyaLit += OnDiyaLit;

        private void OnDisable()
        {
            GameEvents.DiyaLit -= OnDiyaLit;
            // Leave the editor and other scenes in the default (gray) state.
            count = 0;
            restoreAll = 0f;
            Shader.SetGlobalFloat(CountId, 0f);
            Shader.SetGlobalFloat(AllId, 0f);
        }

        private void ResetGlobals()
        {
            count = 0;
            greatCircle = -1;
            restoreAll = 0f;
            animating = false;
            PushToShader();
        }

        private void OnDiyaLit(Diya diya)
        {
            if (count >= MaxCircles)
            {
                Debug.LogWarning($"[ColorRestoreController] More than {MaxCircles} lit Diyas; '{diya.name}' gets no color circle.", diya);
                return;
            }

            Vector2 center = diya.transform.position;
            circles[count] = new Vector4(center.x, center.y, 0f, 0f);
            targetRadii[count] = diya.RestoreRadius;
            if (diya.IsGreat) greatCircle = count;
            count++;
            animating = true;
            PushToShader();
        }

        private void Update()
        {
            if (!animating) return;

            float step = worldConfig.colorWaveSpeed * Time.deltaTime;
            bool stillGrowing = false;
            for (int i = 0; i < count; i++)
            {
                float radius = circles[i].z;
                float target = targetRadii[i];
                if (radius >= target) continue;

                radius = Mathf.Min(target, radius + step);
                circles[i].z = radius;
                if (radius < target) stillGrowing = true;
                else if (i == greatCircle) restoreAll = 1f; // Great Diya wave done: whole level in color
            }

            animating = stillGrowing;
            PushToShader();
        }

        private void PushToShader()
        {
            Shader.SetGlobalVectorArray(CirclesId, circles); // always the full 16, so the array size never changes
            Shader.SetGlobalFloat(CountId, count);
            Shader.SetGlobalFloat(EdgeId, worldConfig.colorWaveEdge);
            Shader.SetGlobalFloat(AllId, restoreAll);
        }
    }
}
