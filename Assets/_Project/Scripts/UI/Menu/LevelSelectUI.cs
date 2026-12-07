using Ojas.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ojas.UI.Menu
{
    /// <summary>
    /// Levels screen: one button per catalog level. Unlocked levels start the level; locked ones are dimmed and say
    /// "Locked"; finished ones show a small gold sun. Refreshed each time the screen opens (labels built once).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LevelSelectUI : MonoBehaviour
    {
        [SerializeField] private MenuPanel panel;
        [SerializeField] private LevelCatalog catalog;
        [SerializeField] private ScreenFader fader;
        [Tooltip("One per catalog level, in order.")]
        [SerializeField] private Button[] buttons = new Button[0];
        [SerializeField] private Text[] labels = new Text[0];
        [SerializeField] private Graphic[] doneMarks = new Graphic[0];
        [SerializeField] private Button back;

        private string[] openLabels, lockedLabels;
        private UnityEngine.Events.UnityAction[] actions;
        private bool valid;

        private void Awake()
        {
            if (panel == null || catalog == null || fader == null || back == null || catalog.levels == null
                || buttons.Length != catalog.levels.Length || labels.Length != buttons.Length || doneMarks.Length != buttons.Length)
            {
                Debug.LogError($"[LevelSelectUI] '{name}': panel, catalog, fader, back or the level buttons are not set up (rebuild the menu). Disabling.", this);
                return;
            }
            valid = true;
            int n = buttons.Length;
            openLabels = new string[n];
            lockedLabels = new string[n];
            actions = new UnityEngine.Events.UnityAction[n];
            for (int i = 0; i < n; i++)
            {
                LevelCatalog.Entry e = catalog.levels[i];
                openLabels[i] = e.number + "   " + e.title;
                lockedLabels[i] = e.number + "   Locked";
                int index = i; // built once here, never during play
                actions[i] = () => OnPick(index);
                buttons[i].onClick.AddListener(actions[i]);
            }
            back.onClick.AddListener(OnBack);
            panel.Opened += Refresh;
        }

        private void OnDestroy()
        {
            if (!valid) return;
            for (int i = 0; i < buttons.Length; i++) if (buttons[i] != null) buttons[i].onClick.RemoveListener(actions[i]);
            back.onClick.RemoveListener(OnBack);
            panel.Opened -= Refresh;
        }

        public void Open() { if (valid) panel.Open(); }
        public bool IsOpen => valid && panel.IsOpen;
        public void Close() { if (valid) panel.Close(); }

        private void Refresh()
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                LevelCatalog.Entry e = catalog.levels[i];
                bool open = ProgressSave.IsUnlocked(e.number) && Application.CanStreamedLevelBeLoaded(e.scene);
                buttons[i].interactable = open;
                labels[i].text = open ? openLabels[i] : lockedLabels[i];
                doneMarks[i].enabled = ProgressSave.IsCompleted(e.number);
            }
        }

        private void OnPick(int index)
        {
            if (fader.Busy) return;
            fader.LoadScene(catalog.levels[index].scene);
        }

        private void OnBack() => panel.Close();
    }
}
