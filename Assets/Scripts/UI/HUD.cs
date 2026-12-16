using UnityEngine;
using UnityEngine.UI;

public class HUD : MonoBehaviour
{
  [SerializeField] private Sprite heartFull, heartEmpty, sheepIcon, sunIcon, moonIcon;

  private DayNightCycle cycle;
  private SheepBreeder breeder;
  private Health health;
  private WaveSpawner waves;

  private CanvasScaler scaler;
  private Image[] hearts;
  private Image phaseIcon, timeBar;
  private Image[] waveMarkers;
  private Text dayText, sheepText;


  void Start()
  {
    cycle = FindFirstObjectByType<DayNightCycle>();
    breeder = FindFirstObjectByType<SheepBreeder>();
    health = FindFirstObjectByType<PlayerDeath>().GetComponent<Health>();
    waves = FindFirstObjectByType<WaveSpawner>();
    cycle.GettingLate += OnGettingLate;

    Transform root = PixelUI.CreateCanvas("HUD", 80, out scaler).transform;

    phaseIcon = Icon(root, sunIcon, 8, -8);
    dayText = Label(root, 28, -5);

    Image barBack = PixelUI.NewImage("BarBack", root, PixelUI.PanelColor);
    Place(barBack.rectTransform, 28, -20, 60, 4);
    timeBar = PixelUI.NewImage("Bar", root, PixelUI.AccentColor);
    Place(timeBar.rectTransform, 28, -20, 60, 4);

    waveMarkers = new Image[waves.WaveCount];
    for (int i = 0; i < waveMarkers.Length; i++)
    {
      waveMarkers[i] = PixelUI.NewImage("WaveMarker", root, PixelUI.BorderColor);
      Place(waveMarkers[i].rectTransform, 28, -18, 2, 8);
    }

    Icon(root, sheepIcon, 8, -31);
    sheepText = Label(root, 28, -31);

    hearts = new Image[health.Max];
    for (int i = 0; i < hearts.Length; i++)
      hearts[i] = Icon(root, heartFull, 8 + i * 18, -50);
  }

  void OnDestroy()
  {
    if (cycle != null) cycle.GettingLate -= OnGettingLate;
  }

  private void OnGettingLate()
  {
    ScreenFader.Instance.ShowTitle("It's getting late...");
  }

  void Update()
  {
    PixelUI.UpdateScale(scaler);

    for (int i = 0; i < hearts.Length; i++)
      hearts[i].sprite = i < health.CurrentHealth ? heartFull : heartEmpty;

    bool day = cycle.Phase == DayPhase.Day;
    phaseIcon.sprite = day ? sunIcon : moonIcon;
    sheepText.text = breeder.sheep.Count.ToString();

    if (day)
    {
      dayText.text = $"Day {cycle.DayNumber}";
      float left = Mathf.Clamp01(cycle.TimeLeft / cycle.PhaseLength);
      timeBar.rectTransform.sizeDelta = new Vector2(Mathf.Round(60 * left), 4);
      timeBar.color = PixelUI.AccentColor;
    }
    else
    {
      dayText.text = $"Night {cycle.DayNumber}  Wave {waves.CurrentWave}/{waves.WaveCount}";
      timeBar.rectTransform.sizeDelta = new Vector2(Mathf.Round(60 * waves.Progress), 4);
      timeBar.color = new Color32(0x7a, 0x9c, 0xff, 0xff);
    }

    for (int i = 0; i < waveMarkers.Length; i++)
    {
      float marker = waves.GetWaveMarker(i);
      waveMarkers[i].gameObject.SetActive(!day);
      waveMarkers[i].rectTransform.anchoredPosition = new Vector2(28 + Mathf.Round(60 * marker) - 1, -18);
      waveMarkers[i].color = waves.Progress >= marker ? PixelUI.AccentColor : PixelUI.BorderColor;
    }
  }

  private static void Place(RectTransform rt, float x, float y, float w, float h)
  {
    rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
    rt.anchoredPosition = new Vector2(x, y);
    rt.sizeDelta = new Vector2(w, h);
  }

  private static Image Icon(Transform parent, Sprite sprite, float x, float y)
  {
    Image image = PixelUI.NewImage("Icon", parent, Color.white);
    image.sprite = sprite;
    image.preserveAspect = true;
    Place(image.rectTransform, x, y, 16, 16);
    return image;
  }

  private static Text Label(Transform parent, float x, float y)
  {
    Text text = PixelUI.NewText("Label", parent, 10, TextAnchor.MiddleLeft);
    Place(text.rectTransform, x, y, 60, 14);
    return text;
  }
}