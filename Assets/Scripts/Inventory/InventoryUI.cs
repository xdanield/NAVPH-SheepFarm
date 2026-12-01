using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Core Keeper style inventory, built from code at runtime.
/// Closed: hotbar at the bottom (1-6, mouse wheel or click selects a slot).
/// Open (I, or E at a chest / crafting table / cooking pot): inventory panel, optionally with a side panel,
/// game paused. LMB take/place/merge/swap, RMB half/one, Shift+LMB quick move, trash button destroys the held stack.
/// Sizes are in UI pixels (640x360 reference, integer scaling via PixelUI).
/// </summary>
[RequireComponent(typeof(Inventory))]
public class InventoryUI : MonoBehaviour
{
    [Header("Rozmery (herne pixely)")]
    [SerializeField] private int slotSize = 24;
    [SerializeField] private int slotGap = 2;
    [SerializeField] private int iconSize = 18;
    [SerializeField] private int padding = 5;
    [SerializeField] private int hotbarBottomMargin = 6;
    [SerializeField] private int panelGap = 6;

    [Header("Farby")]
    [SerializeField] private Color panelColor = new Color32(0x1d, 0x1a, 0x24, 0xf0);
    [SerializeField] private Color panelBorderColor = new Color32(0x5a, 0x4e, 0x6b, 0xff);
    [SerializeField] private Color slotColor = new Color32(0x2b, 0x26, 0x35, 0xe6);
    [SerializeField] private Color slotHoverColor = new Color32(0x45, 0x3d, 0x55, 0xf0);
    [SerializeField] private Color slotBorderColor = new Color32(0x4a, 0x42, 0x58, 0xff);
    [SerializeField] private Color selectedBorderColor = new Color32(0xf2, 0xc1, 0x4e, 0xff);

    public const int TitleHeight = 12;
    public static readonly Color MutedTextColor = new Color32(0xb8, 0xb0, 0xc8, 0xff);

    /// <summary>While open, other scripts (attack, building, item use) should ignore input.</summary>
    public static bool IsOpen { get; private set; }
    /// <summary>Pointer is over the hotbar or an open panel; left click must not attack.</summary>
    public static bool PointerOverUI { get; private set; }

    public class SlotView
    {
        public ItemContainer container;
        public int index;
        public bool isHotbar;
        public RectTransform rect;
        public Image border;
        public Image background;
        public Image icon;
        public Text count;
    }

    public class ButtonView
    {
        public RectTransform rect;
        public Image background;
        public Text label;
        public bool interactable = true;
    }

    private Inventory inventory;
    private Canvas canvas;
    private CanvasScaler scaler;
    private RectTransform root;
    private RectTransform hud;
    private RectTransform panel;
    private readonly List<SlotView> hudSlots = new List<SlotView>();
    private readonly List<SlotView> panelSlots = new List<SlotView>();
    private ButtonView trash;
    private Image handIcon;
    private Text handCount;
    private RectTransform tooltip;
    private Text tooltipText;

    private ItemStack hand;
    private SlotView hovered;
    private float timeScaleBeforeOpen = 1f;
    private SidePanel side;
    private int openedFrame = -1;

    public Inventory Inventory => inventory;
    public int SlotSize => slotSize;
    public int SlotGap => slotGap;
    public int Padding => padding;
    public int IconSize => iconSize;
    public Color SlotColor => slotColor;
    public Color SlotHoverColor => slotHoverColor;
    public Color PanelBorderColor => panelBorderColor;
    public bool IsHolding => !hand.IsEmpty;

    void Start()
    {
        inventory = GetComponent<Inventory>();
        canvas = PixelUI.CreateCanvas("Inventory UI", 100, out scaler);
        root = (RectTransform)canvas.transform;
        BuildHud();
        BuildPanel();
        BuildHandAndTooltip();
        SetOpen(false);
    }

    void OnDestroy()
    {
        if (IsOpen) Time.timeScale = timeScaleBeforeOpen;
        IsOpen = false;
        PointerOverUI = false;
        if (canvas != null) Destroy(canvas.gameObject);
    }

    void Update()
    {
        PixelUI.UpdateScale(scaler);
        HandleInput();
        Refresh();
    }

    // ------------------------------------------------------------ open / close

    /// <summary>Opens the inventory with a side panel (chest, crafting, cooking) next to it.</summary>
    public void Open(SidePanel sidePanel)
    {
        if (IsOpen) SetOpen(false);
        side = sidePanel;
        side.Attach(this, root);
        LayoutPanels();
        openedFrame = Time.frameCount;
        SetOpen(true);
    }

    public void Close() => SetOpen(false);

    private void SetOpen(bool open)
    {
        if (open == IsOpen && panel.gameObject.activeSelf == open && (open || side == null)) return;

        if (open)
        {
            if (!IsOpen) timeScaleBeforeOpen = Time.timeScale;
            Time.timeScale = 0f;
        }
        else
        {
            ReturnHand();
            CloseSide();
            if (IsOpen) Time.timeScale = timeScaleBeforeOpen;
        }

        IsOpen = open;
        panel.gameObject.SetActive(open);
        hud.gameObject.SetActive(!open);
        hovered = null;
        if (!open) LayoutPanels();
    }

    private void ReturnHand()
    {
        if (hand.IsEmpty) return;
        int left = inventory.Return(hand);
        if (left > 0 && side != null)
        {
            var target = side.QuickMoveTarget(hand.item);
            if (target != null) left = target.Add(hand.item, left);
        }
        if (left > 0) Debug.LogWarning($"Inventory: {left}x {hand.item.DisplayName} was lost (no space).");
        hand = ItemStack.Empty;
    }

    private void CloseSide()
    {
        if (side == null) return;
        side.OnClose();
        if (side.Root != null) Destroy(side.Root.gameObject);
        side = null;
    }

    private void LayoutPanels()
    {
        if (side == null || side.Root == null)
        {
            panel.anchoredPosition = Vector2.zero;
            return;
        }
        float a = panel.sizeDelta.x, b = side.Root.sizeDelta.x;
        float total = a + panelGap + b;
        panel.anchoredPosition = new Vector2(Mathf.Round(-total / 2f + a / 2f), 0f);
        side.Root.anchorMin = side.Root.anchorMax = side.Root.pivot = new Vector2(0.5f, 0.5f);
        side.Root.anchoredPosition = new Vector2(Mathf.Round(total / 2f - b / 2f), 0f);
    }

    // ------------------------------------------------------------ input

    private void HandleInput()
    {
        if (MorningSummaryUI.IsOpen || PauseMenu.IsOpen) return;
        var keyboard = Keyboard.current;
        var mouse = Mouse.current;
        if (keyboard == null) return;

        bool justOpened = Time.frameCount == openedFrame;
        if (keyboard.iKey.wasPressedThisFrame && !justOpened) SetOpen(!IsOpen);
        else if (IsOpen && keyboard.escapeKey.wasPressedThisFrame) SetOpen(false);
        else if (IsOpen && side != null && !justOpened && keyboard.eKey.wasPressedThisFrame) SetOpen(false);

        for (int i = 0; i < inventory.HotbarSize && i < 10; i++)
        {
            Key key = i < 9 ? Key.Digit1 + i : Key.Digit0;
            if (keyboard[key].wasPressedThisFrame) inventory.Select(i);
        }

        hovered = null;
        PointerOverUI = false;
        if (mouse == null) return;
        Vector2 pointer = mouse.position.ReadValue();

        float scroll = mouse.scroll.ReadValue().y;
        if (scroll > 0.01f) inventory.SelectNext(-1);
        else if (scroll < -0.01f) inventory.SelectNext(1);

        if (!IsOpen)
        {
            hovered = FindSlot(hudSlots, pointer);
            PointerOverUI = IsOver(hud, pointer);
            if (hovered != null && mouse.leftButton.wasPressedThisFrame) inventory.Select(hovered.index);
            return;
        }

        PointerOverUI = true;
        hovered = FindSlot(panelSlots, pointer);
        if (hovered == null && side != null) hovered = FindSlot(side.Slots, pointer);
        if (justOpened) return;

        bool shift = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
        bool left = mouse.leftButton.wasPressedThisFrame;
        bool right = mouse.rightButton.wasPressedThisFrame;
        if (!left && !right) return;

        if (hovered != null)
        {
            if (left && shift && hand.IsEmpty) QuickMove(hovered);
            else if (left) hand = hovered.container.PrimaryClick(hovered.index, hand);
            else hand = hovered.container.SecondaryClick(hovered.index, hand);
        }
        else if (left && IsOver(trash.rect, pointer))
        {
            hand = ItemStack.Empty;
        }
        else if (side != null)
        {
            side.OnClick(pointer, right, shift);
        }
    }

    private void QuickMove(SlotView slot)
    {
        var stack = slot.container.Get(slot.index);
        if (stack.IsEmpty) return;

        if (slot.container == inventory.Container)
        {
            var target = side != null ? side.QuickMoveTarget(stack.item) : null;
            if (target != null) MoveStack(slot, target);
            else inventory.QuickMove(slot.index);
        }
        else
        {
            MoveStack(slot, inventory.Container);
        }
    }

    private void MoveStack(SlotView slot, ItemContainer target)
    {
        var stack = slot.container.Get(slot.index);
        if (target != inventory.Container && !target.CanAccept(stack.item)) return;
        int left = target.Add(stack.item, stack.count);
        if (left == stack.count) return;
        slot.container.Set(slot.index, left > 0 ? new ItemStack(stack.item, left) : ItemStack.Empty);
    }

    private static SlotView FindSlot(List<SlotView> views, Vector2 pointer)
    {
        foreach (var view in views)
            if (IsOver(view.rect, pointer)) return view;
        return null;
    }

    public static bool IsOver(RectTransform rect, Vector2 screenPointer) =>
        rect != null && rect.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(rect, screenPointer, null);

    // ------------------------------------------------------------ drawing

    private void Refresh()
    {
        foreach (var view in hudSlots) RefreshSlot(view);
        if (!IsOpen)
        {
            handIcon.gameObject.SetActive(false);
            tooltip.gameObject.SetActive(false);
            return;
        }

        foreach (var view in panelSlots) RefreshSlot(view);
        Vector2 pointer = Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
        Vector2 local = PixelUI.ScreenToCanvas(pointer, scaler);

        RefreshButton(trash, pointer, !hand.IsEmpty);
        if (side != null)
        {
            foreach (var view in side.Slots) RefreshSlot(view);
            side.Refresh(pointer);
        }

        handIcon.gameObject.SetActive(!hand.IsEmpty);
        if (!hand.IsEmpty)
        {
            handIcon.sprite = hand.item.Icon;
            handIcon.rectTransform.anchoredPosition = local;
            handCount.text = hand.count > 1 ? hand.count.ToString() : "";
        }

        string text = null;
        if (hand.IsEmpty)
        {
            if (hovered != null && !hovered.container.Get(hovered.index).IsEmpty)
                text = ItemTooltip(hovered.container.Get(hovered.index).item);
            else if (IsOver(trash.rect, pointer))
                text = "Trash\n<size=7><color=#b8b0c8>Click here while holding an item to destroy it.</color></size>";
            else if (side != null)
                text = side.TooltipAt(pointer);
        }

        tooltip.gameObject.SetActive(text != null);
        if (text != null)
        {
            tooltipText.text = text;
            var size = new Vector2(Mathf.Ceil(tooltipText.preferredWidth) + 8, Mathf.Ceil(tooltipText.preferredHeight) + 6);
            tooltip.sizeDelta = size;
            float maxX = root.rect.width - size.x;
            float minY = size.y;
            tooltip.anchoredPosition = new Vector2(Mathf.Min(local.x + 8, maxX), Mathf.Max(local.y - 8, minY));
        }
    }

    public static string ItemTooltip(ItemData item)
    {
        if (item == null) return null;
        string muted = ColorUtility.ToHtmlStringRGB(MutedTextColor);
        string accent = ColorUtility.ToHtmlStringRGB(PixelUI.AccentColor);
        string text = $"{item.DisplayName}\n<size=7><color=#{muted}>{item.CategoryLabel}</color></size>";
        if (!string.IsNullOrEmpty(item.Description)) text += $"\n<size=7>{item.Description}</size>";
        if (!string.IsNullOrEmpty(item.UsageHint)) text += $"\n<size=7><color=#{accent}>{item.UsageHint}</color></size>";
        return text;
    }

    private void RefreshSlot(SlotView view)
    {
        var stack = view.container.Get(view.index);
        bool selected = view.isHotbar && view.index == inventory.SelectedIndex;

        view.border.color = selected ? selectedBorderColor : slotBorderColor;
        view.background.color = view == hovered ? slotHoverColor : slotColor;
        view.icon.enabled = !stack.IsEmpty && stack.item.Icon != null;
        if (!stack.IsEmpty) view.icon.sprite = stack.item.Icon;
        view.count.text = stack.count > 1 ? stack.count.ToString() : "";
    }

    public void RefreshButton(ButtonView button, Vector2 screenPointer, bool interactable)
    {
        button.interactable = interactable;
        bool over = interactable && IsOver(button.rect, screenPointer);
        button.background.color = over ? slotHoverColor : slotColor;
        button.label.color = interactable ? Color.white : new Color(1f, 1f, 1f, 0.35f);
    }

    // ------------------------------------------------------------ building blocks (also used by side panels)

    /// <summary>Panel frame with a title. Content area starts at (Padding, Padding) from the bottom left.</summary>
    public RectTransform NewPanel(string name, string title, float contentWidth, float contentHeight, Transform parent = null)
    {
        var border = PixelUI.NewImage(name, parent != null ? parent : root, panelBorderColor);
        var rect = border.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(contentWidth + 2 * padding, contentHeight + TitleHeight + 2 * padding);
        PixelUI.Stretch(PixelUI.NewImage("Background", rect, panelColor).rectTransform, 1);

        var label = PixelUI.NewText("Title", rect, 9, TextAnchor.MiddleLeft);
        label.text = title;
        label.rectTransform.anchorMin = new Vector2(0, 1);
        label.rectTransform.anchorMax = new Vector2(1, 1);
        label.rectTransform.pivot = new Vector2(0.5f, 1);
        label.rectTransform.offsetMin = new Vector2(padding + 1, -padding - TitleHeight);
        label.rectTransform.offsetMax = new Vector2(-padding, -padding);
        return rect;
    }

    public SlotView CreateSlot(RectTransform parent, ItemContainer container, int index, Vector2 position, bool isHotbar = false)
    {
        var view = new SlotView { container = container, index = index, isHotbar = isHotbar };
        view.border = PixelUI.NewImage($"Slot {index}", parent, slotBorderColor);
        view.rect = view.border.rectTransform;
        PixelUI.SetBottomLeft(view.rect, position, new Vector2(slotSize, slotSize));

        view.background = PixelUI.NewImage("Background", view.rect, slotColor);
        PixelUI.Stretch(view.background.rectTransform, 1);

        view.icon = PixelUI.NewImage("Icon", view.rect, Color.white);
        view.icon.preserveAspect = true;
        var iconRect = view.icon.rectTransform;
        iconRect.anchorMin = iconRect.anchorMax = iconRect.pivot = new Vector2(0.5f, 0.5f);
        iconRect.sizeDelta = new Vector2(iconSize, iconSize);

        view.count = PixelUI.NewText("Count", view.rect, 8, TextAnchor.LowerRight);
        PixelUI.Stretch(view.count.rectTransform, 2);

        if (isHotbar && index < 10)
        {
            var key = PixelUI.NewText("Key", view.rect, 6, TextAnchor.UpperLeft);
            key.text = ((index + 1) % 10).ToString();
            key.color = new Color(1, 1, 1, 0.55f);
            PixelUI.Stretch(key.rectTransform, 2);
        }
        return view;
    }

    public ButtonView CreateButton(RectTransform parent, string label, Vector2 position, Vector2 size)
    {
        var button = new ButtonView();
        var border = PixelUI.NewImage(label, parent, slotBorderColor);
        button.rect = border.rectTransform;
        PixelUI.SetBottomLeft(button.rect, position, size);
        button.background = PixelUI.NewImage("Background", button.rect, slotColor);
        PixelUI.Stretch(button.background.rectTransform, 1);
        button.label = PixelUI.NewText("Label", button.rect, 8, TextAnchor.MiddleCenter);
        button.label.text = label;
        PixelUI.Stretch(button.label.rectTransform, 1);
        return button;
    }

    public Image CreateIcon(RectTransform parent, Vector2 position, float size)
    {
        var image = PixelUI.NewImage("Icon", parent, Color.white);
        image.preserveAspect = true;
        PixelUI.SetBottomLeft(image.rectTransform, position, new Vector2(size, size));
        return image;
    }

    public float RowWidth(int n) => n * slotSize + (n - 1) * slotGap;

    // ------------------------------------------------------------ own UI

    private void BuildHud()
    {
        int n = inventory.HotbarSize;
        hud = PixelUI.NewRect("Hotbar", root);
        hud.anchorMin = hud.anchorMax = new Vector2(0.5f, 0f);
        hud.pivot = new Vector2(0.5f, 0f);
        hud.anchoredPosition = new Vector2(0, hotbarBottomMargin);
        hud.sizeDelta = new Vector2(RowWidth(n) + 2 * slotGap, slotSize + 2 * slotGap);

        for (int i = 0; i < n; i++)
            hudSlots.Add(CreateSlot(hud, inventory.Container, i, new Vector2(slotGap + i * (slotSize + slotGap), slotGap), true));
    }

    private void BuildPanel()
    {
        int cols = inventory.Columns;
        int rows = inventory.BagRows;
        int separator = rows > 0 ? 6 : 0;
        float gridWidth = RowWidth(cols);
        float bagHeight = rows > 0 ? rows * slotSize + (rows - 1) * slotGap : 0;

        panel = NewPanel("Inventory Panel", "Inventory", gridWidth, slotSize + separator + bagHeight);

        for (int c = 0; c < cols; c++)
            panelSlots.Add(CreateSlot(panel, inventory.Container, c, new Vector2(padding + c * (slotSize + slotGap), padding), true));

        if (rows > 0)
        {
            var line = PixelUI.NewImage("Separator", panel, panelBorderColor).rectTransform;
            PixelUI.SetBottomLeft(line, new Vector2(padding, padding + slotSize + separator / 2f - 0.5f), new Vector2(gridWidth, 1));
        }

        for (int r = 0; r < rows; r++)
        {
            float y = padding + slotSize + separator + (rows - 1 - r) * (slotSize + slotGap);
            for (int c = 0; c < cols; c++)
            {
                int index = cols + r * cols + c;
                panelSlots.Add(CreateSlot(panel, inventory.Container, index, new Vector2(padding + c * (slotSize + slotGap), y)));
            }
        }

        float top = panel.sizeDelta.y - padding - TitleHeight;
        trash = CreateButton(panel, "x", new Vector2(panel.sizeDelta.x - padding - 11, top + 1), new Vector2(11, 11));
    }

    private void BuildHandAndTooltip()
    {
        handIcon = PixelUI.NewImage("Held Item", root, Color.white);
        handIcon.preserveAspect = true;
        var rt = handIcon.rectTransform;
        rt.anchorMin = rt.anchorMax = Vector2.zero;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(iconSize, iconSize);
        handCount = PixelUI.NewText("Count", rt, 8, TextAnchor.LowerRight);
        PixelUI.Stretch(handCount.rectTransform, -3);

        var bg = PixelUI.NewImage("Tooltip", root, panelBorderColor);
        tooltip = bg.rectTransform;
        tooltip.anchorMin = tooltip.anchorMax = Vector2.zero;
        tooltip.pivot = new Vector2(0, 1);
        PixelUI.Stretch(PixelUI.NewImage("Background", tooltip, panelColor).rectTransform, 1);
        tooltipText = PixelUI.NewText("Text", tooltip, 8, TextAnchor.MiddleLeft);
        PixelUI.Stretch(tooltipText.rectTransform, 4);
    }

    void LateUpdate()
    {
        // Side panels may be created during Update; keep the held item and tooltip drawn on top.
        if (handIcon != null) handIcon.transform.SetAsLastSibling();
        if (tooltip != null) tooltip.SetAsLastSibling();
    }
}
