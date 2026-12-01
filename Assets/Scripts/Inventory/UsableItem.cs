using UnityEngine;

public abstract class UsableItem : ItemData
{
    [SerializeField] private string useMessage = "Used";

    public string UseMessage => useMessage;

    public override string UsageHint => "Right-click to use";

    /// <summary>Returns false (nothing is consumed) when the item can't be used right now.</summary>
    public abstract bool TryUse(GameObject user, out string reason);
}
