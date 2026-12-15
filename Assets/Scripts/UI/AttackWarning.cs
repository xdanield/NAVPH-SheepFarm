using UnityEngine;
using UnityEngine.UI;

public class AttackWarning : MonoBehaviour
{
    [SerializeField] private float comingTime = 4f;
    [SerializeField] private float attackMemory = 2f;
    [SerializeField] private float edgeMargin = 12f;

    private DayNightCycle cycle;
    private WaveSpawner waves;
    private Camera cam;
    private CanvasScaler scaler;
    private RectTransform root;

    private RectTransform waveBox;
    private Text waveText;
    private int lastWave;
    private float comingTimer;

    private RectTransform marker;
    private Image markerIcon;
    private Health lastAttacked;
    private float lastAttackTime;

    void OnEnable()
    {
        ZombieAttack.BuildingAttacked += OnBuildingAttacked;
    }

    void OnDisable()
    {
        ZombieAttack.BuildingAttacked -= OnBuildingAttacked;
    }

    void Start()
    {
        cycle = FindFirstObjectByType<DayNightCycle>();
        waves = FindFirstObjectByType<WaveSpawner>();
        cam = Camera.main;

        Canvas canvas = PixelUI.CreateCanvas("Attack Warning", 85, out scaler);
        root = (RectTransform)canvas.transform;

        CreateWaveBox();
        CreateMarker();
    }

    void Update()
    {
        PixelUI.UpdateScale(scaler);

        if (cycle.Phase == DayPhase.Day)
        {
            lastWave = 0;
            lastAttacked = null;
            waveBox.gameObject.SetActive(false);
            marker.gameObject.SetActive(false);
            return;
        }

        UpdateWaveMessage();
        UpdateMarker();
    }

    private void OnBuildingAttacked(Health defense)
    {
        lastAttacked = defense;
        lastAttackTime = Time.time;
    }

    private void UpdateWaveMessage()
    {
        if (waves.CurrentWave != lastWave)
        {
            lastWave = waves.CurrentWave;
            comingTimer = comingTime;
        }

        if (comingTimer > 0f)
        {
            comingTimer -= Time.deltaTime;
            bool blinkOn = Mathf.Repeat(Time.time, 0.5f) < 0.35f;
            waveBox.gameObject.SetActive(blinkOn);
            waveText.text = "! Wave " + lastWave + " is coming !";
            waveBox.sizeDelta = new Vector2(Mathf.Ceil(waveText.preferredWidth) + 10f, 16f);
        }
        else
        {
            waveBox.gameObject.SetActive(false);
        }
    }

    private void UpdateMarker()
    {
        if (lastAttacked == null || Time.time - lastAttackTime > attackMemory)
        {
            marker.gameObject.SetActive(false);
            return;
        }

        Vector3 view = cam.WorldToViewportPoint(lastAttacked.transform.position + Vector3.up * 0.5f);
        bool onScreen = view.x > 0f && view.x < 1f && view.y > 0f && view.y < 1f;
        if (onScreen)
        {
            marker.gameObject.SetActive(false);
            return;
        }

        Vector2 size = root.rect.size;
        float x = Mathf.Clamp(view.x * size.x, edgeMargin, size.x - edgeMargin);
        float y = Mathf.Clamp(view.y * size.y, edgeMargin, size.y - edgeMargin);
        marker.anchoredPosition = new Vector2(Mathf.Round(x), Mathf.Round(y));

        SpriteRenderer spriteRenderer = lastAttacked.GetComponentInChildren<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            markerIcon.sprite = spriteRenderer.sprite;
        }

        marker.gameObject.SetActive(true);
    }

    private void CreateWaveBox()
    {
        waveBox = PixelUI.NewImage("Wave Warning", root, PixelUI.WarningColor).rectTransform;
        waveBox.anchorMin = new Vector2(0f, 0.5f);
        waveBox.anchorMax = new Vector2(0f, 0.5f);
        waveBox.pivot = new Vector2(0f, 0.5f);
        waveBox.anchoredPosition = new Vector2(6f, 0f);

        waveText = PixelUI.NewText("Text", waveBox, 8, TextAnchor.MiddleCenter);
        PixelUI.Stretch(waveText.rectTransform, 0f);

        waveBox.gameObject.SetActive(false);
    }

    private void CreateMarker()
    {
        marker = PixelUI.NewImage("Attack Marker", root, PixelUI.WarningColor).rectTransform;
        marker.anchorMin = Vector2.zero;
        marker.anchorMax = Vector2.zero;
        marker.pivot = new Vector2(0.5f, 0.5f);
        marker.sizeDelta = new Vector2(18f, 18f);

        Image background = PixelUI.NewImage("Background", marker, PixelUI.PanelColor);
        PixelUI.Stretch(background.rectTransform, 1f);

        markerIcon = PixelUI.NewImage("Icon", marker, Color.white);
        markerIcon.preserveAspect = true;
        PixelUI.Stretch(markerIcon.rectTransform, 2f);

        RectTransform badge = PixelUI.NewImage("Badge", marker, PixelUI.WarningColor).rectTransform;
        badge.anchorMin = new Vector2(1f, 1f);
        badge.anchorMax = new Vector2(1f, 1f);
        badge.pivot = new Vector2(0.5f, 0.5f);
        badge.anchoredPosition = new Vector2(-1f, -1f);
        badge.sizeDelta = new Vector2(6f, 8f);

        Text mark = PixelUI.NewText("Mark", badge, 8, TextAnchor.MiddleCenter);
        PixelUI.Stretch(mark.rectTransform, 0f);
        mark.text = "!";

        marker.gameObject.SetActive(false);
    }
}
