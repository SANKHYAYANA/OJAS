using UnityEngine;

namespace Ojas.World.Chase
{
    /// <summary>Values for Rahu's Shadow Chase (GDD 5.14).</summary>
    [CreateAssetMenu(fileName = "ChaseConfig", menuName = "OJAS/Config/Chase Config", order = 3)]
    public sealed class ChaseConfig : ScriptableObject
    {
        [Header("Rise (the warning)")]
        [Min(0.5f)] public float riseTime = 1.2f;
        [Tooltip("How far below its chase height the hand starts, in units.")]
        [Min(0f)] public float riseDepth = 12f;
        [Tooltip("Where the hand's front edge starts, behind Ojas, in units.")]
        [Min(0f)] public float startDistanceBehind = 7f;

        [Header("Chase")]
        [Tooltip("Normal speed, in units/s (90% of Ojas's top speed).")]
        [Min(0.1f)] public float speed = 6.3f;
        [Tooltip("Speed when the hand is far behind, so it stays on screen.")]
        [Min(0.1f)] public float catchUpSpeed = 7.5f;
        [Tooltip("Beyond this distance behind Ojas, the hand uses the catch-up speed.")]
        [Min(0f)] public float catchUpDistance = 12f;

        [Header("Presentation")]
        [Tooltip("Camera screen X position during the chase (negative = Ojas left of centre, more view ahead).")]
        [Range(-0.4f, 0f)] public float cameraScreenX = -0.18f;
        [Tooltip("Time to ease the camera into and out of the chase framing, in seconds.")]
        [Min(0.01f)] public float cameraEaseTime = 0.6f;
        [Tooltip("Time for the hand to burn away when the Great Diya is lit, in seconds.")]
        [Min(0.1f)] public float burnTime = 1.4f;
    }
}
