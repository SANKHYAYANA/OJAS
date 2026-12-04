# OJAS — Progress Log

Newest first. One entry per work session: what changed, what to test by hand, open questions.

## 2026-12-04 — Part 1 of 3: levels without sections; Level 1 "First Light" (INTERRUPTED, work in progress)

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

**Profiling so far (Editor, Medium, scripted fly-through at top speed, about 50 s; numbers polluted, see notes):**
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
