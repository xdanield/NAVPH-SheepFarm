using UnityEngine;

[CreateAssetMenu(menuName = "Baa-ricade/Healing food", fileName = "HealingFood", order = 4)]
public class HealingItem : UsableItem
{
    [SerializeField, Min(1)] private int hearts = 1;

    private string HeartsText => hearts == 1 ? "1 heart" : $"{hearts} hearts";

    public override string UseMessage => $"+{HeartsText}";
    public override string Description => $"Heals {HeartsText}";
    public override string UsageHint => "Right-click: eat";

    public override bool TryUse(GameObject user, Vector2 aimPoint, out string reason)
    {
        var health = user.GetComponent<Health>();
        if (health == null || health.CurrentHealth >= health.Max)
        {
            reason = "You're not hurt";
            return false;
        }
        health.Heal(hearts);
        reason = null;
        return true;
    }
}
