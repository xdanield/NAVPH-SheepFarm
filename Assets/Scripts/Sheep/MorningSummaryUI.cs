using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class MorningSummaryUI : MonoBehaviour
{
  public static bool IsOpen { get; private set; }

  private DayNightCycle cycle;
  private BittenSheepTracker tracker;
  private SheepBreeder breeder;

  private Canvas canvas;
  private CanvasScaler scaler;
  private Text text;
  private bool pending;


  void Start()
  {
    cycle = FindFirstObjectByType<DayNightCycle>();
    tracker = FindFirstObjectByType<BittenSheepTracker>();
    breeder = FindFirstObjectByType<SheepBreeder>();
    cycle.PhaseChanged += OnPhaseChanged;

    canvas = PixelUI.CreateCanvas("MorningSummaryCanvas", 200, out scaler);
    var box = PixelUI.NewBox("Panel", canvas.transform);
    box.anchorMin = box.anchorMax = box.pivot = new Vector2(0.5f, 0.5f);
    box.sizeDelta = new Vector2(180, 100);
    text = PixelUI.NewText("Text", box, 10, TextAnchor.MiddleCenter);
    PixelUI.Stretch(text.rectTransform, 8);
    canvas.gameObject.SetActive(false);
  }

  void OnDestroy()
  {
    if (cycle != null)
    {
      cycle.PhaseChanged -= OnPhaseChanged;
    }
    IsOpen = false;
  }

  private void OnPhaseChanged(DayPhase phase)
  {
    if (phase == DayPhase.Day && cycle.DayNumber > 1)
    {
      pending = true;
    }
  }

  void LateUpdate()
  {
    if (pending)
    {
      pending = false;
      if (Time.timeScale > 0f)
      {
        ShowSummary();
      }
      return;
    }
    if (!IsOpen) return;
    PixelUI.UpdateScale(scaler);

    var keyboard = Keyboard.current;
    if (keyboard != null && keyboard.anyKey.wasPressedThisFrame)
    {
      CloseSummary();
    }
  }

  private void ShowSummary()
  {
    text.text = $"<b>Morning of day {cycle.DayNumber}</b>\n\n" +
                    $"Sheep survived: {breeder.sheep.Count - breeder.BornThisNight}\n" +
                    $"Sheep lost: {tracker.LostThisNight}\n" +
                    $"Lambs born: {breeder.BornThisNight}\n\n" +
                    "Press Enter to continue";
    tracker.ResetLostThisNight();
    canvas.gameObject.SetActive(true);
    PixelUI.UpdateScale(scaler);
    IsOpen = true;
    Time.timeScale = 0f;
    AudioListener.pause = true;
  }

  private void CloseSummary()
  {
    canvas.gameObject.SetActive(false);
    IsOpen = false;
    Time.timeScale = 1f;
    AudioListener.pause = false;
  }
}