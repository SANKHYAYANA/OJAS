using System.Collections.Generic;
using System.IO;
using Ojas.Enemies;
using Ojas.Player;
using Ojas.Systems;
using Ojas.World;
using Ojas.World.Chase;
using Ojas.World.Traps;
using Ojas.World.Visual;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Ojas.EditorTools.Build
{
    /// <summary>
    /// Builds every World 1 prefab from the generated art (OJAS > Build > Prefabs): layers and the collision
    /// matrix, materials, config assets, pooled VFX, traps, enemies, spirit cages, lanterns, Rahu's eyes and
    /// hand, and adds Light Strike and damage to the Ojas prefab. Safe to re-run (overwrites the prefabs).
    /// </summary>
    public static class OjasPrefabFactory
    {
        public const int Ground = 8, PlayerLayer = 9, Enemy = 10, Hazard = 11, Breakable = 12, CameraBounds = 13;
        public const string Art = "Assets/_Project/Art/Sprites/Generated/";
        public const string Mats = "Assets/_Project/Art/Materials/";
        public const string VfxDir = "Assets/_Project/Art/VFX/";
        public const string Configs = "Assets/_Project/Data/Configs/";
        public const string Prefabs = "Assets/_Project/Prefabs/";

        // Sorting orders (one sorting layer): backgrounds < props < terrain < traps < enemies < Ojas < chase.
        public const int OrderProps = -20, OrderTerrain = 0, OrderTraps = 5, OrderFeatures = 4, OrderEnemies = 7, OrderVfx = 30, OrderChase = 60;

        /// <summary>The VFX prefabs PoolManager should pool: (path, prewarm, max).</summary>
        public static readonly (string name, int prewarm, int max)[] PooledVfxList =
        {
            ("VFX_Slash", 2, 3), ("VFX_StrikeHit", 3, 6), ("VFX_OjasHit", 1, 2), ("VFX_OjasDeath", 1, 2),
            ("VFX_EnemyDeath", 2, 4), ("VFX_Deflect", 1, 3), ("VFX_Impact", 2, 4), ("VFX_DarkBurst", 3, 6),
            ("VFX_WallBreak", 1, 2), ("VFX_CageBreak", 1, 2), ("VFX_RahuBurn", 1, 1),
            ("VFX_JumpPuff", 2, 4), ("VFX_LandDust", 2, 4), ("VFX_SlideSparks", 1, 3), ("VFX_LogDust", 2, 4), ("VFX_SpikeGlint", 4, 10), ("VFX_WoodChips", 1, 2),
            ("VFX_PlatformCrumble", 2, 4), ("VFX_PlatformBreak", 2, 4), ("VFX_DiyaRing", 1, 2),
            ("VFX_OrbSparkle", 5, 6), ("VFX_ShardBurst", 1, 2),
            // Dash and feel (OjasJuiceSetup)
            ("VFX_DashBurst", 2, 3), ("VFX_DashHit", 3, 6), ("VFX_DashKill", 2, 4), ("VFX_DashReady", 1, 2), ("VFX_DashBonk", 1, 2), ("VFX_RhythmRing", 2, 3),
        };

        [MenuItem("OJAS/Build/Prefabs")]
        public static void BuildAll()
        {
            if (Application.isPlaying) { Debug.LogError("[OjasPrefabFactory] Stop Play mode first."); return; }
            Layers();
            Materials();
            ConfigAssets();
            VfxPrefabs();
            TrapPrefabs();
            EnemyPrefabs();
            FeaturePrefabs();
            UpgradeDiya();
            UpgradeOjas();
            UpgradeCollectibles();
            OjasJuiceSetup.BuildAssets(); // dash and feel: VFX, player components, combo HUD
            EditorUtility.SetDirty(Config<VfxConfig>("VfxConfig"));
            AssetDatabase.SaveAssets();
            Debug.Log("[OjasPrefabFactory] Prefabs built.");
        }

        // ------------------------------------------------------------------ layers
        static void Layers()
        {
            var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty layers = tm.FindProperty("layers");
            layers.GetArrayElementAtIndex(Enemy).stringValue = "Enemy";
            layers.GetArrayElementAtIndex(Hazard).stringValue = "Hazard";
            layers.GetArrayElementAtIndex(Breakable).stringValue = "Breakable";
            tm.ApplyModifiedPropertiesWithoutUndo();

            for (int i = 0; i < 32; i++)
            {
                Physics2D.IgnoreLayerCollision(Enemy, i, i != Ground && i != Breakable);
                Physics2D.IgnoreLayerCollision(Hazard, i, i != PlayerLayer);
            }
            // CameraBounds: only the camera confiner's shape lives here; it touches nothing.
            layers.GetArrayElementAtIndex(CameraBounds).stringValue = "CameraBounds";
            tm.ApplyModifiedPropertiesWithoutUndo();
            for (int i = 0; i < 32; i++) Physics2D.IgnoreLayerCollision(CameraBounds, i, true);

            var physics = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/Physics2DSettings.asset");
            if (physics.Length > 0) EditorUtility.SetDirty(physics[0]);
        }

        // ------------------------------------------------------------------ materials
        public static Material WorldUnlit => AssetDatabase.LoadAssetAtPath<Material>(Mats + "World_Unlit.mat");
        public static Material SpriteUnlit => AssetDatabase.LoadAssetAtPath<Material>(Mats + "Sprite_Unlit.mat");

        static void Materials()
        {
            Shader unlit = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            MakeMat("Sprite_Unlit", unlit, null);
            MakeMat("VFX_Smoke", unlit, Tex("VFX/VFX_Smoke"));
            MakeMat("VFX_Spark", unlit, Tex("VFX/VFX_Spark"));
            MakeMat("VFX_Slash", unlit, Tex("VFX/VFX_Slash"));
            MakeMat("VFX_Glow", unlit, Tex("Features/Glow_Soft"));
            Shader add = Shader.Find("OJAS/Sprite Additive");
            MakeMat("VFX_GlowAdd", add, Tex("Features/Glow_Soft"));
            MakeMat("VFX_Shard", add, Tex("VFX/VFX_Shard"));
            MakeMat("VFX_Shaft", add, Tex("Features/LightShaft"));
            MakeMat("VFX_Leaf", unlit, Tex("VFX/VFX_Leaf"));
            MakeMat("VFX_Chip", unlit, Tex("VFX/VFX_Chip"));
        }

        static void MakeMat(string name, Shader shader, Texture tex)
        {
            string path = Mats + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
            m.shader = shader;
            if (tex != null) m.mainTexture = tex;
            EditorUtility.SetDirty(m);
        }

        internal static Material Mat(string name) => AssetDatabase.LoadAssetAtPath<Material>(Mats + name + ".mat");

        // ------------------------------------------------------------------ configs
        static void ConfigAssets()
        {
            Config<TrapConfig>("TrapConfig");
            Config<SlimeConfig>("SlimeConfig");
            Config<BatConfig>("BatConfig");
            Config<SpitterConfig>("SpitterConfig");
            Config<BruteConfig>("BruteConfig");
            Config<ChaseConfig>("ChaseConfig");
            Config<VfxConfig>("VfxConfig");
            PostProfile();
        }

        public const string PostProfilePath = "Assets/_Project/Data/PostFX_Profile.asset";

        /// <summary>Bloom + Vignette profile (QualityManager switches them per quality level).</summary>
        static void PostProfile()
        {
            var profile = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.VolumeProfile>(PostProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<UnityEngine.Rendering.VolumeProfile>();
                AssetDatabase.CreateAsset(profile, PostProfilePath);
            }
            if (!profile.TryGet(out Bloom bloom))
            {
                bloom = profile.Add<Bloom>(true);
                AssetDatabase.AddObjectToAsset(bloom, profile);
            }
            bloom.intensity.Override(0.7f);
            bloom.threshold.Override(0.85f);
            bloom.scatter.Override(0.6f);
            bloom.highQualityFiltering.Override(false);
            if (!profile.TryGet(out Vignette vignette))
            {
                vignette = profile.Add<Vignette>(true);
                AssetDatabase.AddObjectToAsset(vignette, profile);
            }
            vignette.intensity.Override(0.28f);
            vignette.smoothness.Override(0.45f);
            EditorUtility.SetDirty(bloom);
            EditorUtility.SetDirty(vignette);
            EditorUtility.SetDirty(profile);
        }

        public static T Config<T>(string name) where T : ScriptableObject
        {
            string path = Configs + name + ".asset";
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a == null) { a = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(a, path); }
            return a;
        }

        // ------------------------------------------------------------------ VFX
        // Every effect's values live in Data/Configs/VfxConfig.asset. The defaults below are only used the first
        // time an effect is missing from the asset; after that the asset wins (tune there, then rebuild prefabs).
        static readonly Color Gold = new Color(1f, 0.76f, 0.29f), WarmWhite = new Color(1f, 0.95f, 0.8f);
        static readonly Color DangerRed = new Color(0.9f, 0.2f, 0.16f), SmokeDark = new Color(0.08f, 0.08f, 0.1f, 0.9f);
        static readonly Color Dust = new Color(0.55f, 0.53f, 0.5f, 0.5f), StoneChip = new Color(0.16f, 0.16f, 0.18f, 1f);

        static VfxConfig vfxCfg;

        /// <summary>The configured effect, or the default (added to the config) if the config doesn't have it yet.</summary>
        public static VfxSpec Spec(string name, VfxSpec defaults)
        {
            if (vfxCfg == null) vfxCfg = Config<VfxConfig>("VfxConfig");
            VfxSpec s = vfxCfg.Find(name);
            if (s != null) return s;
            defaults.name = name;
            vfxCfg.effects.Add(defaults);
            EditorUtility.SetDirty(vfxCfg);
            return defaults;
        }

        internal static VfxSpec S(string mat, int count, float rate, Vector2 life, Vector2 speed, Vector2 size, Color a, Color b) =>
            new VfxSpec { material = mat, count = count, rate = rate, lifetime = life, speed = speed, size = size, colorA = a, colorB = b };

        internal static VfxSpec With(this VfxSpec s, float radius = -1f, float gravity = 0f, float cone = 0f, float rotation = 0f, bool stretch = false,
            float spin = 0f, float delay = 0f, float radialPull = 0f, float noise = 0f, bool edge = false, int max = 0, float perUnit = 0f, int order = 0)
        {
            if (radius >= 0f) s.radius = radius;
            s.gravity = gravity; s.coneAngle = cone; s.rotation = rotation; s.stretch = stretch; s.spin = spin; s.delay = delay;
            s.radialPull = radialPull; s.noise = noise; s.edgeOnly = edge; s.maxParticles = max; s.ratePerUnit = perUnit; s.sortingOrder = order;
            return s;
        }

        static void VfxPrefabs()
        {
            vfxCfg = Config<VfxConfig>("VfxConfig");
            Color warm = WarmWhite, gold = Gold, red = DangerRed, smoke = SmokeDark;
            var flash = S("VFX_GlowAdd", 1, 0, V(0.1f, 0.12f), V(0, 0), V(1.4f, 1.6f), warm, warm);

            // Ojas
            Pooled("VFX_Slash", S("VFX_Slash", 1, 0, V(0.14f, 0.14f), V(0, 0), V(1.7f, 1.7f), warm, gold),
                ("Sparks", S("VFX_Spark", 6, 0, V(0.15f, 0.3f), V(3, 6), V(0.12f, 0.22f), warm, gold).With(radius: 0.5f, stretch: true, delay: 0.03f)));
            Pooled("VFX_StrikeHit", S("VFX_Spark", 8, 0, V(0.15f, 0.3f), V(4, 8), V(0.25f, 0.4f), warm, gold).With(radius: 0.1f, stretch: true),
                ("Flash", flash));
            Pooled("VFX_OjasHit", S("VFX_Spark", 10, 0, V(0.2f, 0.35f), V(3, 6), V(0.2f, 0.35f), warm, gold).With(radius: 0.2f, stretch: true),
                ("Flash", S("VFX_GlowAdd", 1, 0, V(0.12f, 0.14f), V(0, 0), V(2.2f, 2.4f), Color.white, warm)));
            Pooled("VFX_OjasDeath", S("VFX_Shard", 18, 0, V(0.5f, 0.9f), V(3, 8), V(0.25f, 0.45f), warm, gold).With(radius: 0.2f, gravity: 0.3f, stretch: true),
                ("Glow", S("VFX_GlowDot", 14, 0, V(0.4f, 0.8f), V(1, 4), V(0.12f, 0.3f), warm, gold).With(radius: 0.3f, gravity: 0.2f)),
                ("Flash", S("VFX_GlowAdd", 1, 0, V(0.15f, 0.18f), V(0, 0), V(3f, 3.2f), warm, gold)));
            Pooled("VFX_JumpPuff", S("VFX_Smoke", 7, 0, V(0.25f, 0.45f), V(1f, 2.2f), V(0.25f, 0.45f), Dust, new Color(0.7f, 0.66f, 0.58f, 0.45f)).With(radius: 0.3f, gravity: 0.1f, cone: 80f, rotation: 360f),
                ("Glints", S("VFX_GlowDot", 4, 0, V(0.2f, 0.35f), V(0.5f, 1.5f), V(0.06f, 0.12f), warm, gold).With(radius: 0.3f, cone: 60f)));
            Pooled("VFX_LandDust", S("VFX_Smoke", 10, 0, V(0.35f, 0.6f), V(1.5f, 3f), V(0.3f, 0.55f), Dust, new Color(0.45f, 0.43f, 0.4f, 0.5f)).With(radius: 0.4f, gravity: 0.25f, cone: 85f, rotation: 360f),
                ("Pebbles", S("VFX_Chip", 5, 0, V(0.35f, 0.6f), V(2f, 4f), V(0.06f, 0.12f), StoneChip, StoneChip).With(radius: 0.3f, gravity: 1.6f, cone: 60f, spin: 400f)));
            Pooled("VFX_SlideSparks", S("VFX_Spark", 9, 0, V(0.12f, 0.25f), V(4f, 7f), V(0.15f, 0.28f), warm, gold).With(radius: 0.2f, gravity: 1f, cone: 55f, stretch: true));

            // Traps
            Pooled("VFX_Impact", S("VFX_Smoke", 12, 0, V(0.35f, 0.7f), V(1.5f, 3.5f), V(0.4f, 0.8f), new Color(0.35f, 0.35f, 0.38f, 0.8f), new Color(0.2f, 0.2f, 0.22f, 0.8f)).With(radius: 0.6f, gravity: 0.3f, cone: 50f, rotation: 360f),
                ("Chips", S("VFX_Chip", 8, 0, V(0.4f, 0.7f), V(3f, 6f), V(0.1f, 0.2f), StoneChip, StoneChip).With(radius: 0.8f, gravity: 2.5f, cone: 60f, spin: 500f)));
            Pooled("VFX_PlatformCrumble", S("VFX_Chip", 5, 0, V(0.4f, 0.7f), V(0.2f, 1f), V(0.06f, 0.12f), StoneChip, StoneChip).With(radius: 0.7f, gravity: 2f, spin: 300f),
                ("Dust", S("VFX_Smoke", 3, 0, V(0.5f, 0.8f), V(0.2f, 0.6f), V(0.25f, 0.4f), Dust, Dust).With(radius: 0.6f, gravity: 0.2f, rotation: 360f)));
            Pooled("VFX_PlatformBreak", S("VFX_Chip", 10, 0, V(0.5f, 0.9f), V(1f, 3f), V(0.12f, 0.24f), StoneChip, StoneChip).With(radius: 0.8f, gravity: 3f, spin: 400f),
                ("Dust", S("VFX_Smoke", 6, 0, V(0.5f, 0.9f), V(0.5f, 1.2f), V(0.35f, 0.6f), Dust, Dust).With(radius: 0.8f, gravity: 0.15f, rotation: 360f)));
            Pooled("VFX_LogDust", S("VFX_Smoke", 8, 0, V(0.5f, 0.9f), V(0.3f, 1f), V(0.3f, 0.6f), new Color(0.45f, 0.4f, 0.34f, 0.45f), Dust).With(radius: 0.9f, gravity: 0.4f, rotation: 360f),
                ("Chips", S("VFX_Chip", 4, 0, V(0.5f, 0.8f), V(0.5f, 1.5f), V(0.06f, 0.11f), new Color(0.25f, 0.18f, 0.12f), new Color(0.18f, 0.13f, 0.09f)).With(radius: 1f, gravity: 2.5f, spin: 400f)));
            // A short metallic glint on a spike tip (end of each swing): a white star flash and two tiny sparks.
            Pooled("VFX_SpikeGlint", S("VFX_GlowAdd", 1, 0, V(0.16f, 0.2f), V(0f, 0f), V(0.35f, 0.45f), new Color(1f, 0.95f, 0.9f, 0.9f), new Color(1f, 0.75f, 0.65f, 0.8f)).With(radius: 0.01f),
                ("Sparks", S("VFX_Spark", 2, 0, V(0.1f, 0.18f), V(1.5f, 3f), V(0.06f, 0.1f), Color.white, new Color(1f, 0.6f, 0.5f)).With(radius: 0.02f, stretch: true)));
            // Wood chips and splinters where the log hits Ojas.
            Pooled("VFX_WoodChips", S("VFX_Chip", 12, 0, V(0.5f, 0.9f), V(3f, 6f), V(0.08f, 0.16f), new Color(0.42f, 0.3f, 0.19f), new Color(0.25f, 0.18f, 0.12f)).With(radius: 0.25f, gravity: 2.5f, spin: 600f, rotation: 360f),
                ("Dust", S("VFX_Smoke", 4, 0, V(0.4f, 0.7f), V(0.5f, 1.2f), V(0.25f, 0.45f), new Color(0.45f, 0.4f, 0.34f, 0.5f), Dust).With(radius: 0.3f, rotation: 360f)));

            // Enemies
            Pooled("VFX_EnemyDeath", S("VFX_Smoke", 16, 0, V(0.4f, 0.8f), V(0.8f, 2.5f), V(0.5f, 1.0f), smoke, new Color(0.25f, 0.06f, 0.05f, 0.9f)).With(radius: 0.4f, gravity: -0.2f, rotation: 360f),
                ("Light", S("VFX_GlowDot", 14, 0, V(0.5f, 0.8f), V(0.2f, 0.6f), V(0.1f, 0.22f), warm, gold).With(radius: 0.9f, delay: 0.25f, radialPull: -1.8f)));
            Pooled("VFX_Deflect", S("VFX_Spark", 6, 0, V(0.12f, 0.25f), V(4, 7), V(0.2f, 0.3f), Color.white, new Color(0.8f, 0.8f, 0.85f)).With(radius: 0.1f, stretch: true));
            Pooled("VFX_DarkBurst", S("VFX_Smoke", 8, 0, V(0.25f, 0.45f), V(1.5f, 3f), V(0.25f, 0.45f), smoke, red).With(radius: 0.15f, rotation: 360f));
            Pooled("VFX_WallBreak", S("VFX_GlowDot", 16, 0, V(0.4f, 0.8f), V(2, 6), V(0.15f, 0.35f), new Color(0.15f, 0.15f, 0.18f), gold).With(radius: 0.8f, gravity: 1.2f));
            Pooled("VFX_CageBreak", S("VFX_GlowDot", 12, 0, V(0.35f, 0.7f), V(2, 5), V(0.12f, 0.3f), red, gold).With(radius: 0.5f, gravity: 0.6f));
            Pooled("VFX_RahuBurn", S("VFX_Smoke", 40, 0, V(0.8f, 1.6f), V(1, 4), V(0.8f, 1.8f), smoke, new Color(1f, 0.55f, 0.2f, 0.9f)).With(radius: 3f, gravity: -0.3f, rotation: 360f));

            // World and collectibles
            Pooled("VFX_DiyaRing", S("VFX_GlowDot", 40, 0, V(0.85f, 1f), V(11f, 12f), V(0.12f, 0.22f), gold, warm).With(radius: 0.4f, edge: true),
                ("Sparkle", S("VFX_GlowAdd", 10, 0, V(0.5f, 0.8f), V(3f, 6f), V(0.3f, 0.5f), new Color(1f, 0.8f, 0.4f, 0.7f), new Color(1f, 0.9f, 0.6f, 0.6f)).With(radius: 0.3f)));
            Pooled("VFX_OrbSparkle", S("VFX_GlowDot", 10, 0, V(0.25f, 0.45f), V(2f, 4f), V(0.1f, 0.2f), warm, gold).With(radius: 0.15f),
                ("Flash", S("VFX_GlowAdd", 1, 0, V(0.12f, 0.14f), V(0, 0), V(1.3f, 1.4f), warm, gold)));
            Pooled("VFX_ShardBurst", S("VFX_Shard", 16, 0, V(0.4f, 0.7f), V(4f, 8f), V(0.3f, 0.5f), warm, gold).With(radius: 0.2f, stretch: true),
                ("Ring", S("VFX_GlowDot", 20, 0, V(0.4f, 0.6f), V(5f, 6f), V(0.1f, 0.2f), gold, warm).With(radius: 0.3f, edge: true)),
                ("Flash", S("VFX_GlowAdd", 1, 0, V(0.2f, 0.22f), V(0, 0), V(2.5f, 2.7f), warm, gold)));
        }

        /// <summary>Builds a particle system from a spec. Loops play on awake; one-shots fire one burst.</summary>
        public static ParticleSystem Particles(GameObject go, VfxSpec s, bool loop)
        {
            var ps = go.GetComponent<ParticleSystem>();
            if (ps == null) ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = loop ? 1f : Mathf.Max(0.1f, s.delay + s.lifetime.y);
            main.loop = loop;
            main.playOnAwake = loop;
            main.startDelay = s.delay;
            main.startLifetime = new ParticleSystem.MinMaxCurve(s.lifetime.x, s.lifetime.y);
            main.startSpeed = new ParticleSystem.MinMaxCurve(s.speed.x, s.speed.y);
            main.startSize = new ParticleSystem.MinMaxCurve(s.size.x, s.size.y);
            main.startColor = new ParticleSystem.MinMaxGradient(s.colorA, s.colorB);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, s.rotation * Mathf.Deg2Rad);
            main.gravityModifier = s.gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            int auto = Mathf.Max(s.count, Mathf.CeilToInt(s.rate * s.lifetime.y + s.ratePerUnit * 7f * s.lifetime.y) + 2);
            main.maxParticles = Mathf.Clamp(s.maxParticles > 0 ? s.maxParticles : auto, 1, 50);
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;

            var em = ps.emission;
            em.enabled = true;
            em.rateOverTime = s.rate;
            em.rateOverDistance = s.ratePerUnit;
            em.SetBursts(loop || s.count <= 0 ? new ParticleSystem.Burst[0] : new[] { new ParticleSystem.Burst(0f, (short)s.count) });

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = s.coneAngle > 0f ? ParticleSystemShapeType.Cone : ParticleSystemShapeType.Circle;
            shape.radius = Mathf.Max(0.01f, s.radius);
            shape.radiusThickness = s.edgeOnly ? 0f : 1f;
            shape.angle = s.coneAngle;
            shape.rotation = s.coneAngle > 0f ? new Vector3(-90f, 0f, 0f) : Vector3.zero;
            shape.scale = Vector3.one;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      loop ? new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0f, 1f) }
                           : new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.5f), new GradientAlphaKey(0f, 1f) });
            col.color = g;

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.4f));

            var rot = ps.rotationOverLifetime;
            rot.enabled = !Mathf.Approximately(s.spin, 0f);
            rot.z = new ParticleSystem.MinMaxCurve(-s.spin * Mathf.Deg2Rad, s.spin * Mathf.Deg2Rad);

            var vol = ps.velocityOverLifetime;
            vol.enabled = !Mathf.Approximately(s.radialPull, 0f);
            vol.radial = new ParticleSystem.MinMaxCurve(s.radialPull);

            var noise = ps.noise;
            noise.enabled = s.noise > 0f;
            noise.strength = s.noise;
            noise.frequency = 0.5f;
            noise.quality = ParticleSystemNoiseQuality.Low;

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = Mat(s.material);
            if (r.sharedMaterial == null) Debug.LogError($"[OjasPrefabFactory] Effect '{s.name}': material '{s.material}' not found.");
            r.renderMode = s.stretch ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard;
            if (s.stretch) { r.velocityScale = 0.06f; r.lengthScale = 1.5f; }
            r.sortingOrder = s.sortingOrder != 0 ? s.sortingOrder : OrderVfx;
            return ps;
        }

        /// <summary>A pooled one-shot effect: a root layer plus optional child layers (played together).</summary>
        internal static void Pooled(string name, VfxSpec root, params (string child, VfxSpec spec)[] layers)
        {
            var go = new GameObject(name);
            VfxSpec rs = Spec(name, root);
            Particles(go, rs, false);
            float end = rs.delay + rs.lifetime.y;
            foreach (var (child, spec) in layers)
            {
                VfxSpec cs = Spec(name + "/" + child, spec);
                Particles(Child(go.transform, child, Vector3.zero), cs, false);
                end = Mathf.Max(end, cs.delay + cs.lifetime.y);
            }
            // The root's finish returns the effect to the pool, so it must outlast every layer.
            var main = go.GetComponent<ParticleSystem>().main;
            main.duration = Mathf.Max(0.1f, end);
            go.AddComponent<PooledVfx>();
            Save(go, VfxDir + name + ".prefab");
        }

        public static PooledVfx Vfx(string name) => AssetDatabase.LoadAssetAtPath<PooledVfx>(VfxDir + name + ".prefab");

        /// <summary>A looping effect as a child, scaled by quality level.</summary>
        public static ParticleSystem Loop(Transform parent, string child, Vector3 local, string specName, VfxSpec defaults, bool offOnLow = false)
        {
            var go = Child(parent, child, local);
            var ps = Particles(go, Spec(specName, defaults), true);
            var q = go.AddComponent<QualityScaledParticles>();
            if (offOnLow)
            {
                var so = new SerializedObject(q);
                so.FindProperty("offOnLow").boolValue = true;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            return ps;
        }

        static ParticleSystem LoopSmoke(Transform parent, string name, Vector3 pos, float radius, float rate, Color c, float size, string specName = null)
        {
            var spec = S("VFX_Smoke", 0, rate, V(0.6f, 1.1f), V(0.1f, 0.5f), V(size * 0.6f, size), c, c).With(radius: radius, gravity: -0.05f, rotation: 360f);
            if (specName == null)
            {
                var go = Child(parent, name, pos);
                return Particles(go, spec, true);
            }
            return Loop(parent, name, pos, specName, spec);
        }

        // ------------------------------------------------------------------ traps
        static void TrapPrefabs()
        {
            var cfg = Config<TrapConfig>("TrapConfig");
            Directory.CreateDirectory(Prefabs + "Obstacles");

            // Spikes (width set per placement by the level builder).
            {
                var go = Root("Spikes", Hazard);
                var sr = go.AddComponent<SpriteRenderer>();
                Paint(sr, "Traps/Spikes", OrderTraps, WorldUnlit);
                go.AddComponent<BoxCollider2D>();
                var s = go.AddComponent<Spikes>();
                Set(s, "spriteRenderer", sr);
                var glint = Loop(go.transform, "Glint", new Vector3(0f, 0.5f, 0f), "Spike_Glint",
                    S("VFX_GlowAdd", 0, 0.6f, V(0.25f, 0.4f), V(0f, 0f), V(0.25f, 0.4f), new Color(1f, 0.55f, 0.45f, 0.8f), new Color(1f, 0.85f, 0.7f, 0.7f)).With(max: 3, order: OrderTraps + 1), offOnLow: true);
                Set(s, "glint", glint);
                s.ApplyWidth();
                Save(go, Prefabs + "Obstacles/Spikes.prefab");
            }
            // Saw (static by default; the builder turns on the rail and draws its track).
            {
                var go = Root("Saw", Hazard);
                go.AddComponent<CircleCollider2D>().radius = 0.75f;
                go.GetComponent<CircleCollider2D>().isTrigger = true;
                var blade = Sprite(go.transform, "Blade", "Traps/Saw", Vector3.zero, OrderTraps + 1, WorldUnlit);
                Loop(go.transform, "Sparks", new Vector3(0f, -0.7f, 0f), "Saw_Sparks",
                    S("VFX_Spark", 0, 14f, V(0.12f, 0.25f), V(3f, 6f), V(0.12f, 0.22f), new Color(1f, 0.75f, 0.45f), new Color(1f, 0.5f, 0.25f)).With(radius: 0.1f, gravity: 1.2f, cone: 35f, stretch: true, order: OrderTraps + 2));
                var s = go.AddComponent<SpinningSaw>();
                Set(s, "config", cfg);
                Set(s, "blade", blade.transform);
                Save(go, Prefabs + "Obstacles/Saw.prefab");
            }
            // Falling and moving platforms: 2 x 0.5 stone slab, top surface at the root.
            Platform<FallingPlatform>("FallingPlatform", cfg, 2f, true);
            Platform<MovingPlatform>("MovingPlatform", cfg, 3f, false);
            // Crusher: 2 x 2 block; top is solid ground.
            {
                var go = Root("Crusher", Ground);
                var rb = go.AddComponent<Rigidbody2D>(); rb.bodyType = RigidbodyType2D.Kinematic;
                go.AddComponent<BoxCollider2D>().size = new Vector2(2f, 2f);
                var visual = Child(go.transform, "Visual", Vector3.zero);
                Sprite(visual.transform, "Block", "Traps/Crusher", Vector3.zero, OrderTraps, WorldUnlit);
                var glow = Sprite(visual.transform, "WarningGlow", "Traps/Crusher_Glow", new Vector3(0f, -0.95f, 0f), OrderTraps + 1, SpriteUnlit);
                var dust = LoopSmoke(go.transform, "WarningDust", new Vector3(0f, -1f, 0f), 0.9f, 0f, new Color(0.35f, 0.35f, 0.38f, 0.7f), 0.35f);
                var dm = dust.main; dm.playOnAwake = false; dm.gravityModifier = 0.6f;
                var dem = dust.emission; dem.rateOverTime = 14f;
                var c = go.AddComponent<Crusher>();
                Set(c, "config", cfg); Set(c, "visual", visual.transform); Set(c, "warningGlow", glow); Set(c, "warningDust", dust);
                Set(c, "slamVfx", Vfx("VFX_Impact")); SetMask(c, "playerLayer", 1 << PlayerLayer);
                Save(go, Prefabs + "Obstacles/Crusher.prefab");
            }
            // Dart and shooter (faces right; rotate the root 180 on Y to face left).
            {
                var go = Root("Dart", Hazard);
                var rb = go.AddComponent<Rigidbody2D>(); rb.bodyType = RigidbodyType2D.Kinematic;
                var box = go.AddComponent<BoxCollider2D>(); box.isTrigger = true; box.size = new Vector2(0.55f, 0.14f);
                Paint(go.AddComponent<SpriteRenderer>(), "Traps/Dart", OrderTraps + 2, WorldUnlit);
                var trail = Loop(go.transform, "Trail", new Vector3(-0.25f, 0f, 0f), "Dart_Trail",
                    S("VFX_Smoke", 0, 0f, V(0.2f, 0.35f), V(0f, 0.1f), V(0.12f, 0.22f), new Color(0.12f, 0.04f, 0.04f, 0.6f), new Color(0.3f, 0.06f, 0.05f, 0.5f)).With(radius: 0.03f, perUnit: 5f, order: OrderTraps + 1));
                var d = go.AddComponent<Dart>();
                SetMask(d, "wallLayers", (1 << Ground) | (1 << Breakable)); Set(d, "impactVfx", Vfx("VFX_DarkBurst")); Set(d, "trail", trail);
                Save(go, Prefabs + "Obstacles/Dart.prefab");
            }
            {
                var go = Root("DartShooter", Ground);
                Paint(go.AddComponent<SpriteRenderer>(), "Traps/DartShooter", OrderTraps, WorldUnlit);
                var muzzle = Child(go.transform, "Muzzle", new Vector3(0.55f, -0.1f, 0f));
                var eye = Sprite(go.transform, "Eye", "Enemies/Eye_Red", new Vector3(0.2f, 0.25f, 0f), OrderTraps + 1, SpriteUnlit);
                var s = go.AddComponent<DartShooter>();
                Set(s, "config", cfg); Set(s, "dartPrefab", AssetDatabase.LoadAssetAtPath<Dart>(Prefabs + "Obstacles/Dart.prefab"));
                Set(s, "muzzle", muzzle.transform); Set(s, "eye", eye);
                Save(go, Prefabs + "Obstacles/DartShooter.prefab");
            }
            // Collapsing bridge (6 tiles; the level builder makes longer ones with BuildBridgeTiles).
            {
                var go = Root("CollapsingBridge", 0);
                var b = go.AddComponent<CollapsingBridge>();
                Set(b, "config", cfg);
                BuildBridgeTiles(b, 6);
                Save(go, Prefabs + "Obstacles/CollapsingBridge.prefab");
            }
            // Cracked wall (1 x 3).
            {
                var go = Root("CrackedWall", Breakable);
                var box = go.AddComponent<BoxCollider2D>(); box.size = new Vector2(1f, 3f); box.offset = new Vector2(0f, 1.5f);
                var art = Sprite(go.transform, "Art", "Traps/CrackedWall", Vector3.zero, OrderTraps, SpriteUnlit);
                var w = go.AddComponent<CrackedWall>();
                SetArr(w, "renderers", new Object[] { art }); Set(w, "breakVfx", Vfx("VFX_WallBreak"));
                Save(go, Prefabs + "Obstacles/CrackedWall.prefab");
            }
            // Swinging logs (GDD 6.1): spikes all around, and a "safe" one with no spikes underneath (slide under it).
            SwingingLogPrefab("SwingingLog", cfg, true);
            SwingingLogPrefab("SwingingLog_Safe", cfg, false);
        }

        // Log body and spike sizes, in units. They match the art exactly (Log 192 x 48 px with the wood from
        // x 1..191, y 6..42; Log_Spike 14 x 28 px; both 64 px per unit), and the hitbox is built from them.
        public const float LogHalfLength = 1.48f, LogHalfHeight = 0.28f, SpikeHalfWidth = 7f / 64f, SpikeLength = 28f / 64f;
        static readonly float[] LogSpikeX = { -1.25f, -0.4f, 0.4f, 1.25f }; // clear of the iron bands at +-0.9

        /// <summary>
        /// Swinging log: root = pivot (middle of the beam). The log hangs level on two iron chains; iron spikes
        /// with red-hot tips on top and at both ends, and underneath too when <paramref name="bottomSpikes"/>.
        /// The deadly hitbox is one trigger polygon: the log body plus a triangle for every spike, from the same
        /// numbers as the sprites. The level builder sets the chain length, phase and ground, and adds the posts.
        /// </summary>
        static void SwingingLogPrefab(string name, TrapConfig cfg, bool bottomSpikes)
        {
            const float chainLength = 4f, chainX = 0.9f;
            var go = Root(name, 0);
            var beam = Sprite(go.transform, "Beam", "Traps/Log_Beam", new Vector3(0f, 0.12f, 0f), OrderTraps - 1, WorldUnlit);
            beam.transform.localScale = new Vector3(1.4f, 1f, 1f);
            var chains = new Object[2];
            for (int i = 0; i < 2; i++)
            {
                var c = Sprite(go.transform, i == 0 ? "ChainL" : "ChainR", "Traps/Chain", new Vector3(i == 0 ? -chainX : chainX, 0f, 0f), OrderTraps - 1, WorldUnlit);
                c.drawMode = SpriteDrawMode.Tiled;
                c.size = new Vector2(0.25f, chainLength);
                chains[i] = c.transform;
            }
            var shadow = Sprite(go.transform, "Shadow", "Traps/Log_Shadow", new Vector3(0f, -chainLength - 1f, 0f), OrderTerrain + 2, SpriteUnlit);
            shadow.transform.localScale = new Vector3(1.6f, 1f, 1f);
            shadow.color = new Color(0f, 0f, 0f, 0.72f); // darker, so the path under the log reads clearly

            var log = Child(go.transform, "Log", new Vector3(0f, -chainLength, 0f));
            log.layer = Hazard;
            var rb = log.AddComponent<Rigidbody2D>(); rb.bodyType = RigidbodyType2D.Kinematic;
            Sprite(log.transform, "Art", "Traps/Log", Vector3.zero, OrderTraps + 1, WorldUnlit);

            // Spikes: (base point, direction). Bases sit 0.03 inside the wood so no gap shows.
            var spikes = new List<(Vector2 basePt, Vector2 dir)>();
            foreach (float x in LogSpikeX) spikes.Add((new Vector2(x, LogHalfHeight - 0.03f), Vector2.up));
            if (bottomSpikes) foreach (float x in LogSpikeX) spikes.Add((new Vector2(x, -LogHalfHeight + 0.03f), Vector2.down));
            spikes.Add((new Vector2(-LogHalfLength + 0.06f, 0f), Vector2.left));
            spikes.Add((new Vector2(LogHalfLength - 0.06f, 0f), Vector2.right));

            var poly = log.AddComponent<PolygonCollider2D>();
            poly.isTrigger = true;
            poly.pathCount = 1 + spikes.Count;
            float hx = LogHalfLength, hy = LogHalfHeight;
            poly.SetPath(0, new[] { // the wood, with the rounded ends cut as an octagon
                new Vector2(-hx + 0.09f, -hy), new Vector2(hx - 0.09f, -hy), new Vector2(hx, -hy + 0.13f), new Vector2(hx, hy - 0.13f),
                new Vector2(hx - 0.09f, hy), new Vector2(-hx + 0.09f, hy), new Vector2(-hx, hy - 0.13f), new Vector2(-hx, -hy + 0.13f) });
            var glintTips = new List<Object>();
            for (int i = 0; i < spikes.Count; i++)
            {
                var (b, d) = spikes[i];
                var side = new Vector2(-d.y, d.x) * SpikeHalfWidth;
                Vector2 tip = b + d * SpikeLength;
                poly.SetPath(1 + i, new[] { b - side, b + side, tip });

                float angle = Mathf.Atan2(-d.x, d.y) * Mathf.Rad2Deg; // the sprite points up
                var s = Sprite(log.transform, "Spike_" + i, "Traps/Log_Spike", b, OrderTraps, WorldUnlit);
                s.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
                Sprite(s.transform, "HotTip", "Traps/Log_SpikeTip", Vector3.zero, OrderTraps + 2, SpriteUnlit); // stays red in the grey world
                // Glints play on the outer spikes (both ends and the outer top ones): the edges that lead the swing.
                bool outer = d.x != 0f || (d.y > 0f && Mathf.Abs(b.x) > 1f);
                if (outer) glintTips.Add(Child(s.transform, "Tip", new Vector3(0f, SpikeLength - 0.04f, 0f)).transform);
            }

            var sl = log.AddComponent<SwingingLog>();
            Set(sl, "config", cfg); Set(sl, "vfxConfig", Config<VfxConfig>("VfxConfig"));
            SetArr(sl, "ropes", chains); SetArr(sl, "glintTips", glintTips.ToArray()); Set(sl, "shadow", shadow);
            Set(sl, "endDust", Vfx("VFX_LogDust")); Set(sl, "tipGlint", Vfx("VFX_SpikeGlint")); Set(sl, "hitChips", Vfx("VFX_WoodChips"));
            Save(go, Prefabs + "Obstacles/" + name + ".prefab");
        }

        static void Platform<T>(string name, TrapConfig cfg, float width, bool falling) where T : MonoBehaviour
        {
            var go = Root(name, Ground);
            var rb = go.AddComponent<Rigidbody2D>(); rb.bodyType = RigidbodyType2D.Kinematic;
            go.AddComponent<BoxCollider2D>();
            var visual = Child(go.transform, "Visual", Vector3.zero);
            var sr = Sprite(visual.transform, "Slab", "Traps/Platform_Slab", Vector3.zero, OrderTerrain + 1, WorldUnlit);
            sr.drawMode = SpriteDrawMode.Sliced;
            var t = go.AddComponent<T>();
            Set(t, "config", cfg);
            if (falling)
            {
                // Cracks spread over the slab while it shakes (hidden until then).
                var cracks = Sprite(visual.transform, "Cracks", "Traps/Platform_Cracks", Vector3.zero, OrderTerrain + 2, SpriteUnlit);
                cracks.drawMode = SpriteDrawMode.Sliced;
                cracks.color = new Color(1f, 0.92f, 0.8f, 0.9f);
                cracks.enabled = false;
                // Faint warm rim on the top edge: keeps the slab readable against dark backgrounds.
                var rim = Sprite(visual.transform, "Rim", "VFX/VFX_White", new Vector3(0f, -0.04f, 0f), OrderTerrain + 2, SpriteUnlit);
                rim.color = new Color(1f, 0.78f, 0.45f, 0.35f);
                Set(t, "visual", visual.transform); SetArr(t, "renderers", new Object[] { sr, rim }); Set(t, "cracks", cracks);
                Set(t, "shakeDebrisVfx", Vfx("VFX_PlatformCrumble")); Set(t, "fallDebrisVfx", Vfx("VFX_PlatformBreak"));
            }
            SetPlatformWidth(go, width);
            Save(go, Prefabs + "Obstacles/" + name + ".prefab");
        }

        /// <summary>Resizes a platform prefab instance (collider, sliced slab and cracks). Top surface at the root.</summary>
        public static void SetPlatformWidth(GameObject platform, float width)
        {
            var box = platform.GetComponent<BoxCollider2D>();
            box.size = new Vector2(width, 0.5f);
            box.offset = new Vector2(0f, -0.25f);
            foreach (var sr in platform.GetComponentsInChildren<SpriteRenderer>(true))
                if (sr.drawMode == SpriteDrawMode.Sliced) sr.size = new Vector2(width, 0.5f);
            Transform rimT = platform.transform.Find("Visual/Rim");
            if (rimT != null) rimT.localScale = new Vector3(Mathf.Max(0.1f, width - 0.1f), 0.07f, 1f);
        }

        /// <summary>Fills a bridge with 1-unit tiles starting at the root (tile i spans x i..i+1, top at 0).</summary>
        public static void BuildBridgeTiles(CollapsingBridge bridge, int count)
        {
            for (int i = bridge.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(bridge.transform.GetChild(i).gameObject);
            var tiles = new Object[count];
            var art = new Object[count];
            for (int i = 0; i < count; i++)
            {
                var tile = Child(bridge.transform, "Tile_" + i, new Vector3(i + 0.5f, 0f, 0f));
                tile.layer = Ground;
                var box = tile.AddComponent<BoxCollider2D>();
                box.size = new Vector2(1f, 0.35f); box.offset = new Vector2(0f, -0.175f);
                tiles[i] = box;
                art[i] = Sprite(tile.transform, "Plank", "Traps/Bridge_Plank", Vector3.zero, OrderTerrain + 1, WorldUnlit);
            }
            SetArr(bridge, "tiles", tiles);
            SetArr(bridge, "tileArt", art);
        }

        // ------------------------------------------------------------------ enemies
        static void EnemyPrefabs()
        {
            Directory.CreateDirectory(Prefabs + "Enemies");
            LightOrb orb = AssetDatabase.LoadAssetAtPath<LightOrb>(Prefabs + "Collectibles/LightOrb.prefab");

            // Spit orb (pooled by each Spitter).
            {
                var go = Root("SpitOrb", Hazard);
                var rb = go.AddComponent<Rigidbody2D>(); rb.bodyType = RigidbodyType2D.Kinematic;
                var c = go.AddComponent<CircleCollider2D>(); c.isTrigger = true; c.radius = 0.25f;
                Paint(go.AddComponent<SpriteRenderer>(), "Enemies/SpitOrb", OrderEnemies + 1, SpriteUnlit);
                var s = go.AddComponent<SpitOrb>();
                SetMask(s, "groundLayers", (1 << Ground) | (1 << Breakable)); Set(s, "burstVfx", Vfx("VFX_DarkBurst"));
                Save(go, Prefabs + "Enemies/SpitOrb.prefab");
            }

            EnemyPrefab<ShadowSlime>("ShadowSlime", Config<SlimeConfig>("SlimeConfig"), "Enemies/Slime", orb,
                hurt: new Rect(-0.55f, 0f, 1.1f, 0.8f), body: new Rect(-0.5f, 0f, 1.0f, 0.75f),
                eyes: new[] { V(0.18f, 0.55f), V(0.4f, 0.52f) }, eyeScale: 0.55f, smokeY: 0.3f, smokeR: 0.5f);
            EnemyPrefab<ShadowBat>("ShadowBat", Config<BatConfig>("BatConfig"), "Enemies/Bat", orb,
                hurt: new Rect(-0.5f, -0.35f, 1.0f, 0.7f), body: Rect.zero,
                eyes: new[] { V(0.04f, 0.1f), V(0.17f, 0.1f) }, eyeScale: 0.45f, smokeY: 0f, smokeR: 0.4f);
            var spitter = EnemyPrefab<ShadowSpitter>("ShadowSpitter", Config<SpitterConfig>("SpitterConfig"), "Enemies/Spitter", orb,
                hurt: new Rect(-0.45f, 0f, 0.9f, 1.65f), body: Rect.zero,
                eyes: new[] { V(0.1f, 1.5f), V(0.35f, 1.45f) }, eyeScale: 0.55f, smokeY: 1.2f, smokeR: 0.5f, save: false);
            {
                var mouth = Child(spitter.GetComponent<ShadowSpitter>().transform.Find("Visual"), "Mouth", new Vector3(0.65f, 1.25f, 0f));
                var s = spitter.GetComponent<ShadowSpitter>();
                Set(s, "orbPrefab", AssetDatabase.LoadAssetAtPath<SpitOrb>(Prefabs + "Enemies/SpitOrb.prefab"));
                Set(s, "mouth", mouth.transform);
                Save(spitter, Prefabs + "Enemies/ShadowSpitter.prefab");
            }
            var brute = EnemyPrefab<ShadowBrute>("ShadowBrute", Config<BruteConfig>("BruteConfig"), "Enemies/Brute", orb,
                hurt: new Rect(-1.0f, 0f, 2.0f, 2.1f), body: new Rect(-0.9f, 0f, 1.8f, 2.0f),
                eyes: new[] { V(0.5f, 1.75f), V(0.78f, 1.72f) }, eyeScale: 0.7f, smokeY: 1f, smokeR: 1f, save: false);
            {
                var s = brute.GetComponent<ShadowBrute>();
                Set(s, "impactVfx", Vfx("VFX_Impact")); Set(s, "deflectVfx", Vfx("VFX_Deflect"));
                Save(brute, Prefabs + "Enemies/ShadowBrute.prefab");
            }
        }

        static GameObject EnemyPrefab<T>(string name, ScriptableObject cfg, string sprite, LightOrb orb, Rect hurt, Rect body,
            Vector2[] eyes, float eyeScale, float smokeY, float smokeR, bool save = true) where T : EnemyBase
        {
            var go = Root(name, Hazard);
            go.AddComponent<Rigidbody2D>();
            var hb = go.AddComponent<BoxCollider2D>();
            hb.isTrigger = true; hb.size = hurt.size; hb.offset = hurt.center;
            Collider2D bodyCol = null;
            if (body.width > 0f)
            {
                var b = Child(go.transform, "Body", Vector3.zero);
                b.layer = Enemy;
                var bc = b.AddComponent<BoxCollider2D>();
                bc.size = body.size; bc.offset = body.center;
                bc.sharedMaterial = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(Mats + "Ojas_NoFriction.physicsMaterial2D");
                bodyCol = bc;
            }
            var visual = Child(go.transform, "Visual", Vector3.zero);
            var bodyR = Sprite(visual.transform, "Sprite", sprite, Vector3.zero, OrderEnemies, WorldUnlit);
            var eyeR = new Object[eyes.Length];
            for (int i = 0; i < eyes.Length; i++)
            {
                var e = Sprite(visual.transform, "Eye_" + i, "Enemies/Eye_Red", eyes[i], OrderEnemies + 1, SpriteUnlit);
                e.transform.localScale = Vector3.one * eyeScale;
                eyeR[i] = e;
            }
            var smoke = Loop(go.transform, "EdgeSmoke", new Vector3(0f, smokeY, 0f), "Enemy_Smoke", S("VFX_Smoke", 0, 10f, V(0.6f, 1.1f), V(0.1f, 0.5f), V(0.3f, 0.55f), new Color(0.06f, 0.06f, 0.08f, 0.6f), new Color(0.12f, 0.05f, 0.06f, 0.5f)).With(radius: 0.5f, gravity: -0.08f, rotation: 360f, noise: 0.2f));
            { var sh = smoke.shape; sh.radius = smokeR; }
            smoke.GetComponent<ParticleSystemRenderer>().sortingOrder = OrderEnemies - 1;
            var dropped = (LightOrb)PrefabUtility.InstantiatePrefab(orb, go.transform);
            dropped.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            dropped.name = "DropOrb";

            var t = go.AddComponent<T>();
            Set(t, "config", cfg);
            Set(t, "hurtbox", hb); Set(t, "bodyCollider", bodyCol); Set(t, "visual", visual.transform); Set(t, "bodyRenderer", bodyR);
            SetArr(t, "eyes", eyeR); Set(t, "edgeSmoke", smoke); Set(t, "deathVfx", Vfx("VFX_EnemyDeath")); Set(t, "dropOrb", dropped);
            SetMask(t, "groundLayers", (1 << Ground) | (1 << Breakable));
            if (save) Save(go, Prefabs + "Enemies/" + name + ".prefab");
            return go;
        }

        // ------------------------------------------------------------------ spirits, lanterns, Rahu
        static void FeaturePrefabs()
        {
            Directory.CreateDirectory(Prefabs + "World");
            // Spirit cage with its Light Spirit.
            {
                var go = Root("SpiritCage", Breakable);
                var box = go.AddComponent<BoxCollider2D>(); box.isTrigger = true; box.size = new Vector2(1.4f, 2f); box.offset = new Vector2(0f, 1f);
                var art = Sprite(go.transform, "Cage", "Features/SpiritCage", Vector3.zero, OrderFeatures + 1, WorldUnlit);
                var spiritGo = Child(go.transform, "LightSpirit", new Vector3(0f, 0.85f, 0f));
                var body = Sprite(spiritGo.transform, "Body", "Features/LightSpirit", Vector3.zero, OrderFeatures, SpriteUnlit);
                body.color = new Color(1f, 1f, 1f, 0.6f);
                var star = Sprite(spiritGo.transform, "Star", "Features/Star", Vector3.zero, -95, SpriteUnlit);
                star.transform.localScale = Vector3.one * 1.4f;
                var trail = Loop(spiritGo.transform, "Trail", Vector3.zero, "Spirit_Trail", S("VFX_GlowDot", 0, 22f, V(0.35f, 0.7f), V(0f, 0.2f), V(0.08f, 0.2f), new Color(1f, 0.95f, 0.8f), new Color(1f, 0.76f, 0.29f)).With(radius: 0.1f, noise: 0.15f, max: 14));
                var tm = trail.main; tm.playOnAwake = false;
                var spirit = spiritGo.AddComponent<LightSpirit>();
                Set(spirit, "body", body); Set(spirit, "star", star); Set(spirit, "trail", trail);
                var cage = go.AddComponent<SpiritCage>();
                SetArr(cage, "cageRenderers", new Object[] { art }); Set(cage, "spirit", spirit); Set(cage, "breakVfx", Vfx("VFX_CageBreak"));
                Save(go, Prefabs + "World/SpiritCage.prefab");
            }
            // Hanging lantern (pivot = hanging point).
            {
                var go = Root("HangingLantern", 0);
                var trig = go.AddComponent<CircleCollider2D>(); trig.isTrigger = true; trig.radius = 3f;
                var swing = Child(go.transform, "Swing", Vector3.zero);
                var glow = Sprite(swing.transform, "Glow", "Features/Glow_Soft", new Vector3(0f, -1.0f, 0f), OrderFeatures - 1, SpriteUnlit);
                glow.color = new Color(1f, 0.75f, 0.35f, 0f);
                var body = Sprite(swing.transform, "Body", "Features/Lantern", Vector3.zero, OrderFeatures, SpriteUnlit);
                body.color = new Color(0.17f, 0.17f, 0.19f, 1f); // unlit look in the editor too
                var flies = Loop(go.transform, "Fireflies", new Vector3(0f, -1.2f, 0f), "Lantern_Fireflies",
                    S("VFX_GlowDot", 0, 1.2f, V(2f, 3.5f), V(0.05f, 0.2f), V(0.05f, 0.1f), new Color(1f, 0.85f, 0.4f, 0.9f), new Color(1f, 0.7f, 0.3f, 0.8f)).With(radius: 1.5f, noise: 0.35f, max: 5, order: OrderFeatures + 1));
                var fm = flies.main; fm.playOnAwake = false;
                var l = go.AddComponent<HangingLantern>();
                Set(l, "swingRoot", swing.transform); Set(l, "body", body); Set(l, "glow", glow);
                Set(l, "vfxConfig", Config<VfxConfig>("VfxConfig")); Set(l, "fireflies", flies);
                Save(go, Prefabs + "World/HangingLantern.prefab");
            }
            // Light shaft: a soft additive beam from above with dust motes drifting in it (pivot = top).
            {
                var go = Root("LightShaft", 0);
                var beam = Sprite(go.transform, "Beam", "Features/LightShaft", Vector3.zero, OrderProps + 5, Mat("VFX_Shaft"));
                beam.color = new Color(1f, 0.88f, 0.65f, 0.16f);
                beam.transform.localScale = new Vector3(2.2f, 2.5f, 1f); // 2.2 wide, 10 long
                beam.transform.localRotation = Quaternion.Euler(0f, 0f, -12f);
                var dust = Loop(go.transform, "Dust", new Vector3(0.9f, -5f, 0f), "LightShaft_Dust",
                    S("VFX_GlowDot", 0, 2f, V(3f, 5f), V(0.03f, 0.12f), V(0.03f, 0.07f), new Color(1f, 0.95f, 0.8f, 0.6f), new Color(1f, 0.85f, 0.6f, 0.5f)).With(noise: 0.2f, max: 10, order: OrderProps + 6), offOnLow: true);
                var sh = dust.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(1.6f, 8f, 0.1f); sh.rotation = new Vector3(0f, 0f, -12f);
                Save(go, Prefabs + "World/LightShaft.prefab");
            }
            // Rahu's eyes (placed on the sky layer by the level builder).
            {
                var go = Root("RahuEyes", 0);
                // Behind every background layer: sky -100 < storm cloud -99 < glow -98 < eye -97 < pupil -96 < wisps -94 < far -90.
                var cloud = Sprite(go.transform, "StormCloud", "Features/Rahu_StormCloud", new Vector3(0f, 0.2f, 0f), -99, SpriteUnlit);
                cloud.transform.localScale = new Vector3(1.25f, 1.1f, 1f);
                cloud.color = new Color(1f, 1f, 1f, 0f);
                cloud.enabled = false;
                var eyes = new Object[2]; var pupils = new Object[2]; var pupilR = new Object[2]; var glows = new Object[2];
                for (int i = 0; i < 2; i++)
                {
                    var e = Sprite(go.transform, "Eye_" + i, "Features/Rahu_Eye", new Vector3(i == 0 ? -5f : 5f, 0f, 0f), -97, SpriteUnlit);
                    e.flipX = i == 1;
                    var g = Sprite(e.transform, "Glow", "Features/Rahu_EyeGlow", Vector3.zero, -98, Mat("VFX_GlowAdd"));
                    g.transform.localScale = new Vector3(1.15f, 1.35f, 1f); // tight
                    g.color = new Color(1f, 0.2f, 0.03f, 0f);              // deep ember, never pink
                    var p = Sprite(e.transform, "Pupil", "Features/Rahu_Pupil", Vector3.zero, -96, SpriteUnlit);
                    p.transform.localScale = new Vector3(0.9f, 0.68f, 1f); // slit stays inside the lids
                    e.enabled = false; p.enabled = false; g.enabled = false; // hidden until a moment plays
                    eyes[i] = e; pupils[i] = p.transform; pupilR[i] = p; glows[i] = g;
                }
                var r = go.AddComponent<RahuEyes>();
                SetArr(r, "eyes", eyes); SetArr(r, "pupils", pupils); SetArr(r, "pupilRenderers", pupilR); SetArr(r, "glowRenderers", glows); SetArr(r, "cloudRenderers", new Object[] { cloud });
                Save(go, Prefabs + "World/RahuEyes.prefab");
            }
            // Rahu's hand (chase). Root = palm centre; the kill box covers palm and fingers, a little smaller than the art.
            {
                var go = Root("RahuHand", Hazard);
                var rb = go.AddComponent<Rigidbody2D>(); rb.bodyType = RigidbodyType2D.Kinematic;
                var box = go.AddComponent<BoxCollider2D>(); box.isTrigger = true; box.size = new Vector2(6f, 7f); box.offset = new Vector2(1.3f, 0.2f);
                var dark = Sprite(go.transform, "Darkness", "Features/Rahu_Darkness", new Vector3(-1f, 0f, 0f), OrderChase - 1, SpriteUnlit);
                dark.transform.localScale = new Vector3(4f, 40f, 1f);
                var art = Sprite(go.transform, "Hand", "Features/Rahu_Hand", Vector3.zero, OrderChase, SpriteUnlit);
                var smoke = LoopSmoke(go.transform, "Smoke", new Vector3(2f, 0.5f, 0f), 3f, 22f, new Color(0.05f, 0.04f, 0.06f, 0.75f), 1.2f);
                var sm = smoke.main; sm.playOnAwake = false; sm.maxParticles = 30;
                smoke.GetComponent<ParticleSystemRenderer>().sortingOrder = OrderChase + 1;
                var h = go.AddComponent<RahuHandChase>();
                Set(h, "config", Config<ChaseConfig>("ChaseConfig")); SetF(h, "frontOffset", 4.3f);
                SetArr(h, "renderers", new Object[] { art, dark }); Set(h, "smoke", smoke); Set(h, "burnVfx", Vfx("VFX_RahuBurn"));
                Save(go, Prefabs + "World/RahuHand.prefab");
            }
        }

        // ------------------------------------------------------------------ Diya
        /// <summary>
        /// Diya v2: about twice the old size. A clay lamp on a small stone stand, pivot on the ground, a brighter
        /// flame with an additive halo. Values are absolute, so re-running never compounds them.
        /// </summary>
        static void UpgradeDiya()
        {
            string path = Prefabs + "World/Diya.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                Transform stand = root.transform.Find("Stand");
                if (stand == null) stand = Sprite(root.transform, "Stand", "World/Diya_Stand", Vector3.zero, 2, WorldUnlit).transform;
                stand.SetSiblingIndex(0);

                var lamp = root.transform.Find("Lamp").GetComponent<SpriteRenderer>();
                lamp.sprite = LoadSprite("World/Diya_Clay");
                lamp.sortingOrder = 3;
                lamp.transform.localPosition = new Vector3(0f, 1.66f, 0f);
                lamp.transform.localScale = Vector3.one;

                Vector3 wick = new Vector3(0.95f, 1.98f, 0f);
                var flameT = root.transform.Find("Flame");
                flameT.localPosition = wick;
                var flame = flameT.GetComponent<ParticleSystem>();
                var main = flame.main;
                main.startSize = new ParticleSystem.MinMaxCurve(0.32f, 0.5f);
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.6f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.3f);
                main.gravityModifier = -0.25f;
                main.maxParticles = 14;
                var em = flame.emission; em.rateOverTime = 26f;
                var sh = flame.shape; sh.radius = 0.06f;
                flame.GetComponent<ParticleSystemRenderer>().sortingOrder = 5;

                // Halo: a soft pulsing glow around the flame (child, so the Diya starts/stops it with the flame).
                Transform halo = flameT.Find("Halo");
                if (halo == null) halo = Child(flameT, "Halo", Vector3.zero).transform;
                Particles(halo.gameObject, Spec("Diya_Halo", S("VFX_GlowAdd", 0, 1.6f, V(1.2f, 1.6f), V(0f, 0f), V(2.2f, 2.8f), new Color(1f, 0.7f, 0.3f, 0.35f), new Color(1f, 0.6f, 0.25f, 0.3f)).With(radius: 0.01f, max: 3, order: 1)), true);
                var hm = halo.GetComponent<ParticleSystem>().main; hm.playOnAwake = false; hm.simulationSpace = ParticleSystemSimulationSpace.Local;

                // Embers rising off the flame (child of the flame, so they start with it).
                Transform oldEmbers = flameT.Find("Embers");
                if (oldEmbers != null) Object.DestroyImmediate(oldEmbers.gameObject);
                var embers = Loop(flameT, "Embers", new Vector3(0f, 0.15f, 0f), "Diya_Embers",
                    S("VFX_GlowDot", 0, 4f, V(0.8f, 1.4f), V(0.4f, 0.9f), V(0.04f, 0.08f), new Color(1f, 0.6f, 0.2f), new Color(1f, 0.8f, 0.4f)).With(radius: 0.05f, gravity: -0.15f, cone: 15f, noise: 0.3f, max: 6, order: 6));
                var embersMain = embers.main; embersMain.playOnAwake = false;

                Set(root.GetComponent<Diya>(), "ringVfx", Vfx("VFX_DiyaRing"));

                var lightT = root.transform.Find("FlameLight");
                lightT.localPosition = wick + new Vector3(0f, 0.2f, 0f);
                var light = lightT.GetComponent<Light2D>();
                light.intensity = 1.4f;
                light.pointLightOuterRadius = 3.5f;
                light.pointLightInnerRadius = 0.4f;

                root.transform.Find("SpawnPoint").localPosition = new Vector3(1.4f, 0.55f, 0f);
                var box = root.GetComponent<BoxCollider2D>();
                box.size = new Vector2(1.8f, 2.6f);
                box.offset = new Vector2(0f, 1.3f);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }

            // Great Diya: the same lamp, 1.6x bigger again (its own light values stay as overrides).
            string greatPath = Prefabs + "World/GreatDiya.prefab";
            GameObject great = PrefabUtility.LoadPrefabContents(greatPath);
            try
            {
                great.transform.localScale = new Vector3(1.6f, 1.6f, 1f);
                var gl = great.transform.Find("FlameLight").GetComponent<Light2D>();
                gl.intensity = 1.8f;
                gl.pointLightOuterRadius = 6f;
                PrefabUtility.SaveAsPrefabAsset(great, greatPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(great); }
        }

        // ------------------------------------------------------------------ Ojas
        internal static void UpgradeOjas()
        {
            string path = Prefabs + "Player/Ojas.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var controller = root.GetComponent<OjasController>();
                var input = root.GetComponent<InputReader>();
                var energy = root.GetComponent<OjasEnergy>();
                var body = root.GetComponent<BoxCollider2D>();
                var cfg = AssetDatabase.LoadAssetAtPath<OjasConfig>(Configs + "OjasConfig.asset");
                SetMask(controller, "groundLayers", (1 << Ground) | (1 << Breakable));

                var dmg = root.GetComponent<OjasDamage>(); if (dmg == null) dmg = root.AddComponent<OjasDamage>();
                Set(dmg, "config", cfg); Set(dmg, "controller", controller); Set(dmg, "energy", energy); Set(dmg, "body", body);
                var blink = new List<Object>();
                foreach (var sr in root.GetComponentsInChildren<SpriteRenderer>(true)) blink.Add(sr);
                SetArr(dmg, "blinkRenderers", blink.ToArray());
                Set(dmg, "glow", root.GetComponentInChildren<Light2D>(true));
                Set(dmg, "hitVfx", Vfx("VFX_OjasHit")); Set(dmg, "deathVfx", Vfx("VFX_OjasDeath"));

                var strike = root.GetComponent<LightStrike>(); if (strike == null) strike = root.AddComponent<LightStrike>();
                Set(strike, "config", cfg); Set(strike, "input", input); Set(strike, "controller", controller); Set(strike, "body", body);
                SetMask(strike, "hitLayers", (1 << Hazard) | (1 << Breakable));
                Set(strike, "slashVfx", Vfx("VFX_Slash")); Set(strike, "hitVfx", Vfx("VFX_StrikeHit"));

                // Glowing trail (already on the prefab; values from VfxConfig, scaled by quality).
                Transform trailT = root.transform.Find("Trail");
                if (trailT != null)
                {
                    // Knight look: small rising embers instead of the old big golden dots.
                    Particles(trailT.gameObject, Spec("Ojas_EmberTrail", S("VFX_GlowDot", 0, 0f, V(0.3f, 0.6f), V(0.05f, 0.25f), V(0.05f, 0.12f), new Color(1f, 0.62f, 0.22f, 0.95f), new Color(1f, 0.82f, 0.4f, 0.85f)).With(radius: 0.22f, gravity: -0.25f, noise: 0.35f, max: 24, perUnit: 4f, order: 9)), true);
                    if (trailT.GetComponent<QualityScaledParticles>() == null) trailT.gameObject.AddComponent<QualityScaledParticles>();
                }

                var fx = root.GetComponent<OjasEffects>(); if (fx == null) fx = root.AddComponent<OjasEffects>();
                Set(fx, "controller", controller); Set(fx, "config", Config<VfxConfig>("VfxConfig"));
                Set(fx, "jumpPuff", Vfx("VFX_JumpPuff")); Set(fx, "landDust", Vfx("VFX_LandDust")); Set(fx, "slideSparks", Vfx("VFX_SlideSparks"));
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            OjasKnightSetup.UpgradePrefab(); // knight look, eyes, facing root
        }

        // ------------------------------------------------------------------ collectibles
        static void UpgradeCollectibles()
        {
            string path = Prefabs + "Collectibles/LightOrb.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                Transform old = root.transform.Find("Sparkle");
                if (old != null) Object.DestroyImmediate(old.gameObject);
                Loop(root.transform, "Sparkle", Vector3.zero, "Orb_Sparkle",
                    S("VFX_GlowAdd", 0, 1.2f, V(0.4f, 0.7f), V(0.1f, 0.3f), V(0.12f, 0.22f), new Color(1f, 0.95f, 0.8f, 0.8f), new Color(1f, 0.76f, 0.29f, 0.7f)).With(radius: 0.35f, max: 3, order: OrderFeatures + 2), offOnLow: true);
                Set(root.GetComponent<LightOrb>(), "collectVfx", Vfx("VFX_OrbSparkle"));
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }

            string shardPath = Prefabs + "Collectibles/SuryaShard.prefab";
            GameObject shard = PrefabUtility.LoadPrefabContents(shardPath);
            try
            {
                Set(shard.GetComponent<SuryaShard>(), "collectVfx", Vfx("VFX_ShardBurst"));
                PrefabUtility.SaveAsPrefabAsset(shard, shardPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(shard); }
        }

        // ------------------------------------------------------------------ helpers
        public static GameObject Root(string name, int layer)
        {
            var go = new GameObject(name);
            go.layer = layer;
            return go;
        }

        public static GameObject Child(Transform parent, string name, Vector3 local)
        {
            var go = new GameObject(name);
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            return go;
        }

        public static SpriteRenderer Sprite(Transform parent, string name, string sprite, Vector3 local, int order, Material mat)
        {
            var go = Child(parent, name, local);
            var sr = go.AddComponent<SpriteRenderer>();
            Paint(sr, sprite, order, mat);
            return sr;
        }

        public static void Paint(SpriteRenderer sr, string sprite, int order, Material mat)
        {
            sr.sprite = LoadSprite(sprite);
            sr.sortingOrder = order;
            if (mat != null) sr.sharedMaterial = mat;
        }

        public static Sprite LoadSprite(string name)
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(Art + name + ".png");
            if (s == null) Debug.LogError("[OjasPrefabFactory] Missing sprite " + name);
            return s;
        }

        static Texture Tex(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>(Art + name + ".png");

        public static void Save(GameObject go, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
        }

        public static void Set(Object o, string prop, Object value)
        {
            var so = new SerializedObject(o);
            var p = so.FindProperty(prop);
            if (p == null) { Debug.LogError($"[OjasPrefabFactory] {o.GetType().Name} has no field '{prop}'."); return; }
            p.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetF(Object o, string prop, float value)
        {
            var so = new SerializedObject(o);
            var p = so.FindProperty(prop);
            if (p == null) { Debug.LogError($"[OjasPrefabFactory] {o.GetType().Name} has no field '{prop}'."); return; }
            p.floatValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetMask(Object o, string prop, int mask)
        {
            var so = new SerializedObject(o);
            var p = so.FindProperty(prop);
            if (p == null) { Debug.LogError($"[OjasPrefabFactory] {o.GetType().Name} has no field '{prop}'."); return; }
            p.intValue = mask;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetArr(Object o, string prop, Object[] values)
        {
            var so = new SerializedObject(o);
            var p = so.FindProperty(prop);
            if (p == null) { Debug.LogError($"[OjasPrefabFactory] {o.GetType().Name} has no field '{prop}'."); return; }
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static Vector2 V(float x, float y) => new Vector2(x, y);
    }
}
