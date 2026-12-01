using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class CraftingPanel : SidePanel
{
    private const float Width = 176;
    private const float RowHeight = 26;
    private const int ShiftAmount = 5;

    private class Row
    {
        public Recipe recipe;
        public RectTransform rect;
        public Image background;
        public Text name;
        public Text[] counts;
    }

    private readonly CraftingStation station;
    private readonly PlayerInteractor player;
    private readonly List<Row> rows = new List<Row>();
    private Row hoveredRow;

    public CraftingPanel(CraftingStation station, PlayerInteractor player)
    {
        this.station = station;
        this.player = player;
    }

    protected override void Build(RectTransform canvasRoot)
    {
        var recipes = new List<Recipe>();
        foreach (var r in station.Recipes)
            if (r != null && r.IsValid) recipes.Add(r);

        float listHeight = Mathf.Max(1, recipes.Count) * RowHeight;
        const float footer = 22;
        Root = UI.NewPanel("Crafting Panel", station.Title, Width, listHeight + footer, canvasRoot);
        int p = UI.Padding;

        for (int i = 0; i < recipes.Count; i++)
        {
            float y = p + footer + (recipes.Count - 1 - i) * RowHeight;
            rows.Add(BuildRow(recipes[i], new Vector2(p, y)));
        }
        if (recipes.Count == 0)
        {
            var empty = PixelUI.NewText("Empty", Root, 8, TextAnchor.MiddleCenter);
            PixelUI.SetBottomLeft(empty.rectTransform, new Vector2(p, p + footer), new Vector2(Width, RowHeight));
            empty.text = "No recipes";
            empty.color = InventoryUI.MutedTextColor;
        }

        var hint = PixelUI.NewText("Hint", Root, 7, TextAnchor.MiddleLeft);
        PixelUI.SetBottomLeft(hint.rectTransform, new Vector2(p, p + 11), new Vector2(Width, 10));
        hint.text = $"Click: craft 1   Shift+click: craft {ShiftAmount}";
        hint.color = InventoryUI.MutedTextColor;
        BuildStatus(Root, new Vector2(p, p), Width);
    }

    private Row BuildRow(Recipe recipe, Vector2 position)
    {
        var row = new Row { recipe = recipe };
        row.background = PixelUI.NewImage(recipe.name, Root, UI.SlotColor);
        row.rect = row.background.rectTransform;
        PixelUI.SetBottomLeft(row.rect, position, new Vector2(Width, RowHeight - 2));

        var result = recipe.Result;
        var icon = UI.CreateIcon(row.rect, new Vector2(3, 3), 18);
        icon.sprite = result.item.Icon;

        row.name = PixelUI.NewText("Name", row.rect, 8, TextAnchor.MiddleLeft);
        PixelUI.SetBottomLeft(row.name.rectTransform, new Vector2(25, 12), new Vector2(Width - 28, 11));
        row.name.text = result.count > 1 ? $"{result.item.DisplayName} x{result.count}" : result.item.DisplayName;

        row.counts = new Text[recipe.Ingredients.Count];
        float x = 25;
        for (int i = 0; i < recipe.Ingredients.Count; i++)
        {
            var ingredientIcon = UI.CreateIcon(row.rect, new Vector2(x, 1), 10);
            ingredientIcon.sprite = recipe.Ingredients[i].item.Icon;
            var count = PixelUI.NewText("Count", row.rect, 7, TextAnchor.MiddleLeft);
            PixelUI.SetBottomLeft(count.rectTransform, new Vector2(x + 11, 1), new Vector2(30, 10));
            row.counts[i] = count;
            x += 44;
        }
        return row;
    }

    public override void Refresh(Vector2 screenPointer)
    {
        base.Refresh(screenPointer);
        var sources = station.SourcesFor(player.Inventory);
        hoveredRow = null;

        foreach (var row in rows)
        {
            bool canCraft = sources.HasAll(row.recipe.Ingredients);
            bool over = InventoryUI.IsOver(row.rect, screenPointer);
            if (over) hoveredRow = row;

            row.background.color = over && !UI.IsHolding ? UI.SlotHoverColor : UI.SlotColor;
            row.name.color = canCraft ? Color.white : InventoryUI.MutedTextColor;

            for (int i = 0; i < row.counts.Length; i++)
            {
                var need = row.recipe.Ingredients[i];
                int have = sources.CountOf(need.item);
                row.counts[i].text = $"{have}/{need.count}";
                row.counts[i].color = have >= need.count ? Color.white : PixelUI.WarningColor;
            }
        }
    }

    public override void OnClick(Vector2 screenPointer, bool right, bool shift)
    {
        if (right || hoveredRow == null || UI.IsHolding) return;
        var recipe = hoveredRow.recipe;
        int made = station.Craft(recipe, player, shift ? ShiftAmount : 1, out string problem);

        if (made > 0)
        {
            string text = $"+{made} {recipe.Result.item.DisplayName}";
            if (problem != null) text += $" ({problem})";
            SetStatus(text, PixelUI.AccentColor);
        }
        else
        {
            SetStatus(problem ?? "Can't craft", PixelUI.WarningColor);
        }
    }

    public override string TooltipAt(Vector2 screenPointer)
    {
        if (hoveredRow == null) return null;
        string tip = InventoryUI.ItemTooltip(hoveredRow.recipe.Result.item);
        var sources = station.SourcesFor(player.Inventory);
        if (sources.HasChests) tip += "\n<size=7><color=#b8b0c8>Uses materials from your bag and the chest.</color></size>";
        return tip;
    }
}
