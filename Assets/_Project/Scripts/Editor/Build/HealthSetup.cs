using System.IO;
using Ojas.Enemies;
using Ojas.Player;
using Ojas.UI.HUD;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;
using UnityEngine.UI;
using static Ojas.EditorTools.Build.OjasPrefabFactory;

namespace Ojas.EditorTools.Build
{
    /// <summary>
    /// Health and the dash power-up (GDD 5.4, 5.5, 6.2, 9.2):
    /// writes the agreed values into the config assets (enemy health and damage, dash 3 damage, 30 s recharge, 1 s per orb),
    /// draws the HUD sprites into Atlas_HUD, builds the EnergyHUD prefab (light energy = health, top-left),
    /// adds red health pips to the enemy prefabs, and puts the HUD in the level scenes. Safe to run again.
    /// </summary>
    public static class HealthSetup
    {
        const string SpriteDir = "Assets/_Project/Art/Sprites/UI/HUD/";
        const string AtlasPath = "Assets/_Project/Art/Atlases/Atlas_HUD.spriteatlas";
        const string HudPath = Prefabs + "UI/EnergyHUD.prefab";
        const string HudName = "EnergyHUD";
        const int BarW = 512, BarH = 40;
        static readonly string[] Sprites = { "Hud_BarBack", "Hud_BarFill", "Hud_BarGlow", "Hud_Sun", "Hud_Pip" };
        static readonly string[] Scenes =
        {
            "Assets/_Project/Scenes/Prototype/Prototype.unity",
            "Assets/_Project/Scenes/Levels/Level_01.unity",
            "Assets/_Project/Scenes/Levels/Level_02.unity",
        };

        [MenuItem("OJAS/Build/Health and Dash Power-up")]
        public static void BuildAll()
        {
            if (Application.isPlaying) { Debug.LogError("[HealthSetup] Stop Play mode first."); return; }
            if (EditorSceneManager.GetActiveScene().isDirty) { Debug.LogError("[HealthSetup] Save the open scene first (it has unsaved changes)."); return; }
            string active = EditorSceneManager.GetActiveScene().path;
            BuildAssets();
            foreach (string path in Scenes)
            {
                if (!File.Exists(path)) continue;
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                AddToOpenScene();
                EditorSceneManager.SaveScene(scene);
            }
            if (!string.IsNullOrEmpty(active)) EditorSceneManager.OpenScene(active, OpenSceneMode.Single);
            Debug.Log("[HealthSetup] Health values, energy HUD and enemy pips built; HUD added to " + Scenes.Length + " scenes.");
        }

        /// <summary>Values, sprites, atlas, HUD prefab and enemy pips (no scenes).</summary>
        public static void BuildAssets()
        {
            ApplyValues();
            DrawSprites();
            MakeAtlas();
            BuildHud();
            AddPips();
            AssetDatabase.SaveAssets();
        }

        /// <summary>Puts one EnergyHUD into the open scene (the level builders call this).</summary>
        public static void AddToOpenScene()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(HudPath);
            if (prefab == null) { BuildAssets(); prefab = AssetDatabase.LoadAssetAtPath<GameObject>(HudPath); }
            if (prefab == null) { Debug.LogError("[HealthSetup] EnergyHUD prefab could not be built."); return; }
            var old = GameObject.Find(HudName);
            if (old != null) Object.DestroyImmediate(old);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = HudName;
            EditorSceneManager.MarkSceneDirty(go.scene);
        }

        // ------------------------------------------------------------------ values (agreed with the user)
        static void ApplyValues()
        {
            SetEnemy("BatConfig", 1, 25f);
            SetEnemy("SlimeConfig", 2, 25f);
            SetEnemy("SpitterConfig", 3, 30f);
            SetEnemy("BruteConfig", 4, 34f);
            var brute = AssetDatabase.LoadAssetAtPath<BruteConfig>(Configs + "BruteConfig.asset");
            if (brute != null) { brute.chargeDamage = 50f; EditorUtility.SetDirty(brute); }
            var spitter = AssetDatabase.LoadAssetAtPath<SpitterConfig>(Configs + "SpitterConfig.asset");
            if (spitter != null) { spitter.orbDamage = 20f; EditorUtility.SetDirty(spitter); }

            var ojas = AssetDatabase.LoadAssetAtPath<OjasConfig>(Configs + "OjasConfig.asset");
            if (ojas == null) { Debug.LogError("[HealthSetup] OjasConfig.asset not found."); return; }
            ojas.dashDamage = 3;
            ojas.dashKillRefills = false;
            ojas.dashRechargeTime = 30f;
            ojas.dashOrbRechargeBonus = 1f;
            ojas.strikeDamage = 1;
            ojas.stompDamage = 1;
            EditorUtility.SetDirty(ojas);
        }

        static void SetEnemy(string asset, int health, float contact)
        {
            var cfg = AssetDatabase.LoadAssetAtPath<EnemyConfig>(Configs + asset + ".asset");
            if (cfg == null) { Debug.LogError("[HealthSetup] " + asset + ".asset not found."); return; }
            cfg.maxHealth = health;
            cfg.contactDamage = contact;
            EditorUtility.SetDirty(cfg);
        }

        // ------------------------------------------------------------------ sprites
        static void DrawSprites()
        {
            Directory.CreateDirectory(SpriteDir);
            float r = BarH * 0.5f;
            // Capsule distance (negative inside), for the bar pieces.
            System.Func<float, float, float, float> capsule = (x, y, inset) =>
            {
                float cx = Mathf.Clamp(x, r, BarW - r);
                float dx = x - cx, dy = y - r;
                return Mathf.Sqrt(dx * dx + dy * dy) - (r - inset);
            };
            // Back: dark glass with a thin warm rim.
            Draw("Hud_BarBack", BarW, BarH, (x, y) =>
            {
                float d = capsule(x, y, 1f);
                float inside = Cover(-d);
                float rim = Cover(1.6f - Mathf.Abs(d + 1.2f));
                Color c = Color.Lerp(new Color(0.05f, 0.04f, 0.03f, 0.72f), new Color(1f, 0.85f, 0.55f, 0.9f), rim);
                c.a *= Mathf.Max(inside, rim);
                return c;
            });
            // Fill: white (tinted gold in UI), a little brighter along the top edge.
            Draw("Hud_BarFill", BarW, BarH, (x, y) =>
            {
                float d = capsule(x, y, 5f);
                float shade = Mathf.Lerp(0.78f, 1f, Mathf.Clamp01(y / BarH));
                return new Color(shade, shade, shade, Cover(-d));
            });
            // Glow: a soft halo around the bar (flashed on refills).
            Draw("Hud_BarGlow", BarW, BarH, (x, y) =>
            {
                float d = capsule(x, y, 8f);
                float a = d < 0f ? 0.6f : Mathf.Exp(-(d * d) / (2f * 5f * 5f)) * 0.6f;
                return White(a);
            });
            // Sun: a disc with eight soft rays.
            const int S = 128; const float C = S * 0.5f;
            Draw("Hud_Sun", S, S, (x, y) =>
            {
                float dx = x - C, dy = y - C, d = Mathf.Sqrt(dx * dx + dy * dy);
                float disc = Cover(24f - d);
                float ang = Mathf.Atan2(dy, dx);
                float ray = Mathf.Pow(Mathf.Abs(Mathf.Cos(ang * 4f)), 8f) * Cover(58f - d) * Mathf.Clamp01((d - 22f) / 8f);
                float halo = Mathf.Exp(-(d - 24f) * (d - 24f) / (2f * 10f * 10f)) * 0.45f * Cover(62f - d);
                return White(Mathf.Max(disc, Mathf.Max(ray, halo)));
            });
            // Enemy health pip: a small diamond with a soft edge.
            const int P = 64;
            Draw("Hud_Pip", P, P, (x, y) =>
            {
                float d = Mathf.Abs(x - P * 0.5f) + Mathf.Abs(y - P * 0.5f);
                return White(Cover(26f - d));
            });
            AssetDatabase.Refresh();

            foreach (string n in Sprites)
            {
                var imp = (TextureImporter)AssetImporter.GetAtPath(SpriteDir + n + ".png");
                var s = new TextureImporterSettings();
                imp.ReadTextureSettings(s);
                s.textureType = TextureImporterType.Sprite;
                s.spriteMode = (int)SpriteImportMode.Single;
                s.spritePixelsPerUnit = n == "Hud_Pip" ? 320f : 100f; // pip: 0.2 units wide in the world
                s.spriteMeshType = SpriteMeshType.FullRect;
                s.mipmapEnabled = false;
                s.readable = false;
                s.alphaIsTransparency = true;
                s.filterMode = FilterMode.Bilinear;
                imp.SetTextureSettings(s);
                imp.maxTextureSize = 512;
                imp.textureCompression = TextureImporterCompression.Uncompressed; // compressed once, in the atlas
                imp.SaveAndReimport();
            }
        }

        static float Cover(float signedPixels) => Mathf.Clamp01(signedPixels + 0.5f);
        static Color White(float a) => new Color(1f, 1f, 1f, Mathf.Clamp01(a));

        static void Draw(string name, int w, int h, System.Func<float, float, Color> pixel)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[y * w + x] = pixel(x + 0.5f, y + 0.5f);
            tex.SetPixels(px);
            File.WriteAllBytes(SpriteDir + name + ".png", tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        static Sprite Load(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDir + name + ".png");

        static void MakeAtlas()
        {
            var atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(AtlasPath);
            if (atlas == null) { atlas = new SpriteAtlas(); AssetDatabase.CreateAsset(atlas, AtlasPath); }
            atlas.Remove(atlas.GetPackables());
            var list = new Object[Sprites.Length];
            for (int i = 0; i < Sprites.Length; i++) list[i] = Load(Sprites[i]);
            atlas.Add(list);
            atlas.SetPackingSettings(new SpriteAtlasPackingSettings { enableRotation = false, enableTightPacking = false, padding = 4 });
            atlas.SetTextureSettings(new SpriteAtlasTextureSettings { generateMipMaps = false, readable = false, sRGB = true, filterMode = FilterMode.Bilinear });
            var android = atlas.GetPlatformSettings("Android");
            android.overridden = true;
            android.maxTextureSize = 1024;
            android.format = TextureImporterFormat.ASTC_6x6;
            atlas.SetPlatformSettings(android);
            atlas.SetIncludeInBuild(true);
            EditorUtility.SetDirty(atlas);
            AssetDatabase.SaveAssets();
        }

        // ------------------------------------------------------------------ HUD prefab
        static void BuildHud()
        {
            var go = new GameObject(HudName);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 25;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f;

            var safe = Rect("SafeArea", go.transform);
            safe.anchorMin = Vector2.zero; safe.anchorMax = Vector2.one;
            safe.offsetMin = safe.offsetMax = Vector2.zero;
            safe.gameObject.AddComponent<Ojas.UI.SafeAreaFitter>();

            // Top-left: sun icon, then the bar to its right.
            var root = Rect("Bar", safe);
            root.anchorMin = root.anchorMax = new Vector2(0f, 1f);
            root.pivot = new Vector2(0f, 1f);
            root.anchoredPosition = new Vector2(48f, -44f);
            root.sizeDelta = new Vector2(96f + 14f + BarW * 0.8f, 96f);

            Vector2 barSize = new Vector2(BarW * 0.8f, BarH * 0.8f);
            Vector2 barPos = new Vector2(96f + 14f + barSize.x * 0.5f, -48f);
            Image back = Img(root, "Back", Load("Hud_BarBack"), Color.white, barPos, barSize);
            Image glow = Img(root, "Glow", Load("Hud_BarGlow"), new Color(1f, 0.9f, 0.6f, 1f), barPos, barSize + new Vector2(10f, 10f));
            Image lag = Img(root, "Lag", Load("Hud_BarFill"), new Color(1f, 0.55f, 0.3f, 0.85f), barPos, barSize);
            Image fill = Img(root, "Fill", Load("Hud_BarFill"), new Color(1f, 0.82f, 0.35f, 1f), barPos, barSize);
            Image sun = Img(root, "Sun", Load("Hud_Sun"), new Color(1f, 0.82f, 0.35f, 1f), new Vector2(48f, -48f), new Vector2(96f, 96f));
            back.transform.SetAsFirstSibling();

            var bar = go.AddComponent<EnergyBar>();
            Set(bar, "fill", fill);
            Set(bar, "lag", lag);
            Set(bar, "glow", glow);
            Set(bar, "sun", (RectTransform)sun.transform);
            Set(bar, "sunGraphic", sun);
            Save(go, HudPath);
        }

        static RectTransform Rect(string name, Transform parent)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            return rt;
        }

        static Image Img(Transform parent, string name, Sprite sprite, Color color, Vector2 pos, Vector2 size)
        {
            var rt = Rect(name, parent);
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        // ------------------------------------------------------------------ enemy pips
        static void AddPips()
        {
            Sprite pip = Load("Hud_Pip");
            Material mat = Mat("Sprite_Unlit");
            if (pip == null) { Debug.LogError("[HealthSetup] Hud_Pip sprite missing."); return; }
            foreach (string n in new[] { "ShadowBat", "ShadowSlime", "ShadowSpitter", "ShadowBrute" })
            {
                string path = Prefabs + "Enemies/" + n + ".prefab";
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var enemy = root.GetComponent<EnemyBase>();
                    if (enemy == null) { Debug.LogError("[HealthSetup] " + n + " has no EnemyBase on its root."); continue; }
                    // Row height: just above the tallest sprite.
                    float top = 0.8f;
                    foreach (var sr in root.GetComponentsInChildren<SpriteRenderer>(true))
                        if (sr.sprite != null) top = Mathf.Max(top, sr.bounds.max.y - root.transform.position.y);
                    var pips = root.GetComponent<EnemyHealthPips>();
                    if (pips == null) pips = root.AddComponent<EnemyHealthPips>();
                    Set(pips, "enemy", enemy);
                    Set(pips, "pipSprite", pip);
                    Set(pips, "pipMaterial", mat);
                    var so = new SerializedObject(pips);
                    so.FindProperty("height").floatValue = Mathf.Min(top + 0.3f, 3f);
                    so.FindProperty("spacing").floatValue = 0.34f;
                    so.FindProperty("pipSize").floatValue = 0.27f;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
        }
    }
}
