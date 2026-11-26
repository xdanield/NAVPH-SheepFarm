using System.Collections.Generic;
using UnityEngine;

public class Chest : Interactable
{
    private static readonly List<Chest> all = new List<Chest>();
    public static IReadOnlyList<Chest> All => all;

    [SerializeField] private string title = "Chest";
    [SerializeField, Range(1, 10)] private int columns = 6;
    [SerializeField, Range(1, 12)] private int rows = 6;
    [SerializeField] private List<ItemStack> startingItems = new List<ItemStack>();
    [SerializeField] private AudioClip openSound;

    private ItemContainer container;

    public string Title => title;
    public int Columns => columns;
    public int Rows => rows;
    public ItemContainer Container
    {
        get
        {
            if (container == null) CreateContainer();
            return container;
        }
    }

    public override string ActionName => "Open chest";

    protected override void Awake()
    {
        base.Awake();
        if (container == null) CreateContainer();
    }

    private void CreateContainer()
    {
        container = new ItemContainer(columns * rows);
        foreach (var stack in startingItems)
        {
            if (stack.IsEmpty) continue;
            int left = container.Add(stack.item, stack.count);
            if (left > 0) Debug.LogWarning($"{name}: {left}x {stack.item.DisplayName} did not fit into the chest.", this);
        }
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        all.Add(this);
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        all.Remove(this);
    }

    public override string BlockedReason(PlayerInteractor who) => who.InventoryUI == null ? "No inventory" : null;

    public override void Interact(PlayerInteractor who)
    {
        who.PlaySound(openSound);
        who.InventoryUI.Open(new ChestPanel(this));
    }

    public int StoreMaterials(Inventory inventory)
    {
        int moved = 0;
        var from = inventory.Container;
        for (int i = 0; i < from.Count; i++)
        {
            var stack = from.Get(i);
            if (stack.IsEmpty) continue;
            if (stack.item.Category != ItemCategory.Material && stack.item.Category != ItemCategory.Ingredient) continue;

            int left = Container.Add(stack.item, stack.count);
            moved += stack.count - left;
            from.Set(i, left > 0 ? new ItemStack(stack.item, left) : ItemStack.Empty);
        }
        return moved;
    }
}
