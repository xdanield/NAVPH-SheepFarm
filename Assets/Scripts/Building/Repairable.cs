using UnityEngine;

public class Repairable : Interactable
{
    [SerializeField] private ItemData repairItem;
    [SerializeField] private int repairCost = 1;
    [SerializeField] private float repairTime = 2f;

    private Health health;

    protected override void Awake()
    {
        base.Awake();
        health = GetComponent<Health>();
    }

    public override string ActionName => "Repair (" + repairCost + " " + repairItem.DisplayName + ")";
    public override float HoldDuration => repairTime;
    public override string InputActionName => "Repair";
    public override bool ShowWhenUnavailable => true;
    public override bool IsAvailable => base.IsAvailable && !health.IsDead && health.CurrentHealth < health.Max;

    public override string BlockedReason(PlayerInteractor who)
    {
        if (!who.Inventory.Has(repairItem, repairCost))
        {
            return "Need " + repairCost + " " + repairItem.DisplayName;
        }
        return null;
    }

    public override void Interact(PlayerInteractor who)
    {
        if (!who.Inventory.Remove(repairItem, repairCost)) return;

        health.Heal(health.Max);
        who.ShowPopup(PromptPosition, "-" + repairCost + " " + repairItem.DisplayName, repairItem.Icon, Color.white);
    }
}