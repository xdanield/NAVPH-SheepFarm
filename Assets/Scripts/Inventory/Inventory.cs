using System;
using System.Collections.Generic;
using UnityEngine;

public class Inventory : MonoBehaviour
{
    [SerializeField, Range(1, 10)] private int hotbarSize = 6;
    [Tooltip("Kolko riadkov ma batoh nad hotbarom (kazdy riadok ma tolko slotov ako hotbar).")]
    [SerializeField, Range(0, 6)] private int bagRows = 1;
    [Tooltip("Co ma hrac v inventari na zaciatku hry.")]
    [SerializeField] private List<ItemStack> startingItems = new List<ItemStack>();

    private ItemContainer container;
    private int selectedIndex;

    public ItemContainer Container => container;
    public int HotbarSize => hotbarSize;
    public int Columns => hotbarSize;
    public int BagRows => bagRows;
    public int SlotCount => container.Count;
    public bool IsHotbar(int index) => index < hotbarSize;

    public int SelectedIndex => selectedIndex;
    public ItemStack SelectedStack => container.Get(selectedIndex);

    public event Action Changed;
    public event Action<int> SelectionChanged;

    void Awake()
    {
        container = new ItemContainer(hotbarSize * (1 + bagRows));
        container.Changed += () => Changed?.Invoke();
        foreach (var stack in startingItems)
        {
            if (stack.IsEmpty) continue;
            int left = Add(stack.item, stack.count);
            if (left > 0) Debug.LogWarning($"Inventar: {left}x {stack.item.DisplayName} sa nezmestilo.");
        }
    }

    public ItemStack Get(int index) => container.Get(index);
    public int CountOf(ItemData item) => container.CountOf(item);
    public bool Has(ItemData item, int count = 1) => container.Has(item, count);
    public int SpaceFor(ItemData item) => container.SpaceFor(item);

    public int Add(ItemData item, int count) => container.Add(item, count);

    public bool Remove(ItemData item, int count) => container.Remove(item, count);

    public void ConsumeSelected()
    {
        var stack = container.Get(selectedIndex);
        if (stack.IsEmpty) return;
        stack.count--;
        container.Set(selectedIndex, stack);
    }

    public void Select(int index)
    {
        index = Mathf.Clamp(index, 0, hotbarSize - 1);
        if (index == selectedIndex) return;
        selectedIndex = index;
        SelectionChanged?.Invoke(selectedIndex);
    }

    public void SelectNext(int direction)
    {
        Select((selectedIndex + direction + hotbarSize) % hotbarSize);
    }

    public ItemStack PrimaryClick(int index, ItemStack hand) => container.PrimaryClick(index, hand);
    public ItemStack SecondaryClick(int index, ItemStack hand) => container.SecondaryClick(index, hand);

    public void QuickMove(int index)
    {
        var stack = container.Get(index);
        if (stack.IsEmpty || bagRows == 0) return;

        bool fromHotbar = IsHotbar(index);
        int start = fromHotbar ? hotbarSize : 0;
        int end = fromHotbar ? container.Count : hotbarSize;

        container.Set(index, ItemStack.Empty);
        int left = container.AddToRange(stack.item, stack.count, start, end);
        if (left > 0) container.Set(index, new ItemStack(stack.item, left));
    }

    public void LoseHalf()
    {
        for (int i = 0; i < container.Count; i++)
        {
            var stack = container.Get(i);
            if (stack.IsEmpty) continue;
            int lost = stack.count / 2;
            if (lost > 0)
            {
                stack.count -= lost;
                container.Set(i, stack);
            }
        }
    }

    public int Return(ItemStack hand)
    {
        return hand.IsEmpty ? 0 : Add(hand.item, hand.count);
    }
}
