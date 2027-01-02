using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

[RequireComponent(typeof(UIDocument))]
public class MainMenu : MonoBehaviour
{
    [SerializeField] string gameScene = "Game";

    void OnEnable()
    {
        var root = GetComponent<UIDocument>().rootVisualElement;
        var menu = root.Q<VisualElement>("menu");
        var options = root.Q<VisualElement>("options-panel");
        var play = root.Q<Button>("play");

        void ShowOptions(bool show)
        {
            menu.EnableInClassList("hidden", show);
            options.EnableInClassList("hidden", !show);
        }

        play.clicked += () => SceneManager.LoadScene(gameScene);
        root.Q<Button>("options").clicked += () => ShowOptions(true);
        root.Q<Button>("back").clicked += () => ShowOptions(false);
        root.Q<Button>("quit").clicked += Quit;

        var volume = root.Q<Slider>("volume");
        volume.value = AudioListener.volume;
        volume.RegisterValueChangedCallback(e => AudioListener.volume = e.newValue);

        var fullscreen = root.Q<Toggle>("fullscreen");
        fullscreen.value = Screen.fullScreen;
        fullscreen.RegisterValueChangedCallback(e => Screen.fullScreen = e.newValue);

        root.Q<Label>("version").text = $"v{Application.version}";
        play.Focus();
    }

    void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
