using UnityEngine;
using UnityEngine.UI;

public class BuildHint : MonoBehaviour
{
    [SerializeField] private string hintText = "Left click: place";
    [SerializeField] private float heightAboveBottom = 38f;

    private CanvasScaler scaler;
    private Text text;

    void Start()
    {
        Transform root = PixelUI.CreateCanvas("BuildHint", 81, out scaler).transform;

        text = PixelUI.NewMenuText("Hint", root, PixelUI.SmallText, TextAnchor.MiddleCenter, PixelUI.CreamColor);
        RectTransform rect = text.rectTransform;
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, heightAboveBottom);
        rect.sizeDelta = new Vector2(200f, 10f);
        text.text = hintText;
        text.enabled = false;
    }

    void Update()
    {
        PixelUI.UpdateScale(scaler);

        bool gamePaused = Time.timeScale == 0f;
        text.enabled = BuildMode.IsActive && !gamePaused;
    }
}
