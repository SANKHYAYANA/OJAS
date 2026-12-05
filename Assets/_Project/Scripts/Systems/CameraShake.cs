using Unity.Cinemachine;
using UnityEngine;

namespace Ojas.Systems
{
    /// <summary>
    /// Small screen shakes for hits, slams and impacts (CLAUDE.md polish rules), through a Cinemachine impulse.
    /// Can be switched off in settings (saved in PlayerPrefs until the SaveSystem exists).
    /// The follow camera needs a CinemachineImpulseListener.
    /// </summary>
    [RequireComponent(typeof(CinemachineImpulseSource))]
    [DisallowMultipleComponent]
    public sealed class CameraShake : MonoBehaviour
    {
        private const string PrefKey = "ojas.settings.screenShake";

        public static CameraShake Instance { get; private set; }

        /// <summary>Player setting. When false, Shake() does nothing.</summary>
        public static bool Enabled
        {
            get => PlayerPrefs.GetInt(PrefKey, 1) == 1;
            set { PlayerPrefs.SetInt(PrefKey, value ? 1 : 0); PlayerPrefs.Save(); enabledCache = value; }
        }

        private static bool enabledCache = true;

        private CinemachineImpulseSource source;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogError($"[CameraShake] A second CameraShake on '{name}' was disabled.", this);
                enabled = false;
                return;
            }
            Instance = this;
            source = GetComponent<CinemachineImpulseSource>();
            enabledCache = PlayerPrefs.GetInt(PrefKey, 1) == 1;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>A directional camera kick (the camera jolts along a direction, e.g. the way Ojas dashes).</summary>
        public static void Kick(Vector2 direction, float strength)
        {
            if (Instance == null || !enabledCache || strength <= 0f) return;
            Instance.source.GenerateImpulseWithVelocity(new Vector3(direction.x, direction.y, 0f) * strength);
        }

        /// <summary>Shakes the camera. Strength 0.1 = light tap, 0.3 = heavy slam.</summary>
        public static void Shake(float strength)
        {
            if (Instance == null || !enabledCache || strength <= 0f) return;
            Instance.source.GenerateImpulseWithForce(strength);
        }
    }
}
