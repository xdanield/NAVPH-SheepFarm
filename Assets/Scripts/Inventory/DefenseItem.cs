using UnityEngine;

[CreateAssetMenu(menuName = "Baa-ricade/Obrana", fileName = "NovaObrana", order = 1)]
public class DefenseItem : ItemData
{
    [Tooltip("Prefab spawned when the item is placed (P1-11 building).")]
    [SerializeField] private GameObject buildPrefab;
    [SerializeField] private Vector2Int size = Vector2Int.one;

    public GameObject BuildPrefab => buildPrefab;
    public Vector2Int Size => new Vector2Int(Mathf.Max(1, size.x), Mathf.Max(1, size.y));

    public override string UsageHint => "Select it and click to place";
}