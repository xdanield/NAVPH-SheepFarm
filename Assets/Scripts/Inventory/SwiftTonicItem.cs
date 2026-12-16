using UnityEngine;

[CreateAssetMenu(menuName = "Baa-ricade/Swift Tonic", fileName = "SwiftTonic", order = 3)]
public class SwiftTonicItem : UsableItem
{
    [SerializeField, Range(1f, 3f)] private float speedMultiplier = 1.5f;
    [Tooltip("Seconds of game time.")]
    [SerializeField, Min(1f)] private float duration = 45f;
    [SerializeField] private string useMessage = "Swift!";

    public float SpeedMultiplier => speedMultiplier;
    public float Duration => duration;

    public override string UseMessage => useMessage;

    public override string Description => $"+{Mathf.RoundToInt((speedMultiplier - 1f) * 100f)}% speed for {duration:0} s";
    public override string UsageHint => "Right-click: drink";

    public override bool TryUse(GameObject user, Vector2 aimPoint, out string reason)
    {
        var buffs = user.GetComponent<PlayerBuffs>();
        if (buffs == null)
        {
            reason = "Can't drink this";
            Debug.LogWarning($"{user.name} has no PlayerBuffs (run Baa-ricade > Nastavit itemy).", user);
            return false;
        }
        buffs.ApplySpeed(speedMultiplier, duration, Icon);
        reason = null;
        return true;
    }
}
