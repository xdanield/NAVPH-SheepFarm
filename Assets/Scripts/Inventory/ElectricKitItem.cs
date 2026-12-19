using UnityEngine;

/// <summary>One-time pen upgrade, installed at the pen (ElectricFence).</summary>
[CreateAssetMenu(menuName = "Baa-ricade/Electric kit", fileName = "ElectricKit", order = 5)]
public class ElectricKitItem : ItemData
{
    public override string UsageHint => "Hold E at the pen to install";

    public override string CraftBlockedReason(Inventory inventory)
    {
        if (ElectricFence.PenIsPowered) return "The pen is already electric";
        return inventory.Has(this, 1) ? "You already have one" : null;
    }
}
