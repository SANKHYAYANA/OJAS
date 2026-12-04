using Ojas.Systems;
using Ojas.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Ojas.EditorTools.Build
{
    /// <summary>
    /// Builds the Results screen canvas (GDD 9.1) and an EventSystem into the open level scene.
    /// Gold on black, uGUI with the built-in font; the canvas stays disabled until the level is complete.
    /// </summary>
    public static class ResultsScreenBuilder
    {
        static readonly Color Gold = new Color(1f, 0.78f, 0.36f), GoldDim = new Color(0.86f, 0.66f, 0.32f), WarmWhite = new Color(1f, 0.95f, 0.85f);
        static readonly Color PanelBlack = new Color(0.03f, 0.03f, 0.04f, 0.94f), ButtonBlack = new Color(0.09f, 0.08f, 0.07f, 1f);
        static Font font;

        public static LevelResultsUI Build(LevelManager levelManager, string nextScene)
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var old = GameObject.Find("ResultsCanvas");
            if (old != null) Object.DestroyImmediate(old);
            if (Object.FindFirstObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<InputSystemUIInputModule>();
            }

            var root = new GameObject("ResultsCanvas", typeof(RectTransform));
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50; // above the respawn fade
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;
            root.AddComponent<GraphicRaycaster>();
            var rootGroup = root.AddComponent<CanvasGroup>();

            var dim = Img(root.transform, "Dim", null, new Color(0f, 0f, 0f, 0f));
            Stretch(dim.rectTransform);

            // Panel.
            var panel = Rect(root.transform, "Panel", new Vector2(860f, 760f), Vector2.zero);
            var panelGroup = panel.gameObject.AddComponent<CanvasGroup>();
            var glow = Img(panel, "Glow", OjasPrefabFactory.LoadSprite("Features/Glow_Soft"), new Color(1f, 0.7f, 0.3f, 0.35f));
            glow.rectTransform.sizeDelta = new Vector2(1500f, 1300f);
            glow.raycastTarget = false;
            var frame = Img(panel, "Frame", null, GoldDim);
            frame.rectTransform.sizeDelta = new Vector2(860f, 760f);
            var body = Img(panel, "Body", null, PanelBlack);
            body.rectTransform.sizeDelta = new Vector2(848f, 748f);

            var title = Label(panel, "Title", "First Light", 84, Gold, new Vector2(0f, 290f), new Vector2(800f, 110f), TextAnchor.MiddleCenter, FontStyle.Bold);
            var subtitle = Label(panel, "Subtitle", "Level 1 complete", 40, WarmWhite, new Vector2(0f, 212f), new Vector2(800f, 60f), TextAnchor.MiddleCenter, FontStyle.Normal);
            var rule = Img(panel, "Rule", null, new Color(GoldDim.r, GoldDim.g, GoldDim.b, 0.6f));
            rule.rectTransform.sizeDelta = new Vector2(620f, 3f);
            rule.rectTransform.anchoredPosition = new Vector2(0f, 170f);

            string[] names = { "Time", "Deaths", "Light orbs", "Spirits freed" };
            var rows = new RectTransform[4];
            var groups = new CanvasGroup[4];
            var values = new Text[4];
            for (int i = 0; i < 4; i++)
            {
                var row = Rect(panel, "Row_" + names[i], new Vector2(640f, 74f), new Vector2(0f, 110f - i * 84f));
                groups[i] = row.gameObject.AddComponent<CanvasGroup>();
                Label(row, "Label", names[i], 44, WarmWhite, new Vector2(-150f, 0f), new Vector2(380f, 74f), TextAnchor.MiddleLeft, FontStyle.Normal);
                values[i] = Label(row, "Value", "-", 50, Gold, new Vector2(190f, 0f), new Vector2(300f, 74f), TextAnchor.MiddleRight, FontStyle.Bold);
                rows[i] = row;
            }

            var buttons = Rect(panel, "Buttons", new Vector2(700f, 120f), new Vector2(0f, -275f));
            var buttonsGroup = buttons.gameObject.AddComponent<CanvasGroup>();
            Button replay = MakeButton(buttons, "Replay", "Replay", new Vector2(-170f, 0f), out _);
            Button next = MakeButton(buttons, "Next", "Next", new Vector2(170f, 0f), out Text nextLabel);
            var nav = new Navigation { mode = Navigation.Mode.Explicit, selectOnRight = next, selectOnLeft = next };
            replay.navigation = nav;
            next.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = replay, selectOnRight = replay };

            var ui = root.AddComponent<LevelResultsUI>();
            OjasPrefabFactory.Set(ui, "levelManager", levelManager);
            OjasPrefabFactory.Set(ui, "canvas", canvas);
            OjasPrefabFactory.Set(ui, "rootGroup", rootGroup);
            OjasPrefabFactory.Set(ui, "dim", dim);
            OjasPrefabFactory.Set(ui, "panel", panel);
            OjasPrefabFactory.Set(ui, "panelGroup", panelGroup);
            OjasPrefabFactory.Set(ui, "title", title);
            OjasPrefabFactory.Set(ui, "subtitle", subtitle);
            OjasPrefabFactory.Set(ui, "timeValue", values[0]);
            OjasPrefabFactory.Set(ui, "deathsValue", values[1]);
            OjasPrefabFactory.Set(ui, "orbsValue", values[2]);
            OjasPrefabFactory.Set(ui, "spiritsValue", values[3]);
            OjasPrefabFactory.SetArr(ui, "rows", rows);
            OjasPrefabFactory.SetArr(ui, "rowGroups", groups);
            OjasPrefabFactory.Set(ui, "buttonsRoot", buttons);
            OjasPrefabFactory.Set(ui, "buttonsGroup", buttonsGroup);
            OjasPrefabFactory.Set(ui, "replayButton", replay);
            OjasPrefabFactory.Set(ui, "nextButton", next);
            OjasPrefabFactory.Set(ui, "nextLabel", nextLabel);
            var so = new SerializedObject(ui);
            so.FindProperty("nextSceneName").stringValue = nextScene;
            so.ApplyModifiedPropertiesWithoutUndo();
            canvas.enabled = false;
            return ui;
        }

        static Button MakeButton(Transform parent, string name, string text, Vector2 pos, out Text label)
        {
            var img = Img(parent, name, null, ButtonBlack);
            img.rectTransform.sizeDelta = new Vector2(300f, 104f);
            img.rectTransform.anchoredPosition = pos;
            var outline = img.gameObject.AddComponent<Outline>();
            outline.effectColor = GoldDim;
            outline.effectDistance = new Vector2(3f, -3f);
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            ColorBlock c = b.colors;
            c.normalColor = Color.white;
            c.highlightedColor = new Color(1.9f, 1.6f, 1.1f);   // tints the dark fill warmer
            c.selectedColor = new Color(1.9f, 1.6f, 1.1f);
            c.pressedColor = new Color(2.6f, 2.1f, 1.3f);
            c.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.6f);
            c.colorMultiplier = 2f;
            c.fadeDuration = 0.08f;
            b.colors = c;
            img.gameObject.AddComponent<UIButtonPress>();
            img.gameObject.AddComponent<ButtonClickSound>();
            label = Label(img.rectTransform, "Label", text, 44, Gold, Vector2.zero, new Vector2(290f, 100f), TextAnchor.MiddleCenter, FontStyle.Bold);
            label.lineSpacing = 0.85f;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 28;
            label.resizeTextMaxSize = 44;
            return b;
        }

        static RectTransform Rect(Transform parent, string name, Vector2 size, Vector2 pos)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5; // UI
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
            return rt;
        }

        static Image Img(Transform parent, string name, Sprite sprite, Color color)
        {
            var rt = Rect(parent, name, new Vector2(100f, 100f), Vector2.zero);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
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
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
