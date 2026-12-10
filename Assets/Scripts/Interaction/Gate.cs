using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Pen gate. E opens/closes it; an open gate has no collision, so the player and sheep can walk through.
/// </summary>
public class Gate : Interactable
{
    [SerializeField] private Sprite closedSprite;
    [SerializeField] private Sprite openSprite;
    [SerializeField] private bool startOpen;
    [SerializeField] private AudioClip toggleSound;

    private static readonly List<Collider2D> hits = new List<Collider2D>();
    private BoxCollider2D solid;
    private bool isOpen;

    public bool IsOpen => isOpen;
    public override string ActionName => isOpen ? "Close gate" : "Open gate";

    protected override void Awake()
    {
        base.Awake();
        solid = GetComponent<BoxCollider2D>();
        SetOpen(startOpen);
    }

    public override string BlockedReason(PlayerInteractor who) => isOpen && Occupied() ? "Something is in the way" : null;

    public override void Interact(PlayerInteractor who)
    {
        who.PlaySound(toggleSound, 1f);
        SetOpen(!isOpen);
    }

    public void SetOpen(bool open)
    {
        isOpen = open;
        if (solid != null) solid.enabled = !open;
        var sprite = open ? openSprite : closedSprite;
        if (spriteRenderer != null && sprite != null) spriteRenderer.sprite = sprite;
    }

    // Closing on top of someone would trap them inside the collider.
    private bool Occupied()
    {
        if (solid == null) return false;
        Vector2 center = transform.TransformPoint(solid.offset);
        Vector2 size = Vector2.Scale(solid.size, transform.lossyScale) * 0.9f;
        Physics2D.OverlapBox(center, size, 0f, default(ContactFilter2D), hits);
        foreach (var hit in hits)
            if (hit != solid && !hit.isTrigger) return true;
        return false;
    }
}
