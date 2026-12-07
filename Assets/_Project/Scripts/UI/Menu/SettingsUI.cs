using Ojas.Systems;
using UnityEngine;
using UnityEngine.UI;
using QualityLevel = Ojas.Systems.QualityLevel;

namespace Ojas.UI.Menu
{
    /// <summary>
    /// Settings screen (GDD 9.1), shared by the main menu and the pause menu: music and sound volume, vibration,
    /// screen shake and graphics quality (Auto / Low / Medium / High). Values apply at once; PlayerPrefs are written
    /// to disk when the screen closes (not on every slider step).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SettingsUI : MonoBehaviour
    {
        [SerializeField] private MenuPanel panel;
        [SerializeField] private Slider music;
        [SerializeField] private Slider sound;
        [SerializeField] private Button vibration;
        [SerializeField] private Text vibrationValue;
        [SerializeField] private Button shake;
        [SerializeField] private Text shakeValue;
        [SerializeField] private Button quality;
        [SerializeField] private Text qualityValue;
        [SerializeField] private Button back;

        private const string On = "On", Off = "Off";
        private static readonly string[] QualityNames = { "Auto", "Low", "Medium", "High" };
        private bool valid;
        private bool refreshing;

        private void Awake()
        {
            if (panel == null || music == null || sound == null || vibration == null || shake == null || quality == null || back == null
                || vibrationValue == null || shakeValue == null || qualityValue == null)
            {
                Debug.LogError($"[SettingsUI] '{name}': a control is not assigned. Disabling.", this);
                return;
            }
            valid = true;
            music.onValueChanged.AddListener(OnMusic);
            sound.onValueChanged.AddListener(OnSound);
            vibration.onClick.AddListener(OnVibration);
            shake.onClick.AddListener(OnShake);
            quality.onClick.AddListener(OnQuality);
            back.onClick.AddListener(OnBack);
            panel.Opened += Refresh;
            panel.Closed += OnClosed;
        }

        private void OnDestroy()
        {
            if (!valid) return;
            music.onValueChanged.RemoveListener(OnMusic);
            sound.onValueChanged.RemoveListener(OnSound);
            vibration.onClick.RemoveListener(OnVibration);
            shake.onClick.RemoveListener(OnShake);
            quality.onClick.RemoveListener(OnQuality);
            back.onClick.RemoveListener(OnBack);
            panel.Opened -= Refresh;
            panel.Closed -= OnClosed;
        }

        public void Open() { if (valid) panel.Open(); }
        public bool IsOpen => valid && panel.IsOpen;
        public void Close() { if (valid) panel.Close(); }

        private void Refresh()
        {
            refreshing = true;
            AudioManager audio = AudioManager.Instance;
            music.interactable = sound.interactable = audio != null;
            music.value = audio != null ? audio.MusicVolume : 1f;
            sound.value = audio != null ? audio.SfxVolume : 1f;
            vibrationValue.text = Haptics.Enabled ? On : Off;
            shakeValue.text = CameraShake.Enabled ? On : Off;
            QualityLevel? choice = QualityManager.SavedChoice;
            qualityValue.text = QualityNames[choice.HasValue ? (int)choice.Value + 1 : 0];
            refreshing = false;
        }

        private void OnMusic(float v) { if (!refreshing && AudioManager.Instance != null) AudioManager.Instance.MusicVolume = v; }

        private void OnSound(float v)
        {
            if (refreshing || AudioManager.Instance == null) return;
            AudioManager.Instance.SfxVolume = v;
        }

        private void OnVibration()
        {
            Haptics.Enabled = !Haptics.Enabled;
            vibrationValue.text = Haptics.Enabled ? On : Off;
            if (Haptics.Enabled) Haptics.Pulse(30, 180); // feel it switch on
        }

        private void OnShake()
        {
            CameraShake.Enabled = !CameraShake.Enabled;
            shakeValue.text = CameraShake.Enabled ? On : Off;
        }

        // Auto -> Low -> Medium -> High -> Auto
        private void OnQuality()
        {
            QualityLevel? choice = QualityManager.SavedChoice;
            int next = (choice.HasValue ? (int)choice.Value + 1 : 0) + 1;
            if (next > 3) next = 0;
            QualityManager.SetChoice(next == 0 ? (QualityLevel?)null : (QualityLevel)(next - 1));
            qualityValue.text = QualityNames[next];
        }

        private void OnBack() => panel.Close();

        private void OnClosed() => PlayerPrefs.Save();
    }
}
