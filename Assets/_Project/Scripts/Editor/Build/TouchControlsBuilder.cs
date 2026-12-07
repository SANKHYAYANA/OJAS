using System.IO;
using Ojas.UI.Controls;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.U2D;
using UnityEngine.UI;

namespace Ojas.EditorTools.Build
{
    /// <summary>
    /// Builds the on-screen controls (Left, Right, Jump, Strike, Dash) from the user's painted buttons (ButtonArt cuts them
    /// from Docs/Reference/HUD/Buttons_Source.png) plus drawn press effects (halo, shadow, ring light, ripple),
    /// packs them in Atlas_UI_Touch, saves Prefabs/UI/TouchControls.prefab and adds it to the level scenes.
    /// The level builders call <see cref="AddToOpenScene"/> so a rebuild keeps the controls.
    /// </summary>
    public static class TouchControlsBuilder
    {
        const string SpriteDir = "Assets/_Project/Art/Sprites/UI/Touch/";
        const string AtlasPath = "Assets/_Project/Art/Atlases/Atlas_UI_Touch.spriteatlas";
        const string PrefabPath = OjasPrefabFactory.Prefabs + "UI/TouchControls.prefab";
        const string ObjectName = "TouchControls";
        static readonly string[] Effects = { "Touch_Disc", "Touch_Rim", "Touch_Ripple", "Touch_Halo", "Touch_CooldownRing" };
        static readonly string[] OldIcons = { "Touch_Chevron", "Touch_Jump", "Touch_Dash", "Touch_Strike" };
        static string[] AllSprites()
        {
            var all = new string[Effects.Length + ButtonArt.Names.Length];
            Effects.CopyTo(all, 0);
            ButtonArt.Names.CopyTo(all, Effects.Length);
            // Btn_Burst is cut too but kept out of the atlas until Light Burst exists (Level 9).
            int burst = System.Array.IndexOf(all, "Btn_Burst");
            if (burst >= 0) { var trimmed = new string[all.Length - 1]; System.Array.Copy(all, 0, trimmed, 0, burst); System.Array.Copy(all, burst + 1, trimmed, burst, all.Length - burst - 1); all = trimmed; }
            return all;
        }
        static readonly string[] Scenes =
        {
            "Assets/_Project/Scenes/Test_Movement.unity",
            "Assets/_Project/Scenes/Levels/Level_01.unity",
            "Assets/_Project/Scenes/Levels/Level_02.unity",
            "Assets/_Project/Scenes/Prototype/Prototype.unity",
        };

        // Layout on a 1920 x 1080 reference canvas (matched on height, landscape). GDD: at least 120 px.
        const float MoveSize = 190f, JumpSize = 215f;
        static readonly Vector2 LeftPos = new Vector2(175f, 165f);
        static readonly Vector2 RightPos = new Vector2(400f, 165f);
        static readonly Vector2 JumpPos = new Vector2(-195f, 175f);
        const float DashSize = 165f;
        static readonly Vector2 DashPos = new Vector2(-330f, 400f); // up and left of Jump: one thumb roll away
        const float StrikeSize = 175f;
        static readonly Vector2 StrikePos = new Vector2(-440f, 150f); // left of Jump, same thumb

        [MenuItem("OJAS/Build/Touch Controls")]
        public static void BuildAll()
        {
            if (Application.isPlaying) { Debug.LogError("[TouchControlsBuilder] Stop Play mode first."); return; }
            if (EditorSceneManager.GetActiveScene().isDirty) { Debug.LogError("[TouchControlsBuilder] Save the open scene first (it has unsaved changes)."); return; }
            string active = EditorSceneManager.GetActiveScene().path;

            DrawSprites();
            MakeAtlas();
            BuildPrefab();
            foreach (string path in Scenes)
            {
                if (!File.Exists(path)) continue;
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                AddToOpenScene();
                EditorSceneManager.SaveScene(scene);
            }
            if (!string.IsNullOrEmpty(active)) EditorSceneManager.OpenScene(active, OpenSceneMode.Single);
            Debug.Log("[TouchControlsBuilder] Touch controls built and added to " + Scenes.Length + " scenes.");
        }

        /// <summary>Puts one TouchControls instance (and an EventSystem) into the open scene.</summary>
        public static void AddToOpenScene()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null) { BuildAllAssetsOnly(); prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath); }
            var old = GameObject.Find(ObjectName);
            if (old != null) Object.DestroyImmediate(old);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = ObjectName;
            if (Object.FindFirstObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<InputSystemUIInputModule>();
            }
            EditorSceneManager.MarkSceneDirty(go.scene);
        }

        static void BuildAllAssetsOnly()
        {
            DrawSprites();
            MakeAtlas();
            BuildPrefab();
        }

        // ------------------------------------------------------------------ sprites
        static void DrawSprites()
        {
            Directory.CreateDirectory(SpriteDir);
            const int S = 256;
            const float C = S * 0.5f;

            // Disc: lighter centre, darker edge once tinted.
            Draw("Touch_Disc", S, (x, y) =>
            {
                float d = Mathf.Sqrt((x - C) * (x - C) + (y - C) * (y - C));
                float a = Cover(120f - d);
                float shade = Mathf.Lerp(1f, 0.62f, Mathf.Pow(d / 120f, 2f));
                return new Color(shade, shade, shade, a);
            });
            Draw("Touch_Rim", S, (x, y) => White(Cover(3.2f - Mathf.Abs(Dist(x, y, C) - 117f))));
            Draw("Touch_Ripple", S, (x, y) => White(Cover(1.6f - Mathf.Abs(Dist(x, y, C) - 120f))));
            Draw("Touch_Halo", S, (x, y) =>
            {
                float r = Dist(x, y, C), d = r - 86f;
                float a = Mathf.Exp(-(d * d) / (2f * 12f * 12f));
                if (d < 0f) a = Mathf.Max(a, 0.18f * Mathf.Exp(d / 40f)); // faint warm fill inside
                return White(a * Cover(126f - r)); // fades out before the texture edge: no square corners
            });

            // The buttons themselves: the user's painted set, cut from the art sheet (labels removed).
            foreach (string old in OldIcons)
                if (File.Exists(SpriteDir + old + ".png")) AssetDatabase.DeleteAsset(SpriteDir + old + ".png");
            if (!ButtonArt.Cut(SpriteDir)) Debug.LogError("[TouchControlsBuilder] The painted buttons could not be cut; buttons will be blank.");
            // Cooldown ring: thicker than the rim, drawn as a radial fill in UI.
            Draw("Touch_CooldownRing", S, (x, y) => White(Cover(6f - Mathf.Abs(Dist(x, y, C) - 110f))));
            AssetDatabase.Refresh();

            foreach (string n in AllSprites())
            {
                var imp = (TextureImporter)AssetImporter.GetAtPath(SpriteDir + n + ".png");
                var s = new TextureImporterSettings();
                imp.ReadTextureSettings(s);
                s.textureType = TextureImporterType.Sprite;
                s.spriteMode = (int)SpriteImportMode.Single;
                s.spritePixelsPerUnit = 100f;
                s.spriteMeshType = SpriteMeshType.FullRect;
                s.mipmapEnabled = false;
                s.readable = false;
                s.alphaIsTransparency = true;
                s.filterMode = FilterMode.Bilinear;
                imp.SetTextureSettings(s);
                imp.maxTextureSize = 256;
                imp.textureCompression = TextureImporterCompression.Uncompressed; // compressed once, in the atlas
                imp.SaveAndReimport();
            }
        }

        static float Dist(float x, float y, float c) => Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
        static float Cover(float signedPixels) => Mathf.Clamp01(signedPixels + 0.5f); // 1 px anti-aliasing
        static Color White(float a) => new Color(1f, 1f, 1f, Mathf.Clamp01(a));

        static float Seg(float px, float py, float ax, float ay, float bx, float by)
        {
            float dx = bx - ax, dy = by - ay;
            float t = Mathf.Clamp01(((px - ax) * dx + (py - ay) * dy) / (dx * dx + dy * dy));
            float qx = ax + dx * t - px, qy = ay + dy * t - py;
            return Mathf.Sqrt(qx * qx + qy * qy);
        }

        static void Draw(string name, int size, System.Func<float, float, Color> pixel)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    px[y * size + x] = pixel(x + 0.5f, y + 0.5f);
            tex.SetPixels(px);
            File.WriteAllBytes(SpriteDir + name + ".png", tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        static Sprite Load(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDir + name + ".png");

        static void MakeAtlas()
        {
            var atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(AtlasPath);
            if (atlas == null)
            {
                atlas = new SpriteAtlas();
                AssetDatabase.CreateAsset(atlas, AtlasPath);
            }
            atlas.Remove(atlas.GetPackables());
            string[] all = AllSprites();
            var list = new Object[all.Length];
            for (int i = 0; i < all.Length; i++) list[i] = Load(all[i]);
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

        // ------------------------------------------------------------------ prefab
        static void BuildPrefab()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
            var root = new GameObject(ObjectName, typeof(RectTransform));
            try
            {
                var canvas = root.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 40; // below the Results screen (50)
                var scaler = root.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 1f;
                root.AddComponent<GraphicRaycaster>();
                root.AddComponent<CanvasGroup>();
                var controls = root.AddComponent<TouchControls>();
                // Buttons live inside the device safe area (never under a notch or rounded corner).
                var safe = new GameObject("SafeArea", typeof(RectTransform)).GetComponent<RectTransform>();
                safe.SetParent(root.transform, false);
                safe.anchorMin = Vector2.zero; safe.anchorMax = Vector2.one;
                safe.offsetMin = safe.offsetMax = Vector2.zero;
                safe.gameObject.AddComponent<Ojas.UI.SafeAreaFitter>();

                var left = Button(safe, controls, "Left", new Vector2(0f, 0f), LeftPos, MoveSize, "Btn_Left", true);
                var right = Button(safe, controls, "Right", new Vector2(0f, 0f), RightPos, MoveSize, "Btn_Right", true);
                var jump = Button(safe, controls, "Jump", new Vector2(1f, 0f), JumpPos, JumpSize, "Btn_Jump", false);
                OjasPrefabFactory.Set(controls, "left", left);
                OjasPrefabFactory.Set(controls, "right", right);
                OjasPrefabFactory.Set(controls, "jump", jump);

                var strike = Button(safe, controls, "Strike", new Vector2(1f, 0f), StrikePos, StrikeSize, "Btn_Strike", false);
                OjasPrefabFactory.Set(controls, "strike", strike);

                var dash = Button(safe, controls, "Dash", new Vector2(1f, 0f), DashPos, DashSize, "Btn_Dash", false);
                OjasPrefabFactory.Set(controls, "dash", dash);
                var ringImg = Img(dash.transform, "CooldownRing", Load("Touch_CooldownRing"), Color.white, DashSize * 0.93f * 128f / 110f); // on the gold band
                ringImg.transform.SetSiblingIndex(1); // above the content, below the ripple
                var ring = dash.gameObject.AddComponent<DashCooldownRing>();
                OjasPrefabFactory.Set(ring, "ring", ringImg);
                OjasPrefabFactory.Set(ring, "icon", dash.transform.Find("Content/Art").GetComponent<Image>());
                OjasPrefabFactory.Set(ring, "popRoot", ringImg.rectTransform);

                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally { Object.DestroyImmediate(root); }
        }

        // size = the painted ring's diameter on the 1080p canvas; the art (with its spikes) is drawn a bit larger.
        static TouchButton Button(Transform parent, TouchControls controls, string name, Vector2 anchor, Vector2 pos, float size,
            string artSprite, bool slideAcross)
        {
            // Root: invisible, slightly larger hit area (alpha 0 is culled, so it costs no draw).
            var hit = Img(parent, name, null, new Color(1f, 1f, 1f, 0f), size * 1.15f);
            hit.raycastTarget = true;
            var rt = hit.rectTransform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.anchoredPosition = pos;

            var content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(rt, false);
            content.sizeDelta = new Vector2(size, size);

            // Back to front: warm halo (pressed), soft drop shadow (the button "sinks" when pressed), the painted
            // button, then a light on its gold ring (pressed). The press ripple spreads from the ring.
            var halo = Img(content, "Halo", Load("Touch_Halo"), Color.white, size * 1.4f);
            var fill = Img(content, "Shadow", Load("Touch_Disc"), Color.white, size * 1.08f);
            fill.rectTransform.anchoredPosition = new Vector2(0f, -7f);
            var art = Img(content, "Art", Load(artSprite), Color.white, size / Mathf.Max(0.5f, ButtonArt.RingFraction));
            var rim = Img(content, "RingLight", Load("Touch_Rim"), Color.white, size * 128f / 117f);
            var ripple = Img(rt, "Ripple", Load("Touch_Ripple"), Color.white, size * 128f / 120f);

            var visual = hit.gameObject.AddComponent<TouchButtonVisual>();
            OjasPrefabFactory.Set(visual, "content", content);
            OjasPrefabFactory.Set(visual, "fill", fill);
            OjasPrefabFactory.Set(visual, "rim", rim);
            OjasPrefabFactory.Set(visual, "halo", halo);
            OjasPrefabFactory.Set(visual, "ripple", ripple);
            OjasPrefabFactory.Set(visual, "icon", art);
            var so = new SerializedObject(visual);
            so.FindProperty("iconNudge").vector2Value = Vector2.zero; // the icon is painted into the art
            so.FindProperty("fillNormal").colorValue = new Color(0f, 0f, 0f, 0.35f);
            so.FindProperty("fillPressed").colorValue = new Color(0f, 0f, 0f, 0.12f);
            so.FindProperty("rimNormal").colorValue = new Color(1f, 0.85f, 0.5f, 0f);
            so.FindProperty("rimPressed").colorValue = new Color(1f, 0.92f, 0.62f, 0.85f);
            so.FindProperty("iconNormal").colorValue = new Color(0.9f, 0.9f, 0.9f, 0.92f);
            so.FindProperty("iconPressed").colorValue = Color.white;
            so.ApplyModifiedPropertiesWithoutUndo();

            var button = hit.gameObject.AddComponent<TouchButton>();
            OjasPrefabFactory.Set(button, "controls", controls);
            OjasPrefabFactory.Set(button, "visual", visual);
            var bso = new SerializedObject(button);
            bso.FindProperty("slideAcross").boolValue = slideAcross;
            bso.ApplyModifiedPropertiesWithoutUndo();
            return button;
        }

        static Image Img(Transform parent, string name, Sprite sprite, Color color, float size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            img.rectTransform.sizeDelta = new Vector2(size, size);
            return img;
        }
    }
}
