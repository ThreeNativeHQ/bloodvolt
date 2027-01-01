using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI.Screens
{
    /// <summary>Audio and display options. Raises BackPressed when the player leaves.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class SettingsScreen : MonoBehaviour
    {
        public event Action BackPressed;

        private void Start()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;

            BindVolume(root, "music-volume", "music-value", "volume.music");
            BindVolume(root, "effects-volume", "effects-value", "volume.effects");
            BindVolume(root, "voice-volume", "voice-value", "volume.voice");

            var fullScreen = root.Q<Toggle>("fullscreen");
            fullScreen.SetValueWithoutNotify(Screen.fullScreen);
            fullScreen.RegisterValueChangedCallback(e => Screen.fullScreen = e.newValue);

            root.Q<Button>("back").clicked += () => BackPressed?.Invoke();
        }

        private static void BindVolume(VisualElement root, string sliderName, string labelName, string prefKey)
        {
            var slider = root.Q<Slider>(sliderName);
            var label = root.Q<Label>(labelName);

            slider.SetValueWithoutNotify(PlayerPrefs.GetFloat(prefKey, 0.8f));
            label.text = Percent(slider.value);

            slider.RegisterValueChangedCallback(e =>
            {
                PlayerPrefs.SetFloat(prefKey, e.newValue);
                label.text = Percent(e.newValue);
            });
        }

        private static string Percent(float value) => Mathf.RoundToInt(value * 100f) + "%";
    }
}
