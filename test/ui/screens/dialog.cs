using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI.Screens
{
    /// <summary>Bottom dialog box. It types the line, then shows up to three answers.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class DialogBox : MonoBehaviour
    {
        [SerializeField] private float charactersPerSecond = 40f;

        private VisualElement _box;
        private VisualElement _answers;
        private Label _speaker;
        private Label _text;
        private Button[] _buttons;
        private Action<int> _onChoose;
        private Coroutine _typing;

        private void Start()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            _box = root.Q("dialog");
            _answers = root.Q("answers");
            _speaker = root.Q<Label>("speaker");
            _text = root.Q<Label>("text");
            _buttons = new[]
            {
                root.Q<Button>("answer-0"),
                root.Q<Button>("answer-1"),
                root.Q<Button>("answer-2"),
            };

            for (int i = 0; i < _buttons.Length; i++)
            {
                int index = i;
                _buttons[i].clicked += () => Choose(index);
            }

            _box.style.display = DisplayStyle.None;
        }

        public void Show(string speaker, string line, string[] answers, Action<int> onChoose)
        {
            if (_typing != null)
            {
                StopCoroutine(_typing);
            }

            _onChoose = onChoose;
            _speaker.text = speaker;
            _box.style.display = DisplayStyle.Flex;
            _answers.style.display = DisplayStyle.None;

            for (int i = 0; i < _buttons.Length; i++)
            {
                bool used = i < answers.Length;
                _buttons[i].style.display = used ? DisplayStyle.Flex : DisplayStyle.None;
                _buttons[i].text = used ? answers[i] : string.Empty;
            }

            _typing = StartCoroutine(Type(line));
        }

        private IEnumerator Type(string line)
        {
            _text.text = string.Empty;
            var delay = new WaitForSeconds(1f / charactersPerSecond);

            for (int i = 1; i <= line.Length; i++)
            {
                _text.text = line.Substring(0, i);
                yield return delay;
            }

            _answers.style.display = DisplayStyle.Flex;
            _typing = null;
        }

        private void Choose(int index)
        {
            _box.style.display = DisplayStyle.None;
            _onChoose?.Invoke(index);
        }
    }
}
