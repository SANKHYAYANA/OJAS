using Ojas.Player;
using Ojas.Systems;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ojas.World.Visual
{
    /// <summary>
    /// Rahu's huge eyes in the far storm clouds (GDD 10.6). Open slowly, follow Ojas, then close and fade,
    /// with a low rumble. Purely atmospheric; played by RahuEyesMoment triggers.
    ///
    /// Framing: when a moment starts, the pair is placed relative to the camera view (upper third, slightly
    /// ahead of Ojas) and scaled so the eyes and their glow fit any aspect ratio (16:9 to 21:9, Free Aspect).
    /// While open it drifts with strong parallax (it moves only a little against the camera) and is clamped so
    /// it never leaves the frame. Positioned just before the camera renders, after Cinemachine has moved it.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RahuEyes : MonoBehaviour
    {
        private enum Phase { Hidden, Opening, Watching, Closing }

        [Header("Parts")]
        [Tooltip("Each eye (lid opening is its Y scale).")]
        [SerializeField] private SpriteRenderer[] eyes = System.Array.Empty<SpriteRenderer>();
        [Tooltip("Each eye's pupil (moves toward Ojas).")]
        [SerializeField] private Transform[] pupils = System.Array.Empty<Transform>();
        [SerializeField] private SpriteRenderer[] pupilRenderers = System.Array.Empty<SpriteRenderer>();
        [Tooltip("Additive outer glows (children of the eyes, so they open with the lids).")]
        [SerializeField] private SpriteRenderer[] glowRenderers = System.Array.Empty<SpriteRenderer>();
        [Tooltip("Dark storm-cloud mass behind the eyes.")]
        [SerializeField] private SpriteRenderer[] cloudRenderers = System.Array.Empty<SpriteRenderer>();

        [Header("Timing")]
        [SerializeField, Min(0.1f)] private float openTime = 1.5f;
        [SerializeField, Min(0.1f)] private float watchTime = 2f;
        [SerializeField, Min(0.1f)] private float closeTime = 1.5f;

        [Header("Look")]
        [SerializeField, Range(0f, 1f)] private float maxAlpha = 0.85f;
        [SerializeField, Range(0f, 1f)] private float glowAlpha = 0.5f;
        [SerializeField, Range(0f, 1f)] private float cloudAlpha = 0.9f;
        [SerializeField, Min(0f)] private float pupilTravel = 0.18f;

        [Header("Framing (relative to the camera view)")]
        [Tooltip("Largest scale of the pair (on wide screens).")]
        [SerializeField, Min(0.05f)] private float baseScale = 0.7f;
        [Tooltip("The eyes + glow may use at most this fraction of the view width.")]
        [SerializeField, Range(0.2f, 0.9f)] private float maxViewWidth = 0.55f;
        [Tooltip("... and at most this fraction of the view height.")]
        [SerializeField, Range(0.1f, 0.6f)] private float maxViewHeight = 0.36f;
        [Tooltip("Vertical centre of the pair, as a fraction of the view height (0 = bottom, 1 = top).")]
        [SerializeField, Range(0.5f, 0.95f)] private float verticalCenter = 0.78f;
        [Tooltip("Gap kept above the glow, as a fraction of the view height.")]
        [SerializeField, Range(0f, 0.2f)] private float topMargin = 0.06f;
        [Tooltip("Gap kept at the left and right, as a fraction of the view width.")]
        [SerializeField, Range(0f, 0.2f)] private float sideMargin = 0.04f;
        [Tooltip("Units ahead of the screen centre, in Ojas's movement direction.")]
        [SerializeField] private float lead = 1.5f;
        [Tooltip("How much of the camera's movement shows on the eyes (small = far away).")]
        [SerializeField, Range(0f, 0.5f)] private float parallax = 0.08f;

        private Phase phase;
        private float timer;
        private Vector3[] eyeScales;
        private Vector3[] pupilHomes;
        private Camera targetCamera;
        private Vector2 halfExtents;     // eyes + glows, root space at scale 1
        private Vector2 anchorOffset;    // from the camera centre when the moment started
        private Vector3 cameraAtOpen;
        private float scale;
        private bool initialised;

        public bool IsPlaying => phase != Phase.Hidden;

        private void Awake()
        {
            if (eyes.Length == 0) { Debug.LogError($"[RahuEyes] '{name}': No eyes assigned. Disabling.", this); enabled = false; return; }
            targetCamera = Camera.main;
            if (targetCamera == null) Debug.LogError($"[RahuEyes] '{name}': No Main Camera; the eyes can't be framed.", this);
            Init();
            Apply(0f, 0f);
        }

        private void Init()
        {
            if (initialised) return;
            initialised = true;
            eyeScales = new Vector3[eyes.Length];
            for (int i = 0; i < eyes.Length; i++) if (eyes[i] != null) eyeScales[i] = eyes[i].transform.localScale;
            pupilHomes = new Vector3[pupils.Length];
            for (int i = 0; i < pupils.Length; i++) if (pupils[i] != null) pupilHomes[i] = pupils[i].localPosition;
            halfExtents = MeasureHalfExtents();
        }

        private void OnEnable() => RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
        private void OnDisable() => RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;

        /// <summary>Starts one opening. Ignored if already playing.</summary>
        public void Play()
        {
            if (!enabled || phase != Phase.Hidden || targetCamera == null) return;
            BeginFraming();
            phase = Phase.Opening;
            timer = 0f;
            AudioManager.Play(GameSound.RahuRumble);
        }

        private void Update()
        {
            if (phase == Phase.Hidden) return;
            timer += Time.deltaTime;
            float open, alpha;
            switch (phase)
            {
                case Phase.Opening:
                    float t = Mathf.Clamp01(timer / openTime);
                    open = t * t * (3f - 2f * t);
                    alpha = open;
                    if (t >= 1f) { phase = Phase.Watching; timer = 0f; }
                    break;
                case Phase.Watching:
                    open = 1f;
                    alpha = 1f;
                    if (timer >= watchTime) { phase = Phase.Closing; timer = 0f; }
                    break;
                default:
                    float c = Mathf.Clamp01(timer / closeTime);
                    open = 1f - c * c;
                    alpha = 1f - c;
                    if (c >= 1f) { phase = Phase.Hidden; open = 0f; alpha = 0f; }
                    break;
            }
            Apply(open, alpha);
            LookAtOjas();
        }

        // ------------------------------------------------------------------ framing
        private void BeginFraming()
        {
            float viewH = targetCamera.orthographicSize * 2f;
            float viewW = viewH * targetCamera.aspect;
            scale = Mathf.Min(baseScale,
                viewW * maxViewWidth / Mathf.Max(0.01f, halfExtents.x * 2f),
                viewH * maxViewHeight / Mathf.Max(0.01f, halfExtents.y * 2f));
            transform.localScale = new Vector3(scale, scale, 1f);

            float facing = 0f;
            OjasDamage player = OjasDamage.Instance;
            if (player != null && Mathf.Abs(player.Velocity.x) > 0.1f) facing = Mathf.Sign(player.Velocity.x);
            anchorOffset = new Vector2(lead * facing, viewH * (verticalCenter - 0.5f));
            cameraAtOpen = targetCamera.transform.position;
            Place(cameraAtOpen);
        }

        private void OnBeginCameraRendering(ScriptableRenderContext context, Camera rendering)
        {
            if (phase == Phase.Hidden || rendering != targetCamera) return;
            Place(rendering.transform.position);
        }

        /// <summary>Puts the pair in the view: anchor minus a small share of camera motion, clamped inside the frame.</summary>
        private void Place(Vector3 cam)
        {
            float viewH = targetCamera.orthographicSize * 2f;
            float viewW = viewH * targetCamera.aspect;
            Vector2 offset = anchorOffset - new Vector2(cam.x - cameraAtOpen.x, cam.y - cameraAtOpen.y) * parallax;
            float maxX = Mathf.Max(0f, viewW * (0.5f - sideMargin) - halfExtents.x * scale);
            float maxY = viewH * (0.5f - topMargin) - halfExtents.y * scale;
            float minY = Mathf.Min(maxY, 0f);
            offset.x = Mathf.Clamp(offset.x, -maxX, maxX);
            offset.y = Mathf.Clamp(offset.y, minY, maxY);
            transform.position = new Vector3(cam.x + offset.x, cam.y + offset.y, transform.position.z);
        }

        /// <summary>Half size of the eyes and glows in root space at scale 1, lids fully open.</summary>
        private Vector2 MeasureHalfExtents()
        {
            float maxX = 0f, maxY = 0f;
            Matrix4x4 toRoot = transform.worldToLocalMatrix;
            for (int pass = 0; pass < 2; pass++)
            {
                SpriteRenderer[] set = pass == 0 ? eyes : glowRenderers;
                for (int i = 0; i < set.Length; i++)
                {
                    SpriteRenderer r = set[i];
                    if (r == null || r.sprite == null) continue;
                    Bounds b = r.sprite.bounds;
                    for (int k = 0; k < 4; k++)
                    {
                        Vector3 corner = new Vector3(k % 2 == 0 ? b.min.x : b.max.x, k < 2 ? b.min.y : b.max.y, 0f);
                        Vector3 p = toRoot.MultiplyPoint3x4(r.transform.TransformPoint(corner)); // root local = scale 1
                        maxX = Mathf.Max(maxX, Mathf.Abs(p.x));
                        maxY = Mathf.Max(maxY, Mathf.Abs(p.y));
                    }
                }
            }
            return new Vector2(maxX, maxY);
        }

        // ------------------------------------------------------------------ look
        private void Apply(float open, float alpha)
        {
            for (int i = 0; i < eyes.Length; i++)
            {
                SpriteRenderer eye = eyes[i];
                if (eye == null) continue;
                Vector3 s = eyeScales[i];
                eye.transform.localScale = new Vector3(s.x, s.y * Mathf.Max(0.02f, open), s.z);
                SetAlpha(eye, maxAlpha * alpha);
            }
            for (int i = 0; i < pupilRenderers.Length; i++) SetAlpha(pupilRenderers[i], maxAlpha * alpha);
            for (int i = 0; i < glowRenderers.Length; i++) SetAlpha(glowRenderers[i], glowAlpha * alpha);
            // The storm gathers a little before the eyes open and lingers as they close.
            float cloud = Mathf.Clamp01(alpha * 1.6f);
            for (int i = 0; i < cloudRenderers.Length; i++) SetAlpha(cloudRenderers[i], cloudAlpha * cloud);
        }

        private static void SetAlpha(SpriteRenderer r, float a)
        {
            if (r == null) return;
            Color c = r.color;
            c.a = a;
            r.color = c;
            r.enabled = a > 0.001f;
        }

        // Pupils slide toward Ojas's direction on screen: slow and heavy.
        private void LookAtOjas()
        {
            OjasDamage player = OjasDamage.Instance;
            if (player == null) return;
            for (int i = 0; i < pupils.Length; i++)
            {
                Transform p = pupils[i];
                if (p == null) continue;
                Vector3 toPlayer = player.transform.position - p.position;
                toPlayer.z = 0f;
                Vector3 target = pupilHomes[i] + toPlayer.normalized * pupilTravel;
                p.localPosition = Vector3.Lerp(p.localPosition, target, 1f - Mathf.Exp(-2f * Time.deltaTime));
            }
        }

#if UNITY_EDITOR
        /// <summary>Editor only: shows the pair fully open, framed for the given camera (for screenshots).</summary>
        public void EditorPreviewOpen(Camera cam)
        {
            targetCamera = cam;
            initialised = false;
            Init();
            BeginFraming();
            Apply(1f, 1f);
        }

        /// <summary>Editor only: hides the pair again.</summary>
        public void EditorPreviewHide() => Apply(1f, 0f); // lids left at full scale so the scene isn't changed
#endif
    }
}
