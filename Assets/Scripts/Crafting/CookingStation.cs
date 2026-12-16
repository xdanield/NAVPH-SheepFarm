using System.Collections.Generic;
using UnityEngine;

public class CookingStation : Interactable
{
    [SerializeField] private string title = "Cooking Pot";
    [SerializeField] private List<Recipe> recipes = new List<Recipe>();
    [SerializeField] private ItemStack mush;
    [Tooltip("Chests within this range also supply ingredients.")]
    [SerializeField, Min(0)] private float chestRange = 8f;
    [SerializeField] private AudioClip cookSound;
    [SerializeField] private AudioClip discoverSound;

    [Header("Fire")]
    [SerializeField] private Sprite[] fireFrames;
    [SerializeField, Min(0)] private float fireFps = 7f;

    private ItemContainer input;
    private ItemContainer output;
    public ItemContainer InputContainer => input;
    public ItemContainer OutputContainer => output;

    public string Title => title;
    public IReadOnlyList<Recipe> Recipes => recipes;
    public ItemContainer Input { get { EnsureContainers(); return input; } }
    public ItemContainer Output { get { EnsureContainers(); return output; } }

    public override string ActionName => "Cook";

    protected override void Awake()
    {
        base.Awake();
        EnsureContainers();
        if (mush.IsEmpty) Debug.LogWarning($"{name}: no Mush item set (run Baa-ricade > Nastavit itemy).", this);
    }

    void Update()
    {
        if (fireFrames != null && fireFrames.Length > 0)
            spriteRenderer.sprite = fireFrames[(int)(Time.time * fireFps) % fireFrames.Length];
    }

    private void EnsureContainers()
    {
        if (input != null) return;
        input = new ItemContainer(2) { Accepts = item => item != null && item.Category == ItemCategory.Ingredient };
        output = new ItemContainer(1) { TakeOnly = true };
    }

    public override string BlockedReason(PlayerInteractor who) => who.InventoryUI == null ? "No inventory" : null;

    public override void Interact(PlayerInteractor who)
    {
        who.InventoryUI.Open(new CookingPanel(this, who));
    }

    public MaterialSources SourcesFor(Inventory inventory) => new MaterialSources(inventory, transform.position, chestRange);

    public Recipe Match(ItemData a, ItemData b)
    {
        foreach (var r in recipes)
            if (r != null && r.IsValid && r.MatchesPair(a, b)) return r;
        return null;
    }

    public enum CookResult { Cooked, Discovered, Mush, MissingIngredients, OutputBlocked }

    public CookResult Cook(PlayerInteractor who, out ItemStack made)
    {
        EnsureContainers();
        made = ItemStack.Empty;
        var a = input.Get(0);
        var b = input.Get(1);
        if (a.IsEmpty || b.IsEmpty) return CookResult.MissingIngredients;

        var recipe = Match(a.item, b.item);
        made = recipe != null ? recipe.Result : mush;
        if (made.IsEmpty) return CookResult.MissingIngredients;

        var current = output.Get(0);
        bool fits = current.IsEmpty
            ? made.count <= made.item.MaxStack
            : current.item == made.item && current.SpaceLeft >= made.count;
        if (!fits) return CookResult.OutputBlocked;

        input.Set(0, new ItemStack(a.item, a.count - 1));
        input.Set(1, new ItemStack(b.item, b.count - 1));
        output.Add(made.item, made.count);

        if (recipe == null)
        {
            who.PlaySound(cookSound);
            return CookResult.Mush;
        }
        if (RecipeBook.Learn(recipe))
        {
            who.PlaySound(discoverSound != null ? discoverSound : cookSound);
            return CookResult.Discovered;
        }
        who.PlaySound(cookSound);
        return CookResult.Cooked;
    }

    public bool Prepare(Recipe recipe, PlayerInteractor who, out string problem)
    {
        EnsureContainers();
        problem = null;
        if (recipe == null || recipe.Ingredients.Count != 2) { problem = "Broken recipe"; return false; }

        var first = recipe.Ingredients[0].item;
        var second = recipe.Ingredients[1].item;
        var sources = SourcesFor(who.Inventory);

        var a = input.Get(0);
        var b = input.Get(1);
        bool alreadyThere = !a.IsEmpty && !b.IsEmpty && recipe.MatchesPair(a.item, b.item);

        if (!alreadyThere)
        {
            for (int i = 0; i < 2; i++)
            {
                var s = input.Get(i);
                if (s.IsEmpty) continue;
                int left = sources.Give(s.item, s.count);
                input.Set(i, left > 0 ? new ItemStack(s.item, left) : ItemStack.Empty);
                if (left > 0) { problem = "Take the ingredients out first"; return false; }
            }
            a = b = ItemStack.Empty;
        }
        else if (a.item != first)
        {
            (first, second) = (second, first);
        }

        if (!a.IsEmpty && (a.SpaceLeft <= 0 || b.SpaceLeft <= 0)) { problem = "The pot is full"; return false; }

        int needFirst = first == second ? 2 : 1;
        if (!sources.Has(first, needFirst) || (first != second && !sources.Has(second, 1)))
        {
            problem = "Missing ingredients";
            return false;
        }

        sources.Take(first, 1);
        sources.Take(second, 1);
        input.Set(0, new ItemStack(first, a.IsEmpty ? 1 : a.count + 1));
        input.Set(1, new ItemStack(second, b.IsEmpty ? 1 : b.count + 1));
        return true;
    }
}
