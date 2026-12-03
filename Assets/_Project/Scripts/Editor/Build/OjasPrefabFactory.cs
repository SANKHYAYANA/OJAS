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
            MakeMat("VFX_GlowAdd", Shader.Find("OJAS/Sprite Additive"), Tex("Features/Glow_Soft"));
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

        static Material Mat(string name) => AssetDatabase.LoadAssetAtPath<Material>(Mats + name + ".mat");

        // ------------------------------------------------------------------ configs
        static void ConfigAssets()
        {
            Config<TrapConfig>("TrapConfig");
            Config<SlimeConfig>("SlimeConfig");
            Config<BatConfig>("BatConfig");
            Config<SpitterConfig>("SpitterConfig");
            Config<BruteConfig>("BruteConfig");
            Config<ChaseConfig>("ChaseConfig");
        }

        public static T Config<T>(string name) where T : ScriptableObject
        {
            string path = Configs + name + ".asset";
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a == null) { a = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(a, path); }
            return a;
        }

        // ------------------------------------------------------------------ VFX
        struct Burst
        {
            public string mat; public int count; public Vector2 life, speed, size; public Color a, b;
            public float radius, gravity, angle; public bool stretch; public float rotation;
        }

        static void VfxPrefabs()
        {
            Color gold = new Color(1f, 0.76f, 0.29f), warm = new Color(1f, 0.95f, 0.8f), red = new Color(0.9f, 0.2f, 0.16f), smoke = new Color(0.08f, 0.08f, 0.1f, 0.9f);
            PooledBurst("VFX_Slash", new Burst { mat = "VFX_Slash", count = 1, life = V(0.14f, 0.14f), speed = V(0, 0), size = V(1.7f, 1.7f), a = warm, b = gold });
            PooledBurst("VFX_StrikeHit", new Burst { mat = "VFX_Spark", count = 8, life = V(0.15f, 0.3f), speed = V(4, 8), size = V(0.25f, 0.4f), a = warm, b = gold, radius = 0.1f, stretch = true });
            PooledBurst("VFX_OjasHit", new Burst { mat = "VFX_Spark", count = 10, life = V(0.2f, 0.35f), speed = V(3, 6), size = V(0.2f, 0.35f), a = warm, b = gold, radius = 0.2f, stretch = true });
            PooledBurst("VFX_OjasDeath", new Burst { mat = "VFX_GlowDot", count = 25, life = V(0.4f, 0.8f), speed = V(2, 7), size = V(0.15f, 0.35f), a = warm, b = gold, radius = 0.2f, gravity = 0.4f });
            PooledBurst("VFX_EnemyDeath", new Burst { mat = "VFX_Smoke", count = 14, life = V(0.4f, 0.8f), speed = V(0.8f, 2.5f), size = V(0.5f, 1.0f), a = smoke, b = new Color(0.25f, 0.06f, 0.05f, 0.9f), radius = 0.4f, gravity = -0.2f, rotation = 360 });
            PooledBurst("VFX_Deflect", new Burst { mat = "VFX_Spark", count = 6, life = V(0.12f, 0.25f), speed = V(4, 7), size = V(0.2f, 0.3f), a = Color.white, b = new Color(0.8f, 0.8f, 0.85f), radius = 0.1f, stretch = true });
            PooledBurst("VFX_Impact", new Burst { mat = "VFX_Smoke", count = 12, life = V(0.35f, 0.7f), speed = V(1.5f, 3.5f), size = V(0.4f, 0.8f), a = new Color(0.35f, 0.35f, 0.38f, 0.8f), b = new Color(0.2f, 0.2f, 0.22f, 0.8f), radius = 0.6f, gravity = 0.3f, angle = 50, rotation = 360 });
            PooledBurst("VFX_DarkBurst", new Burst { mat = "VFX_Smoke", count = 8, life = V(0.25f, 0.45f), speed = V(1.5f, 3f), size = V(0.25f, 0.45f), a = smoke, b = red, radius = 0.15f, rotation = 360 });
            PooledBurst("VFX_WallBreak", new Burst { mat = "VFX_GlowDot", count = 16, life = V(0.4f, 0.8f), speed = V(2, 6), size = V(0.15f, 0.35f), a = new Color(0.15f, 0.15f, 0.18f), b = gold, radius = 0.8f, gravity = 1.2f });
            PooledBurst("VFX_CageBreak", new Burst { mat = "VFX_GlowDot", count = 12, life = V(0.35f, 0.7f), speed = V(2, 5), size = V(0.12f, 0.3f), a = red, b = gold, radius = 0.5f, gravity = 0.6f });
            PooledBurst("VFX_RahuBurn", new Burst { mat = "VFX_Smoke", count = 40, life = V(0.8f, 1.6f), speed = V(1, 4), size = V(0.8f, 1.8f), a = smoke, b = new Color(1f, 0.55f, 0.2f, 0.9f), radius = 3f, gravity = -0.3f, rotation = 360 });
        }

        static ParticleSystem Particles(GameObject go, Burst b, bool loop, float rate)
        {
            var ps = go.GetComponent<ParticleSystem>();
            if (ps == null) ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = loop ? 1f : Mathf.Max(0.1f, b.life.y);
            main.loop = loop;
            main.playOnAwake = loop;
            main.startLifetime = new ParticleSystem.MinMaxCurve(b.life.x, b.life.y);
            main.startSpeed = new ParticleSystem.MinMaxCurve(b.speed.x, b.speed.y);
            main.startSize = new ParticleSystem.MinMaxCurve(b.size.x, b.size.y);
            main.startColor = new ParticleSystem.MinMaxGradient(b.a, b.b);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, b.rotation * Mathf.Deg2Rad);
            main.gravityModifier = b.gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = Mathf.Min(50, Mathf.Max(b.count, (int)(rate * b.life.y) + 2));
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;

            var em = ps.emission;
            em.rateOverTime = rate;
            em.SetBursts(loop ? new ParticleSystem.Burst[0] : new[] { new ParticleSystem.Burst(0f, (short)b.count) });

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = b.angle > 0 ? ParticleSystemShapeType.Cone : ParticleSystemShapeType.Circle;
            shape.radius = Mathf.Max(0.01f, b.radius);
            shape.angle = b.angle;
            shape.rotation = b.angle > 0 ? new Vector3(-90f, 0f, 0f) : Vector3.zero;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.5f), new GradientAlphaKey(0f, 1f) });
            col.color = g;

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.4f));

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = Mat(b.mat);
            r.renderMode = b.stretch ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard;
            if (b.stretch) { r.velocityScale = 0.06f; r.lengthScale = 1.5f; }
            r.sortingOrder = OrderVfx;
            return ps;
        }

        static void PooledBurst(string name, Burst b)
        {
            var go = new GameObject(name);
            Particles(go, b, false, 0f);
            go.AddComponent<PooledVfx>();
            Save(go, VfxDir + name + ".prefab");
        }

        public static PooledVfx Vfx(string name) => AssetDatabase.LoadAssetAtPath<PooledVfx>(VfxDir + name + ".prefab");

        static ParticleSystem LoopSmoke(Transform parent, string name, Vector3 pos, float radius, float rate, Color c, float size)
        {
            var go = Child(parent, name, pos);
            return Particles(go, new Burst { mat = "VFX_Smoke", life = V(0.6f, 1.1f), speed = V(0.1f, 0.5f), size = V(size * 0.6f, size), a = c, b = c, radius = radius, gravity = -0.05f, rotation = 360 }, true, rate);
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
                s.ApplyWidth();
                Save(go, Prefabs + "Obstacles/Spikes.prefab");
            }
            // Saw (static by default; the builder turns on the rail and draws its track).
            {
                var go = Root("Saw", Hazard);
                go.AddComponent<CircleCollider2D>().radius = 0.75f;
                go.GetComponent<CircleCollider2D>().isTrigger = true;
                var blade = Sprite(go.transform, "Blade", "Traps/Saw", Vector3.zero, OrderTraps + 1, WorldUnlit);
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
                var d = go.AddComponent<Dart>();
                SetMask(d, "wallLayers", (1 << Ground) | (1 << Breakable)); Set(d, "impactVfx", Vfx("VFX_DarkBurst"));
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
            if (falling) { Set(t, "visual", visual.transform); SetArr(t, "renderers", new Object[] { sr }); }
            SetPlatformWidth(go, width);
            Save(go, Prefabs + "Obstacles/" + name + ".prefab");
        }

        /// <summary>Resizes a platform prefab instance (collider and sliced slab). Top surface at the root.</summary>
        public static void SetPlatformWidth(GameObject platform, float width)
        {
            var box = platform.GetComponent<BoxCollider2D>();
            box.size = new Vector2(width, 0.5f);
            box.offset = new Vector2(0f, -0.25f);
            var sr = platform.GetComponentInChildren<SpriteRenderer>();
            if (sr != null) sr.size = new Vector2(width, 0.5f);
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
            var smoke = LoopSmoke(go.transform, "EdgeSmoke", new Vector3(0f, smokeY, 0f), smokeR, 6f, new Color(0.06f, 0.06f, 0.08f, 0.55f), 0.45f);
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
                var trailGo = Child(spiritGo.transform, "Trail", Vector3.zero);
                var trail = Particles(trailGo, new Burst { mat = "VFX_GlowDot", life = V(0.3f, 0.6f), speed = V(0f, 0.2f), size = V(0.08f, 0.18f), a = new Color(1f, 0.95f, 0.8f), b = new Color(1f, 0.76f, 0.29f), radius = 0.1f }, true, 16f);
                var tm = trail.main; tm.playOnAwake = false; tm.maxParticles = 10;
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
                var l = go.AddComponent<HangingLantern>();
                Set(l, "swingRoot", swing.transform); Set(l, "body", body); Set(l, "glow", glow);
                Save(go, Prefabs + "World/HangingLantern.prefab");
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
                Particles(halo.gameObject, new Burst { mat = "VFX_GlowAdd", life = V(1.2f, 1.6f), speed = V(0f, 0f), size = V(2.2f, 2.8f), a = new Color(1f, 0.7f, 0.3f, 0.35f), b = new Color(1f, 0.6f, 0.25f, 0.3f), radius = 0.01f }, true, 1.6f);
                var hm = halo.GetComponent<ParticleSystem>().main; hm.maxParticles = 3; hm.playOnAwake = false; hm.simulationSpace = ParticleSystemSimulationSpace.Local;
                halo.GetComponent<ParticleSystemRenderer>().sortingOrder = 1;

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
        static void UpgradeOjas()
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
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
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

        static Vector2 V(float x, float y) => new Vector2(x, y);
    }
}
