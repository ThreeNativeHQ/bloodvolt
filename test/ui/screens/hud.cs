using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

[RequireComponent(typeof(UIDocument))]
public class Hud : MonoBehaviour
{
    [SerializeField] int maxHealth = 100;
    [SerializeField] int magazineSize = 30;
    [SerializeField] float roundSeconds = 120f;
    [SerializeField] float reloadSeconds = 1.5f;

    Label scoreLabel, timerLabel, healthLabel, ammoLabel, reserveLabel, reloadingLabel;
    VisualElement healthFill;
    int health, ammo, reserve = 90, score;
    float timeLeft;
    bool reloading;

    void OnEnable()
    {
        var root = GetComponent<UIDocument>().rootVisualElement;
        scoreLabel = root.Q<Label>("score");
        timerLabel = root.Q<Label>("timer");
        healthLabel = root.Q<Label>("health");
        ammoLabel = root.Q<Label>("ammo");
        reserveLabel = root.Q<Label>("reserve");
        reloadingLabel = root.Q<Label>("reloading");
        healthFill = root.Q<VisualElement>("health-fill");

        health = maxHealth;
        ammo = magazineSize;
        timeLeft = roundSeconds;
        reloading = false;
        Refresh();
    }

    void Update()
    {
        timeLeft = Mathf.Max(0f, timeLeft - Time.deltaTime);
        int seconds = Mathf.CeilToInt(timeLeft);
        timerLabel.text = $"{seconds / 60:00}:{seconds % 60:00}";
        timerLabel.EnableInClassList("text-red-500", seconds <= 10);

        if (Input.GetMouseButtonDown(0)) Shoot();
        if (Input.GetKeyDown(KeyCode.R)) StartCoroutine(Reload());
    }

    public void Shoot()
    {
        if (reloading) return;
        if (ammo == 0) { StartCoroutine(Reload()); return; }
        ammo--;
        Refresh();
    }

    public void TakeDamage(int amount)
    {
        health = Mathf.Clamp(health - amount, 0, maxHealth);
        Refresh();
    }

    public void AddScore(int points)
    {
        score += points;
        Refresh();
    }

    IEnumerator Reload()
    {
        if (reloading || reserve == 0 || ammo == magazineSize) yield break;
        reloading = true;
        reloadingLabel.RemoveFromClassList("hidden");
        yield return new WaitForSeconds(reloadSeconds);
        int moved = Mathf.Min(magazineSize - ammo, reserve);
        ammo += moved;
        reserve -= moved;
        reloading = false;
        reloadingLabel.AddToClassList("hidden");
        Refresh();
    }

    void Refresh()
    {
        scoreLabel.text = score.ToString("000000");
        healthLabel.text = health.ToString();
        ammoLabel.text = ammo.ToString();
        reserveLabel.text = $"/ {reserve}";

        float fraction = (float)health / maxHealth;
        healthFill.style.width = Length.Percent(fraction * 100f);
        healthFill.EnableInClassList("bg-emerald-500", fraction > 0.3f);
        healthFill.EnableInClassList("bg-red-500", fraction <= 0.3f);
        ammoLabel.EnableInClassList("text-red-500", ammo <= 5);
    }
}
