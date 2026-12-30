// Gem Run in Unity, the twin of ../main.blood. Attach nothing: the game builds itself.
using UnityEngine;

public static class Game {
    [RuntimeInitializeOnLoadMethod]
    static void RuntimeInitializeOnLoadMethod() {
        new GameObject("Game").AddComponent<GameManager>();
    }
}
