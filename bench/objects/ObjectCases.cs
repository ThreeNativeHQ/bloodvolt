// PRD-018 player. Call Prepare before work.Restart() to exclude wipe setup.
using UnityEngine;

public static class ObjectCases {
    static GameObject[] objects;
    static bool wipe;
    static float sum;

    static void Fill() {
        for (int i = 0; i < objects.Length; i++) objects[i] = new GameObject("a");
    }

    public static void Prepare() { if (wipe) Fill(); }

    public static Case Build(string name) {
        objects = new GameObject[10000];
        wipe = name == "wipe";
        if (!wipe) Fill();
        var run = new Case { built = () => "{\"sum\":" + sum.ToString(System.Globalization.CultureInfo.InvariantCulture) + "}" };
        switch (name) {
            case "idle": run.step = frame => {}; break;
            case "rotate":
                run.step = frame => {
                    sum = 0;
                    float a = frame % 2 == 0 ? .6f : -.6f;
                    foreach (var g in objects) {
                        var t = g.transform;
                        t.localRotation = new Quaternion(0, a, 0, .8f);
                        sum += t.rotation.y;
                    }
                };
                break;
            case "getc":
                run.step = frame => {
                    sum = 0;
                    foreach (var g in objects) if (ReferenceEquals(g.transform.gameObject, g)) sum++;
                };
                break;
            case "wipe":
                run.step = frame => { foreach (var g in objects) Object.Destroy(g); };
                break;
            case "churn":
                run.step = frame => { for (int i = 0; i < 200; i++) Object.Destroy(new GameObject("b")); };
                break;
        }
        return run;
    }
}
