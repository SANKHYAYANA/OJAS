using UnityEngine;

namespace Ojas.World
{
    /// <summary>
    /// Per-scene ability switches. One per level scene. A scene without one has every ability locked.
    /// Prototype: everything on. Levels 1-2: built in but off (tick the boxes to turn them on).
    /// GDD 8.1: the Dash unlocks in Level 8.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LevelAbilities : MonoBehaviour
    {
        [Tooltip("Divine Dash (GDD 5.5) is available in this level.")]
        [SerializeField] private bool dashUnlocked;

        [Tooltip("Feel systems (GDD 5.5.1): orb magnet, flow state, combo counter, bounce rhythm.")]
        [SerializeField] private bool feelSystems;

        public bool DashUnlocked => dashUnlocked;
        public bool FeelSystems => feelSystems;
    }
}
