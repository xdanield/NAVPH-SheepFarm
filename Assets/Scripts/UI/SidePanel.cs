using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Panel shown next to the open inventory (chest, crafting table, cooking pot).</summary>
public abstract class SidePanel
{
    public RectTransform Root { get; protected set; }
    public readonly List<InventoryUI.SlotView> Slots = new List<InventoryUI.SlotView>();

    protected InventoryUI UI { get; private set; }

    private Text status;
    private float statusUntil;

    public void Attach(InventoryUI ui, RectTransform canvasRoot)
    {
        UI = ui;
        Build(canvasRoot);
    }

    protected abstract void Build(RectTransform canvasRoot);

    public virtual void Refresh(Vector2 screenPointer)
    {
        // Game is paused while panels are open, so use unscaled time.
        if (status != null && Time.unscaledTime > statusUntil) status.text = "";
    }

    public virtual void OnClick(Vector2 screenPointer, bool right, bool shift) { }
    public virtual string TooltipAt(Vector2 screenPointer) => null;
    /// <summary>Where Shift+click from the player inventory sends this item (null = hotbar/bag swap).</summary>
    public virtual ItemContainer QuickMoveTarget(ItemData item) => null;
    public virtual void OnClose() { }

    protected void BuildStatus(RectTransform parent, Vector2 position, float width)
    {
        status = PixelUI.NewMenuText("Status", parent, PixelUI.SmallText, TextAnchor.MiddleCenter, PixelUI.CreamColor);
        PixelUI.SetBottomLeft(status.rectTransform, position, new Vector2(width, 10));
        status.text = "";
    }

    protected void SetStatus(string text, Color color, float seconds = 2.5f)
    {
        if (status == null) return;
        status.text = text;
        status.color = color;
        statusUntil = Time.unscaledTime + seconds;
    }
}
