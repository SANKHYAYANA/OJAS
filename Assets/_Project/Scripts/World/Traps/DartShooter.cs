using Ojas.Systems;
using UnityEngine;
using UnityEngine.Pool;

namespace Ojas.World.Traps
{
    /// <summary>
    /// Dart shooter (GDD 6.1): a stone statue in a wall. Every interval its red eye flashes (the warning),
    /// then it fires a dark dart straight ahead. Darts come from a small pool owned by the statue.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DartShooter : MonoBehaviour
    {
        private const int PoolSize = 4;

        [SerializeField] private TrapConfig config;
        [SerializeField] private Dart dartPrefab;
        [Tooltip("Where darts appear. Its right (+X) direction is the firing direction.")]
        [SerializeField] private Transform muzzle;
        [SerializeField] private SpriteRenderer eye;
        [Tooltip("Seconds added to the first cycle, so neighbouring shooters can be out of step.")]
        [SerializeField, Min(0f)] private float timeOffset;

        private ObjectPool<Dart> pool;
        private float timer;
        private bool warning;
        private Vector3 eyeScale;
        private Color eyeColor;

        private void Awake()
        {
            bool valid = true;
            if (config == null) { Debug.LogError($"[DartShooter] '{name}': TrapConfig is not assigned. Disabling.", this); valid = false; }
            if (dartPrefab == null) { Debug.LogError($"[DartShooter] '{name}': Dart prefab is not assigned. Disabling.", this); valid = false; }
            if (muzzle == null) { Debug.LogError($"[DartShooter] '{name}': Muzzle is not assigned. Disabling.", this); valid = false; }
            if (eye == null) Debug.LogError($"[DartShooter] '{name}': Eye is not assigned; there is no warning flash.", this);
            if (!valid) { enabled = false; return; }

            if (eye != null) { eyeScale = eye.transform.localScale; eyeColor = eye.color; SetEye(0f); }
            timer = -timeOffset;

            pool = new ObjectPool<Dart>(CreateDart, OnGetDart, OnReleaseDart, OnDestroyDart, false, PoolSize, PoolSize);
            Dart[] warm = new Dart[PoolSize]; // load-time only
            for (int i = 0; i < PoolSize; i++) warm[i] = pool.Get();
            for (int i = 0; i < PoolSize; i++) pool.Release(warm[i]);
        }

        private Dart CreateDart()
        {
            Dart dart = Instantiate(dartPrefab, transform.parent);
            dart.Bind(pool);
            dart.gameObject.SetActive(false);
            return dart;
        }

        private static void OnGetDart(Dart dart) => dart.gameObject.SetActive(true);
        private static void OnReleaseDart(Dart dart) => dart.gameObject.SetActive(false);
        private static void OnDestroyDart(Dart dart) { if (dart != null) Destroy(dart.gameObject); }

        private void Update()
        {
            timer += Time.deltaTime;
            float fireAt = config.dartInterval;
            float warnAt = fireAt - config.dartWarnTime;

            if (timer >= warnAt && !warning)
            {
                warning = true;
                AudioManager.PlayAt(GameSound.DartWarn, transform.position);
            }
            if (warning)
            {
                float w = Mathf.Clamp01((timer - warnAt) / config.dartWarnTime);
                SetEye(0.5f + 0.5f * Mathf.Abs(Mathf.Sin(w * Mathf.PI * 3f)), 1f + 0.5f * w);
            }
            if (timer >= fireAt)
            {
                timer -= config.dartInterval;
                warning = false;
                SetEye(0f);
                Fire();
            }
        }

        private void Fire()
        {
            if (pool.CountInactive == 0) return; // all darts in flight: skip this shot rather than allocate
            Dart dart = pool.Get();
            dart.Launch(config, muzzle.position, muzzle.right);
            AudioManager.PlayAt(GameSound.DartFire, muzzle.position);
        }

        private void SetEye(float glow, float scale = 1f)
        {
            if (eye == null) return;
            Color c = eyeColor;
            c.a = Mathf.Lerp(0.35f, 1f, glow);
            eye.color = c;
            eye.transform.localScale = eyeScale * scale;
        }

        private void OnDestroy() => pool?.Clear();
    }
}
