using UnityEngine;
using UnityEngine.UI;

public class HotbarHint : MonoBehaviour
{
    [SerializeField] private string placeHint = "Left click: place";
    [SerializeField] private float heightAboveBottom = 38f;

    private CanvasScaler scaler;
    private Text text;
    private Inventory inventory;

    void Start()
    {
        GameObject player = GameObject.FindWithTag("Player");
        if (player != null)
        {
            inventory = player.GetComponent<Inventory>();
        }

        Transform root = PixelUI.CreateCanvas("HotbarHint", 81, out scaler).transform;

        text = PixelUI.NewMenuText("Hint", root, PixelUI.SmallText, TextAnchor.MiddleCenter, PixelUI.CreamColor);
        RectTransform rect = text.rectTransform;
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, heightAboveBottom);
        rect.sizeDelta = new Vector2(200f, 10f);
        text.enabled = false;
    }

    void Update()
    {
        PixelUI.UpdateScale(scaler);

        string hint = GetHint();
        bool gamePaused = Time.timeScale == 0f;
        text.text = hint;
        text.enabled = hint != "" && !gamePaused;
    }

    private string GetHint()
    {
        if (BuildMode.IsActive)
        {
            return placeHint;
        }

        if (inventory == null)
        {
            return "";
        }

        ItemData item = inventory.SelectedStack.item;
        if (item is SheepFoodItem)
        {
            return item.UsageHint;
        }
        return "";
    }
}
