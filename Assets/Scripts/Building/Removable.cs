using UnityEngine;

public class Removable : Interactable
{
    [SerializeField] private DefenseItem item;
    [SerializeField] private Recipe recipe;
    [SerializeField] private float removeTime = 1f;
    public DefenseItem Item => item;

    private Health health;

    protected override void Awake()
    {
        base.Awake();
        health = GetComponent<Health>();
    }

    public override string ActionName
    {
        get
        {
            if (!IsDamaged()) return "Remove";
            return "Remove (" + GetRefundText() + ")";
        }
    }

    public override float HoldDuration => removeTime;

    public override string InputActionName => "Remove";

    public override string BlockedReason(PlayerInteractor who)
    {
        if (!IsDamaged() && who.Inventory.SpaceFor(item) <= 0)
        {
            return "Inventory full";
        }
        return null;
    }

    public override void Interact(PlayerInteractor who)
    {
        if (!IsDamaged())
        {
            who.Inventory.Add(item, 1);
            who.ShowPopup(PromptPosition, "+1 " + item.DisplayName, item.Icon, Color.white);
        }
        else
        {
            foreach (ItemStack ingredient in recipe.Ingredients)
            {
                int amount = GetRefundAmount(ingredient.count);
                if (amount > 0)
                {
                    who.Inventory.Add(ingredient.item, amount);
                    who.ShowPopup(PromptPosition, "+" + amount + " " + ingredient.item.DisplayName, ingredient.item.Icon, Color.white);
                }
            }
        }

        BuildMode buildMode = FindFirstObjectByType<BuildMode>();
        buildMode.RemoveDefense(gameObject);
    }

    private bool IsDamaged()
    {
        return health != null && health.CurrentHealth < health.Max;
    }

    private int GetRefundAmount(int fullAmount)
    {
        float healthLeft = (float)health.CurrentHealth / health.Max;
        return Mathf.FloorToInt(fullAmount * healthLeft);
    }

    private string GetRefundText()
    {
        string text = "";
        foreach (ItemStack ingredient in recipe.Ingredients)
        {
            int amount = GetRefundAmount(ingredient.count);
            if (amount <= 0) continue;

            if (text != "") text += ", ";
            text += "+" + amount + " " + ingredient.item.DisplayName;
        }

        if (text == "") return "nothing back";
        return text;
    }
}