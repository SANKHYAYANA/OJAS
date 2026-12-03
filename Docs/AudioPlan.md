# OJAS — Audio Plan (World 1)

Chosen from the downloaded CC0 audio (see `Docs/Credits.txt`). There is no SoundLibrary asset yet, so this
list is the mapping to use when it is created. Picks were made **by file name**, not by listening: audition
each one in Unity and swap for an alternate if it doesn't fit. GDD 11.2 describes the intended sound.

Paths are relative to `Assets/_Project/Audio/`.

## Sound effects

| Event | Chosen file | Alternates | GDD 11.2 target | Notes |
| --- | --- | --- | --- | --- |
| Jump | `SFX/Kenney/Digital Audio/phaseJump1.ogg` | `phaseJump2`–`phaseJump5` | Small "bwip" | |
| Land | `SFX/Kenney/Impact Sounds/impactSoft_medium_000.ogg` | `impactSoft_medium_001`–`004`, `impactGeneric_light_000` | Soft thud | Randomize between the 5 variants |
| Slide | `SFX/Kenney/Casino Audio/card-slide-1.ogg` | `card-slide-2`–`8` | Soft hum rising in pitch with speed | Only a short swish for starting to slide. **No looping hum available.** |
| Orb collect | `SFX/Kenney/Interface Sounds/glass_001.ogg` | `glass_002`–`006`, `Digital Audio/tone1` | Bell note; pitch rises in a quick chain | Raise pitch per orb in code |
| Shard collect | `SFX/Kenney/Digital Audio/threeTone1.ogg` | `powerUp1`–`powerUp12`, `threeTone2` | Bright chord | |
| Diya light | `SFX/Kenney/Impact Sounds/impactBell_heavy_000.ogg` | `impactBell_heavy_001`–`004`, `Interface Sounds/bong_001` | Fire whoosh plus temple bell | Bell only; **fire whoosh missing** |
| Death | `SFX/Kenney/Impact Sounds/impactGlass_heavy_000.ogg` | `impactGlass_heavy_001`–`004` | Glass-like shimmer burst | |
| Respawn | `SFX/Kenney/Digital Audio/phaserUp1.ogg` | `phaserUp2`–`7`, `Interface Sounds/maximize_001` | (small sparkle) | |
| UI click | `SFX/Kenney/Interface Sounds/click_001.ogg` | `click_002`–`005`, `select_001` | Soft click | UI back: `back_001.ogg` |

## Music

| Use | Chosen file | Notes |
| --- | --- | --- |
| Dark layer (levels) | `Music/a_newcomer_main_layer.wav` | "A Newcomer" by emmntt: Indian loop made as 2 synced layers |
| Light layer (levels) | `Music/a_newcomer_extra_layer.wav` | Same length and tempo as the dark layer, so it can fade in on top when a Diya is lit (GDD 11.1) |
| Menu / World Map | `Music/first_light_particles.mp3` | Calm atmospheric piano. Not a seamless loop: needs a short crossfade or a loop point |
| Boss (Rahu, Level 10) | `Music/dramatic_boss_encounter.mp3` | Drums and violin, mixed raw: the author suggests adding reverb |
| Victory jingle | `SFX/Kenney/Music Jingles/Steel jingles/jingles_STEEL00.ogg` | Alternates: `Pizzicato jingles/jingles_PIZZI00`–`16` |
| Spare / alternate level track | `Music/mystical_enigmatic_background_music.mp3` | Arabic/Indian style; could be the World Map or Guardian (Level 5) theme |

## Still missing (from GDD 11.1 / 11.2)

- Sliding hum that loops and rises in pitch with speed
- Fire whoosh for lighting a Diya (the bell is covered)
- Hurt (muffled hit plus low tone)
- Dash whoosh, Light Burst "whum"
- Eclipse warning drum roll and eclipse wind roar
- Saw whirr loop, enemy wind-up growl, stomp squish
- Guardian (Level 5) theme with tabla
- A flute-led menu theme (GDD 11.1 asks for bansuri; current pick is piano)

## Import settings (applied automatically)

`Assets/_Project/Scripts/Editor/AudioImportRules.cs` applies GDD 11.3 on import:

- `Audio/Music/`: Streaming, Vorbis (quality 50), stereo, load in background.
- `Audio/SFX/`: Decompress On Load, ADPCM, forced mono.

## Repository size note

The two "A Newcomer" layers are uncompressed WAV (21.7 MB each). Unity compresses them to Vorbis in builds,
so the APK is not affected, but they add about 43 MB to the git repository. GDD 12.1 plans Git LFS for art and
audio; set it up (`git lfs track "*.wav" "*.mp3" "*.ogg"`) before committing these files, or convert them
to .ogg with an audio tool first.
