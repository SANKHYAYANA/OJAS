using UnityEngine;

namespace Ojas.World.Visual
{
    /// <summary>
    /// A trigger zone in the level: when Ojas first enters it, Rahu's eyes open in the sky (GDD 10.6).
    /// Plays once per level, not again after a death.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    [DisallowMultipleComponent]
    public sealed class RahuEyesMoment : MonoBehaviour
    {
        [SerializeField] private RahuEyes eyes;

        private bool played;

        private void Awake()
        {
            GetComponent<Collider2D>().isTrigger = true;
            if (eyes == null) Debug.LogError($"[RahuEyesMoment] '{name}': Eyes is not assigned.", this);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (played || eyes == null || !other.CompareTag("Player")) return;
            played = true;
            eyes.Play();
        }
    }
}
