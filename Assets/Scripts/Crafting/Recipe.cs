using System.Collections.Generic;
using UnityEngine;

public enum RecipeStation { CraftingTable, CookingPot }

[CreateAssetMenu(menuName = "Baa-ricade/Recept", fileName = "NovyRecept", order = 10)]
public class Recipe : ScriptableObject
{
    [SerializeField] private RecipeStation station = RecipeStation.CraftingTable;
    [SerializeField] private List<ItemStack> ingredients = new List<ItemStack>();
    [SerializeField] private ItemStack result;

    public RecipeStation Station => station;
    public IReadOnlyList<ItemStack> Ingredients => ingredients;
    public ItemStack Result => result;
    public bool IsValid => !result.IsEmpty && ingredients.Count > 0 && ingredients.TrueForAll(i => !i.IsEmpty);

    public bool MatchesPair(ItemData a, ItemData b)
    {
        if (ingredients.Count != 2 || ingredients[0].IsEmpty || ingredients[1].IsEmpty) return false;
        var x = ingredients[0].item;
        var y = ingredients[1].item;
        return (a == x && b == y) || (a == y && b == x);
    }

    void OnValidate()
    {
        if (station == RecipeStation.CookingPot && ingredients.Count != 2)
            Debug.LogWarning($"Recipe {name}: cooking pot recipes need exactly 2 ingredients.", this);
    }
}
