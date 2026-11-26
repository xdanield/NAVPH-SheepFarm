using UnityEngine;

public class ChestPanel : SidePanel
{
    private const int ButtonHeight = 12;

    private readonly Chest chest;
    private InventoryUI.ButtonView storeButton;

    public ChestPanel(Chest chest)
    {
        this.chest = chest;
    }

    protected override void Build(RectTransform canvasRoot)
    {
        int cols = chest.Columns, rows = chest.Rows;
        int step = UI.SlotSize + UI.SlotGap;
        float gridWidth = UI.RowWidth(cols);
        float gridHeight = rows * UI.SlotSize + (rows - 1) * UI.SlotGap;
        float footer = ButtonHeight + 4;

        Root = UI.NewPanel("Chest Panel", chest.Title, gridWidth, gridHeight + footer, canvasRoot);
        int p = UI.Padding;

        for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++)
            {
                var pos = new Vector2(p + c * step, p + footer + (rows - 1 - r) * step);
                Slots.Add(UI.CreateSlot(Root, chest.Container, r * cols + c, pos));
            }

        storeButton = UI.CreateButton(Root, "Store materials", new Vector2(p, p), new Vector2(80, ButtonHeight));
        BuildStatus(Root, new Vector2(p + 84, p + 1), gridWidth - 84);
    }

    public override void Refresh(Vector2 screenPointer)
    {
        base.Refresh(screenPointer);
        UI.RefreshButton(storeButton, screenPointer, HasMaterials());
    }

    public override void OnClick(Vector2 screenPointer, bool right, bool shift)
    {
        if (right || !storeButton.interactable || !InventoryUI.IsOver(storeButton.rect, screenPointer)) return;
        int moved = chest.StoreMaterials(UI.Inventory);
        if (moved > 0) SetStatus($"Stored {moved}", PixelUI.AccentColor);
        else SetStatus("Chest is full", PixelUI.WarningColor);
    }

    public override string TooltipAt(Vector2 screenPointer)
    {
        if (!InventoryUI.IsOver(storeButton.rect, screenPointer)) return null;
        return "Store materials\n<size=7><color=#b8b0c8>Moves all materials and ingredients\nfrom your bag into the chest.</color></size>";
    }

    public override ItemContainer QuickMoveTarget(ItemData item) => chest.Container;

    private bool HasMaterials()
    {
        var c = UI.Inventory.Container;
        for (int i = 0; i < c.Count; i++)
        {
            var s = c.Get(i);
            if (!s.IsEmpty && (s.item.Category == ItemCategory.Material || s.item.Category == ItemCategory.Ingredient)) return true;
        }
        return false;
    }
}
