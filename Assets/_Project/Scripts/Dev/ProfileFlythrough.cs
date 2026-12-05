#if UNITY_EDITOR
using Ojas.Core;
using Ojas.Player;
using Ojas.Systems;
using Ojas.World;
using Unity.Profiling;
using UnityEngine;

namespace Ojas.Dev
{
    /// <summary>
    /// Editor-only profiling run (not in builds). Added to Ojas in Play mode by a tool: makes hazards ignore him,
    /// takes over the body, and glides Ojas left to right along the highest walkable surface at top speed,
    /// through every real trigger (orbs, Diyas, lanterns, Rahu's eyes, the chase, the Great Diya). Cages are
    /// broken with a Light Strike hit as Ojas passes. Records frame time, GC allocation, draw calls, batches and
    /// live particles with ProfilerRecorder; the report is in <see cref="Report"/> when <see cref="Done"/>.
    /// </summary>
    public sealed class ProfileFlythrough : MonoBehaviour
    {
        private const string AutoKey = "Ojas.ProfileFlythrough.Auto";

        /// <summary>Arms one run that starts by itself on the next Play, from the first frame (no tool call mid-run).</summary>
        public static void ArmForNextPlay() => UnityEditor.SessionState.SetBool(AutoKey, true);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoStart()
        {
            if (!UnityEditor.SessionState.GetBool(AutoKey, false)) return;
            UnityEditor.SessionState.SetBool(AutoKey, false);
            Application.runInBackground = true;
            var ojas = GameObject.Find("Ojas");
            if (ojas != null) ojas.AddComponent<ProfileFlythrough>();
        }

        public float speed = 7f;
        public float endX = 292f;
        public float warmup = 1f;

        public bool Done { get; private set; }
        public string Report { get; private set; } = "";

        private Rigidbody2D rb;
        private ContactFilter2D groundFilter;
        private readonly RaycastHit2D[] hits = new RaycastHit2D[8];
        private SpiritCage[] cages;
        private bool[] cageHit;
        private ParticleSystem[] systems;
        private ProfilerRecorder gcRec, drawRec, batchRec, setPassRec, gcCountRec, playerLoopRec;
        private float worstGameMs, worstGameAt; private double gameMsSum;

        private float t, y;
        private int frames, gcFrames, particleSamples;
        private double sumDt;
        private float worstDt, worstAt;
        private long gcBytesTotal, gcWorst, drawMax, batchMax, setPassMax;
        private long drawSum, batchSum;
        private int particlesMax, particlesSum;
        private float particlesMaxAt, gcWorstAt;
        private float completeAt = -1f;
        private CanvasGroup fade;            // the black overlay: frames under it are not seen by the player
        private float worstVisibleDt, worstVisibleAt;
        private bool started;
        private int over100;
        private Transform hand;
        private float handFront = 2f; // palm to fingertips, read from RahuHandChase
        private bool chaseOn;
        private float chaseTime, gapMin = float.MaxValue, gapMax;
        private int chaseSteps, offScreenSteps;
        private long drawMaxGameplay, batchMaxGameplay; private float drawMaxAt;
        private int particlesMaxGameplay; private float particlesMaxGameplayAt;
        private float worstGameplayDt, worstGameplayAt;
        private const int PlayerLayer = 9, HazardLayer = 11;
        private bool hazardWasIgnored;

        private void Start()
        {
            rb = GetComponent<Rigidbody2D>();
            // Damage stays on (hazards and the chase find Ojas through OjasDamage.Instance); hazards just can't touch him.
            hazardWasIgnored = Physics2D.GetIgnoreLayerCollision(PlayerLayer, HazardLayer);
            Physics2D.IgnoreLayerCollision(PlayerLayer, HazardLayer, true);
            var ctl = GetComponent<OjasController>(); if (ctl != null) ctl.enabled = false;
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.useFullKinematicContacts = true;
            rb.linearVelocity = Vector2.zero;
            groundFilter = new ContactFilter2D { useTriggers = false };
            groundFilter.SetLayerMask(1 << 8); // Ground
            var fadeGo = GameObject.Find("FadeCanvas");
            if (fadeGo != null) fade = fadeGo.GetComponent<CanvasGroup>();
            // Run to just past the Great Diya, wherever the level puts it (292 in Level 1, about 388 in Level 2).
            foreach (var diya in FindObjectsByType<Diya>(FindObjectsSortMode.None))
                if (diya.IsGreat) endX = Mathf.Max(endX, diya.transform.position.x + 6f);
            cages = FindObjectsByType<SpiritCage>(FindObjectsSortMode.None);
            cageHit = new bool[cages.Length];
            systems = FindObjectsByType<ParticleSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            y = rb.position.y;

            gcRec = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            gcCountRec = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocation In Frame Count");
            drawRec = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            batchRec = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
            setPassRec = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            playerLoopRec = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "PlayerLoop");
            GameEvents.LevelCompleted += OnComplete;
            GameEvents.ChaseChanged += OnChase;
            mainCam = Camera.main;
            onBeginCamera = OnBeginCamera;
            UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering += onBeginCamera;
            var handGo = GameObject.Find("RahuHand_Chase");
            if (handGo != null)
            {
                hand = handGo.transform;
                var fo = typeof(Ojas.World.Chase.RahuHandChase).GetField("frontOffset", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                var hc = handGo.GetComponent<Ojas.World.Chase.RahuHandChase>();
                if (fo != null && hc != null) handFront = (float)fo.GetValue(hc);
            }
        }

        private void OnChase(bool on) { chaseOn = on; chaseTime = 0f; }

        private void OnDestroy()
        {
            Physics2D.IgnoreLayerCollision(PlayerLayer, HazardLayer, hazardWasIgnored);
            GameEvents.LevelCompleted -= OnComplete;
            GameEvents.ChaseChanged -= OnChase;
            if (onBeginCamera != null) UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering -= onBeginCamera;
            gcRec.Dispose(); gcCountRec.Dispose(); playerLoopRec.Dispose(); drawRec.Dispose(); batchRec.Dispose(); setPassRec.Dispose();
        }

        private void OnComplete() => completeAt = t;

        private float SurfaceY(float x)
        {
            int n = Physics2D.Raycast(new Vector2(x, 40f), Vector2.down, groundFilter, hits, 80f);
            float best = float.NegativeInfinity;
            for (int i = 0; i < n; i++) if (hits[i].point.y > best) best = hits[i].point.y;
            return float.IsNegativeInfinity(best) ? y - 0.5f : best;
        }

        private void FixedUpdate()
        {
            if (Done) return;
            float dt = Time.fixedDeltaTime;
            Vector2 p = rb.position;
            if (chaseOn && hand != null)
            {
                chaseTime += dt;
                // After the 1.2 s rise: distance from Ojas back to the fingertips (palm + front offset), and whether they are on screen.
                if (chaseTime > 1.3f)
                {
                    float gap = p.x - (hand.position.x + handFront);
                    if (gap < gapMin) gapMin = gap;
                    if (gap > gapMax) gapMax = gap;
                    Camera cam = Camera.main;
                    if (cam != null && hand.position.x + handFront < cam.transform.position.x - cam.orthographicSize * cam.aspect) offScreenSteps++;
                    chaseSteps++;
                }
            }
            if (p.x < endX)
            {
                float x = p.x + speed * dt;
                float target = Mathf.Max(SurfaceY(x), SurfaceY(x + 0.45f), SurfaceY(x - 0.45f)) + 0.5f;
                y = Mathf.MoveTowards(y, target, (target > y ? 14f : 10f) * dt);
                rb.MovePosition(new Vector2(x, y));
                for (int i = 0; i < cages.Length; i++)
                {
                    if (cageHit[i] || cages[i] == null || Mathf.Abs(cages[i].transform.position.x - x) > 1f) continue;
                    cageHit[i] = true;
                    cages[i].TakeHit(new HitInfo(1, HitKind.LightStrike, p, 0f));
                }
            }
        }

        // In the Editor the Game view sometimes draws the camera twice in one frame (a window repaint); a phone never does.
        // Count the main camera's renders per frame, so draw calls are reported per render, and note Editor GCs.
        private Camera mainCam;
        private System.Action<UnityEngine.Rendering.ScriptableRenderContext, Camera> onBeginCamera;
        private int rendersThisFrame, rendersLastFrame = 1, doubleRenderFrames;
        private int gcCount = -1;
        private float worstCleanVisibleDt, worstCleanVisibleAt, worstDirtyVisibleDt, worstDirtyVisibleAt;
        private long rawDrawMax;
        private long lastGoodDraws;
        private int emptyCounterFrames, emptyCounterTotal, mergedCounterFrames, drawFrames;

        private void OnBeginCamera(UnityEngine.Rendering.ScriptableRenderContext ctx, Camera cam) { if (cam == mainCam) rendersThisFrame++; }

        private void Update()
        {
            if (Done) return;
            float dt = Time.unscaledDeltaTime;
            t += dt;
            rendersLastFrame = Mathf.Max(1, rendersThisFrame);
            rendersThisFrame = 0;
            int gcNow = System.GC.CollectionCount(0);
            bool gcHappened = gcCount >= 0 && gcNow != gcCount;
            gcCount = gcNow;
            // From the first frame: what the player can actually see (not hidden under the black start fade).
            if (fade == null || fade.alpha < 0.99f)
            {
                if (dt > worstVisibleDt) { worstVisibleDt = dt; worstVisibleAt = rb.position.x; }
                bool editorNoise = gcHappened || rendersLastFrame > 1;
                if (editorNoise && dt > worstDirtyVisibleDt) { worstDirtyVisibleDt = dt; worstDirtyVisibleAt = rb.position.x; }
                if (!editorNoise && dt > worstCleanVisibleDt) { worstCleanVisibleDt = dt; worstCleanVisibleAt = rb.position.x; }
            }
            if (t < warmup) return;
            if (!started) { started = true; return; } // skip the frame that crossed the warm-up (it holds the load time)

            frames++;
            sumDt += dt;
            // The game's own work this frame (scripts, physics, animation, rendering setup), without the Editor's work.
            float gameMs = playerLoopRec.LastValue * 1e-6f;
            gameMsSum += gameMs;
            if (completeAt < 0f && gameMs > worstGameMs) { worstGameMs = gameMs; worstGameAt = rb.position.x; }
            if (dt > worstDt) { worstDt = dt; worstAt = rb.position.x; }
            long gc = gcRec.LastValue;
            gcBytesTotal += gc;
            if (gc > 0) gcFrames++;
            if (gc > gcWorst) { gcWorst = gc; gcWorstAt = rb.position.x; }
            long rawD = drawRec.LastValue;
            if (rawD > rawDrawMax) rawDrawMax = rawD;
            if (rendersLastFrame > 1) doubleRenderFrames++;
            long rawB = batchRec.LastValue;
            // In the Editor the render counters sometimes arrive late: a frame reads 0, and a later frame carries two
            // frames' worth (e.g. 71, 0, 0, 142, 71), with one camera render per frame. Skip the empty reads and split
            // the merged one back into per-frame values, so it is not reported as a 140+ draw-call frame.
            if (rawD <= 0)
            {
                emptyCounterFrames++;
                emptyCounterTotal++;
                if (completeAt > 0f && t > completeAt + 4f) Finish();
                return;
            }
            long split = rendersLastFrame;
            if (emptyCounterFrames > 0 && lastGoodDraws > 0 && rawD > lastGoodDraws * 3 / 2)
            {
                split = System.Math.Max(split, (long)Mathf.Clamp(Mathf.RoundToInt(rawD / (float)lastGoodDraws), 1, emptyCounterFrames + 1));
                mergedCounterFrames++;
            }
            emptyCounterFrames = 0;
            long d = rawD / split, b = rawB / split;
            lastGoodDraws = d;
            drawFrames++;
            drawSum += d; batchSum += b;
            if (d > drawMax) drawMax = d;
            if (d > 100)
            {
                over100++;
                int bucket = Mathf.Clamp(Mathf.FloorToInt(rb.position.x / 10f), 0, overBuckets.Length - 1);
                overBuckets[bucket]++;
            }
            bool gameplay = completeAt < 0f;
            if (gameplay && d > drawMaxGameplay) { drawMaxGameplay = d; drawMaxAt = rb.position.x; }
            if (gameplay && b > batchMaxGameplay) batchMaxGameplay = b;
            if (gameplay && dt > worstGameplayDt) { worstGameplayDt = dt; worstGameplayAt = rb.position.x; }
            if (b > batchMax) batchMax = b;
            if (setPassRec.LastValue / split > setPassMax) setPassMax = setPassRec.LastValue / split;

            if ((frames & 7) == 0)
            {
                int live = 0;
                for (int i = 0; i < systems.Length; i++) if (systems[i] != null) live += systems[i].particleCount;
                particleSamples++;
                particlesSum += live;
                if (live > particlesMax) { particlesMax = live; particlesMaxAt = rb.position.x; }
                if (completeAt < 0f && live > particlesMaxGameplay) { particlesMaxGameplay = live; particlesMaxGameplayAt = rb.position.x; }
            }

            if (completeAt > 0f && t > completeAt + 4f) Finish();
        }

        // Frames over 100 draw calls, per 10 units of x (where the busy spots are).
        private readonly int[] overBuckets = new int[60];

        private void Finish()
        {
            Done = true;
            var where = new System.Text.StringBuilder();
            for (int i = 0; i < overBuckets.Length; i++) if (overBuckets[i] > 0) where.Append(" x").Append(i * 10).Append(":").Append(overBuckets[i]);
            Debug.Log("[ProfileFlythrough] Over-100 frames by x:" + where);
            Report = string.Format(
                "Run: {0:F1} s measured ({1} frames, after {2:F1} s warm-up)\n" +
                "FPS avg {3:F1}; worst frame {4:F1} ms (at x {5:F0})\n" +
                "GC: {6} frames of {1} allocated; total {7} B; worst frame {8} B (at x {9:F0})\n" +
                "Draw calls avg {10:F0}, max {11}; batches avg {12:F0}, max {13}; SetPass max {14}\n" +
                "Particles avg {15:F0}, max {16} (at x {17:F0}); systems in scene {18}\n" +
                "Level complete at {19:F1} s\n" +
                "Gameplay only (before the Great Diya): worst frame {20:F1} ms (at x {21:F0}); draw calls max {22} (at x {23:F0}); batches max {24}; particles max {25} (at x {26:F0})\n" +
                "Worst frame while the screen is visible (not under the black fade): {27:F1} ms (at x {28:F0}); frames over 100 draw calls: {29}\n" +
                "Chase: fingertips {30:F1} to {31:F1} units behind Ojas; off screen in {32} of {33} physics steps\n" +
                "Draw calls are per camera render. Editor double renders: {34} frames (raw per-frame max {35}). Worst visible frame without Editor GC or double render: {36:F1} ms (at x {37:F0}); worst with one: {38:F1} ms (at x {39:F0})\n" +
                "Game work per frame (PlayerLoop, without the Editor): avg {40:F2} ms, worst during gameplay {41:F1} ms (at x {42:F0})",
                sumDt, frames, warmup, frames / sumDt, worstDt * 1000f, worstAt,
                gcFrames, gcBytesTotal, gcWorst, gcWorstAt,
                drawFrames > 0 ? (double)drawSum / drawFrames : 0, drawMax, drawFrames > 0 ? (double)batchSum / drawFrames : 0, batchMax, setPassMax,
                particleSamples > 0 ? (double)particlesSum / particleSamples : 0, particlesMax, particlesMaxAt, systems.Length,
                completeAt, worstGameplayDt * 1000f, worstGameplayAt, drawMaxGameplay, drawMaxAt, batchMaxGameplay, particlesMaxGameplay, particlesMaxGameplayAt, worstVisibleDt * 1000f, worstVisibleAt, over100, gapMin, gapMax, offScreenSteps, chaseSteps,
                doubleRenderFrames, rawDrawMax, worstCleanVisibleDt * 1000f, worstCleanVisibleAt, worstDirtyVisibleDt * 1000f, worstDirtyVisibleAt,
                frames > 0 ? gameMsSum / frames : 0, worstGameMs, worstGameAt);
            Report += string.Format("\nRender counters (Editor): {0} empty reads skipped, {1} late merged reads split back into per-frame values", emptyCounterTotal, mergedCounterFrames);
            Debug.Log("[ProfileFlythrough]\n" + Report);
        }
    }
}
#endif
