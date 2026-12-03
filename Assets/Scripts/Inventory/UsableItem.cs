using UnityEngine;

public abstract class UsableItem : ItemData
{
    /// <summary>Popup after a successful use. null or empty = no popup.</summary>
    public virtual string UseMessage => null;

    public override string UsageHint => "Right-click to use";

    /// <summary>
    /// Returns false (nothing is consumed) when the item can't be used right now.
    /// aimPoint is where the player is aiming in the world (mouse cursor), for items that are thrown.
    /// </summary>
    public abstract bool TryUse(GameObject user, Vector2 aimPoint, out string reason);
}
