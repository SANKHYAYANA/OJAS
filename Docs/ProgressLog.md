# OJAS — Progress Log

Newest first. One entry per work session: what changed, what to test by hand, open questions.

## 2026-12-04 — Part 1 of 3 finished: performance fixes, chase tuning, chase music, start fade, 10-level plan

Part 1 is complete: Level 1, the Results screen, the quality rules, the 10-level plan (approved) and profiling.

**Fixes:**
- **GC: pooled objects.** `QualityScaledParticles`, `EnemyBase` and `SpitOrb` now subscribe to their events once (Awake) and unsubscribe in OnDestroy. Their handlers ignore the event while the object is disabled. Every `+=` or `-=` on a C# event allocates, so subscribing in OnEnable/OnDisable allocated each time a pooled object switched on or off (9.2 KB per run). `ShadowSpitter`'s OnDestroy now calls the base one.
- **GC: orb pickup.** Traced with temporary profiler markers. It was not per pickup: `SoundLibrary` built its sound lookup on the first sound played (about 4 KB once, boxing the enum values). In the fly-through, the first sound is the first orb, so it averaged out to "470 B per orb". The lookup is now built in `AudioManager.Awake` (`SoundLibrary.Prepare`). The orb-sparkle pool prewarm went from 3 to 5.
- The "Level complete" log is now editor and development builds only.
- **Draw calls.** The Frame Debugger showed the peak was Bloom, not sprites: 6 blur iterations at half resolution cost about 94 draw calls and 63 SetPass calls. A frame at Diya 1 had 163 draw calls with Bloom and 69 without. Bloom now uses 4 iterations at quarter resolution on Medium, and 5 at half resolution on High, set by `QualityManager` from new `VfxConfig` fields. The same frame is now 58. No Sprite Atlas was needed for this; sprites were not the problem.
- **Chase (Level 1).** It has its own `ChaseConfig_Level01`, written by the builder: the hand starts 5 behind, chases at 5.7 units/s, and catches up at 7.8 units/s when more than 6.5 units behind. The camera keeps more room behind (screen X -0.1). The hand now moves forward while it rises, so it surfaces close behind Ojas. The old `speedScale` field is removed.
- **Chase music.** `AudioManager` listens to `ChaseChanged` and crossfades between the level layers and the boss track over 0.5 s (equal power), then back when the chase ends. A third music source was added, and SFX voices dropped from 13 to 12, so the total stays at 16.
- **Start fade-in.** The screen starts black. `RespawnController` holds it until 6 smooth frames (under 50 ms) in a row, or at most 1.5 s, then eases it in over 0.6 s. Input waits for the fade. Values are in `WorldConfig` (Level start).
- **10-level plan.** Paths of Glow (Light Platforms) is Level 3. The old Sections 3, 4 and 5 become Levels 4, 5 and 6, and the Guardian moves to Level 7. Layout files were renamed (Level04_BrokenBridge, Level05_TempleGate, Level06_Escape) with their headers. GDD updated: 7.2, 7.3, first-level columns (3, 6.1, 6.2), story beat, 6.3, music table and 5.14. From Level 3 on, every level reuses Light Platforms at least once.
- **Shards.** Level 1 has none; the spirit rating (part 2) takes their place.

**Profiling (Editor, Medium, fly-through at top speed, no tool calls during the run; 44.3 s, 2,635 frames):**

| | Before | Now |
| --- | --- | --- |
| FPS average | 58.0 | **59.5** |
| Worst frame the player can see | 1,437 ms (frozen start) | **27 ms** (the start hitch, 327 ms, is fully under the black fade) |
| Draw calls, gameplay max | 176 | **91** (x 110, Diya 1); overall max 96; 0 frames over 100 |
| Batches / SetPass max | 168 / 98 | 94 / 70 |
| Particles, gameplay max | 279 | 276 (x 230); overall max 353 (Great Diya) |
| Chase: hand fingertips behind Ojas | about 12, off screen | **6.6 to 6.8**, on screen in every step |

GC in PlayerLoop during gameplay: no game script allocates per frame. What is left:
- CinemachineBrain's `OnGUI`, which is editor-only (about 92% of the total).
- The test harness.
- One-offs from URP's Light2D when a Diya light switches on.
- The Results screen build after the level ends.
- The "Level complete" log, which the editor still runs.

`QualityScaledParticles` and `LightOrb` no longer appear.

**Profiling tools:**
- `ProfileFlythrough.ArmForNextPlay()` and `PlayerLoopGcProbe.ArmForNextPlay()` start a run by themselves on the next Play, so no tool call stalls the run.
- The report adds the worst frame visible to the player (not under the fade), frames over 100 draw calls, and the chase gap.

**To test by hand:**
1. Start Level 1: the screen fades in from black (about 0.6 s) with no frozen frame, and Ojas can't move until the fade starts.
2. Pass Diya 2: the hand rises close behind Ojas and stays on screen. The music crossfades to the boss track, then back when the Great Diya burns the hand away. Die during the chase once: the music returns to the level layers.
3. Bloom on Medium: check the Diya glow still looks rich (4 iterations, quarter resolution). If it's too tight, raise `mediumBloomIterations` in VfxConfig (each step costs about 15 draw calls).
4. Pooled enemies and effects still reset on respawn (enemies back at their spawn, spit orbs cleared).

**Open:**
- Shards in Levels 2 to 10: the GDD still lists 3 per level (and World 2 unlock by shards). Confirm whether "no Surya Shards" means the whole game.
- `Assets/Scenes/SampleScene.unity` is still first in Build Settings.
- Device check of the level start and frame rate on a 4 GB phone.

## 2026-12-04 — Part 1 of 3: levels without sections; Level 1 "First Light" (first session, interrupted; finished in the entry above)

Stopped on request before the profiling pass and the final checks were finished. Committed as "WIP: Level 1 part 1 (interrupted)".

**Status:**
- Done and checked in Unity (compiled, no console errors): the layout split, the Level 1 chase, Great Diya ending, 3 cages and hints, the Results screen, the builder preflight, the scene GUID fix, the GDD and CLAUDE.md updates. Level 1 was rebuilt with the preflight passing (0 errors, 0 warnings). A scripted run reached the Great Diya: the hand rose and chased, the hand burned away, and the Results screen showed correct values.
- Edited after the last successful compile, NOT compile-checked (Unity stopped responding): the cached-delegate GC fixes in `QualityScaledParticles`, `EnemyBase` and `SpitOrb`, and the gameplay-only stats added to `ProfileFlythrough`. Open Unity and check the Console first.
- **Quality setting left forced to Medium:** the profiling runs set the saved quality choice to Medium (PlayerPrefs). Reset it to auto with `QualityManager.SetChoice(null)` (or the Settings quality option) if you were relying on auto-detect.

**Left to do:**
1. Check the scripts compile (see above), then do one clean profiling run of Level 1 at Medium with no tool calls during it. Use `ProfileFlythrough` plus `PlayerLoopGcProbe` (Scripts/Editor/Dev): call `PlayerLoopGcProbe.Start()` after entering Play mode, add the fly-through to Ojas, and call `PlayerLoopGcProbe.Stop()` once it reports Done. Report average FPS, worst frame, GC per frame, draw calls and peak particles.
2. Find the draw-call peak: max 186 at x 38 against an average of 61. It may be a double render after an editor stall. The static scene there is only about 38 renderers / 21 batch breaks. If it's real, add Sprite Atlases (none exist yet).
3. Chase tuning: at top speed the hand settles at its catch-up distance (12 units). That is off-screen with the chase framing (about 7 units visible behind Ojas). Options: a per-level catch-up distance (for example 6 to 8 in Level 1), or full speed in Level 1. Needs your call.
4. Chase music: nothing listens to `ChaseChanged` yet (GDD 5.14 boss-track crossfade).
5. Your hand test (list below) and the 10-level plan approval.

**Resumed (same day):** the scripts compile (the 3 GC fixes and the fly-through changes are loaded) and the console is clean. The quality choice is reset to auto.

**Clean profiling run (Editor, Medium, fly-through at top speed, no tool calls during the run, 45.7 s, 2,651 frames):**
- FPS average **58.0**. The worst frame was 1,437 ms at x 2: one hitch at the very start, with 5 MB allocated in the same frame (pool prewarm, first-call JIT and the Profiler starting up). It's not in gameplay, but it was measured in the Editor; check the level start on a device.
- GC in PlayerLoop (the game only): it allocates every frame, but about 91% is CinemachineBrain's editor-only `OnGUI` and about 5% is the test harness. Game code still allocating:
  - `LightOrb.OnTriggerEnter2D` is about 470 B per pickup (5.2 KB over 11 orbs). Not traced yet. Likely suspects: the OrbSparkle pool growing past its prewarm of 3 when orbs are picked up quickly in a row, or first-call JIT.
  - `QualityScaledParticles.OnDisable` is still 9.2 KB, even with the cached delegate. Removing a handler from a C# event rebuilds the subscriber list, which allocates on every unsubscribe. In this run it happens under activation (pool prewarm at load); not confirmed for gameplay toggles. Proper fix: subscribe once in Awake, unsubscribe in OnDestroy, and apply the quality in OnEnable. The same applies to EnemyBase and SpitOrb.
  - One-off: the Results screen canvas build (25 KB, after the level ends), URP's Light2D, and the "Level complete" log.
- Draw calls average **61**, max **176** (gameplay, at x 113 = Diya 1 lighting: colour wave, ring, flame light). Batches max 168, SetPass max 98. The peak is real, so it's not a double render. Over budget (100) at peak moments only; the fix is Sprite Atlases plus cheaper Diya-lighting effects.
- Particles average 195, gameplay max **279** (x 230, Diya 2), overall max **356** when the Great Diya lights.

**Earlier profiling (polluted by my tool calls, kept for reference):**
- FPS average 46.5 to 51 in the Editor; the Game view was unfocused and my tool calls stalled frames. Worst frames (1.6 s and 3.0 s) were caused by my own script saves and polls, not the game.
- GC inside PlayerLoop: about 98% is CinemachineBrain's `OnGUI`, which is editor-only (`#if UNITY_EDITOR` in the package), and about 34 B/frame is the test harness. Real game finding: pooled objects that subscribe in OnEnable with a method group allocate a delegate each time. Fixed in QualityScaledParticles, EnemyBase and SpitOrb (not yet compile-checked). Other allocations are one-off: Mono JIT on first calls (not on IL2CPP), the Results canvas build-up, and the URP Light2D OnEnable when a Diya lights.
- Draw calls: average 61, gameplay max 186 (at x 38, see Left to do 2).
- Particles: average about 192; gameplay max 273 (around Diya 2, x 230); overall max 356 when the Great Diya lights (colour wave, Diya ring and hand burn together). 178 particle systems in the scene.
- The fly-through follows the highest walkable surface, so it collects only 11 of the 33 orbs.

**Also fixed this session:** the builder used to delete and recopy the scene, which gave it a new GUID on every rebuild and left the Build Settings entry stale. It now overwrites the file in place and refreshes the Build Settings entry. Note: `Assets/Scenes/SampleScene.unity` is first in Build Settings (it was already there), so a player build would start there.

**Design change:** levels no longer have sections. Each level is one short run (about 1.5 to 2.5 minutes for a first-time player) with 2 checkpoint Diyas, a Great Diya at the end and a Results screen. 3 spirit cages per level (was 5).

**Level 1 "First Light" (built):**
- The old Section 1 (x 0 to 232) is now the first two thirds of Level 1. Diya 1a/1b are now Diya 1 and Diya 2.
- New ending (x 232 to 296): a gentle Rahu's Shadow Chase (about 7 s at top speed). Flat ground, one-unit steps, one 3-unit hop with a floor 1 below, no hazards. The hand moves at 90% of its normal speed (new per-level `speedScale` on RahuHandChase). Lighting the Great Diya at x 286 burns the hand away.
- The "Section 2 coming soon" gate is gone. A dark temple silhouette stands behind the Great Diya and an invisible wall ends the level at the camera edge.
- 3 spirit cages: cage 1 in the sunken lane (existing), cage 2 at the end of the optional high route over the alley, cage 3 on a new balcony 3 above the middle roof. The rooftop lantern row is split around the balcony.
- Rahu's eyes: moment 1 (above the rooftops) and a new moment 2 over the alley exit, just before Diya 2, as the warning for the chase.
- Tutorial hints (new `TutorialHint`): glowing text "A / D move, SPACE jump" at the start (goes away once Ojas walks past it) and "J Light Strike, break the cage" above cage 1 (goes away when a spirit is freed). They fade in and out with a small bob and cost no draw call while hidden.
- Results screen (new `LevelResultsUI`): appears 2.4 s after the Great Diya is lit. It shows the level name, time, deaths, light orbs (collected / 33), and spirits freed x/3, with Replay and Next buttons. Next shows "Level 2 coming soon" until a Level_02 scene exists. Motion: the dim fades in, the panel pops with an overshoot, the rows slide up one by one, then the buttons pop. Buttons have a press-and-spring animation (new `UIButtonPress`) and a click sound. Keyboard: Next or Replay is selected, so arrows and Enter work. An EventSystem with the Input System UI module is now in the scene.
- LevelManager now knows the level's totals (orbs, spirits, shards), title and number (set by the builder).

**Builder:**
- New `BuilderPreflight` (menu **OJAS/Build/Preflight Check (Level 01)**). Editor state: not playing, not compiling, no compile errors, no unsaved scene. Assets: every prefab, sprite, material, config and the template scene the builder needs. Layout: every line parses, codes are known, exactly one start and one Great Diya, nothing after the Great Diya, the chase starts after the last Diya and stops before the Great Diya, cage count. The Level 1 builder runs it first and stops on errors.
- Menu renamed: **OJAS/Build/Level 01 - First Light** builds the whole level (no section arguments).
- New layout codes: `HAND` is now built (Rahu's chase), and `HINT x y move|strike`. The map renderer draws `HINT` as H and no longer fails on text values.

**Layouts and GDD:**
- `Docs/Levels/` now has one file per level: Level01 (built), and Level02 to Level05 holding the old Sections 2 to 5, rebased to x 0, each with a start and a Great Diya (drafts, to be extended to 1.5 to 2.5 minutes before building).
- GDD v1.1: section 7 is rewritten (rules for short levels, new difficulty curve, the 10-level list with Levels 6 to 10 proposed). Other sections follow it: session length, level loop, controls, unlock levels (Dash 8, Burst 9, eclipse 9), cages 3 per level, first-level columns in 3, 6.1 and 6.2, Dark Guardian moved to Level 6, Results screen row in 9.1. Pushable boxes and saw switches are cut from World 1.
- CLAUDE.md: new "Animation quality and performance rules" and "Level structure" sections.

**Profiling:** new editor-only `ProfileFlythrough` (Scripts/Dev, `#if UNITY_EDITOR`, not in builds). It glides Ojas through the whole level at top speed with damage off, frees the cages, and records frame time, GC allocation, draw calls and particles.

(Profiling: see "Profiling so far" above.)

**To test by hand:**
1. Play Level 1 from the start. Check the move hint fades in at the start and does not come back after you walk past it.
2. In the sunken lane, the strike hint appears above cage 1. Press J next to the cage: the spirit is freed and the hint fades out.
3. Find cage 3 (balcony above the middle roof) and cage 2 (end of the high route over the alley).
4. Rahu's eyes open over the rooftops, and again over the alley exit just before Diya 2.
5. Leave Diya 2: the hand rises behind you (roar, small shake), the camera leads ahead, and you can outrun it at full speed. Stop on purpose once to check that it catches you and you respawn at Diya 2 within a second, and that the chase restarts when you run again.
6. Light the Great Diya: the hand burns away, the colour wave spreads, and about 2.4 s later the Results screen animates in. Check the numbers (time, deaths, orbs x/33, spirits x/3).
7. Replay reloads the level. Next is greyed out ("Level 2 coming soon"). Try mouse clicks and arrow keys + Enter.
8. Time a first-time-style run: it should be about 1.5 to 2.5 minutes.

**Open questions:**
- Level 1 has no Surya Shards (they were in the old Sections 2 to 4). Add 3 in part 2, or let the spirit rating replace them for Level 1?
- The chase does not switch music yet (GDD 5.14 asks for the boss track). Nothing listens to `ChaseChanged` in AudioManager.
- Hints show keyboard keys only, until the touch HUD exists.
- No Sprite Atlas exists in the project yet. Part 1 adds no new sprites (the hints and Results screen reuse Glow_Soft and plain UI shapes).
