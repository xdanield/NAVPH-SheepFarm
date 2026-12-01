using System;
using UnityEngine;

public class ItemContainer
{
    private readonly ItemStack[] slots;

    public Func<ItemData, bool> Accepts;
    public bool TakeOnly;

    public event Action Changed;

    public ItemContainer(int size)
    {
        slots = new ItemStack[Mathf.Max(1, size)];
    }

    public int Count => slots.Length;
    public ItemStack Get(int index) => slots[index];

    public bool CanAccept(ItemData item) => item != null && !TakeOnly && (Accepts == null || Accepts(item));

    public void Set(int index, ItemStack stack)
    {
        slots[index] = stack.IsEmpty ? ItemStack.Empty : stack;
        Changed?.Invoke();
    }

    public bool IsEmpty
    {
        get
        {
            foreach (var s in slots) if (!s.IsEmpty) return false;
            return true;
        }
    }

    public int CountOf(ItemData item)
    {
        if (item == null) return 0;
        int total = 0;
        foreach (var s in slots)
            if (s.item == item) total += s.count;
        return total;
    }

    public bool Has(ItemData item, int count = 1) => CountOf(item) >= count;

    public int SpaceFor(ItemData item)
    {
        if (item == null) return 0;
        int space = 0;
        foreach (var s in slots)
        {
            if (s.IsEmpty) space += item.MaxStack;
            else if (s.item == item) space += s.SpaceLeft;
        }
        return space;
    }

    public int Add(ItemData item, int count) => AddToRange(item, count, 0, slots.Length);

    public int AddToRange(ItemData item, int count, int start, int end)
    {
        if (item == null || count <= 0) return Mathf.Max(0, count);
        start = Mathf.Clamp(start, 0, slots.Length);
        end = Mathf.Clamp(end, start, slots.Length);
        int before = count;

        for (int i = start; i < end && count > 0; i++)
        {
            if (slots[i].item != item || slots[i].count <= 0) continue;
            int move = Mathf.Min(count, slots[i].SpaceLeft);
            slots[i].count += move;
            count -= move;
        }
        for (int i = start; i < end && count > 0; i++)
        {
            if (!slots[i].IsEmpty) continue;
            int move = Mathf.Min(count, item.MaxStack);
            slots[i] = new ItemStack(item, move);
            count -= move;
        }

        if (count != before) Changed?.Invoke();
        return count;
    }

    public bool Remove(ItemData item, int count)
    {
        if (count <= 0) return true;
        if (!Has(item, count)) return false;
        RemoveUpTo(item, count);
        return true;
    }

    public int RemoveUpTo(ItemData item, int count)
    {
        if (item == null || count <= 0) return 0;
        int removed = 0;
        for (int i = slots.Length - 1; i >= 0 && removed < count; i--)
        {
            if (slots[i].item != item) continue;
            int take = Mathf.Min(count - removed, slots[i].count);
            slots[i].count -= take;
            removed += take;
            if (slots[i].count <= 0) slots[i] = ItemStack.Empty;
        }
        if (removed > 0) Changed?.Invoke();
        return removed;
    }

    public ItemStack TakeAll(int index)
    {
        var stack = slots[index];
        if (stack.IsEmpty) return ItemStack.Empty;
        slots[index] = ItemStack.Empty;
        Changed?.Invoke();
        return stack;
    }

    public ItemStack PrimaryClick(int index, ItemStack hand)
    {
        var slot = slots[index];

        if (hand.IsEmpty)
        {
            if (slot.IsEmpty) return ItemStack.Empty;
            slots[index] = ItemStack.Empty;
            hand = slot;
        }
        else if (slot.IsEmpty)
        {
            if (!CanAccept(hand.item)) return hand;
            int move = Mathf.Min(hand.count, hand.item.MaxStack);
            slots[index] = new ItemStack(hand.item, move);
            hand.count -= move;
        }
        else if (slot.item == hand.item)
        {
            if (TakeOnly)
            {
                int take = Mathf.Min(slot.count, hand.SpaceLeft);
                hand.count += take;
                slots[index].count -= take;
                if (slots[index].count <= 0) slots[index] = ItemStack.Empty;
            }
            else
            {
                int move = Mathf.Min(hand.count, slot.SpaceLeft);
                slots[index].count += move;
                hand.count -= move;
            }
        }
        else
        {
            if (!CanAccept(hand.item) || hand.count > hand.item.MaxStack) return hand;
            slots[index] = hand;
            hand = slot;
        }

        Changed?.Invoke();
        return hand.count > 0 ? hand : ItemStack.Empty;
    }

    public ItemStack SecondaryClick(int index, ItemStack hand)
    {
        var slot = slots[index];

        if (hand.IsEmpty)
        {
            if (slot.IsEmpty) return ItemStack.Empty;
            int take = (slot.count + 1) / 2;
            hand = new ItemStack(slot.item, take);
            slots[index].count -= take;
            if (slots[index].count <= 0) slots[index] = ItemStack.Empty;
        }
        else if (slot.IsEmpty)
        {
            if (!CanAccept(hand.item)) return hand;
            slots[index] = new ItemStack(hand.item, 1);
            hand.count--;
        }
        else if (slot.item == hand.item && slot.SpaceLeft > 0 && CanAccept(hand.item))
        {
            slots[index].count++;
            hand.count--;
        }
        else
        {
            return hand;
        }

        Changed?.Invoke();
        return hand.count > 0 ? hand : ItemStack.Empty;
    }
}
