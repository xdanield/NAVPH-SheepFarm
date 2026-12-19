using UnityEngine;

public class Repairable : Interactable
{
    [SerializeField] private ItemData repairItem;
    [SerializeField] private int healthPerItem = 50;
    [SerializeField] private float repairTime = 2f;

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
            string cost = " (" + GetCost() + " " + repairItem.DisplayName + ")";
            if (health.IsDead) return "Rebuild" + cost;
            return "Repair" + cost;
        }
    }

    public override float HoldDuration => repairTime;
    public override string InputActionName => "Repair";
    public override bool ShowWhenUnavailable => true;
    public override bool IsAvailable => base.IsAvailable && health.CurrentHealth < health.Max;

    public override string BlockedReason(PlayerInteractor who)
    {
        int cost = GetCost();
        if (!who.Inventory.Has(repairItem, cost))
        {
            return "Need " + cost + " " + repairItem.DisplayName;
        }
        return null;
    }

    public override void Interact(PlayerInteractor who)
    {
        int cost = GetCost();
        if (!who.Inventory.Remove(repairItem, cost)) return;

        if (health.IsDead)
        {
            health.Revive();
        }
        else
        {
            health.Heal(health.Max);
        }
        who.ShowPopup(PromptPosition, "-" + cost + " " + repairItem.DisplayName, repairItem.Icon, Color.white);
    }

    private int GetCost()
    {
        int missing = health.Max - health.CurrentHealth;
        int cost = missing / healthPerItem;
        if (missing % healthPerItem > 0)
        {
            cost++;
        }
        if (cost < 1)
        {
            cost = 1;
        }
        return cost;
    }
}