using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class BuildMode : MonoBehaviour
{
    public static bool IsActive { get; private set; }

    [Header("Grid")]
    [SerializeField] private LaneLayout layout;
    [SerializeField] private string buildLocationName = "Farm";

    [Header("Ghost")]
    [SerializeField] private Color ghostColor = new Color(0.4f, 1f, 0.4f, 0.6f);
    [SerializeField] private Color invalidColor = new Color(1f, 0.3f, 0.3f, 0.6f);

    [Header("Placement rules")]
    [SerializeField] private LayerMask blockingLayers;
    [SerializeField] private Color zoneColor = new Color(0.4f, 0.8f, 1f, 0.15f);

    private Camera cam;
    private Inventory inventory;
    private SpriteRenderer ghost;
    private GameObject zoneOverlay;
    private DefenseItem selectedDefense;
    private readonly Dictionary<Vector3Int, GameObject> placed = new Dictionary<Vector3Int, GameObject>();

    void Start()
    {
        cam = Camera.main;

        GameObject player = GameObject.FindWithTag("Player");
        if (player != null)
        {
            inventory = player.GetComponent<Inventory>();
        }

        CreateGhost();
        CreateZoneOverlay();
        SetActive(false);
        RegisterExistingDefenses();
    }

    void OnDisable()
    {
        IsActive = false;
    }

    void Update()
    {
        if (Time.timeScale == 0f || LocationExit.Traveling) return;

        DefenseItem defense = GetSelectedDefense();
        if (defense == null || !CanBuildHere())
        {
            if (IsActive)
            {
                SetActive(false);
            }
            return;
        }

        if (defense != selectedDefense)
        {
            SelectDefense(defense);
        }
        if (!IsActive)
        {
            SetActive(true);
        }

        Vector3Int cell = GetMouseCell();
        ghost.transform.position = GetPlacePosition(cell, defense.Size);

        bool canPlace = CanPlace(cell, defense.Size);
        ghost.color = canPlace ? ghostColor : invalidColor;

        Mouse mouse = Mouse.current;
        if (mouse == null || InventoryUI.PointerOverUI) return;

        if (mouse.leftButton.wasPressedThisFrame && canPlace)
        {
            Place(cell, defense);
            inventory.ConsumeSelected();
        }
    }

    public void RemoveDefense(GameObject defense)
    {
        List<Vector3Int> cellsToFree = new List<Vector3Int>();
        foreach (KeyValuePair<Vector3Int, GameObject> entry in placed)
        {
            if (entry.Value == defense)
            {
                cellsToFree.Add(entry.Key);
            }
        }

        foreach (Vector3Int freeCell in cellsToFree)
        {
            placed.Remove(freeCell);
        }

        Destroy(defense);
    }

    public GameObject RestoreDefense(DefenseItem defense, Vector3 position)
    {
        GameObject obj = Instantiate(defense.BuildPrefab, position, Quaternion.identity, layout.transform);

        Vector3Int cell = layout.Grid.WorldToCell(position + new Vector3(0f, 0.1f, 0f));
        MarkCells(cell, defense.Size, obj);
        return obj;
    }

    private void RegisterExistingDefenses()
    {
        foreach (Removable defense in FindObjectsByType<Removable>(FindObjectsSortMode.None))
        {
            Vector3 insideCell = defense.transform.position + new Vector3(0f, 0.1f, 0f);
            Vector3Int cell = layout.Grid.WorldToCell(insideCell);

            Vector2Int size = Vector2Int.one;
            if (defense.Item != null)
            {
                size = defense.Item.Size;
            }
            MarkCells(cell, size, defense.gameObject);
        }
    }

    private void MarkCells(Vector3Int cell, Vector2Int size, GameObject defense)
    {
        for (int x = 0; x < size.x; x++)
        {
            for (int y = 0; y < size.y; y++)
            {
                placed[cell + new Vector3Int(x, y, 0)] = defense;
            }
        }
    }

    private DefenseItem GetSelectedDefense()
    {
        if (inventory == null) return null;

        ItemStack stack = inventory.SelectedStack;
        if (stack.IsEmpty) return null;

        DefenseItem defense = stack.item as DefenseItem;
        if (defense == null || defense.BuildPrefab == null) return null;

        return defense;
    }

    private bool CanBuildHere()
    {
        return IsInBuildLocation() && !InventoryUI.IsOpen;
    }

    private void SelectDefense(DefenseItem defense)
    {
        selectedDefense = defense;

        GameObject prefab = defense.BuildPrefab;
        SpriteRenderer prefabRenderer = prefab.GetComponent<SpriteRenderer>();
        ghost.sprite = prefabRenderer.sprite;
        ghost.sortingLayerID = prefabRenderer.sortingLayerID;
        ghost.transform.localScale = prefab.transform.localScale;
    }

    private bool IsInBuildLocation()
    {
        return Location.Current != null && Location.Current.DisplayName == buildLocationName;
    }

    private void SetActive(bool active)
    {
        IsActive = active;
        ghost.gameObject.SetActive(active);
        zoneOverlay.SetActive(active);
    }

    private void CreateGhost()
    {
        GameObject ghostObject = new GameObject("BuildGhost");
        ghost = ghostObject.AddComponent<SpriteRenderer>();
        ghost.sortingOrder = 100;
        ghost.color = ghostColor;
    }

    private void CreateZoneOverlay()
    {
        zoneOverlay = new GameObject("BuildZone");
        Grid grid = layout.Grid;

        Texture2D texture = Texture2D.whiteTexture;
        Sprite square = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
            new Vector2(0.5f, 0.5f), texture.width);

        Vector3 tileScale = new Vector3(grid.cellSize.x - 0.1f, grid.cellSize.y - 0.1f, 1f);
        for (int x = 0; x < layout.Columns; x++)
        {
            for (int y = 0; y < layout.Lanes; y++)
            {
                GameObject tile = new GameObject($"Cell {x},{y}");
                tile.transform.SetParent(zoneOverlay.transform);
                tile.transform.position = grid.GetCellCenterWorld(new Vector3Int(x, y, 0));
                tile.transform.localScale = tileScale;

                SpriteRenderer tileRenderer = tile.AddComponent<SpriteRenderer>();
                tileRenderer.sprite = square;
                tileRenderer.color = zoneColor;
                tileRenderer.sortingOrder = 99;
            }
        }
    }

    private bool CanPlace(Vector3Int cell, Vector2Int size)
    {
        if (!IsInsideZone(cell, size)) return false;

        for (int x = 0; x < size.x; x++)
        {
            for (int y = 0; y < size.y; y++)
            {
                if (IsTaken(cell + new Vector3Int(x, y, 0))) return false;
            }
        }

        return !IsBlocked(cell, size);
    }

    private bool IsInsideZone(Vector3Int cell, Vector2Int size)
    {
        return cell.x >= 0 && cell.y >= 0
            && cell.x + size.x <= layout.Columns
            && cell.y + size.y <= layout.Lanes;
    }

    private bool IsTaken(Vector3Int cell)
    {
        return placed.TryGetValue(cell, out GameObject defense) && defense != null;
    }

    private bool IsBlocked(Vector3Int cell, Vector2Int size)
    {
        Grid grid = layout.Grid;
        Vector2 footprint = new Vector2(size.x * grid.cellSize.x, size.y * grid.cellSize.y);
        Vector2 center = (Vector2)grid.CellToWorld(cell) + footprint / 2f;
        return Physics2D.OverlapBox(center, footprint * 0.9f, 0f, blockingLayers) != null;
    }

    private void Place(Vector3Int cell, DefenseItem defense)
    {
        Vector3 position = GetPlacePosition(cell, defense.Size);
        GameObject placedDefense = Instantiate(defense.BuildPrefab, position, Quaternion.identity, layout.transform);
        MarkCells(cell, defense.Size, placedDefense);
    }

    private Vector3Int GetMouseCell()
    {
        Vector2 mouseScreen = Mouse.current.position.ReadValue();
        Vector3 mouseWorld = cam.ScreenToWorldPoint(mouseScreen);
        mouseWorld.z = 0f;
        return layout.Grid.WorldToCell(mouseWorld);
    }

    private Vector3 GetPlacePosition(Vector3Int cell, Vector2Int size)
    {
        Vector3 corner = layout.Grid.CellToWorld(cell);
        float footprintWidth = size.x * layout.Grid.cellSize.x;
        return corner + new Vector3(footprintWidth / 2f, 0f, 0f);
    }
}