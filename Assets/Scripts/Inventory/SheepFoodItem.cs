using UnityEngine;

// Effects are applied by sheep feeding (P2-04) and the morning breeding roll (P1-12).
public enum SheepBuff
{
    None,
    Love,
    Sturdy,
    Explosive,
}

[CreateAssetMenu(menuName = "Baa-ricade/Jedlo pre ovce", fileName = "NoveJedlo", order = 2)]
public class SheepFoodItem : ItemData
{
    [SerializeField] private SheepBuff buff;

    public SheepBuff Buff => buff;

    public override string UsageHint => buff == SheepBuff.None ? "Useless. Throw it in the trash" : "Feed it to a sheep";
}
