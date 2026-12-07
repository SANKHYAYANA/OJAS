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
        // The bar art (HealthBarArt cuts it from the user's painting) is 1024 px wide; shown at this scale on the 1080p canvas.
        const float BarScale = 0.625f;
        static readonly string[] Sprites = { "Hud_Sun", "Hud_Pip", "HealthBar_Frame", "HealthBar_Fill" };
        static readonly string[] OldSprites = { "Hud_BarBack", "Hud_BarFill", "Hud_BarGlow" };
        static Rect fillRect = new Rect(255f, 109f, 756f, 61f); // set by HealthBarArt.Cut (halved crop pixels, top-left origin)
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
            // The bar itself: the user's painted health bar, cut into a frame and a tintable fill.
            foreach (string old in OldSprites)
                if (File.Exists(SpriteDir + old + ".png")) AssetDatabase.DeleteAsset(SpriteDir + old + ".png");
            var cut = HealthBarArt.Cut(SpriteDir);
            if (cut.ok) fillRect = cut.fillRect;
            else Debug.LogError("[HealthSetup] The health bar art could not be cut; the HUD will miss its frame.");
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
                imp.maxTextureSize = n.StartsWith("HealthBar_") ? 1024 : 512;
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

            // Top-left: the painted bar (knight medallion, sun banner, gold frame). Everything inside "Bar" is laid out
            // in the art's own pixels times BarScale, from its top-left corner.
            const float s = BarScale;
            var root = Rect("Bar", safe);
            root.anchorMin = root.anchorMax = new Vector2(0f, 1f);
            root.pivot = new Vector2(0.11f, 0.5f); // the medallion: hit flinches scale around it
            root.sizeDelta = new Vector2(1024f * s, 295f * s);
            root.anchoredPosition = new Vector2(28f + root.sizeDelta.x * root.pivot.x, -16f - root.sizeDelta.y * 0.5f);

            Vector2 framePos = new Vector2(root.sizeDelta.x * 0.5f, -root.sizeDelta.y * 0.5f);
            Vector2 fillSize = new Vector2(fillRect.width * s, fillRect.height * s);
            Vector2 fillPos = new Vector2((fillRect.x + fillRect.width * 0.5f) * s, -(fillRect.y + fillRect.height * 0.5f) * s);

            Image frame = Img(root, "Frame", Load("HealthBar_Frame"), Color.white, framePos, root.sizeDelta, true);
            Image lag = Img(root, "Lag", Load("HealthBar_Fill"), new Color(1f, 0.55f, 0.3f, 0.85f), fillPos, fillSize, true);
            Image fill = Img(root, "Fill", Load("HealthBar_Fill"), new Color(1f, 0.82f, 0.35f, 1f), fillPos, fillSize, true);
            Image glow = Img(root, "Glow", Load("HealthBar_Fill"), Color.white, fillPos, fillSize, true);
            // The sun on the knight's face: a glow over the painted one (pulses when low, flares on a refill).
            Image sun = Img(root, "SunGlow", Load("Hud_Sun"), new Color(1f, 0.82f, 0.35f, 0f), new Vector2(114f * s, -150f * s), new Vector2(58f, 58f), false);

            // The live number, where the painting had "100 / 100".
            var textRt = Rect("Value", root);
            textRt.anchorMin = textRt.anchorMax = new Vector2(0f, 1f);
            textRt.pivot = new Vector2(1f, 0.5f);
            textRt.anchoredPosition = new Vector2((fillRect.xMax - 36f) * s, -(fillRect.y + fillRect.height * 0.5f) * s);
            textRt.sizeDelta = new Vector2(220f, fillSize.y + 8f);
            var text = textRt.gameObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = Mathf.RoundToInt(fillSize.y * 0.62f);
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleRight;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.color = new Color(1f, 0.94f, 0.82f, 1f);
            text.raycastTarget = false;
            text.text = "100 / 100";
            var outline = textRt.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.12f, 0.05f, 0.02f, 0.85f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            var bar = go.AddComponent<EnergyBar>();
            Set(bar, "fill", fill);
            Set(bar, "lag", lag);
            Set(bar, "glow", glow);
            Set(bar, "sun", (RectTransform)sun.transform);
            Set(bar, "sunGraphic", sun);
            Set(bar, "valueText", text);
            Set(bar, "punchRoot", root);
            Save(go, HudPath);
        }

        static RectTransform Rect(string name, Transform parent)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            return rt;
        }

        static Image Img(Transform parent, string name, Sprite sprite, Color color, Vector2 pos, Vector2 size, bool preserve = false)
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
            img.preserveAspect = preserve;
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
