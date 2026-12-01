using UnityEngine;
using UnityEngine.UI;

public class HUD : MonoBehaviour
{
  [SerializeField] private Sprite heartFull, heartEmpty, sheepIcon, sunIcon, moonIcon;

  private DayNightCycle cycle;
  private SheepBreeder breeder;
  private Health health;

  private CanvasScaler scaler;
  private Image[] hearts;
  private Image phaseIcon, timeBar;
  private Text dayText, sheepText;


  void Start()
  {
    cycle = FindFirstObjectByType<DayNightCycle>();
    breeder = FindFirstObjectByType<SheepBreeder>();
    health = FindFirstObjectByType<PlayerDeath>().GetComponent<Health>();

    Transform root = PixelUI.CreateCanvas("HUD", 80, out scaler).transform;

    phaseIcon = Icon(root, sunIcon, 8, -8);
    dayText = Label(root, 28, -5);

    Image barBack = PixelUI.NewImage("BarBack", root, PixelUI.PanelColor);
    Place(barBack.rectTransform, 28, -20, 60, 4);
    timeBar = PixelUI.NewImage("Bar", root, PixelUI.AccentColor);
    Place(timeBar.rectTransform, 28, -20, 60, 4);

    Icon(root, sheepIcon, 8, -31);
    sheepText = Label(root, 28, -31);

    hearts = new Image[health.Max];
    for (int i = 0; i < hearts.Length; i++)
      hearts[i] = Icon(root, heartFull, 8 + i * 18, -50);
  }

  void Update()
  {
    PixelUI.UpdateScale(scaler);

    for (int i = 0; i < hearts.Length; i++)
      hearts[i].sprite = i < health.CurrentHealth ? heartFull : heartEmpty;

    bool day = cycle.Phase == DayPhase.Day;
    phaseIcon.sprite = day ? sunIcon : moonIcon;
    dayText.text = $"Day {cycle.DayNumber}";
    sheepText.text = breeder.sheep.Count.ToString();

    float left = Mathf.Clamp01(cycle.TimeLeft / cycle.PhaseLength);
    timeBar.rectTransform.sizeDelta = new Vector2(Mathf.Round(60 * left), 4);
    timeBar.color = day ? PixelUI.AccentColor : new Color32(0x7a, 0x9c, 0xff, 0xff);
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