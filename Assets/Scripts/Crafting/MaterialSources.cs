using System.Collections.Generic;
using UnityEngine;

public class MaterialSources
{
    private readonly Inventory inventory;
    private readonly List<Chest> chests = new List<Chest>();

    public MaterialSources(Inventory inventory, Vector2 stationPosition, float chestRange)
    {
        this.inventory = inventory;
        foreach (var chest in Chest.All)
            if (chest != null && Vector2.Distance(chest.transform.position, stationPosition) <= chestRange)
                chests.Add(chest);
    }

    public bool HasChests => chests.Count > 0;

    public int CountOf(ItemData item)
    {
        int total = inventory != null ? inventory.CountOf(item) : 0;
        foreach (var chest in chests) total += chest.Container.CountOf(item);
        return total;
    }

    public bool Has(ItemData item, int count) => CountOf(item) >= count;

    public bool HasAll(IReadOnlyList<ItemStack> stacks, int times = 1)
    {
        var need = new Dictionary<ItemData, int>();
        foreach (var s in stacks)
        {
            if (s.IsEmpty) continue;
            need.TryGetValue(s.item, out int n);
            need[s.item] = n + s.count * times;
        }
        foreach (var pair in need)
            if (CountOf(pair.Key) < pair.Value) return false;
        return true;
    }

    public int TimesAvailable(IReadOnlyList<ItemStack> stacks)
    {
        int times = int.MaxValue;
        var need = new Dictionary<ItemData, int>();
        foreach (var s in stacks)
        {
            if (s.IsEmpty) continue;
            need.TryGetValue(s.item, out int n);
            need[s.item] = n + s.count;
        }
        foreach (var pair in need)
            times = Mathf.Min(times, CountOf(pair.Key) / pair.Value);
        return times == int.MaxValue ? 0 : times;
    }

    public bool Take(ItemData item, int count)
    {
        if (!Has(item, count)) return false;
        int left = count;
        if (inventory != null) left -= inventory.Container.RemoveUpTo(item, left);
        foreach (var chest in chests)
        {
            if (left <= 0) break;
            left -= chest.Container.RemoveUpTo(item, left);
        }
        return true;
    }

    public int SpaceFor(ItemData item)
    {
        int space = inventory != null ? inventory.SpaceFor(item) : 0;
        foreach (var chest in chests) space += chest.Container.SpaceFor(item);
        return space;
    }

    public int Give(ItemData item, int count)
    {
        int left = inventory != null ? inventory.Add(item, count) : count;
        foreach (var chest in chests)
        {
            if (left <= 0) break;
            left = chest.Container.Add(item, left);
        }
        return left;
    }
}
