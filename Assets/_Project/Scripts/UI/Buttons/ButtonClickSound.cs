using Ojas.Systems;
using UnityEngine;
using UnityEngine.UI;

namespace Ojas.UI
{
    /// <summary>Plays the UI click (or back) sound when this Button is pressed (GDD 9.3).</summary>
    [RequireComponent(typeof(Button))]
    [DisallowMultipleComponent]
    public sealed class ButtonClickSound : MonoBehaviour
    {
        [SerializeField] private GameSound sound = GameSound.UiClick;

        private Button button;

        private void Awake() => button = GetComponent<Button>();

        private void OnEnable() => button.onClick.AddListener(OnClicked);

        private void OnDisable() => button.onClick.RemoveListener(OnClicked);

        private void OnClicked() => AudioManager.Play(sound);
    }
}
