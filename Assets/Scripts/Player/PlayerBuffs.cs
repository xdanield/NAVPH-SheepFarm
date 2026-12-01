using UnityEngine;
using UnityEngine.UI;

public class PlayerBuffs : MonoBehaviour
{
    [SerializeField] private float warnTime = 5f;
    [SerializeField, Range(0f, 1f)] private float animationSpeedUp = 0.6f;

    private float speedMultiplier = 1f;
    private float speedTimeLeft;
    private Sprite speedIcon;

    private Animator animator;
    private CanvasScaler scaler;
    private RectTransform badge;
    private Image badgeIcon;
    private Text badgeText;

    public float SpeedMultiplier => speedTimeLeft > 0f ? speedMultiplier : 1f;
    public float SpeedTimeLeft => Mathf.Max(0f, speedTimeLeft);

    void Start()
    {
        animator = GetComponent<Animator>();
        BuildBadge();
    }

    void OnDestroy()
    {
        if (scaler != null) Destroy(scaler.gameObject);
    }

    public void ApplySpeed(float multiplier, float duration, Sprite icon)
    {
        speedMultiplier = speedTimeLeft > 0f ? Mathf.Max(speedMultiplier, multiplier) : multiplier;
        speedTimeLeft = Mathf.Max(speedTimeLeft, duration);
        speedIcon = icon;
    }

    void Update()
    {
        if (speedTimeLeft > 0f)
        {
            speedTimeLeft -= Time.deltaTime;
            if (speedTimeLeft <= 0f) speedMultiplier = 1f;
        }

        if (animator != null) animator.speed = 1f + (SpeedMultiplier - 1f) * animationSpeedUp;
        UpdateBadge();
    }

    private void BuildBadge()
    {
        var canvas = PixelUI.CreateCanvas("Buffs UI", 95, out scaler);
        badge = PixelUI.NewBox("Swift", canvas.transform);
        badge.anchorMin = badge.anchorMax = badge.pivot = new Vector2(0.5f, 0f);
        badge.sizeDelta = new Vector2(40, 16);

        badgeIcon = PixelUI.NewImage("Icon", badge, Color.white);
        badgeIcon.preserveAspect = true;
        PixelUI.SetBottomLeft(badgeIcon.rectTransform, new Vector2(3, 2), new Vector2(12, 12));

        badgeText = PixelUI.NewText("Time", badge, 8, TextAnchor.MiddleLeft);
        PixelUI.SetBottomLeft(badgeText.rectTransform, new Vector2(17, 2), new Vector2(22, 12));
        badge.gameObject.SetActive(false);
    }

    private void UpdateBadge()
    {
        if (badge == null) return;
        PixelUI.UpdateScale(scaler);

        bool show = speedTimeLeft > 0f && !InventoryUI.IsOpen;
        badge.gameObject.SetActive(show);
        if (!show) return;

        badge.anchoredPosition = new Vector2(-62, 38);
        badgeIcon.sprite = speedIcon;
        badgeIcon.enabled = speedIcon != null;
        badgeText.text = $"{Mathf.CeilToInt(speedTimeLeft)}s";

        bool warn = speedTimeLeft < warnTime && Mathf.Repeat(Time.time, 0.5f) < 0.25f;
        badgeText.color = warn ? PixelUI.WarningColor : PixelUI.AccentColor;
    }
}
