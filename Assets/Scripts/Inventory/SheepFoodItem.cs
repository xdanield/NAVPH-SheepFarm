using UnityEngine;

// Effects live on the sheep (SheepBuffs): SheepBreeder reads Love, GrabbableSheep reads Sturdy,
// ExplosiveSheep reads Explosive, CoolSheep reads Cool. Items store the index, so only append new values.
public enum SheepBuff
{
    None,
    Love,
    Sturdy,
    Explosive,
    Cool,
}

/// <summary>Right-click throws the treat toward the cursor; a nearby sheep comes and eats it (SheepFeeding).</summary>
[CreateAssetMenu(menuName = "Baa-ricade/Jedlo pre ovce", fileName = "NoveJedlo", order = 2)]
public class SheepFoodItem : UsableItem
{
    [SerializeField] private SheepBuff buff;
    [Tooltip("How far the treat can be thrown (units).")]
    [SerializeField, Min(0.5f)] private float throwRange = 3f;

    public SheepBuff Buff => buff;

    public override string UsageHint => buff == SheepBuff.None
        ? "Useless. Throw it in the trash"
        : "Right-click to throw it to a sheep";

    public override bool TryUse(GameObject user, Vector2 aimPoint, out string reason)
    {
        if (buff == SheepBuff.None)
        {
            reason = "Even sheep won't eat this";
            return false;
        }

        reason = null;
        Vector2 feet = user.transform.position;
        Vector2 toAim = aimPoint - feet;
        Vector2 target = feet + Vector2.ClampMagnitude(toAim, throwRange);
        SheepTreat.Throw(this, feet, target, user.GetComponent<SpriteRenderer>());
        return true;
    }
}
