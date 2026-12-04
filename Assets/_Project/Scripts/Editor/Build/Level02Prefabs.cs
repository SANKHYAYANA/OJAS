using System.IO;
using Ojas.Systems;
using Ojas.World.Traps;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

namespace Ojas.EditorTools.Build
{
    /// <summary>
    /// New assets for Level 2 only (Level 1's prefabs are never rebuilt here):
    /// - the Patrol Blade prefab (GDD 6.1) with its config, generated hub sprite, ground sparks, chase trail and
    ///   strike-spark burst;
    /// - a generated, seamless blade whine loop wired into the SoundLibrary;
    /// - a Sprite Atlas for the new trap sprites.
    /// Every effect's values live in VfxConfig (added the first time, tuned there afterwards).
    /// </summary>
    public static class Level02Prefabs
    {
        public const string BladePrefab = "Obstacles/PatrolBlade";
        public const string StrikeSparks = "VFX_BladeStrikeSparks";
        const string HubSprite = "Traps/PatrolBlade_Hub";
        const string WhinePath = "Assets/_Project/Audio/SFX/Generated/Blade_Whine_Loop.wav";
        const string AtlasPath = "Assets/_Project/Art/Atlases/Atlas_Traps_Level02.spriteatlas";

        /// <summary>Pools Level 2 adds on top of the shared list (name, prewarm, max).</summary>
        public static readonly (string name, int prewarm, int max)[] ExtraPools = { (StrikeSparks, 2, 3) };

        [MenuItem("OJAS/Build/Level 02 Prefabs (Patrol Blade)")]
        public static void BuildMenu() => Debug.Log("[Level02Prefabs] " + Build());

        public static string Build()
        {
            if (Application.isPlaying) return "Stop Play mode first.";
            var cfg = OjasPrefabFactory.Config<PatrolBladeConfig>("PatrolBladeConfig");
            EditorUtility.SetDirty(cfg);
            MakeHubSprite();
            MakeWhine();
            MakeStrikeSparks();
            MakeBlade(cfg);
            MakeAtlas();
            AssetDatabase.SaveAssets();
            return "Built the Patrol Blade prefab, its effects, the whine loop and the Level 2 trap atlas.";
        }

        // ------------------------------------------------------------------ prefab
        static void MakeBlade(PatrolBladeConfig cfg)
        {
            var go = OjasPrefabFactory.Root("PatrolBlade", OjasPrefabFactory.Hazard);
            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = cfg.hitRadius;

            // Rolling blade (the saw art scaled to the config radius; the saw sprite is 1.5 units across).
            var blade = OjasPrefabFactory.Sprite(go.transform, "Blade", "Traps/Saw", Vector3.zero, OjasPrefabFactory.OrderTraps + 1, OjasPrefabFactory.WorldUnlit);
            float bladeScale = cfg.radius * 2f / Mathf.Max(0.01f, blade.sprite.bounds.size.x);
            var bladeRoot = OjasPrefabFactory.Child(go.transform, "BladeRoot", Vector3.zero);
            blade.transform.SetParent(bladeRoot.transform, false);
            blade.transform.localScale = new Vector3(bladeScale, bladeScale, 1f);

            // Hub with an eye-slot (does not roll): a red glow sits behind the slot and shows through it.
            var eye = OjasPrefabFactory.Sprite(go.transform, "EyeSlotGlow", "Features/Glow_Soft", Vector3.zero, OjasPrefabFactory.OrderTraps + 2,
                AssetDatabase.LoadAssetAtPath<Material>(OjasPrefabFactory.Mats + "VFX_GlowAdd.mat"));
            eye.transform.localScale = new Vector3(0.75f, 0.45f, 1f);
            eye.color = new Color(1f, 0.16f, 0.1f, 0.3f);
            OjasPrefabFactory.Sprite(go.transform, "Hub", HubSprite, Vector3.zero, OjasPrefabFactory.OrderTraps + 3, OjasPrefabFactory.WorldUnlit);

            // Ground sparks at the contact point (aimed against the travel direction by the script).
            var sparks = OjasPrefabFactory.Loop(go.transform, "GroundSparks", new Vector3(0f, -cfg.radius + 0.05f, 0f), "Blade_GroundSparks",
                new VfxSpec { material = "VFX_Spark", rate = 18f, lifetime = new Vector2(0.1f, 0.24f), speed = new Vector2(2.5f, 5f), size = new Vector2(0.08f, 0.16f),
                    colorA = new Color(1f, 0.78f, 0.45f), colorB = new Color(1f, 0.45f, 0.2f), radius = 0.05f, gravity = 1.4f, coneAngle = 30f, stretch = true,
                    maxParticles = 10, sortingOrder = OjasPrefabFactory.OrderTraps + 4 });
            // Dust kicked up behind it (soft, low), off on Low quality.
            OjasPrefabFactory.Loop(go.transform, "Dust", new Vector3(0f, -cfg.radius + 0.1f, 0f), "Blade_Dust",
                new VfxSpec { material = "VFX_Smoke", rate = 3f, lifetime = new Vector2(0.5f, 0.9f), speed = new Vector2(0.2f, 0.5f), size = new Vector2(0.3f, 0.55f),
                    colorA = new Color(0.5f, 0.48f, 0.45f, 0.35f), colorB = new Color(0.3f, 0.29f, 0.28f, 0.3f), radius = 0.3f, gravity = -0.05f, rotation = 360f,
                    maxParticles = 6, sortingOrder = OjasPrefabFactory.OrderTraps - 1 }, offOnLow: true);
            // Red trail while chasing (Rahu's energy is the only red).
            var trail = OjasPrefabFactory.Loop(go.transform, "ChaseTrail", Vector3.zero, "Blade_ChaseTrail",
                new VfxSpec { material = "VFX_GlowDot", ratePerUnit = 6f, lifetime = new Vector2(0.3f, 0.5f), speed = new Vector2(0f, 0.2f), size = new Vector2(0.25f, 0.45f),
                    colorA = new Color(0.95f, 0.18f, 0.12f, 0.75f), colorB = new Color(1f, 0.35f, 0.15f, 0.6f), radius = 0.4f,
                    maxParticles = 24, sortingOrder = OjasPrefabFactory.OrderTraps });
            var trailMain = trail.main;
            trailMain.playOnAwake = false;

            var pb = go.AddComponent<PatrolBlade>();
            OjasPrefabFactory.Set(pb, "config", cfg);
            OjasPrefabFactory.Set(pb, "blade", bladeRoot.transform);
            OjasPrefabFactory.Set(pb, "bladeRenderer", blade);
            OjasPrefabFactory.Set(pb, "eyeSlot", eye);
            OjasPrefabFactory.Set(pb, "groundSparks", sparks);
            OjasPrefabFactory.Set(pb, "chaseTrail", trail);
            OjasPrefabFactory.Set(pb, "strikeSparks", OjasPrefabFactory.Vfx(StrikeSparks));
            OjasPrefabFactory.Save(go, OjasPrefabFactory.Prefabs + BladePrefab + ".prefab");
        }

        /// <summary>Pooled burst when Light Strike glances off: hot sparks plus a short white flash.</summary>
        static void MakeStrikeSparks()
        {
            var go = new GameObject(StrikeSparks);
            VfxSpec root = OjasPrefabFactory.Spec(StrikeSparks, new VfxSpec
            {
                material = "VFX_Spark", count = 16, lifetime = new Vector2(0.15f, 0.35f), speed = new Vector2(4f, 8f), size = new Vector2(0.1f, 0.2f),
                colorA = new Color(1f, 0.85f, 0.55f), colorB = new Color(1f, 0.5f, 0.2f), radius = 0.05f, gravity = 1.2f, stretch = true, maxParticles = 20,
            });
            OjasPrefabFactory.Particles(go, root, false);
            VfxSpec flash = OjasPrefabFactory.Spec(StrikeSparks + "/Flash", new VfxSpec
            {
                material = "VFX_GlowAdd", count = 1, lifetime = new Vector2(0.1f, 0.14f), speed = Vector2.zero, size = new Vector2(1.2f, 1.5f),
                colorA = new Color(1f, 0.95f, 0.8f, 0.9f), colorB = new Color(1f, 0.85f, 0.6f, 0.8f), radius = 0.01f, maxParticles = 1,
            });
            OjasPrefabFactory.Particles(OjasPrefabFactory.Child(go.transform, "Flash", Vector3.zero), flash, false);
            var main = go.GetComponent<ParticleSystem>().main;
            main.duration = Mathf.Max(root.delay + root.lifetime.y, flash.delay + flash.lifetime.y);
            go.AddComponent<PooledVfx>();
            OjasPrefabFactory.Save(go, OjasPrefabFactory.VfxDir + StrikeSparks + ".prefab");
        }

        // ------------------------------------------------------------------ hub sprite
        /// <summary>Dark hub disc with a thin red-hot rim and a horizontal eye-slot cut through it (generated once).</summary>
        static void MakeHubSprite()
        {
            string path = OjasPrefabFactory.Art + HubSprite + ".png";
            if (!File.Exists(path))
            {
                const int n = 96;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
                var px = new Color32[n * n];
                float c = (n - 1) * 0.5f, r = 30f;
                for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = x - c, dy = y - c, d = Mathf.Sqrt(dx * dx + dy * dy);
                    float disc = Mathf.Clamp01(r - d + 0.5f);                       // anti-aliased edge
                    bool slot = Mathf.Abs(dy) < 3.2f && Mathf.Abs(dx) < 17f;          // the eye-slot
                    float slotEdge = slot ? Mathf.Clamp01(Mathf.Min(3.2f - Mathf.Abs(dy), 17f - Mathf.Abs(dx))) : 0f;
                    float rim = Mathf.Clamp01(1f - Mathf.Abs(d - (r - 2.5f)) / 1.6f);
                    Color col = Color.Lerp(new Color(0.06f, 0.06f, 0.07f), new Color(0.5f, 0.1f, 0.07f), rim * 0.8f);
                    // Four bolts.
                    for (int k = 0; k < 4; k++)
                    {
                        float a = k * Mathf.PI * 0.5f + Mathf.PI * 0.25f;
                        float bx = c + Mathf.Cos(a) * 19f, by = c + Mathf.Sin(a) * 19f;
                        float bd = Mathf.Sqrt((x - bx) * (x - bx) + (y - by) * (y - by));
                        col = Color.Lerp(col, new Color(0.2f, 0.19f, 0.2f), Mathf.Clamp01(2.6f - bd));
                    }
                    col.a = disc * (1f - slotEdge);
                    px[y * n + x] = col;
                }
                tex.SetPixels32(px);
                tex.Apply();
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path);
            }
            CopyImportSettings(OjasPrefabFactory.Art + "Traps/Saw.png", path, 110f); // 60 px disc = 0.55 units
        }

        /// <summary>Same import settings as an existing sprite (compression per platform, no mipmaps, no Read/Write).</summary>
        static void CopyImportSettings(string fromPath, string toPath, float ppu)
        {
            var from = (TextureImporter)AssetImporter.GetAtPath(fromPath);
            var to = (TextureImporter)AssetImporter.GetAtPath(toPath);
            if (from == null || to == null) return;
            var s = new TextureImporterSettings();
            from.ReadTextureSettings(s);
            s.spritePixelsPerUnit = ppu;
            s.spriteMode = (int)SpriteImportMode.Single;
            s.spriteAlignment = (int)SpriteAlignment.Center;
            s.readable = false;
            s.mipmapEnabled = false;
            to.SetTextureSettings(s);
            to.textureType = TextureImporterType.Sprite;
            foreach (string platform in new[] { "Android", "iPhone", "Standalone" })
            {
                var ps = from.GetPlatformTextureSettings(platform);
                ps.name = platform;
                to.SetPlatformTextureSettings(ps);
            }
            to.maxTextureSize = 1024;
            to.SaveAndReimport();
        }

        // ------------------------------------------------------------------ whine loop
        /// <summary>
        /// A 1-second seamless metal whine: a buzzing tone at 180 Hz with odd harmonics, a high shimmer, and a gritty
        /// grind (noise, cross-faded at the loop point). Every tone completes whole cycles in the second, so it loops
        /// without a click. Imported as a short SFX (Decompress On Load, ADPCM, mono).
        /// </summary>
        static void MakeWhine()
        {
            if (!File.Exists(WhinePath))
            {
                const int rate = 44100, len = rate;
                var data = new float[len];
                var rng = new System.Random(7);
                var noise = new float[len + 4410];
                float lp = 0f;
                for (int i = 0; i < noise.Length; i++) { lp += 0.25f * ((float)(rng.NextDouble() * 2 - 1) - lp); noise[i] = lp; }
                for (int i = 0; i < len; i++)
                {
                    float t = i / (float)rate;
                    float tone = 0f;
                    for (int h = 1; h <= 9; h += 2) tone += Mathf.Sin(2f * Mathf.PI * 180f * h * t) / h;
                    float shimmer = 0.25f * Mathf.Sin(2f * Mathf.PI * 1440f * t) * (0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * 6f * t));
                    float wobble = 0.8f + 0.2f * Mathf.Sin(2f * Mathf.PI * 30f * t);  // the teeth catching
                    // Noise cross-faded with its continuation so the seam is smooth.
                    float n = noise[i];
                    if (i < 4410) { float k = i / 4410f; n = Mathf.Lerp(noise[len + i], noise[i], k); }
                    data[i] = 0.38f * (0.55f * tone * wobble + shimmer) + 0.35f * n * wobble;
                }
                WriteWav(WhinePath, data, rate);
                AssetDatabase.ImportAsset(WhinePath);
            }
            var imp = (AudioImporter)AssetImporter.GetAtPath(WhinePath);
            if (imp != null)
            {
                var s = imp.defaultSampleSettings;
                s.loadType = AudioClipLoadType.DecompressOnLoad;
                s.compressionFormat = AudioCompressionFormat.ADPCM;
                imp.defaultSampleSettings = s;
                imp.forceToMono = true;
                imp.loadInBackground = false;
                imp.SaveAndReimport();
            }
            var lib = AssetDatabase.LoadAssetAtPath<SoundLibrary>(OjasPrefabFactory.Configs + "SoundLibrary.asset");
            if (lib == null) { Debug.LogError("[Level02Prefabs] SoundLibrary.asset not found; the blade whine is not assigned."); return; }
            lib.bladeLoop = AssetDatabase.LoadAssetAtPath<AudioClip>(WhinePath);
            EditorUtility.SetDirty(lib);
        }

        static void WriteWav(string path, float[] samples, int rate)
        {
            using (var w = new BinaryWriter(File.Create(path)))
            {
                int bytes = samples.Length * 2;
                w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + bytes);
                w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16); w.Write((short)1); w.Write((short)1);
                w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16);
                w.Write(System.Text.Encoding.ASCII.GetBytes("data")); w.Write(bytes);
                foreach (float f in samples) w.Write((short)Mathf.Clamp(Mathf.RoundToInt(f * 32767f), -32768, 32767));
            }
        }

        // ------------------------------------------------------------------ atlas
        /// <summary>Packs the Patrol Blade's sprites (saw and hub) together, so a blade draws from one texture.</summary>
        static void MakeAtlas()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(AtlasPath));
            var atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(AtlasPath);
            if (atlas == null)
            {
                atlas = new SpriteAtlas();
                AssetDatabase.CreateAsset(atlas, AtlasPath);
            }
            // Packed sprites are compressed once, in the atlas (ASTC on Android); their sources stay uncompressed.
            foreach (string src in new[] { "Traps/Saw", HubSprite })
            {
                var imp = (TextureImporter)AssetImporter.GetAtPath(OjasPrefabFactory.Art + src + ".png");
                if (imp == null) continue;
                bool dirty = imp.textureCompression != TextureImporterCompression.Uncompressed;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                foreach (string platform in new[] { "Android", "iPhone" })
                {
                    var ps = imp.GetPlatformTextureSettings(platform);
                    if (!ps.overridden) continue;
                    ps.overridden = false;
                    imp.SetPlatformTextureSettings(ps);
                    dirty = true;
                }
                if (dirty) imp.SaveAndReimport();
            }
            atlas.Remove(atlas.GetPackables());
            atlas.Add(new Object[] { OjasPrefabFactory.LoadSprite("Traps/Saw"), OjasPrefabFactory.LoadSprite(HubSprite) });
            atlas.SetPackingSettings(new SpriteAtlasPackingSettings { enableRotation = false, enableTightPacking = false, padding = 4 });
            atlas.SetTextureSettings(new SpriteAtlasTextureSettings { generateMipMaps = false, readable = false, sRGB = true, filterMode = FilterMode.Bilinear });
            var android = atlas.GetPlatformSettings("Android");
            android.overridden = true;
            android.maxTextureSize = 1024;
            android.format = TextureImporterFormat.ASTC_6x6;
            atlas.SetPlatformSettings(android);
            atlas.SetIncludeInBuild(true);
            EditorUtility.SetDirty(atlas);
        }
    }
}
