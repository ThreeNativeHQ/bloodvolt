using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

[RequireComponent(typeof(UIDocument))]
public class GameOver : MonoBehaviour
{
    [SerializeField] string menuScene = "MainMenu";

    VisualElement root;

    void OnEnable()
    {
        root = GetComponent<UIDocument>().rootVisualElement;
        root.Q<Button>("retry").clicked += () => Load(SceneManager.GetActiveScene().name);
        root.Q<Button>("menu").clicked += () => Load(menuScene);
    }

    public void Show(int score, int kills, int shotsFired, int shotsHit, float secondsSurvived)
    {
        int best = PlayerPrefs.GetInt("BestScore", 0);
        bool isNewBest = score > best;
        if (isNewBest)
        {
            best = score;
            PlayerPrefs.SetInt("BestScore", best);
            PlayerPrefs.Save();
        }

        int seconds = Mathf.FloorToInt(secondsSurvived);
        float accuracy = shotsFired > 0 ? (float)shotsHit / shotsFired : 0f;

        root.Q<Label>("score").text = score.ToString("N0");
        root.Q<Label>("best").text = best.ToString("N0");
        root.Q<Label>("kills").text = kills.ToString();
        root.Q<Label>("accuracy").text = $"{Mathf.RoundToInt(accuracy * 100f)}%";
        root.Q<Label>("time").text = $"{seconds / 60:00}:{seconds % 60:00}";
        root.Q<Label>("new-best").EnableInClassList("hidden", !isNewBest);
        root.Q<VisualElement>("overlay").RemoveFromClassList("hidden");

        Time.timeScale = 0f;
        UnityEngine.Cursor.lockState = CursorLockMode.None;
        UnityEngine.Cursor.visible = true;
    }

    void Load(string scene)
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(scene);
    }
}
