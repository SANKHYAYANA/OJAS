# OJAS — Project Rules for Claude

## About the game
- OJAS: 2D level-based action platformer (Red Ball + Sqube Darkness style).
- Story: Rahu swallowed the Sun; God sends Ojas, a divine orb of light, to restore light.
- Art style: black-and-white silhouettes, golden light, color returns when Diyas are lit.
- Engine: Unity 6.3 LTS, URP 2D Renderer. Target: Android first. Main target: 4 GB RAM phones (Medium quality); 3 GB and below run on Low.
- The full Game Design Document is at Docs/GDD.md. Read the relevant section before building any feature, and follow its values (section 5 mechanics, section 6 obstacles/enemies, section 7 levels, section 12 technical design). If a request conflicts with the GDD, ask before changing it.

## Performance targets (never break these)
- High quality (6 GB+ RAM): full effects, 60 FPS.
- Medium quality (default, 4 GB RAM): rich but optimized effects, bloom on, 60 FPS target, never below 45 FPS.
- Low quality (3 GB RAM and below): reduced particles, no post-processing, 30 FPS, must never crash.
- Total memory under 350 MB at runtime.
- APK/AAB download size under 80 MB.
- Level load time under 2 seconds.
- Draw calls under 100 per frame; avoid more than 4 active 2D lights on screen.

## Code rules
- No allocations in Update/FixedUpdate/LateUpdate: no `new`, no LINQ, no string concatenation, no `GetComponent`, no `Find`, no lambdas that capture.
- Cache all component references in Awake.
- Use object pooling (UnityEngine.Pool.ObjectPool) for: particles, enemies, projectiles, light fragments, collectibles, audio sources. Never Instantiate/Destroy during gameplay.
- Use `CompareTag()` instead of `tag ==`.
- Use non-alloc physics queries (OverlapCircleNonAlloc / Physics2D with ContactFilter2D and pre-allocated arrays).
- Use events/C# actions for communication instead of polling every frame.
- Avoid `Coroutine` spam; prefer timers or a single manager where possible. Cache `WaitForSeconds` objects.
- Every script must null-check serialized references in Awake and log a clear error (not crash) if something is missing.
- Unsubscribe from every event in OnDisable/OnDestroy.
- No `Resources.Load` for large assets; use Addressables for level content if the project grows.
- Keep scripts small and single-purpose (one obstacle type = one script).

## Stability rules
- Wrap save/load in try/catch; if save data is corrupt, back it up and start fresh instead of crashing.
- Save progress with atomic writes (write to temp file, then replace).
- Handle app pause/focus loss (OnApplicationPause): save progress, pause game.
- Handle low-memory warnings (Application.lowMemory): clear pools and unused assets.
- Never let an exception in one object stop the game loop; fail safely and log.
- Ads/analytics must be behind interfaces and must never block or crash gameplay if offline.

## Art and asset rules
- Sprites: use Sprite Atlases; max texture size 1024 for most sprites, 2048 only for backgrounds.
- Texture compression: ASTC on Android. Disable Read/Write. Disable mipmaps for UI/2D sprites.
- Audio: music = Streaming + Vorbis; short SFX = Decompress On Load + ADPCM; force mono for SFX.
- Particles: max ~50 particles per system on mobile, max particles capped, no collision modules unless needed, use pooled systems.
- Shaders: keep shaders simple (Shader Graph, unlit/sprite-lit). No heavy per-pixel loops. Grayscale-to-color effect via one shader parameter, not per-object scripts.
- Post-processing: only Bloom + Vignette on mobile; provide a "Low Quality" toggle that disables them.

## Animation quality and performance rules (all new animations and UI)
Quality:
- Smooth, polished motion with easing curves (ease-in/out, overshoot, squash and stretch); nothing linear unless intended.
- Secondary motion where it fits (trailing tails, swaying chains, lingering smoke).
- Responsive timing: feedback within 1 frame of a hit (flash, hit-stop 0.04-0.06 s).
- Match the art style: glowing gold on black silhouettes, red only for Rahu's energy.
Performance (target: 60 FPS on 4 GB RAM phones, Medium quality):
- Animate with code (transforms, tweens, shader parameters) or Unity Timeline; avoid the Animator on simple objects.
- No allocations during animations or gameplay: no new, no LINQ, no string building, no per-frame GetComponent; cache and reuse.
- All particles pooled and scaled down on Low quality.
- Disable animation updates for off-screen objects (and switch Update off when an animation is idle).
- Sprite atlases for all new sprites (draw calls under 100).
- After building, profile one run through the level in the Editor Profiler and report: average FPS, worst frame time, GC allocations per frame (must be 0 during gameplay), draw calls, and particle count at the busiest moment.

## Level structure
- Each level is one run that ends with a Great Diya and the Results screen. No sections. 3 spirit cages per level.
- Levels grow from about 2 minutes (Level 1) to 3-4 minutes, with a checkpoint Diya every 35-45 s.
- Layouts live in Docs/Levels/LevelNN_Name_Layout.txt. Run the builder preflight (OJAS/Build/Preflight Check) before rebuilding a level; the level builder also runs it and stops on errors.

## Quality settings
- Provide Low / Medium / High quality presets: auto-pick Low at 3 GB RAM or less, Medium above 3 GB, High at 6 GB+.
- Every particle effect takes its counts from config and scales them by the quality level.
- Target frame rate set explicitly (Application.targetFrameRate = 60).
- Use IL2CPP + ARM64 for release builds; enable code stripping (Medium).

## Polish rules
- Every player action must have feedback: sound + particle or animation (jump, land, stomp, collect, hit, die).
- Use easing (smooth curves) for all UI and camera movement; no instant snaps.
- Camera: smooth follow with look-ahead; small screen shake on hits (with an option to disable).
- Respawn at last Diya must be fast (under 1 second) with no loading screen.

## Before finishing any task
1. Check the Unity console for errors and warnings and fix them.
2. Make sure new objects that spawn repeatedly are pooled.
3. Make sure nothing allocates every frame.
4. Briefly list what was changed and anything I need to test by hand.
