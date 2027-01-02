using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI.Screens
{
    /// <summary>Top ten table. The rows are built from the sample list at start.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class LeaderboardScreen : MonoBehaviour
    {
        public event Action BackPressed;

        private static readonly (string Player, int Score)[] Entries =
        {
            ("Ada", 98410),
            ("Nico", 91225),
            ("Sofia", 88760),
            ("Kenji", 80142),
            ("Lena", 77015),
            ("Omar", 70688),
            ("Ines", 65320),
            ("Theo", 61904),
            ("Mira", 58277),
            ("Bruno", 50913),
        };

        private static readonly string[] MedalColors = { "text-amber-400", "text-slate-300", "text-orange-400" };

        private void Start()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            var rows = root.Q("rows");

            for (int i = 0; i < Entries.Length; i++)
            {
                rows.Add(CreateRow(i + 1, Entries[i].Player, Entries[i].Score));
            }

            root.Q<Button>("back").clicked += () => BackPressed?.Invoke();
        }

        private static VisualElement CreateRow(int rank, string player, int score)
        {
            var row = new VisualElement();
            AddClasses(row, "flex flex-row items-center px-4 py-3 rounded-xl bg-slate-900 border border-slate-800");

            string rankColor = rank <= MedalColors.Length ? MedalColors[rank - 1] : "text-slate-400";
            var rankLabel = new Label(rank.ToString());
            AddClasses(rankLabel, "w-16 text-lg font-black " + rankColor);

            var playerLabel = new Label(player);
            AddClasses(playerLabel, "grow text-base font-semibold text-white");

            var scoreLabel = new Label(score.ToString("N0"));
            AddClasses(scoreLabel, "w-28 text-right font-mono text-base tabular-nums text-slate-200");

            row.Add(rankLabel);
            row.Add(playerLabel);
            row.Add(scoreLabel);
            return row;
        }

        private static void AddClasses(VisualElement element, string classes)
        {
            foreach (string name in classes.Split(' '))
            {
                element.AddToClassList(name);
            }
        }
    }
}
