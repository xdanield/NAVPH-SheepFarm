using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A sheep treat thrown on the ground. It only flies, lies there and remembers which sheep claimed it;
/// sheep look for treats themselves (SheepFeeding). Until a sheep claims it, the player can pick it back up with E.
/// </summary>
public class SheepTreat : Interactable
{
    const float FlightTime = 0.45f;
    const float ArcHeight = 0.8f;
    const float HandHeight = 0.7f;
    const float BounceTime = 0.18f;
    const float BounceHeight = 0.12f;
    const float IconScale = 0.6f;
    const int GroundSortingOrder = -40;   // above ground and shadows, below characters

    private static readonly List<SheepTreat> all = new List<SheepTreat>();
    public static IReadOnlyList<SheepTreat> All => all;

    private SheepFoodItem food;
    private SpriteRenderer icon;
    private Transform visual;
    private Vector2 from, to;
    private float age;
    private float glintTimer = 1f;

    public SheepFoodItem Food => food;
    public Vector2 Position => transform.position;
    public bool Landed { get; private set; }
    public SheepFeeding ClaimedBy { get; private set; }
    public bool IsFree => Landed && ClaimedBy == null;

    public override string ActionName => "Pick up";
    public override bool IsAvailable => base.IsAvailable && IsFree;
    public override string BlockedReason(PlayerInteractor who) => who.Inventory.SpaceFor(food) <= 0 ? "Inventory full" : null;

    private float RestHeight => IconScale * 0.5f;

    public static void Throw(SheepFoodItem food, Vector2 from, Vector2 to, SpriteRenderer like)
    {
        var go = new GameObject($"Treat ({food.DisplayName})");
        go.transform.position = to;

        // The icon lives on a child, so the arc only moves the picture and the treat's position stays on the ground.
        var visual = new GameObject("Visual");
        visual.transform.SetParent(go.transform, false);
        visual.transform.localScale = Vector3.one * IconScale;
        var sr = PixelFx.AddRenderer(visual, food.Icon, like);

        var treat = go.AddComponent<SheepTreat>();
        treat.food = food;
        treat.icon = sr;
        treat.visual = visual.transform;
        treat.from = from;
        treat.to = to;
        treat.UpdateFlight();
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        all.Add(this);
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        all.Remove(this);
    }

    void Update()
    {
        if (!Landed)
        {
            age += Time.deltaTime;
            UpdateFlight();
            return;
        }

        if (ClaimedBy != null) return;

        glintTimer -= Time.deltaTime;
        if (glintTimer > 0f) return;
        glintTimer = Random.Range(1.8f, 3f);
        Vector3 at = visual.position + (Vector3)(Random.insideUnitCircle * 0.2f);
        PixelFx.Spawn(PixelFx.Sparkle, at, Vector2.zero, PixelFx.Gold, 0.45f, icon);
    }

    private void UpdateFlight()
    {
        if (age < FlightTime)
        {
            float t = age / FlightTime;
            Vector2 ground = Vector2.Lerp(from, to, t);
            float height = Mathf.Lerp(HandHeight, 0f, t) + Mathf.Sin(t * Mathf.PI) * ArcHeight;
            visual.localPosition = (Vector3)(ground - to) + new Vector3(0f, height + RestHeight, 0f);
            return;
        }

        float u = (age - FlightTime) / BounceTime;
        if (u < 1f)
        {
            visual.localPosition = new Vector3(0f, RestHeight + Mathf.Sin(u * Mathf.PI) * BounceHeight, 0f);
            float squash = Mathf.Sin(u * Mathf.PI) * 0.2f;
            visual.localScale = new Vector3(IconScale * (1f + squash), IconScale * (1f - squash), 1f);
            return;
        }

        visual.localPosition = new Vector3(0f, RestHeight, 0f);
        visual.localScale = Vector3.one * IconScale;
        icon.sortingOrder = GroundSortingOrder;
        Landed = true;
    }

    public bool TryClaim(SheepFeeding sheep)
    {
        if (!IsFree) return false;
        ClaimedBy = sheep;
        return true;
    }

    public void Release(SheepFeeding sheep)
    {
        if (ClaimedBy != sheep) return;
        ClaimedBy = null;
        SetEaten(0f);
    }

    /// <summary>Shrinks the treat as it gets eaten (0 = whole, 1 = gone).</summary>
    public void SetEaten(float progress)
    {
        visual.localScale = Vector3.one * IconScale * Mathf.Lerp(1f, 0.35f, progress);
    }

    public void Consume() => Destroy(gameObject);

    public override void Interact(PlayerInteractor who)
    {
        if (who.Inventory.Add(food, 1) > 0)
        {
            who.ShowPopup(PromptPosition, "Inventory full", null, PixelUI.WarningColor);
            return;
        }
        who.ShowPopup(PromptPosition, $"+1 {food.DisplayName}", food.Icon, Color.white);
        Destroy(gameObject);
    }
}
