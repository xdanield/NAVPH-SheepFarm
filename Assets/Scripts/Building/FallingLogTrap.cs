using UnityEngine;

public class FallingLogTrap : Interactable
{
    [Header("Log")]
    [SerializeField] private GameObject rollingLogPrefab;
    [SerializeField] private LayerMask enemyLayers;

    [Header("Sprites")]
    [SerializeField] private Sprite armedSprite;
    [SerializeField] private Sprite emptySprite;

    [Header("Rearm")]
    [SerializeField] private ItemData rearmItem;
    [SerializeField] private int rearmCost = 2;
    [SerializeField] private float rearmTime = 2f;

    private BoxCollider2D area;
    private Removable removable;
    private DayNightCycle dayNightCycle;
    private bool armed = true;

    protected override void Awake()
    {
        base.Awake();
        area = GetComponent<BoxCollider2D>();
        removable = GetComponent<Removable>();
        dayNightCycle = FindFirstObjectByType<DayNightCycle>();
        spriteRenderer.sprite = armedSprite;
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        if (dayNightCycle != null)
        {
            dayNightCycle.PhaseChanged += OnPhaseChanged;
        }
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        if (dayNightCycle != null)
        {
            dayNightCycle.PhaseChanged -= OnPhaseChanged;
        }
    }

    private void OnPhaseChanged(DayPhase phase)
    {
        if (phase == DayPhase.Night)
        {
            Rearm();
        }
    }

    private void Rearm()
    {
        armed = true;
        spriteRenderer.sprite = armedSprite;
        if (removable != null)
        {
            removable.Spent = false;
        }
    }

    void Update()
    {
        if (!armed) return;

        if (IsEnemyOnTrap())
        {
            Release();
        }
    }

    private bool IsEnemyOnTrap()
    {
        Collider2D[] hits = Physics2D.OverlapBoxAll(area.bounds.center, area.bounds.size, 0f, enemyLayers);
        foreach (Collider2D hit in hits)
        {
            if (!hit.isTrigger) return true;
        }
        return false;
    }

    private void Release()
    {
        armed = false;
        spriteRenderer.sprite = emptySprite;
        if (removable != null)
        {
            removable.Spent = true;
        }

        Vector3 logPosition = transform.position + new Vector3(0.4f, 0f, 0f);
        Instantiate(rollingLogPrefab, logPosition, Quaternion.identity);
    }

    public override string ActionName => "Rearm (" + rearmCost + " " + rearmItem.DisplayName + ")";

    public override float HoldDuration => rearmTime;

    public override bool IsAvailable => base.IsAvailable && !armed;

    public override string BlockedReason(PlayerInteractor who)
    {
        if (!who.Inventory.Has(rearmItem, rearmCost))
        {
            return "Need " + rearmCost + " " + rearmItem.DisplayName;
        }
        return null;
    }

    public override void Interact(PlayerInteractor who)
    {
        if (!who.Inventory.Remove(rearmItem, rearmCost)) return;

        Rearm();
        who.ShowPopup(PromptPosition, "-" + rearmCost + " " + rearmItem.DisplayName, rearmItem.Icon, Color.white);
    }
}
