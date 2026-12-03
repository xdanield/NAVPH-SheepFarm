using UnityEngine;

public class Removable : Interactable
{
    [SerializeField] private DefenseItem item;
    [SerializeField] private float removeTime = 1f;

    public override string ActionName => "Remove";

    public override float HoldDuration => removeTime;

    public override string InputActionName => "Remove";

    public override string BlockedReason(PlayerInteractor who)
    {
        if (who.Inventory.SpaceFor(item) <= 0)
        {
            return "Inventory full";
        }
        return null;
    }

    public override void Interact(PlayerInteractor who)
    {
        who.Inventory.Add(item, 1);
        who.ShowPopup(PromptPosition, "+1 " + item.DisplayName, item.Icon, Color.white);

        BuildMode buildMode = FindFirstObjectByType<BuildMode>();
        buildMode.RemoveDefense(gameObject);
    }
}