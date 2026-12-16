using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Double pen gate. E opens/closes it. The opening collider stays on while open but only for sheep,
/// so the player and zombies walk through and the sheep stay in the pen.
/// </summary>
public class Gate : Interactable
{
    [SerializeField] private Sprite closedSprite;
    [SerializeField] private Sprite openSprite;
    [Tooltip("Vertical gate only: the far leaf, separate so that someone in the gateway is drawn in front of it.")]
    [SerializeField] private GameObject upperLeaf;
    [SerializeField] private bool startOpen;
    [SerializeField] private AudioClip toggleSound;
    [Tooltip("Collider across the opening (not the posts).")]
    [SerializeField] private BoxCollider2D opening;
    [SerializeField] private string sheepLayer = "Sheep";

    private const float PushMargin = 0.02f;
    private static readonly List<Collider2D> hits = new List<Collider2D>();
    private bool isOpen;

    public bool IsOpen => isOpen;
    public override string ActionName => isOpen ? "Close gate" : "Open gate";

    protected override void Awake()
    {
        base.Awake();
        if (opening == null) opening = GetComponent<BoxCollider2D>();
        SetOpen(startOpen);
    }

    public override void Interact(PlayerInteractor who)
    {
        who.PlaySound(toggleSound, 1f);
        SetOpen(!isOpen);
    }

    public void SetOpen(bool open)
    {
        isOpen = open;
        if (opening != null)
        {
            opening.excludeLayers = open ? ~LayerMask.GetMask(sheepLayer) : 0;
            if (!open) PushOutOccupants();
        }
        var sprite = open ? openSprite : closedSprite;
        if (spriteRenderer != null && sprite != null) spriteRenderer.sprite = sprite;
        if (upperLeaf != null) upperLeaf.SetActive(open);
    }

    // Closing on top of someone would trap them inside the collider, so they are moved out the shorter way.
    private void PushOutOccupants()
    {
        Bounds area = opening.bounds;
        bool acrossY = area.size.x >= area.size.y;
        Physics2D.OverlapBox(area.center, area.size, 0f, default(ContactFilter2D), hits);
        foreach (var hit in hits)
        {
            var body = hit.attachedRigidbody;
            if (hit.isTrigger || hit.gameObject == gameObject || body == null || body.bodyType == RigidbodyType2D.Static) continue;

            Bounds b = hit.bounds;
            float before = acrossY ? area.min.y - b.max.y : area.min.x - b.max.x;
            float after = acrossY ? area.max.y - b.min.y : area.max.x - b.min.x;
            float shift = -before < after ? before - PushMargin : after + PushMargin;
            body.position += acrossY ? new Vector2(0f, shift) : new Vector2(shift, 0f);
        }
    }
}
