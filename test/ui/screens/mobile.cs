using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI.Screens
{
    /// <summary>Phone HUD: score, a pause button and two hold-to-move buttons.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class MobileHud : MonoBehaviour
    {
        public event Action PausePressed;

        public bool LeftHeld { get; private set; }
        public bool RightHeld { get; private set; }

        private Label _score;
        private int _points;

        private void Start()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            _score = root.Q<Label>("score");

            root.Q<Button>("pause").clicked += () => PausePressed?.Invoke();
            Hold(root.Q<Button>("left"), held => LeftHeld = held);
            Hold(root.Q<Button>("right"), held => RightHeld = held);
        }

        public void AddScore(int points)
        {
            _points += points;
            _score.text = _points.ToString("N0");
        }

        private static void Hold(Button button, Action<bool> setHeld)
        {
            button.RegisterCallback<PointerDownEvent>(e =>
            {
                button.CapturePointer(e.pointerId);
                setHeld(true);
            });

            button.RegisterCallback<PointerUpEvent>(e =>
            {
                button.ReleasePointer(e.pointerId);
                setHeld(false);
            });

            button.RegisterCallback<PointerCancelEvent>(_ => setHeld(false));
        }
    }
}
