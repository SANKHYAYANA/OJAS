using UnityEngine;

namespace Ojas.World.Traps
{
    /// <summary>
    /// Patrol Blade values (GDD 6.1): a spinning saw blade that rolls along the ground like a guard and speeds up
    /// toward Ojas when he is on its floor. Per-placement settings (patrol range, start point, slow variant) live
    /// on the PatrolBlade in the level.
    /// </summary>
    [CreateAssetMenu(fileName = "PatrolBladeConfig", menuName = "OJAS/Config/Patrol Blade Config", order = 3)]
    public sealed class PatrolBladeConfig : ScriptableObject
    {
        [Header("Movement")]
        [Tooltip("Rolling speed while patrolling, in units/s.")]
        [Min(0.1f)] public float patrolSpeed = 2.5f;
        [Tooltip("Speed while chasing Ojas, in units/s.")]
        [Min(0.1f)] public float chaseSpeed = 4.5f;
        [Tooltip("Time to speed up or slow down between patrol and chase speed, in seconds (eased).")]
        [Min(0.01f)] public float speedChangeTime = 0.35f;
        [Tooltip("Pause when it turns around at a patrol end, in seconds.")]
        [Min(0f)] public float turnPause = 0.25f;
        [Tooltip("Slow variant (first meeting): every speed is multiplied by this.")]
        [Range(0.3f, 1f)] public float slowScale = 0.7f;

        [Header("Noticing Ojas")]
        [Tooltip("Ojas must be within this many units (x) and on the blade's floor.")]
        [Min(0.5f)] public float detectRange = 6f;
        [Tooltip("The eye-slot glows red this long before it speeds up (the warning), in seconds.")]
        [Min(0.05f)] public float warnTime = 0.4f;
        [Tooltip("Ojas counts as on the floor while his centre is at most this high above it (a ledge 3 up is safe).")]
        [Min(0.5f)] public float floorHeightBand = 3.2f;
        [Tooltip("After a chase ends, it can't notice Ojas again for this long, in seconds.")]
        [Min(0f)] public float chaseCooldown = 1f;

        [Header("Look")]
        [Tooltip("Radius of the blade art, in units (the rolling speed of the art follows it).")]
        [Min(0.1f)] public float radius = 0.62f;
        [Tooltip("Radius of the deadly circle, in units (just inside the teeth tips).")]
        [Min(0.1f)] public float hitRadius = 0.55f;
        [Tooltip("Extra spin while warning (revving in place), in degrees/s.")]
        public float revSpin = 900f;

        [Header("Light Strike (it can't be broken)")]
        [Tooltip("Push Ojas gets when he strikes it: x away from the blade, y up, in units/s.")]
        public Vector2 strikeRecoil = new Vector2(6f, 3.5f);
        [Tooltip("Steering lock after the recoil, in seconds.")]
        [Min(0f)] public float strikeRecoilLock = 0.18f;

        [Header("Sound")]
        [Tooltip("Whine pitch while patrolling and while chasing (it rises as the blade speeds up).")]
        public Vector2 whinePitch = new Vector2(0.9f, 1.45f);
        [Tooltip("The whine fades out beyond this distance from the camera, in units.")]
        [Min(1f)] public float hearingDistance = 13f;
    }
}
