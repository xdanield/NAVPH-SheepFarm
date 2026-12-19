using UnityEngine;

public enum ItemCategory
{
    Material,
    Ingredient,
    SheepFood,
    Potion,
    Defense,
    Food,
}

[CreateAssetMenu(menuName = "Baa-ricade/Predmet", fileName = "NovyPredmet", order = 0)]
public class ItemData : ScriptableObject
{
    [SerializeField] private string displayName;
    [SerializeField, TextArea] private string description;
    [SerializeField] private Sprite icon;
    [SerializeField] private ItemCategory category = ItemCategory.Material;
    [SerializeField, Min(1)] private int maxStack = 20;

    public string DisplayName => string.IsNullOrEmpty(displayName) ? name : displayName;
    public virtual string Description => description;
    public Sprite Icon => icon;
    public ItemCategory Category => category;
    public int MaxStack => Mathf.Max(1, maxStack);

    public string CategoryLabel
    {
        get
        {
            switch (category)
            {
                case ItemCategory.Ingredient: return "Ingredient";
                case ItemCategory.SheepFood: return "Sheep food";
                case ItemCategory.Potion: return "Potion";
                case ItemCategory.Defense: return "Defense";
                case ItemCategory.Food: return "Food";
                default: return "Material";
            }
        }
    }

    public virtual string UsageHint => null;

    /// <summary>Why it can't be crafted now even with the materials. null = it can.</summary>
    public virtual string CraftBlockedReason(Inventory inventory) => null;
}
