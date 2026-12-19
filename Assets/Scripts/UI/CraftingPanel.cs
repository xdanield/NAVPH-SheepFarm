using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class CraftingPanel : SidePanel
{
    private const float Width = 204;
    private const float RowHeight = 34;
    private const int ShiftAmount = 5;
    private static readonly Color MissingColor = new Color32(0xa8, 0x1c, 0x1c, 0xff);

    private class Row
    {
        public Recipe recipe;
        public RectTransform rect;
        public Image background;
        public Image icon;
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
        const float footer = 12;
        Root = UI.NewPanel("Crafting Panel", station.Title, Width, listHeight + footer, canvasRoot, 0);
        int p = UI.Padding;

        for (int i = 0; i < recipes.Count; i++)
        {
            float y = p + footer + (recipes.Count - 1 - i) * RowHeight;
            rows.Add(BuildRow(recipes[i], new Vector2(p, y)));
        }
        if (recipes.Count == 0)
        {
            var empty = PixelUI.NewMenuText("Empty", Root, PixelUI.SmallText, TextAnchor.MiddleCenter, PixelUI.CreamColor);
            PixelUI.SetBottomLeft(empty.rectTransform, new Vector2(p, p + footer), new Vector2(Width, RowHeight));
            empty.text = "No recipes";
        }

        BuildStatus(Root, new Vector2(p, p - 2), Width);
    }

    private Row BuildRow(Recipe recipe, Vector2 position)
    {
        var row = new Row { recipe = recipe };
        row.background = PixelUI.NewSkin(recipe.name, Root, "slot");
        row.rect = row.background.rectTransform;
        PixelUI.SetBottomLeft(row.rect, position, new Vector2(Width, RowHeight - 2));

        var result = recipe.Result;
        row.icon = UI.CreateIcon(row.rect, new Vector2(8, 8), 16);
        row.icon.sprite = result.item.Icon;

        row.name = PixelUI.NewMenuText("Name", row.rect, PixelUI.SmallText, TextAnchor.MiddleLeft, PixelUI.InkColor);
        row.name.fontStyle = FontStyle.Bold;
        PixelUI.SetBottomLeft(row.name.rectTransform, new Vector2(34, 20), new Vector2(Width - 36, 9));
        row.name.text = result.count > 1 ? $"{result.item.DisplayName} x{result.count}" : result.item.DisplayName;

        row.counts = new Text[recipe.Ingredients.Count];
        float x = 32;
        float step = Mathf.Min(46, (Width - x) / row.counts.Length);
        for (int i = 0; i < recipe.Ingredients.Count; i++)
        {
            var ingredientIcon = UI.CreateIcon(row.rect, new Vector2(x, 2), 16);
            ingredientIcon.sprite = recipe.Ingredients[i].item.Icon;
            var count = PixelUI.NewMenuText("Count", row.rect, PixelUI.SmallText, TextAnchor.MiddleLeft, PixelUI.InkColor);
            PixelUI.SetBottomLeft(count.rectTransform, new Vector2(x + 18, 5), new Vector2(step - 18, 10));
            row.counts[i] = count;
            x += step;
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
            bool canCraft = sources.HasAll(row.recipe.Ingredients) && row.recipe.Result.item.CraftBlockedReason(player.Inventory) == null;
            bool over = InventoryUI.IsOver(row.rect, screenPointer);
            if (over) hoveredRow = row;

            row.background.sprite = PixelUI.Skin(over && !UI.IsHolding ? "slot_hover" : "slot");
            row.icon.color = new Color(1f, 1f, 1f, canCraft ? 1f : 0.5f);
            row.name.color = canCraft ? PixelUI.InkColor : InventoryUI.MutedTextColor;

            for (int i = 0; i < row.counts.Length; i++)
            {
                var need = row.recipe.Ingredients[i];
                int have = sources.CountOf(need.item);
                row.counts[i].text = $"{have}/{need.count}";
                row.counts[i].color = have >= need.count ? PixelUI.InkColor : MissingColor;
            }
        }
    }

    public override void OnClick(Vector2 screenPointer, bool right, bool shift)
    {
        if (hoveredRow == null || UI.IsHolding) return;
        var recipe = hoveredRow.recipe;

        if (right)
        {
            int scrapped = station.Scrap(recipe, player, shift ? ShiftAmount : 1, out string scrapProblem);
            if (scrapped > 0)
            {
                string scrapText = $"Scrapped {scrapped} {recipe.Result.item.DisplayName}";
                if (scrapProblem != null) scrapText += $" ({scrapProblem})";
                SetStatus(scrapText, PixelUI.AccentColor);
            }
            else
            {
                SetStatus(scrapProblem ?? "Can't scrap", PixelUI.WarningColor);
            }
            return;
        }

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
        var item = hoveredRow.recipe.Result.item;
        if (!(item is DefenseItem)) return InventoryUI.ItemTooltip(item, false);

        int have = station.SourcesFor(player.Inventory).CountOf(item);
        return InventoryUI.Tooltip(item.DisplayName, item.Description, $"Click: craft   Right-click: scrap (you have {have})");
    }
}
