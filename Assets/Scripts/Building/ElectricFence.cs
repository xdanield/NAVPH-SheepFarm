using UnityEngine;

/// <summary>Pen segment that can be electrified. Installing the kit on any segment powers the whole pen for good.</summary>
[RequireComponent(typeof(Health))]
public class ElectricFence : Interactable
{
    [SerializeField] private ItemData kit;
    [SerializeField, Min(0)] private float installTime = 3f;
    [SerializeField, Min(0)] private int shockDamage = 5;
    [SerializeField, Min(0)] private float knockbackSpeed = 4f;
    [SerializeField, Min(0)] private float knockbackTime = 0.15f;

    private static readonly Color SparkColor = new Color(0.55f, 0.9f, 1f);
    private static Sprite wireSprite;

    private Health health;
    private Inventory inventory;
    private SpriteRenderer wire;
    private float sparkTimer;

    public bool IsPowered { get; private set; }

    public static bool PenIsPowered
    {
        get
        {
            foreach (var fence in FindObjectsByType<ElectricFence>(FindObjectsSortMode.None))
                if (fence.IsPowered) return true;
            return false;
        }
    }

    public override string ActionName => "Electrify pen";
    public override float HoldDuration => installTime;
    public override bool IsAvailable => base.IsAvailable && !IsPowered && inventory != null && inventory.Has(kit, 1);

    protected override void Awake()
    {
        base.Awake();
        health = GetComponent<Health>();
        inventory = FindFirstObjectByType<Inventory>();
    }

    void Update()
    {
        if (!IsPowered) return;
        wire.enabled = !health.IsDead;

        sparkTimer -= Time.deltaTime;
        if (sparkTimer > 0f) return;
        sparkTimer = Random.Range(4f, 14f);
        if (!health.IsDead) Sparks(2, 0.6f);
    }

    public override void Interact(PlayerInteractor who)
    {
        if (!who.Inventory.Remove(kit, 1)) return;
        PowerPen();
        who.ShowPopup(PromptPosition, "Pen electrified!", kit.Icon, PixelUI.AccentColor);
    }

    public static void PowerPen()
    {
        foreach (var fence in FindObjectsByType<ElectricFence>(FindObjectsSortMode.None))
            fence.Power();
    }

    /// <summary>Called when a zombie hits this segment. A broken segment has no power.</summary>
    public void Shock(ZombieAI zombie)
    {
        if (!IsPowered || health.IsDead) return;

        Sparks(6, 1.5f);
        float side = Mathf.Sign(zombie.transform.position.x - transform.position.x);
        zombie.KnockBack(new Vector2(side * knockbackSpeed, 0f), knockbackTime);
        zombie.GetComponent<Health>().TakeDamage(shockDamage);
    }

    private void Power()
    {
        if (IsPowered) return;
        IsPowered = true;
        sparkTimer = Random.Range(0f, 1f);

        var go = new GameObject("Wire");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, -0.02f, 0f); // sorts just in front of the fence
        wire = PixelFx.AddRenderer(go, WireSprite, spriteRenderer);
        wire.sortingOrder = spriteRenderer.sortingOrder;
        wire.spriteSortPoint = spriteRenderer.spriteSortPoint;
    }

    private void Sparks(int count, float speed)
    {
        PixelFx.Burst(PixelFx.Dot, transform.position + new Vector3(-0.25f, 0.5f, 0f), count, speed, SparkColor, 0.35f, spriteRenderer);
    }

    private static Sprite WireSprite => wireSprite != null ? wireSprite : wireSprite = PixelFx.Paint(new[]
    {
        "...W............",
        "...B............",
        "...W............",
        "...BD...........",
        "..WWWD..........",
        "..GGGD..........",
        "...BD...........",
        "...W............",
        "...B............",
        "...W............",
        "...B............",
        "...WD...........",
        "..WWWD..........",
        "..GGGD..........",
        "...WD...........",
        "...B............",
    }, WireColor, new Vector2(0.5f, 0f));

    private static Color WireColor(char c)
    {
        switch (c)
        {
            case 'W': return new Color32(0xe8, 0xf6, 0xff, 0xff);
            case 'B': return new Color32(0x4f, 0xb8, 0xe8, 0xff);
            case 'G': return new Color32(0x9a, 0xa8, 0xb8, 0xff);
            default: return new Color32(0x3a, 0x3a, 0x48, 0xff);
        }
    }
}
