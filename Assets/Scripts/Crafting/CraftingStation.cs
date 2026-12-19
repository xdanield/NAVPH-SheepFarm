using System.Collections.Generic;
using UnityEngine;

public class CraftingStation : Interactable
{
    [SerializeField] private string title = "Crafting";
    [SerializeField] private List<Recipe> recipes = new List<Recipe>();
    [Tooltip("Chests within this range also supply materials.")]
    [SerializeField, Min(0)] private float chestRange = 8f;
    [SerializeField] private AudioClip craftSound;

    public string Title => title;
    public IReadOnlyList<Recipe> Recipes => recipes;

    public override string ActionName => "Craft";

    public override string BlockedReason(PlayerInteractor who) => who.InventoryUI == null ? "No inventory" : null;

    public override void Interact(PlayerInteractor who)
    {
        who.InventoryUI.Open(new CraftingPanel(this, who));
    }

    public MaterialSources SourcesFor(Inventory inventory) => new MaterialSources(inventory, transform.position, chestRange);

    public int Craft(Recipe recipe, PlayerInteractor who, int times, out string problem)
    {
        problem = null;
        if (recipe == null || !recipe.IsValid) { problem = "Broken recipe"; return 0; }

        var sources = SourcesFor(who.Inventory);
        var result = recipe.Result;
        int made = 0;
        for (int t = 0; t < times; t++)
        {
            problem = result.item.CraftBlockedReason(who.Inventory);
            if (problem != null) break;
            if (!sources.HasAll(recipe.Ingredients)) { problem = "Not enough materials"; break; }
            if (sources.SpaceFor(result.item) < result.count) { problem = sources.HasChests ? "No space left" : "Inventory full"; break; }

            foreach (var ingredient in recipe.Ingredients) sources.Take(ingredient.item, ingredient.count);
            int lost = sources.Give(result.item, result.count);
            if (lost > 0) Debug.LogWarning($"Crafting: {lost}x {result.item.DisplayName} did not fit anywhere.", this);
            made += result.count;
        }

        if (made > 0) who.PlaySound(craftSound);
        return made;
    }
}
