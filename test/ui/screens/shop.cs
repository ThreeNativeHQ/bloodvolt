using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI.Screens
{
    [Serializable]
    public struct ShopItem
    {
        public string Name;
        public string Description;
        public int Price;
    }

    /// <summary>Scrollable shop. The item rows are built from the item list at start.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class ShopScreen : MonoBehaviour
    {
        [SerializeField] private int coins = 1250;

        [SerializeField] private ShopItem[] items =
        {
            new ShopItem { Name = "Health Potion", Description = "Restores 50 HP.", Price = 50 },
            new ShopItem { Name = "Mana Crystal", Description = "Restores 30 MP.", Price = 75 },
            new ShopItem { Name = "Leather Boots", Description = "Adds 2 speed.", Price = 120 },
            new ShopItem { Name = "Iron Sword", Description = "Adds 12 attack.", Price = 300 },
            new ShopItem { Name = "Shield of Dawn", Description = "Adds 20 defense and fire resistance.", Price = 900 },
            new ShopItem { Name = "Dragon Scale Cloak", Description = "Adds 35 defense and 10% gold.", Price = 1500 },
        };

        private Label _coins;
        private readonly List<(Button Button, int Price)> _buyButtons = new();

        private void Start()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            _coins = root.Q<Label>("coins");

            var list = root.Q<ScrollView>("items");
            AddClasses(list.contentContainer, "gap-3 pr-2");
            foreach (ShopItem item in items)
            {
                list.Add(CreateRow(item));
            }

            root.Q<Button>("close").clicked += () => root.Q("shop").style.display = DisplayStyle.None;
            Refresh();
        }

        private VisualElement CreateRow(ShopItem item)
        {
            var row = new VisualElement();
            AddClasses(row, "flex flex-row items-center gap-4 p-4 rounded-xl bg-slate-900 border border-slate-800");

            var info = new VisualElement();
            AddClasses(info, "flex flex-col grow gap-1");
            var name = new Label(item.Name);
            AddClasses(name, "text-lg font-semibold text-white");
            var description = new Label(item.Description);
            AddClasses(description, "text-sm text-slate-400");
            var price = new Label(item.Price.ToString("N0") + " coins");
            AddClasses(price, "text-sm font-bold text-amber-300");
            info.Add(name);
            info.Add(description);
            info.Add(price);

            var buy = new Button(() => Buy(item)) { text = "Buy" };
            AddClasses(buy, "px-5 py-2 rounded-lg bg-amber-500 hover:bg-amber-400 active:bg-amber-600 text-slate-900 font-bold");
            _buyButtons.Add((buy, item.Price));

            row.Add(info);
            row.Add(buy);
            return row;
        }

        private void Buy(ShopItem item)
        {
            if (coins < item.Price)
            {
                return;
            }

            coins -= item.Price;
            Refresh();
        }

        private void Refresh()
        {
            _coins.text = coins.ToString("N0");
            foreach (var (button, price) in _buyButtons)
            {
                button.SetEnabled(coins >= price);
            }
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
