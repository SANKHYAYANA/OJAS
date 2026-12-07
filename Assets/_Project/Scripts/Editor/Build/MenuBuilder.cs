using System.Collections.Generic;
using System.IO;
using Ojas.Systems;
using Ojas.UI;
using Ojas.UI.Menu;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.U2D;
using UnityEngine.UI;

namespace Ojas.EditorTools.Build
{
    /// <summary>
    /// Builds the main menu and the pause menu from the user's painted menu (GDD 9.1):
    ///  - sprites (MenuArt) and Atlas_Menu, the LevelCatalog asset,
    ///  - the MainMenu scene: painting, buttons over the painted ones, Levels / Settings / Credits screens, ambience,
    ///  - Prefabs/UI/PauseMenu.prefab (Pause button + pause menu + settings), added to the level scenes,
    ///  - build settings: MainMenu first.
    /// Safe to run again. The level builders call <see cref="AddPauseToOpenScene"/>.
    /// </summary>
    public static class MenuBuilder
    {
        const string SpriteDir = "Assets/_Project/Art/Sprites/UI/Menu/";
        const string AtlasPath = "Assets/_Project/Art/Atlases/Atlas_Menu.spriteatlas";
        const string CatalogPath = OjasPrefabFactory.Configs + "LevelCatalog.asset";
        const string MenuScenePath = "Assets/_Project/Scenes/MainMenu.unity";
        const string PausePath = OjasPrefabFactory.Prefabs + "UI/PauseMenu.prefab";
        const string PauseName = "PauseMenu";
        const string TouchDir = "Assets/_Project/Art/Sprites/UI/Touch/";
        static readonly string[] LevelScenes =
        {
            "Assets/_Project/Scenes/Prototype/Prototype.unity",
            "Assets/_Project/Scenes/Levels/Level_01.unity",
            "Assets/_Project/Scenes/Levels/Level_02.unity",
        };

        static readonly Color Gold = new Color(1f, 0.8f, 0.4f), Cream = new Color(1f, 0.93f, 0.78f), OutlineColor = new Color(0.1f, 0.05f, 0.02f, 0.9f);
        const float K = 1080f / MenuArt.SrcH; // painting pixels -> canvas units (the painting fills the screen height)
        static Font font;

        [MenuItem("OJAS/Build/Main Menu and Pause")]
        public static void BuildAll()
        {
            if (Application.isPlaying) { Debug.LogError("[MenuBuilder] Stop Play mode first."); return; }
            if (EditorSceneManager.GetActiveScene().isDirty) { Debug.LogError("[MenuBuilder] Save the open scene first (it has unsaved changes)."); return; }
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            if (!BuildSprites()) return;
            LevelCatalog catalog = BuildCatalog();
            BuildPausePrefab();
            foreach (string path in LevelScenes)
            {
                if (!File.Exists(path)) continue;
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                AddPauseToOpenScene();
                EditorSceneManager.SaveScene(scene);
            }
            BuildMenuScene(catalog);
            UpdateBuildSettings();
            Debug.Log("[MenuBuilder] Main menu scene, pause menu (in " + LevelScenes.Length + " scenes) and build settings done.");
        }

        /// <summary>Puts one PauseMenu into the open level scene (the level builders call this).</summary>
        public static void AddPauseToOpenScene()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PausePath);
            if (prefab == null)
            {
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (!BuildSprites()) return;
                BuildPausePrefab();
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PausePath);
            }
            if (prefab == null) { Debug.LogError("[MenuBuilder] PauseMenu prefab could not be built."); return; }
            var old = GameObject.Find(PauseName);
            if (old != null) Object.DestroyImmediate(old);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = PauseName;
            if (Object.FindFirstObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<InputSystemUIInputModule>();
            }
            EditorSceneManager.MarkSceneDirty(go.scene);
        }

        // ------------------------------------------------------------------ sprites
        static readonly string[] AtlasSprites =
        {
            "MenuBtn_Play", "MenuBtn_Continue", "MenuBtn_Levels", "MenuBtn_Settings", "MenuBtn_Credits", "MenuBtn_Exit",
            "Plate_Secondary", "Plate_Primary", "Menu_Panel", "Menu_GlowRound", "Menu_GlowWide", "Menu_Ember",
            "Slider_Track", "Slider_Fill", "Slider_Knob", "Menu_Sun",
        };

        static bool BuildSprites()
        {
            if (!MenuArt.Cut(SpriteDir)) return false;
            AssetDatabase.Refresh();

            // Background: its own texture (2048 allowed for backgrounds), ASTC on Android, never in the atlas.
            var bg = (TextureImporter)AssetImporter.GetAtPath(SpriteDir + "Menu_BG.png");
            ImportSprite(bg, Vector4.zero, 2048);
            bg.textureCompression = TextureImporterCompression.Compressed;
            var android = bg.GetPlatformTextureSettings("Android");
            android.overridden = true; android.maxTextureSize = 2048; android.format = TextureImporterFormat.ASTC_6x6;
            bg.SetPlatformTextureSettings(android);
            bg.SaveAndReimport();

            foreach (string n in AtlasSprites)
            {
                var imp = (TextureImporter)AssetImporter.GetAtPath(SpriteDir + n + ".png");
                if (imp == null) { Debug.LogError("[MenuBuilder] Missing sprite " + n); return false; }
                Vector4 border = n == "Menu_Panel" ? MenuArt.PanelBorder
                    : n.StartsWith("Plate_") ? MenuArt.PlateBorder
                    : n == "Slider_Track" || n == "Slider_Fill" ? MenuArt.SliderBorder : Vector4.zero;
                ImportSprite(imp, border, 1024);
                imp.textureCompression = TextureImporterCompression.Uncompressed; // compressed once, in the atlas
                imp.SaveAndReimport();
            }

            var atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(AtlasPath);
            if (atlas == null) { atlas = new SpriteAtlas(); AssetDatabase.CreateAsset(atlas, AtlasPath); }
            atlas.Remove(atlas.GetPackables());
            var list = new Object[AtlasSprites.Length];
            for (int i = 0; i < list.Length; i++) list[i] = Load(AtlasSprites[i]);
            atlas.Add(list);
            atlas.SetPackingSettings(new SpriteAtlasPackingSettings { enableRotation = false, enableTightPacking = false, padding = 4 });
            atlas.SetTextureSettings(new SpriteAtlasTextureSettings { generateMipMaps = false, readable = false, sRGB = true, filterMode = FilterMode.Bilinear });
            var def = atlas.GetPlatformSettings("DefaultTexturePlatform");
            def.maxTextureSize = 1024;
            atlas.SetPlatformSettings(def);
            var aa = atlas.GetPlatformSettings("Android");
            aa.overridden = true; aa.maxTextureSize = 1024; aa.format = TextureImporterFormat.ASTC_6x6;
            atlas.SetPlatformSettings(aa);
            atlas.SetIncludeInBuild(true);
            EditorUtility.SetDirty(atlas);
            AssetDatabase.SaveAssets();
            return true;
        }

        static void ImportSprite(TextureImporter imp, Vector4 border, int maxSize)
        {
            var s = new TextureImporterSettings();
            imp.ReadTextureSettings(s);
            s.textureType = TextureImporterType.Sprite;
            s.spriteMode = (int)SpriteImportMode.Single;
            s.spritePixelsPerUnit = 100f;
            s.spriteMeshType = SpriteMeshType.FullRect;
            s.spriteBorder = border;
            s.mipmapEnabled = false;
            s.readable = false;
            s.alphaIsTransparency = true;
            s.filterMode = FilterMode.Bilinear;
            s.wrapMode = TextureWrapMode.Clamp;
            imp.SetTextureSettings(s);
            imp.maxTextureSize = maxSize;
        }

        static Sprite Load(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDir + name + ".png");

        // ------------------------------------------------------------------ catalog
        static LevelCatalog BuildCatalog()
        {
            var cat = AssetDatabase.LoadAssetAtPath<LevelCatalog>(CatalogPath);
            if (cat == null) { cat = ScriptableObject.CreateInstance<LevelCatalog>(); AssetDatabase.CreateAsset(cat, CatalogPath); }
            cat.levels = new[]
            {
                new LevelCatalog.Entry { number = 1, title = "First Light", scene = "Level_01" },
                new LevelCatalog.Entry { number = 2, title = "First Shadows", scene = "Level_02" },
            };
            EditorUtility.SetDirty(cat);
            AssetDatabase.SaveAssets();
            return cat;
        }

        // ------------------------------------------------------------------ main menu scene
        static void BuildMenuScene(LevelCatalog catalog)
        {
            // Opening scenes unloads unused assets: load the catalog again when wiring it.
            string catalogPath = AssetDatabase.GetAssetPath(catalog);
            // The music player comes from Level 1 (it persists between scenes, so the levels reuse it).
            GameObject audioSource = null;
            Scene level1 = default;
            if (File.Exists(LevelScenes[1]))
            {
                level1 = EditorSceneManager.OpenScene(LevelScenes[1], OpenSceneMode.Single);
                foreach (var top in level1.GetRootGameObjects())
                    if (top.GetComponent<AudioManager>() != null) { audioSource = top; break; }
            }
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            if (audioSource != null)
            {
                var audio = Object.Instantiate(audioSource);
                audio.name = audioSource.name;
                SceneManager.MoveGameObjectToScene(audio, scene);
            }
            else Debug.LogError("[MenuBuilder] No AudioManager found in Level_01; the menu will be silent.");
            SceneManager.SetActiveScene(scene);
            if (level1.IsValid()) EditorSceneManager.CloseScene(level1, true);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            camGo.AddComponent<AudioListener>(); // the menu music needs a listener

            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();

            catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(string.IsNullOrEmpty(catalogPath) ? CatalogPath : catalogPath);
            var root = CanvasRoot("MainMenuCanvas", 0);
            // The painting: full screen height, centred; wider phones see more of its (darkened) sides.
            var bg = Img(root, "Background", AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDir + "Menu_BG.png"), Color.white, Vector2.zero,
                new Vector2(1080f * MenuArt.BgW / MenuArt.BgH, 1080f));
            bg.raycastTarget = false;

            // Ambience (own canvas: moving bits don't rebuild the buttons).
            var amb = Rect(bg.rectTransform, "Ambience", Vector2.zero, Vector2.zero);
            Stretch(amb);
            amb.gameObject.AddComponent<Canvas>();
            var flames = new Graphic[MenuArt.Flames.Length];
            for (int i = 0; i < flames.Length; i++)
            {
                float fs = MenuArt.FlameSizes[i];
                flames[i] = Img(amb, "Flame_" + i, Load("Menu_GlowRound"), new Color(1f, 0.7f, 0.3f, 0.55f), Paint(MenuArt.Flames[i]), new Vector2(fs, fs));
            }
            var titleGlow = Img(amb, "TitleGlow", Load("Menu_GlowRound"), new Color(1f, 0.78f, 0.38f, 0.32f), Paint(MenuArt.TitleSun), new Vector2(260f, 220f));
            var embers = new Graphic[18];
            for (int i = 0; i < embers.Length; i++)
            {
                float s = 8f + (i % 4) * 3f;
                embers[i] = Img(amb, "Ember_" + i, Load("Menu_Ember"), new Color(1f, 0.7f, 0.32f, 1f), Vector2.zero, new Vector2(s, s));
            }
            foreach (var g in flames) g.raycastTarget = false;
            titleGlow.raycastTarget = false;
            foreach (var g in embers) g.raycastTarget = false;

            // Buttons on top of their painted selves (they lift a little when pressed).
            var buttonsRoot = Rect(bg.rectTransform, "Buttons", Vector2.zero, Vector2.zero);
            Stretch(buttonsRoot);
            var p = MenuArt.Buttons[0];
            var playGlow = Img(buttonsRoot, "PlayGlow", Load("Menu_GlowWide"), new Color(1f, 0.7f, 0.3f, 0.4f),
                PaintRectCentre(p.x0, p.y0, p.x1, p.y1), new Vector2((p.x1 - p.x0) * K * 1.12f, (p.y1 - p.y0) * K * 1.55f));
            playGlow.raycastTarget = false;
            var menuButtons = new Button[MenuArt.Buttons.Length];
            Image continueArt = null;
            for (int i = 0; i < MenuArt.Buttons.Length; i++)
            {
                var b = MenuArt.Buttons[i];
                var img = Img(buttonsRoot, b.name.Replace("MenuBtn_", ""), Load(b.name), Color.white, PaintRectCentre(b.x0, b.y0, b.x1, b.y1),
                    new Vector2((b.x1 - b.x0) * K, (b.y1 - b.y0) * K));
                menuButtons[i] = MakeButton(img, 1.06f, i == MenuArt.Buttons.Length - 1 ? GameSound.UiBack : GameSound.UiClick);
                if (b.name == "MenuBtn_Continue") continueArt = img;
            }

            var amb2 = root.gameObject.AddComponent<MenuAmbience>();
            OjasPrefabFactory.SetArr(amb2, "flames", flames);
            OjasPrefabFactory.Set(amb2, "titleGlow", titleGlow);
            OjasPrefabFactory.Set(amb2, "playGlow", playGlow);
            OjasPrefabFactory.SetArr(amb2, "embers", embers);
            OjasPrefabFactory.Set(amb2, "emberArea", bg.rectTransform);

            // Screens.
            var fader = Fader(root, true);
            var levels = LevelsScreen(root, catalog, fader);
            var settings = SettingsScreen(root, "SettingsScreen");
            var credits = CreditsScreen(root, out Button creditsBack);
            fader.transform.SetAsLastSibling();

            var ui = root.gameObject.AddComponent<MainMenuUI>();
            OjasPrefabFactory.Set(ui, "catalog", catalog);
            OjasPrefabFactory.Set(ui, "fader", fader);
            OjasPrefabFactory.Set(ui, "play", menuButtons[0]);
            OjasPrefabFactory.Set(ui, "continueButton", menuButtons[1]);
            OjasPrefabFactory.Set(ui, "continueArt", continueArt);
            OjasPrefabFactory.Set(ui, "levels", menuButtons[2]);
            OjasPrefabFactory.Set(ui, "settings", menuButtons[3]);
            OjasPrefabFactory.Set(ui, "credits", menuButtons[4]);
            OjasPrefabFactory.Set(ui, "exit", menuButtons[5]);
            OjasPrefabFactory.Set(ui, "levelSelect", levels);
            OjasPrefabFactory.Set(ui, "settingsScreen", settings);
            OjasPrefabFactory.Set(ui, "creditsPanel", credits);
            OjasPrefabFactory.Set(ui, "creditsBack", creditsBack);

            EditorSceneManager.SaveScene(scene, MenuScenePath);
        }

        // Painting pixel (top-left origin) -> canvas position relative to the painting's centre.
        static Vector2 Paint(Vector2 src) => new Vector2((src.x - MenuArt.CentreX) * K, (MenuArt.SrcH * 0.5f - src.y) * K);
        static Vector2 PaintRectCentre(int x0, int y0, int x1, int y1) => Paint(new Vector2((x0 + x1) * 0.5f, (y0 + y1) * 0.5f));

        static LevelSelectUI LevelsScreen(RectTransform root, LevelCatalog catalog, ScreenFader fader)
        {
            var panel = MakeScreen(root, "LevelsScreen", "Levels", new Vector2(860f, 640f), out RectTransform box);
            int n = catalog.levels.Length;
            var buttons = new Button[n];
            var labels = new Text[n];
            var marks = new Graphic[n];
            for (int i = 0; i < n; i++)
            {
                buttons[i] = Plate(box, "Level_" + catalog.levels[i].number, catalog.levels[i].number + "   " + catalog.levels[i].title, true,
                    new Vector2(0f, 150f - i * 104f), new Vector2(640f, 88f), out labels[i]);
                labels[i].alignment = TextAnchor.MiddleLeft;
                labels[i].rectTransform.offsetMin = new Vector2(70f, 0f);
                var mark = Img(buttons[i].transform, "Done", Load("Menu_Sun"), Color.white, new Vector2(255f, 0f), new Vector2(46f, 46f));
                mark.raycastTarget = false;
                marks[i] = mark;
            }
            var back = Plate(box, "Back", "Back", false, new Vector2(0f, -240f), new Vector2(330f, 80f), out _);
            SetBackSound(back);
            var ui = panel.gameObject.AddComponent<LevelSelectUI>();
            OjasPrefabFactory.Set(ui, "panel", panel);
            OjasPrefabFactory.Set(ui, "catalog", catalog);
            OjasPrefabFactory.Set(ui, "fader", fader);
            OjasPrefabFactory.SetArr(ui, "buttons", buttons);
            OjasPrefabFactory.SetArr(ui, "labels", labels);
            OjasPrefabFactory.SetArr(ui, "doneMarks", marks);
            OjasPrefabFactory.Set(ui, "back", back);
            Select(panel, n > 0 ? (Selectable)buttons[0] : back);
            return ui;
        }

        static SettingsUI SettingsScreen(RectTransform root, string name)
        {
            var panel = MakeScreen(root, name, "Settings", new Vector2(900f, 700f), out RectTransform box);
            float y = 175f;
            Slider music = SliderRow(box, "Music", y); y -= 88f;
            Slider sound = SliderRow(box, "Sound", y); y -= 88f;
            Button vib = ToggleRow(box, "Vibration", y, out Text vibValue); y -= 88f;
            Button shake = ToggleRow(box, "Screen shake", y, out Text shakeValue); y -= 88f;
            Button quality = ToggleRow(box, "Graphics", y, out Text qualityValue);
            var back = Plate(box, "Back", "Back", false, new Vector2(0f, -272f), new Vector2(330f, 80f), out _);
            SetBackSound(back);
            var ui = panel.gameObject.AddComponent<SettingsUI>();
            OjasPrefabFactory.Set(ui, "panel", panel);
            OjasPrefabFactory.Set(ui, "music", music);
            OjasPrefabFactory.Set(ui, "sound", sound);
            OjasPrefabFactory.Set(ui, "vibration", vib);
            OjasPrefabFactory.Set(ui, "vibrationValue", vibValue);
            OjasPrefabFactory.Set(ui, "shake", shake);
            OjasPrefabFactory.Set(ui, "shakeValue", shakeValue);
            OjasPrefabFactory.Set(ui, "quality", quality);
            OjasPrefabFactory.Set(ui, "qualityValue", qualityValue);
            OjasPrefabFactory.Set(ui, "back", back);
            Select(panel, music);
            return ui;
        }

        static MenuPanel CreditsScreen(RectTransform root, out Button back)
        {
            var panel = MakeScreen(root, "CreditsScreen", "Credits", new Vector2(860f, 640f), out RectTransform box);
            var body = Label(box, "Body",
                "Game design, art direction and development\nYour Name\n\nMusic and sound\nYour Name\n\nMade with Unity\n\nThank you for playing!",
                32, Cream, new Vector2(0f, 0f), new Vector2(760f, 380f), TextAnchor.MiddleCenter, FontStyle.Normal);
            body.lineSpacing = 1f;
            back = Plate(box, "Back", "Back", false, new Vector2(0f, -240f), new Vector2(330f, 80f), out _);
            SetBackSound(back);
            Select(panel, back);
            return panel;
        }

        // ------------------------------------------------------------------ pause prefab
        static void BuildPausePrefab()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(PausePath));
            var root = CanvasRoot(PauseName, 45); // above the touch controls (40), below the Results screen (50)
            try
            {
                var safe = Rect(root, "SafeArea", Vector2.zero, Vector2.zero);
                Stretch(safe);
                safe.gameObject.AddComponent<SafeAreaFitter>();
                var pauseImg = Img(safe, "PauseButton", AssetDatabase.LoadAssetAtPath<Sprite>(TouchDir + "Btn_Pause.png"), new Color(0.95f, 0.95f, 0.95f, 0.95f),
                    new Vector2(-92f, -88f), new Vector2(124f, 124f));
                pauseImg.rectTransform.anchorMin = pauseImg.rectTransform.anchorMax = new Vector2(1f, 1f);
                pauseImg.preserveAspect = true;
                var pauseButton = MakeButton(pauseImg, 0.9f, GameSound.UiClick);

                var panel = MakeScreen(root, "PauseScreen", "Paused", new Vector2(700f, 660f), out RectTransform box, 0f);
                var resume = Plate(box, "Resume", "Resume", true, new Vector2(0f, 130f), new Vector2(470f, 88f), out _);
                var restart = Plate(box, "Restart", "Restart", false, new Vector2(0f, 30f), new Vector2(470f, 84f), out _);
                var settingsButton = Plate(box, "Settings", "Settings", false, new Vector2(0f, -66f), new Vector2(470f, 84f), out _);
                var menu = Plate(box, "MainMenu", "Main Menu", false, new Vector2(0f, -162f), new Vector2(470f, 84f), out _);
                SetBackSound(menu);
                Select(panel, resume);

                var settings = SettingsScreen(root, "SettingsScreen");
                var fader = Fader(root, false);

                var ui = root.gameObject.AddComponent<PauseMenuUI>();
                OjasPrefabFactory.Set(ui, "pauseButton", pauseButton);
                OjasPrefabFactory.Set(ui, "pausePanel", panel);
                OjasPrefabFactory.Set(ui, "resume", resume);
                OjasPrefabFactory.Set(ui, "restart", restart);
                OjasPrefabFactory.Set(ui, "settings", settingsButton);
                OjasPrefabFactory.Set(ui, "mainMenu", menu);
                OjasPrefabFactory.Set(ui, "settingsScreen", settings);
                OjasPrefabFactory.Set(ui, "fader", fader);
                PrefabUtility.SaveAsPrefabAsset(root.gameObject, PausePath);
            }
            finally { Object.DestroyImmediate(root.gameObject); }
        }

        // ------------------------------------------------------------------ pieces
        static RectTransform CanvasRoot(string name, int order)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f;
            go.AddComponent<GraphicRaycaster>();
            return (RectTransform)go.transform;
        }

        // A full-screen screen: dim + a gold-framed box with a title. Starts hidden (MenuPanel).
        static MenuPanel MakeScreen(RectTransform root, string name, string title, Vector2 size, out RectTransform box, float boxY = -95f)
        {
            var rt = Rect(root, name, Vector2.zero, Vector2.zero);
            Stretch(rt);
            var screenCanvas = rt.gameObject.AddComponent<Canvas>(); // own canvas: switched off while hidden (no draw cost)
            rt.gameObject.AddComponent<GraphicRaycaster>();
            var group = rt.gameObject.AddComponent<CanvasGroup>();
            var dim = Img(rt, "Dim", null, new Color(0f, 0f, 0f, 0.72f), Vector2.zero, Vector2.zero);
            Stretch(dim.rectTransform);
            dim.raycastTarget = true; // blocks touches to what is behind
            var frame = Img(rt, "Box", Load("Menu_Panel"), Color.white, new Vector2(0f, boxY), size);
            frame.type = Image.Type.Sliced;
            box = frame.rectTransform;
            // The warm glow sits behind the box (a child would draw over the panel and wash it out).
            var glow = Img(rt, "Glow", Load("Menu_GlowRound"), new Color(1f, 0.7f, 0.3f, 0.12f), new Vector2(0f, boxY), size * 1.5f);
            glow.raycastTarget = false;
            glow.transform.SetSiblingIndex(frame.transform.GetSiblingIndex());
            Label(box, "Title", title, 60, Gold, new Vector2(0f, size.y * 0.5f - 72f), new Vector2(size.x - 80f, 80f), TextAnchor.MiddleCenter, FontStyle.Bold);
            var panel = rt.gameObject.AddComponent<MenuPanel>();
            OjasPrefabFactory.Set(panel, "group", group);
            OjasPrefabFactory.Set(panel, "box", box);
            OjasPrefabFactory.Set(panel, "canvas", screenCanvas);
            return panel;
        }

        static void Select(MenuPanel panel, Selectable first) => OjasPrefabFactory.Set(panel, "firstSelected", first);

        static ScreenFader Fader(RectTransform root, bool fadeIn)
        {
            var img = Img(root, "Fader", null, Color.black, Vector2.zero, Vector2.zero);
            Stretch(img.rectTransform);
            var fadeCanvas = img.gameObject.AddComponent<Canvas>();
            var group = img.gameObject.AddComponent<CanvasGroup>();
            group.alpha = fadeIn ? 1f : 0f;
            group.blocksRaycasts = false;
            var f = img.gameObject.AddComponent<ScreenFader>();
            OjasPrefabFactory.Set(f, "group", group);
            OjasPrefabFactory.Set(f, "canvas", fadeCanvas);
            var so = new SerializedObject(f);
            so.FindProperty("fadeInOnStart").boolValue = fadeIn;
            so.ApplyModifiedPropertiesWithoutUndo();
            return f;
        }

        static Button Plate(RectTransform parent, string name, string text, bool primary, Vector2 pos, Vector2 size, out Text label)
        {
            var img = Img(parent, name, Load(primary ? "Plate_Primary" : "Plate_Secondary"), Color.white, pos, size);
            img.type = Image.Type.Sliced;
            var b = MakeButton(img, 0.94f, GameSound.UiClick);
            label = Label(img.rectTransform, "Label", text, 40, Cream, Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch(label.rectTransform);
            label.rectTransform.offsetMin = new Vector2(50f, 0f);
            label.rectTransform.offsetMax = new Vector2(-50f, 0f);
            return b;
        }

        static Button MakeButton(Image img, float pressedScale, GameSound sound)
        {
            img.raycastTarget = true;
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            b.transition = Selectable.Transition.ColorTint;
            ColorBlock c = b.colors;
            c.normalColor = Color.white;
            c.highlightedColor = Color.white;
            c.selectedColor = Color.white;
            c.pressedColor = new Color(0.88f, 0.84f, 0.78f, 1f);
            c.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.85f);
            c.colorMultiplier = 1f;
            c.fadeDuration = 0.08f;
            b.colors = c;
            var press = img.gameObject.AddComponent<UIButtonPress>();
            var so = new SerializedObject(press);
            so.FindProperty("pressedScale").floatValue = pressedScale;
            so.ApplyModifiedPropertiesWithoutUndo();
            var click = img.gameObject.AddComponent<ButtonClickSound>();
            var cs = new SerializedObject(click);
            cs.FindProperty("sound").enumValueIndex = System.Array.IndexOf(System.Enum.GetValues(typeof(GameSound)), sound);
            cs.ApplyModifiedPropertiesWithoutUndo();
            return b;
        }

        static void SetBackSound(Button b)
        {
            var click = b.GetComponent<ButtonClickSound>();
            var cs = new SerializedObject(click);
            cs.FindProperty("sound").enumValueIndex = System.Array.IndexOf(System.Enum.GetValues(typeof(GameSound)), GameSound.UiBack);
            cs.ApplyModifiedPropertiesWithoutUndo();
        }

        static Slider SliderRow(RectTransform box, string label, float y)
        {
            Label(box, label + "Label", label, 40, Cream, new Vector2(-200f, y), new Vector2(340f, 70f), TextAnchor.MiddleLeft, FontStyle.Bold);
            var rt = Rect(box, label + "Slider", new Vector2(360f, 34f), new Vector2(170f, y));
            var track = Img(rt, "Track", Load("Slider_Track"), Color.white, Vector2.zero, Vector2.zero);
            track.type = Image.Type.Sliced;
            Stretch(track.rectTransform);
            var fillArea = Rect(rt, "Fill Area", Vector2.zero, Vector2.zero);
            Stretch(fillArea);
            fillArea.offsetMin = new Vector2(4f, 4f); fillArea.offsetMax = new Vector2(-4f, -4f);
            var fill = Img(fillArea, "Fill", Load("Slider_Fill"), Color.white, Vector2.zero, Vector2.zero);
            fill.type = Image.Type.Sliced;
            fill.raycastTarget = false;
            Stretch(fill.rectTransform);
            var handleArea = Rect(rt, "Handle Slide Area", Vector2.zero, Vector2.zero);
            Stretch(handleArea);
            handleArea.offsetMin = new Vector2(16f, 0f); handleArea.offsetMax = new Vector2(-16f, 0f);
            var handle = Img(handleArea, "Handle", Load("Slider_Knob"), Color.white, Vector2.zero, new Vector2(52f, 52f));
            handle.rectTransform.anchorMin = new Vector2(0f, 0.5f); handle.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            var s = rt.gameObject.AddComponent<Slider>();
            s.fillRect = fill.rectTransform;
            s.handleRect = handle.rectTransform;
            s.targetGraphic = handle;
            s.direction = Slider.Direction.LeftToRight;
            s.minValue = 0f; s.maxValue = 1f; s.value = 1f;
            return s;
        }

        static Button ToggleRow(RectTransform box, string label, float y, out Text value)
        {
            Label(box, label + "Label", label, 40, Cream, new Vector2(-200f, y), new Vector2(340f, 70f), TextAnchor.MiddleLeft, FontStyle.Bold);
            return Plate(box, label + "Button", "On", false, new Vector2(170f, y), new Vector2(300f, 74f), out value);
        }

        static RectTransform Rect(Transform parent, string name, Vector2 size, Vector2 pos)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
            return rt;
        }

        static Image Img(Transform parent, string name, Sprite sprite, Color color, Vector2 pos, Vector2 size)
        {
            var rt = Rect(parent, name, size, pos);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        static Text Label(Transform parent, string name, string text, int size, Color color, Vector2 pos, Vector2 box, TextAnchor anchor, FontStyle style)
        {
            var rt = Rect(parent, name, box, pos);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = font;
            t.text = text;
            t.fontSize = size;
            t.fontStyle = style;
            t.color = color;
            t.alignment = anchor;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            var o = rt.gameObject.AddComponent<UnityEngine.UI.Outline>();
            o.effectColor = OutlineColor;
            o.effectDistance = new Vector2(1.5f, -1.5f);
            return t;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }

        // ------------------------------------------------------------------ build settings
        static void UpdateBuildSettings()
        {
            var list = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(MenuScenePath, true) };
            foreach (var s in EditorBuildSettings.scenes)
                if (s.path != MenuScenePath) list.Add(s);
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
