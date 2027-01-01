using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

[RequireComponent(typeof(UIDocument))]
public class Pause : MonoBehaviour
{
    [SerializeField] string menuScene = "MainMenu";

    VisualElement overlay;
    bool paused;

    void OnEnable()
    {
        var root = GetComponent<UIDocument>().rootVisualElement;
        overlay = root.Q<VisualElement>("overlay");

        root.Q<Button>("resume").clicked += () => SetPaused(false);
        root.Q<Button>("restart").clicked += () => Load(SceneManager.GetActiveScene().name);
        root.Q<Button>("menu").clicked += () => Load(menuScene);
    }

    void OnDisable() => Time.timeScale = 1f;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) SetPaused(!paused);
    }

    void SetPaused(bool value)
    {
        paused = value;
        Time.timeScale = paused ? 0f : 1f;
        AudioListener.pause = paused;
        overlay.EnableInClassList("hidden", !paused);
        UnityEngine.Cursor.lockState = paused ? CursorLockMode.None : CursorLockMode.Locked;
        UnityEngine.Cursor.visible = paused;
    }

    void Load(string scene)
    {
        SetPaused(false);
        SceneManager.LoadScene(scene);
    }
}
