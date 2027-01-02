using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

[RequireComponent(typeof(UIDocument))]
public class Inventory : MonoBehaviour
{
    [Serializable]
    public class Item
    {
        public string name;
        public int count;

        public Item(string name, int count)
        {
            this.name = name;
            this.count = count;
        }
    }

    const int SlotCount = 12;

    [SerializeField] List<Item> items = new List<Item>
    {
        new Item("Iron Sword", 1),
        new Item("Oak Shield", 1),
        new Item("Health Potion", 5),
        new Item("Mana Potion", 3),
        new Item("Arrow", 48),
        new Item("Torch", 7),
        new Item("Bread", 4),
        new Item("Gold Coin", 230),
        new Item("Old Key", 1),
    };

    VisualElement grid, selected;
    Label capacity, details;

    void OnEnable()
    {
        var root = GetComponent<UIDocument>().rootVisualElement;
        grid = root.Q<VisualElement>("grid");
        capacity = root.Q<Label>("capacity");
        details = root.Q<Label>("details");
        Refresh();
    }

    public void Refresh()
    {
        grid.Clear();
        selected = null;
        details.text = "Select an item";
        capacity.text = $"{Mathf.Min(items.Count, SlotCount)} / {SlotCount}";

        for (int i = 0; i < SlotCount; i++)
            grid.Add(CreateSlot(i < items.Count ? items[i] : null));
    }

    VisualElement CreateSlot(Item item)
    {
        var slot = new Button();
        slot.AddToClassList("w-24 h-24 m-0 p-1 rounded-lg border-2 items-center justify-center");

        if (item == null)
        {
            AddClasses(slot, "bg-black/30 border-stone-800 border-dashed");
            slot.SetEnabled(false);
            return slot;
        }

        AddClasses(slot, "bg-stone-800 border-stone-600 transition hover:border-amber-400 hover:bg-stone-700");

        var label = new Label(item.name);
        AddClasses(label, "text-xs font-bold text-center text-stone-100 whitespace-normal");
        slot.Add(label);

        if (item.count > 1)
        {
            var count = new Label($"x{item.count}");
            AddClasses(count, "absolute bottom-1 right-2 text-xs font-bold text-amber-300");
            slot.Add(count);
        }

        slot.clicked += () =>
        {
            selected?.RemoveFromClassList("ring-2");
            selected = slot;
            slot.AddToClassList("ring-2");
            details.text = $"{item.name}  ×{item.count}";
        };

        return slot;
    }

    // AddToClassList takes one class at a time.
    static void AddClasses(VisualElement element, string classes)
    {
        foreach (var c in classes.Split(' '))
            element.AddToClassList(c);
    }
}
