using Ojas.Core;
using UnityEngine;

namespace Ojas.World
{
    /// <summary>
    /// Trigger area that kills Ojas on contact (below the level, later also pits). GDD 5.10.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    [DisallowMultipleComponent]
    public sealed class KillZone : MonoBehaviour
    {
        private void Awake()
        {
            if (!GetComponent<Collider2D>().isTrigger)
                Debug.LogError($"[KillZone] '{name}': its Collider2D must be a trigger.", this);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("Player")) GameEvents.RaisePlayerDied();
        }
    }
}
