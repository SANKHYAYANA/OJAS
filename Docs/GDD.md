# OJAS — Game Design Document

Dec 4, 2026 · @san · Version 1.1 (World 1: short levels, no sections)

## 1. Game overview

OJAS is a 2D level-based action platformer where the player is a divine orb of light, and light is both the weapon and the path. Version 1.0 covers World 1: 10 levels, one mini-boss and one boss.

| Item | Decision |
| --- | --- |
| Title | OJAS (Sanskrit: divine energy, vital power) |
| Logline | Rahu swallowed the Sun and plunged the world into darkness. God sends Ojas, a small orb of divine light, to bring it back. |
| Genre | 2D action platformer with light puzzles (Red Ball + Sqube Darkness style) |
| Engine | Unity 6, URP 2D Renderer |
| Platforms | Android first; web portals (CrazyGames, Poki, itch.io) second; iOS later |
| Orientation | Landscape |
| Target audience | Ages 8 to 30, casual-to-mid-core players who like short, skill-based levels |
| Primary market | India first, then global |
| Business model | Free to play: rewarded ads, light interstitials, Remove Ads purchase, cosmetic skins |
| Session length | 1.5 to 2.5 minutes per level (2 Diyas and a Great Diya); 10 to 15 minutes per sitting |
| Team | Solo developer working with Claude Code connected to Unity |

### Unique selling points

1. **Light makes the world real.** Some platforms and bridges exist only inside Ojas's glow. Move away and they vanish.
2. **Rahu's eclipse.** A darkness wave sweeps levels on a timer; the player must reach light before it hits.
3. **The world regains color.** Every level starts black and white and turns gold and colorful as Diyas are lit.
4. **Indian mythology.** Rahu, Diyas and Sanskrit names give a fresh setting that very few platformers use.

### Design pillars

Every feature must support at least one pillar. If it supports none, it is cut.

1. **Light is power.** Light is how you move, fight, survive and solve. Darkness is always the threat.
2. **Readable and fair.** Every death must feel like the player's mistake, never the game's. No hidden information, no surprise kills.
3. **Satisfying feel.** Every action has instant feedback: sound, particles, small camera motion.
4. **Small and polished.** Fewer features, done well. Built for 4 GB RAM Android phones, and still runs (on Low quality) on 3 GB phones.

## 2. Story and world

The story is told almost entirely through visuals: a 3-panel intro, one line before each boss, and a color-restoring ending. Players can skip any story moment in one tap.

### Background

The world was once full of color, warmth and light, all fed by the Sun. Rahu, the shadow demon who swallows the Sun during eclipses, devoured it completely. The Sun Stone shattered into shards that scattered across the land. The world turned black and gray, and Rahu's shadow creatures took over.

### The hero's mission

God sends Ojas, a small orb of divine energy, down to earth. Ojas must:

1. Relight the ancient **Diyas** (sacred lamps) that once kept the land bright.
2. Collect the **Surya Shards** (pieces of the Sun Stone).
3. Defeat Rahu's shadow form and free the Sun.

### Story beats for World 1: The Fallen Village

| Moment | What the player sees | Text (max one line) |
| --- | --- | --- |
| Intro panel 1 | A bright, colorful village under the Sun | "Once, the world was full of light." |
| Intro panel 2 | Rahu's giant shadow swallowing the Sun; everything turns gray | "Then Rahu swallowed the Sun." |
| Intro panel 3 | A small golden orb falling from the sky | "But one light remained: Ojas." |
| Level 1 end | The first Diya lights; color returns to the screen | None |
| Before Level 7 | The Dark Guardian rises from the ground | "The Guardian of Rahu blocks the way." |
| Before Level 10 | Rahu's shadow form towers over the village temple | "You cannot defeat the night, little light." |
| World 1 end | The village turns fully golden; a sliver of the Sun appears in the sky | "The village is free. The Sun waits." |

### Lore rule for sequels

In mythology Rahu cannot be truly killed: he drank the nectar of immortality. Each world ends with Rahu's shadow form defeated, but Rahu himself escapes. This gives a natural reason for World 2, World 3 and future updates.

### Tone

Hopeful, mythic and gentle. Dark, never gory. Suitable for ages 8 and up.

## 3. Characters

There are three kinds of characters in World 1: the hero Ojas, the villain Rahu, and Rahu's shadow creatures.

### Ojas (player)

- **What:** a small knight-cube of divine light: a dark stone cube wearing a steel knight helmet, with a golden sun emblem and two glowing golden eyes. Reference art: Docs/Reference/Ojas_Knight_Reference.png.
- **Personality:** brave, curious, a little playful. Expresses emotion through its glowing eyes (five expressions, blinks, eyes look where it is going), the sun emblem's pulse, squash and stretch, and small sounds.
- **Look:** dark brown-black stone body with rounded corners and faint cracks, grey steel helmet with a raised visor, golden sun emblem on the left of the face, glowing golden eyes on the right (the face points the way Ojas faces; turning around mirrors the sprite). Soft golden outer glow, small rising embers while moving.
- **Expressions:** Idle (round eyes, blinks every 2-5 s), Happy (closed arcs: collecting, freeing a spirit, lighting a Diya, level complete), Angry (slanted: Light Strike), Sad (droopy: hurt, low light, death), Alert (wide eyes with "!" marks: long falls).
- **Size:** 1 x 1 Unity unit (the reference size for all level design).
- **Motion:** Ojas slides along the ground and never rolls. It leans into the run, tilts nose-up while rising and nose-down while falling (springy, visual only) and always lands upright. Jumps stretch it; every landing squashes it briefly.
- **States:** idle (gentle pulse of the sun emblem, blinking), sliding (lean, dust puff on start), jumping (stretch and tilt), falling, landing (squash), dashing (stretched streak), hurt (white flash), low light (dimmer, smaller glow), death (bursts into sparks).

### Rahu (villain)

- **What:** the shadow demon who swallowed the Sun. Appears as a huge silhouette with burning red eyes and a crown of smoke.
- **Role in World 1:** speaks one line before Level 10, then fights as "Rahu's Shadow" (a partial form). His true form is saved for later worlds.
- **Visual rule:** pure black with red eyes and slow-moving smoke particles. Never shown in color.

### Rahu's shadow creatures (enemies)

All enemies share one visual language: black body, glowing red eyes, slight smoke at the edges. Red always means danger.

| Enemy | First level | Look | Weak point |
| --- | --- | --- | --- |
| Shadow Slime | 2 | Small black blob that squishes as it moves | Stomp from above, or Light Strike |
| Shadow Bat | 4 | Flapping black shape with red eyes | Light Strike, stomp, or Light Burst |
| Shadow Spitter | 5 | Hunched black plant-like shape rooted to a ledge | Light Strike (its spit orbs can be struck too) |
| Shadow Brute | 6 | Big hulking walker with heavy shoulders | From behind, or while stunned after it crashes into a wall |
| Dark Guardian (mini-boss) | 7 | Large stone golem made of shadow | Head, when stunned |
| Rahu's Shadow (boss) | 10 | Giant smoky upper body with arms | Glowing cracks, when exposed |

Full behaviour values are in section 6.

## 4. Core gameplay loop and controls

The player slides Ojas through a dark level, uses light to reveal paths and beat enemies, lights Diyas, and reaches the Great Diya at the end.

### Moment-to-moment loop (seconds)

1. Slide and jump through the level.
2. Bring Ojas's glow near hidden platforms to make them solid.
3. Beat enemies with Light Strike or a stomp, and avoid traps.
4. Collect Surya Shards and light orbs.
5. Light the next Diya: checkpoint saved, color spreads, light refilled.

### Level loop (minutes)

1. Choose a level on the World Map.
2. Play the level (about 2 minutes in Level 1, growing to 3 to 4 minutes, with a checkpoint Diya every 35 to 45 s).
3. Light the Great Diya at the end: the whole level bursts into color.
4. Results screen: time, deaths, light orbs, spirits freed (and shards, where the level has them).
5. Next level unlocks. Return to the map or replay for missing shards.

### Long-term loop (days)

1. Collect shards to unlock the next world and cosmetic skins for Ojas.
2. Beat the World boss to restore a piece of the Sun.
3. Replay levels for 3 shards and best times.

### Controls (mobile, landscape)

| Input | Location | Action |
| --- | --- | --- |
| Left button | Bottom-left | Slide left |
| Right button | Bottom-left, next to Left | Slide right |
| Jump button | Bottom-right | Jump (hold for higher jump) |
| Attack button | Bottom-right, left of Jump (from Level 1) | Light Strike in the facing direction |
| Dash button | Bottom-right, up and left of Jump, with a recharge ring (on from Level 1) | Divine Dash in the facing direction |
| Burst button | Bottom-right, above Attack (unlocks in Level 9) | Light Burst |
| Pause | Top-right corner | Pause menu |

Control rules:

- Buttons are large (at least 120 x 120 px on a 1080p screen) and semi-transparent.
- Settings allow button size and opacity changes, and swapping sides for left-handed players.
- The Attack and Jump buttons sit side by side so a thumb can roll from one to the other (jump, then strike in the air).
- On web and PC: A/D or arrow keys to move, Space to jump, J for Light Strike, Shift to dash, E for Light Burst, Esc to pause.
- Optional later: gamepad support on PC.

## 5. Mechanics and systems

All numbers below are starting values for the prototype. They will be tuned through play-testing and must live in ScriptableObject config files, never hard-coded.

### 5.1 Movement (Ojas)

Ojas is a physics cube (Rigidbody2D + BoxCollider2D) that slides: movement sets horizontal velocity directly toward a target speed, with no torque and no rolling. The Rigidbody2D has rotation frozen, and the collider uses a zero-friction physics material so Ojas never sticks to walls; ground deceleration is handled in code.

The lean, tilt and squash are visual only. They are applied to a child sprite object, never to the Rigidbody2D or collider, so they never change physics or hitboxes.

- **Lean and tilt (replaces the old 90-degree jump flip, because Ojas now has a face):** on the ground the visual leans forward up to 7 degrees at full speed; in the air it tilts up to 13 degrees, nose-up while rising and nose-down while falling. A spring (stiffness 220, damping 17) gives a small overshoot. Turning around mirrors the sprite in 0.13 s. Ojas always lands upright.
- **Landing squash:** on landing, the visual squashes (wider and shorter), then springs back with easing. The squash is scaled by fall speed; tiny drops give only a small squash.

| Parameter | Start value | Notes |
| --- | --- | --- |
| Max slide speed | 7 units/s | Feels quick but controllable |
| Ground deceleration | max to 0 in 0.15 s | Stops quickly when input is released; no ice feel |
| Acceleration | 0 to max in 0.35 s | Snappy start |
| Air control | 70% of ground control | Can still steer mid-jump |
| Jump height (tap) | 2.5 units | Short hop |
| Jump height (hold) | 4 units | Full jump, hold up to 0.25 s |
| Gravity scale | 3 | Falling faster than rising feels better |
| Coyote time | 0.1 s | Can still jump just after leaving a ledge |
| Jump buffer | 0.12 s | A jump pressed just before landing still counts |
| Max fall speed | 18 units/s | Prevents passing through thin colliders |
| Run lean | 7 degrees at full speed | Visual only |
| Air tilt | 1.4 degrees per unit/s, max 13 | Visual only; nose-up rising, nose-down falling |
| Turn-around | 0.13 s | Sprite mirrors through a thin "paper turn" |
| Landing squash | scale X 1.25, Y 0.75 at full strength | Visual only; full strength at max fall speed |
| Squash recovery | 0.12 s | Eased spring back to 1 x 1 |
| Min squash fall speed | 2 units/s | Below this, no squash |

### 5.2 Light radius (Ojas's glow)

Ojas's glow is a circle of light around the orb. It is the core mechanic.

- **Radius:** 3 units at full light, shrinking to 1.5 units at low light.
- **What the glow does:** makes Light Platforms solid, reveals hidden paths and shards, and slowly pushes back small darkness patches.
- **Implementation:** a Light2D for visuals, plus a separate trigger circle (CircleCollider2D, isTrigger) that tells Light Platforms when they are inside the glow.

### 5.3 Light Platforms (signature mechanic)

- Drawn as faint outlines when outside the glow; they have no collider.
- When any part of a Light Platform is inside Ojas's glow, it fades in over 0.15 s and its collider turns on.
- When the glow leaves, it stays solid for 0.4 s (grace time), then fades out over 0.2 s and its collider turns off.
- Diyas also create a permanent glow area: Light Platforms near a lit Diya stay solid forever.
- Rule for fairness: a Light Platform never disappears while Ojas is standing on it.

### 5.4 Light energy meter (Ojas's health)

- Ojas has 100 light energy, and light energy is his health. It shows on Ojas (brightness, size, thin arc) and on a
  ornate energy bar at the top-left of the HUD (inside the safe area): the knight medallion with its sun banner, a gold
  frame and a "current / 100" number (art: Docs/Reference/HUD/HealthBar_Source.png). The fill is gold; on a hit the
  bar flinches and the lost part flashes white, then drains away; refills glide up, glow and flare the knight's sun;
  below 25% the fill turns red and the sun pulses red-gold.
- **Drains:** touching a darkness pool (25 per second), using Light Burst (40), and enemy hits, which differ by attack:

  | Attack | Energy lost |
  |---|---|
  | Spit orb | 20 |
  | Shadow Bat (contact or dive) | 25 |
  | Shadow Slime (contact or hop) | 25 |
  | Shadow Spitter (contact) | 30 |
  | Shadow Brute (contact) | 34 |
  | Shadow Brute charge | 50 |

  Values live in each enemy's config asset (contactDamage; Brute chargeDamage; Spitter orbDamage).
- **Refills:** light orbs (+15 each), lighting a Diya (refills to 100), standing near a lit Diya (+20 per second).
- **At 0 energy:** Ojas fades out and respawns at the last lit Diya.

### 5.5 Divine Dash (on from Level 1)

- A fast horizontal burst: 6 units in 0.18 s, ignoring gravity during the dash. Ojas keeps full run speed when it ends.
- Passes through thin shadow walls and through Shadow Bats (destroying them).
- **A power-up, not a spammable move:** one charge. After a dash it recharges for 30 s (on the ground or in the air).
  Every light orb collected while it recharges takes 1 s off the wait.
- Costs no energy.
- **Dash attack:** the dash deals 3 damage to everything it passes through (enemies, spit orbs, cracked walls), so it
  defeats a Bat, Slime or Spitter in one pass and leaves a Brute on 1. A Shadow Brute hit from the front blocks it
  with a clang and bounces Ojas back. (Light Strike and stomp deal 1.)
- **Dash chain:** each enemy defeated in the same dash gives a little energy (6) and raises the pitch of the hit
  sounds. Kills do not refill the dash.
- **Safe while dashing:** enemies and their attacks cannot hurt Ojas during the dash. Traps, spikes and pits still can.
- Corner forgiveness: a dash that clips a ledge corner by up to 0.35 units slides up over it.
- Feel: a 2-frame wind-up freeze, a gold burst ring, gold afterimages, speed lines, a long thin stretch, determined
  eyes, a camera kick, shake and zoom punch, hit-stop and shake on hits, and a phone vibration (can be switched off).
- Ready feedback: the button's ring fills over the 30 s; when charged it flashes, the button pops, a chime plays, the
  sun emblem on Ojas flares, and the ring keeps a slow golden glow pulse while the dash is ready.
- Controls: a Dash button above and left of Jump with a recharge ring (shown only once the dash is unlocked);
  keyboard Left Shift or K.
- Unlock: each level scene has a LevelAbilities switch. Prototype scene: on. Levels 1-2: on (the player's choice,
  so the dash is part of the game from the start; the 30 s recharge keeps it a power-up). The Level 8 story unlock
  in 8.1 needs revisiting.

#### 5.5.1 Feel systems (Prototype; switch per level)

Small rewards that make movement feel good. Turned on by the same LevelAbilities object ("Feel Systems").

| System | Rule |
|---|---|
| Orb magnet | Light orbs within 2.5 units speed up toward Ojas and are collected. Orbs collected in a quick run climb a major pentatonic scale (always on, not just with this switch). |
| Flow state | About 2 s at top speed (running, jumping or dashing) builds Flow: a thicker ember trail, sparks at the feet, a blazing sun emblem and a slightly warmer music layer. Slowing down fades it in 0.6 s. |
| Combo counter | Orbs, enemy defeats, shards and freed spirits within 1.5 s of each other build a combo. From ×2 a gold counter pops in at the top of the screen; every 5th step chimes. |
| Bounce rhythm | Jumping within 0.12 s of landing, while running, is a rhythm jump: +5% top speed each time in a row (max +10%), a bigger stretch, a rising "boing" and a gold ring. Resets after 0.3 s on the ground or when slowing down. |

### 5.6 Light Burst (unlocks in Level 9)

- Ojas releases a ring of light: 4-unit radius, 0.3 s duration.
- Destroys Shadow Slimes and Shadow Bats in range, stuns larger enemies for 2 s, and lights unlit Diyas in range.
- Costs 40 energy, so the player has to decide when it is worth it.

### 5.7 Diyas (checkpoints)

- An unlit Diya is a gray clay lamp. Rolling through it lights it.
- Lighting it saves the checkpoint, refills energy to 100, plays a chime, and starts the color wave.
- Respawn at the last lit Diya takes under 1 second: fade to black for 0.3 s, Ojas reappears with a small sparkle.
- **Great Diya:** the large lamp at the end of every level. Lighting it ends the level.

### 5.8 Color restoration (visual system)

- Every level renders through a grayscale filter at the start.
- Each lit Diya starts a color wave: a circle expanding from the Diya at 12 units/s up to a set radius, removing the grayscale inside it.
- The Great Diya sends a final wave that colors the whole level.
- Implementation: one global shader that knows the positions and radii of all restored circles (up to 16 per level). No per-object scripts.

### 5.9 Rahu's Eclipse (from Level 9)

- A wall of darkness sweeps from one side of the screen to the other on a fixed timer, shown 3 seconds ahead by a warning: red edge glow, rising drum sound, the screen darkening slightly.
- Ojas is safe if it is inside the glow of a lit Diya or under a marked stone shelter when the wave passes.
- Caught outside: Ojas loses all energy and respawns at the last Diya.
- During the eclipse wave, all Light Platforms outside Diya glow switch off.
- The timer and direction are set per level in its data, never random, so players can learn them.

### 5.10 Damage and death

- Enemy hit: -20 to -50 energy depending on the attack (table in 5.4), Ojas flashes white, knockback of 2 units, 1 second of invulnerability (blinking).
- Instant death (respawn at the last Diya): spikes, saws, falling off the level, being crushed, eclipse.
- No lives system in World 1. Death only costs time. This keeps the game friendly for younger players.

### 5.11 Collectibles

| Item | Per level | Effect |
| --- | --- | --- |
| Surya Shard | 3 (one on the main path, two hidden) | Counts toward level rating and world unlocks |
| Light orb | 30 to 45 per level | Refills 15 energy; counted for a level score. Defeated enemies also drop one |
| Light Spirit | 3 per level, each in a cage off the main path | Freed with Light Strike; shown on the Results screen as "Spirits freed x/3" (see 5.13) |
| Hidden Tejas Gem | 0 or 1 (from Level 4 on) | Unlocks lore entries and a secret skin |

### 5.12 Light Strike (from Level 1)

Ojas's basic attack: a short golden slash of light in front of it.

| Parameter | Start value | Notes |
| --- | --- | --- |
| Range | 1.5 units in front of Ojas | Hit area 1.5 x 1.3 units, in the facing direction |
| Active time | 0.15 s | Each target can be hit once per strike |
| Cooldown | 0.4 s | From one strike to the next |
| Damage | 1 | Stomping an enemy also does 1 damage |
| Knockback | 6 units/s | Pushes enemies away; heavy enemies take less |
| Forward lunge | 0.3 units over 0.08 s | Small step forward with every strike, on the ground or in the air |
| Hit-stop | 0.04 s | A tiny freeze-frame when a strike or stomp lands |

- **What it hits:** enemies, enemy projectiles (Shadow Spitter orbs), and cracked walls (which break and often hide secrets).
- **Feel:** a quick golden slash VFX, a whoosh sound, a hit sound plus a gold spark on contact, and a very small screen shake (can be turned off).
- **Stomp still works:** landing on an enemy from above does 1 damage and bounces Ojas 3 units up. Some enemies block hits from certain sides (see 6.2).
- Strike costs no energy. All values live in OjasConfig.

### 5.13 Trapped Light Spirits (from Level 1)

Rahu has locked small spirits of light in dark cages. Freeing them is optional and rewards exploration.

- **3 cages per level,** always off the main path: behind rubble, on optional high routes, behind enemies, inside secret rooms. A faint gold flicker inside each cage gives it away to a sharp-eyed player.
- **Freeing:** one Light Strike breaks the cage (stomps don't). Its red-glowing bars shatter into smoke.
- **The spirit:** a small golden wisp that follows Ojas for 2 s with a happy chirp, circling it. Then it rises into the sky and becomes a star that stays in the background for the rest of the level.
- **Counted:** the Results screen shows "Spirits freed 2/3". The best count per level is saved. Later this may unlock lore entries or a skin; for now it is a completion goal only.
- Freed spirits stay freed after a death. The cage stays broken.

### 5.14 Rahu's Shadow Chase (level finale event)

A chase that turns the end of a level into an escape. First used, gently, at the end of Level 1 (about 8 s, no hazards on the route; Level 1 has its own chase settings, `ChaseConfig_Level01`: the hand rises 5 units behind Ojas, chases at 5.7 units/s and catches up at 7.8 units/s beyond 6.5 units, so it stays 6 to 7 units behind and always on screen); used in full at the end of Level 6.

- **Start:** after the last checkpoint Diya, when Ojas crosses a trigger point, a giant dark hand of Rahu rises from the void behind him. It takes 1.2 s to rise (the warning), with a deep roar and a short screen shake.
- **Chase:** the hand sweeps after Ojas at 6.3 units/s (90% of Ojas's top speed, 7). If it falls more than 12 units behind, it speeds up to 7.5 units/s, so it always stays on screen just behind Ojas. While rising it already moves forward at its chase speed, so it surfaces close behind him. Touching it is instant death. (Full-chase values; Level 1 uses gentler ones, see above.)
- **Pressure, not unfairness:** the chase route has no timed traps that force the player to stop and wait (no crushers, no rail saws). It uses only jump-timing hazards: falling platforms, spike pits, darts that can be jumped over. At top speed Ojas pulls slowly ahead; small mistakes cost distance, not life.
- **Presentation:** faster music (the boss track crossfades in over 0.5 s), the camera leads further ahead so more of the route is visible, and the screen darkens behind the hand with smoke trailing from its fingers.
- **Death during the chase:** Ojas respawns at the last Diya, the hand sinks back into the void, and the chase restarts when Ojas crosses the trigger again.
- **End:** lighting the Great Diya burns the hand away. The color wave hits it, it dissolves into smoke with Rahu's roar, and the music returns to the light theme and the victory jingle.
- All values (speeds, catch-up distance, rise time, trigger and end points) live in a ChaseConfig asset and in the level.

## 6. Obstacles and enemies catalogue

Each obstacle and enemy is one prefab with one script and its own config values. Level designers build levels only from this catalogue.

### 6.1 Obstacles

| Obstacle | First level | Behaviour | Effect on Ojas | Start values |
| --- | --- | --- | --- | --- |
| Spikes | 1 | Static, red-tipped | Instant death | Sizes: 1, 2, 3 units wide |
| Pushable stone box | Cut from World 1 (2026-12-04) | Physics box Ojas can push | Platform to climb | Mass 2, friction 0.6 |
| Moving platform | 4 | Moves between two points (or up and down) with eased stops | Carries Ojas | Speed 2 units/s, 0.5 s pause at ends |
| Falling platform | 1 | Shakes, then falls | Fall risk | Shakes 0.6 s after touch (1.2 s "slow" version in Level 1), respawns after 3 s (at once if Ojas respawns) |
| Collapsing bridge | 4 | Row of tiles; each tile Ojas steps on shakes, then drops (the next tile follows 0.15 s later) | Fall risk: keep moving | Shake 0.35 s per tile, tiles return after 4 s or when Ojas respawns |
| Swinging log | 1 | Heavy log bound with 2 iron bands, hung level on two heavy iron chains from a fixed beam and swinging slowly like a pendulum. Sharp iron spikes with red-glowing tips (#E5332A) stick out of the top and both ends, and underneath too except on the "safe" log of a first meeting (Ojas can slide under that one). At each end of the swing: dust, a creak with a chain rattle, and a short metallic glint on the outer spike tips | Instant death on touching the log or any spike, with wood chips where it hits. The hitbox is the log plus every spike exactly as drawn (no invisible danger, no safe-looking spikes) | Period 3.6 s, swing 50 degrees each side, chain 4 units, eased at the ends. Spikes 0.44 long. A safe log hangs so its lowest point clears Ojas by at least 0.5 units. A dark shadow on the ground shows where it will pass |
| Crusher | 5 | Heavy stone block that slams down on a fixed timer | Instant death if under it during the slam | Every 2.2 s; 0.7 s warning (shake, falling dust, red underside glows); slam 22 units/s; stays down 0.6 s; rises 2.5 units/s |
| Patrol Blade | 2 | Spinning saw blade with a dark hub and a red eye-slot that rolls along the ground between two points like a guard, turning at the ends (eased stop, short pause, a squash bounce). When Ojas is within range on the same floor, the eye-slot glows red for 0.4 s (rev and warning sound), then it speeds up toward him until he leaves its floor or it reaches its patrol limit. Ground sparks at the contact point, a whine that rises in pitch with speed, a red trail while chasing. Reusable prefab, all values in PatrolBladeConfig | Instant death. Light Strike can't destroy it: it sparks, clangs and bounces Ojas back | Patrol 2.5 units/s, chase 4.5 units/s (eased over 0.35 s), notices Ojas within 6 units on its floor (a ledge 3.2+ above is safe), 0.4 s warning, 1 s before it can notice again, 0.25 s pause at the ends. Variants: slow single blade (x0.7, first meeting), two blades out of step on one floor, a blade under a low ceiling |
| Dart shooter | 2 (one, near the end) | Stone statue in a wall that fires a dark dart straight ahead | Enemy-style hit (-34 energy, knockback) | Every 2 s; red eye flashes 0.5 s before each shot; dart 7 units/s |
| Cracked wall | 2 | Stone wall with glowing cracks | Blocks the way until broken | Breaks with one Light Strike; usually hides a secret |
| Spirit cage | 1 | Small black cage with red-glowing bars and a gold spirit inside | Harmless | Breaks with one Light Strike; frees a Light Spirit (5.13) |
| Rahu's hand (chase) | 1 | Giant shadow hand that rises from the void and chases Ojas (5.14) | Instant death on touch | Rise 1.2 s; 6.3 units/s, 7.5 units/s when more than 12 units behind (Level 1: 5.7 and 7.8 beyond 6.5 units) |
| Shadow wall | 8 | Thin wall of smoke | Blocks path; Dash passes through | Thickness 0.5 units |
| Darkness pool | 9 | Swirling black liquid | Drains 25 energy/s | Any width; no instant death |
| Spinning saw | 6 | Rotates on a fixed point or on a visible rail | Instant death | Spin 360 deg/s, rail speed 2.5 units/s, 0.3 s pause at rail ends |
| Saw switch | Cut from World 1 (2026-12-04) | Button on the floor | Stops linked saws | Saws stop for 4 s, with a visible countdown ring |
| Light Platform | 3 | Solid only inside glow | See 5.3 | Fade in 0.15 s, grace 0.4 s |
| Eclipse shelter | 9 | Stone arch with a lotus mark | Safe zone from the eclipse | Width 2 units |

Trap rules:

- Every trap is a black silhouette with red danger accents. Red always means "this can hurt you".
- Every moving or timed trap warns before it can hurt: shaking, dust, a red glow or a flashing red eye, plus a sound. Static traps (spikes, saws) are always visible before Ojas can reach them (7.1 rule 4).
- Traps run on fixed timers or player contact, never at random, so players can learn them.
- Trap sounds fade with distance from the camera, so off-screen traps stay quiet.

### 6.2 Enemies

| Enemy | Movement | How it hurts | How to defeat | Start values |
| --- | --- | --- | --- | --- |
| Shadow Slime | Patrols between platform edges (never walks off). When Ojas is within 4 units it hops toward him (only where it can land safely) | Side contact or hop: -25 energy | Stomp, Light Strike, or Light Burst | Health 2; speed 1.5 units/s; hop warning: crouch + eyes flash 0.5 s; hop 2 units across, 1.2 high |
| Shadow Bat | Flies a sine-wave patrol. When Ojas is within 5 units it hovers, flashes its eyes 0.5 s, dives at where Ojas was, then flies back up | Contact or dive: -25 energy | Light Strike, stomp, Dash, or Light Burst | Health 1; speed 2.5 units/s; dive 7 units/s; 1.5 s between dives |
| Shadow Spitter | Rooted on a ledge; turns to face Ojas within 8 units. Glows red and flashes its eyes 0.6 s, then spits a slow dark orb that arcs toward Ojas | Contact: -30 energy; spit orb: -20 energy | Light Strike or stomp. Spit orbs can be destroyed with Light Strike | Health 3; one spit every 2.5 s; orb flight 1.3 s, low gravity |
| Shadow Brute | A big walker that patrols edge to edge. When Ojas is in front of it within 7 units and at a similar height, it roars for 1 s (wind-up, eyes flash, body shakes), then charges | Contact: -34 energy; charge: -50 energy | Only from behind, or while stunned. Charging into a wall stuns it for 1.5 s | Health 4; patrol 1.2 units/s; charge 7 units/s up to 10 units; stops at ledges; frontal hits clang off |
| Dark Guardian (Level 7 mini-boss) | See 6.3 | Slam shockwave, rolling boulders | 3 head stomps while stunned | Health 3 |
| Rahu's Shadow (Level 10 boss) | See 6.4 | Falling darkness, sweeping hands, eclipse | Hit glowing cracks; light 3 arena Diyas | Health 3 phases |

Enemy fairness rules:

- Every enemy attack is shown at least 0.5 s before it happens (eyes flash, wind-up pose, sound).
- Enemies never spawn off-screen next to the player.
- Defeated enemies burst into gray smoke that turns into a light orb.
- Walkers never walk or get knocked off ledges. Only flyers leave the ground.
- Every enemy has a black body, glowing red eyes and a little smoke at its edges, flashes white when hit, and is knocked back.
- When Ojas respawns, living enemies return to where they started; defeated enemies stay defeated.

### 6.3 Dark Guardian (Level 7)

A single-room fight that tests jumping and timing.

1. **Walk phase:** the Guardian walks toward Ojas slowly (1 unit/s).
2. **Slam:** it raises both arms (1 s warning), then slams the ground. A shockwave runs along the floor; Ojas must jump over it.
3. **Stun:** after each slam its arms are stuck in the ground for 2.5 s and its head glows. Ojas jumps on its head: 1 hit.
4. **After hit 2:** it also kicks 2 boulders that roll across the floor.
5. **After hit 3:** it crumbles, and the arena Diya lights automatically.

### 6.4 Rahu's Shadow (Level 10)

A 3-phase arena fight, about 2 to 3 minutes total. Three unlit Diyas sit around the arena.

1. **Phase 1, Rain of Night:** darkness drops fall from above with shadows on the ground showing where they land. After 15 s, one of Rahu's hands rests on a platform, showing a glowing crack. Stomp it to light the first Diya.
2. **Phase 2, Sweeping Hands:** hands sweep the floor left to right (jump over) and right to left (stay on a Light Platform near the glow). Crack exposed on the hand after 3 sweeps. Stomp it to light the second Diya.
3. **Phase 3, Eclipse:** Rahu calls eclipse waves every 8 s. Ojas must shelter in lit Diya glow, then reach the final crack on Rahu's chest using Light Platforms. Stomp it to light the third Diya.
4. **End:** all three Diyas light, the color wave covers the arena, and Rahu's shadow breaks apart with a roar. A sliver of the Sun appears.

## 7. Level design

World 1, "The Fallen Village", has 10 levels. Each one teaches one new idea, tests it, then combines it with earlier ideas. Levels have no sections (changed 2026-12-04): each level is one run that ends with a Great Diya and the Results screen. Levels grow from about 2 minutes (Level 1) to 3-4 minutes, with a checkpoint Diya every 35-45 s.

### 7.1 Level design rules (apply to every level)

1. **Teach, test, twist.** Show a new element safely first, then add danger, then combine it with something the player already knows.
2. **Level length.** Levels grow from about 2 minutes (Level 1, about 300 units) to 3-4 minutes (about 350 to 400 units from Level 2) for a first-time player. No empty land: something to do or see on every screen; the last third is the hardest. It introduces one main idea (or one small group of related ideas). Bosses introduce nothing new.
3. **Checkpoints.** A checkpoint Diya every 35-45 s of play (2 in Level 1, 4 in Level 2), then the Great Diya at the end. A player should never repeat more than about 45 seconds after a death.
4. **Read before risk.** Every hazard is visible on screen at least 1 second before Ojas can reach it at full speed. The camera looks ahead in the direction of travel.
5. **Collectibles.** 3 spirit cages per level, off the main path (5.13). Shards: Shard 1 on the main path, Shard 2 behind a small detour or skill, Shard 3 hidden (Light Platform route or fake wall).
6. **No blind jumps.** The landing spot of every required jump is visible before the jump.
7. **Grid.** Levels are built on a 1-unit tile grid. Standard jump gap: up to 4 units across, up to 3 units up.
8. **Ending.** Every level ends at a Great Diya. Lighting it starts the final colour wave, then the Results screen (9.1). Some levels end with a short Rahu's Shadow Chase (5.14) right before the Great Diya.
9. **Variety.** Every level mixes long flowing runs with high and low paths, climbs, drops and gaps, and offers at least one optional higher or riskier route with orbs. Terrain reads as ruined village and temple, never as a row of boxes.
10. **Jump range.** Required jumps stay inside Ojas's real range from OjasConfig: up to 4 units across and 3 units up (a full hold jump reaches 4 up and about 7 across at top speed, so this leaves a margin). Wider gaps are only for optional routes or are taken with a running start on flat ground.

### 7.2 Difficulty curve

| Level | Difficulty (1 to 10) | Expected deaths, first try |
| --- | --- | --- |
| 1 | 1 | 0 to 2 |
| 2 | 2 | 0 to 2 |
| 3 | 3 | 1 to 2 |
| 4 | 4 | 1 to 3 |
| 5 | 5 | 2 to 3 |
| 6 | 6 | 2 to 4 |
| 7 (mini-boss) | 5 | 1 to 3 |
| 8 | 6 | 2 to 4 |
| 9 | 7 | 3 to 5 |
| 10 (boss) | 8 | 4 to 8 |

### 7.3 Level-by-level design

The layout of each level lives in `Docs/Levels/LevelNN_Name_Layout.txt` (render one with `Tools/render_level_map.ps1 -DataFile <file>`). Levels 2, 4, 5 and 6 are the old Level 1 sections 2 to 5, moved into their own files and rebased to start at x 0; each is extended to 1.5 to 2.5 minutes before it is built. The 10-level plan was approved on 2026-12-04, with Light Platforms ("Paths of Glow", the signature mechanic) moved to Level 3.

| # | Level | New idea | Ends with | Status |
| --- | --- | --- | --- | --- |
| 1 | First Light | Movement, jumps, gentle traps, Light Strike on spirit cages, Rahu's eyes | Gentle chase, Great Diya | Built |
| 2 | First Shadows | Shadow Slimes, stomp and strike, Patrol Blades, the tower climb, a foreground fade room | Gauntlet, Rahu's eyes, Great Diya | Built |
| 3 | Paths of Glow | Light Platforms (5.3), the signature mechanic | Great Diya | Planned |
| 4 | The Broken Bridge | Falling platforms, collapsing bridge, moving platforms, first Shadow Bat | Great Diya | Layout draft (old Section 3) |
| 5 | Temple Gate | Crushers, dart shooter, Shadow Spitter, cracked-wall secret | Great Diya | Layout draft (old Section 4) |
| 6 | Escape to the Great Diya | Shadow Brute, spinning saws, combined traps | Full chase, Great Diya | Layout draft (old Section 5) |
| 7 | The Dark Guardian | Mini-boss (6.3) | Arena Diya, Great Diya | Planned |
| 8 | Divine Dash | Dash (5.5), shadow walls | Great Diya | Planned |
| 9 | Pools of Night | Light Burst (5.6), darkness pools, Rahu's Eclipse (5.9) | Eclipse run, Great Diya | Planned |
| 10 | Rahu's Shadow | Boss (6.4) | Sun sliver, World 1 end | Planned |

From Level 3 on, Light Platforms are part of the toolkit: every later level uses them at least once, so the signature mechanic keeps coming back in new combinations.

**Level 1: First Light** (built 2026-12-04)

A short first level (296 units, about 1.5 to 2 minutes for a first-time player) through the ruined village outskirts to the temple. It teaches movement, Rahu's eyes, freeing spirits, a few gentle obstacles, and ends with a gentle chase. Full map: `Docs/Levels/Level01_FirstLight_Layout.txt`. Every trap here is slow and met once safely, then once with a little danger.

1. **Start to Diya 1 (x 0 to 108):** movement, tap and hold jumps, light orbs, with a glowing **move/jump hint** at the start. A landing plaza with an orb line, a low wall and rubble to climb, a 4-unit gap over a shallow pit with no death, a rooftop high route with orbs above a street low route, then a sunken lane where Ojas meets **spikes** for the first time (a single tuft on a flat lane with a long run-up and an orb above showing the hop). **Spirit cage 1** is half hidden behind rubble in the sunken lane, with the **Light Strike hint** above it (it fades when the spirit is freed). **Rahu's eyes, moment 1:** above the rooftops, the eyes open in the far clouds. Temple steps lead up to **Diya 1**, the first colour wave.
2. **Diya 1 to Diya 2 (x 108 to 232):** a safe **swinging log** (slide under it), two **slow falling platforms** over a shallow gap, a **climb** up broken scaffolding, a **long rooftop run** over three roofs with floors under every gap. **Spirit cage 3** sits on a broken balcony 3 units above the middle roof. From the last roof, a long drop into a **sunken alley** where each trap returns with a little danger (a low-swinging log, a 4-unit spike pit, a slow falling platform over spikes). An **optional high route** of ledges above the alley skips it for orbs and ends at **spirit cage 2**. **Rahu's eyes, moment 2** open over the alley exit as a warning. Steps lead out to **Diya 2**.
3. **The chase (x 232 to 296, about 8 seconds):** just past Diya 2, **Rahu's hand** rises from the void close behind Ojas and follows him along an easy run: flat ground, one-unit steps and one 3-unit hop with a floor 1 unit below. There are no hazards on the route. In Level 1 the hand is slower than Ojas but holds about 6 to 7 units behind him, so it is always on screen and only stopping gets Ojas caught (Level 1 has its own chase settings, `ChaseConfig_Level01`). The music crossfades to the boss track for the chase. Lighting the **Great Diya** burns the hand away and colours the whole level; then the Results screen.

- **Diyas:** 2 + Great Diya. **Light orbs:** 33. **Light Spirits:** 3 cages. **Rahu's eyes:** 2 moments, plus the chase. **Shards:** none. The spirit rating (part 2) takes their place in Level 1.
- **Goal for the player:** "I can move, I know Rahu is watching, and I want to see what's next."

**Level 2: First Shadows** (built 2026-12-04; layout `Docs/Levels/Level02_FirstShadows_Layout.txt`)

- **Teaches:** Shadow Slimes (stomp them, or Light Strike), and the new **Patrol Blade** (6.1), which can't be broken: watch it, then jump over it. About 392 units, 3 to 4 minutes for a first-time player.
- **Part A (x 0 to 92), slimes:** the first slime walks under a ledge, so the natural move is to drop onto it (stomp hint). A spike pit, a slime on a ledge and one on the floor, ledge-edge spikes and a hopping slime. Cage 1 (easy) sits above the slime lane. Rahu's eyes glance over the rooftops. **Diya 1** at x 86.
- **Part B (x 92 to 192), blades and the tower:** the first Patrol Blade is the slow variant on a wide floor with a safe ledge above it (blade hint). Then the **temple tower**: a zig-zag climb of ledges with spikes, a slow falling platform and a slime, to a top floor at height 28. An optional path leads off screen to the left to **cage 2 (well hidden)**; the clue is a short orb trail up from the top ledges and a faint gold flicker seen from below. A long drop past orbs lands at **Diya 2** (x 157). Then two blades out of step on one floor under a safe ledge.
- **Part C (x 196 to 296), two route choices:** a pit, a slime, a blade yard. **Choice 1:** a high route of falling platforms to **cage 3 (risky)**, or the low street with spikes and a slime, where a ruined house front is a **foreground fade room** (7.4) hiding 3 orbs. **Diya 3** at x 250 under Rahu's eyes. **Choice 2:** a corridor with a blade under a low ceiling, or the roof above it past a spiked swinging log. Then the one **dart shooter**, set in a pillar and firing left down the approach.
- **Part D (x 296 to 392), the hardest third:** the **gauntlet**: a blade, then a spike pit crossed on a rest pillar, falling platforms and a spiked swinging log. **Diya 4** at x 330. Rahu's eyes open wide over the last run: a spike pit, then two blades out of step on the final floor. The **Great Diya** at x 382 in front of the temple.
- **Orbs:** 61. **Spirits:** 3 cages (easy, risky, well hidden). **Diyas:** 4 + Great Diya.
- **Effects (richer than Level 1, same budgets):** blade ground sparks, dust and red chase trails, strike sparks (pooled), more ambient embers and drifting dust motes, gold clue flickers, light shafts.


**Level 3: Paths of Glow** (planned)

- **Teaches:** Light Platforms (5.3), the signature mechanic: platforms that exist only inside Ojas's glow. Uses only what Levels 1 and 2 taught around them (falling platforms, spikes, slimes); moving platforms and bats wait for Level 4.
- **Layout:** (a) a gap over a shallow floor with a faint outline; as Ojas comes near, the platform appears (hint: "Your light reveals the way"). (b) A row of Light Platforms over a shallow floor, then over spikes: keep moving. (c) Diya 1: Light Platforms near a lit Diya stay solid forever, used to open a shortcut back. (d) Light Platforms mixed with slow falling platforms, with a slime patrolling the solid ground between them. (e) Diya 2. (f) A climb up a shaft of Light Platforms (a spirit cage on a side ledge only the glow reveals) to the Great Diya.
- **Spirits:** 3 cages, one of them on a hidden Light Platform route.
- **Diyas:** 2 + Great Diya.

**Level 4: The Broken Bridge** (core: old Section 3)

- **Teaches:** falling platforms with danger, collapsing bridges, moving platforms (horizontal and vertical), the first Shadow Bat.
- **Core layout (done):** falling platforms over a ravine with a safe stone ledge to stop on, a 24-unit collapsing bridge, a horizontal mover under a Shadow Bat, a vertical mover up to a high ledge (spirit cage at its back), stairs down. A risky route of falling platforms above the bridge holds a shard. **Rahu's eyes** watch the bridge crossing.
- **To extend:** a calm opening teaching a single moving platform; a broken span of the bridge crossed on Light Platforms; and a final combined run (a collapsing bridge that feeds onto a moving platform, with a bat diving at the join).
- **Diyas:** 2 + Great Diya.

**Level 5: Temple Gate** (core: old Section 4)

- **Teaches:** crushers, dart shooters, the Shadow Spitter, cracked walls hiding secrets.
- **Core layout (done):** a covered hall with 3 crushers out of step and safe spots between them, a vertical climb past a dart shooter, a rooftop with spikes and a Spitter on a raised ledge (cage behind it). The hidden shard is in a room on the hall roof behind a cracked wall.
- **To extend:** a first single crusher with a long safe run-up; a Light Platform route over the hall roof; and a closing corridor that combines darts with crushers.
- **Diyas:** 2 + Great Diya.

**Level 6: Escape to the Great Diya** (core: old Section 5)

- **Teaches:** the Shadow Brute (dodge the charge, strike it while it is stunned) and spinning saws (static and on a rail); then combines World 1 so far.
- **Core layout (done):** a lantern-lit courtyard with a Brute, a rail saw and a half-buried saw with an optional high route over them (spirit cage), a crusher before the last Diya, then **Rahu's Shadow Chase** at full speed (about 12 to 15 s) over a collapsing bridge, falling platforms, a spike pit and a dart shooter to the Great Diya. No timed waits on the chase route.
- **To extend:** an opening that teaches a single static saw safely, a second Brute that must be turned into a wall to open a path, and a stretch of Light Platforms in the chase (they appear as Ojas runs onto them).
- **Diyas:** 2 + Great Diya.

**Level 7: The Dark Guardian (mini-boss)** (planned)

- **Tests:** jumping, timing, stomping. Story line before the level: "The Guardian of Rahu blocks the way."
- **Layout:** a short run-in (about 30 s) with one Diya, a shard on an optional ledge, then a closed arena with flat ground and two small side ledges for escaping shockwaves (Light Platforms that appear when Ojas is close). Fight as described in 6.3 (about 1 to 1.5 minutes). After the third hit the arena Diya lights itself, the arena gate opens, and a short walk leads to the Great Diya.
- **Shards:** run-in ledge, arena side ledge, awarded for winning. **Spirits:** 3 cages (run-in, arena ledge, after the gate).

**Level 8: Divine Dash** (planned)

- **Teaches:** the Dash (5.5), unlocked at the start with a short glow animation and a hint; shadow walls.
- **Layout:** (a) a shadow wall blocking the path: dash through. (b) A gap too wide to jump: jump plus dash. (c) Diya 1. (d) Bats in the way: dash through them. (e) Dash between two Light Platforms before they fade. (f) Diya 2. (g) A combined run of walls, gaps and bats to the Great Diya.
- **Shards:** path; behind a hidden shadow wall; at the end of a long dash-jump chain.

**Level 9: Pools of Night** (planned)

- **Teaches:** darkness pools, Light Burst (5.6) and Rahu's Eclipse (5.9).
- **Layout:** (a) a short darkness pool: Ojas dims, showing the energy rule; orbs after it teach refilling. (b) Diya 1; Light Burst unlocks with a hint. (c) A group of slimes beside a pool: burst them; an unlit Diya lit by a Burst opens a hidden room. (d) Diya 2. (e) The first eclipse: one slow wave with a long 5-second warning and a shelter right next to the player, then a second wave with the shelter further away. (f) An eclipse run to the Great Diya, partly over Light Platforms that dim during the eclipse.
- **Shards:** path; across a long pool, needing smart refills; hidden behind a Burst-lit Diya.

**Level 10: Rahu's Shadow (boss)** (planned)

- **Tests:** everything from World 1. Story line before the fight: "You cannot defeat the night, little light."
- **Layout:** a short run-in with one Diya, then the arena fight described in 6.4 (about 1.5 to 2 minutes).
- **Shards:** one in the run-in, one appears during phase 2, one awarded for winning.
- **After winning:** World 1 end story panel, then the World 2 teaser (locked).

**Changed from the old 10-level plan:** the old Levels 2 to 4 (Shadow Crawlers, Spikes and First Glow, Heavy Stones) are replaced by the old Level 1 sections. Pushable stone boxes and saw switches are cut from World 1 (they can return in World 2). Light Platforms are introduced in Level 3 (the signature mechanic, approved 2026-12-04) and reused in every later level; the old sections 3 to 5 become Levels 4 to 6; the Dark Guardian moves from Level 5 to 7, the Dash from Level 7 to 8, and Light Burst and the eclipse from Level 8 to 9.

### 7.4 Secret types (reusable)

- **Off-screen nook:** a path leads off the visible screen to a hidden ledge (Level 2: cage 2 above the tower). There is always a clue: a short trail of orbs leading toward it and a faint gold flicker (`GLINT` in the layout) visible from the normal route.
- **Foreground fade room:** a dark wall (a ruined house front) is drawn in front of the gameplay plane and hides a small room. It has no collider. When Ojas walks into it, the wall fades (eased, 0.35 s) to see-through with a faint outline left, revealing what is inside, and a soft chime plays the first time. It fades back when he leaves. Script `ForegroundFadeRoom`, layout code `FADE x1 x2 y1 y2`. Rule: never hide a hazard behind one (7.1 rule 4). Its Update runs only while fading.
- **Cracked wall:** see 6.1 (from Level 5).

## 8. Progression, economy and monetization

Progress comes from Surya Shards, and money comes mainly from rewarded ads. The game never blocks progress behind a payment.

### 8.1 Unlocks

- Levels unlock in order: finishing a level unlocks the next one.
- World 2 unlocks after beating Level 10 and holding at least 18 of 30 World 1 shards. This pushes some replay without forcing 100%.
- Abilities: the Dash is on from Level 1 (player's choice, 2026-12-05; Level 8 "Divine Dash" needs a new focus, for example a dash-heavy level). Light Burst unlocks by story at Level 9. Abilities stay unlocked for all levels after that.

### 8.2 Level rating

| Result | Requirement |
| --- | --- |
| Complete | Light the Great Diya |
| Shards | 0 to 3 shown as sun icons on the map |
| Best time | Saved per level, shown on the results screen |
| Perfect | All 3 shards and 0 deaths; level icon gets a gold border |

### 8.3 Currency: Light Orbs

- Light orbs collected in levels are banked as currency (first collection of each orb only, so farming one level has limits).
- Spent in the Skin Shop on cosmetic Ojas skins and trail effects. Cosmetic only, no power.
- World 1 example prices: trail colors 300, basic skins 800, special skins (Diwali Ojas, Lotus Ojas) 1,500.

### 8.4 Monetization

| Type | Where | Rule |
| --- | --- | --- |
| Rewarded ad: Revive | After a death in boss levels or after 3 deaths at one Diya | Revive at the exact death spot with full energy. Optional. |
| Rewarded ad: Double orbs | Results screen | Doubles light orbs earned in that level |
| Rewarded ad: Free skin trial | Skin Shop | Try a skin for 3 levels |
| Interstitial ad | Between levels, only after Level 4 | At most once every 3 minutes of play; never after a death; never before a boss |
| Remove Ads | Shop | One purchase, about Rs 149 (US$ 2.99 abroad); removes interstitials, keeps optional rewarded ads |
| Skin packs | Shop | About Rs 79 to Rs 199 for themed cosmetic packs |

Monetization rules:

- No ads during the first session (Levels 1 to 3).
- Ads never interrupt gameplay.
- Payments are never needed to finish the game.
- Prices are final only after a market check before launch.

## 9. UI and UX

The player reaches gameplay in 2 taps from launch (Play, then a level), and every screen fits the dark-gold visual style.

### 9.1 Screens

| Screen | Contents | Goes to |
| --- | --- | --- |
| Splash | Studio logo, then OJAS logo with glow (max 3 s total) | Main Menu (first launch: Intro Story) |
| Intro Story | 3 story panels; Skip button | Level 1 directly |
| Main Menu (built) | Painted menu (knight on the cliff, eclipsed sun, temple). Play, Continue, Levels, Settings, Credits, Exit. Play starts the first unfinished level; Continue returns to the last level played (dimmed on a fresh install). Flickering diya flames, glowing title and drifting embers. Progress (unlocked levels, completed levels, last level) is saved to progress.json with atomic writes | Level, Levels, Settings, Credits; later World Map, Skin Shop |
| Levels (built, simple) | One row per level; locked levels dimmed; until the World Map exists | Level, Main Menu |
| Credits (built, simple) | Names and thanks | Main Menu |
| World Map | Path of 10 level nodes over the village; shards per level; locked World 2 | Level (gameplay), Main Menu |
| Gameplay HUD | Move, Jump, Strike, Dash, Burst buttons; Pause; energy bar (top-left); shard counter (3 small suns) | Pause, Results, Death |
| Pause (built) | Pause button top-right (Esc / P / gamepad Start). Resume, Restart, Settings, Main Menu. Time and level music freeze; auto-pauses when the app is sent to the background | Gameplay, Settings, Main Menu (later World Map) |
| Death | Instant respawn at last Diya (no screen). Boss levels: optional Revive ad prompt for 3 s | Gameplay |
| Results | Level name; time, deaths, light orbs (collected / placed), spirits freed x/3 (built); later: spirit rating (part 2), shards, Map button, Double orbs (ad). Replay and Next (after the last built level, Next becomes Main Menu). Fades in after the Great Diya colour wave | Next level, same level, World Map |
| Skin Shop | Ojas preview, skins grid, prices, trial button | Main Menu |
| Settings (built: music, sound, vibration, screen shake, graphics Auto/Low/Medium/High) | Music volume, SFX volume, vibration, screen shake, button size and layout, quality (Low/Medium/High), language, privacy policy, restore purchases | Previous screen |

### 9.2 HUD rules

- The HUD shows only what the player needs: buttons, pause, shards, and the energy bar (light energy = health,
  top-left). Enemies with more than 1 health show small red pips over their heads for a moment after each hit.
- All HUD elements stay inside the phone's safe area (notches and rounded corners).
- Tutorial hints appear as small glowing text near the relevant object, never as pop-up windows, and fade after the player performs the action.

### 9.3 UX rules

- Every button responds within 100 ms with a press animation and a click sound.
- Every screen transition is a 0.25 s fade or slide with easing.
- The game auto-pauses when the app loses focus (calls, notifications).
- Text sizes: at least 28 px for body text and 40 px for buttons on a 1080p screen.
- Language: English at launch; Hindi added before the India push. All text lives in a localization table from day one.

## 10. Art direction

OJAS uses a minimal silhouette style: a black-and-gray world, a single golden light, and color that returns only where light has been. Most visuals are made from simple shapes, lights, shaders and particles.

### 10.1 Style rules

1. **Silhouettes first.** Ground, platforms, trees, temples and enemies are flat black or dark-gray shapes with no texture detail.
2. **Gold means good, red means danger.** Ojas, Diyas, shards and orbs are gold or warm white. Every hazard and enemy carries red.
3. **Color is a reward.** Before a Diya is lit, the area is grayscale. After, it shows its true colors.
4. **Readable at a glance.** Gameplay objects (platforms, hazards) always contrast with backgrounds. Backgrounds are lighter gray and blurred.

### 10.2 Palette

| Use | Color | Hex |
| --- | --- | --- |
| Foreground (ground, enemies) | Near black | #0D0D10 |
| Background layers | Grays | #2A2A30 to #6B6B73 |
| Ojas, Diyas, shards | Divine gold | #FFC24A |
| Light glow | Warm white | #FFF1C9 |
| Danger (eyes, spikes, saws) | Ember red | #E5332A |
| Restored world: sky | Dawn blue | #7FB8E6 |
| Restored world: plants | Fresh green | #6CC24A |
| Restored world: flowers and cloth | Marigold orange | #F29C1F |

### 10.3 Asset list for World 1

| Asset | Method | Source |
| --- | --- | --- |
| Ojas body, eyes, glow | Circle sprite + Light2D + glow material | Made in Unity (Claude) |
| Ground and platforms | Sprite Shape / Tilemap with black tiles | Made in Unity (Claude) |
| Spikes, saws, boxes, switches | Simple vector shapes (SVG) | Claude writes SVG; touch up in Inkscape |
| Diya (small and Great) | Vector lamp + flame particles + Light2D | Claude SVG + particles |
| Shadow Slime, Bat | Vector blob shapes, animation by code (squash, flap) | Claude SVG + code animation |
| Dark Guardian | Vector body parts, animated by code | Claude + manual polish |
| Rahu's Shadow | Large vector silhouette + smoke particles + glow cracks | Claude + manual polish; optional artist |
| Village backgrounds (3 parallax layers) | Silhouette houses, trees, temple | Free silhouette packs (itch.io, Kenney) |
| Rahu's hand (chase) | Large silhouette hand + smoke particles + red glow in the palm creases | Claude (generated) + manual polish |
| Rahu's eyes | Pair of huge eye sprites with lids, set into the far cloud layer | Claude (generated) |
| Spirit cages, Light Spirits | Small cage silhouette with red bars; gold wisp with tiny wings; star sprite | Claude (generated) |
| Hanging lanterns | Unlit gray lantern sprite + warm glow sprite (no Light2D) | Claude (generated) |
| UI (buttons, panels, icons) | UI Toolkit + SVG icons | Claude |
| Story panels (5 total) | Silhouette illustrations | Free packs + manual composition, or an artist |
| App icon, store art | Polished illustration of Ojas | Manual, or a small artist commission |

### 10.4 Shaders and materials

- **Ojas glow:** emissive gold with a gentle 1.5 s pulse.
- **Grayscale-to-color:** one global post effect (see 5.8).
- **Light Platform reveal:** dissolve edge with gold sparkle when appearing and fading.
- **Darkness pool:** animated noise swirl, black with faint purple edges.
- **Eclipse wave:** dark front with a red glowing edge and distortion.
- **Hit flash and death dissolve:** shared material for all enemies.
- **Post-processing (mobile safe):** Bloom and Vignette only. Disabled on Low quality.

### 10.5 VFX list

| Effect | Trigger | Particle budget |
| --- | --- | --- |
| Ojas trail | While moving | 20 |
| Landing dust | Landing after a fall over 2 units | 8 |
| Jump puff | Jump | 6 |
| Stomp burst | Enemy stomped | 15 |
| Orb collect sparkle | Light orb collected | 10 |
| Shard collect | Shard collected (plus a small screen flash) | 25 |
| Diya flame | Lit Diya, looping | 12 |
| Color wave edge | Diya lit | 30 |
| Death sparks | Ojas dies | 25 |
| Dash streak | Dash | 15 |
| Light Burst ring | Burst | 30 |
| Smoke | Enemies, Rahu, looping | 10 per enemy, 40 for Rahu |
| Light Strike slash | Strike | 1 to 3 (one arc sprite plus sparks) |
| Strike hit spark | Strike lands | 8 |
| Cage break | Spirit cage broken | 12 |
| Spirit trail | Freed spirit following Ojas, then rising | 10 |
| Lantern flare | Lantern lights up | 6 |
| Rahu's hand smoke | During the chase | 30 |

### 10.6 World reactions (atmosphere, no gameplay effect)

- **Hanging lanterns:** paper and brass lanterns hang along village streets and rooftops. Unlit they are dark gray. When Ojas passes within 3 units, each one lights with a small flare and a soft tick, giving a warm glow (a glow sprite, not a Light2D, to stay inside the 4-light budget). Rows of them light up one by one as Ojas runs, and they stay lit, so the path behind him glows.
- **Rahu's eyes:** 2 to 3 times per level, at fixed points, a pair of huge red eyes opens in the far background clouds. They open over 1.5 s, slowly follow Ojas for about 2 s, then close and fade over 1.5 s, with a low rumble. They are dim and sit behind the fog, so they never compete with real hazards. Each moment plays once per level, not again after a death.
- **Rahu's Shadow Chase look:** the screen darkens behind the hand with a soft gradient that follows its leading edge, smoke trails from its fingers, and its palm creases glow red.

## 11. Audio direction

Music is calm and mythic in the dark, and swells into warmth when light returns. Sound effects are soft, clear and never harsh.

### 11.1 Music

| Track | Used in | Mood and instruments | Length |
| --- | --- | --- | --- |
| Main theme | Main Menu, World Map | Hopeful: bansuri flute, soft tanpura drone, light strings | 1:30 loop |
| Dark village | Levels 1 to 6, 8 and 9 | Quiet and mysterious: low drone, sparse flute, soft bells | 2:00 loop |
| Light layer | Added on top when a Diya is lit | Warm strings and santoor; fades in over 2 s | Same loop length as Dark village |
| Guardian | Level 7 | Heavy: tabla, low drums | 1:30 loop |
| Rahu | Level 10 | Epic: dhol, choir "aah", deep brass | 2:30 loop with phase changes |
| Victory sting | Results screen | Short rising flute and bells | 4 s |

The light layer is a separate stem that plays in sync with the dark track. Lighting a Diya raises its volume, so the music itself "turns on the light".

**Music sets.** The level music comes in two sets the player can choose between (Settings, later); the default is set in the SoundLibrary (currently Classic):

| Set | Dark layer | Light layer |
| --- | --- | --- |
| Classic | The original Dark village and Light layer tracks (kept unchanged) | As above |
| Shadow | Original, generated in code (OJAS/Audio/Generate Shadow Music): a deep D drone with slow beating, hollow wind, an eerie hummed "oo" voice that drifts by a semitone and a tritone, rare distant metallic pings and far-off knocks, long echoes and a large dark reverb. Minimal and mostly near-silence; isolation and suspense rather than a tune. 2:00 seamless loop | A warm, soft D-major pad with faint high glints, same length, fades in when a Diya is lit |

### 11.2 Sound effects

| Sound | Notes |
| --- | --- |
| Roll | Soft hum that rises in pitch with speed |
| Jump / land | Small "bwip" / soft thud |
| Stomp | Squish plus a chime |
| Orb collect | Bell note; pitch rises with each orb in a quick chain |
| Shard collect | Bright chord |
| Diya light | Fire whoosh plus temple bell |
| Hurt | Muffled hit plus short low tone |
| Death | Glass-like shimmer burst |
| Dash | Air whoosh |
| Light Burst | Deep "whum" plus sparkle |
| Eclipse warning | Rising drum roll |
| Eclipse pass | Deep wind roar |
| Saw | Looping metal whirr (3D sound, louder when near) |
| Enemy wind-up | Short growl, before every attack |
| UI tap / back | Soft clicks |

### 11.3 Sources and rules

- Free sources: Pixabay Music and Sound Effects, Freesound.org (check each license; keep a credits list).
- Music: Vorbis, streamed. SFX: ADPCM, mono, loaded in memory.
- Maximum 16 sounds playing at once; audio sources are pooled.
- Every volume level is adjustable in Settings, and audio respects the phone's silent mode on iOS.

## 12. Technical design

OJAS runs on Unity 6 with URP 2D, uses data-driven levels and pooled objects, and must hold 60 FPS on a mid-range Android phone. The project rules file (CLAUDE.md in the project root) enforces these rules for every Claude Code session.

### 12.1 Project setup

| Setting | Value |
| --- | --- |
| Unity version | Unity 6 LTS (latest patch) |
| Template | Universal 2D (URP 2D Renderer) |
| Scripting backend | IL2CPP, ARM64 only (Android) |
| Min Android version | Android 8.0 (API 26) |
| Target API | Latest required by Google Play |
| Input | Unity Input System package |
| Version control | Git + Git LFS for art and audio; .gitignore for Unity |
| Packages | URP, 2D Sprite Shape, 2D Tilemap, Input System, Cinemachine, TextMeshPro, Localization, Addressables (later) |
| Claude integration | Claude Code + MCP for Unity (CoplayDev) |

### 12.2 Folder structure

```
Assets/
  _Project/
    Art/          Sprites, SVG, Materials, Shaders, VFX
    Audio/        Music, SFX, Mixers
    Data/         Configs (ScriptableObjects), Levels, Localization
    Prefabs/      Player, Obstacles, Enemies, Collectibles, UI, Systems
    Scenes/       Boot, MainMenu, WorldMap, Levels/Level_01..Level_10
    Scripts/
      Core/       GameManager, SceneLoader, ServiceLocator, Events
      Player/     OjasController, OjasLight, OjasEnergy, OjasAbilities, OjasVisuals
      World/      Diya, LightPlatform, ColorRestoreController, EclipseController
      Obstacles/  Spikes, Saw, SawSwitch, MovingPlatform, FallingPlatform, PushBox, DarknessPool, ShadowWall
      Enemies/    EnemyBase, ShadowSlime, ShadowBat, DarkGuardian, RahuShadowBoss
      Systems/    LevelManager, SaveSystem, AudioManager, PoolManager, InputReader, CameraController
      UI/         Screens, HUD, Buttons
      Services/   IAdsService, IAnalyticsService, IIAPService (+ implementations)
  Plugins/
  ThirdParty/
```

### 12.3 Core scripts and responsibilities

| Script | Responsibility |
| --- | --- |
| GameManager | Holds game state (Boot, Menu, Playing, Paused, Results); survives scene loads |
| SceneLoader | Async scene loading with a fade; never freezes the screen |
| LevelManager | Starts a level, tracks shards, time, deaths, active checkpoint; ends the level |
| OjasController | Physics movement, jump (coyote time, buffer), reads input from InputReader |
| OjasLight | Glow radius, Light2D, trigger circle that activates Light Platforms |
| OjasEnergy | Energy value, drains and refills, events: OnEnergyChanged, OnEnergyEmpty |
| OjasAbilities | Dash and Light Burst, unlock flags, the dash's 30 s recharge |
| Diya | Checkpoint trigger, lights itself, raises OnDiyaLit(position) |
| ColorRestoreController | Listens to OnDiyaLit, drives the global grayscale shader |
| LightPlatform | Fades and enables its collider when inside any glow; grace timer |
| EclipseController | Runs eclipse timing from level data; warning, wave, shelter checks |
| EnemyBase | Shared health, damage, stomp detection, death to pool |
| PoolManager | Object pools for VFX, orbs, enemies, audio sources |
| SaveSystem | JSON save with atomic writes, backup copy, version number |
| AudioManager | Music stems (dark + light layer), pooled SFX |
| CameraController | Cinemachine follow with look-ahead, screen shake, boss framing |

### 12.4 Data (ScriptableObjects)

- **OjasConfig:** all movement, light, energy and ability values from section 5.
- **ObstacleConfig / EnemyConfig:** one asset per type with the values from section 6.
- **LevelData:** level id, scene name, eclipse timer and direction, music, shard ids, par time, unlock rules.
- **WorldData:** list of LevelData, required shards to unlock the next world.

Designers tune the game by editing these assets, never by changing code.

### 12.5 Save data

Saved as JSON in Application.persistentDataPath:

- Save version number
- Unlocked levels; shards per level (bit flags); best time and death count per level
- Light orbs banked; owned skins; equipped skin
- Settings (volumes, controls layout, quality, language)
- Purchases flag (Remove Ads), verified again on launch

Write safely: save to a temp file, then replace the real file; keep one backup. If the file is unreadable, restore the backup; if that fails too, start fresh and log the error. Save after every level, every purchase, every settings change, and on app pause.

### 12.6 Performance budgets

| Budget | Target |
| --- | --- |
| Main target device | 4 GB RAM Android phone (Medium quality) |
| Frame rate | High: 60 FPS on 6 GB+ phones. Medium: 60 FPS target on 4 GB phones, never below 45 FPS. Low: 30 FPS on 3 GB and below |
| Runtime memory | Under 350 MB |
| Download size | Under 80 MB (AAB) |
| Level load | Under 2 s |
| Draw calls | Under 100 per frame |
| Active 2D lights on screen | 4 or fewer |
| Particles alive at once | Under 300 total |
| Garbage per frame in gameplay | 0 bytes |

### 12.7 Stability and crash prevention

- No Instantiate or Destroy during gameplay; everything that spawns repeatedly is pooled.
- No allocations in Update loops (no LINQ, no string building, no GetComponent or Find).
- Every serialized reference is checked in Awake; missing ones log a clear error instead of crashing.
- Events are unsubscribed in OnDisable.
- Low-memory warnings clear pools and unload unused assets.
- Ads, analytics and purchases sit behind interfaces; offline or failing services never block the game.
- Crash and error reporting through Unity Cloud Diagnostics or Firebase Crashlytics from the first test build.

### 12.8 Quality presets

| Preset | Auto-selected when | Differences |
| --- | --- | --- |
| Low | 3 GB RAM or less | No post-processing, reduced particles (about half, lower caps), 2 lights max, 30 FPS cap. Must never crash |
| Medium (default) | Over 3 GB and under 6 GB RAM (the main 4 GB target) | Rich but optimized effects: bloom on, full particle effects with mobile caps, 4 lights max, 60 FPS target, never below 45 FPS |
| High | 6 GB RAM or more | Full effects: bloom + vignette, all particles at full counts, 60 FPS |

Every particle effect reads its counts from config and scales them by the active preset. The player can change the preset in Settings; the "Low Quality" toggle selects Low.

### 12.9 Third-party services (added in Milestone 4)

- Ads: Unity LevelPlay or Google AdMob (one provider, chosen before integration).
- Analytics: Firebase Analytics. Events: level\_start, level\_complete, level\_fail (with Diya index), shard\_collected, ad\_shown, ad\_rewarded, purchase.
- Purchases: Unity IAP.

## 13. Production roadmap

World 1 is planned as six milestones over about 14 weeks for one developer working with Claude Code. Each milestone ends with a gate; if the gate fails, fix it before moving on.

| Milestone | Weeks | Focus | Exit gate |
| --- | --- | --- | --- |
| M1 Prototype | 1-2 | Ojas movement, glow, Light Platforms (grey boxes) | Rolling and glow feel fun |
| M2 Vertical slice | 3-5 | Levels 1-3 with final art, VFX and audio | 5 testers finish Levels 1-3 |
| M3 Content | 6-9 | Levels 4-10, Dark Guardian and Rahu bosses | World 1 playable start to end |
| M4 Systems | 10-11 | Menus, save, skins, ads, analytics, IAP | Full game loop works offline |
| M5 Polish and QA | 12-13 | Performance passes, bug fixing, device tests | No crashes on 3 test phones |
| M6 Soft launch | 14+ | Google Play India, then measure and iterate | Day-1 retention 35% or more |

Week estimates assume roughly 3 to 4 hours of work a day and will shift after M1 shows the real pace.

### Milestone task lists

**M1 Prototype (weeks 1 to 2)**

- [ ] Unity 6 URP 2D project, Git repository, CLAUDE.md rules file, MCP for Unity connected
- [ ] OjasController: roll, jump, coyote time, jump buffer
- [ ] OjasLight glow and LightPlatform mechanic
- [ ] Diya checkpoint and respawn
- [ ] One grey-box test level with gaps, spikes and Light Platforms
- [ ] Build and test on a real Android phone

**M2 Vertical slice (weeks 3 to 5)**

- [ ] ColorRestoreController and grayscale shader
- [ ] Ojas visuals, trail, squash and stretch, all player VFX
- [ ] Shadow Slime enemy
- [ ] Levels 1 to 3 built and polished
- [ ] Music stems (dark + light layer) and core SFX
- [ ] Camera controller with look-ahead
- [ ] Play-test with 5 people; note where they get stuck

**M3 Content (weeks 6 to 9)**

- [ ] Push box, moving and falling platforms, shadow walls, darkness pools, saws and switches
- [ ] Shadow Bat, Dark Guardian, Rahu's Shadow
- [ ] Divine Dash, Light Burst, energy meter, eclipse system
- [ ] Levels 4 to 10
- [ ] Intro and boss story panels

**M4 Systems (weeks 10 to 11)**

- [ ] Main Menu, World Map, Pause, Results, Settings, Skin Shop
- [ ] SaveSystem with backup
- [ ] Ads, analytics and IAP behind interfaces
- [ ] Localization table (English; Hindi strings prepared)

**M5 Polish and QA (weeks 12 to 13)**

- [ ] Profiler pass on a low-end phone; meet every budget in 12.6
- [ ] Quality presets and auto-detection
- [ ] Full test pass (section 14) and bug fixing
- [ ] App icon, store screenshots, short trailer, privacy policy

**M6 Soft launch (week 14 onward)**

- [ ] Release on Google Play in India (and optionally CrazyGames for web)
- [ ] Watch analytics for 2 weeks; fix the levels where most players quit
- [ ] Decide: improve and scale, or change direction

## 14. QA, KPIs, risks and glossary

The game is tested on real low-end phones throughout development, and success is judged by retention numbers in soft launch.

### 14.1 Test devices

| Tier | Example spec | Purpose |
| --- | --- | --- |
| Low | 3 GB RAM or less, older Android 8 to 10 phone | Low quality: 30 FPS or better, never crashes |
| Mid | 4 GB RAM, recent budget phone | Main target, Medium quality: 60 FPS, never below 45 FPS |
| High | 6 GB RAM or more | Check all effects on High quality at 60 FPS |

### 14.2 Test checklist (every milestone)

- [ ] Every level can be finished, with all 3 shards collectable
- [ ] Every Diya saves and respawns correctly
- [ ] Light Platforms never vanish under Ojas
- [ ] No way to get stuck in walls or fall out of the level
- [ ] Pause, phone call, notification, screen lock and app switch all resume correctly
- [ ] Save survives force-close during play and during saving
- [ ] Game works with no internet (ads and analytics fail quietly)
- [ ] Unity console shows no errors in a full playthrough
- [ ] Profiler: zero garbage per frame in gameplay; memory under 350 MB
- [ ] 30-minute play session without frame rate dropping (no memory leak)
- [ ] Buttons usable on small (5.5 inch) and large (6.8 inch) screens, including notch phones

### 14.3 Soft launch KPIs

| Metric | Target | What it tells us |
| --- | --- | --- |
| Day-1 retention | 35% or more | First impression and fun of the core mechanic |
| Day-7 retention | 12% or more | Whether the levels stay interesting |
| Level 3 completion | 70% of new players | Onboarding works |
| Level 10 completion | 25% of new players | Difficulty curve is fair |
| Average session | 8 minutes or more | Engagement |
| Crash-free users | 99.5% or more | Stability |
| Store rating | 4.3 or more | Overall quality |

### 14.4 Risks and responses

| Risk | Impact | Response |
| --- | --- | --- |
| Looks like another Red Ball clone in store screenshots | Few downloads | Lead every screenshot and trailer with the color-restore moment and Light Platforms |
| Touch controls feel slippery | Bad reviews, early quitting | Tune acceleration and air control early in M1; offer button size and layout settings |
| Light Platform collider logic feels unfair | Frustration | 0.4 s grace time; never remove a platform under Ojas; test with new players |
| Scope grows | Never ships | Lock World 1 at 10 levels; new ideas go to a World 2 list |
| Low ad revenue in India | Low income | Web portals and global release after soft launch; Remove Ads and skins |
| Performance on cheap phones | Lag, crashes, uninstalls | Test on a low-end phone from M1; follow CLAUDE.md rules |
| Cultural accuracy of Rahu and Diyas | Negative feedback | Respectful tone; review story text with people familiar with the mythology |

### 14.5 Glossary

| Term | Meaning |
| --- | --- |
| Ojas | The player character, a divine orb of light. Sanskrit for vital energy |
| Rahu | The villain, the shadow demon who swallows the Sun in Indian mythology |
| Diya | Clay oil lamp. Used as checkpoints; the Great Diya ends each level |
| Surya Shard | Collectible piece of the Sun Stone; 3 per level |
| Tejas Gem | Rare hidden collectible that unlocks lore and a secret skin |
| Light Platform | A platform that is solid only inside light |
| Eclipse wave | Timed sweep of darkness that the player must shelter from |
| Color wave | The visual effect that restores color when a Diya is lit |
| Coyote time | Short time after leaving a ledge in which a jump still works |
| Jump buffer | Short time before landing in which a pressed jump is remembered |
| Object pooling | Reusing objects instead of creating and destroying them, to avoid lag |
| MCP | Model Context Protocol: the connection that lets Claude Code work inside Unity |
