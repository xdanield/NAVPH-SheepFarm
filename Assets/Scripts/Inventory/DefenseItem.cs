using UnityEngine;

[CreateAssetMenu(menuName = "Baa-ricade/Obrana", fileName = "NovaObrana", order = 1)]
public class DefenseItem : ItemData
{
    [Tooltip("Prefab spawned when the item is placed (P1-11 building).")]
    [SerializeField] private GameObject buildPrefab;

    public GameObject BuildPrefab => buildPrefab;

    public override string UsageHint => "Place it with Q";
}
