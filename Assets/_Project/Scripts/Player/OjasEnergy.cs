using System;
using UnityEngine;

namespace Ojas.Player
{
    /// <summary>
    /// Ojas's light energy (GDD 5.4). Drains and refills come from other systems; this only holds the value.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class OjasEnergy : MonoBehaviour
    {
        [SerializeField] private OjasConfig config;

        /// <summary>Raised when energy changes. Arguments: current, max.</summary>
        public event Action<float, float> EnergyChanged;

        /// <summary>Raised when energy reaches 0.</summary>
        public event Action EnergyEmpty;

        public float Current { get; private set; }
        public float Max => config != null ? config.maxEnergy : 100f;

        private void Awake()
        {
            if (config == null)
            {
                Debug.LogError($"[OjasEnergy] '{name}': OjasConfig is not assigned. Using 100 max energy.", this);
            }
            Current = Max;
        }

        public void Refill() => Set(Max);

        public void Add(float amount) => Set(Current + amount);

        public void Drain(float amount) => Set(Current - amount);

        private void Set(float value)
        {
            float clamped = Mathf.Clamp(value, 0f, Max);
            if (Mathf.Approximately(clamped, Current)) return;

            bool wasAboveZero = Current > 0f;
            Current = clamped;
            EnergyChanged?.Invoke(Current, Max);
            if (wasAboveZero && Current <= 0f) EnergyEmpty?.Invoke();
        }
    }
}
