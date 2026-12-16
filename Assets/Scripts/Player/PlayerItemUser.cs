using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Inventory))]
public class PlayerItemUser : MonoBehaviour
{
    [SerializeField] private AudioClip useSound;

    private Inventory inventory;
    private PlayerInteractor interactor;

    void Start()
    {
        inventory = GetComponent<Inventory>();
        interactor = GetComponent<PlayerInteractor>();
    }

    void Update()
    {
        if (InventoryUI.IsOpen || InventoryUI.PointerOverUI || Time.timeScale == 0f || LocationExit.Traveling) return;
        var mouse = Mouse.current;
        if (mouse == null || !mouse.rightButton.wasPressedThisFrame) return;

        var stack = inventory.SelectedStack;
        if (stack.IsEmpty || !(stack.item is UsableItem usable)) return;

        Vector2 aim = Camera.main != null
            ? (Vector2)Camera.main.ScreenToWorldPoint(mouse.position.ReadValue())
            : (Vector2)transform.position;
        if (!usable.TryUse(gameObject, aim, out string reason))
        {
            Popup(reason ?? "Can't use this now", PixelUI.WarningColor, null);
            return;
        }

        inventory.ConsumeSelected();
        Popup(usable.UseMessage, PixelUI.AccentColor, usable.Icon);
        if (interactor != null) interactor.PlaySound(useSound, 0.1f);
    }

    private void Popup(string text, Color color, Sprite icon)
    {
        if (interactor == null || string.IsNullOrEmpty(text)) return;
        interactor.ShowPopup(transform.position + Vector3.up * 1.3f, text, icon, color);
    }
}
