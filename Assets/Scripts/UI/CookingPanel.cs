using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class CookingPanel : SidePanel
{
    private const float Width = 176;
    private const float RecipeRowHeight = 16;

    private class RecipeRow
    {
        public Recipe recipe;
        public RectTransform rect;
        public Image background;
        public Image a, b, result;
        public Text name;
    }

    private readonly CookingStation station;
    private readonly PlayerInteractor player;
    private readonly List<RecipeRow> recipeRows = new List<RecipeRow>();
    private InventoryUI.ButtonView cookButton;
    private Text recipesTitle;
    private RecipeRow hoveredRow;

    public CookingPanel(CookingStation station, PlayerInteractor player)
    {
        this.station = station;
        this.player = player;
    }

    protected override void Build(RectTransform canvasRoot)
    {
        var recipes = new List<Recipe>();
        foreach (var r in station.Recipes)
            if (r != null && r.IsValid && r.Ingredients.Count == 2) recipes.Add(r);

        int s = UI.SlotSize;
        float cookArea = s + 4 + 12;
        float listHeight = 12 + recipes.Count * RecipeRowHeight;
        const float footer = 12;
        Root = UI.NewPanel("Cooking Panel", station.Title, Width, cookArea + 6 + listHeight + footer, canvasRoot);
        int p = UI.Padding;

        float top = p + footer + listHeight + 6;
        float slotsY = top + 16;
        float rowWidth = 3 * s + 2 * 14;
        float x = p + (Width - rowWidth) / 2f;
        Slots.Add(UI.CreateSlot(Root, station.Input, 0, new Vector2(x, slotsY)));
        Label("+", new Vector2(x + s, slotsY), 14, s);
        Slots.Add(UI.CreateSlot(Root, station.Input, 1, new Vector2(x + s + 14, slotsY)));
        Label("=", new Vector2(x + 2 * s + 14, slotsY), 14, s);
        Slots.Add(UI.CreateSlot(Root, station.Output, 0, new Vector2(x + 2 * s + 28, slotsY)));

        cookButton = UI.CreateButton(Root, "Cook", new Vector2(p + (Width - 60) / 2f, top), new Vector2(60, 12));

        var line = PixelUI.NewImage("Separator", Root, UI.PanelBorderColor).rectTransform;
        PixelUI.SetBottomLeft(line, new Vector2(p, top - 4), new Vector2(Width, 1));

        float listTop = p + footer + listHeight;
        recipesTitle = PixelUI.NewText("Recipes", Root, 8, TextAnchor.MiddleLeft);
        PixelUI.SetBottomLeft(recipesTitle.rectTransform, new Vector2(p + 1, listTop - 12), new Vector2(Width, 11));

        for (int i = 0; i < recipes.Count; i++)
            recipeRows.Add(BuildRecipeRow(recipes[i], new Vector2(p, listTop - 12 - (i + 1) * RecipeRowHeight)));

        BuildStatus(Root, new Vector2(p, p), Width);
    }

    private void Label(string text, Vector2 position, float width, float height)
    {
        var label = PixelUI.NewText(text, Root, 9, TextAnchor.MiddleCenter);
        PixelUI.SetBottomLeft(label.rectTransform, position, new Vector2(width, height));
        label.text = text;
        label.color = InventoryUI.MutedTextColor;
    }

    private RecipeRow BuildRecipeRow(Recipe recipe, Vector2 position)
    {
        var row = new RecipeRow { recipe = recipe };
        row.background = PixelUI.NewImage(recipe.name, Root, UI.SlotColor);
        row.rect = row.background.rectTransform;
        PixelUI.SetBottomLeft(row.rect, position, new Vector2(Width, RecipeRowHeight - 2));

        row.a = UI.CreateIcon(row.rect, new Vector2(3, 1), 12);
        AddText(row.rect, "+", new Vector2(16, 1), 10);
        row.b = UI.CreateIcon(row.rect, new Vector2(27, 1), 12);
        AddText(row.rect, "=", new Vector2(40, 1), 10);
        row.result = UI.CreateIcon(row.rect, new Vector2(51, 1), 12);
        row.name = AddText(row.rect, "", new Vector2(66, 1), Width - 68);
        row.name.alignment = TextAnchor.MiddleLeft;
        return row;
    }

    private static Text AddText(RectTransform parent, string text, Vector2 position, float width)
    {
        var label = PixelUI.NewText("Text", parent, 8, TextAnchor.MiddleCenter);
        PixelUI.SetBottomLeft(label.rectTransform, position, new Vector2(width, 12));
        label.text = text;
        return label;
    }

    public override void Refresh(Vector2 screenPointer)
    {
        base.Refresh(screenPointer);
        bool ready = !station.Input.Get(0).IsEmpty && !station.Input.Get(1).IsEmpty;
        UI.RefreshButton(cookButton, screenPointer, ready);

        int known = 0;
        hoveredRow = null;
        foreach (var row in recipeRows)
        {
            bool isKnown = RecipeBook.IsKnown(row.recipe);
            if (isKnown) known++;
            bool over = InventoryUI.IsOver(row.rect, screenPointer);
            if (over) hoveredRow = row;

            row.background.color = over && isKnown && !UI.IsHolding ? UI.SlotHoverColor : UI.SlotColor;
            SetIcon(row.a, isKnown ? row.recipe.Ingredients[0].item : null);
            SetIcon(row.b, isKnown ? row.recipe.Ingredients[1].item : null);
            SetIcon(row.result, isKnown ? row.recipe.Result.item : null);
            row.name.text = isKnown ? RecipeName(row.recipe) : "???";
            row.name.color = isKnown ? Color.white : InventoryUI.MutedTextColor;
        }
        recipesTitle.text = $"Recipes  {known}/{recipeRows.Count}";
    }

    private static void SetIcon(Image image, ItemData item)
    {
        image.enabled = item != null && item.Icon != null;
        if (image.enabled) image.sprite = item.Icon;
    }

    private static string RecipeName(Recipe recipe)
    {
        var r = recipe.Result;
        return r.count > 1 ? $"{r.item.DisplayName} x{r.count}" : r.item.DisplayName;
    }

    public override void OnClick(Vector2 screenPointer, bool right, bool shift)
    {
        if (right || UI.IsHolding) return;

        if (cookButton.interactable && InventoryUI.IsOver(cookButton.rect, screenPointer))
        {
            Cook(shift);
            return;
        }

        if (hoveredRow != null && RecipeBook.IsKnown(hoveredRow.recipe))
        {
            if (!station.Prepare(hoveredRow.recipe, player, out string problem))
                SetStatus(problem, PixelUI.WarningColor);
        }
    }

    private void Cook(bool all)
    {
        int total = 0;
        ItemStack lastMade = ItemStack.Empty;
        var lastResult = CookingStation.CookResult.MissingIngredients;

        do
        {
            var result = station.Cook(player, out var made);
            if (result == CookingStation.CookResult.MissingIngredients || result == CookingStation.CookResult.OutputBlocked)
            {
                if (total == 0) lastResult = result;
                break;
            }
            lastResult = result;
            lastMade = made;
            total += made.count;
            if (result == CookingStation.CookResult.Discovered) break;
        } while (all);

        switch (lastResult)
        {
            case CookingStation.CookResult.Discovered:
                SetStatus($"New recipe: {lastMade.item.DisplayName}!", PixelUI.AccentColor, 4f);
                break;
            case CookingStation.CookResult.Mush:
                SetStatus(total > lastMade.count ? $"+{total} Mush" : "Mush... that didn't work", InventoryUI.MutedTextColor);
                break;
            case CookingStation.CookResult.Cooked:
                SetStatus($"+{total} {lastMade.item.DisplayName}", PixelUI.AccentColor);
                break;
            case CookingStation.CookResult.OutputBlocked:
                SetStatus("Take the food out first", PixelUI.WarningColor);
                break;
            default:
                SetStatus("Put in two ingredients", PixelUI.WarningColor);
                break;
        }
    }

    public override string TooltipAt(Vector2 screenPointer)
    {
        if (InventoryUI.IsOver(cookButton.rect, screenPointer))
            return "Cook\n<size=7><color=#b8b0c8>Uses one of each ingredient.\nShift+click cooks everything in the pot.</color></size>";
        if (hoveredRow == null) return null;
        if (!RecipeBook.IsKnown(hoveredRow.recipe))
            return "Undiscovered recipe\n<size=7><color=#b8b0c8>Try combining two ingredients.</color></size>";
        return InventoryUI.ItemTooltip(hoveredRow.recipe.Result.item) +
               "\n<size=7><color=#b8b0c8>Click to put the ingredients in the pot.</color></size>";
    }

    public override ItemContainer QuickMoveTarget(ItemData item) =>
        item != null && item.Category == ItemCategory.Ingredient ? station.Input : null;
}
